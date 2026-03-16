using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RegApi.Data;
using RegApi.Exceptions;
using RegApi.Models.DTOs;
using RegApi.Services;
using System.Security.Claims;

namespace RegApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        // 1. Define fields at the Class Level (not inside methods)
        private readonly AuthService _authService;
        private readonly AppDbContext _context;
        private readonly IEncryptionService _encryptionService;

        // 2. Single Constructor injecting all 3 services
        public AuthController(
            AuthService authService,
            AppDbContext context,
            IEncryptionService encryptionService)
        {
            _authService = authService;
            _context = context;
            _encryptionService = encryptionService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto.FirstName, dto.LastName, dto.Email, dto.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new BusinessException($"Registration failed: {errors}");
            }

            return Ok(new { message = "User registered successfully" });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var token = await _authService.LoginAsync(dto.Email, dto.Password);

            if (token == null)
                throw new UnauthorizedAccessException("Invalid email or password.");

            return Ok(new { token });
        }

        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
        {
            var result = await _authService.RefreshTokenAsync(request.RefreshToken);

            if (result == null)
                throw new BusinessException("Invalid or expired refresh token.");

            return Ok(result);
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(UpdatePasswordDto dto)
        {
            var email = User.FindFirst(ClaimTypes.Email)?.Value;

            if (string.IsNullOrEmpty(email))
                throw new UnauthorizedAccessException("User email not found in token.");

            var result = await _authService.ChangePasswordAsync(email, dto.CurrentPassword, dto.NewPassword);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new BusinessException($"Password change failed: {errors}");
            }

            return Ok(new { message = "Password changed successfully" });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            var token = await _authService.GeneratePasswordResetTokenAsync(dto.Email);

            if (token == null)
                throw new NotFoundException("User with this email was not found.");

            return Ok(new { token, message = "Token generated. In production, send this via email." });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            var result = await _authService.ResetPasswordAsync(dto.Email, dto.Token, dto.NewPassword);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new BusinessException($"Password reset failed: {errors}");
            }

            return Ok(new { message = "Password has been reset successfully" });
        }

        // ➤ NEW: Audit Logs Endpoint (Decrypts data)
        [Authorize]
        [HttpGet("audit-logs")]
        public async Task<IActionResult> GetAuditLogs()
        {
            // 1. Get the last 10 logs
            var logs = await _context.AuditLogs
                .OrderByDescending(x => x.CreatedAt)
                .Take(10)
                .ToListAsync();

            // 2. Decrypt them before sending to user
            var decryptedLogs = logs.Select(log => new
            {
                log.Id,
                log.Action,
                log.Endpoint,
                // Decrypt the payload here:
                Payload = _encryptionService.Decrypt(log.RequestPayload),
                log.ResponseStatus,
                log.CreatedAt
            });

            return Ok(decryptedLogs);
        }
    }
}