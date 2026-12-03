using DriverService.Modules.Drivers.Domain;
using Shared.Domain;

namespace DriverService.Modules.Teams.Domain;

public enum TeamInvitationStatus
{
    // Значения хранятся в БД числами — порядок менять нельзя, новые только в конец.
    Invited = 0,
    Rejected = 1,
    Accepted = 2,
    Cancelled = 3,
    Expired = 4,
}

public class TeamInvitation : BaseEntity
{
    public int TeamId { get; private set; }
    public int InvitedDriverId { get; private set; }
    public int InvitedByDriverId { get; private set; }

    /// <summary>Срок жизни приглашения. null — у старых записей срока нет.</summary>
    public DateTime? ExpiresAt { get; private set; }

    public DateTime? RespondedAt { get; private set; }
    public TeamInvitationStatus Status { get; private set; }

    public Team Team { get; private set; } = null!;
    public Driver InvitedDriver { get; private set; } = null!;
    public Driver InvitedByDriver { get; private set; } = null!;

    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public bool IsExpired(DateTime now) =>
        Status == TeamInvitationStatus.Invited && ExpiresAt is not null && ExpiresAt <= now;

    public static TeamInvitation Create(int teamId, int invitedDriverId, int invitedByDriverId)
    {
        return new TeamInvitation
        {
            TeamId = teamId,
            InvitedDriverId = invitedDriverId,
            InvitedByDriverId = invitedByDriverId,
            ExpiresAt = DateTime.UtcNow + Lifetime,
        };
    }

    public void Accept()
    {
        EnsureCanRespond();
        Status = TeamInvitationStatus.Accepted;
        RespondedAt = DateTime.UtcNow;
    }

    public void Reject()
    {
        EnsureCanRespond();

        Status = TeamInvitationStatus.Rejected;
        RespondedAt = DateTime.UtcNow;
    }

    /// <summary>Отмена владельцем команды, пока приглашение не обработано.</summary>
    public void Cancel()
    {
        if (Status != TeamInvitationStatus.Invited)
            throw new ConflictException("Invitation has already been processed");
        Status = TeamInvitationStatus.Cancelled;
        RespondedAt = DateTime.UtcNow;
    }

    /// <summary>Помечает просроченное приглашение; на непросроченное не влияет.</summary>
    public void Expire()
    {
        if (!IsExpired(DateTime.UtcNow))
            return;
        Status = TeamInvitationStatus.Expired;
        RespondedAt = DateTime.UtcNow;
    }

    private void EnsureCanRespond()
    {
        if (Status != TeamInvitationStatus.Invited)
            throw new ConflictException("Invitation has already been processed");
        if (IsExpired(DateTime.UtcNow))
            throw new ConflictException("Invitation has expired");
    }
}
