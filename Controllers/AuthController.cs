using Microsoft.AspNetCore.Mvc;
using RegApi.Models.DTOs;
using RegApi.Services;
using Microsoft.AspNetCore.Authorization;
namespace RegApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var result = await _authService.RegisterAsync(
            dto.FirstName,
            dto.LastName,
            dto.Email,
            dto.Password
            );

        if (result.Succeeded)
            return Ok(new { message = "User registered successfully" });

        return BadRequest(result.Errors);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var token = await _authService.LoginAsync(
            dto.Email, 
            dto.Password);

        if (token == null)
            return Unauthorized(new { message = "Invalid email or password" });

        return Ok(new { token });
    }

    [HttpPost("refresh token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        
        var result = await _authService.RefreshTokenAsync(request.RefreshToken);

        if (result == null)
            return BadRequest(new { message = "Invalid or expired refresh token" });

        return Ok(result);
    }

    //  Change Password (Requires Login)
    [Authorize] //  
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(UpdatePasswordDto dto)
    {
        // Get the email of the currently logged-in user from the token claims
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            return Unauthorized();

        var result = await _authService.ChangePasswordAsync(email, dto.CurrentPassword, dto.NewPassword);

        if (!result.Succeeded)
            return BadRequest(result.Errors);

        return Ok(new { message = "Password changed successfully" });
    }

    //  Forgot Password 
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        var token = await _authService.GeneratePasswordResetTokenAsync(dto.Email);

        if (token == null)
            return BadRequest(new { message = "Invalid email request" });

        return Ok(new { token, message = "Token generated. In production, send this via email." });
    }

    //  Reset Password (requires Token)
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
    {
        var result = await _authService.ResetPasswordAsync(dto.Email, dto.Token, dto.NewPassword);

        if (!result.Succeeded)
            return BadRequest(result.Errors);

        return Ok(new { message = "Password has been reset successfully" });
    }
}