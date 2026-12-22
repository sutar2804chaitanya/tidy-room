using Core.CameraTools;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    public class BeforeAfterController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer messyRenderer;
        [SerializeField] private SpriteRenderer cleanRenderer;
        [Range(0f,1f), SerializeField] private float revealValue;
        private CameraController2D layout;
        private Material edgeMaterial;
        private Color startTint, endTint;
        private bool singlePainting;
        static readonly int Extent = Shader.PropertyToID("_Extent");

        public float RevealValue => revealValue;
        public void SetRenderers(SpriteRenderer messy, SpriteRenderer clean)
        {
            messyRenderer = messy;
            cleanRenderer = clean;
            startTint = messy.color;
            endTint = clean.color;
            singlePainting = messy.sprite == clean.sprite;
            var shader = Resources.Load<Shader>("Tidy/RoomEdges");
            if (shader && shader.isSupported)
            {
                edgeMaterial = new Material(shader);
                messy.sharedMaterial = clean.sharedMaterial = edgeMaterial;
            }
            layout = Camera.main.GetComponent<CameraController2D>();
            if (layout)
            {
                layout.LayoutChanged += FitPainting;
                FitPainting();
            }
            SetReveal(0);
        }

        void FitPainting()
        {
            var size = messyRenderer.sprite.bounds.size;
            // The room is authored to the usable width. Extend spare ceiling and
            // floor into the HUD bands instead of cutting furniture off the sides.
            float baseScale = 6.5f / size.x;
            float x = Mathf.Max(baseScale, (layout.Coverage.x + .04f) / size.x);
            float y = Mathf.Max(baseScale, (layout.Coverage.y + .04f) / size.y);
            messyRenderer.transform.localScale = new Vector3(x,y,1);
            var cleanSize=cleanRenderer.sprite.bounds.size;
            cleanRenderer.transform.localScale=new Vector3(x*size.x/cleanSize.x,y*size.y/cleanSize.y,1);
            if (edgeMaterial) edgeMaterial.SetVector(Extent, new Vector4(x / baseScale, y / baseScale, 0, 0));
        }

        public void SetReveal(float value)
        {
            revealValue = Mathf.Clamp01(value);
            if (!cleanRenderer || !messyRenderer) return;
            // Avoid a second full-screen draw when the two states share art.
            messyRenderer.enabled = singlePainting || revealValue < 1;
            cleanRenderer.enabled = !singlePainting && revealValue > 0;
            if (singlePainting)
                messyRenderer.color = Color.Lerp(startTint, endTint, revealValue);
            else
                cleanRenderer.color = new Color(endTint.r, endTint.g, endTint.b, revealValue);
        }

        void OnDestroy()
        {
            if (layout) layout.LayoutChanged -= FitPainting;
            if (edgeMaterial) Destroy(edgeMaterial);
        }
    }
}
