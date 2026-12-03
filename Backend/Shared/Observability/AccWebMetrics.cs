using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Shared.Observability;

/// <summary>
/// Метрики и ActivitySource без обязательной зависимости от конкретного экспортёра.
/// Имена Meter/Source регистрируются в OpenTelemetry в <see cref="ObservabilityExtensions"/>.
///
/// Единицы измерения намеренно не задаются: Prometheus-экспортёр OTel добавляет
/// суффикс из unit, а предсказуемые имена вроде <c>accweb_outbox_pending</c>
/// важнее «красивых» единиц в Grafana.
/// </summary>
public static class AccWebMetrics
{
    public const string MeterName = "AccWeb";
    public const string ActivitySourceName = "AccWeb.Kafka";

    public static readonly Meter Meter = new(MeterName, "1.0.0");

    // ---------- HTTP ----------
    public static readonly Counter<long> HttpRequests = Meter.CreateCounter<long>(
        "accweb.http.requests"
    );

    public static readonly Histogram<double> HttpRequestDuration = Meter.CreateHistogram<double>(
        "accweb.http.request.duration",
        "s"
    );

    // ---------- Outbox ----------
    public static readonly Counter<long> OutboxPublished = Meter.CreateCounter<long>(
        "accweb.outbox.published"
    );

    public static readonly Counter<long> OutboxFailed = Meter.CreateCounter<long>(
        "accweb.outbox.failed"
    );

    public static readonly Counter<long> OutboxDeadLettered = Meter.CreateCounter<long>(
        "accweb.outbox.dead_lettered"
    );

    public static readonly Gauge<long> OutboxPending = Meter.CreateGauge<long>(
        "accweb.outbox.pending"
    );

    public static readonly Gauge<long> OutboxDeadLetters = Meter.CreateGauge<long>(
        "accweb.outbox.dead_letters"
    );

    public static readonly Gauge<double> OutboxOldestPendingAgeSeconds = Meter.CreateGauge<double>(
        "accweb.outbox.oldest_pending_age_seconds"
    );

    // ---------- Kafka ----------
    public static readonly Counter<long> KafkaProcessed = Meter.CreateCounter<long>(
        "accweb.kafka.processed"
    );

    public static readonly Counter<long> KafkaDeadLettered = Meter.CreateCounter<long>(
        "accweb.kafka.dead_lettered"
    );

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName, "1.0.0");
}
