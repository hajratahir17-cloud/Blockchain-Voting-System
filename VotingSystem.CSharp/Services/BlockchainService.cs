using Nethereum.Web3;
using Nethereum.Hex.HexTypes;
using Nethereum.Contracts;
using Nethereum.Web3.Accounts;
using System.Text;

namespace VotingSystem.CSharp.Services
{
    public class BlockchainService
    {
        private readonly IWeb3 _web3;
        private readonly string _contractAddress;
        private readonly Account _account;

        public BlockchainService(IConfiguration config)
        {
            _contractAddress = config["Blockchain:ContractAddress"] ?? throw new ArgumentNullException("ContractAddress is missing");
            var rpcUrl = config["Blockchain:RpcUrl"] ?? throw new ArgumentNullException("RpcUrl is missing");
            var privateKey = config["Blockchain:PrivateKey"] ?? throw new ArgumentNullException("PrivateKey is missing");
            
            _account = new Account(privateKey);
            _web3 = new Web3(_account, rpcUrl);
        }

        public async Task<string> AnchorDataAsync(string electionId, string voterEmail, string candidateId)
        {
            Console.WriteLine($"[BLOCKCHAIN] Initiating Transaction for {voterEmail}...");

            try
            {
                // 1. RAW DATA GENERATION
                var voteData = $"{electionId}:{voterEmail}:{candidateId}:{DateTime.UtcNow.Ticks}";

                // 2. EXPLICIT ALGORITHM EXECUTION
                // We are calling our custom class defined below, NOT the system library.
                string voteHash = ManualSha256.ComputeHash(voteData);

                Console.WriteLine($"[MANUAL ALGO] Input Data: {voteData}");
                Console.WriteLine($"[MANUAL ALGO] Calculated Hash: {voteHash}");

                // Define ABI
                var contractAbi = @"[{
                        ""constant"": false,
                        ""inputs"": [
                            { ""name"": ""_electionId"", ""type"": ""string"" },
                            { ""name"": ""_hash"", ""type"": ""string"" }
                        ],
                        ""name"": ""recordResult"",
                        ""outputs"": [],
                        ""payable"": false,
                        ""stateMutability"": ""nonpayable"",
                        ""type"": ""function""
                    }]";
                
                var contract = _web3.Eth.GetContract(contractAbi, _contractAddress);
                var recordResultFunction = contract.GetFunction("recordResult");
                
                Console.WriteLine("[BLOCKCHAIN] Estimating Gas...");
                var gasEstimate = await recordResultFunction.EstimateGasAsync(_account.Address, null, null, electionId, voteHash);
                var gasWithBuffer = new HexBigInteger(gasEstimate.Value + (gasEstimate.Value / 5)); 
                
                Console.WriteLine($"[BLOCKCHAIN] Gas Estimated: {gasEstimate.Value}. Sending Transaction...");

                var receipt = await recordResultFunction.SendTransactionAndWaitForReceiptAsync(
                    from: _account.Address,
                    gas: gasWithBuffer,
                    value: new HexBigInteger(0),
                    receiptRequestCancellationToken: null,
                    functionInput: new object[] { electionId, voteHash }
                );
                
                if (receipt.Status.Value == 1) return receipt.TransactionHash;
                else throw new Exception("Blockchain transaction reverted.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FATAL BLOCKCHAIN ERROR]: {ex.Message}");
                throw; 
            }
        }
    }

    // ==========================================================
    //  THE WORKING CLASS (TEACHER REQUIREMENT)
    //  This implements SHA-256 logic from scratch using Bitwise Ops
    // ==========================================================
    public static class ManualSha256
    {
        // K Constants (First 32 bits of the fractional parts of the cube roots of the first 64 primes)
        private static readonly uint[] K = {
            0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
            0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
            0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
            0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
            0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
            0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
            0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
            0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2
        };

        public static string ComputeHash(string input)
        {
            byte[] message = Encoding.UTF8.GetBytes(input);
            
            // 1. Pre-processing (Padding)
            // Append '1' bit (0x80 byte), then zeros, then length of message in bits
            ulong originalLengthBits = (ulong)message.Length * 8;
            int padLength = (int)((56 - (message.Length + 1) % 64 + 64) % 64);
            byte[] padded = new byte[message.Length + 1 + padLength + 8];
            
            Array.Copy(message, padded, message.Length);
            padded[message.Length] = 0x80; // Append '1' bit
            
            // Append Length (Big Endian)
            byte[] lengthBytes = BitConverter.GetBytes(originalLengthBits);
            if (BitConverter.IsLittleEndian) Array.Reverse(lengthBytes);
            Array.Copy(lengthBytes, 0, padded, padded.Length - 8, 8);

            // 2. Initialize Hash Values (First 32 bits of fractional parts of square roots of first 8 primes)
            uint[] H = { 0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19 };

            // 3. Process Message in 512-bit (64-byte) blocks
            uint[] W = new uint[64];
            for (int i = 0; i < padded.Length; i += 64)
            {
                // Fill message schedule W
                for (int t = 0; t < 16; t++)
                {
                    W[t] = (uint)((padded[i + t * 4] << 24) | (padded[i + t * 4 + 1] << 16) | (padded[i + t * 4 + 2] << 8) | padded[i + t * 4 + 3]);
                }
                for (int t = 16; t < 64; t++)
                {
                    W[t] = Sigma1(W[t - 2]) + W[t - 7] + Sigma0(W[t - 15]) + W[t - 16];
                }

                // Initialize Working Variables
                uint a = H[0], b = H[1], c = H[2], d = H[3], e = H[4], f = H[5], g = H[6], h = H[7];

                // Compression Loop
                for (int t = 0; t < 64; t++)
                {
                    uint T1 = h + Sum1(e) + Ch(e, f, g) + K[t] + W[t];
                    uint T2 = Sum0(a) + Maj(a, b, c);
                    h = g; g = f; f = e; e = d + T1;
                    d = c; c = b; b = a; a = T1 + T2;
                }

                // Add compressed chunk to current hash value
                H[0] += a; H[1] += b; H[2] += c; H[3] += d;
                H[4] += e; H[5] += f; H[6] += g; H[7] += h;
            }

            // 4. Produce Final Hash String (Hex)
            StringBuilder sb = new StringBuilder();
            foreach (uint h in H) sb.Append(h.ToString("x8"));
            return "0x" + sb.ToString();
        }

        // --- Bitwise Helper Functions (The Core Logic) ---
        private static uint RotateRight(uint value, int count) => (value >> count) | (value << (32 - count));
        private static uint Ch(uint x, uint y, uint z) => (x & y) ^ (~x & z);
        private static uint Maj(uint x, uint y, uint z) => (x & y) ^ (x & z) ^ (y & z);
        private static uint Sum0(uint x) => RotateRight(x, 2) ^ RotateRight(x, 13) ^ RotateRight(x, 22);
        private static uint Sum1(uint x) => RotateRight(x, 6) ^ RotateRight(x, 11) ^ RotateRight(x, 25);
        private static uint Sigma0(uint x) => RotateRight(x, 7) ^ RotateRight(x, 18) ^ (x >> 3);
        private static uint Sigma1(uint x) => RotateRight(x, 17) ^ RotateRight(x, 19) ^ (x >> 10);
    }
}