namespace AuthService.DTO.Auth;

// Запрос на обновление токена: содержит текущий refresh-токен.
public record RefreshTokenRequest(string RefreshToken);

// Ответ с новой парой access/refresh токенов.
public record RefreshTokenResponse(
    string AccessToken,
    string RefreshToken
);