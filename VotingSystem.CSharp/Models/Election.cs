 using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace VotingSystem.CSharp.Models
{
    public class Election
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = "general"; // presidential, departmental, general
        public string Officer { get; set; } = string.Empty;
        public bool IsActive { get; set; } = false;
        public List<Candidate> Candidates { get; set; } = new();
    }
    
    public class Candidate
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; } = ObjectId.GenerateNewId().ToString();
        public string Name { get; set; } = string.Empty;
        public string Party { get; set; } = string.Empty;
        
        // CHANGED: int -> double to support weighted votes (e.g., 0.175)
        public double Votes { get; set; } = 0.0;
    }
}