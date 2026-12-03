using RaceDirectorService.Domain;
using Shared.Domain;

namespace AccWeb.Tests;

public class RaceTests
{
    private const int Creator = 10;
    private const int Stranger = 99;

    private static Race NewRace() =>
        Race.Create("Spa 24h", "Spa", DateTime.UtcNow.AddDays(7), 10, null, Creator);

    private static List<RaceResult> Results(params (int user, int team, int pos)[] items) =>
        items.Select(i => RaceResult.Create(i.user, i.team, i.pos, null)).ToList();

    private static Race InProgressRace()
    {
        var race = NewRace();
        race.Start(Creator, false);
        return race;
    }

    [Fact]
    public void New_race_is_scheduled_and_open_for_registration()
    {
        var race = NewRace();

        Assert.Equal(RaceStatus.Scheduled, race.Status);
        Assert.True(race.IsRegistrationOpen);
    }

    [Fact]
    public void Race_cannot_start_in_the_past()
    {
        Assert.Throws<DomainException>(() =>
            Race.Create("Past", "Track", DateTime.UtcNow.AddMinutes(-1), 10, null, Creator)
        );
    }

    [Fact]
    public void Full_lifecycle_moves_through_all_statuses()
    {
        var race = NewRace();

        race.CloseRegistration(Creator, false);
        Assert.Equal(RaceStatus.RegistrationClosed, race.Status);
        Assert.False(race.IsRegistrationOpen);

        race.Start(Creator, false);
        Assert.Equal(RaceStatus.InProgress, race.Status);

        race.Finish(Results((1, 1, 1), (2, 2, 2)), Creator, false);
        Assert.Equal(RaceStatus.Finished, race.Status);
        Assert.Equal(2, race.Results.Count);
    }

    [Fact]
    public void Registration_can_be_reopened_after_closing()
    {
        var race = NewRace();
        race.CloseRegistration(Creator, false);

        race.OpenRegistration(Creator, false);

        Assert.Equal(RaceStatus.Scheduled, race.Status);
    }

    [Fact]
    public void Open_registration_requires_closed_registration()
    {
        var race = NewRace();

        Assert.Throws<ConflictException>(() => race.OpenRegistration(Creator, false));
    }

    [Fact]
    public void Close_registration_twice_is_a_conflict()
    {
        var race = NewRace();
        race.CloseRegistration(Creator, false);

        Assert.Throws<ConflictException>(() => race.CloseRegistration(Creator, false));
    }

    [Fact]
    public void Race_can_start_straight_from_scheduled()
    {
        var race = NewRace();

        race.Start(Creator, false);

        Assert.Equal(RaceStatus.InProgress, race.Status);
    }

    [Fact]
    public void Cannot_finish_race_that_has_not_started()
    {
        var race = NewRace();

        Assert.Throws<ConflictException>(() =>
            race.Finish(Results((1, 1, 1)), Creator, false)
        );
    }

    [Fact]
    public void Cannot_finish_twice()
    {
        var race = InProgressRace();
        race.Finish(Results((1, 1, 1)), Creator, false);

        Assert.Throws<ConflictException>(() =>
            race.Finish(Results((1, 1, 1)), Creator, false)
        );
    }

    [Fact]
    public void Cannot_edit_race_after_start()
    {
        var race = InProgressRace();

        Assert.Throws<ConflictException>(() =>
            race.Update("New name", null, null, null, null, Creator, false)
        );
    }

    [Fact]
    public void Can_edit_race_before_start()
    {
        var race = NewRace();

        race.Update("New name", null, null, null, null, Creator, false);

        Assert.Equal("New name", race.Name);
    }

    [Fact]
    public void Stranger_cannot_change_race_but_admin_can()
    {
        var race = NewRace();

        Assert.Throws<ForbiddenException>(() => race.CloseRegistration(Stranger, false));

        race.CloseRegistration(Stranger, isAdmin: true);
        Assert.Equal(RaceStatus.RegistrationClosed, race.Status);
    }

    [Theory]
    [InlineData(RaceStatus.Scheduled)]
    [InlineData(RaceStatus.RegistrationClosed)]
    [InlineData(RaceStatus.InProgress)]
    public void Race_can_be_cancelled_until_it_finishes(RaceStatus from)
    {
        var race = NewRace();
        if (from == RaceStatus.RegistrationClosed)
            race.CloseRegistration(Creator, false);
        if (from == RaceStatus.InProgress)
            race.Start(Creator, false);

        race.Cancel(Creator, false);

        Assert.Equal(RaceStatus.Cancelled, race.Status);
    }

    [Fact]
    public void Finished_or_cancelled_race_cannot_be_cancelled()
    {
        var finished = InProgressRace();
        finished.Finish(Results((1, 1, 1)), Creator, false);
        Assert.Throws<ConflictException>(() => finished.Cancel(Creator, false));

        var cancelled = NewRace();
        cancelled.Cancel(Creator, false);
        Assert.Throws<ConflictException>(() => cancelled.Cancel(Creator, false));
    }

    [Fact]
    public void Cancelled_race_cannot_start()
    {
        var race = NewRace();
        race.Cancel(Creator, false);

        Assert.Throws<ConflictException>(() => race.Start(Creator, false));
    }

    [Fact]
    public void Finish_rejects_empty_results()
    {
        var race = InProgressRace();

        Assert.Throws<DomainException>(() => race.Finish(new List<RaceResult>(), Creator, false));
        Assert.Equal(RaceStatus.InProgress, race.Status);
    }

    [Fact]
    public void Finish_rejects_gaps_in_positions()
    {
        var race = InProgressRace();

        Assert.Throws<DomainException>(() =>
            race.Finish(Results((1, 1, 1), (2, 2, 3)), Creator, false)
        );
    }

    [Fact]
    public void Finish_rejects_duplicate_positions()
    {
        var race = InProgressRace();

        Assert.Throws<DomainException>(() =>
            race.Finish(Results((1, 1, 1), (2, 2, 1)), Creator, false)
        );
    }

    [Fact]
    public void Finish_rejects_same_driver_twice()
    {
        var race = InProgressRace();

        Assert.Throws<DomainException>(() =>
            race.Finish(Results((1, 1, 1), (1, 1, 2)), Creator, false)
        );
    }

    [Fact]
    public void Finish_accepts_results_given_in_any_order()
    {
        var race = InProgressRace();

        race.Finish(Results((3, 3, 3), (1, 1, 1), (2, 2, 2)), Creator, false);

        Assert.Equal(RaceStatus.Finished, race.Status);
    }

    [Fact]
    public void Failed_finish_does_not_leave_partial_results()
    {
        var race = InProgressRace();

        Assert.Throws<DomainException>(() =>
            race.Finish(Results((1, 1, 1), (2, 2, 5)), Creator, false)
        );

        Assert.Empty(race.Results);
    }

    [Theory]
    [InlineData(RaceStatus.InProgress)]
    [InlineData(RaceStatus.Finished)]
    public void Started_or_finished_race_cannot_be_deleted(RaceStatus status)
    {
        var race = InProgressRace();
        if (status == RaceStatus.Finished)
            race.Finish(Results((1, 1, 1)), Creator, false);

        Assert.Throws<ConflictException>(() => race.EnsureCanDelete(Creator, false));
    }

    [Fact]
    public void Scheduled_or_cancelled_race_can_be_deleted()
    {
        var race = NewRace();
        race.EnsureCanDelete(Creator, false);

        race.Cancel(Creator, false);
        race.EnsureCanDelete(Creator, false);
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 0)]
    public void Result_requires_positive_ids_and_position(int user, int team, int pos)
    {
        Assert.Throws<DomainException>(() => RaceResult.Create(user, team, pos, null));
    }

    [Fact]
    public void Result_rejects_non_positive_best_lap()
    {
        Assert.Throws<DomainException>(() => RaceResult.Create(1, 1, 1, 0));
    }
}
