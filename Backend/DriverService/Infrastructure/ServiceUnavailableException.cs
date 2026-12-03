namespace DriverService.Infrastructure;

/// <summary>Зависимый сервис недоступен: отдаём клиенту 503, а не 500.</summary>
public class ServiceUnavailableException(string message, Exception? inner = null)
    : Exception(message, inner);
