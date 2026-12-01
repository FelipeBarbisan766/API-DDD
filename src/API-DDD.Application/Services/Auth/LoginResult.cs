namespace API_DDD.Application.Services.Auth;

public sealed record LoginResult(AuthenticatedUserDto? User)
{
    public bool RequiresVerification => User is null;

    public static LoginResult Authenticated(AuthenticatedUserDto user) => new(user);

    public static LoginResult VerificationRequired() => new((AuthenticatedUserDto?)null);
}
