using DriverService.Modules.Drivers.Infrastructure;
using DriverService.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Modules.Notifications;

public interface INotificationService
{
    Task<PagedResponse<NotificationResponse>> GetAsync(
        int authUserId,
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken ct = default
    );
    Task<int> GetUnreadCountAsync(int authUserId, CancellationToken ct = default);
    Task MarkReadAsync(int authUserId, int notificationId, CancellationToken ct = default);
    Task MarkAllReadAsync(int authUserId, CancellationToken ct = default);
}

public class NotificationService(AppDbContext context) : INotificationService
{
    private async Task<int> GetDriverIdAsync(int authUserId, CancellationToken ct) =>
        await context
            .Drivers.Where(d => d.AuthUserId == authUserId)
            .Select(d => (int?)d.Id)
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Driver profile not found");

    public async Task<PagedResponse<NotificationResponse>> GetAsync(
        int authUserId,
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken ct = default
    )
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);
        var driverId = await GetDriverIdAsync(authUserId, ct);

        var query = context.Notifications.AsNoTracking().Where(n => n.DriverId == driverId);
        if (unreadOnly)
            query = query.Where(n => n.ReadAt == null);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationResponse(
                n.Id,
                n.Type,
                n.Title,
                n.Body,
                n.TeamId,
                n.RaceId,
                n.ReadAt != null,
                n.CreatedAt
            ))
            .ToListAsync(ct);

        return new PagedResponse<NotificationResponse>(
            items,
            page,
            pageSize,
            total,
            (int)Math.Ceiling(total / (double)pageSize)
        );
    }

    public async Task<int> GetUnreadCountAsync(int authUserId, CancellationToken ct = default)
    {
        var driverId = await GetDriverIdAsync(authUserId, ct);
        return await context.Notifications.CountAsync(
            n => n.DriverId == driverId && n.ReadAt == null,
            ct
        );
    }

    public async Task MarkReadAsync(int authUserId, int notificationId, CancellationToken ct = default)
    {
        var driverId = await GetDriverIdAsync(authUserId, ct);
        var notification =
            await context.Notifications.FirstOrDefaultAsync(
                n => n.Id == notificationId && n.DriverId == driverId,
                ct
            ) ?? throw new NotFoundException("Notification not found");

        notification.MarkRead();
        await context.SaveChangesAsync(ct);
    }

    public async Task MarkAllReadAsync(int authUserId, CancellationToken ct = default)
    {
        var driverId = await GetDriverIdAsync(authUserId, ct);
        var now = DateTime.UtcNow;
        await context
            .Notifications.Where(n => n.DriverId == driverId && n.ReadAt == null)
            .ExecuteUpdateAsync(
                set => set.SetProperty(n => n.ReadAt, now).SetProperty(n => n.UpdatedAt, now),
                ct
            );
    }
}
