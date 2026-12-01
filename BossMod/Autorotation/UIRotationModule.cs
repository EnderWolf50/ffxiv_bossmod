using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;
using Dalamud.Bindings.ImGui;

namespace BossMod.Autorotation;

public sealed class UIRotationModule
{
    public static void DescribeModule(Type type, RotationModuleDefinition definition)
    {
        ImGui.TextUnformatted(Loc.T(definition.DisplayName));
        ImGui.TextUnformatted(Loc.T(definition.Description));
        ImGui.TextUnformatted($"L{definition.MinLevel}-{definition.MaxLevel} {string.Join(" ", definition.Classes.SetBits().Select(b => (Class)b))}");
        ImGui.TextUnformatted(Loc.F("Author/contributors: {0}", definition.Author));
        ImGui.TextUnformatted(Loc.F("Quality: {0}/{1} {2}", (int)definition.Quality, (int)RotationModuleQuality.Count - 1, definition.Quality.GetAttribute<PropertyDisplayAttribute>()?.Label ?? ""));
        using (ImRaii.Disabled())
        {
            ImGui.TextUnformatted(Loc.F("Class: {0}", type.FullName));
            ImGui.TextUnformatted(Loc.F("Order group: {0}", definition.Order));
        }
    }
}
