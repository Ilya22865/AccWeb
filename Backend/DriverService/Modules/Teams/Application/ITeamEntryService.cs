using DriverService.Modules.Teams.Contracts;

namespace DriverService.Modules.Teams.Application;

public interface ITeamEntryService
{
    Task<IReadOnlyList<TeamEntryResponse>> GetEntriesAsync(
        int teamId,
        int? raceId,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<TeamEntryResponse>> GetEntriesForRaceAsync(
        int raceId,
        CancellationToken ct = default
    );

    Task<TeamEntryResponse?> GetEntryAsync(
        int teamId,
        int entryId,
        CancellationToken ct = default
    );

    Task<TeamEntryResponse> CreateEntryAsync(
        int teamId,
        int authUserId,
        CreateTeamEntryRequest request,
        CancellationToken ct = default
    );

    Task<TeamEntryResponse> UpdateEntryAsync(
        int teamId,
        int entryId,
        int authUserId,
        UpdateTeamEntryRequest request,
        CancellationToken ct = default
    );

    Task DeleteEntryAsync(
        int teamId,
        int entryId,
        int authUserId,
        CancellationToken ct = default
    );
}
