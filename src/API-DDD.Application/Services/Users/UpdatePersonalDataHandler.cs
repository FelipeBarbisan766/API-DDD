using API_DDD.Domain.Aggregates.Users;
using API_DDD.Domain.Exceptions;
using API_DDD.Domain.SeedWork;
using API_DDD.Domain.Services;
using API_DDD.Domain.ValueObjects;

namespace API_DDD.Application.Services.Users;

public sealed class UpdatePersonalDataHandler
{
    private readonly IUserRepository _users;
    private readonly ICpfProtector _cpfProtector;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public UpdatePersonalDataHandler(
        IUserRepository users,
        ICpfProtector cpfProtector,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _users = users;
        _cpfProtector = cpfProtector;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task HandleAsync(UpdatePersonalDataCommand command, CancellationToken cancellationToken)
    {
        var user = await _users.GetByIdAsync(command.UserId, cancellationToken)
                   ?? throw new NotFoundException("User not found.",command.UserId);

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        var phone = string.IsNullOrWhiteSpace(command.Phone) ? null : PhoneNumber.Create(command.Phone);
        var birthDate = command.BirthDate is null ? null : BirthDate.Create(command.BirthDate.Value, today);
        var protectedCpf = await ProtectCpfAsync(user.Id, command.Cpf, cancellationToken);

        user.UpdatePersonalData(phone, birthDate, protectedCpf);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<ProtectedCpf?> ProtectCpfAsync(Guid userId, string? rawCpf, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawCpf)) return null;

        var protectedCpf = ProtectedCpf.Create(Cpf.Create(rawCpf), _cpfProtector);

        if (await _users.ExistsByCpfHashAsync(protectedCpf.Hash, userId, cancellationToken))
            throw new ConflictException("This CPF cannot be used.");

        return protectedCpf;
    }
}