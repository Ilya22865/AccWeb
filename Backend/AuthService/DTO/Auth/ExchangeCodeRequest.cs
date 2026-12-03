namespace AuthService.DTO.Auth;

// Запрос обмена одноразового кода (из редиректа Steam-callback) на токены.
public record ExchangeCodeRequest(string Code);

// Запрос выхода: refresh-токен текущей сессии.
public record LogoutRequest(string RefreshToken);
