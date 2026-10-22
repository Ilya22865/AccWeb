// Событие завершения гонки: содержит список участников с их результатами.
public record RaceFinishedEvent(int RaceId, List<Participant> Participants);

// Участник гонки: кто, какое место занял и какой рейтинг имел на момент финиша.
public record Participant(int AuthUserId, int Position, int Rating, int TeamId);
