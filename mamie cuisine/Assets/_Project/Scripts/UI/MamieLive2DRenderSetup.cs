using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Rendering;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Sets up a dedicated camera + RenderTexture pipeline to render the Live2D Mamie model
    /// into a UI RawImage. Attach this to the Mamie_NAN GameObject.
    /// </summary>
    public class MamieLive2DRenderSetup : MonoBehaviour
    {
        [Header("UI Target")]
        [SerializeField] [Tooltip("RawImage in the hostess Canvas where Live2D will be displayed")]
        private RawImage _targetRawImage;

        [Header("Render Settings")]
        [SerializeField] private int _textureWidth = 512;
        [SerializeField] private int _textureHeight = 768;

        [Header("Debug")]
        [SerializeField] private bool _enableDiagnostics = false;

        private Camera _renderCamera;
        private RenderTexture _renderTexture;

        /// <summary>The RenderTexture capturing the Live2D model. Available after Awake.</summary>
        public RenderTexture RenderTex => _renderTexture;

        /// <summary>Enable the RT camera without showing the hostess RawImage.</summary>
        public void EnableRenderCamera()
        {
            if (_renderCamera != null)
                _renderCamera.enabled = true;
        }

        private void Awake()
        {
            if (GetComponent<CubismUpdateController>() == null)
            {
                gameObject.AddComponent<CubismUpdateController>();
            }

            SetupRenderPipeline();
        }

        private void OnDestroy()
        {
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
            }

            if (_renderCamera != null)
            {
                Destroy(_renderCamera.gameObject);
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);

            if (_targetRawImage != null)
                _targetRawImage.gameObject.SetActive(true);
            if (_renderCamera != null)
                _renderCamera.enabled = true;

            StartCoroutine(ShowDelayed());
        }

        public void Hide()
        {
            if (_targetRawImage != null)
                _targetRawImage.gameObject.SetActive(false);
            if (_renderCamera != null)
                _renderCamera.enabled = false;
        }

        private void SetupRenderPipeline()
        {
            // Move model far off-screen so main camera doesn't render it in the grid.
            // The dedicated RT camera follows it to capture the Live2D model.
            var offscreen = new Vector3(100f, 100f, 0f);
            transform.position = offscreen;

            _renderTexture = new RenderTexture(_textureWidth, _textureHeight, 24, RenderTextureFormat.ARGB32);
            _renderTexture.name = "MamieLive2D_RT";
            _renderTexture.Create();

            var camObj = new GameObject("Live2D_Camera");
            camObj.transform.position = offscreen + new Vector3(0f, 0f, -10f);
            camObj.transform.rotation = Quaternion.identity;

            _renderCamera = camObj.AddComponent<Camera>();
            _renderCamera.orthographic = true;
            _renderCamera.orthographicSize = 0.6f;
            _renderCamera.nearClipPlane = 0.01f;
            _renderCamera.farClipPlane = 100f;
            _renderCamera.clearFlags = CameraClearFlags.SolidColor;
            _renderCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _renderCamera.cullingMask = -1;
            _renderCamera.targetTexture = _renderTexture;
            _renderCamera.depth = -2;

            var urpCameraData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCameraData.renderType = CameraRenderType.Base;
            urpCameraData.renderShadows = false;
            urpCameraData.requiresColorOption = CameraOverrideOption.Off;
            urpCameraData.requiresDepthOption = CameraOverrideOption.Off;

            // Use the Forward renderer (Mobile_Renderer at index 1 in PC_RPAsset)
            // to avoid Deferred rendering + Render Graph conflicts with Live2D
            urpCameraData.SetRenderer(1);

            var renderController = GetComponent<CubismRenderController>();
            if (renderController == null)
                renderController = GetComponentInChildren<CubismRenderController>();

            if (renderController != null)
            {
                renderController.CameraToFace = _renderCamera;
            }

            if (_targetRawImage != null)
            {
                _targetRawImage.texture = _renderTexture;
            }

            Hide();
            StartCoroutine(InitializeModelDelayed());

            Debug.Log("[MamieLive2DRenderSetup] RenderTexture pipeline ready.");
        }

        private IEnumerator ShowDelayed()
        {
            // Wait a few frames for model to fully update after being shown
            for (int i = 0; i < 3; i++)
                yield return null;

            var model = GetComponent<CubismModel>();
            if (model != null)
            {
                model.ForceUpdateNow();

                // Auto-fit camera to model bounds
                var canvasInfo = model.CanvasInformation;
                if (canvasInfo != null && canvasInfo.PixelsPerUnit > 0)
                {
                    float modelHeight = canvasInfo.CanvasHeight / canvasInfo.PixelsPerUnit;
                    float modelWidth = canvasInfo.CanvasWidth / canvasInfo.PixelsPerUnit;

                    float aspect = (float)_textureWidth / _textureHeight;
                    float sizeFromHeight = (modelHeight / 2f) * 1.2f;
                    float sizeFromWidth = (modelWidth / 2f) * 1.2f / aspect;
                    _renderCamera.orthographicSize = Mathf.Max(sizeFromHeight, sizeFromWidth);
                }
            }

            if (_enableDiagnostics)
            {
                yield return null;
                RunDiagnostics();
            }
        }

        private IEnumerator InitializeModelDelayed()
        {
            yield return null;

            var model = GetComponent<CubismModel>();
            if (model != null)
            {
                model.ForceUpdateNow();
            }

            var updateController = GetComponent<CubismUpdateController>();
            if (updateController != null)
            {
                updateController.Refresh();
            }
        }

        [ContextMenu("Run Diagnostics")]
        public void RunDiagnostics()
        {
            Debug.Log("=== [MamieLive2DRenderSetup] DIAGNOSTICS ===");

            var model = GetComponent<CubismModel>();
            Debug.Log($"  Model: {(model != null ? "FOUND" : "MISSING")} | IsRevived={model?.IsRevived} | Moc={model?.Moc?.name ?? "NULL"}");
            Debug.Log($"  Drawables={model?.Drawables?.Length ?? 0} | Parameters={model?.Parameters?.Length ?? 0}");

            var rc = GetComponent<CubismRenderController>();
            if (rc == null) rc = GetComponentInChildren<CubismRenderController>();
            Debug.Log($"  RenderController: {(rc != null ? "FOUND" : "MISSING")} | enabled={rc?.enabled} | Opacity={rc?.Opacity}");
            Debug.Log($"  CameraToFace: {(rc?.CameraToFace != null ? rc.CameraToFace.name : "NULL")}");

            if (rc?.Renderers != null)
            {
                int active = 0;
                bool allHaveTex = true;
                foreach (var r in rc.Renderers)
                {
                    if (r == null) continue;
                    if (r.enabled && r.MeshRenderer.enabled && r.gameObject.activeSelf) active++;
                    if (r.MainTexture == null) allHaveTex = false;
                }
                Debug.Log($"  Renderers: {active}/{rc.Renderers.Length} active | AllTextured={allHaveTex}");
            }

            Debug.Log($"  TargetRawImage: {(_targetRawImage != null ? _targetRawImage.name : "NULL")} | RT: {(_renderTexture != null ? $"{_renderTexture.width}x{_renderTexture.height}" : "NULL")}");
            Debug.Log($"  RTCamera: {(_renderCamera != null ? $"pos={_renderCamera.transform.position} ortho={_renderCamera.orthographicSize} enabled={_renderCamera.enabled}" : "NULL")}");
            Debug.Log($"  Model pos={transform.position} scale={transform.localScale}");

            var group = CubismRenderControllerGroup.GetInstance();
            Debug.Log($"  RenderGroup: {group.RenderControllers?.Length ?? 0} controllers");
            Debug.Log("=== END ===");
        }
    }
}
