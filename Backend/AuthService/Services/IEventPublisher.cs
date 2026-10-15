using Shared.Events;

namespace AuthService.Services;

public interface IEventPublisher
{
    Task PublishUserRegisteredAsync(UserRegisteredEvent @event);
    Task PublishUserUpdatedAsync(UserUpdatedEvent @event);
}
