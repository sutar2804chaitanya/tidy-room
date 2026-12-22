using System;
using UnityEngine;

namespace TidyRoom.Gameplay
{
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

        private SpriteRenderer shadow;
        private Color shadowTint;
        private float nextPuff;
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
            var child = transform.Find("Soft shadow");
            if (child)
            {
                shadow=child.GetComponent<SpriteRenderer>();
                shadowTint=shadow.color;
            }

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
            if (Input.touchCount>0) ScrubAt(Input.GetTouch(0).position,Time.deltaTime);
            else if (Input.GetMouseButton(0)) ScrubAt(Input.mousePosition,Time.deltaTime);
        }

        public void ScrubAt(Vector2 screenPoint,float seconds)
        {
            if (IsCleaned || seconds<=0 || Core.DragDrop.DraggableItem2D.InputLocked ||
                Core.CameraTools.CameraController2D.IsDraggingItem || !mainCamera || !stainCollider) return;
            var screenPos=new Vector3(screenPoint.x,screenPoint.y,
                Mathf.Abs(mainCamera.transform.position.z-transform.position.z));
            if (!stainCollider.OverlapPoint(mainCamera.ScreenToWorldPoint(screenPos))) return;
            if (Time.time >= nextPuff)
            {
                Core.VFX.JuiceEffects.Puff(transform.position);
                nextPuff=Time.time+.27f;
            }

            CleanProgress = Mathf.Clamp01(CleanProgress + cleanAmountPerSecond * seconds);
            Color c = baseColor;
            c.a = baseColor.a * (1f - CleanProgress);
            spriteRenderer.color = c;
            if(shadow)
            {
                var tint=shadowTint;
                tint.a *= 1-CleanProgress;
                shadow.color=tint;
            }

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
