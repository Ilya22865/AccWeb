namespace AuthService.Services {
    // Контракт проверки валидности email.
    public interface IEmailValidator {
        // Возвращает true, если email валиден.
        Task<bool> IsValid(string email);
    }
}
