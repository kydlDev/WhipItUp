// PatchInstaller.cs - Applies and removes the mod's Harmony patches (patching lives in Integrations/Harmony)

using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using WhipItUp.Core;

namespace WhipItUp;

/// <summary>Applies and removes the mod's Harmony patches (patching lives in Integrations/Harmony).</summary>
internal static class PatchInstaller
{
    /// <summary>
    ///     Applies every [HarmonyPatch] class of this assembly. Expected outcome: true when the patching ran without an
    ///     exception.
    /// </summary>
    internal static bool Apply(string harmonyId, Assembly assembly)
    {
        try
        {
            var harmony = new Harmony(harmonyId);
            harmony.PatchAll(assembly);
            int count = 0;
            foreach (MethodBase m in harmony.GetPatchedMethods())
            {
                count++;
                ModLog.Verbose("PatchInstaller: patched " + m.DeclaringType + "." + m.Name);
            }

            if (RuleLog.IsOn())
            {
                ModLog.Verbose("PatchInstaller: Harmony patched " + count + " method(s)");
            }

            return true;
        }
        catch (HarmonyException e)
        {
            ModLog.Error(
                "PatchInstaller: Harmony PatchAll failed - sounds, flat upgrade cost, whip hit-stop and whip grab " +
                "may not work. " +
                e.GetType().Name + ": " + e.Message);
            if (RuleLog.IsOn())
            {
                ModLog.Every("PatchInstaller.Apply:37", LogPace.Often,
                    $"PatchInstaller.Apply: returns false (line 37) - inputs (harmonyId={harmonyId}, " +
                    $"assembly={assembly})");
            }

            return false;
        }
    }
}
