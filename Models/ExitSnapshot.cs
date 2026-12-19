using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Enums;

namespace OpenExtracts.Models;

/// <summary>Holds the original values of the exit properties this mod changes.</summary>
public class ExitSnapshot(Exit exit)
{
    private readonly string? _entryPoints = exit.EntryPoints;
    private readonly double? _chance = exit.Chance;
    private readonly double? _exfiltrationTime = exit.ExfiltrationTime;
    private readonly RequirementState _passageRequirement = exit.PassageRequirement;
    private readonly string? _requirementTip = exit.RequirementTip;
    private readonly string? _id = exit.Id;
    private readonly int? _count = exit.Count;
    private readonly EquipmentSlots? _requiredSlot = exit.RequiredSlot;
    private readonly ExfiltrationType? _exfiltrationType = exit.ExfiltrationType;
    private readonly int? _playersCount = exit.PlayersCount;

    public Exit Exit { get; } = exit;

    public void Restore()
    {
        Exit.EntryPoints = _entryPoints;
        Exit.Chance = _chance;
        Exit.ExfiltrationTime = _exfiltrationTime;

        if (_passageRequirement == RequirementState.Train)
        {
            return;
        }

        Exit.PassageRequirement = _passageRequirement;
        Exit.RequirementTip = _requirementTip;
        Exit.Id = _id;
        Exit.Count = _count;
        Exit.RequiredSlot = _requiredSlot;
        Exit.ExfiltrationType = _exfiltrationType;
        Exit.PlayersCount = _playersCount;
    }
}
