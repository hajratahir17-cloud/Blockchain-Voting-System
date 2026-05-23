 using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using DotNetEnv; 
using VotingSystem.CSharp.Services; 

// 1. Load the .env file from the root folder
DotNetEnv.Env.Load(Path.Combine(Directory.GetCurrentDirectory(), "..", ".env"));

var builder = WebApplication.CreateBuilder(args);

// 2. Map .env keys to C# Configuration
builder.Configuration["VotingDatabase:ConnectionString"] = Env.GetString("MONGO_URI");
builder.Configuration["ApiKeys:NewsApi"] = Env.GetString("API_KEY_1");
builder.Configuration["ApiKeys:Groq"] = Env.GetString("GROQ_API_KEY");
builder.Configuration["Blockchain:RpcUrl"] = Env.GetString("RPC_URL");
builder.Configuration["Blockchain:PrivateKey"] = Env.GetString("PRIVATE_KEY");
builder.Configuration["Blockchain:ContractAddress"] = Env.GetString("CONTRACT_ADDRESS");
builder.Configuration["Security:AdminSecret"] = Env.GetString("ADMIN_SIGNUP_SECRET");

// --- NEW: Map the Restricted Emails ---
builder.Configuration["Security:AllowedAdminEmail"] = Env.GetString("ALLOWED_ADMIN_EMAIL");
builder.Configuration["Security:AllowedAuditorEmail"] = Env.GetString("ALLOWED_AUDITOR_EMAIL");
// --------------------------------------

// 3. Add Services and Controllers
builder.Services.AddControllers();
builder.Services.AddSingleton<BlockchainService>(); 

var app = builder.Build();

// 4. Serve the Frontend
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(builder.Environment.ContentRootPath, "..", "wwwroot")),
    RequestPath = ""
});

app.UseRouting();
app.MapControllers();

// 5. Run
var port = Env.GetString("PORT") ?? "5000";
Console.WriteLine("-------------------------------------------");
Console.WriteLine($"🚀 C# SaaS Engine Active on: http://localhost:{port}");
Console.WriteLine($"🌐 MongoDB: Connected (via {builder.Configuration["VotingDatabase:ConnectionString"]})");
Console.WriteLine("-------------------------------------------");

app.Run($"http://localhost:{port}");