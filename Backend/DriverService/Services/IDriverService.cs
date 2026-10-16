using DriverService.DTO;

namespace DriverService.Services;

// Контракт сервиса профиля пилота.
public interface IDriverService
{
    // Получает профиль по id авторизованного пользователя.
    Task<ProfileResponse?> GetMeAsync(int authUserId, CancellationToken ct = default);
    // Получает профиль по идентификатору пилота.
    Task<ProfileResponse?> GetByIdAsync(int id, CancellationToken ct = default);
    // Обновляет профиль текущего пилота.
    Task<ProfileResponse?> UpdateMeAsync(
        int authUserId,
        UpdateProfileRequest request,
        CancellationToken ct = default
    );
}
