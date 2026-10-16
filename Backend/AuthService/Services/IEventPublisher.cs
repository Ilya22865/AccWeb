using Shared.Events;

namespace AuthService.Services;

// Контракт публикации событий аутентификации в брокер.
public interface IEventPublisher
{
    // Публикует событие о регистрации нового пользователя.
    Task PublishUserRegisteredAsync(UserRegisteredEvent @event);
    // Публикует событие об изменении данных пользователя.
    Task PublishUserUpdatedAsync(UserUpdatedEvent @event);
}
