using System;
using KydlCore.Common;
using UnityEngine;

namespace WhipItUp.Weapons;

/// <summary>
/// T-007: the custom "Whips" skill used by the Flogger and Whip families (D-007). Same progression as Clubs (IncreaseStep 1, the game's
/// usual damage-by-skill curve). Registered in Plugin.Awake: KySkills needs the skill before the game creates the player's Skills object.
/// Icon: a placeholder until Whip_V1 exists (user 2026-10-21: "use the V1 whip icon when we make whips, for now any icon") - for now
/// Paddle_V1's inventory icon (SetIcon, called once that icon has rendered). The game reads the icon when it creates a player's Skills.
/// </summary>
internal static class WhipSkill
{
    public const string Identifier = "com.kydldev.WhipItUp.Whips";   // never changes after release: saved in player files
    public const string Name = "Whips";
    static bool _iconSet;
    public static Skills.SkillType Type { get; private set; } = Skills.SkillType.None;

    /// Expected outcome: KySkills gave the skill a type (returns that check).
    public static bool Register()
    {
        try
        {
            Type = KySkills.Add(Identifier, Name, "Skill with whips and floggers. The higher it is, the harder they hit.", null, 1f);
            ModLog.Verbose("WhipSkill: '" + Name + "' registered as skill type " + (int)Type);
        }
        catch (ArgumentException ex) { ModLog.Error("WhipSkill: KySkills refused the skill (" + ex.Message + ") - whips will use Clubs"); Type = Skills.SkillType.None; }
        catch (Exception ex) { ModLog.Error("WhipSkill: could not register '" + Name + "' (" + ex.Message + ") - whips will use Clubs"); Type = Skills.SkillType.None; }
        return Type != Skills.SkillType.None;
    }

    /// Sets the skill icon if it has none yet, or when force is true (Whip_V1's icon replaces the placeholder).
    /// Expected outcome: the skill has an icon (returns that check).
    public static bool SetIcon(Sprite icon, string from, bool force)
    {
        if (Type == Skills.SkillType.None || icon == null) { ModLog.Verbose("WhipSkill: icon from " + from + " not set (skill type " + (int)Type + ", icon " + (icon != null) + ")"); return _iconSet; }
        if (_iconSet && !force) { ModLog.Verbose("WhipSkill: icon from " + from + " not used, the skill has one already (force " + force + ")"); return true; }
        bool set = KySkills.SetIcon(Type, icon);
        if (set) _iconSet = true;
        ModLog.Verbose("WhipSkill: icon = " + from + (force ? "" : " (placeholder until Whip_V1)") + " -> " + set);
        return set;
    }

    /// The skill a whip-family item should train: Whips, or Clubs when the skill could not be registered.
    public static Skills.SkillType ForItems { get { return Type != Skills.SkillType.None ? Type : Skills.SkillType.Clubs; } }
}
