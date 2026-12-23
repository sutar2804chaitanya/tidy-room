using System.Collections;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Animated cartoon pointer hand that guides players from an item to its target zone
    /// during onboarding or when a Hint is triggered.
    /// </summary>
    public class TutorialHandPointer : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private Coroutine activeRoutine;

        private void Awake()
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            spriteRenderer.sprite = Resources.Load<Sprite>("Tidy/TutorialHand");
            spriteRenderer.color = new Color(1f, 1f, 1f, 0.92f);
            spriteRenderer.sortingOrder = 50;
            gameObject.SetActive(false);
        }

        public void ShowGlide(Vector3 fromPos, Vector3 toPos, int loops = 2)
        {
            gameObject.SetActive(true);
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            spriteRenderer.flipX = Mathf.Max(fromPos.x,toPos.x)>2.1f;
            activeRoutine = StartCoroutine(GlideRoutine(fromPos, toPos, loops));
        }

        public void Hide()
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            gameObject.SetActive(false);
        }

        private IEnumerator GlideRoutine(Vector3 fromPos, Vector3 toPos, int loops)
        {
            // Keep the fingertip on the object, leaving the object visible under it.
            var offset = new Vector3(spriteRenderer.flipX ? -.27f : .27f, -.28f, -.5f);
            for (int i = 0; i < loops; i++)
            {
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * 1.15f;
                    float eased = Mathf.SmoothStep(0f, 1f, t);
                    transform.position = Vector3.Lerp(fromPos, toPos, eased) + offset;
                    yield return null;
                }
                yield return new WaitForSeconds(0.25f);
            }
            gameObject.SetActive(false);
        }
    }
}
