# AI-Powered Decentralized Voting System 

A sophisticated digital electoral platform that leverages blockchain technology and Artificial Intelligence to ensure total transparency and ballot immutability. Built with **ASP.NET Core 8.0** and anchored to the **Ethereum** network.

# Core Technical Features

- Blockchain Anchoring: Every ballot cast is hashed and anchored to the Ethereum Sepolia Testnet via the Nethereum library, creating a publicly verifiable audit trail.
- AI Sentinel Integration: An integrated LLM agent (Llama 3.3-70b via Groq Cloud) providing live, context-aware electoral analytics and voter assistance by reading real-time database snapshots.
- Manual Cryptography: Implements a custom Manual SHA-256 class using bitwise operations for high-security cryptographic processing, ensuring registry integrity.
- Two-Step Identity Verification: Secure login/signup flow utilizing terminal-based hash verification.

# Tech Stack

- Backend: C# / ASP.NET Core 8.0 (Web API)
- Primary Database: MongoDB (NoSQL) for metadata and registry storage
- Blockchain: Ethereum Sepolia (Nethereum / Web3)
- Intelligence: Groq AI Cloud (Llama 3.3 API)
- Frontend: Responsive HTML5, JavaScript (ES6+), Tailwind CSS
- Visualization: Chart.js for real-time tally broadcasting

# Getting Started

# Prerequisites
- .NET 8.0 SDK
- MongoDB Community Server
- Groq API Key (for the AI Sentinel)
- Ethereum Private Key & RPC Provider (e.g., Alchemy/Infura)

# Installation & Setup
1. Clone the repository:
   bash
   git clone https://github.com/hajratahir17-cloud/Blockchain-Voting-System.git