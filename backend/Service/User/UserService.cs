using backend.Dto;
using backend.Model;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace backend.Service.User
{
    public class UserService : IUserService
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;

        public UserService(IConfiguration configuration)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection")
                ?? throw new Exception("Database connection string not found!");
        }

        // ---------------------------------------------------
        // Generate Short ID for each user (like ABC1234)
        // ---------------------------------------------------
        public async Task<string> GenerateShortIdAsync()
        {
            var chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var random = new Random();
            var shortId = new string(Enumerable.Repeat(chars, 7)
                .Select(s => s[random.Next(s.Length)]).ToArray());
            return shortId;
        }

        // ---------------------------------------------------
        // User Register (Signup)
        // ---------------------------------------------------
        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            using var connection = new SqlConnection(_connectionString);

            // Check if email already exists
            var existingUser = await connection.QueryFirstOrDefaultAsync<UserModel>(
                "SELECT * FROM Users WHERE Email = @Email", new { dto.Email });

            if (existingUser != null)
                throw new Exception("This email is already registered!");

            // Hash password
            var passwordHash = HashPassword(dto.Password);
            // Generate unique short Id
            var shortId = await GenerateShortIdAsync();

            // Insert new user into database
            var sql = @"INSERT INTO Users (Username, Email, PasswordHash, ShortId)
                        VALUES (@Username, @Email, @PasswordHash, @ShortId);
                        SELECT * FROM Users WHERE Email = @Email;";

            var user = await connection.QueryFirstAsync<UserModel>(sql, new
            {
                dto.Username,
                dto.Email,
                PasswordHash = passwordHash,
                ShortId = shortId
            });

            // Generate access & refresh tokens
            var tokens = GenerateTokens(user);

            // Save refresh token in DB
            await SaveRefreshTokenAsync(user.Id, tokens.RefreshToken);

            return tokens;
        }

        // ---------------------------------------------------
        // User Login
        // ---------------------------------------------------
        public async Task<AuthResponseDto?> LoginAsync(LogionDto dto)
        {
            using var connection = new SqlConnection(_connectionString);

            // Find user by email
            var user = await connection.QueryFirstOrDefaultAsync<UserModel>(
                "SELECT * FROM Users WHERE Email = @Email", new { dto.Email });

            // Check password
            if (user == null || !VerifyPassword(dto.Password, user.PasswordHash))
                return null;

            // Generate tokens
            var tokens = GenerateTokens(user);

            // Save refresh token
            await SaveRefreshTokenAsync(user.Id, tokens.RefreshToken);

            return tokens;
        }

        // ---------------------------------------------------
        // Generate JWT Tokens
        // ---------------------------------------------------
        private AuthResponseDto GenerateTokens(UserModel user)
        {
            // Read key & issuer from appsettings.json
            var jwtKey = _configuration["Jwt:Key"];
            var jwtIssuer = _configuration["Jwt:Issuer"];

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            // Add claims (user info in token)
            var claims = new[]
            {
                new Claim("UserId", user.Id.ToString()),
                new Claim("Username", user.Username),
                new Claim("ShortId", user.ShortId)
            };

            // Create JWT token
            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtIssuer,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: creds
            );

            var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

            // Generate random refresh token
            var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                UserId = user.Id,
                ShortId = user.ShortId,
                Username = user.Username
            };
        }

        // ---------------------------------------------------
        // Hash password using SHA256
        // ---------------------------------------------------
        private string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        // ---------------------------------------------------
        // Verify password by comparing hashes
        // ---------------------------------------------------
        private bool VerifyPassword(string inputPassword, string storedHash)
        {
            var inputHash = HashPassword(inputPassword);
            return inputHash == storedHash;
        }

        // ---------------------------------------------------
        // Save refresh token to DB
        // ---------------------------------------------------
        private async Task SaveRefreshTokenAsync(Guid userId, string refreshToken)
        {
            using var connection = new SqlConnection(_connectionString);

            var sql = @"INSERT INTO RefreshTokens (UserId, Token, ExpiresAt, CreatedAt)
                        VALUES (@UserId, @Token, @ExpiresAt, @CreatedAt)";

            await connection.ExecuteAsync(sql, new
            {
                UserId = userId,
                Token = refreshToken,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
