 using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using VotingSystem.CSharp.Models;
using MongoDB.Bson;
using System.Linq;

[ApiController]
[Route("api/elections")]
public class ElectionController : ControllerBase
{
    private readonly IMongoCollection<Election> _elections;
    private readonly IMongoCollection<Voter> _voters; 

    public ElectionController(IConfiguration config)
    {
        var client = new MongoClient(config["VotingDatabase:ConnectionString"]);
        var database = client.GetDatabase(config["VotingDatabase:DatabaseName"]);
        _elections = database.GetCollection<Election>("Elections");
        _voters = database.GetCollection<Voter>("Voters");
    }

    [HttpGet("results/{id}")]
    public async Task<ActionResult> GetElectionResults(string id)
    {
        if (id == "undefined" || !ObjectId.TryParse(id, out _))
        {
            return BadRequest(new { success = false, message = "Invalid Election ID format." });
        }

        var election = await _elections.Find(e => e.Id == id).FirstOrDefaultAsync();
        if (election == null) 
        {
            return NotFound(new { success = false, message = "Election not found." });
        }

        // Changed to use double sum because votes can be fractional
        var totalVotes = election.Candidates.Sum(c => c.Votes);

        var candidateResults = election.Candidates.Select(c => new 
        {
            id = c.Id, 
            name = c.Name,
            votes = Math.Round(c.Votes, 2), // Round for display (e.g., 34.56)
            percentage = totalVotes > 0 ? (c.Votes / totalVotes) * 100 : 0 
        }).OrderByDescending(c => c.votes).ToList();

        var results = new 
        {
            totalVotes = Math.Round(totalVotes, 2),
            candidates = candidateResults
        };

        return Ok(new { success = true, election, results });
    }

    [HttpGet]
    public async Task<List<Election>> GetAllElections()
    {
        return await _elections.Find(e => true).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Election>> GetElectionById(string id)
    {
        if (id == "undefined" || !ObjectId.TryParse(id, out _)) return BadRequest(new { success = false });
        var election = await _elections.Find(e => e.Id == id).FirstOrDefaultAsync();
        if (election == null) return NotFound();
        return election;
    }

    [HttpGet("status/active")]
    public async Task<List<Election>> GetActiveElections()
    {
        return await _elections.Find(e => e.IsActive == true).ToListAsync();
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateElection([FromBody] Election newElection)
    {
        await _elections.InsertOneAsync(newElection);
        return Ok(new { success = true, election = newElection });
    }

    [HttpPost("add-candidate")]
    public async Task<IActionResult> AddCandidate([FromBody] CandidateRequest payload)
    {
        var newCandidate = new Candidate 
        { 
            Id = ObjectId.GenerateNewId().ToString(),
            Name = payload.CandidateName, 
            Party = payload.Party 
        };

        var filter = Builders<Election>.Filter.Eq(e => e.Id, payload.ElectionId);
        var update = Builders<Election>.Update.Push(e => e.Candidates, newCandidate);
        var result = await _elections.UpdateOneAsync(filter, update);

        if (result.ModifiedCount > 0) return Ok(new { success = true });
        return NotFound();
    }

    [HttpPost("{id}/start")]
    public async Task<IActionResult> StartElection(string id)
    {
        var filter = Builders<Election>.Filter.Eq(e => e.Id, id);
        var update = Builders<Election>.Update.Set(e => e.IsActive, true);
        var result = await _elections.UpdateOneAsync(filter, update);

        if (result.ModifiedCount > 0) return Ok(new { success = true });
        return NotFound();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteElection(string id)
    {
        if (id == "undefined" || !ObjectId.TryParse(id, out _))
        {
            return BadRequest(new { success = false, message = "Invalid ID." });
        }
        var result = await _elections.DeleteOneAsync(e => e.Id == id);
        if (result.DeletedCount > 0)
        {
            await _voters.DeleteManyAsync(v => v.ElectionId == id);
            return Ok(new { success = true, message = "Election deleted." });
        }
        return NotFound(new { success = false, message = "Election not found." });
    }
}

public class CandidateRequest
{
    public string ElectionId { get; set; } = string.Empty;
    public string CandidateName { get; set; } = string.Empty;
    public string Party { get; set; } = string.Empty;
}