namespace Shared.Events;

// Событие завершения гонки: содержит список участников с их результатами.
// Рейтинги в событии не передаются: DriverService считает по собственным данным.
// SchemaVersion — версия контракта для безопасной эволюции событий.
public record RaceFinishedEvent(int RaceId, List<Participant> Participants, int SchemaVersion = 1);

// Участник гонки: кто, в какой команде и какое место занял.
public record Participant(int AuthUserId, int Position, int TeamId);

// Событие отмены гонки: DriverService должен снять заявки на неё.
public record RaceCancelledEvent(int RaceId, int SchemaVersion = 1);
