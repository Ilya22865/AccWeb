using System.Text.Json;

namespace AuthService.Services {
    // Проверяет существование email через API Hunter.io (при отсутствии ключа считает валидным).
    public class EmailValidator : IEmailValidator {
        private static readonly HttpClient _httpClient = new HttpClient();
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailValidator> _logger;

        public EmailValidator(IConfiguration configuration, ILogger<EmailValidator> logger) {
            _configuration = configuration;
            _logger = logger;
        }

        // Возвращает true, если email признан валидным (или проверка недоступна).
        public async Task<bool> IsValid(string email) {
            try {
                var apiKey = _configuration["Hunter:apiKey"];
                if(string.IsNullOrEmpty(apiKey)) return true;
                var url = $"https://api.hunter.io/v2/email-verifier?email={Uri.EscapeDataString(email)}&api_key={apiKey}";
                using var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                    return false;

                using var jsonDoc = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
                var root = jsonDoc.RootElement;

                if (root.TryGetProperty("data", out var dataElement) && dataElement.TryGetProperty("status", out var statusElement))
                    return statusElement.GetString() == "valid";

                return false;
            }
            catch { 
              _logger.LogWarning("Email validation failed");
              return true;
            }
        }
    }
}
