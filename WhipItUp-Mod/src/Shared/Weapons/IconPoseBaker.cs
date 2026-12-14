// IconPoseBaker.cs - bakes the icon-pose mesh of a skinned weapon model once per item and shares it

using System;
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using Object = UnityEngine.Object;

namespace WhipItUp.Weapons;

/// <summary>
///     Bakes a static copy of a skinned weapon model in its icon pose (BakeMesh) and caches it by item name. Split out
///     of WeaponArt (PROJECT_RULES 7).
/// </summary>
internal sealed class IconPoseBaker
{
    // Baked icon-pose meshes by item name: the F6 viewer asks for the coiled whip at every switch click, and a baked
    // mesh is not freed with the GameObject that shows it, so each is baked once and shared (7 per family at most)
    // instead of leaking a new one per click.
    private readonly Dictionary<string, Mesh> _baked = new();

    private static long BoneKey(string n)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("IconPoseBaker.BoneKey", LogPace.Often, $"IconPoseBaker.BoneKey(n={n})");
        }

        string[] p = n.Split('_');
        int c;
        int b;
        long boneKey = p.Length == 3 && int.TryParse(p[1], out c) && int.TryParse(p[2], out b)
            ? c * 1000L + b
            : long.MaxValue;
        long boneKeyResult = boneKey;
        if (RuleLog.IsOn())
        {
            ModLog.Every("IconPoseBaker.BoneKey:74", LogPace.Often,
                $"IconPoseBaker.BoneKey: returns {boneKeyResult} (line 74)");
        }

        return boneKeyResult;
    }

    /// The icon-pose mesh of that item, baked on the first ask. Expected outcome: a mesh, or null when the bake failed
    /// (the caller then uses the rest pose).
    internal Mesh BakedFor(GameObject model, Action<Transform, Transform[]> pose, string name)
    {
        Mesh mesh;
        if (_baked.TryGetValue(name, out mesh) && mesh != null)
        {
            ModLog.Verbose("IconPoseBaker: " + name + " icon-pose mesh reused (" + mesh.vertexCount + " verts, " +
                           _baked.Count + " cached)");
            Mesh bakedForResult = mesh;
            if (RuleLog.IsOn())
            {
                ModLog.Every("IconPoseBaker.BakedFor:87", LogPace.Often,
                    $"IconPoseBaker.BakedFor: returns {bakedForResult} (line 87)");
            }

            return bakedForResult;
        }

        mesh = BakePosed(model, pose, name);
        if (mesh != null)
        {
            _baked[name] = mesh;
        }

        Mesh bakedFor = mesh;
        if (RuleLog.IsOn())
        {
            ModLog.Every("IconPoseBaker.BakedFor:103", LogPace.Often,
                $"IconPoseBaker.BakedFor: returns {bakedFor} (line 103)");
        }

        return bakedFor;
    }

    /// A static copy of the skinned mesh in the PoseForIcon pose (BakeMesh). Null on failure (the icon then uses the
    /// rest pose).
    private static Mesh BakePosed(GameObject model, Action<Transform, Transform[]> pose, string name)
    {
        GameObject inst = null;
        try
        {
            inst = Object.Instantiate(model);
            Animator anim = inst.GetComponent<Animator>();
            if (anim != null)
            {
                Object.DestroyImmediate(anim);
            }

            SkinnedMeshRenderer smr = inst.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("IconPoseBaker.BakePosed:130", LogPace.Often,
                        $"IconPoseBaker.BakePosed: returns null (line 130) - inputs (name={name})");
                }

                return null;
            }

            var bones = new List<Transform>();
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("fall_", StringComparison.Ordinal))
                {
                    bones.Add(t);
                }
            }

            bones.Sort((a, b) =>
                BoneKey(a.name).CompareTo(BoneKey(b.name))); // chain, then bone number (fall_00_10 after fall_00_9)
            pose(inst.transform, bones.ToArray());
            var baked = new Mesh { name = name + "_IconMesh" };
            smr.BakeMesh(baked);
            ModLog.Verbose("IconPoseBaker: " + name + " icon mesh baked in its icon pose (" + bones.Count +
                           " bones posed, " + baked.vertexCount + " verts)");
            Mesh bakePosed = baked;
            if (RuleLog.IsOn())
            {
                ModLog.Every("IconPoseBaker.BakePosed:149", LogPace.Often,
                    $"IconPoseBaker.BakePosed: returns {bakePosed} (line 149)");
            }

            return bakePosed;
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Warn("IconPoseBaker: icon pose for " + name + " failed (" + ex.Message + ") - rest pose used");
            }

            return null;
        }
        finally
        {
            if (inst != null)
            {
                Object.DestroyImmediate(inst);
            }
        }
    }
}
