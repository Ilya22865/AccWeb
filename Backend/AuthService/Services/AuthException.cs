namespace AuthService.Services;

/// <summary>Ошибка аутентификации (неверный/просроченный токен или код) — отвечаем 401.</summary>
public class AuthException(string message) : Exception(message);
