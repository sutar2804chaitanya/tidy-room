using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Simple Before / After reveal controller.
    /// Adjust revealValue (0 = messy room, 1 = clean room) to crossfade or slide the view.
    /// </summary>
    public class BeforeAfterController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer messyRenderer;
        [SerializeField] private SpriteRenderer cleanRenderer;
        [Range(0f, 1f)]
        [SerializeField] private float revealValue = 0f;

        public float RevealValue => revealValue;

        public void SetRenderers(SpriteRenderer messy, SpriteRenderer clean)
        {
            messyRenderer = messy;
            cleanRenderer = clean;
            ApplyReveal();
        }

        public void SetReveal(float value)
        {
            revealValue = Mathf.Clamp01(value);
            ApplyReveal();
        }

        private void ApplyReveal()
        {
            if (cleanRenderer != null)
            {
                Color c = cleanRenderer.color;
                c.a = revealValue;
                cleanRenderer.color = c;
            }

            if (messyRenderer != null)
            {
                Color c = messyRenderer.color;
                c.a = 1f - revealValue;
                messyRenderer.color = c;
            }
        }
    }
}
