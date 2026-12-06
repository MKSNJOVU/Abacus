using System.ClientModel;
using Anthropic;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

// Initialize the console app
IConfigurationRoot config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddCommandLine(args)
    .Build();

string? provider = config["Llm:Provider"] ?? "Claude";

#region Model and Instruction Constants
const string ClaudeModel = "claude-haiku-4-5";
const string GeminiModel = "gemini-3.8-flash";
const string AgentName = "ABACUSReconciliationAgent";
const string Instructions = "You explain why a bank statement line doesn't match a ledger entry. Be specific and cite the fields.";
#endregion

#region Model Initialization

string? apiKey = provider switch
{
    "Claude" => config["Anthropic:ApiKey"],
    "Gemini" => config["Gemini:ApiKey"],
    _ => null
};

if (string.IsNullOrWhiteSpace(provider))
{
    Console.WriteLine($"No AI APIKey found in user secrets for provider:'{provider}'.");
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

#region UserName and Question

// Select a random Display Name
List<string> userName = ["Matthew", "Bob", "Alice"];
string displayName = userName[Random.Shared.Next(userName.Count)];

// Output to User and User Question
const string Question = """
                        Statement line: 2026-11-28, "ACME SUPPLIES", -125.40 USD, ref INV-2041
                        Ledger entry:   2026-11-27, Supplies Expense, 125.00 USD, ref INV-2041
                        Why don't these match?
                        """;
#endregion

#region Methods

Console.WriteLine($" Hello there {displayName}!");
Console.WriteLine($"[{provider}]");

try
{
    Console.WriteLine(await agent.RunAsync(Question));
}
catch (Exception ex)
{
    Console.WriteLine($"Agent call failed: {ex.Message}");
}
#endregion

#region Chat Client Helper
static IChatClient CreateOpenAiCompatibleChatClient(string endpoint, string apiKey, string model)
{
    OpenAIClient client = new(
        new ApiKeyCredential(apiKey),
        new OpenAIClientOptions { Endpoint = new Uri(endpoint) });

    return client.GetChatClient(model).AsIChatClient();
}
#endregion
