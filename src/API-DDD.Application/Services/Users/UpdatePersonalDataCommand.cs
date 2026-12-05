namespace API_DDD.Application.Services.Users;

public sealed record UpdatePersonalDataCommand(Guid UserId, string? Phone, DateOnly? BirthDate, string? Cpf);