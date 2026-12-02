using API_DDD.Application.Services.Auth;
using API_DDD.Application.Services.Users;
using API_DDD.Extensions;
using API_DDD.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_DDD.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly LoginHandler _loginHandler;
    private readonly VerifyCodeHandler _verifyCodeHandler;
    private readonly GoogleLoginHandler _googleLoginHandler;
    private readonly ICookieAuthService _cookieAuthService;

    public AuthController(
        LoginHandler loginHandler,
        VerifyCodeHandler verifyCodeHandler,
        GoogleLoginHandler googleLoginHandler,
        ICookieAuthService cookieAuthService)
    {
        _loginHandler = loginHandler;
        _verifyCodeHandler = verifyCodeHandler;
        _googleLoginHandler = googleLoginHandler;
        _cookieAuthService = cookieAuthService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _loginHandler.HandleAsync(
            new LoginCommand(request.Email, request.Password), cancellationToken);

        if (result.RequiresVerification)
            return Accepted(new VerificationRequiredResponse(RequiresVerification: true));

        await _cookieAuthService.SignInAsync(result.User!);
        return NoContent();
    }

    [HttpPost("verify-code")]
    public async Task<IActionResult> VerifyCode(VerifyCodeRequest request, CancellationToken cancellationToken)
    {
        var user = await _verifyCodeHandler.HandleAsync(
            new VerifyCodeCommand(request.Email, request.Password, request.Code), cancellationToken);

        await _cookieAuthService.SignInAsync(user);
        return NoContent();
    }

    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin(GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _googleLoginHandler.HandleAsync(
            new GoogleLoginCommand(request.IdToken), cancellationToken);

        await _cookieAuthService.SignInAsync(user);
        return NoContent();
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _cookieAuthService.SignOutAsync();
        return NoContent();
    }
    
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserProfileDto>> GetMe(
        [FromServices] GetMeHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new GetMeQuery(User.GetUserId());
        var profile = await handler.HandleAsync(query, cancellationToken);

        return Ok(profile);
    }
}

public sealed record LoginRequest(string Email, string Password);

public sealed record VerifyCodeRequest(string Email, string Password, string Code);

public sealed record VerificationRequiredResponse(bool RequiresVerification);

public sealed record GoogleLoginRequest(string IdToken);