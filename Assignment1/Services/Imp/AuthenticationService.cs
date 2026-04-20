using Assignment1.Constant;
using Assignment1.CustomException;
using Assignment1.Models;
using Assignment1.Repositories.Interface;
using Assignment1.Services.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Assignment1.Services.Imp
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IConfiguration _configuration;
        private readonly FunewsManagementContext _db;

        public AuthenticationService(
            IAccountRepository accountRepository,
            IConfiguration configuration,
            FunewsManagementContext db)
        {
            _accountRepository = accountRepository;
            _configuration = configuration;
            _db = db;
        }

        public string GenerateAccessToken(SystemAccount account)
        {
            string jwt_signer_key = _configuration["Jwt:SignerKey"];
            int access_token_duration = int.Parse(_configuration["Jwt:AccessTokenDuration"]);

            var signKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt_signer_key));
            var creds = new SigningCredentials(signKey, SecurityAlgorithms.HmacSha256);

            string role = account.AccountRole switch
            {
                1 => "Staff",
                2 => "Lecturer",
                _ => "Admin"
            };

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, account.AccountId.ToString()),
                new Claim(ClaimTypes.Email, account.AccountEmail ?? ""),
                new Claim(ClaimTypes.Role, role),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: "ass",
                audience: "member",
                claims: claims,
                expires: DateTime.UtcNow.AddSeconds(access_token_duration),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public SystemAccount isCorrectAccount(string username, string password)
        {
            string adminEmail = _configuration["AdminAccount:Email"];
            string adminPassword = _configuration["AdminAccount:Password"];

            if (username.Equals(adminEmail) && password.Equals(adminPassword))
            {
                return new SystemAccount
                {
                    AccountEmail = adminEmail,
                    AccountRole = null,
                    AccountId = 999,
                    AccountName = "Admin",
                    AccountPassword = password,
                };
            }

            var accounts = _accountRepository.GetAccountsAsync().GetAwaiter().GetResult();
            SystemAccount? account = accounts.FirstOrDefault(s =>
                s.AccountEmail == username && s.AccountPassword == password);

            if (account == null)
                throw new AppException(Fail.WRONG_ACCOUNT);

            return account;
        }

        public bool IsValidAccessToken(string accessToken, out ClaimsPrincipal claimsPrincipal)
        {
            string jwt_signer_key = _configuration["Jwt:SignerKey"];

            JwtSecurityTokenHandler securityTokenHandler = new JwtSecurityTokenHandler();
            TokenValidationParameters parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "ass",
                ValidateAudience = true,
                ValidAudience = "member",
                ValidateLifetime = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt_signer_key)),
                ClockSkew = TimeSpan.Zero,
            };

            try
            {
                SecurityToken? token;
                claimsPrincipal = securityTokenHandler.ValidateToken(accessToken, parameters, out token);
                return true;
            }
            catch
            {
                claimsPrincipal = null!;
                return false;
            }
        }

        // =========================
        // Refresh Token (NEW)
        // =========================

        public async Task<string> CreateRefreshTokenAsync(SystemAccount account)
        {
            var refreshValue = Guid.NewGuid().ToString("N");

            // NOTE: account.AccountId là short trong DB scaffold (bạn đang dùng AccountId)
            var entity = new RefreshToken
            {
                Token = refreshValue,
                AccountId = account.AccountId,
                ExpiryDate = DateTime.UtcNow.AddDays(7),
                IsRevoked = false
            };

            _db.RefreshTokens.Add(entity);
            await _db.SaveChangesAsync();
            return refreshValue;
        }

        public async Task<string?> RefreshAsync(string refreshToken)
        {
            var tokenEntity = await _db.RefreshTokens
                .Include(x => x.Account)
                .FirstOrDefaultAsync(x => x.Token == refreshToken);

            if (tokenEntity == null) return null;
            if (tokenEntity.IsRevoked) return null;
            if (tokenEntity.ExpiryDate <= DateTime.UtcNow) return null;

            // phát access token mới
            var newAccess = GenerateAccessToken(tokenEntity.Account);
            return newAccess;
        }

        public async Task<bool> LogoutAsync(string refreshToken)
        {
            var tokenEntity = await _db.RefreshTokens
                .FirstOrDefaultAsync(x => x.Token == refreshToken);

            if (tokenEntity == null) return false;

            tokenEntity.IsRevoked = true;
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
