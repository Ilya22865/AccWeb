using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using DriverService.Infrastructure;

namespace DriverService.Modules.Races;

/// <summary>Статусы гонки, как их отдаёт RaceDirectorService (строкой).</summary>
public static class RaceStatuses
{
    public const string Scheduled = "Scheduled";
    public const string RegistrationClosed = "RegistrationClosed";
    public const string InProgress = "InProgress";
}

public record RaceInfo(int Id, string Status, string? Name = null);

public interface IRaceDirectorClient
{
    /// <summary>Возвращает гонку или null, если RaceDirectorService ответил 404.</summary>
    Task<RaceInfo?> GetRaceAsync(int raceId, CancellationToken ct = default);

    /// <summary>Статусы пачки гонок одним запросом (без N+1).</summary>
    Task<IReadOnlyDictionary<int, string>> GetStatusesAsync(
        IReadOnlyCollection<int> raceIds,
        CancellationToken ct = default
    );
}

public class RaceDirectorClient(HttpClient http) : IRaceDirectorClient
{
    private const int MaxAttempts = 3;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<RaceInfo?> GetRaceAsync(int raceId, CancellationToken ct = default)
    {
        using var response = await SendWithRetryAsync($"/api/races/{raceId}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RaceInfo>(Json, ct);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetStatusesAsync(
        IReadOnlyCollection<int> raceIds,
        CancellationToken ct = default
    )
    {
        var ids = raceIds.Where(id => id > 0).Distinct().Take(200).ToArray();
        if (ids.Length == 0)
            return new Dictionary<int, string>();

        var query = string.Join("&", ids.Select(id => $"ids={id}"));
        using var response = await SendWithRetryAsync($"/api/races/statuses?{query}", ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<Dictionary<int, string>>(Json, ct);
        return result ?? new Dictionary<int, string>();
    }

    /// <summary>
    /// До 3 попыток с коротким backoff. Сеть/5xx считаются временными;
    /// отмена вызывающего кода сразу пробрасывается наружу.
    /// </summary>
    private async Task<HttpResponseMessage> SendWithRetryAsync(
        string url,
        CancellationToken ct
    )
    {
        Exception? lastError = null;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                var response = await http.GetAsync(url, ct);
                if ((int)response.StatusCode >= 500)
                {
                    lastError = new HttpRequestException(
                        $"RaceDirectorService вернул {(int)response.StatusCode}"
                    );
                    response.Dispose();
                }
                else
                {
                    return response;
                }
            }
            catch (Exception ex)
                when ((ex is HttpRequestException || ex is TaskCanceledException)
                    && !ct.IsCancellationRequested
                )
            {
                lastError = ex;
            }

            if (attempt < MaxAttempts)
                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), ct);
        }

        throw new ServiceUnavailableException(
            "Race service is unavailable, try again later",
            lastError
        );
    }
}
