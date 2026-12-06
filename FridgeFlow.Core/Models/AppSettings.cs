namespace FridgeFlow.Models;

public class AppSettings
{

    public int ExpirationWarningDays { get; set; } = 3;
    public bool FirstRunDone { get; set; }
    public string Theme { get; set; } = "Light";
    public string Version { get; set; } = "1.0.0";
}
