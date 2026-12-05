using API_DDD.Application.Services.Auth;
using API_DDD.Application.Services.Images;
using API_DDD.Domain.Aggregates.Users;
using API_DDD.Domain.Exceptions;
using API_DDD.Domain.Services;
using API_DDD.Infrastructure.Security;

namespace API_DDD.Application.Services.Users;

public sealed class GetMeHandler
{
    private const string SessionNoLongerValidMessage = "Session is no longer valid.";

    private readonly IUserRepository _userRepository;
    private readonly ICookieAuthService _cookieAuthService;
    private readonly IProfileImageUrlResolver _profileImageUrlResolver;
    private readonly ICpfProtector _cpfProtector;
    private readonly TimeProvider _timeProvider;

    public GetMeHandler(
        IUserRepository userRepository,
        ICookieAuthService cookieAuthService,
        IProfileImageUrlResolver profileImageUrlResolver,
        ICpfProtector cpfProtector,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _cookieAuthService = cookieAuthService;
        _profileImageUrlResolver = profileImageUrlResolver;
        _cpfProtector = cpfProtector;
        _timeProvider = timeProvider;
    }

    public async Task<UserProfileDto> HandleAsync(GetMeQuery query, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(query.UserId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            await _cookieAuthService.SignOutAsync();
            throw new UnauthorizedException(SessionNoLongerValidMessage);
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        return new UserProfileDto(
            user.Id,
            user.Name,
            user.Surname,
            user.Email.Value,
            _profileImageUrlResolver.Resolve(user.ProfileImage),
            user.IsEmailConfirmed,
            user.Phone?.Value,
            user.BirthDate?.Value,
            user.ProtectedCpf?.Reveal(_cpfProtector).Masked,
            user.IsMinor(today));
    }
}