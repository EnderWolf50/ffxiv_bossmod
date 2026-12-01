using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace BossMod.Autorotation;

public static class UIStrategyValue
{
    private static readonly (string Name, float Value)[] PriorityBaselines =
    [
        ("Very Low", ActionQueue.Priority.VeryLow),
        ("Low", ActionQueue.Priority.Low),
        ("Medium", ActionQueue.Priority.Medium),
        ("High", ActionQueue.Priority.High),
        ("Very High", ActionQueue.Priority.VeryHigh),
    ];

    public static List<string> Preview(ref StrategyValue value, StrategyConfig cfg, BossModuleRegistry.Info? moduleInfo)
    {
        var opt = cfg.Options[value.Option];
        return [
            Loc.F("Option: {0}", Loc.T(opt.UIName)),
            Loc.F("Comment: {0}", value.Comment),
            Loc.F("Priority: {0}", float.IsNaN(value.PriorityOverride) ? Loc.F("default ({0:f})", opt.DefaultPriority) : value.PriorityOverride.ToString("f")),
            Loc.F("Target: {0}", PreviewTarget(ref value, moduleInfo))
        ];
    }

    public static string PreviewTarget(ref StrategyValue value, BossModuleRegistry.Info? moduleInfo)
    {
        var targetDetails = value.Target switch
        {
            StrategyTarget.PartyByAssignment => ((PartyRolesConfig.Assignment)value.TargetParam).ToString(),
            StrategyTarget.PartyWithLowestHP => PreviewParam((StrategyPartyFiltering)value.TargetParam),
            StrategyTarget.EnemyWithHighestPriority => EnemySelectionName((StrategyEnemySelection)value.TargetParam),
            StrategyTarget.EnemyByOID => $"{(moduleInfo?.ObjectIDType != null ? Enum.ToObject(moduleInfo.ObjectIDType, (uint)value.TargetParam).ToString() : "???")} (0x{value.TargetParam:X})",
            StrategyTarget.PointWaymark => $"{(Waymark)value.TargetParam}",
            _ => ""
        };
        var offsetDetails = value.Target == StrategyTarget.PointAbsolute ? $" {value.Offset1}x{value.Offset2}" : value.Offset1 != 0 ? $" + R{value.Offset1}, dir={value.Offset2}" : "";
        return (targetDetails.Length > 0 ? $"{TargetName(value.Target)} ({targetDetails})" : TargetName(value.Target)) + offsetDetails;
    }

    public static string TargetName(StrategyTarget target) => target switch
    {
        StrategyTarget.Automatic => Loc.T("Automatic"),
        StrategyTarget.Self => Loc.T("Self"),
        StrategyTarget.PartyByAssignment => Loc.T("PartyByAssignment"),
        StrategyTarget.PartyWithLowestHP => Loc.T("PartyWithLowestHP"),
        StrategyTarget.EnemyWithHighestPriority => Loc.T("EnemyWithHighestPriority"),
        StrategyTarget.EnemyByOID => Loc.T("EnemyByOID"),
        StrategyTarget.PointAbsolute => Loc.T("PointAbsolute"),
        StrategyTarget.PointCenter => Loc.T("PointCenter"),
        StrategyTarget.PointWaymark => Loc.T("PointWaymark"),
        _ => target.ToString()
    };

    public static string EnemySelectionName(StrategyEnemySelection selection) => selection switch
    {
        StrategyEnemySelection.Closest => Loc.T("Closest"),
        StrategyEnemySelection.LowestCurHP => Loc.T("LowestCurHP"),
        StrategyEnemySelection.HighestCurHP => Loc.T("HighestCurHP"),
        StrategyEnemySelection.LowestMaxHP => Loc.T("LowestMaxHP"),
        StrategyEnemySelection.HighestMaxHP => Loc.T("HighestMaxHP"),
        _ => selection.ToString()
    };

    public static bool DrawEditor(ref StrategyValue value, StrategyConfig cfg, BossModuleRegistry.Info? moduleInfo, int? level)
    {
        var modified = false;
        modified |= DrawEditorOption(ref value, cfg, level);
        modified |= ImGui.InputText(Loc.T("Comment"), ref value.Comment, 512);
        modified |= DrawEditorPriority(ref value);
        modified |= DrawEditorTarget(ref value, cfg.Options[value.Option].SupportedTargets, moduleInfo);
        return modified;
    }

    public static bool DrawEditorOption(ref StrategyValue value, StrategyConfig cfg, int? level, string label = "Option")
    {
        var modified = false;
        using (var combo = ImRaii.Combo(Loc.T(label), Loc.T(cfg.Options[value.Option].UIName)))
        {
            if (combo)
            {
                for (int i = 0; i < cfg.Options.Count; ++i)
                {
                    var opt = cfg.Options[i];
                    if (level < opt.MinLevel || level > opt.MaxLevel)
                        continue; // filter out options outside our level

                    if (ImGui.Selectable(Loc.Label(cfg.Options[i].UIName), i == value.Option))
                    {
                        modified = true;
                        value.Option = i;
                    }
                }
            }
        }
        return modified;
    }

    public static bool DrawEditorPriority(ref StrategyValue value)
    {
        var modified = false;
        var overridePriority = !float.IsNaN(value.PriorityOverride);
        if (ImGui.Checkbox(Loc.T("Override priority"), ref overridePriority))
        {
            modified = true;
            value.PriorityOverride = overridePriority ? ActionQueue.Priority.Low : float.NaN;
        }
        ImGui.SameLine();
        UIMisc.HelpMarker("""
            Define custom priority for the corresponding action.
            Priority is compared against other candidate actions; it is suggested to use a predefined base and add a small offset to disambiguate multiple actions.
            Base priorities are the following:
            * Very Low (1000) - action will be used only if there is nothing else to press.
            * Low (2000) - action will be used only if it won't delay any dps action (it might delay eg. spending a second charge when there is no risk of overcapping).
            * Medium (3000) - action will be used in next possible ogcd slot, but it won't delay gcd or any extremely important ogcds; you can expect to have at least 1 slot for medium actions per gcd.
            * High (4000) - action will be used in the next possible ogcd slot; it won't delay gcd, but might break the rotation in some cases if not used carefully.
            * Very High (5000) - action will be used asap; will delay gcd if needed.
            """);

        if (overridePriority)
        {
            var priority = value.PriorityOverride;
            int upperBound = Array.FindIndex(PriorityBaselines, b => b.Value > priority);
            var baselineIndex = upperBound switch
            {
                -1 => PriorityBaselines.Length - 1,
                0 => 0,
                _ => upperBound - 1
            };
            var priorityDelta = value.PriorityOverride - PriorityBaselines[baselineIndex].Value;

            using var indent = ImRaii.PushIndent();
            ImGui.SetNextItemWidth(100);
            using (var combo = ImRaii.Combo("###baseline", Loc.T(PriorityBaselines[baselineIndex].Name)))
            {
                if (combo)
                {
                    for (int i = 0; i < PriorityBaselines.Length; ++i)
                    {
                        if (ImGui.Selectable(Loc.Label(PriorityBaselines[i].Name), i == baselineIndex))
                        {
                            modified = true;
                            value.PriorityOverride = PriorityBaselines[i].Value + priorityDelta;
                        }
                    }
                }
            }
            ImGui.SameLine();
            ImGui.TextUnformatted("+");
            ImGui.SameLine();
            if (ImGui.InputFloat("###delta", ref priorityDelta))
            {
                modified = true;
                value.PriorityOverride = PriorityBaselines[baselineIndex].Value + priorityDelta;
            }
        }

        return modified;
    }

    public static bool DrawEditorTarget(ref StrategyValue value, ActionTargets supportedTargets, BossModuleRegistry.Info? moduleInfo)
    {
        var modified = false;
        using (var combo = ImRaii.Combo(Loc.T("Target"), TargetName(value.Target)))
        {
            if (combo)
            {
                for (var i = StrategyTarget.Automatic; i < StrategyTarget.Count; ++i)
                {
                    if (AllowTarget(i, supportedTargets, moduleInfo) && ImGui.Selectable(Loc.WithId(TargetName(i), i.ToString()), i == value.Target))
                    {
                        value.Target = i;
                        value.TargetParam = 0;
                        modified = true;
                    }
                }
            }
        }

        using var indent = ImRaii.PushIndent();
        switch (value.Target)
        {
            case StrategyTarget.PartyByAssignment:
                modified |= DrawEditorTargetParamCombo<PartyRolesConfig.Assignment>(ref value.TargetParam, Loc.T("Assignment"));
                break;
            case StrategyTarget.PartyWithLowestHP:
                if (supportedTargets.HasFlag(ActionTargets.Self))
                    modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.IncludeSelf, Loc.T("Allow self"), false);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeTanks, Loc.T("Allow tanks"), true);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeHealers, Loc.T("Allow healers"), true);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeMelee, Loc.T("Allow melee"), true);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeRanged, Loc.T("Allow ranged"), true);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeNoPredictedDamage, Loc.T("Only if more damage is expected"), false);
                break;
            case StrategyTarget.EnemyWithHighestPriority:
                modified |= DrawEditorTargetParamCombo<StrategyEnemySelection>(ref value.TargetParam, Loc.T("Criterion"), EnemySelectionName);
                break;
            case StrategyTarget.EnemyByOID:
                if (moduleInfo?.ObjectIDType != null)
                {
                    var v = (Enum)Enum.ToObject(moduleInfo.ObjectIDType, (uint)value.TargetParam);
                    if (UICombo.Enum("OID", ref v))
                    {
                        value.TargetParam = (int)(uint)(object)v;
                        modified = true;
                    }
                }
                break;
            case StrategyTarget.PointWaymark:
                var wm = (Waymark)value.TargetParam;
                if (UICombo.Enum(Loc.T("Waymark"), ref wm))
                {
                    value.TargetParam = (int)wm;
                    modified = true;
                }
                break;
        }

        if (supportedTargets.HasFlag(ActionTargets.Area))
        {
            if (value.Target == StrategyTarget.PointAbsolute)
            {
                modified |= ImGui.InputFloat("X", ref value.Offset1);
                modified |= ImGui.InputFloat("Z", ref value.Offset2);
            }
            else
            {
                modified |= ImGui.DragFloat(Loc.T("Offset"), ref value.Offset1, 0.1f, 0, 30);
                modified |= ImGui.DragFloat(Loc.T("Direction"), ref value.Offset2, 1, -180, 180);
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip(Loc.T("In degrees; 0 is south, increases CCW (so 90 is E, 180 is N, -90 is W)"));
            }
        }

        return modified;
    }

    public static bool AllowTarget(StrategyTarget t, ActionTargets supported, BossModuleRegistry.Info? moduleInfo) => supported.HasFlag(ActionTargets.Area) || t switch
    {
        StrategyTarget.Self => supported.HasFlag(ActionTargets.Self),
        StrategyTarget.PartyByAssignment => supported.HasFlag(ActionTargets.Party),
        StrategyTarget.PartyWithLowestHP => supported.HasFlag(ActionTargets.Party),
        StrategyTarget.EnemyWithHighestPriority => supported.HasFlag(ActionTargets.Hostile),
        StrategyTarget.EnemyByOID => supported.HasFlag(ActionTargets.Hostile) && moduleInfo != null,
        StrategyTarget.PointAbsolute or StrategyTarget.PointCenter or StrategyTarget.PointWaymark => false,
        _ => true
    };

    private static string PreviewParam(StrategyPartyFiltering pf)
    {
        string excludeIfSet(StrategyPartyFiltering flag, string value) => pf.HasFlag(flag) ? Loc.F(", exclude {0}", value) : "";
        return Loc.F("{0} self", pf.HasFlag(StrategyPartyFiltering.IncludeSelf) ? Loc.T("include") : Loc.T("exclude"))
            + excludeIfSet(StrategyPartyFiltering.ExcludeTanks, Loc.T("tanks"))
            + excludeIfSet(StrategyPartyFiltering.ExcludeHealers, Loc.T("healers"))
            + excludeIfSet(StrategyPartyFiltering.ExcludeMelee, Loc.T("melee"))
            + excludeIfSet(StrategyPartyFiltering.ExcludeRanged, Loc.T("ranged"))
            + excludeIfSet(StrategyPartyFiltering.ExcludeNoPredictedDamage, Loc.T("players not expecting damage"));
    }

    private static bool DrawEditorTargetParamCombo<E>(ref int current, string text, Func<E, string>? print = null) where E : Enum
    {
        var value = (E)(object)current;
        if (!UICombo.Enum(text, ref value, print))
            return false;
        current = (int)(object)value;
        return true;
    }

    private static bool DrawEditorTargetParamFlags(ref int current, StrategyPartyFiltering flag, string text, bool inverted)
    {
        var isChecked = ((StrategyPartyFiltering)current).HasFlag(flag) != inverted;
        if (!ImGui.Checkbox(text, ref isChecked))
            return false;
        current ^= (int)flag;
        return true;
    }
}
