using System.Globalization;

namespace FridgeFlow.Services;

public static class UnitConverter
{
    public static (string BaseUnit, decimal Factor) Info(string unit)
    {
        var u = (unit ?? "").Trim().ToLowerInvariant();
        return u switch
        {
            "кг" => ("г", 1000m),
            "г" or "гр" => ("г", 1m),
            "л" => ("мл", 1000m),
            "мл" => ("мл", 1m),
            _ => (u, 1m)
        };
    }

    public static bool Compatible(string a, string b) => Info(a).BaseUnit == Info(b).BaseUnit;

    public static decimal ToBase(decimal qty, string unit) => qty * Info(unit).Factor;

    public static decimal FromBase(decimal baseQty, string unit) => baseQty / Info(unit).Factor;

    public static string Fmt(decimal value) => value.ToString("0.##", CultureInfo.GetCultureInfo("ru-RU"));
}
