// This file defines the C# classes that match the JSON structure from NewsAPI.
 
namespace VotingSystem.CSharp.Models
{
     public class NewsApiResponse
    {
         public List<Article> Articles { get; set; } = new();
    }

     public class Article
    {
        public string? Author { get; set; }
    }
}