// WeaponViewerModel.cs - the F6 viewer's model of a weapon (split from WeaponFamily)

using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using WhipItUp.Ui;

namespace WhipItUp.Weapons;

/// <summary>Builds the viewer model of one weapon from its registered item prefab. Split from WeaponFamily.</summary>
internal static class WeaponViewerModel
{
    /// The viewer model of a known family: its icon source built from the registered item prefab (null without it).
    internal static GameObject Make(WeaponArt art, string family, int rank, bool coiled)
    {
        string name = Ladder.PrefabName(family, rank);
        ObjectDB db = ObjectDB.instance;
        GameObject prefab = db != null ? db.GetItemPrefab(name) : null;
        GameObject model = null;
        if (prefab == null)
        {
            ModLog.Verbose("WeaponViewerModel: viewer model of " + name + ": no item prefab (ObjectDB " +
                           (db != null ? "has no such item" : "not ready") + ")");
        }
        else
        {
            bool coil = coiled && ViewerPose.HasSwitch(family);
            if (coiled && !coil)
            {
                ModLog.Verbose("WeaponViewerModel: viewer model of " + name + ": coiled asked but " + family +
                               " has no coil switch - rest pose");
            }

            model = art.CreateIconSource(prefab, name, coil);
            string pose = coil ? "coiled, the icon pose baked" : "rest pose";
            string made = model != null
                ? " made from the item prefab (" + pose + ", skinned family " + art.Skinned + ")"
                : " NOT made (no visual / material on the item prefab)";
            ModLog.Verbose("WeaponViewerModel: viewer model of " + name + made);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponViewerModel.Make", LogPace.Often,
                $"WeaponViewerModel.Make: returns {model} ({name})");
        }

        return model;
    }
}
