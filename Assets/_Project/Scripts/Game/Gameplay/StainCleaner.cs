using System;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Scrub-to-clean stain component with:
    /// - Pulsing highlight ring so players immediately spot uncleaned stains
    /// - Scrubbing progress bar/ring that fills while dragging across the stain
    /// - Continuous overlap check so swiping from outside cleans smoothly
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

        private Transform outlineRing;
        private SpriteRenderer outlineRenderer;
        private Transform progressFill;
        private GameObject progressRoot;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            stainCollider = GetComponent<Collider2D>();
            mainCamera = Camera.main;
            baseColor = spriteRenderer.color;

            BuildOutlineAndProgressVisuals();
        }

        private void BuildOutlineAndProgressVisuals()
        {
            // Pulsing bright outline ring
            GameObject ringGo = new GameObject("StainPulseRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            outlineRenderer = ringGo.AddComponent<SpriteRenderer>();
            outlineRenderer.sprite = PlaceholderSpriteFactory.GetCircleSprite();
            outlineRenderer.color = new Color(1f, 0.85f, 0.25f, 0.55f);
            outlineRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
            outlineRing = ringGo.transform;

            // Progress bar directly above stain while scrubbing
            progressRoot = new GameObject("ScrubProgress");
            progressRoot.transform.SetParent(transform, false);
            progressRoot.transform.localPosition = new Vector3(0f, 0.65f, -0.1f);
            progressRoot.transform.localScale = new Vector3(1.1f, 0.16f, 1f);
            SpriteRenderer bg = progressRoot.AddComponent<SpriteRenderer>();
            bg.sprite = PlaceholderSpriteFactory.GetSquareSprite();
            bg.color = new Color(0.18f, 0.16f, 0.14f, 0.85f);
            bg.sortingOrder = 40;

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(progressRoot.transform, false);
            fillGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            SpriteRenderer fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = PlaceholderSpriteFactory.GetSquareSprite();
            fillSr.color = new Color(0.32f, 0.88f, 0.48f, 1f);
            fillSr.sortingOrder = 41;
            progressFill = fillGo.transform;
            progressRoot.SetActive(false);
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
            if (IsCleaned) return;

            // Gentle pulsing ring so stains stand out
            if (outlineRing != null)
            {
                float pulse = 1.08f + Mathf.Sin(Time.time * 4.5f) * 0.12f;
                outlineRing.localScale = Vector3.one * pulse;
            }

            if (Core.DragDrop.DraggableItem2D.InputLocked || Core.CameraTools.CameraController2D.IsDraggingItem || (Input.touchCount==0 && !Input.GetMouseButton(0))) return;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null || stainCollider == null) return;

            Vector3 screenPos = Input.touchCount>0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;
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

            if (progressRoot != null && !progressRoot.activeSelf)
            {
                progressRoot.SetActive(true);
            }
            if (progressFill != null)
            {
                progressFill.localScale = new Vector3(CleanProgress, 0.72f, 1f);
                progressFill.localPosition = new Vector3((CleanProgress - 1f) * 0.5f, 0f, -0.02f);
            }

            if (CleanProgress >= 1f)
            {
                IsCleaned = true;
                gameObject.SetActive(false);
                OnCleaned?.Invoke(this);
            }
        }
    }
}
