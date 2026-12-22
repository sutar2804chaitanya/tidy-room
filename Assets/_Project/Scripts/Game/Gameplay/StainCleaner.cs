using System;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Scrub-to-clean stain component.
    /// Dragging across the stain fades it out until it is completely clean.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class StainCleaner : MonoBehaviour
    {
        [SerializeField] private float cleanAmountPerSecond = 0.85f;
        public bool IsCleaned { get; private set; }
        public float CleanProgress { get; private set; }

        public event Action<StainCleaner> OnCleaned;

        private SpriteRenderer spriteRenderer;
        private Collider2D stainCollider;
        private Camera mainCamera;
        private Color baseColor;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            stainCollider = GetComponent<Collider2D>();
            mainCamera = Camera.main;
            baseColor = spriteRenderer.color;
        }

        public void SetBaseColor(Color color)
        {
            baseColor = color;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
            }
        }

        private void Update()
        {
            if (IsCleaned || !Input.GetMouseButton(0)) return;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null || stainCollider == null) return;

            Vector3 screenPos = Input.mousePosition;
            screenPos.z = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
            Vector2 worldPos = mainCamera.ScreenToWorldPoint(screenPos);

            if (stainCollider.OverlapPoint(worldPos))
            {
                ScrubStep();
            }
        }

        private void ScrubStep()
        {
            if (IsCleaned) return;

            CleanProgress = Mathf.Clamp01(CleanProgress + cleanAmountPerSecond * Time.deltaTime);
            Color c = baseColor;
            c.a = baseColor.a * (1f - CleanProgress);
            spriteRenderer.color = c;

            if (CleanProgress >= 1f)
            {
                IsCleaned = true;
                gameObject.SetActive(false);
                OnCleaned?.Invoke(this);
            }
        }
    }
}
