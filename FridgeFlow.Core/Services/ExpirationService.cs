using FridgeFlow.Models;

namespace FridgeFlow.Services;
public class ExpirationService
{
    private readonly AppSettings _settings;

    public ExpirationService(AppSettings settings) => _settings = settings;

    public int WarningDays => _settings.ExpirationWarningDays;

    public int DaysLeft(DateOnly expiration, DateOnly today) => expiration.DayNumber - today.DayNumber;

    public ExpirationStatus StatusOf(Product product, DateOnly today)
    {
        var days = DaysLeft(product.ExpirationDate, today);
        if (days < 0) return ExpirationStatus.Expired;
        return days <= _settings.ExpirationWarningDays ? ExpirationStatus.Soon : ExpirationStatus.Fresh;
    }

    public bool IsUrgent(DateOnly expiration, DateOnly today) =>
        DaysLeft(expiration, today) >= 0 && DaysLeft(expiration, today) <= _settings.ExpirationWarningDays;

    public static (string Text, string Color) Label(ExpirationStatus status) => status switch
    {
        ExpirationStatus.Fresh => ("Свежий", "green"),
        ExpirationStatus.Soon => ("Скоро", "yellow"),
        _ => ("Просрочен", "red")
    };
}
