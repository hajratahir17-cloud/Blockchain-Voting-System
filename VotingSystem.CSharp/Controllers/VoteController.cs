 using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using VotingSystem.CSharp.Models;
using VotingSystem.CSharp.Services;
using System.Linq;

[ApiController]
[Route("api/votes")]
public class VoteController : ControllerBase
{
    private readonly IMongoCollection<Voter> _voters;
    private readonly IMongoCollection<Election> _elections;
    private readonly BlockchainService _blockchainService;

    public VoteController(IConfiguration config, BlockchainService blockchainService)
    {
        var client = new MongoClient(config["VotingDatabase:ConnectionString"]);
        var database = client.GetDatabase(config["VotingDatabase:DatabaseName"]);
        _voters = database.GetCollection<Voter>("Voters");
        _elections = database.GetCollection<Election>("Elections");
        _blockchainService = blockchainService;
    }

    [HttpPost("add-vote")]
    public async Task<IActionResult> AddVote([FromBody] VoteRequest payload)
    {
        // 1. VALIDATION: Check if voter exists and hasn't voted yet
        var voterFilter = Builders<Voter>.Filter.And(
            Builders<Voter>.Filter.Eq(v => v.ElectionId, payload.ElectionId),
            Builders<Voter>.Filter.Eq(v => v.Email, payload.VoterEmail)
        );
        var voter = await _voters.Find(voterFilter).FirstOrDefaultAsync();

        if (voter == null || voter.HasVoted)
        {
            return BadRequest(new { success = false, message = "Voter not found or has already voted." });
        }

        // 2. BLOCKCHAIN ANCHORING
        // This generates the C# Hash (SHA-3) inside the service and sends it to Ethereum.
        string txHash;
        try
        {
            txHash = await _blockchainService.AnchorDataAsync(payload.ElectionId, payload.VoterEmail, payload.CandidateId);
        }
        catch (Exception)
        {
            // If the hash cannot be anchored, we STOP the vote to ensure integrity.
            return StatusCode(500, new { success = false, message = "Blockchain connection failed. Vote cancelled." });
        }
        
        // 3. DATABASE UPDATE (Election Counts)
        var electionFilter = Builders<Election>.Filter.Eq(e => e.Id, payload.ElectionId);
        var election = await _elections.Find(electionFilter).FirstOrDefaultAsync();
        string candidateName = "Unknown";

        if (election != null)
        {
            var candidateToUpdate = election.Candidates.FirstOrDefault(c => c.Id == payload.CandidateId);
            if (candidateToUpdate != null)
            {
                candidateName = candidateToUpdate.Name;
                
                // --- PAKISTAN PRESIDENTIAL ELECTION LOGIC ---
                double voteWeight = 1.0; // Default for General/Departmental

                if (election.Type.ToLower() == "presidential")
                {
                    // Formula: (65 / Total Members in Assembly)
                    switch (voter.Department)
                    {
                        case "National Assembly":
                        case "Senate":
                        case "Balochistan Assembly": // Smallest assembly (65 seats)
                            voteWeight = 1.0;
                            break;
                        case "Punjab Assembly":
                            voteWeight = 65.0 / 371.0; // ~0.175
                            break;
                        case "Sindh Assembly":
                            voteWeight = 65.0 / 168.0; // ~0.386
                            break;
                        case "KPK Assembly":
                            voteWeight = 65.0 / 124.0; // ~0.524
                            break;
                        default:
                            voteWeight = 1.0; // Fallback
                            break;
                    }
                }
                
                candidateToUpdate.Votes += voteWeight;
                await _elections.ReplaceOneAsync(electionFilter, election);
            }
        }

        // 4. DATABASE UPDATE (Voter Record)
        // We save the Candidate Name, Time, AND the Blockchain Hash here.
        var voterUpdate = Builders<Voter>.Update
            .Set(v => v.HasVoted, true)
            .Set(v => v.VotedCandidateName, candidateName)
            .Set(v => v.VoteTimestamp, DateTime.UtcNow)
            .Set(v => v.TransactionHash, txHash); // <--- Saving the Hash for the "Chain of Voters"

        await _voters.UpdateOneAsync(voterFilter, voterUpdate);

        return Ok(new { success = true, txHash });
    }
}

public class VoteRequest
{
    public string ElectionId { get; set; } = string.Empty;
    public string CandidateId { get; set; } = string.Empty;
    public string VoterEmail { get; set; } = string.Empty;
}