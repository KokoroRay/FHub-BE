using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Identity.Application.DTOs;
using Identity.Application.Features.Auth.Commands.ForgotPassword;
using Identity.Application.Features.Auth.Commands.LoginWithCredentials;
using Identity.Application.Features.Auth.Commands.LoginWithGoogle;
using Identity.Application.Features.Auth.Commands.LogoutSession;
using Identity.Application.Features.Auth.Commands.ResetPassword;
using Identity.Application.Features.Auth.Commands.RevokeSession;
using Identity.Application.Features.Auth.Queries.GetActiveSessions;
using Identity.Domain.Exceptions;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Process Login via Google SSO
    /// </summary>
    [HttpPost("google")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> LoginWithGoogle([FromBody] GoogleLoginRequest request)
    {
        request.IpAddress ??= HttpContext.Connection.RemoteIpAddress?.ToString();
        request.DeviceName ??= Request.Headers.UserAgent.ToString();
        request.DeviceType ??= "Web/Mobile";
        request.Portal ??= DetectPortal(request.ClientDomain);

        var result = await _mediator.Send(new LoginWithGoogleCommand(request));
        return Ok(result);
    }

    /// <summary>
    /// Process Login via Legacy Credentials (Email & Password)
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> LoginWithCredentials([FromBody] LoginRequest request)
    {
        request.IpAddress ??= HttpContext.Connection.RemoteIpAddress?.ToString();
        request.DeviceName ??= Request.Headers.UserAgent.ToString();
        request.DeviceType ??= "Web Browser";
        request.Portal ??= DetectPortal(request.ClientDomain);

        var result = await _mediator.Send(new LoginWithCredentialsCommand(request));
        return Ok(result);
    }

    /// <summary>
    /// Request Password Reset Token (Forget Password)
    /// </summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ForgotPasswordResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        var result = await _mediator.Send(new ForgotPasswordCommand(request));
        return Ok(result);
    }

    /// <summary>
    /// Reset Password using Token
    /// </summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        await _mediator.Send(new ResetPasswordCommand(request));
        return Ok(new { message = "Password has been successfully reset. Please log in with your new password." });
    }

    /// <summary>
    /// Process Logout Current Session
    /// </summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] LogoutRequest? request)
    {
        var userId = GetCurrentUserId();
        var sessionId = request?.SessionId ?? GetCurrentSessionId();
        var sessionToken = request?.SessionToken;

        await _mediator.Send(new LogoutSessionCommand(userId, sessionId, sessionToken));
        return Ok(new { message = "Logged out successfully." });
    }

    /// <summary>
    /// View Active Sessions List
    /// </summary>
    [HttpGet("sessions")]
    [ProducesResponseType(typeof(List<ActiveSessionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetActiveSessions()
    {
        var userId = GetCurrentUserId();
        var currentSessionId = GetCurrentSessionId();

        var result = await _mediator.Send(new GetActiveSessionsQuery(userId, currentSessionId));
        return Ok(result);
    }

    /// <summary>
    /// Revoke Specific Session
    /// </summary>
    [HttpDelete("sessions/{sessionId:int}")]
    [ProducesResponseType(typeof(RevokeSessionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession([FromRoute] int sessionId)
    {
        var userId = GetCurrentUserId();
        var isAdmin = IsCurrentUserAdmin();

        var result = await _mediator.Send(new RevokeSessionCommand(sessionId, userId, isAdmin));
        return Ok(result);
    }

    #region Helper Methods

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? User.FindFirst("sub")?.Value;

        if (int.TryParse(userIdClaim, out var userId))
        {
            return userId;
        }

        // Check header fallback (useful for testing or gateway-forwarded requests)
        if (Request.Headers.TryGetValue("X-User-Id", out var headerVal) && int.TryParse(headerVal, out var headerUserId))
        {
            return headerUserId;
        }

        throw new InvalidCredentialException("User identity could not be verified.");
    }

    private int? GetCurrentSessionId()
    {
        var sessionIdClaim = User.FindFirst("sessionId")?.Value;
        if (int.TryParse(sessionIdClaim, out var sessionId))
        {
            return sessionId;
        }

        if (Request.Headers.TryGetValue("X-Session-Id", out var headerVal) && int.TryParse(headerVal, out var headerSessionId))
        {
            return headerSessionId;
        }

        return null;
    }

    private bool IsCurrentUserAdmin()
    {
        if (User.IsInRole("Admin") || User.IsInRole("SuperAdmin"))
        {
            return true;
        }

        if (Request.Headers.TryGetValue("X-User-Role", out var roleVal) &&
            string.Equals(roleVal, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private string? DetectPortal(string? clientDomain)
    {
        if (!string.IsNullOrWhiteSpace(clientDomain))
            return clientDomain.Trim().ToLowerInvariant();

        if (Request.Headers.TryGetValue("X-Portal-Type", out var portalHeader) && !string.IsNullOrWhiteSpace(portalHeader))
            return portalHeader.ToString().Trim().ToLowerInvariant();

        var host = Request.Headers.Host.ToString().ToLowerInvariant();
        var origin = Request.Headers.Origin.ToString().ToLowerInvariant();
        var referer = Request.Headers.Referer.ToString().ToLowerInvariant();

        if (host.Contains("admin.") || host.Contains("staff.") ||
            origin.Contains("admin.") || origin.Contains("staff.") ||
            referer.Contains("admin.") || referer.Contains("staff."))
        {
            return "admin";
        }

        return null;
    }

    #endregion
}
