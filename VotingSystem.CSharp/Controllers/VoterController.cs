 using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using VotingSystem.CSharp.Models;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text; 
using System.Threading.Tasks;

[ApiController]
[Route("api/voters")]
public class VoterController : ControllerBase
{
    private readonly IMongoCollection<Voter> _voters;
    private readonly string _newsApiKey;

    public VoterController(IConfiguration config)
    {
        var client = new MongoClient(config["VotingDatabase:ConnectionString"]);
        var database = client.GetDatabase(config["VotingDatabase:DatabaseName"]);
        _voters = database.GetCollection<Voter>("Voters");
        _newsApiKey = config["ApiKeys:NewsApi"] ?? throw new ArgumentNullException("NewsApi key is missing from configuration");
    }

    [HttpGet("details")]
    public async Task<ActionResult<Voter>> GetVoterDetails([FromQuery] string email)
    {
        var voter = await _voters.Find(v => v.Email == email.ToLower().Trim()).FirstOrDefaultAsync();
        if (voter == null) return NotFound();
        return voter;
    }

    [HttpGet("download/{electionId}")]
    public async Task<IActionResult> DownloadVoterManifest(string electionId)
    {
        var voters = await _voters.Find(v => v.ElectionId == electionId).ToListAsync();
        if (voters == null || !voters.Any()) return NotFound("No voters found.");

        var csvBuilder = new StringBuilder();
        csvBuilder.AppendLine("Name,Email,CNIC,Department");
        foreach (var voter in voters) csvBuilder.AppendLine($"{voter.Name},{voter.Email},{voter.Cnic},{voter.Department}");
        
        var fileBytes = Encoding.UTF8.GetBytes(csvBuilder.ToString());
        return File(fileBytes, "text/csv", $"voter-manifest-{electionId}.csv");
    }

    [HttpGet("list/{electionId}")]
    public async Task<ActionResult> GetVotersForElection(string electionId)
    {
        var voters = await _voters.Find(v => v.ElectionId == electionId).ToListAsync();
        return Ok(new { success = true, voters });
    }

    [HttpGet("count/{electionId}")]
    public async Task<ActionResult> GetVoterCount(string electionId)
    {
        var count = await _voters.CountDocumentsAsync(v => v.ElectionId == electionId);
        return Ok(new { success = true, count });
    }

    // --- UPDATED GENERATOR LOGIC ---
    [HttpGet("fetch-internet-registry/{electionId}")]
    public async Task<ActionResult> FetchVotersByType(string electionId, [FromQuery] string type)
    {
        List<Voter> newVoters;
        
        // 1. Check Election Type
        string electionType = type?.ToLower() ?? "general";

        if (electionType == "presidential")
        {
            // USE PAKISTANI ELECTORAL COLLEGE GENERATOR
            newVoters = GeneratePakistaniElectoralCollege(electionId);
        }
        else if (electionType == "departmental")
        {
            // USE STATIC DEPARTMENT LIST
            newVoters = GenerateDepartmentalVoters(electionId);
        }
        else
        {
            // GENERAL: USE NEWS API (Random Public)
            newVoters = await FetchRealVotersFromNewsApi(electionId, "bbc-news,reuters");
        }

        if (newVoters == null || !newVoters.Any())
        {
            return Ok(new { success = false, message = "Could not generate or fetch any voters for this election type." });
        }
        
        await _voters.DeleteManyAsync(v => v.ElectionId == electionId);
        await _voters.InsertManyAsync(newVoters);
        return Ok(new { success = true, voters = newVoters });
    }

    // --- HELPER: PAKISTANI ELECTORAL COLLEGE ---
    private List<Voter> GeneratePakistaniElectoralCollege(string electionId)
    {
        var voters = new List<Voter>();

        // 1. National Assembly (Weight = 1)
        for(int i=1; i<=10; i++) voters.Add(new Voter { Name = $"MNA Member {i}", Email = $"mna.{i}@na.gov.pk", Cnic = GenerateRandomCnic(), Department = "National Assembly", ElectionId = electionId });

        // 2. Senate (Weight = 1)
        for(int i=1; i<=5; i++) voters.Add(new Voter { Name = $"Senator {i}", Email = $"senator.{i}@senate.gov.pk", Cnic = GenerateRandomCnic(), Department = "Senate", ElectionId = electionId });

        // 3. Punjab Assembly (Weight = 65/371 = 0.175)
        for(int i=1; i<=5; i++) voters.Add(new Voter { Name = $"MPA Punjab {i}", Email = $"mpa.{i}@punjab.gov.pk", Cnic = GenerateRandomCnic(), Department = "Punjab Assembly", ElectionId = electionId });

        // 4. Sindh Assembly (Weight = 65/168 = 0.38)
        for(int i=1; i<=5; i++) voters.Add(new Voter { Name = $"MPA Sindh {i}", Email = $"mpa.{i}@sindh.gov.pk", Cnic = GenerateRandomCnic(), Department = "Sindh Assembly", ElectionId = electionId });

        // 5. KPK Assembly (Weight = 65/124 = 0.52)
        for(int i=1; i<=5; i++) voters.Add(new Voter { Name = $"MPA KPK {i}", Email = $"mpa.{i}@kp.gov.pk", Cnic = GenerateRandomCnic(), Department = "KPK Assembly", ElectionId = electionId });

        // 6. Balochistan Assembly (Weight = 1)
        for(int i=1; i<=5; i++) voters.Add(new Voter { Name = $"MPA Balochistan {i}", Email = $"mpa.{i}@balochistan.gov.pk", Cnic = GenerateRandomCnic(), Department = "Balochistan Assembly", ElectionId = electionId });

        return voters;
    }

    private async Task<List<Voter>> FetchRealVotersFromNewsApi(string electionId, string sources)
    {
        if (string.IsNullOrEmpty(_newsApiKey) || _newsApiKey.Contains("YOUR_")) return new List<Voter>();
        try
        {
            var client = new RestClient("https://newsapi.org/v2/");
            var request = new RestRequest($"top-headlines?sources={sources}&pageSize=50&apiKey={_newsApiKey}", Method.Get);
            var response = await client.ExecuteAsync<NewsApiResponse>(request);
            if (!response.IsSuccessful || response.Data == null) return new List<Voter>();

            return response.Data.Articles
                .Where(a => !string.IsNullOrEmpty(a.Author) && !a.Author.Contains("[") && a.Author.Length < 25)
                .Select(a => new Voter { Name = a.Author, Email = $"{a.Author.ToLower().Replace(" ", ".")}@securevote.com", Cnic = GenerateRandomCnic(), ElectionId = electionId, Department = "General Public" })
                .GroupBy(v => v.Name).Select(g => g.First()).Take(20).ToList();
        }
        catch { return new List<Voter>(); }
    }

    private List<Voter> GenerateDepartmentalVoters(string electionId)
    {
        return new List<Voter>
        {
            new Voter { Name = "John Smith (CS)", Email = "john.smith@university.edu", Cnic = GenerateRandomCnic(), ElectionId = electionId, Department = "Computer Science" },
            new Voter { Name = "Emily White (CS)", Email = "emily.white@university.edu", Cnic = GenerateRandomCnic(), ElectionId = electionId, Department = "Computer Science" },
            new Voter { Name = "David Green (Biz)", Email = "david.green@university.edu", Cnic = GenerateRandomCnic(), ElectionId = electionId, Department = "Business" }
        };
    }

    private string GenerateRandomCnic()
    {
        var random = new Random();
        return $"{random.Next(10000, 99999):00000}-{random.Next(1000000, 9999999):0000000}-{random.Next(1, 9)}";
    }
}