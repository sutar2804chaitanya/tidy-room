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
            spriteRenderer.sprite = TidyRoom.UI.RoomSprites.Get(TidyRoom.UI.Sticker.Clue);
            spriteRenderer.color = new Color(1f, 1f, 1f, 0.92f);
            spriteRenderer.sortingOrder = 50;
            transform.localScale = new Vector3(.62f, .62f, 1f);
            gameObject.SetActive(false);
        }

        public void ShowGlide(Vector3 fromPos, Vector3 toPos, int loops = 2)
        {
            gameObject.SetActive(true);
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = StartCoroutine(GlideRoutine(fromPos, toPos, loops));
        }

        public void Hide()
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            gameObject.SetActive(false);
        }

        private IEnumerator GlideRoutine(Vector3 fromPos, Vector3 toPos, int loops)
        {
            for (int i = 0; i < loops; i++)
            {
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * 1.15f;
                    float eased = Mathf.SmoothStep(0f, 1f, t);
                    transform.position = Vector3.Lerp(fromPos, toPos, eased) + new Vector3(0f, 0f, -0.5f);
                    yield return null;
                }
                yield return new WaitForSeconds(0.25f);
            }
            gameObject.SetActive(false);
        }
    }
}
