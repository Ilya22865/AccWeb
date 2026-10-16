using System.Security.Claims;

namespace Shared.Auth;

// Хелперы для извлечения данных пользователя из ClaimsPrincipal.
public static class ClaimsPrincipalExtensions
{
    // Возвращает id пользователя из claim NameIdentifier или null, если его нет/не число.
    public static int? GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }
}
