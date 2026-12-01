namespace API_DDD.Application.Services.Auth;

public sealed record VerifyCodeCommand(string Email, string Password, string Code);
