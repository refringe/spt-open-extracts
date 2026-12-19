using OpenExtracts.Models;
using OpenExtracts.Services;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Web;

namespace OpenExtracts;

public record ModMetadata : IModMetadata, IModBlazorMetadata
{
    public string ModGuid { get; init; } = "com.refringe.openextracts";
    public string Name { get; init; } = "OpenExtracts";
    public string Author { get; init; } = "Refringe";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("2.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public bool HasPrepatcher { get; init; }

    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; } = "https://github.com/refringe/spt-open-extracts";
    public string License { get; init; } = "MIT";

    public string? WWWRootUrl { get; init; }
    public string? HomePage { get; init; } = "/open-extracts";
    public string? HomePageDescription { get; init; } = "Configure extract requirements and availability.";
}

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.SaveCallbacks - 2)]
public class OpenExtractsPlugin(
    ISptLogger<OpenExtractsPlugin> logger,
    LocationTable locationTable,
    ConfigService configService,
    HttpServerHelper httpServerHelper
) : IOnLoad
{
    private const string CliffExtractNameFragment = "alp";
    private const string VehicleExtractNameFragment = "v-ex";

    private static readonly HashSet<string> VehicleExtractNames = ["pp exfil", "e7_car", "sandbox_vexit"];
    private static readonly HashSet<string> BackpackRequirementTips =
    [
        "EXFIL_tip_backpack",
        "EXFIL_INTERCHANGE_HOLE_TIP",
    ];

    private readonly List<ExitSnapshot> _snapshots = [];

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        ApplyConfig();

        var backendUrl = httpServerHelper.GetBackendUrl().Replace("://0.0.0.0", "://127.0.0.1");
        logger.Info($"[OpenExtracts] Web config: {backendUrl}/open-extracts");

        return Task.CompletedTask;
    }

    /// <summary>Restores the original extracts, then applies the current in-memory config.</summary>
    public void ApplyConfig()
    {
        RestoreOriginalExits();

        var config = configService.Config;
        if (!config.General.Enabled)
        {
            logger.Warning("[OpenExtracts] Mod is disabled in the configuration file.");
            return;
        }

        AdjustAllLocations(config);
        logger.Success("[OpenExtracts] Extracts have been successfully adjusted.");
    }

    private void RestoreOriginalExits()
    {
        foreach (var snapshot in _snapshots)
        {
            snapshot.Restore();
        }

        _snapshots.Clear();
    }

    private void AdjustAllLocations(ModConfig config)
    {
        var locations = locationTable.GetDictionary();

        foreach (var (locationKey, (configKey, label)) in ModConfig.LocationMap)
        {
            if (!locations.TryGetValue(locationKey, out var location))
            {
                continue;
            }

            var exits = location.Base.Exits.ToList();
            var allEntryPoints = GetAllEntryPoints(exits);
            var chances = config.Extracts.Random.Chances.GetValueOrDefault(configKey);

            foreach (var exit in exits)
            {
                _snapshots.Add(new ExitSnapshot(exit));
                AdjustExit(exit, config, allEntryPoints, chances, label);
            }
        }
    }

    private void AdjustExit(
        Exit exit,
        ModConfig config,
        string allEntryPoints,
        Dictionary<string, double>? chances,
        string label
    )
    {
        var settings = config.Extracts;
        var name = exit.Name?.Trim() ?? string.Empty;
        var changes = new List<string>();

        if (settings.IgnoreEntryPoint && exit.EntryPoints != allEntryPoints)
        {
            exit.EntryPoints = allEntryPoints;
            changes.Add($"allows all entry points ({allEntryPoints.Replace(",", ", ")})");
        }

        if (
            settings.Random.Enabled
            && chances is not null
            && chances.TryGetValue(name, out var chance)
            && exit.Chance != chance
        )
        {
            changes.Add($"chance to be enabled changed from {exit.Chance}% to {chance}%");
            exit.Chance = chance;
        }

        if (exit.ExfiltrationTime > settings.MaxExtractionTime)
        {
            changes.Add(
                $"extraction time changed from {exit.ExfiltrationTime} to {settings.MaxExtractionTime} seconds"
            );
            exit.ExfiltrationTime = settings.MaxExtractionTime;
        }

        if (exit.PassageRequirement != RequirementState.Train)
        {
            AdjustRequirements(exit, settings, name, changes);
        }

        if (!config.General.Debug)
        {
            return;
        }

        foreach (var change in changes)
        {
            logger.Info($"[OpenExtracts] {label} - {name}: {change}.");
        }
    }

    private static void AdjustRequirements(Exit exit, ExtractSettings settings, string name, List<string> changes)
    {
        var lowerName = name.ToLowerInvariant();
        var isCooperation = exit.PassageRequirement == RequirementState.ScavCooperation;
        var isVehicle = lowerName.Contains(VehicleExtractNameFragment) || VehicleExtractNames.Contains(lowerName);

        if (settings.Cooperation.ConvertToPayment && isCooperation)
        {
            exit.PassageRequirement = RequirementState.TransferItem;
            exit.RequirementTip = "EXFIL_Item";
            exit.Id = settings.Cooperation.Item;
            exit.Count = settings.Cooperation.Number;
            changes.Add("converted to a payment extract");
        }

        if (settings.Vehicle.AdjustPayment && isVehicle)
        {
            exit.Id = settings.Vehicle.Item;
            exit.Count = settings.Vehicle.Number;
            changes.Add("payment adjusted");
        }

        if (settings.ResetTimerOnLeave && (isVehicle || isCooperation))
        {
            exit.ExfiltrationType = ExfiltrationType.Individual;
            exit.PlayersCount = 0;
            changes.Add("timer resets on leave");
        }

        if (
            settings.IgnoreBackpackRequirements
            && exit.RequiredSlot == EquipmentSlots.Backpack
            && BackpackRequirementTips.Contains(exit.RequirementTip ?? string.Empty)
        )
        {
            exit.PassageRequirement = RequirementState.None;
            exit.RequiredSlot = EquipmentSlots.FirstPrimaryWeapon;
            exit.RequirementTip = string.Empty;
            changes.Add("backpack requirement removed");
        }

        if (
            settings.IgnoreCliffRequirements
            && exit.PassageRequirement == RequirementState.Reference
            && lowerName.Contains(CliffExtractNameFragment)
        )
        {
            exit.Id = string.Empty;
            exit.PassageRequirement = RequirementState.None;
            changes.Add("paracord, red rebel, and armored rig requirements removed");
        }
    }

    private static string GetAllEntryPoints(List<Exit> exits)
    {
        var entryPoints = exits.SelectMany(exit => (exit.EntryPoints ?? string.Empty).Split(',')).Distinct();
        return string.Join(",", entryPoints);
    }
}
