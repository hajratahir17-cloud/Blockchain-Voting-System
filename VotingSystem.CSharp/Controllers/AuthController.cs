 using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using VotingSystem.CSharp.Models;
using VotingSystem.CSharp.Services; 
using System.Security.Cryptography; 
using BCrypt.Net;
using User = VotingSystem.CSharp.Models.User; 

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IMongoCollection<User> _users;
    private readonly IConfiguration _config;
    private static readonly Dictionary<string, int> OtpVault = new(); 

    public AuthController(IConfiguration config)
    {
        _config = config;
        var client = new MongoClient(config["VotingDatabase:ConnectionString"]);
        var database = client.GetDatabase(config["VotingDatabase:DatabaseName"]);
        _users = database.GetCollection<User>("Users");
    }

    [HttpPost("signup")]
    public async Task<IActionResult> Signup([FromBody] SignupRequestModel model)
    {
        try
        {
            // Normalize input email (lowercase, remove spaces) to ensure accurate matching
            string inputEmail = model.Email.ToLower().Trim();

            // --- 1. ADMIN (OFFICER) RESTRICTION ---
            if (model.Role == "officer")
            {
                // Get allowed email from config
                string allowedAdmin = _config["Security:AllowedAdminEmail"]?.ToLower().Trim();

                // Check if the input email matches the hardcoded one
                if (inputEmail != allowedAdmin)
                {
                    // SECURE RESPONSE: Don't reveal the real email.
                    return BadRequest(new { success = false, message = "Access Denied: Your email is not authorized for the Officer role." });
                }

                // Check Secret Code
                string correctCode = _config["Security:AdminSecret"];
                if (string.IsNullOrEmpty(correctCode)) return StatusCode(500, new { success = false, message = "Server security misconfiguration." });
                if (model.SecretCode != correctCode) return BadRequest(new { success = false, message = "Invalid Admin Secret Code." });
            }

            // --- 2. AUDITOR RESTRICTION ---
            if (model.Role == "auditor")
            {
                // Get allowed email from config
                string allowedAuditor = _config["Security:AllowedAuditorEmail"]?.ToLower().Trim();

                // Check if the input email matches the hardcoded one
                if (inputEmail != allowedAuditor)
                {
                    // SECURE RESPONSE: Don't reveal the real email.
                    return BadRequest(new { success = false, message = "Access Denied: Your email is not authorized for the Auditor role." });
                }

                // Check Secret Code
                string correctCode = _config["Security:AdminSecret"];
                if (string.IsNullOrEmpty(correctCode)) return StatusCode(500, new { success = false, message = "Server security misconfiguration." });
                if (model.SecretCode != correctCode) return BadRequest(new { success = false, message = "Invalid Secret Code." });
            }

            // --- PROCEED WITH REGISTRATION ---
            // We use the manually entered Name, CNIC, and Password from the model.
            var user = new User
            {
                Name = model.Name,
                Email = inputEmail, 
                Cnic = model.Cnic,
                Role = model.Role,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password)
            };

            await _users.InsertOneAsync(user);
            
            // Generate OTP
            int otp = RandomNumberGenerator.GetInt32(100000, 999999);
            OtpVault[user.Email] = otp;

            // --- MANUAL HASH LOGGING ---
            string otpHash = ManualSha256.ComputeHash(otp.ToString());
            Console.WriteLine($"\n[SECURITY] OTP: {otp} | Hash (Manual Algo): {otpHash}\n");
            
             return Ok(new { success = true, debugOtp = otp });        }
        catch (MongoWriteException)
        {
            return BadRequest(new { success = false, message = "Email or CNIC already exists." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[FATAL] SIGNUP ERROR: {ex.ToString()}");
            return StatusCode(500, new { success = false, message = "Internal error." });
        }
    }
    
    [HttpPost("login-step-1")]
    public async Task<IActionResult> LoginInit([FromBody] Dictionary<string, string> credentials)
    {
        var user = await _users.Find(u => u.Email == credentials["email"].ToLower() && u.Cnic == credentials["cnic"]).FirstOrDefaultAsync();

        if (user == null || !BCrypt.Net.BCrypt.Verify(credentials["password"], user.PasswordHash))
        {
            return Unauthorized(new { success = false, message = "Credentials Invalid" });
        }

        // Generate OTP
        int otp = RandomNumberGenerator.GetInt32(100000, 999999);
        OtpVault[user.Email] = otp;

        string otpHash = ManualSha256.ComputeHash(otp.ToString());
        Console.WriteLine($"\n[SECURITY] OTP: {otp} | Hash (Manual Algo): {otpHash}\n");

         return Ok(new { success = true, debugOtp = otp });
    }
    
    [HttpPost("verify-hash")]
    public async Task<IActionResult> VerifyHash([FromBody] Dictionary<string, string> verification)
    {
        var email = verification["email"].ToLower();
        if (OtpVault.TryGetValue(email, out var storedOtp) && storedOtp.ToString() == verification["otp"])
        {
            var user = await _users.Find(u => u.Email == email).FirstOrDefaultAsync();
            OtpVault.Remove(email);
            return Ok(new { success = true, user = new { Id = user.Id, user.Name, user.Email, user.Role, user.Cnic } });
        }

        return Unauthorized(new { success = false, message = "Invalid Security Hash" });
    }
}