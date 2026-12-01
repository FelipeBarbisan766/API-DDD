using API_DDD.Domain.Aggregates.Users;
using API_DDD.Domain.Exceptions;
using API_DDD.Domain.Services;
using API_DDD.Domain.ValueObjects;

namespace API_DDD.Application.Services.Auth;

public sealed class UserAuthenticator
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public UserAuthenticator(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<User> AuthenticateAsync(
        string? rawEmail, string? plainPassword, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(plainPassword))
            throw new ForbiddenException(InvalidCredentialsMessage);

        var email = ParseEmail(rawEmail);
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

        if (user is null || !user.VerifyPassword(plainPassword, _passwordHasher))
            throw new ForbiddenException(InvalidCredentialsMessage);

        user.EnsureCanLogin();

        return user;
    }

    private static Email ParseEmail(string? rawEmail)
    {
        try
        {
            return Email.Create(rawEmail);
        }
        catch (ValidationException)
        {
            throw new ForbiddenException(InvalidCredentialsMessage);
        }
    }
}
