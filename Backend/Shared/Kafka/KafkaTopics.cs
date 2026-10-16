namespace Shared.Kafka;

public static class KafkaTopics
{
    public const string UserRegistered = "user.registered";
    public const string UserUpdated = "user.updated";

    public const string UserRegisteredDlq = "user.registered.dlq";
    public const string UserUpdatedDlq = "user.updated.dlq";
}
