 using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace VotingSystem.CSharp.Models
{
    public class Voter
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Cnic { get; set; } = string.Empty; 
        public string Department { get; set; } = "General";
        public string ElectionId { get; set; } = string.Empty;
        public bool HasVoted { get; set; } = false; 

        public string? VotedCandidateName { get; set; }
        public DateTime? VoteTimestamp { get; set; }

        // --- NEW FIELD FOR THE CHAIN ---
        public string? TransactionHash { get; set; } // The Blockchain Receipt
    }
}