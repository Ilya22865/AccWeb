namespace Shared.Kafka;

/// <summary>Имена топиков Kafka, используемые сервисами.</summary>
public static class KafkaTopics
{
    /// <summary>
    /// Публикуется AuthService при регистрации пользователя,
    /// читается DriverService (создаёт профиль пилота).
    /// </summary>
    public const string UserRegistered = "user.registered";

    /// <summary>
    /// Публикуется AuthService при входе, если Steam-ник/аватар изменились.
    /// Читается DriverService (синхронизирует ник/аватар в профиле пилота).
    /// </summary>
    public const string UserUpdated = "user.updated";
}
