using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor window to isolate and edit individual UI screens of the Gameplay scene
    /// (Market, Kitchen, Recap, Defeat, Victory, Loading, ...).
    ///
    /// Two mechanisms are used:
    ///  - SceneVisibilityManager: hides "blockers" (active overlays like WipePanel)
    ///    only in the Scene View. Does NOT modify scene data and does NOT affect Play Mode.
    ///  - SetActive: required to make currently-inactive panels render so they can be edited.
    ///    Dirties the scene, but operations are undoable AND a Restore button reverts the
    ///    original active states captured the first time you isolated a panel.
    ///
    /// Menu: Mamie Cuisine > HUD > Panel Editor
    /// </summary>
    public class GameplayPanelEditorWindow : EditorWindow
    {
        // ---------- Panel registry ----------
        // Screens that are normally toggled by gameplay code (mutually exclusive)
        private static readonly string[] ScreenPanels =
        {
            "MarketSection",
            "KitchenSection",
            "RecapScreen",
            "DefeatScreen",
            "VictoryScreen",
            "LoadingScreen",
            "PowerUpSelectionSection",
            "HostessPanel",
            "GalleryPanel",
            "BasketPanel",
            "DerniereChancePopup",
        };

        // Always-active overlays / canvases that visually block the Scene View.
        // These are m_IsActive: 1 in the scene (toggled at runtime via CanvasGroup),
        // so they need SceneVisibilityManager to be hidden in editor.
        private static readonly string[] Blockers =
        {
            "WipePanel",
            "FadeOverlay",
            "DarkOverlay",
            "DangerOverlay",
            "GlowOverlay",
            "ScreenFlash",
            "ScreenBorderGlow",
            "TutorialOverlay",
            "PauseMenu_Canvas",
            "Canvas_Gallery",
            "Canvas_Hostess",
            "MarketHud_Canvas",
            "KitchenHud_Canvas",
        };

        // When isolating a section, the companion HUD canvas should stay visible.
        // Any HUD canvas listed in Blockers but NOT mapped here will be hidden.
        private static readonly Dictionary<string, string> SectionCompanionHud =
            new Dictionary<string, string>
            {
                { "MarketSection", "MarketHud_Canvas" },
                { "KitchenSection", "KitchenHud_Canvas" },
            };

        // Extra panels (themselves in ScreenPanels) that should ALSO be activated
        // when isolating a given section, because they are sub-panels of that section's HUD.
        private static readonly Dictionary<string, string[]> SectionVisibleExtras =
            new Dictionary<string, string[]>
            {
                { "MarketSection", new[] { "BasketPanel" } },
            };

        // Grid roots for tile preview. Dimensions, cellSize and cellSpacing are read
        // at runtime from the GridController component via SerializedObject.
        private const string TilePreviewMarker = "_PanelEditor_PreviewTile";

        // ---------- State ----------
        // Original SetActive state snapshot — captured on first isolate, used by Restore.
        private readonly Dictionary<string, bool> _originalActiveStates = new Dictionary<string, bool>();
        // Original CanvasGroup state snapshot (alpha, interactable, blocksRaycasts), keyed by GO name.
        private readonly Dictionary<string, Vector3> _originalCanvasGroup = new Dictionary<string, Vector3>();
        private string _currentIsolated = null;
        private bool _blockersHidden = false;
        private Vector2 _scroll;

        [MenuItem("Mamie Cuisine/HUD/Panel Editor")]
        public static void ShowWindow()
        {
            var win = GetWindow<GameplayPanelEditorWindow>("Panel Editor");
            win.minSize = new Vector2(320, 480);
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            GUILayout.Label("Gameplay Panel Editor", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Isole un ecran a la fois pour l'editer dans la Scene View.\n" +
                "- 'Hide blockers' : cache uniquement dans la Scene View (ne salit pas la scene).\n" +
                "- 'Isolate' : active la cible et desactive les autres ecrans (Undo dispo).\n" +
                "- 'Restore original states' : remet l'etat actif d'origine, capture lors du 1er isolate.",
                MessageType.Info);

            EditorGUILayout.Space(8);

            // ---------- Blockers ----------
            EditorGUILayout.LabelField("Blockers (Scene View only)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = _blockersHidden ? new Color(1f, 0.7f, 0.4f) : Color.white;
            if (GUILayout.Button(_blockersHidden ? "Show blockers" : "Hide blockers", GUILayout.Height(28)))
                ToggleBlockers(!_blockersHidden);
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField(
                "Cibles : " + string.Join(", ", Blockers),
                EditorStyles.miniLabel);

            EditorGUILayout.Space(10);

            // ---------- Isolation ----------
            EditorGUILayout.LabelField("Isolate a screen", EditorStyles.boldLabel);

            foreach (var name in ScreenPanels)
            {
                EditorGUILayout.BeginHorizontal();

                bool isCurrent = _currentIsolated == name;
                GUI.backgroundColor = isCurrent ? new Color(0.55f, 0.95f, 0.55f) : Color.white;

                if (GUILayout.Button(isCurrent ? "Isolated  " + name : "Isolate  " + name, GUILayout.Height(24)))
                    IsolatePanel(name);

                GUI.backgroundColor = Color.white;

                if (GUILayout.Button("Select", GUILayout.Width(60), GUILayout.Height(24)))
                    SelectByName(name);

                // Status indicator
                var go = FindIncludingInactive(name);
                string status;
                if (go == null) status = "?";
                else status = go.activeSelf ? "On" : "Off";
                EditorGUILayout.LabelField(status, GUILayout.Width(28));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(10);

            // ---------- Restore ----------
            EditorGUILayout.LabelField("Restore", EditorStyles.boldLabel);

            int snapshotCount = _originalActiveStates.Count + _originalCanvasGroup.Count;
            using (new EditorGUI.DisabledScope(snapshotCount == 0))
            {
                if (GUILayout.Button(
                        "Restore original active states (" + snapshotCount + ")",
                        GUILayout.Height(28)))
                    RestoreOriginalStates();
            }

            EditorGUILayout.Space(4);

            if (GUILayout.Button("Reset scene view visibility (show all)", GUILayout.Height(22)))
            {
                SceneVisibilityManager.instance.ShowAll();
                _blockersHidden = false;
                SceneView.RepaintAll();
            }

            EditorGUILayout.Space(10);

            // ---------- Tile preview ----------
            EditorGUILayout.LabelField("Tile preview (dummy, not saved)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn Market tiles", GUILayout.Height(24)))
                SpawnPreviewTiles("MarketGrid");
            if (GUILayout.Button("Spawn Kitchen tiles", GUILayout.Height(24)))
                SpawnPreviewTiles("KitchenGrid");
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Clear preview tiles", GUILayout.Height(22)))
                ClearPreviewTiles();

            EditorGUILayout.LabelField(
                "Les tuiles ont HideFlags.HideAndDontSave : elles disparaissent au save.",
                EditorStyles.miniLabel);

            EditorGUILayout.Space(10);

            // ---------- Quick selects ----------
            EditorGUILayout.LabelField("Quick navigation", EditorStyles.boldLabel);
            if (GUILayout.Button("Select MarketHud_Canvas")) SelectByName("MarketHud_Canvas");
            if (GUILayout.Button("Select KitchenHud_Canvas")) SelectByName("KitchenHud_Canvas");
            if (GUILayout.Button("Select PauseMenu_Canvas")) SelectByName("PauseMenu_Canvas");
            if (GUILayout.Button("Select Canvas_Gallery")) SelectByName("Canvas_Gallery");
            if (GUILayout.Button("Select Canvas_Hostess")) SelectByName("Canvas_Hostess");

            EditorGUILayout.EndScrollView();
        }

        // ---------- Actions ----------

        private void ToggleBlockers(bool hide, string keepHudFor = null)
        {
            SectionCompanionHud.TryGetValue(keepHudFor ?? "", out string keepHud);

            foreach (var name in Blockers)
            {
                // Skip the companion HUD of the currently isolated section so it stays visible
                if (hide && keepHud != null && name == keepHud) continue;

                var go = FindIncludingInactive(name);
                if (go == null) continue;

                // Also hide in Scene View (cheap, doesn't dirty scene)
                if (hide)
                    SceneVisibilityManager.instance.Hide(go, true);
                else
                    SceneVisibilityManager.instance.Show(go, true);

                // Hide in Game View as well — SceneVisibilityManager only affects Scene View.
                // Snapshot original state on first hide so Restore can revert.
                bool shouldBeActive = !hide;

                if (hide)
                {
                    if (!_originalActiveStates.ContainsKey(name))
                        _originalActiveStates[name] = go.activeSelf;
                }

                if (go.activeSelf != shouldBeActive)
                {
                    Undo.RecordObject(go, hide ? "Hide Blocker" : "Show Blocker");
                    go.SetActive(shouldBeActive);
                    EditorUtility.SetDirty(go);
                }
            }

            // Ensure the companion HUD is visible & active
            if (hide && keepHud != null)
            {
                var hudGo = FindIncludingInactive(keepHud);
                if (hudGo != null)
                {
                    SceneVisibilityManager.instance.Show(hudGo, true);

                    if (!hudGo.activeSelf)
                    {
                        if (!_originalActiveStates.ContainsKey(keepHud))
                            _originalActiveStates[keepHud] = hudGo.activeSelf;
                        Undo.RecordObject(hudGo, "Show companion HUD");
                        hudGo.SetActive(true);
                        EditorUtility.SetDirty(hudGo);
                    }

                    // HUD canvases use CanvasGroup.alpha = 0 by default (runtime fade-in),
                    // so SetActive(true) alone isn't enough — also force alpha = 1.
                    ForceCanvasGroupVisible(hudGo, keepHud);
                }
            }

            _blockersHidden = hide;

            if (hide || _currentIsolated != null)
                MarkSceneDirty();

            SceneView.RepaintAll();
            Repaint();
        }

        private void IsolatePanel(string targetName)
        {
            // Toggle off then on if already isolated (gives a clean "deselect" gesture)
            if (_currentIsolated == targetName)
            {
                RestoreOriginalStates();
                return;
            }

            SectionVisibleExtras.TryGetValue(targetName, out string[] extras);

            foreach (var name in ScreenPanels)
            {
                var go = FindIncludingInactive(name);
                if (go == null) continue;

                // Lazy snapshot: only record states we haven't seen yet
                if (!_originalActiveStates.ContainsKey(name))
                    _originalActiveStates[name] = go.activeSelf;

                bool isExtra = extras != null && System.Array.IndexOf(extras, name) >= 0;
                bool shouldBeActive = name == targetName || isExtra;
                if (go.activeSelf == shouldBeActive) continue;

                Undo.RecordObject(go, "Isolate Panel");
                go.SetActive(shouldBeActive);
                EditorUtility.SetDirty(go);
            }

            _currentIsolated = targetName;

            // Always re-run blocker toggle so the companion HUD logic kicks in
            // (e.g. show MarketHud when isolating Market, hide KitchenHud and vice-versa).
            ToggleBlockers(true, targetName);

            // Walk up ancestors of the isolated panel and:
            //  - unhide them in Scene View (in case one of them was hidden as a blocker)
            //  - activate them if inactive (e.g. ResultsSection is m_IsActive: 0 by default
            //    and is the parent of Defeat/Victory/Recap screens)
            //  - force any CanvasGroup along the chain to alpha=1 (panels start at alpha=0
            //    for runtime fade-in via DOTween)
            var target = FindIncludingInactive(targetName);
            if (target != null)
            {
                var t = target.transform;
                bool isFirst = true;
                while (t != null && t.gameObject.scene.IsValid())
                {
                    SceneVisibilityManager.instance.Show(t.gameObject, isFirst);
                    isFirst = false;

                    string ancName = t.gameObject.name;
                    if (!_originalActiveStates.ContainsKey(ancName))
                        _originalActiveStates[ancName] = t.gameObject.activeSelf;

                    if (!t.gameObject.activeSelf)
                    {
                        Undo.RecordObject(t.gameObject, "Activate ancestor");
                        t.gameObject.SetActive(true);
                        EditorUtility.SetDirty(t.gameObject);
                    }

                    if (t.GetComponent<CanvasGroup>() != null)
                        ForceCanvasGroupVisible(t.gameObject, ancName);

                    t = t.parent;
                }

                Selection.activeGameObject = target;
                if (SceneView.lastActiveSceneView != null)
                    SceneView.lastActiveSceneView.FrameSelected();
            }

            // Same walk-up for any extras (BasketPanel for Market, etc.)
            if (extras != null)
            {
                foreach (var extraName in extras)
                {
                    var extraGo = FindIncludingInactive(extraName);
                    if (extraGo == null) continue;

                    var t = extraGo.transform;
                    while (t != null && t.gameObject.scene.IsValid())
                    {
                        SceneVisibilityManager.instance.Show(t.gameObject, false);

                        string ancName = t.gameObject.name;
                        if (!_originalActiveStates.ContainsKey(ancName))
                            _originalActiveStates[ancName] = t.gameObject.activeSelf;

                        if (!t.gameObject.activeSelf)
                        {
                            Undo.RecordObject(t.gameObject, "Activate extra ancestor");
                            t.gameObject.SetActive(true);
                            EditorUtility.SetDirty(t.gameObject);
                        }

                        if (t.GetComponent<CanvasGroup>() != null)
                            ForceCanvasGroupVisible(t.gameObject, ancName);

                        t = t.parent;
                    }
                }
            }

            MarkSceneDirty();
            Repaint();
        }

        private void RestoreOriginalStates()
        {
            foreach (var kv in _originalActiveStates)
            {
                var go = FindIncludingInactive(kv.Key);
                if (go == null) continue;

                // Also un-hide in Scene View (no-op if it wasn't hidden)
                SceneVisibilityManager.instance.Show(go, true);

                if (go.activeSelf == kv.Value) continue;

                Undo.RecordObject(go, "Restore Panel States");
                go.SetActive(kv.Value);
                EditorUtility.SetDirty(go);
            }

            // Restore CanvasGroup states (alpha / interactable / blocksRaycasts)
            foreach (var kv in _originalCanvasGroup)
            {
                var go = FindIncludingInactive(kv.Key);
                if (go == null) continue;
                var cg = go.GetComponent<CanvasGroup>();
                if (cg == null) continue;

                Undo.RecordObject(cg, "Restore CanvasGroup");
                cg.alpha = kv.Value.x;
                cg.interactable = kv.Value.y > 0.5f;
                cg.blocksRaycasts = kv.Value.z > 0.5f;
                EditorUtility.SetDirty(cg);
            }

            _originalActiveStates.Clear();
            _originalCanvasGroup.Clear();
            _currentIsolated = null;
            _blockersHidden = false;
            MarkSceneDirty();
            SceneView.RepaintAll();
            Repaint();
        }

        private void ForceCanvasGroupVisible(GameObject go, string key)
        {
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) return;

            if (!_originalCanvasGroup.ContainsKey(key))
            {
                _originalCanvasGroup[key] = new Vector3(
                    cg.alpha,
                    cg.interactable ? 1f : 0f,
                    cg.blocksRaycasts ? 1f : 0f);
            }

            if (cg.alpha >= 1f && cg.interactable && cg.blocksRaycasts) return;

            Undo.RecordObject(cg, "Force CanvasGroup visible");
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
            EditorUtility.SetDirty(cg);
        }

        // ---------- Helpers ----------

        private static GameObject FindIncludingInactive(string name)
        {
            // Resources.FindObjectsOfTypeAll includes inactive scene objects (also assets — filter them out)
            var all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null) continue;
                if (EditorUtility.IsPersistent(t.gameObject)) continue;
                if ((t.gameObject.hideFlags & HideFlags.NotEditable) != 0) continue;
                if ((t.gameObject.hideFlags & HideFlags.HideAndDontSave) != 0) continue;
                if (t.gameObject.name == name && t.gameObject.scene.IsValid())
                    return t.gameObject;
            }
            return null;
        }

        private static void SelectByName(string name)
        {
            var go = FindIncludingInactive(name);
            if (go == null)
            {
                Debug.LogWarning("[PanelEditor] '" + name + "' not found in current scene.");
                return;
            }
            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);
        }

        private static void MarkSceneDirty()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.IsValid())
                EditorSceneManager.MarkSceneDirty(scene);
        }

        // ---------- Tile preview ----------

        private void SpawnPreviewTiles(string gridName)
        {
            var grid = FindIncludingInactive(gridName);
            if (grid == null)
            {
                Debug.LogWarning("[PanelEditor] '" + gridName + "' not found.");
                return;
            }

            // Find the GridController on the grid GO and read serialized fields without coupling to runtime types
            int cols = 7, rows = 8;
            float cellSize = 0.95f, cellSpacing = 0.02f;

            var components = grid.GetComponents<MonoBehaviour>();
            foreach (var c in components)
            {
                if (c == null) continue;
                if (c.GetType().FullName != "MamieCuisine.Gameplay.GridController") continue;
                var so = new SerializedObject(c);
                var p1 = so.FindProperty("_cols");
                var p2 = so.FindProperty("_rows");
                var p3 = so.FindProperty("_cellSize");
                var p4 = so.FindProperty("_cellSpacing");
                if (p1 != null) cols = p1.intValue;
                if (p2 != null) rows = p2.intValue;
                if (p3 != null) cellSize = p3.floatValue;
                if (p4 != null) cellSpacing = p4.floatValue;
                break;
            }

            // Clean previous preview tiles for this grid
            ClearPreviewTilesUnder(grid.transform);

            float step = cellSize + cellSpacing;
            float offsetX = (cols - 1) * step / 2f;
            float offsetY = (rows - 1) * step / 2f;
            var sprite = GetWhiteSquareSprite();

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    var tile = new GameObject(TilePreviewMarker + "_" + c + "_" + r);
                    tile.hideFlags = HideFlags.HideAndDontSave;
                    tile.transform.SetParent(grid.transform, false);
                    tile.transform.localPosition = new Vector3(
                        c * step - offsetX,
                        r * step - offsetY,
                        0f);
                    tile.transform.localScale = Vector3.one * cellSize;

                    var sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.color = TileColor(c, r);
                    sr.sortingOrder = 100;
                }
            }

            SceneView.RepaintAll();
            Debug.Log("[PanelEditor] Spawned " + (cols * rows) + " preview tiles on " + gridName + ".");
        }

        private void ClearPreviewTiles()
        {
            int removed = 0;
            var all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null) continue;
                if (t.name == null || !t.name.StartsWith(TilePreviewMarker)) continue;
                if (EditorUtility.IsPersistent(t.gameObject)) continue;
                Object.DestroyImmediate(t.gameObject);
                removed++;
            }
            if (removed > 0) SceneView.RepaintAll();
            Debug.Log("[PanelEditor] Cleared " + removed + " preview tiles.");
        }

        private static void ClearPreviewTilesUnder(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                if (child != null && child.name != null && child.name.StartsWith(TilePreviewMarker))
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        private static Color TileColor(int c, int r)
        {
            // Stable pseudo-random palette so the preview reads like a grid of distinct ingredients
            int h = (c * 73856093) ^ (r * 19349663);
            int idx = ((h % 6) + 6) % 6;
            switch (idx)
            {
                case 0: return new Color(0.85f, 0.30f, 0.25f); // tomato
                case 1: return new Color(0.35f, 0.75f, 0.35f); // green
                case 2: return new Color(0.30f, 0.55f, 0.85f); // blue
                case 3: return new Color(0.95f, 0.80f, 0.30f); // yellow
                case 4: return new Color(0.75f, 0.45f, 0.85f); // purple
                default: return new Color(0.95f, 0.55f, 0.30f); // orange
            }
        }

        private static Sprite _whiteSquare;
        private static Sprite GetWhiteSquareSprite()
        {
            if (_whiteSquare != null) return _whiteSquare;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            _whiteSquare = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            _whiteSquare.hideFlags = HideFlags.HideAndDontSave;
            return _whiteSquare;
        }
    }
}
