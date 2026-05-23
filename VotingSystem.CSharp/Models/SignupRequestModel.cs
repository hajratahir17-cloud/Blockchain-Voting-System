 namespace VotingSystem.CSharp.Models
{
    public class SignupRequestModel
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Cnic { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        
        // --- NEW FIELD FOR ADMIN CHECK ---
        public string SecretCode { get; set; } = string.Empty; 
    }
}