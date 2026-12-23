using System;
using UnityEngine;

namespace Core.CameraTools
{
    // Keep targets fixed in the middle of the safe area. Only the outside of
    // the room painting extends into extra space and behind system cutouts.
    [RequireComponent(typeof(Camera))]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class CameraController2D : MonoBehaviour
    {
        public static bool IsDraggingItem { get; set; }
        [SerializeField] private float targetPlayWidth = 6.2f;
        public float PlayWidth => targetPlayWidth;
        public event Action LayoutChanged;
        public Vector2 Coverage { get; private set; }
        public float TrayY { get; private set; } = -3.58f;
        private Camera cam;
        private Rect lastSafeArea;
        private int lastScreenW, lastScreenH;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            ResetCamera();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenW || Screen.height != lastScreenH)
                ResetCamera();
        }

        public void ResetCamera() => ApplyLayout(Screen.width, Screen.height, Screen.safeArea);

        public void ApplyLayout(int width, int height, Rect safe)
        {
            if (width <= 0 || height <= 0) return;
            lastScreenW = width;
            lastScreenH = height;
            lastSafeArea = safe;
            if (safe.width < 1 || safe.height < 1) safe = new Rect(0, 0, width, height);
            float unit = Mathf.Min(safe.width, safe.height * (9f / 16f)) / targetPlayWidth;
            var offset = (new Vector2(width, height) * .5f - safe.center) / unit;
            transform.position = new Vector3(offset.x, offset.y, transform.position.z);
            cam.rect = new Rect(0, 0, 1, 1);
            cam.orthographicSize = height / (2f * unit);
            Coverage = new Vector2(width / unit + 2f * Mathf.Abs(offset.x),
                height / unit + 2f * Mathf.Abs(offset.y));
            TrayY = (328f * targetPlayWidth / 1080f) - safe.height / (2f * unit);
            LayoutChanged?.Invoke();
        }
    }
}
