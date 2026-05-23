 using Microsoft.AspNetCore.Mvc;
using VotingSystem.CSharp.Models;
using RestSharp;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using MongoDB.Driver;

[ApiController]
[Route("api/chatbot")]
public class ChatbotController : ControllerBase
{
    private readonly string _groqApiKey;
    private readonly IMongoCollection<Election> _elections;
    private readonly IMongoCollection<Voter> _voters; 

    public ChatbotController(IConfiguration config)
    {
        _groqApiKey = config["ApiKeys:Groq"] ?? "";
        
        var client = new MongoClient(config["VotingDatabase:ConnectionString"]);
        var database = client.GetDatabase(config["VotingDatabase:DatabaseName"]);
        _elections = database.GetCollection<Election>("Elections");
        _voters = database.GetCollection<Voter>("Voters");

        // Log to confirm startup
        Console.WriteLine("----------------------------------------------------------------");
        if (string.IsNullOrEmpty(_groqApiKey) || _groqApiKey.Contains("YOUR_"))
            Console.WriteLine("❌ [CHATBOT WARNING]: Groq API Key is MISSING in .env");
        else
            Console.WriteLine($"✅ [CHATBOT]: API Key loaded.");
        Console.WriteLine("----------------------------------------------------------------");
    }

    // --- 1. SPECIFIC QUESTIONS FOR EACH PAGE ---
    [HttpGet("suggestions")]
    public IActionResult GetSuggestions([FromQuery] string page)
    {
        var suggestions = new List<string>();
        
        switch (page?.ToLower())
        {
            case "login": 
                suggestions = new List<string> { 
                    "How do I create a new account?", 
                     "What is the Admin Secret Code?", 
                    "Why is my CNIC showing invalid?", 
                    "Is the voting system currently live?", 
                    "Who is eligible to log in?" 
                }; break;

            case "signup": 
                suggestions = new List<string> { 
                    "Do I need a specific CNIC to vote?", 
                    "What is the difference between Voter and Officer?", 
                    "Is my data stored on the blockchain?", 
                    "What happens if I lose my password?", 
                    "Can I register multiple times?", 
                    "I get an error 'CNIC exists'." 
                }; break;

            case "voter_dashboard":
                suggestions = new List<string> { 
                    "Which elections are currently active?", 
                    "Have I cast my vote yet?", 
                    "Is my identity anonymous?", 
                    "Where can I see live results?", 
                    "Can I change my vote later?", 
                    "How do I log out securely?" 
                }; break;

            
           
            case "admin_dashboard": 
                suggestions = new List<string> { 
                    "Show System Health Report.", 
                    "How many elections are active?", 
                    "How do I delete an old election?", 
                    "How many total voters are registered?", 
                    "How to manage the voter registry?", 
                    "Is the Ethereum node synced?" 
                }; break;

            case "auditor_console": 
                suggestions = new List<string> { 
                    "Verify the latest block hash.", 
                    "Show the immutable ledger.", 
                    "Check for data tampering.", 
                    "How does Re-Tally work?", 
                    "Export audit logs.", 
                    "Are there any security anomalies?" 
                }; break;

            default: 
                suggestions = new List<string> { 
                    "What is this voting system?", 
                    "Is the blockchain currently active?", 
                    "How do I contact support?", 
                    "What technology is used here?", 
                    "Is this a government system?" 
                }; break;
        }
        return Ok(new { suggestions });
    }

    // --- 2. INTELLIGENT ANSWERING LOGIC ---
    [HttpPost("ask")]
    public async Task<IActionResult> AskChatbot([FromBody] ChatbotRequest payload)
    {
        Console.WriteLine($"\n📩 [INCOMING] Page: {payload.Page} | Q: {payload.Question}");

        if (string.IsNullOrEmpty(_groqApiKey) || _groqApiKey.Contains("YOUR_"))
            return Ok(new { answer = "Please configure the Groq API Key." });

        string page = payload.Page?.ToLower() ?? "home";
        string dbContext = "";
        string strictInstructions = "";

        switch (page)
        {
            case "login":
            case "signup":
                // UPDATED: Now allows Basic System Info access
                Console.WriteLine("🔍 [CHATBOT]: Fetching System Status for Auth Page...");
                dbContext = await GetBasicElectionInfo(); 
                strictInstructions = "CONTEXT: Authentication Page. ALLOWED: Registration, Login help, General System Status (active elections). FORBIDDEN: Specific voter private data.";
                break;

            case "voter_dashboard":
            case "cast_vote":
                // Voter sees their personal data + basic info
                Console.WriteLine($"🔍 [CHATBOT]: Fetching history for {payload.UserEmail}...");
                var personalData = await GetVoterPersonalData(payload.UserEmail);
                var systemData = await GetBasicElectionInfo();
                dbContext = personalData + "\n" + systemData;
                strictInstructions = "CONTEXT: Voter Dashboard. ALLOWED: User's voting status, active election info, security. FORBIDDEN: Admin tasks.";
                break;

            case "live_results":
                Console.WriteLine("🔍 [CHATBOT]: Fetching FULL Tally Data...");
                dbContext = await GetFullResultsData(); 
                strictInstructions = "CONTEXT: Live Results. ALLOWED: Winning status, exact vote counts, margins. SOURCE: Use [LIVE DATA].";
                break;

            case "admin_dashboard":
            case "createelection":
                Console.WriteLine("🔍 [CHATBOT]: Fetching Admin Stats...");
                dbContext = await GetAdminStats();
                strictInstructions = "CONTEXT: Admin Dashboard. ALLOWED: System health, total user counts, active election management.";
                break;

            case "auditor_console":
                strictInstructions = "CONTEXT: Auditor Area. ALLOWED: Hashing, Ledger, Verification, Security. TONE: Technical.";
                break;

            default:
                strictInstructions = "Answer general questions about the voting system architecture.";
                break;
        }

        string systemPrompt = $@"
            You are 'Sentinel', the Blockchain Voting AI.
            Current Page: {page}
            User Email: {payload.UserEmail}
            
            [STRICT RULES]:
            {strictInstructions}
            - Use [LIVE DATABASE SNAPSHOT] to answer specific questions.
            - If the question is not on the list but relevant to the page, ANSWER IT.
            - Be concise.

            [LIVE DATABASE SNAPSHOT]:
            {dbContext}

            [GENERAL KNOWLEDGE]:
            - Stack: .NET 8, MongoDB, Ethereum Sepolia.
            - Security: SHA-3 Hashing.
            
            Answer in 2 sentences.
        ";

        try
        {
            var client = new RestClient("https://api.groq.com/openai/v1/");
            var request = new RestRequest("chat/completions", Method.Post);
            request.AddHeader("Authorization", $"Bearer {_groqApiKey}");
            request.AddHeader("Content-Type", "application/json");

            var apiRequestBody = new GroqRequest
            {
                Messages = new List<GroqMessage> { 
                    new GroqMessage { Role = "system", Content = systemPrompt }, 
                    new GroqMessage { Role = "user", Content = payload.Question } 
                },
                Model = "llama-3.3-70b-versatile" 
            };

            request.AddJsonBody(apiRequestBody);
            var response = await client.ExecuteAsync<GroqResponse>(request);

            if (response.IsSuccessful && response.Data?.Choices.Any() == true)
                return Ok(new { answer = response.Data.Choices.First().Message.Content });
            
            Console.WriteLine($"❌ [GROQ ERROR]: {response.Content}");
            return Ok(new { answer = "My neural link is fluctuating. Please try again." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔥 [EXCEPTION]: {ex.Message}");
            return Ok(new { answer = "Internal Server Error." });
        }
    }

    // --- DB HELPERS ---
    private async Task<string> GetBasicElectionInfo()
    {
        try {
            var activeElections = await _elections.Find(e => e.IsActive == true).ToListAsync();
            var sb = new StringBuilder();
            sb.AppendLine($"System Status: {activeElections.Count} Active Elections.");
            foreach (var e in activeElections) sb.AppendLine($"- {e.Title} (Type: {e.Type})");
            return sb.ToString();
        } catch { return "Db Error"; }
    }

    private async Task<string> GetVoterPersonalData(string email)
    {
        if (string.IsNullOrEmpty(email)) return "User not logged in.";
        var voter = await _voters.Find(v => v.Email == email.Trim().ToLower()).FirstOrDefaultAsync();
        if (voter != null)
        {
            return $"[USER DATA]: Name: {voter.Name}, HasVoted: {voter.HasVoted}, Candidate: {voter.VotedCandidateName ?? "None"}";
        }
        return "[USER DATA]: User not found.";
    }

    private async Task<string> GetFullResultsData()
    {
        try {
            var activeElections = await _elections.Find(e => e.IsActive == true).ToListAsync();
            var sb = new StringBuilder();
            if (!activeElections.Any()) return "No active elections.";
            foreach (var e in activeElections)
            {
                sb.AppendLine($"Election: {e.Title}");
                var sorted = e.Candidates.OrderByDescending(c => c.Votes).ToList();
                foreach (var c in sorted) sb.Append($"[{c.Name}: {c.Votes:F2}] ");
                sb.AppendLine();
            }
            return sb.ToString();
        } catch { return "Db Error"; }
    }

    private async Task<string> GetAdminStats()
    {
         try {
            long totalVoters = await _voters.CountDocumentsAsync(v => true);
            long activeElections = await _elections.CountDocumentsAsync(e => e.IsActive == true);
            return $"Total Voters: {totalVoters}, Active Elections: {activeElections}";
        } catch { return "Db Error"; }
    }
}

public class ChatbotRequest
{
    public string Question { get; set; } = string.Empty;
    public string Role { get; set; } = "Guest";
    public string Page { get; set; } = "home";
    public string UserEmail { get; set; } = "";
}