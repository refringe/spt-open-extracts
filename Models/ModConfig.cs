using System.Text.Encodings.Web;
using System.Text.Json;

namespace OpenExtracts.Models;

public class ModConfig
{
    public const int MaxPaymentNumber = 65535;

    public GeneralSettings General { get; set; } = new();
    public ExtractSettings Extracts { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
        IndentSize = 4,
    };

    /// <summary>Maps SPT database location keys to their config key and human-readable label.</summary>
    public static readonly Dictionary<string, (string ConfigKey, string Label)> LocationMap = new()
    {
        ["Bigmap"] = ("customs", "Customs"),
        ["Factory4Day"] = ("factoryDay", "Factory (Day)"),
        ["Factory4Night"] = ("factoryNight", "Factory (Night)"),
        ["Interchange"] = ("interchange", "Interchange"),
        ["Laboratory"] = ("laboratory", "Laboratory"),
        ["Labyrinth"] = ("labyrinth", "Labyrinth"),
        ["Lighthouse"] = ("lighthouse", "Lighthouse"),
        ["RezervBase"] = ("reserve", "Reserve"),
        ["Sandbox"] = ("groundZero", "Ground Zero"),
        ["SandboxHigh"] = ("groundZeroHigh", "Ground Zero (High-level)"),
        ["Shoreline"] = ("shoreline", "Shoreline"),
        ["TarkovStreets"] = ("streets", "Streets of Tarkov"),
        ["Woods"] = ("woods", "Woods"),
    };

    public static ModConfig FromJson(string json)
    {
        return JsonSerializer.Deserialize<ModConfig>(json, JsonOptions) ?? CreateDefault();
    }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, JsonOptions);
    }

    public static ModConfig CreateDefault()
    {
        return new ModConfig();
    }

    /// <summary>Returns a description of every value that falls outside its allowed range.</summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (Extracts.MaxExtractionTime < 0)
        {
            errors.Add("extracts.maxExtractionTime must not be negative");
        }

        foreach (var (location, chances) in Extracts.Random.Chances)
        {
            foreach (var (extract, chance) in chances)
            {
                if (chance is < 0 or > 100)
                {
                    errors.Add($"extracts.random.chances.{location}.{extract} must be between 0 and 100");
                }
            }
        }

        ValidatePayment(errors, "cooperation", Extracts.Cooperation.Item, Extracts.Cooperation.Number);
        ValidatePayment(errors, "vehicle", Extracts.Vehicle.Item, Extracts.Vehicle.Number);

        return errors;
    }

    private static void ValidatePayment(List<string> errors, string section, string item, int number)
    {
        if (string.IsNullOrWhiteSpace(item))
        {
            errors.Add($"extracts.{section}.item must not be empty");
        }

        if (number is < 0 or > MaxPaymentNumber)
        {
            errors.Add($"extracts.{section}.number must be between 0 and {MaxPaymentNumber}");
        }
    }
}

public class GeneralSettings
{
    public bool Enabled { get; set; } = true;
    public bool Debug { get; set; }
}

public class ExtractSettings
{
    public bool IgnoreEntryPoint { get; set; }
    public bool IgnoreCliffRequirements { get; set; }
    public bool IgnoreBackpackRequirements { get; set; }
    public double MaxExtractionTime { get; set; } = 60;
    public bool ResetTimerOnLeave { get; set; }
    public RandomSettings Random { get; set; } = new();
    public CooperationSettings Cooperation { get; set; } = new();
    public VehicleSettings Vehicle { get; set; } = new();
}

public class RandomSettings
{
    public bool Enabled { get; set; }

    public Dictionary<string, Dictionary<string, double>> Chances { get; set; } =
        new()
        {
            ["customs"] = new()
            {
                ["Smuggler's Boat"] = 50,
                ["ZB-1012"] = 50,
                ["Old Gas Station"] = 50,
                ["Dorms V-Ex"] = 50,
            },
            ["interchange"] = new() { ["PP Exfil"] = 50 },
            ["laboratory"] = new() { ["lab_Parking_Gate"] = 60, ["lab_Hangar_Gate"] = 60 },
            ["lighthouse"] = new() { ["V-Ex_light"] = 50 },
            ["shoreline"] = new() { ["Pier Boat"] = 50 },
            ["streets"] = new() { ["E7_car"] = 50, ["E8_yard"] = 40 },
            ["woods"] = new()
            {
                ["ZB-016"] = 66,
                ["RUAF Gate"] = 66,
                ["ZB-014"] = 66,
            },
        };
}

public class CooperationSettings
{
    public bool ConvertToPayment { get; set; }
    public string Item { get; set; } = "5696686a4bdc2da3298b456a";
    public int Number { get; set; } = 75;
}

public class VehicleSettings
{
    public bool AdjustPayment { get; set; }
    public string Item { get; set; } = "5449016a4bdc2d6f028b456f";
    public int Number { get; set; } = 5000;
}
