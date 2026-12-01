using Anthropic;
using Microsoft.Agents.AI;
using Microsoft.Extensions.Configuration;

// Initialize the console app
IConfigurationRoot config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .Build();

string? apiKey = config["Anthropic:ApiKey"];

if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("Anthropic:ApiKey not found in user secrets.");
    return;
}


// Select the Model and Initialize Agent
const string ClaudeModel = "claude-haiku-4-5";

AnthropicClient client = new() {ApiKey = apiKey};

AIAgent agent = client.AsAIAgent(
    model: ClaudeModel,
    name: "ABACUSAssistant",
    instructions: "You explain why a bank statement line doesn't match a ledger entry. Be specific and cite the fields.");


// Select a random Display Name
List<string> userName = ["Matthew", "Bob", "Alice"];
string displayName = userName[Random.Shared.Next(userName.Count)];

// Output to User and User Question
const string question = """
                        Statement line: 2026-11-28, "ACME SUPPLIES", -125.40 USD, ref INV-2041
                        Ledger entry:   2026-11-27, Supplies Expense, 125.00 USD, ref INV-2041
                        Why don't these match?
                        """;
    
Console.WriteLine($" Hello there {displayName}!");

try
{ 
    Console.WriteLine(await agent.RunAsync(question));
}
catch (Exception ex)
{ 
    Console.WriteLine($"Agent call failed: {ex.Message}");
}
    
    