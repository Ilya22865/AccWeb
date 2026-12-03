using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Shared.Kafka;

/// <summary>
/// Фабрика подключений к Apache Kafka (клиент Confluent.Kafka).
/// Регистрируется как singleton. Продюсеры и консьюмеры создаются по требованию,
/// поэтому сервис стартует, даже если брокер ещё не поднят — Kafka сама
/// переподключится, когда тот появится.
/// </summary>
public class KafkaConnection
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<KafkaConnection> _logger;

    public KafkaConnection(IConfiguration configuration, ILogger<KafkaConnection> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>Адрес брокера: берётся из Kafka:BootstrapServers (по умолчанию 127.0.0.1:9092).</summary>
    public string BootstrapServers => _configuration["Kafka:BootstrapServers"] ?? "127.0.0.1:9092";

    // Создаёт продюсер с идемпотентной доставкой и подтверждением от всех реплик.
    public IProducer<Null, string> CreateProducer()
    {
        var config = new ProducerConfig
        {
            BootstrapServers = BootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true,
            MessageTimeoutMs = 10000,
        };

        return new ProducerBuilder<Null, string>(config).Build();
    }

    // Создаёт консьюмер для указанной группы с ручным коммитом оффсета.
    public IConsumer<Null, string> CreateConsumer(string groupId)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = BootstrapServers,
            GroupId = groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // Коммит оффсета делаем вручную после успешной обработки (at-least-once).
            EnableAutoCommit = false,
        };

        return new ConsumerBuilder<Null, string>(config).Build();
    }

    /// <summary>
    /// Создаёт топик, если его ещё нет. Не кидает исключение при недоступном брокере,
    /// а просто логирует — продюсер/консьюмер сами поднимутся, когда брокер появится.
    /// </summary>
    public async Task EnsureTopicExistsAsync(
        string topic,
        int? partitions = null,
        CancellationToken ct = default
    )
    {
        try
        {
            using var admin = new AdminClientBuilder(new AdminClientConfig
            {
                BootstrapServers = BootstrapServers
            }).Build();

            // GetMetadata без имени топика не провоцирует auto-create на брокере.
            var metadata = admin.GetMetadata(TimeSpan.FromSeconds(5));
            if (metadata.Topics.Any(t => t.Topic == topic && t.Error.Code == ErrorCode.NoError))
                return;

            var partitionCount = partitions ?? _configuration.GetValue("Kafka:Partitions", 1);
            var replicationFactor = _configuration.GetValue("Kafka:ReplicationFactor", 1);

            await admin.CreateTopicsAsync(new[]
            {
                new TopicSpecification
                {
                    Name = topic,
                    NumPartitions = partitionCount,
                    ReplicationFactor = (short)replicationFactor
                }
            }, new CreateTopicsOptions { RequestTimeout = TimeSpan.FromSeconds(10) });

            Console.WriteLine($"[Kafka] Топик '{topic}' создан");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось создать топик {Topic}", topic);
        }
    }
}