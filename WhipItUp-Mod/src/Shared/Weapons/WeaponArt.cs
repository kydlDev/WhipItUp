// WeaponArt.cs - One weapon family's art from the mod's AssetBundle (built by WhipItUp-Unity, assets under ...

using System;
using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;
using Object = UnityEngine.Object;

namespace WhipItUp.Weapons;

/// <summary>
///     One weapon family's art from the mod's AssetBundle (built by WhipItUp-Unity, assets under Assets/WhipItUp/&lt;
///     Family&gt;/): the mesh (the FBX model named &lt;Family&gt;), one albedo per rank (&lt;family&gt;_Albedo_V#), a
///     shared normal map and metal/gloss map. Builds each rank's material from the vanilla item's own material so it
///     keeps Valheim's item shader (a plain Standard shader can render wrong in Valheim), and puts the mesh on a child
///     of every vanilla mesh holder of the cloned prefab.
/// </summary>
internal sealed class WeaponArt
{
    internal const string VisualName = "WhipItUpVisual";
    internal readonly string Family;
    private readonly Dictionary<int, Texture2D> _albedo = new();
    private readonly IconPoseBaker _baker = new();

    private readonly Dictionary<int, Sprite>
        _icons = new(); // inventory icons made in Unity (WhipItUpIconExporter), never rendered at runtime

    /// The visual children made so far (all ranks): ApplyAlignment re-positions them when a Tunable changes.
    private readonly List<Transform> _visuals = new();

    /// Extra components for each skinned visual (the whip adds WhipMotion). Set by the family before Apply.
    internal Action<GameObject> DecorateVisual;

    /// Poses the bones of a fresh model instance for the inventory icon (flogger: falls hanging; whip: lash coiled).
    /// Skinned models only.
    internal Action<Transform, Transform[]> PoseForIcon;

    private Texture2D _metalGloss;

    private GameObject _model;
    private Texture2D _normal;

    internal WeaponArt(string family)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WeaponArt.WeaponArt(family={family})");
        }

        Family = family;
    }

    internal Mesh Mesh { get; private set; }

    /// True when the model is a skinned mesh with bones (flogger, whip): the whole model is instanced and FallChains
    /// drives its bones.
    internal bool Skinned { get; private set; }

    /// Loads everything; logs what is missing. Expected outcome: a mesh and all 7 albedos (returns that check).
    internal bool Load(AssetBundle bundle)
    {
        if (bundle == null)
        {
            ModLog.Error("WeaponArt: no asset bundle - " + Family +
                         " cannot be added (rebuild the bundle in Unity: Valheim > Build AssetBundles)");
        }
        else
        {
            LoadMesh(bundle);
            string prefix = Family.ToLowerInvariant();
            for (int rank = 1; rank <= Ladder.Ranks; rank++)
            {
                LoadRank(bundle, prefix, rank);
            }

            LoadMaps(bundle, prefix);
            ModLog.Verbose("WeaponArt: " + Family + " loaded, " + _albedo.Count + " of " + Ladder.Ranks +
                           " albedo(s), normal " + (_normal != null) + ", metal/gloss " + (_metalGloss != null));
        }

        bool loadResult = Mesh != null && _albedo.Count == Ladder.Ranks;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WeaponArt.Load: returns {loadResult} (bundle {bundle != null})");
        }

        return loadResult;
    }

    /// The model of the family: its mesh (a plain or a skinned one) and whether it has bones.
    private void LoadMesh(AssetBundle bundle)
    {
        GameObject model = bundle.LoadAsset<GameObject>(Family);
        _model = model;
        MeshFilter filter = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
        SkinnedMeshRenderer skin = model != null ? model.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
        Skinned = skin != null;
        Mesh skinMesh = skin != null ? skin.sharedMesh : null;
        Mesh = filter != null ? filter.sharedMesh : skinMesh;
        if (Mesh == null)
        {
            ModLog.Error("WeaponArt: mesh '" + Family + "' is not in the bundle");
        }
        else
        {
            ModLog.Verbose("WeaponArt: mesh '" + Mesh.name + "' " + Mesh.vertexCount + " verts, bounds " +
                           Mesh.bounds.size.ToString("F3", CultureInfo.InvariantCulture));
        }
    }

    /// The albedo and the icon of one rank; a rank without an albedo is skipped.
    private void LoadRank(AssetBundle bundle, string prefix, int rank)
    {
        Texture2D tex = bundle.LoadAsset<Texture2D>(prefix + "_Albedo_V" + rank);
        Sprite icon = tex != null ? bundle.LoadAsset<Sprite>(Family + "_Icon_V" + rank) : null;
        if (tex == null)
        {
            ModLog.Error("WeaponArt: texture '" + prefix + "_Albedo_V" + rank + "' is not in the bundle - " +
                         Ladder.PrefabName(Family, rank) + " will be skipped");
        }
        else
        {
            _albedo[rank] = tex;
            if (icon != null)
            {
                _icons[rank] = icon;
            }
            else
            {
                ModLog.Error("WeaponArt: icon '" + Family + "_Icon_V" + rank +
                             "' is not in the bundle (Unity: Valheim > Export WhipItUp icons, then Build " +
                             "AssetBundles) - " +
                             Ladder.PrefabName(Family, rank) + " will keep the " + Family + "'s vanilla icon");
            }
        }
    }

    /// The normal map and the metal / gloss map shared by the ranks.
    private void LoadMaps(AssetBundle bundle, string prefix)
    {
        _normal = bundle.LoadAsset<Texture2D>(prefix + "_Normal");
        _metalGloss = bundle.LoadAsset<Texture2D>(prefix + "_MetalGloss");
        if (_normal == null)
        {
            ModLog.Warn("WeaponArt: '" + prefix + "_Normal' missing - " + Family + " will look flat");
        }

        if (_metalGloss == null)
        {
            ModLog.Warn("WeaponArt: '" + prefix + "_MetalGloss' missing - " + Family + " will have no metal shine");
        }
    }

    internal bool HasRank(int rank)
    {
        bool hasRank = _albedo.ContainsKey(rank);
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponArt.HasRank:237", LogPace.Often, $"WeaponArt.HasRank: returns {hasRank} (line 237)");
        }

        return hasRank;
    }

    /// The inventory icon of that rank from the bundle. Expected outcome: the sprite, null when the bundle has none.
    internal Sprite IconFor(int rank)
    {
        Sprite icon;
        _icons.TryGetValue(rank, out icon);
        ModLog.Verbose("WeaponArt.IconFor: " + Family + " rank " + rank + " -> " +
                       (icon != null ? icon.name + " " + icon.rect.width + "x" + icon.rect.height : "none"));
        Sprite iconFor = icon;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponArt.IconFor:247", LogPace.Often, $"WeaponArt.IconFor: returns {iconFor} (line 247)");
        }

        return iconFor;
    }

    /// Replaces every mesh of the cloned prefab with this family's mesh + the rank's material. Expected outcome: at
    /// least one visual made (returns that check).
    internal bool Apply(GameObject prefab, int rank, Func<Vector3> rotation, Func<float> grip, Func<float> scale)
    {
        MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
        MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
        if (filters.Length == 0 || renderers.Length == 0)
        {
            ModLog.Error("WeaponArt: '" + prefab.name + "' has no MeshFilter/MeshRenderer to replace");
            return false;
        }

        Texture2D albedo;
        if (!_albedo.TryGetValue(rank, out albedo))
        {
            ModLog.Error("WeaponArt: no albedo for rank " + rank + " of " + Family);
            return false;
        }

        var material = new Material(renderers[0].sharedMaterial) { name = Ladder.PrefabName(Family, rank) + "_mat" };
        material.mainTexture = albedo;
        material.color = Color.white;
        SetTexture(material, "_BumpMap", _normal, "_NORMALMAP");
        SetTexture(material, "_MetallicGlossMap", _metalGloss, "_METALLICGLOSSMAP");

        int made = 0;
        if (Skinned)
        {
            bool applySkinned = ApplySkinned(prefab, filters, material, rotation, grip, scale);
            bool apply = applySkinned;
            if (RuleLog.IsOn())
            {
                ModLog.Every("WeaponArt.Apply:284", LogPace.Often, $"WeaponArt.Apply: returns {apply} (line 284)");
            }

            return apply;
        }

        foreach (MeshFilter f in filters)
        {
            MeshRenderer old = f.GetComponent<MeshRenderer>();
            // A CHILD carries the mesh: Valheim resets the rotation of the "attach" node on equip, so rotating our
            // child is reliable.
            var visual = new GameObject(VisualName);
            visual.layer = f.gameObject.layer;
            visual.transform.SetParent(f.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = Mesh;
            MeshRenderer r = visual.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { material };
            if (old != null)
            {
                r.shadowCastingMode = old.shadowCastingMode;
                r.receiveShadows = old.receiveShadows;
                Object.DestroyImmediate(old);
            }

            Object.DestroyImmediate(f);
            _visuals.Add(visual.transform);
            Align(visual.transform, rotation(), grip(), scale());
            made++;
        }

        ModLog.Verbose("WeaponArt: " + prefab.name + ": " + made + " mesh(es) replaced, albedo " + albedo.name +
                       ", shader " + material.shader.name);
        bool applyResult = made > 0;
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponArt.Apply:313", LogPace.Often, $"WeaponArt.Apply: returns {applyResult} (line 313)");
        }

        return applyResult;
    }

    /// Skinned model (flogger / whip): an instance of the whole bundle model (mesh + bones) under each vanilla mesh
    /// holder, with FallChains on it. Expected outcome: at least one visual made (returns that check).
    private bool ApplySkinned(GameObject prefab, MeshFilter[] filters, Material material, Func<Vector3> rotation,
        Func<float> grip, Func<float> scale)
    {
        int made = 0;
        foreach (MeshFilter f in filters)
        {
            MeshRenderer old = f.GetComponent<MeshRenderer>();
            GameObject visual = Object.Instantiate(_model, f.transform, false);
            visual.name = VisualName;
            foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = f.gameObject.layer;
            }

            foreach (SkinnedMeshRenderer smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterials = new[] { material };
                smr.updateWhenOffscreen = true; // falls swing outside the rest bounds
                if (old != null)
                {
                    smr.shadowCastingMode = old.shadowCastingMode;
                    smr.receiveShadows = old.receiveShadows;
                }
            }

            Animator anim = visual.GetComponent<Animator>();
            if (anim != null)
            {
                Object.DestroyImmediate(anim); // no animation: FallChains moves the bones
            }

            if (DecorateVisual != null)
            {
                DecorateVisual(visual); // before FallChains so it finds its driver
            }

            visual.AddComponent<FallChains>();
            if (old != null)
            {
                Object.DestroyImmediate(old);
            }

            Object.DestroyImmediate(f);
            _visuals.Add(visual.transform);
            Align(visual.transform, rotation(), grip(), scale());
            made++;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("WeaponArt: " + prefab.name + ": " + made + " skinned visual(s) with FallChains, material " +
                           material.name + ", shader " + material.shader.name);
        }

        return made > 0;
    }

    /// A bare object with the family mesh + the item's material for the icon render (iconPose: the PoseForIcon pose
    /// when the
    /// family has one;
    /// false = the rest pose, which the F6 viewer shows, D-048 Q3). Null if the item has no visual.
    internal GameObject CreateIconSource(GameObject itemPrefab, string name, bool iconPose = true)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponArt.CreateIconSource", LogPace.Often,
                $"WeaponArt.CreateIconSource(itemPrefab={itemPrefab}, name={name}, iconPose={iconPose})");
        }

        Material mat = VisualMaterial(itemPrefab);
        GameObject createIconSource = null;
        if (mat != null && Mesh != null)
        {
            Mesh mesh = iconPose && Skinned && PoseForIcon != null ? _baker.BakedFor(_model, PoseForIcon, name) : Mesh;
            var go = new GameObject(name + "_IconSource");
            go.AddComponent<MeshFilter>().sharedMesh = mesh != null ? mesh : Mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            createIconSource = go;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponArt.CreateIconSource", LogPace.Often,
                $"WeaponArt.CreateIconSource: returns {createIconSource} - inputs (itemPrefab={itemPrefab}, " +
                $"name={name}, iconPose={iconPose})");
        }

        return createIconSource;
    }

    /// The material of the first renderer that belongs to our visual (the mesh child or a skinned mesh), or null.
    private static Material VisualMaterial(GameObject itemPrefab)
    {
        Material mat = null;
        foreach (Renderer r in itemPrefab.GetComponentsInChildren<Renderer>(true))
        {
            bool ours = r.transform.name == VisualName ||
                        (r.transform.parent != null && r.transform.parent.name == VisualName) ||
                        r is SkinnedMeshRenderer;
            if (mat == null && ours)
            {
                mat = r.sharedMaterial;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponArt.VisualMaterial", LogPace.Often, $"WeaponArt.VisualMaterial: returns {mat}");
        }

        return mat;
    }

    /// Re-applies the hand alignment to every visual made so far (called when a Tunable changes in KydlTools). Expected
    /// outcome: every live visual aligned (returns that check).
    internal bool ApplyAlignment(Vector3 rotation, float grip, float scale)
    {
        int done = 0;
        int gone = 0;
        foreach (Transform t in _visuals)
        {
            if (t == null)
            {
                gone++;
                continue;
            }

            Align(t, rotation, grip, scale);
            done++;
        }

        _visuals.RemoveAll(t => t == null);
        ModLog.Verbose("WeaponArt: " + Family + " alignment rot " + rotation + " grip " +
                       grip.ToString("0.###", CultureInfo.InvariantCulture) +
                       " scale " + scale.ToString("0.###", CultureInfo.InvariantCulture) + " -> " + done +
                       " visual(s), " + gone +
                       " destroyed one(s) dropped");
        bool applyAlignment = _visuals.Count == done;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WeaponArt.ApplyAlignment: returns {applyAlignment} (line 445)");
        }

        return applyAlignment;
    }

    private static void Align(Transform t, Vector3 rotation, float grip, float scale)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("WeaponArt.Align", LogPace.Often,
                $"WeaponArt.Align(t={t}, rotation={rotation}, grip={grip}, scale={scale})");
        }

        var q = Quaternion.Euler(rotation);
        t.localRotation = q;
        t.localScale = Vector3.one * scale;
        // slide along the model's long axis (+Y in Unity): bigger grip = hand further up the handle (toward the blade)
        t.localPosition = q * new Vector3(0f, -grip * scale, 0f);
    }

    /// Assigns a map and switches its shader keyword (Standard-style shaders only sample a map when its keyword is on).
    private static void SetTexture(Material m, string property, Texture2D tex, string keyword)
    {
        if (!m.HasProperty(property))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("WeaponArt: shader '" + m.shader.name + "' has no " + property + " slot");
            }

            return;
        }

        m.SetTexture(property, tex);
        if (tex != null)
        {
            m.EnableKeyword(keyword);
        }
        else
        {
            m.DisableKeyword(keyword);
        }
    }
}
