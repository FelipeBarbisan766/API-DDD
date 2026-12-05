namespace API_DDD.Application.Services.Users;

public sealed record UserProfileDto(
    Guid Id,
    string Name,
    string? Surname,
    string Email,
    string? ProfileImageUrl,
    bool IsEmailConfirmed,
    string? Phone,
    DateOnly? BirthDate,
    string? MaskedCpf,
    bool IsMinor);