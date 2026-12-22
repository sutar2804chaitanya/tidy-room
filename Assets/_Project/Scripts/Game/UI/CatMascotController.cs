using System.Collections;
using TMPro;
using UnityEngine;

namespace TidyRoom.UI
{
    /// <summary>
    /// Cute animated cat mascot badge that reacts to player placements,
    /// rejects, dustbin emptying, and level wins.
    /// </summary>
    public class CatMascotController : MonoBehaviour
    {
        public static CatMascotController Instance { get; private set; }

        [SerializeField] private RectTransform mascotRoot;
        [SerializeField] private TMP_Text speechText;

        private Coroutine bounceRoutine;

        private void Awake()
        {
            Instance = this;
        }

        public void React(string message)
        {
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
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
                mascotRoot.localScale = baseScale * s;
                yield return null;
            }
            mascotRoot.localScale = baseScale;
        }
    }
}
