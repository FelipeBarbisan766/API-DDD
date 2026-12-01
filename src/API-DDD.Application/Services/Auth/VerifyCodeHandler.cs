using API_DDD.Domain.Exceptions;
using API_DDD.Domain.SeedWork;
using API_DDD.Domain.Services;

namespace API_DDD.Application.Services.Auth;

public sealed class VerifyCodeHandler
{
    private const string InvalidCodeMessage = "Invalid or expired verification code.";

    private readonly UserAuthenticator _userAuthenticator;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public VerifyCodeHandler(
        UserAuthenticator userAuthenticator,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork)
    {
        _userAuthenticator = userAuthenticator;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthenticatedUserDto> HandleAsync(
        VerifyCodeCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Code))
            throw new ValidationException("Verification code is required.");

        var user = await _userAuthenticator.AuthenticateAsync(
            command.Email, command.Password, cancellationToken);

        var isCodeValid = user.ConfirmEmailWithCode(command.Code, _passwordHasher);

        // Saves in both cases: the confirmation on success, the consumed attempt on failure.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (!isCodeValid)
            throw new ForbiddenException(InvalidCodeMessage);

        return new AuthenticatedUserDto(user.Id, user.Name, user.Email.Value);
    }
}
