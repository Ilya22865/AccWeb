public record RaceFinishedEvent(
    int AuthUserId,
    int RaceId,
    int Position,
    int TotalParticipants,
    int RatingDelta
);
