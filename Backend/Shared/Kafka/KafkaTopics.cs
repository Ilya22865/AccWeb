namespace Shared.Kafka;

/// <summary>Имена топиков Kafka, используемые сервисами.</summary>
public static class KafkaTopics
{
    /// <summary>
    /// Публикуется AuthService при регистрации пользователя,
    /// читается DriverService (создаёт профиль пилота).
    /// </summary>
    public const string UserRegistered = "user.registered";
}