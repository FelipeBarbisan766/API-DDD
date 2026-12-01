using API_DDD.Domain.SeedWork;
using Microsoft.Extensions.DependencyInjection;

namespace API_DDD.Infrastructure.Events;

public sealed class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _serviceProvider;

    public DomainEventDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task DispatchAsync(
        IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
            await DispatchToHandlersAsync(domainEvent, cancellationToken);
    }

    private async Task DispatchToHandlersAsync(IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());

        foreach (var handler in _serviceProvider.GetServices(handlerType))
        {
            await ((dynamic)handler!).HandleAsync((dynamic)domainEvent, cancellationToken);
        }
    }
}
