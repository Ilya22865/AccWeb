using DriverService.Data;
using DriverService.DTO;
using DriverService.Models;
using Microsoft.EntityFrameworkCore;

namespace DriverService.Services;

// TODO (Phase 3): реализация профиля пилота — оставлена пользователю.
// Незаконченные методы намеренно закомментированы, чтобы решение собиралось.
// Сервис профиля пилота: чтение и обновление записей в БД.
public class DriverService : IDriverService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    // Внедряет контекст БД и конфигурацию.
    public DriverService(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    // Преобразует сущность пилота в DTO ответа.
    private static ProfileResponse MapProfile(Driver driver) =>
        new(
            Id: driver.Id,
            FullName: driver.FullName,
            NickName: driver.NickName,
            Country: driver.Country?.ToUpperInvariant(),
            AvatarUrl: driver.AvatarUrl,
            Rating: driver.Rating,
            Rank: driver.Rank,
            RacesCount: driver.RacesCount,
            WinsCount: driver.WinsCount,
            TopTenCount: driver.TopTenCount,
            PodiumsCount: driver.PodiumsCount
        );

    // Возвращает профиль пилота по id авторизованного пользователя.
    public async Task<ProfileResponse?> GetMeAsync(int authUserId, CancellationToken ct = default)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(
            d => d.AuthUserId == authUserId,
            ct
        );
        return driver is null ? null : MapProfile(driver);
    }

    // Возвращает профиль пилота по идентификатору записи.
    public async Task<ProfileResponse?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var driver = await _context.Drivers.FindAsync([id], ct);
        return driver is null ? null : MapProfile(driver);
    }

    // Обновляет профиль текущего пилота по данным запроса.
    public async Task<ProfileResponse?> UpdateMeAsync(
        int authUserId,
        UpdateProfileRequest request,
        CancellationToken ct = default
    )
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(
            d => d.AuthUserId == authUserId,
            ct
        );
        if (driver is null)
            return null;
        driver.FullName = request.FullName.Trim();
        driver.Country = string.IsNullOrWhiteSpace(request.Country)
            ? null
            : request.Country.ToUpperInvariant();
        await _context.SaveChangesAsync(ct);
        return MapProfile(driver);
    }
}
