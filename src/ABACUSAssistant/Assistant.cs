using System.ClientModel;
using Anthropic;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using Spectre.Console;

#region Configuration and Agent

// Keys come from user secrets; the provider comes from the command line (--Llm:Provider=Claude|Gemini)
IConfigurationRoot config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddCommandLine(args)
    .Build();

string provider = config["Llm:Provider"] ?? "Claude";
string? connectionString = config.GetConnectionString("AbacusAssistant");

const string ClaudeModel = "claude-haiku-4-5";
const string GeminiModel = "gemini-3.8-flash";
const string AgentName = "ABACUSReconciliationAgent";
const string Instructions = """
    You are a reconciliation assistant for accountants. A rule-based matcher has already found each break.
    Sign convention: bank statement amounts are negative when money leaves the account; ledger amounts are positive expenses, so compare absolute values.
    Reply in plain text only: no Markdown, no headings, no bullet points, no asterisks.
    Use at most 3 short sentences: the most likely cause, citing the exact fields, then the next step an accountant should take.
    Never invent facts that are not in the records.
    """;

string? apiKey = provider switch
{
    "Claude" => config["Anthropic:ApiKey"],
    "Gemini" => config["Gemini:ApiKey"],
    _ => null
};

bool pause = config["Demo:Pause"] == "true";

if (string.IsNullOrWhiteSpace(apiKey))
{
    AnsiConsole.MarkupLine($"[red]No API key found in user secrets for provider '{Markup.Escape(provider)}'.[/]");
    return;
}

AIAgent agent = provider switch
{
    "Claude" => new AnthropicClient { ApiKey = apiKey }.AsAIAgent(
        model: config["Anthropic:Model"] ?? ClaudeModel,
        name: AgentName,
        instructions: Instructions),
    "Gemini" => new ChatClientAgent(
        CreateOpenAiCompatibleChatClient(
            endpoint: "https://generativelanguage.googleapis.com/v1beta/openai/",
            apiKey: apiKey,
            model: config["Gemini:Model"] ?? GeminiModel),
        name: AgentName,
        instructions: Instructions),
    _ => throw new InvalidOperationException($"Unknown provider '{provider}'.")
};

#endregion

#region Sample Data (demo only)

List<StatementLine> statement =
[
    new("2026-11-28", "ACME SUPPLIES", -125.40m, "INV-2041"),
    new("2026-11-29", "NORTHWIND FREIGHT", -980.00m, "INV-2042"),
    new("2026-11-30", "CONTOSO PACKAGING", -1200.00m, "INV-2043"),
    new("2026-11-30", "CONTOSO PACKAGING", -1200.00m, "INV-2043"),
    new("2026-11-30", "WIRE FEE", -35.00m, null)
];

List<LedgerEntry> ledger =
[
    new("2026-11-27", "Supplies Expense", 125.00m, "INV-2041"),
    new("2026-11-29", "Freight Expense", 980.00m, "INV-2042"),
    new("2026-11-30", "Packaging Expense", 1200.00m, "INV-2043"),
    new("2026-11-30", "Office Rent", 450.00m, "INV-2045")
];

#endregion

#region Deterministic Matching Rules

List<Break> breaks = [];

foreach (IGrouping<string?, StatementLine> group in statement.GroupBy(s => s.Reference))
{
    List<StatementLine> lines = group.ToList();
    LedgerEntry? entry = group.Key is null ? null : ledger.FirstOrDefault(l => l.Reference == group.Key);

    if (entry is null)
    {
        foreach (StatementLine line in lines)
        {
            breaks.Add(new Break("Missing in ledger", [line], null));
        }
    }
    else if (lines.Count > 1)
    {
        breaks.Add(new Break("Possible duplicate payment", lines, entry));
    }
    else if (Math.Abs(lines[0].Amount) != entry.Amount)
    {
        breaks.Add(new Break("Amount difference", [lines[0]], entry));
    }
}

foreach (LedgerEntry entry in ledger.Where(l => statement.All(s => s.Reference != l.Reference)))
{
    breaks.Add(new Break("Missing on bank statement", [], entry));
}

#endregion

#region Display

AnsiConsole.Write(new Rule($"[bold]ABACUS reconciliation[/] [grey](model provider: {Markup.Escape(provider)})[/]"));

Table statementTable = new Table().Title("[bold]Bank statement[/]").AddColumns("Date", "Description", "Amount", "Ref");
foreach (StatementLine s in statement)
{
    statementTable.AddRow(s.Date, Markup.Escape(s.Description), s.Amount.ToString("N2"), s.Reference ?? "-");
}

Table ledgerTable = new Table().Title("[bold]Ledger[/]").AddColumns("Date", "Account", "Amount", "Ref");
foreach (LedgerEntry l in ledger)
{
    ledgerTable.AddRow(l.Date, Markup.Escape(l.Account), l.Amount.ToString("N2"), l.Reference ?? "-");
}

AnsiConsole.Write(new Columns(statementTable, ledgerTable));

Table breakTable = new Table().Title($"[bold yellow]{breaks.Count} breaks found by the matcher[/]").AddColumns("Break", "Ref");
foreach (Break b in breaks)
{
    breakTable.AddRow($"[yellow]{Markup.Escape(b.Kind)}[/]", b.Lines.FirstOrDefault()?.Reference ?? b.Entry?.Reference ?? "-");
}

AnsiConsole.Write(breakTable);

#endregion

#region Agent Explanation

foreach (Break b in breaks)
{
    if (pause)
    {
        AnsiConsole.MarkupLine("[grey]Press any key for the next explanation...[/]");
        Console.ReadKey(intercept: true);
    }
    string statementText = b.Lines.Count == 0
        ? "none"
        : string.Join("; ", b.Lines.Select(DescribeLine));

    string prompt = $"""
        Break type: {b.Kind}
        Bank statement lines ({b.Lines.Count}): {statementText}
        Ledger entry: {DescribeEntry(b.Entry)}
        """;

    string answer = await AnsiConsole.Status().StartAsync($"Asking {provider}...", async _ =>
    {
        try
        {
            return (await agent.RunAsync(prompt)).ToString();
        }
        catch (Exception ex)
        {
            return $"Agent call failed: {ex.Message}";
        }
    });

    string title = $"{b.Kind}: {b.Lines.FirstOrDefault()?.Reference ?? b.Entry?.Reference ?? "no reference"}";
    AnsiConsole.Write(new Panel(new Text(answer.Trim())).Header(Markup.Escape(title)).Expand());
}

#endregion

#region Helpers

static string DescribeLine(StatementLine s)
{
    return $"{s.Date}, \"{s.Description}\", {s.Amount:N2} USD, ref {s.Reference ?? "none"}";
}

static string DescribeEntry(LedgerEntry? l)
{
    return l is null ? "none" : $"{l.Date}, {l.Account}, {l.Amount:N2} USD, ref {l.Reference ?? "none"}";
}

static IChatClient CreateOpenAiCompatibleChatClient(string endpoint, string apiKey, string model)
{
    OpenAIClient client = new(
        new ApiKeyCredential(apiKey),
        new OpenAIClientOptions { Endpoint = new Uri(endpoint) });

    return client.GetChatClient(model).AsIChatClient();
}

#endregion

internal record StatementLine(string Date, string Description, decimal Amount, string? Reference);
internal record LedgerEntry(string Date, string Account, decimal Amount, string? Reference);
internal record Break(string Kind, IReadOnlyList<StatementLine> Lines, LedgerEntry? Entry);
