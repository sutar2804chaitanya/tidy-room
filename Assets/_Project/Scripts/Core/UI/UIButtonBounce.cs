using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Core.UI
{
    /// <summary>
    /// Adds tactile casual-game bounce feedback when pressing any UI Button.
    /// </summary>
    public class UIButtonBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressedScale = 0.92f;
        [SerializeField] private float speed = 16f;

        private Vector3 baseScale = Vector3.one;
        private Coroutine anim;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (TryGetComponent<UnityEngine.UI.Selectable>(out var control) && !control.IsInteractable()) return;
            Core.Audio.AudioManager.Instance?.Tap();
            AnimateTo(baseScale * pressedScale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            AnimateTo(baseScale);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            AnimateTo(baseScale);
        }

        private void OnDisable()
        {
            anim=null;
            transform.localScale=baseScale;
        }

        private void AnimateTo(Vector3 target)
        {
            if (!gameObject.activeInHierarchy) return;
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(ScaleRoutine(target));
        }

        private IEnumerator ScaleRoutine(Vector3 target)
        {
            while (Vector3.Distance(transform.localScale, target) > 0.005f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * speed);
                yield return null;
            }
            transform.localScale = target;
        }
    }
}
