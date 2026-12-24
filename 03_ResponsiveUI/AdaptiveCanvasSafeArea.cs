// Portfolio adaptation: CanvasSafeArea.cs (adaptive reference resolution and safe anchors).
using UnityEngine;
using UnityEngine.UI;

namespace Portfolio.UI
{
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public sealed class AdaptiveCanvasSafeArea : MonoBehaviour
    {
        [System.Serializable]
        private struct ResolutionProfile
        {
            public Vector2 narrow, preferred, wide;
        }

        [SerializeField] private RectTransform safeArea;
        [SerializeField] private ResolutionProfile portrait = new()
        {
            narrow = new Vector2(720, 1440),
            preferred = new Vector2(864, 1536),
            wide = new Vector2(960, 1280)
        };
        [SerializeField] private ResolutionProfile landscape = new()
        {
            narrow = new Vector2(1080, 1080),
            preferred = new Vector2(1920, 1080),
            wide = new Vector2(2640, 1080)
        };

        private CanvasScaler scaler;
        private Vector2 lastScreen;
        private Rect lastSafe;

        private void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        }

        private void OnEnable() => Refresh(true);
        private void LateUpdate() => Refresh(false);

        public void Refresh(bool force)
        {
            if (safeArea == null || scaler == null) return;
            var screen = new Vector2(Screen.width, Screen.height);
            var deviceSafe = Screen.safeArea;
            if (screen.x <= 0 || screen.y <= 0) return;
            if (!force && screen == lastScreen && deviceSafe == lastSafe) return;

            var profile = screen.x >= screen.y ? landscape : portrait;
            if (!IsValid(profile)) return;

            float aspect = screen.x / screen.y;
            float bestAspect = profile.preferred.x / profile.preferred.y;
            var resolution = aspect >= bestAspect
                ? new Vector2(profile.preferred.y * aspect, profile.preferred.y)
                : new Vector2(profile.preferred.x, profile.preferred.x / aspect);

            resolution.x = Mathf.Clamp(resolution.x, profile.narrow.x, profile.wide.x);
            resolution.y = Mathf.Clamp(resolution.y,
                Mathf.Min(profile.narrow.y, profile.wide.y),
                Mathf.Max(profile.narrow.y, profile.wide.y));

            float match = Mathf.InverseLerp(profile.narrow.x / profile.narrow.y,
                profile.wide.x / profile.wide.y, aspect);
            scaler.referenceResolution = resolution;
            scaler.matchWidthOrHeight = match;

            // CanvasScaler uses logarithmic interpolation of width/height scales.
            float scale = Mathf.Pow(2f, Mathf.Lerp(
                Mathf.Log(screen.x / resolution.x, 2f),
                Mathf.Log(screen.y / resolution.y, 2f), match));

            // Fit the design rectangle inside the viewport, then intersect device safe area.
            var design = Vector2.Min(Vector2.one, Divide(resolution * scale, screen));
            var designMin = (Vector2.one - design) * 0.5f;
            var designMax = designMin + design;
            var min = Vector2.Max(designMin, Divide(deviceSafe.min, screen));
            var max = Vector2.Min(designMax, Divide(deviceSafe.max, screen));
            if (max.x <= min.x || max.y <= min.y) return;

            // safeArea is a direct child of the full-screen canvas.
            safeArea.pivot = new Vector2(0.5f, 0.5f);
            safeArea.anchorMin = min;
            safeArea.anchorMax = max;
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            lastScreen = screen;
            lastSafe = deviceSafe;
        }

        private static Vector2 Divide(Vector2 a, Vector2 b)
            => new Vector2(a.x / b.x, a.y / b.y);

        private static bool IsValid(ResolutionProfile p)
            => p.narrow.x > 0 && p.narrow.y > 0 && p.preferred.x > 0 &&
               p.preferred.y > 0 && p.wide.x >= p.narrow.x && p.wide.y > 0 &&
               p.narrow.x / p.narrow.y <= p.wide.x / p.wide.y;
    }
}
