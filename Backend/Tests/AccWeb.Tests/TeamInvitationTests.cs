using System.Reflection;
using DriverService.Modules.Teams.Domain;
using Shared.Domain;

namespace AccWeb.Tests;

public class TeamInvitationTests
{
    private static TeamInvitation NewInvitation() => TeamInvitation.Create(1, 2, 3);

    // ExpiresAt имеет private set — в тесте сдвигаем срок в прошлое через reflection.
    private static void SetExpiresAt(TeamInvitation invitation, DateTime value) =>
        typeof(TeamInvitation)
            .GetProperty(nameof(TeamInvitation.ExpiresAt), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(invitation, value);

    [Fact]
    public void New_invitation_is_pending_and_expires_in_about_seven_days()
    {
        var invitation = NewInvitation();

        Assert.Equal(TeamInvitationStatus.Invited, invitation.Status);
        Assert.NotNull(invitation.ExpiresAt);
        var left = invitation.ExpiresAt!.Value - DateTime.UtcNow;
        Assert.InRange(left.TotalDays, 6.99, 7.01);
        Assert.False(invitation.IsExpired(DateTime.UtcNow));
    }

    [Fact]
    public void Accept_changes_status_once()
    {
        var invitation = NewInvitation();

        invitation.Accept();

        Assert.Equal(TeamInvitationStatus.Accepted, invitation.Status);
        Assert.Throws<ConflictException>(() => invitation.Accept());
        Assert.Throws<ConflictException>(() => invitation.Reject());
    }

    [Fact]
    public void Reject_changes_status_once()
    {
        var invitation = NewInvitation();

        invitation.Reject();

        Assert.Equal(TeamInvitationStatus.Rejected, invitation.Status);
        Assert.Throws<ConflictException>(() => invitation.Accept());
    }

    [Fact]
    public void Owner_can_cancel_pending_invitation()
    {
        var invitation = NewInvitation();

        invitation.Cancel();

        Assert.Equal(TeamInvitationStatus.Cancelled, invitation.Status);
        Assert.NotNull(invitation.RespondedAt);
    }

    [Fact]
    public void Cancelled_invitation_cannot_be_accepted_or_cancelled_again()
    {
        var invitation = NewInvitation();
        invitation.Cancel();

        Assert.Throws<ConflictException>(() => invitation.Accept());
        Assert.Throws<ConflictException>(() => invitation.Cancel());
    }

    [Fact]
    public void Accepted_invitation_cannot_be_cancelled()
    {
        var invitation = NewInvitation();
        invitation.Accept();

        Assert.Throws<ConflictException>(() => invitation.Cancel());
    }

    [Fact]
    public void Expired_invitation_cannot_be_accepted_or_rejected()
    {
        var invitation = NewInvitation();
        SetExpiresAt(invitation, DateTime.UtcNow.AddMinutes(-1));

        Assert.True(invitation.IsExpired(DateTime.UtcNow));
        Assert.Throws<ConflictException>(() => invitation.Accept());
        Assert.Throws<ConflictException>(() => invitation.Reject());
    }

    [Fact]
    public void Expire_marks_only_expired_invitations()
    {
        var fresh = NewInvitation();
        fresh.Expire();
        Assert.Equal(TeamInvitationStatus.Invited, fresh.Status);

        var old = NewInvitation();
        SetExpiresAt(old, DateTime.UtcNow.AddMinutes(-1));
        old.Expire();
        Assert.Equal(TeamInvitationStatus.Expired, old.Status);
    }

    [Fact]
    public void Status_values_are_stable_because_they_are_stored_as_numbers()
    {
        Assert.Equal(0, (int)TeamInvitationStatus.Invited);
        Assert.Equal(1, (int)TeamInvitationStatus.Rejected);
        Assert.Equal(2, (int)TeamInvitationStatus.Accepted);
        Assert.Equal(3, (int)TeamInvitationStatus.Cancelled);
        Assert.Equal(4, (int)TeamInvitationStatus.Expired);
    }
}
