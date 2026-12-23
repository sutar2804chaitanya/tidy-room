using System.Collections;
using TMPro;
using UnityEngine;

namespace TidyRoom.UI
{
    /// <summary>
    /// Animated kitten badge that reacts to player placements,
    /// rejects, dustbin emptying, and level wins.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class CatMascotController : MonoBehaviour
    {
        public static CatMascotController Instance { get; private set; }

        [SerializeField] private RectTransform mascotRoot;
        [SerializeField] private TMP_Text speechText;

        [SerializeField] private UnityEngine.UI.RawImage portrait;
        private Coroutine bounceRoutine;

        public void Expression(int index)
        {
            if (portrait) portrait.uvRect = new Rect(index % 2 * .5f, index < 2 ? .5f : 0, .5f, .5f);
        }

        private void Awake()
        {
            Instance = this;
            if(portrait) portrait.texture=Resources.Load<Texture2D>("Tidy/Sprig");
        }

        public void React(string message, int expression = 1)
        {
            Expression(expression);
            if (speechText != null) speechText.text = message;
            if (mascotRoot == null || !gameObject.activeInHierarchy) return;
            if (bounceRoutine != null) StopCoroutine(bounceRoutine);
            bounceRoutine = StartCoroutine(BounceRoutine());
        }

        private IEnumerator BounceRoutine()
        {
            Vector3 baseScale = Vector3.one;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime * 5f;
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.09f;
                mascotRoot.localScale = baseScale * s;
                yield return null;
            }
            mascotRoot.localScale = baseScale;
        }
    }
}
