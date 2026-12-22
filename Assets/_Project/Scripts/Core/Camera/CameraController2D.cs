using UnityEngine;

namespace Core.CameraTools
{
    /// <summary>
    /// Reusable 2D portrait camera controller supporting:
    /// - Pinch-to-zoom (2 fingers on Android/iOS)
    /// - Mouse scroll wheel zoom (Unity Editor)
    /// - Bounded pan when zoomed in (disabled while dragging an item)
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController2D : MonoBehaviour
    {
        public static bool IsDraggingItem { get; set; }

        [Header("Zoom & Aspect Settings")]
        [SerializeField] private float minOrthoSize = 2.8f;
        [SerializeField] private float baseOrthoSize = 5.5f;
        [SerializeField] private float targetPlayWidth = 6.2f;
        [SerializeField] private float zoomSpeedMouse = 1.5f;
        [SerializeField] private float zoomSpeedPinch = 0.01f;

        [Header("Pan Bounds")]
        [SerializeField] private Vector2 panBounds = new Vector2(2.5f, 4.0f);

        private Camera cam;
        private float maxOrthoSize = 5.5f;
        private Vector3 lastPanWorld;
        private bool isPanning;
        private Rect lastSafeArea;
        private int lastScreenW;
        private int lastScreenH;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            UpdateAspectFit();
            cam.orthographicSize = maxOrthoSize;
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenW || Screen.height != lastScreenH)
            {
                UpdateAspectFit();
            }
            // The tray shares world space with the room and must stay reachable.
        }

        private void UpdateAspectFit()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            lastScreenW = Screen.width;
            lastScreenH = Screen.height;
            lastSafeArea = Screen.safeArea;
            float pixelsPerUnit = Mathf.Max(1f, Mathf.Min(lastSafeArea.width / targetPlayWidth,
                lastSafeArea.height / (targetPlayWidth * 1920f / 1080f)));
            float neededForWidth = Screen.height / (2f * pixelsPerUnit);
            Vector2 offset = (new Vector2(Screen.width, Screen.height) * .5f - lastSafeArea.center) / pixelsPerUnit;
            transform.position = new Vector3(offset.x, offset.y, transform.position.z);
            float prevMax = maxOrthoSize;
            maxOrthoSize = Mathf.Max(baseOrthoSize, neededForWidth);
            if (Mathf.Approximately(cam.orthographicSize, prevMax) || cam.orthographicSize > maxOrthoSize)
            {
                cam.orthographicSize = maxOrthoSize;
            }
        }

        public void ResetCamera()
        {
            cam.orthographicSize = maxOrthoSize;
            transform.position = new Vector3(0f, 0f, transform.position.z);
        }

        private void HandlePinchZoom()
        {
            if (Input.touchCount != 2) return;

            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            Vector2 prev0 = t0.position - t0.deltaPosition;
            Vector2 prev1 = t1.position - t1.deltaPosition;

            float prevMag = (prev0 - prev1).magnitude;
            float currMag = (t0.position - t1.position).magnitude;
            float delta = prevMag - currMag;

            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize + delta * zoomSpeedPinch, minOrthoSize, maxOrthoSize);
            ClampPosition();
        }

        private void HandleMouseZoom()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) < 0.001f) return;

            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - scroll * zoomSpeedMouse, minOrthoSize, maxOrthoSize);
            ClampPosition();
        }

        private void HandlePan()
        {
            if (IsDraggingItem || Input.touchCount >= 2)
            {
                isPanning = false;
                return;
            }

            if (cam.orthographicSize >= maxOrthoSize - 0.05f)
            {
                transform.position = Vector3.Lerp(
                    transform.position,
                    new Vector3(0f, 0f, transform.position.z),
                    Time.deltaTime * 8f
                );
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                isPanning = true;
                lastPanWorld = ScreenToWorld(Input.mousePosition);
            }
            else if (Input.GetMouseButton(0) && isPanning)
            {
                Vector3 currentWorld = ScreenToWorld(Input.mousePosition);
                Vector3 diff = lastPanWorld - currentWorld;
                transform.position += new Vector3(diff.x, diff.y, 0f);
                ClampPosition();
                lastPanWorld = ScreenToWorld(Input.mousePosition);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                isPanning = false;
            }
        }

        private Vector3 ScreenToWorld(Vector3 screenPos)
        {
            screenPos.z = Mathf.Abs(transform.position.z);
            return cam.ScreenToWorldPoint(screenPos);
        }

        private void ClampPosition()
        {
            float factor = 1f - (cam.orthographicSize / maxOrthoSize);
            float maxX = panBounds.x * factor;
            float maxY = panBounds.y * factor;
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x, -maxX, maxX);
            pos.y = Mathf.Clamp(pos.y, -maxY, maxY);
            transform.position = pos;
        }
    }
}
