using API_DDD.Application.Services.Notifications;
using API_DDD.Domain.Aggregates.Events;
using API_DDD.Domain.SeedWork;

namespace API_DDD.Application.EventHandlers;

public sealed class SendVerificationCodeEmailHandler : IDomainEventHandler<VerificationCodeIssuedEvent>
{
    private readonly IEmailSender _emailSender;

    public SendVerificationCodeEmailHandler(IEmailSender emailSender)
    {
        _emailSender = emailSender;
    }

    public Task HandleAsync(VerificationCodeIssuedEvent domainEvent, CancellationToken cancellationToken)
    {
        var message = VerificationCodeEmailTemplate.Build(domainEvent);

        return _emailSender.SendAsync(message, cancellationToken);
    }
}
