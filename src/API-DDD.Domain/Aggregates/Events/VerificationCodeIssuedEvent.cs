using System.Text;
using API_DDD.Domain.SeedWork;

namespace API_DDD.Domain.Aggregates.Events;

public sealed record VerificationCodeIssuedEvent(
    Guid UserId,
    string Name,
    string Email,
    string PlainCode,
    DateTime ExpiresAt) : DomainEvent
{
    protected override bool PrintMembers(StringBuilder builder)
    {
        builder.Append(nameof(UserId)).Append(" = ").Append(UserId);
        return true;
    }
}