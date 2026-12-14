// Renders the 21 inventory icons (Whip, Flogger, Paddle x 7 ranks) from the FBX models and the per-rank albedo textures
// into Assets/WhipItUpIcons/<family>_Icon_V<rank>.png (transparent, 256x256, Sprite) and puts them in the "whipitup"
// AssetBundle. The mod loads them;
// it does not render icons at runtime (user, 2026-11-30: "there should not be any runtime rendering"). Poses match the
// mod's former runtime icons: Whip = lash coiled, Flogger = falls hanging from the collar, Paddle = tilted 45 degrees.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace WhipItUp.EditorTools
{
    public static class WhipItUpIconExporter
    {
        const string OutDir = "Assets/WhipItUpIcons";
        const string BundleName = "whipitup";
        const int Size = 256;
        const float FloggerHandleAngle = 110f;

        [MenuItem("Valheim/Export WhipItUp icons")]
        public static void Export()
        {
            if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
            int done = 0;
            foreach (var family in new[] { "Whip", "Flogger", "Paddle" })
            {
                for (int rank = 1; rank <= 7; rank++)
                {
                    if (RenderOne(family, rank)) done++;
                }
            }
            AssetDatabase.Refresh();
            foreach (var family in new[] { "Whip", "Flogger", "Paddle" })
            {
                for (int rank = 1; rank <= 7; rank++)
                {
                    string path = Path(family, rank);
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.sRGBTexture = true;
                    ti.maxTextureSize = 256;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.assetBundleName = BundleName;
                    ti.SaveAndReimport();
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[WhipItUpIconExporter] " + done + " of 21 icons written to " + OutDir + " (bundle " +
                "'" + BundleName + "')");
        }

        public static string Path(string family, int rank) { return OutDir + "/" + family + "_Icon_V" + rank + ".png"; }

        static bool RenderOne(string family, int rank)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WhipItUp/" + family + "/" + family + ".fbx");
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/WhipItUp" +
                "/" + family + "/" + family.ToLowerInvariant() + "_Albedo_V" + rank + ".png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/WhipItUp" +
                "/" + family + "/" + family.ToLowerInvariant() + "_Normal.png");
            if (fbx == null || albedo == null) { Debug.LogError("[WhipItUpIconExporter] missing model or albedo " +
                "for " + family + " V" + rank); return false; }

            Mesh mesh = null;
            Quaternion rotation;
            var inst = Object.Instantiate(fbx);
            try
            {
                var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr != null)
                {
                    var anim = inst.GetComponent<Animator>();
                    if (anim != null) Object.DestroyImmediate(anim);
                    var bones = new List<Transform>();
                    foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("fall" +
                        "_")) bones.Add(t);
                    bones.Sort((a, b) => BoneKey(a.name).CompareTo(BoneKey(b.name)));
                    if (family == "Whip") Coil(inst.transform, bones.ToArray());
                    else Hang(inst.transform, bones.ToArray());
                    mesh = new Mesh { name = family + "_IconMesh" };
                    smr.BakeMesh(mesh);
                }
                else
                {
                    var mf = inst.GetComponentInChildren<MeshFilter>(true);
                    mesh = mf != null ? mf.sharedMesh : null;
                }
            }
            finally { Object.DestroyImmediate(inst); }
            if (mesh == null) { Debug.LogError("[WhipItUpIconExporter] no mesh for " + family); return false; }

            rotation = family == "Flogger" ? Quaternion.Euler(0f, 0f, FloggerHandleAngle)
                     : family == "Whip" ? Quaternion.Euler(0f, 0f, 30f)
                     : Quaternion.Euler(0f, 0f, 45f);

            var root = new GameObject("IconRig");
            try
            {
                var mat = new Material(Shader.Find("Standard"));
                mat.mainTexture = albedo;
                mat.SetFloat("_Glossiness", 0.3f);
                if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
                var model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
                model.transform.SetParent(root.transform, false);
                model.GetComponent<MeshFilter>().sharedMesh = mesh;
                model.GetComponent<MeshRenderer>().sharedMaterial = mat;
                model.transform.localRotation = rotation;

                var b = model.GetComponent<MeshRenderer>().bounds;
                var camGo = new GameObject("Cam", typeof(Camera));
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y) * 1.08f;
                // the mod's icon camera looked along -Z: screen-right = world -X
                camGo.transform.position = b.center + new Vector3(0f, 0f, 5f);
                camGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 20f;

                var lg = new GameObject("Light", typeof(Light));
                lg.transform.SetParent(root.transform, false);
                lg.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
                var light = lg.GetComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.shadows = LightShadows.None;

                var oldMode = RenderSettings.ambientMode; var oldAmb = RenderSettings.ambientLight;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
                var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
                RenderSettings.ambientMode = oldMode; RenderSettings.ambientLight = oldAmb;
                File.WriteAllBytes(Path(family, rank), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(mat);
                return true;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static long BoneKey(string n)
        {
            var p = n.Split('_');
            int c, b;
            return p.Length == 3 && int.TryParse(p[1], out c) && int.TryParse(p[2], out b)
                ? c * 1000L + b
                : long.MaxValue;
        }

        // Same as WhipItems.CoilForIcon: bends every lash bone around the model's Z axis so the lash winds into an
        // outward spiral (~2 loops).
        static void Coil(Transform root, Transform[] bones)
        {
            int n = bones.Length;
            for (int i = 0; i < n; i++)
            {
                float angle = 52f * 16f / Mathf.Max(1, n) * (1f - 0.35f * i / Mathf.Max(1, n - 1));
                bones[i].rotation = Quaternion.AngleAxis(angle, root.forward) * bones[i].rotation;
            }
        }

        // Same as FloggerItems.HangForIcon: the first bone of every fall chain points straight down in the icon, the
        // rest follow.
        static void Hang(Transform root, Transform[] bones)
        {
            var down = Quaternion.Inverse(Quaternion.Euler(0f, 0f, FloggerHandleAngle)) * Vector3.down;
            int bent = 0;
            for (int i = 0; i < bones.Length; i++)
            {
                var b = bones[i];
                if (!b.name.EndsWith("_0")) continue;
                var child = b.childCount > 0 ? b.GetChild(0) : null;
                if (child == null) continue;
                var dir = child.position - b.position;
                var spread = Quaternion.AngleAxis((bent % 5 - 2) * 2.5f, root.forward) * down;
                b.rotation = Quaternion.FromToRotation(dir, spread) * b.rotation;
                bent++;
            }
        }
    }
}
