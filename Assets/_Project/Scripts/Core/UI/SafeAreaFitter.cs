using UnityEngine;

namespace Core.UI
{
    /// <summary>
    /// Reusable Android/iOS Safe Area fitter.
    /// Attach to a full-screen UI Panel inside your Canvas so buttons never sit under a phone notch.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea ||
                Screen.width != lastScreenSize.x ||
                Screen.height != lastScreenSize.y)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea() => ApplyLayout(Screen.width, Screen.height, Screen.safeArea);

        public void ApplyLayout(int width, int height, Rect safeArea)
        {
            if (width <= 0 || height <= 0) return;
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(width, height);
            if (safeArea.width < 1 || safeArea.height < 1) safeArea = new Rect(0, 0, width, height);

            // Keep HUD and orthographic room in the same centered design frame.
            var canvas = GetComponentInParent<Canvas>();
            // Keep all controls above world-space sprites, including when
            // the canvas is rendered into a camera target.
            canvas.sortingOrder = Core.DragDrop.RoomOrder.Ui;
            var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;
            float scale = Mathf.Min(safeArea.width / 1080f, safeArea.height / 1920f);
            scaler.scaleFactor = Mathf.Max(.01f, scale);
            canvas.scaleFactor = scaler.scaleFactor;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= width;
            anchorMin.y /= height;
            anchorMax.x /= width;
            anchorMax.y /= height;

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = rectTransform.offsetMax = Vector2.zero;
        }
    }
}
