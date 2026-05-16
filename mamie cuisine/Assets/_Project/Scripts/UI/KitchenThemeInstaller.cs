using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Lightweight theme installer for the Kitchen phase.
    /// Applies safe area, CaurisContainer fix, vignette, and camera background
    /// — the same improvements made to the Market HUD.
    ///
    /// Attach to the same Canvas as KitchenHudUI.
    /// </summary>
    public class KitchenThemeInstaller : MonoBehaviour
    {
        [Header("References — Auto-found if null")]
        [SerializeField] private KitchenHudUI _kitchenHudUI;

        [Header("Vignette")]
        [SerializeField] [Range(0f, 1f)]
        private float _vignetteIntensity = 0.35f;

        [Header("Camera")]
        [SerializeField]
        private Color _cameraBackgroundColor = new Color(0.22f, 0.14f, 0.08f, 1f);

        #region Private State

        private float _cachedSafeTop = -1f;
        private float _cachedSafeLeft = -1f;
        private float _cachedSafeRight = -1f;

        private bool _themeApplied;

        #endregion

        private void Start()
        {
            Debug.Log($"[BUG][KitchenThemeInstaller] Start fired. frame={Time.frameCount} alreadyApplied={_themeApplied} GO={name}");
            if (_themeApplied) return;
            _themeApplied = true;

            if (_kitchenHudUI == null)
                _kitchenHudUI = GetComponentInChildren<KitchenHudUI>(true);
            if (_kitchenHudUI == null)
                _kitchenHudUI = FindFirstObjectByType<KitchenHudUI>(FindObjectsInactive.Include);

            ApplyCameraBackground();
            ApplyVignette();
            ApplyHeaderSafeArea();
            FixCaurisContainerLayout();
            StyleObjectiveHeader();
            StyleRecipeTracker();

            Debug.Log("[KitchenThemeInstaller] Kitchen theme applied.");
        }

        #region Camera Background

        private void ApplyCameraBackground()
        {
            var cam = Camera.main;
            if (cam != null)
                cam.backgroundColor = _cameraBackgroundColor;
        }

        #endregion

        #region Vignette

        private void ApplyVignette()
        {
            if (_vignetteIntensity <= 0f) return;

            var existing = transform.Find("KitchenVignette");
            if (existing != null) return;

            var vignetteGO = new GameObject("KitchenVignette");
            vignetteGO.transform.SetParent(transform, false);
            vignetteGO.transform.SetAsFirstSibling();

            var rect = vignetteGO.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = vignetteGO.AddComponent<Image>();
            img.sprite = GenerateVignetteSprite();
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.color = new Color(0f, 0f, 0f, _vignetteIntensity);
        }

        private static Sprite _vignetteSprite;

        private static Sprite GenerateVignetteSprite()
        {
            if (_vignetteSprite != null) return _vignetteSprite;

            const int size = 256;
            float centerX = (size - 1) / 2f;
            float centerY = (size - 1) / 2f;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - centerX) / centerX;
                    float dy = (y - centerY) / centerY;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(dist);
                    float alpha = t * t * t;
                    pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();

            _vignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            _vignetteSprite.name = "KitchenVignette";
            return _vignetteSprite;
        }

        #endregion

        #region Safe Area

        private void ComputeSafeAreaInsets(out float top, out float left, out float right)
        {
            if (_cachedSafeTop >= 0f)
            {
                top = _cachedSafeTop;
                left = _cachedSafeLeft;
                right = _cachedSafeRight;
                return;
            }

            Rect safeArea = Screen.safeArea;
            float screenW = Screen.width;
            float screenH = Screen.height;

            if (screenW <= 0 || screenH <= 0)
            {
                top = left = right = 0f;
                return;
            }

            float topInsetPx = screenH - safeArea.yMax;
            float leftInsetPx = safeArea.xMin;
            float rightInsetPx = screenW - safeArea.xMax;

            float canvasScale = 1f;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    float refW = scaler.referenceResolution.x;
                    float refH = scaler.referenceResolution.y;
                    float match = scaler.matchWidthOrHeight;
                    float logW = Mathf.Log(screenW / refW, 2);
                    float logH = Mathf.Log(screenH / refH, 2);
                    float scaleFactor = Mathf.Pow(2, Mathf.Lerp(logW, logH, match));
                    canvasScale = 1f / scaleFactor;
                }
            }

            _cachedSafeTop = topInsetPx * canvasScale;
            _cachedSafeLeft = leftInsetPx * canvasScale;
            _cachedSafeRight = rightInsetPx * canvasScale;

            top = _cachedSafeTop;
            left = _cachedSafeLeft;
            right = _cachedSafeRight;
        }

        private void ApplyHeaderSafeArea()
        {
            if (_kitchenHudUI == null) return;

            // Find HeaderBar in kitchen hierarchy
            RectTransform headerRect = null;
            var headerTransform = _kitchenHudUI.transform.Find("HeaderBar");
            if (headerTransform == null)
                headerTransform = FindChildRecursive(_kitchenHudUI.transform, "HeaderBar");
            if (headerTransform != null)
                headerRect = headerTransform as RectTransform;

            if (headerRect == null) return;

            ComputeSafeAreaInsets(out float topInset, out float leftInset, out float rightInset);

            Debug.Log($"[BUG][KitchenThemeInstaller] ApplyHeaderSafeArea BEFORE: pos.y={headerRect.anchoredPosition.y:F1} topInset={topInset:F1} frame={Time.frameCount}");
            if (topInset < 2f && leftInset < 2f && rightInset < 2f) return;

            // Push header down below notch
            var pos = headerRect.anchoredPosition;
            pos.y = -topInset;
            headerRect.anchoredPosition = pos;
            Debug.Log($"[BUG][KitchenThemeInstaller] ApplyHeaderSafeArea AFTER:  pos.y={headerRect.anchoredPosition.y:F1} frame={Time.frameCount}");

            // Add horizontal padding
            var hlg = headerRect.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                var padding = hlg.padding;
                padding.left = Mathf.Max(padding.left, Mathf.CeilToInt(leftInset));
                padding.right = Mathf.Max(padding.right, Mathf.CeilToInt(rightInset));
                hlg.padding = padding;
            }
            else
            {
                headerRect.offsetMin = new Vector2(leftInset, headerRect.offsetMin.y);
                headerRect.offsetMax = new Vector2(-rightInset, headerRect.offsetMax.y);
            }

            Debug.Log($"[KitchenThemeInstaller] Safe area applied: top={topInset:F0}, left={leftInset:F0}, right={rightInset:F0}");
        }

        #endregion

        #region CaurisContainer Fix

        private void FixCaurisContainerLayout()
        {
            if (_kitchenHudUI == null) return;

            // Search in kitchen hierarchy — try both names
            var caurisContainer = FindChildRecursive(_kitchenHudUI.transform, "CaurisContainer");
            if (caurisContainer == null)
                caurisContainer = FindChildRecursive(_kitchenHudUI.transform, "CaurisCounter");
            if (caurisContainer == null)
                caurisContainer = FindChildRecursive(_kitchenHudUI.transform, "CaurisSection");
            if (caurisContainer == null) return;

            // Increase width so icon + text don't overlap
            var le = caurisContainer.GetComponent<LayoutElement>();
            if (le != null)
                le.preferredWidth = 160f;

            var hlg = caurisContainer.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
                hlg.spacing = 8f;

            // Fix icon: set proper size, sprite, and ensure visible — create if missing
            var caurisIcon = FindChildRecursive(caurisContainer, "CaurisIcon");
            if (caurisIcon == null)
            {
                // Create the icon GameObject
                var iconGO = new GameObject("CaurisIcon");
                iconGO.transform.SetParent(caurisContainer, false);
                iconGO.transform.SetAsFirstSibling();
                iconGO.AddComponent<RectTransform>();
                iconGO.AddComponent<Image>();
                caurisIcon = iconGO.transform;
            }

            caurisIcon.gameObject.SetActive(true);

            var iconRect = caurisIcon.GetComponent<RectTransform>();
            if (iconRect != null)
                iconRect.sizeDelta = new Vector2(40f, 40f);

            // Force LayoutElement so HLG respects the size
            var iconLE = caurisIcon.GetComponent<LayoutElement>();
            if (iconLE == null) iconLE = caurisIcon.gameObject.AddComponent<LayoutElement>();
            iconLE.preferredWidth = 40f;
            iconLE.preferredHeight = 40f;
            iconLE.flexibleWidth = 0f;

            // Cauris icon sprite is now WYSIWYG — assign it directly on the Image
            // component in the scene. Only ensure the component is enabled.
            var iconImg = caurisIcon.GetComponent<Image>();
            if (iconImg != null)
                iconImg.enabled = true;

            // Style text to match market
            var caurisText = FindChildRecursive(caurisContainer, "CaurisText");
            if (caurisText != null)
            {
                var tmp = caurisText.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.fontSize = 28f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = Color.white;
                }
            }

            Debug.Log("[KitchenThemeInstaller] CaurisContainer layout fixed.");
        }

        #endregion

        #region Objective Header Styling

        /// <summary>
        /// Styles the objective header to match Market "MOVES" style:
        /// Big dish name on top, smaller counter below, centered.
        /// </summary>
        private void StyleObjectiveHeader()
        {
            if (_kitchenHudUI == null) return;

            // Find the ObjectiveLabel or TitleContainer in the header
            var objectiveLabel = FindChildRecursive(_kitchenHudUI.transform, "ObjectiveLabel");
            if (objectiveLabel == null)
                objectiveLabel = FindChildRecursive(_kitchenHudUI.transform, "TitleContainer");
            if (objectiveLabel == null) return;

            // Style the TMP on the objective label — same as Market MOVES (48pt white bold)
            var tmp = objectiveLabel.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.fontSize = 42f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
                UITypography.ApplyImpact(tmp, UITypography.Size.DisplaySmall);
            }

            Debug.Log("[KitchenThemeInstaller] Objective header styled.");
        }

        #endregion

        #region Recipe Tracker Styling

        /// <summary>
        /// Styles the RecipeTrackerUI: wood panel background (same as basket),
        /// bigger icons, "+" separators, no labels.
        /// </summary>
        private void StyleRecipeTracker()
        {
            if (_kitchenHudUI == null) return;

            var recipeTracker = _kitchenHudUI.GetComponentInChildren<RecipeTrackerUI>(true);
            if (recipeTracker == null)
                recipeTracker = FindFirstObjectByType<RecipeTrackerUI>(FindObjectsInactive.Include);
            if (recipeTracker == null) return;

            var trackerRect = recipeTracker.GetComponent<RectTransform>();

            // Position and size like the market basket bar
            if (trackerRect != null)
            {
                float safeTop = 0f;
                ComputeSafeAreaInsets(out safeTop, out _, out _);

                Debug.Log($"[BUG][KitchenThemeInstaller] StyleRecipeTracker BEFORE: pos.y={trackerRect.anchoredPosition.y:F1} safeTop={safeTop:F1} frame={Time.frameCount}");
                trackerRect.anchorMin = new Vector2(0.05f, 1f);
                trackerRect.anchorMax = new Vector2(0.95f, 1f);
                trackerRect.pivot = new Vector2(0.5f, 1f);
                trackerRect.anchoredPosition = new Vector2(0f, -90f - safeTop);
                trackerRect.sizeDelta = new Vector2(0f, 200f);
                Debug.Log($"[BUG][KitchenThemeInstaller] StyleRecipeTracker AFTER:  pos.y={trackerRect.anchoredPosition.y:F1} frame={Time.frameCount}");
            }

            // Recipe tracker background sprite is now WYSIWYG — assign it directly
            // on the Image component in the scene. Only fall back to color tint if
            // no sprite is set.
            var trackerImg = recipeTracker.GetComponent<Image>();
            if (trackerImg != null)
            {
                if (trackerImg.sprite == null)
                    trackerImg.color = new Color(0.45f, 0.30f, 0.15f, 0.95f);
                trackerImg.raycastTarget = false;
            }

            // Ensure any layout group on the tracker doesn't shrink icons
            var trackerHLG = recipeTracker.GetComponent<HorizontalLayoutGroup>();
            if (trackerHLG != null)
            {
                trackerHLG.childControlWidth = false;
                trackerHLG.childControlHeight = false;
                trackerHLG.childForceExpandWidth = false;
                trackerHLG.childForceExpandHeight = false;
                trackerHLG.childAlignment = TextAnchor.MiddleCenter;
                trackerHLG.spacing = 4f;
            }

            // Hide all text labels in the recipe tracker (INGREDIENTS, dish name, counter)
            HideAllTextLabels(recipeTracker.transform);

            // (all text labels already hidden by HideAllTextLabels above)

            // Enlarge ingredient icons (big size for visibility)
            EnlargeIngredientIcons(recipeTracker.transform, 180f);

            // Add "+" and "=" formula separators
            StartCoroutine(AddFormulaSymbols(recipeTracker.transform));

            // Make dish icon visible and properly sized
            ShowDishIcon(recipeTracker);

            Debug.Log("[KitchenThemeInstaller] Recipe tracker styled with wood panel.");
        }

        /// <summary>
        /// Hides all TMP text objects in the recipe tracker that aren't formula separators.
        /// This catches "INGREDIENTS", dish name, counter, etc. regardless of naming.
        /// </summary>
        private void HideAllTextLabels(Transform parent)
        {
            var allTmp = parent.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var tmp in allTmp)
            {
                // Don't hide our own formula separators
                if (tmp.gameObject.name.Contains("Sep")) continue;
                tmp.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Shows the dish icon in the recipe tracker after the "=" sign.
        /// Creates one if it doesn't exist in the prefab.
        /// </summary>
        private void ShowDishIcon(RecipeTrackerUI recipeTracker)
        {
            // Try to find DishIcon in children
            var dishIconTransform = FindChildRecursive(recipeTracker.transform, "DishIcon");
            if (dishIconTransform != null)
            {
                dishIconTransform.gameObject.SetActive(true);
                var rect = dishIconTransform.GetComponent<RectTransform>();
                if (rect != null)
                    rect.sizeDelta = new Vector2(180f, 180f);

                var le = dishIconTransform.GetComponent<LayoutElement>();
                if (le == null) le = dishIconTransform.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 180f;
                le.preferredHeight = 180f;
                le.minWidth = 180f;
                le.minHeight = 180f;
                le.flexibleWidth = 0f;

                // Ensure it's at the end (after "=" separator)
                dishIconTransform.SetAsLastSibling();
            }
        }

        private void HideChildByName(Transform parent, string name)
        {
            var child = FindChildRecursive(parent, name);
            if (child != null)
                child.gameObject.SetActive(false);
        }

        private void EnlargeIngredientIcons(Transform parent, float size)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (!child.name.Contains("Icon") && !child.name.Contains("Ingredient"))
                    continue;

                var img = child.GetComponent<Image>();
                if (img == null) continue;

                var rect = child.GetComponent<RectTransform>();
                if (rect != null)
                    rect.sizeDelta = new Vector2(size, size);

                var le = child.GetComponent<LayoutElement>();
                if (le == null) le = child.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = size;
                le.preferredHeight = size;
                le.minWidth = size;
                le.minHeight = size;
                le.flexibleWidth = 0f;
            }
        }

        private System.Collections.IEnumerator AddFormulaSymbols(Transform trackerParent)
        {
            yield return null; // wait one frame for layout

            // Find the icon container — could be the tracker itself or a child
            Transform iconParent = trackerParent;

            // Look for existing ingredient icons
            var icons = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < iconParent.childCount; i++)
            {
                var child = iconParent.GetChild(i);
                if (child.name.Contains("Icon") || child.name.Contains("Ingredient"))
                {
                    var img = child.GetComponent<Image>();
                    if (img != null && child.gameObject.activeSelf)
                        icons.Add(child);
                }
            }

            if (icons.Count < 2) yield break;

            // Check if we already added separators
            if (trackerParent.Find("PlusSep_0") != null) yield break;

            // Insert "+" between icons and "=" at the end
            // We need to rearrange sibling order: icon0, +, icon1, +, icon2, =
            int insertOffset = 0;
            for (int i = 0; i < icons.Count; i++)
            {
                // Set icon sibling index
                icons[i].SetSiblingIndex(i * 2 + insertOffset);

                if (i < icons.Count - 1)
                {
                    // Add "+" separator after this icon
                    var plusGO = CreateSeparatorText($"PlusSep_{i}", "+", trackerParent);
                    plusGO.transform.SetSiblingIndex(i * 2 + 1 + insertOffset);
                }
            }

            // Add "=" after the last icon
            var equalsGO = CreateSeparatorText("EqualsSep", "=", trackerParent);
            equalsGO.transform.SetAsLastSibling();
        }

        private GameObject CreateSeparatorText(string name, string symbol, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(24f, 48f);

            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = 24f;
            le.preferredHeight = 48f;
            le.flexibleWidth = 0f;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = symbol;
            tmp.fontSize = 28f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(1f, 0.85f, 0.35f, 0.9f); // gold
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;

            return go;
        }

        #endregion

        #region Utility

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;
                var found = FindChildRecursive(child, name);
                if (found != null) return found;
            }
            return null;
        }

        #endregion
    }
}
