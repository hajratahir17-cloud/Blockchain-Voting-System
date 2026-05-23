using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using VotingSystem.CSharp.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IMongoCollection<Voter> _voters;
    private readonly IMongoCollection<Election> _elections;

    public DashboardController(IConfiguration config)
    {
        var client = new MongoClient(config["VotingDatabase:ConnectionString"]);
        var database = client.GetDatabase(config["VotingDatabase:DatabaseName"]);
        _voters = database.GetCollection<Voter>("Voters");
        _elections = database.GetCollection<Election>("Elections");
    }

    // This is the new, smart endpoint for the voter dashboard.
    [HttpGet("voter")]
    public async Task<ActionResult<List<Election>>> GetVoterDashboard([FromQuery] string voterEmail)
    {
        if (string.IsNullOrEmpty(voterEmail))
        {
            return BadRequest("Voter email is required.");
        }

        // 1. Find all election IDs the voter is registered for.
        var filter = Builders<Voter>.Filter.Eq(v => v.Email, voterEmail.ToLower().Trim());
        var voterRegistrations = await _voters.Find(filter).Project(v => v.ElectionId).ToListAsync();
        
        if (voterRegistrations == null || !voterRegistrations.Any())
        {
            return Ok(new List<Election>()); // Return empty list if voter is not registered for any election
        }

        // 2. Find all elections that match those IDs AND are currently active.
        var electionFilter = Builders<Election>.Filter.In(e => e.Id, voterRegistrations) &
                             Builders<Election>.Filter.Eq(e => e.IsActive, true);
        
        var availableElections = await _elections.Find(electionFilter).ToListAsync();

        // 3. Return only the elections the voter is eligible for.
        return Ok(availableElections);
    }
}   