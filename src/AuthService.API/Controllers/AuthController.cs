using AuthService.API.Constants;
using AuthService.Application.Common;
using AuthService.Application.Features.Auth.ChangePassword;
using AuthService.Application.Features.Auth.ExternalLogin;
using AuthService.Application.Features.Auth.ForgotPassword;
using AuthService.Application.Features.Auth.Login;
using AuthService.Application.Features.Auth.Logout;
using AuthService.Application.Features.Auth.Register;
using AuthService.Application.Features.Auth.RefreshToken;
using AuthService.Application.Features.Auth.ResetPassword;
using AuthService.Application.Features.Auth.RevokeToken;
using AuthService.Application.Features.Auth.VerifyEmail;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace AuthService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<RegisterResponse>>> Register(RegisterCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("verify-email")]
    public async Task<ActionResult<ApiResponse<VerifyEmailResponse>>> VerifyEmail([FromQuery] Guid userId, [FromQuery] string token)
    {
        var command = new VerifyEmailCommand(userId, token);
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<object>>> Login(LoginCommand command)
    {
        var result = await _mediator.Send(command);
        if (!result.Success)
            return BadRequest(result);

        // set HttpOnly cookies using tokens from result.Data
        try
        {
            var data = result.Data;
            if (data != null)
            {
                if (!string.IsNullOrEmpty(data.AccessToken))
                {
                    var cookieOptions = new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None, Path = "/" };
                    if (data.ExpiresAt != default)
                    {
                        cookieOptions.Expires = data.ExpiresAt;
                    }
                    Response.Cookies.Append("accessToken", data.AccessToken, cookieOptions);
                }

                if (!string.IsNullOrEmpty(data.RefreshToken))
                {
                    var rcookieOptions = new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None, Path = "/" };
                    // try to set longer expiry if available in data (not present in type)
                    Response.Cookies.Append("refreshToken", data.RefreshToken, rcookieOptions);
                }
            }
        }
        catch
        {
            // ignore cookie set errors
        }

        // Return success but without tokens exposed
        var user = result.Data?.User;
        var resp = ApiResponse<object>.SuccessResponse(new { user }, result.Message);
        return Ok(resp);
    }

    [Authorize(Roles = Roles.AdminOrUser)]
    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponse<LogoutResponse>>> Logout()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var command = new LogoutCommand(userId);
        var result = await _mediator.Send(command);
        if (!result.Success) return BadRequest(result);

        try
        {
            Response.Cookies.Delete("accessToken");
            Response.Cookies.Delete("refreshToken");
        }
        catch { }

        return Ok(result);
    }


    [HttpPost("refresh-token")]
    public async Task<ActionResult<ApiResponse<object>>> RefreshToken(RefreshTokenCommand command)
    {
        var result = await _mediator.Send(command);
        if (!result.Success)
            return BadRequest(result);

        try
        {
            var data = result.Data;
            if (data != null)
            {
                if (!string.IsNullOrEmpty(data.AccessToken))
                {
                    var cookieOptions = new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None, Path = "/" };
                    if (data.ExpiresAt != default)
                    {
                        cookieOptions.Expires = data.ExpiresAt;
                    }
                    Response.Cookies.Append("accessToken", data.AccessToken, cookieOptions);
                }

                if (!string.IsNullOrEmpty(data.RefreshToken))
                {
                    var rcookieOptions = new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None, Path = "/" };
                    Response.Cookies.Append("refreshToken", data.RefreshToken, rcookieOptions);
                }
            }
        }
        catch
        {
        }

        var resp = ApiResponse<object>.SuccessResponse(new { }, result.Message);
        return Ok(resp);
    }

    [Authorize(Roles = Roles.AdminOrUser)]
    [HttpPost("revoke-token")]
    public async Task<ActionResult<ApiResponse<RevokeTokenResponse>>> RevokeToken()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var command = new RevokeTokenCommand(userId);
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("forgot-password")]
    public async Task<ActionResult<ApiResponse<ForgotPasswordResponse>>> ForgotPassword(ForgotPasswordCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult<ApiResponse<ResetPasswordResponse>>> ResetPassword(ResetPasswordCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [Authorize(Roles = Roles.AdminOrUser)]
    [HttpPost("change-password")]
    public async Task<ActionResult<ApiResponse<ChangePasswordResponse>>> ChangePassword(ChangePasswordCommand command)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId != command.UserId.ToString())
        {
            return Forbid();
        }

        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("external-login")]
    public async Task<ActionResult<ApiResponse<ExternalLoginResponse>>> ExternalLogin(ExternalLoginCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}