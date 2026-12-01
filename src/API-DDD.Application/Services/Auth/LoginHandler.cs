using API_DDD.Domain.SeedWork;
using API_DDD.Domain.Services;

namespace API_DDD.Application.Services.Auth;

public sealed class LoginHandler
{
    private readonly UserAuthenticator _userAuthenticator;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IVerificationCodeGenerator _verificationCodeGenerator;
    private readonly IUnitOfWork _unitOfWork;

    public LoginHandler(
        UserAuthenticator userAuthenticator,
        IPasswordHasher passwordHasher,
        IVerificationCodeGenerator verificationCodeGenerator,
        IUnitOfWork unitOfWork)
    {
        _userAuthenticator = userAuthenticator;
        _passwordHasher = passwordHasher;
        _verificationCodeGenerator = verificationCodeGenerator;
        _unitOfWork = unitOfWork;
    }

    public async Task<LoginResult> HandleAsync(
        LoginCommand command, CancellationToken cancellationToken)
    {
        var user = await _userAuthenticator.AuthenticateAsync(
            command.Email, command.Password, cancellationToken);

        if (user.IsEmailConfirmed)
            return LoginResult.Authenticated(new AuthenticatedUserDto(user.Id, user.Name, user.Email.Value));

        user.TryIssueVerificationCode(_verificationCodeGenerator, _passwordHasher);

        // Saving persists the code; the domain event is dispatched right after (AppDbContext).
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return LoginResult.VerificationRequired();
    }
}