using Assignment1.dto;
using Assignment1.dto.request;
using Assignment1.dto.response;
using Assignment1.Models;
using Assignment1.Services.Interface;
using Microsoft.AspNetCore.Mvc;

namespace Assignment1.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthenticationController : ControllerBase
    {
        private readonly IAuthenticationService _authenticationService;

        public AuthenticationController(IAuthenticationService authenticationService)
        {
            _authenticationService = authenticationService;
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponse<Tokens>>> Login([FromBody] LoginRequestDto requestDto)
        {
            SystemAccount account = _authenticationService.isCorrectAccount(requestDto.Email, requestDto.Password);

            string accessToken = _authenticationService.GenerateAccessToken(account);

            // Admin (AccountId=999) is a virtual account not in DB,
            // so we cannot save a RefreshToken with FK constraint.
            string refreshToken;
            if (account.AccountId == 999)
            {
                refreshToken = Guid.NewGuid().ToString("N");
            }
            else
            {
                refreshToken = await _authenticationService.CreateRefreshTokenAsync(account);
            }

            return Ok(new ApiResponse<Tokens>
            {
                Success = true,
                Message = "Login success",
                Data = new Tokens()
                {
                    AccessToken = accessToken,
                    RefreshToken = refreshToken
                }
            });
        }

        [HttpPost("refresh")]
        public async Task<ActionResult<ApiResponse<Tokens>>> Refresh([FromBody] RefreshTokenRequestDto dto)
        {
            var newAccess = await _authenticationService.RefreshAsync(dto.RefreshToken);

            if (newAccess == null)
            {
                return Unauthorized(new ApiResponse<Tokens>
                {
                    Success = false,
                    Message = "Invalid refresh token",
                    Data = null
                });
            }

            return Ok(new ApiResponse<Tokens>
            {
                Success = true,
                Message = "Refresh success",
                Data = new Tokens
                {
                    AccessToken = newAccess,
                    RefreshToken = dto.RefreshToken // giữ nguyên
                }
            });
        }

        [HttpPost("logout")]
        public async Task<ActionResult<ApiResponse<object>>> Logout([FromBody] RefreshTokenRequestDto dto)
        {
            var ok = await _authenticationService.LogoutAsync(dto.RefreshToken);

            if (!ok)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Invalid refresh token",
                    Data = null
                });
            }

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Logout success",
                Data = null
            });
        }
    }
}
