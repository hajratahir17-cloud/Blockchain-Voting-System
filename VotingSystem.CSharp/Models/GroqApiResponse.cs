 using System.Collections.Generic;
using System.Text.Json.Serialization; 

namespace VotingSystem.CSharp.Models
{
    // --- Request Body ---
    public class GroqRequest
    {
        [JsonPropertyName("messages")]
        public List<GroqMessage> Messages { get; set; } = new();

        [JsonPropertyName("model")]
        public string Model { get; set; } = "llama-3.3-70b-versatile"; 
    }

    public class GroqMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }

    // --- Response Body ---
    public class GroqResponse
    {
        [JsonPropertyName("choices")]
        public List<GroqChoice> Choices { get; set; } = new();
    }

    public class GroqChoice
    {
        [JsonPropertyName("message")]
        public GroqMessage Message { get; set; } = new();
    }
} 