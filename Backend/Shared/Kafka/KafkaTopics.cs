namespace Shared.Kafka;

// Перечисление имён топиков Kafka (основные топики и топики DLQ).
public static class KafkaTopics
{
    // Топик события регистрации пользователя.
    public const string UserRegistered = "user.registered";

    // Топик события обновления профиля пользователя.
    public const string UserUpdated = "user.updated";

    // Dead-letter топик для необработанных событий регистрации.
    public const string UserRegisteredDlq = "user.registered.dlq";

    // Dead-letter топик для необработанных событий обновления.
    public const string UserUpdatedDlq = "user.updated.dlq";

    // Топик события окончания гонки
    public const string RaceFinished = "race.finished";

    // Топик для необработанных событий окончания гонок
    public const string RaceFinishedDlq = "race.finished.dlq";

    // Топик события отмены гонки
    public const string RaceCancelled = "race.cancelled";

    // Dead-letter топик для необработанных событий отмены гонок
    public const string RaceCancelledDlq = "race.cancelled.dlq";
}
