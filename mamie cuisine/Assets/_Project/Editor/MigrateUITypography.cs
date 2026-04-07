#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace MamieCuisine.EditorTools
{
    /// <summary>
    /// One-shot migration that walks every prefab and scene under Assets/_Project,
    /// finds TextMeshProUGUI / TextMeshPro components still pointing at LiberationSans,
    /// and reassigns them to the project's primary font (Fredoka).
    ///
    /// Also bins their fontSize into the closest UITypography token so we end up
    /// with a coherent type scale instead of 18+ random sizes.
    ///
    /// Run via: Mamie Cuisine > UI > Migrate to UITypography
    /// </summary>
    public static class MigrateUITypography
    {
        // Sizes accepted by the design system. Any TMP fontSize will be snapped
        // to the nearest value in this list.
        private static readonly float[] AllowedSizes =
        {
            18f, // CaptionSmall
            22f, // Caption
            24f, // BodySmall
            28f, // Body
            38f, // Title
            44f, // DisplaySmall
            56f, // Display
            84f  // Hero
        };

        private const string FredokaResourcePath = "Fonts/FredokaOne-Regular SDF";
        private const string LiberationSansName  = "LiberationSans SDF";

        [MenuItem("Mamie Cuisine/UI/Migrate to UITypography")]
        public static void Run()
        {
            var fredoka = Resources.Load<TMP_FontAsset>(FredokaResourcePath);
            if (fredoka == null)
            {
                EditorUtility.DisplayDialog(
                    "Migration aborted",
                    $"Could not load {FredokaResourcePath} from Resources.",
                    "OK");
                return;
            }

            int prefabsTouched   = 0;
            int componentsFixed  = 0;
            int sizesSnapped     = 0;

            // ----- Prefabs -----
            var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" });
            foreach (var guid in prefabGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                bool dirty = false;
                foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    bool changed = false;

                    if (tmp.font == null || tmp.font.name == LiberationSansName)
                    {
                        tmp.font = fredoka;
                        changed  = true;
                        componentsFixed++;
                    }

                    float snapped = SnapToTypeScale(tmp.fontSize);
                    if (!Mathf.Approximately(snapped, tmp.fontSize))
                    {
                        tmp.fontSize = snapped;
                        sizesSnapped++;
                        changed = true;
                    }

                    if (changed)
                    {
                        EditorUtility.SetDirty(tmp);
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    prefabsTouched++;
                }
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();

            var report =
                $"UITypography migration complete.\n\n" +
                $"Prefabs modified : {prefabsTouched}\n" +
                $"TMP fonts fixed  : {componentsFixed}\n" +
                $"Sizes snapped    : {sizesSnapped}\n\n" +
                $"Note: scenes are not auto-modified. Open them and re-save manually if needed.";
            Debug.Log("[MigrateUITypography] " + report);
            EditorUtility.DisplayDialog("UITypography Migration", report, "OK");
        }

        [MenuItem("Mamie Cuisine/UI/Audit TMP Fonts (read-only)")]
        public static void Audit()
        {
            var counts        = new Dictionary<string, int>();
            var sizeHistogram = new Dictionary<float, int>();
            int total = 0;

            var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" });
            foreach (var guid in prefabGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var go   = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;

                foreach (var tmp in go.GetComponentsInChildren<TMP_Text>(true))
                {
                    total++;
                    string fname = tmp.font != null ? tmp.font.name : "<null>";
                    counts[fname] = counts.GetValueOrDefault(fname) + 1;

                    float s = Mathf.Round(tmp.fontSize);
                    sizeHistogram[s] = sizeHistogram.GetValueOrDefault(s) + 1;
                }
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"=== TMP Font Audit ({total} components in prefabs) ===");
            sb.AppendLine("Fonts:");
            foreach (var kv in counts)
                sb.AppendLine($"  {kv.Key}: {kv.Value}");
            sb.AppendLine("Sizes:");
            var sizes = new List<float>(sizeHistogram.Keys);
            sizes.Sort();
            foreach (var s in sizes)
                sb.AppendLine($"  {s}pt: {sizeHistogram[s]}");
            Debug.Log(sb.ToString());
        }

        private static float SnapToTypeScale(float size)
        {
            float best = AllowedSizes[0];
            float bestDelta = Mathf.Abs(size - best);
            for (int i = 1; i < AllowedSizes.Length; i++)
            {
                float d = Mathf.Abs(size - AllowedSizes[i]);
                if (d < bestDelta)
                {
                    bestDelta = d;
                    best = AllowedSizes[i];
                }
            }
            return best;
        }
    }
}
#endif
