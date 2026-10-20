public record RaceFinishedEvent(int RaceId, List<Participant> Participants);

public record Participant(int AuthUserId, int Position, int Rating);
