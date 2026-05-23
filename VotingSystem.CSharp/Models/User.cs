 using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace VotingSystem.CSharp.Models
{
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Cnic { get; set; } = string.Empty; // Primary ID
        public string PasswordHash { get; set; } = string.Empty; // Hashed password
        public string Role { get; set; } = "voter"; // voter, officer, auditor
    }
}