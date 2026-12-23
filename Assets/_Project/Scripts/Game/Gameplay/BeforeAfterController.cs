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

        [System.Serializable] class Band
        {
            public int room;
            public float left,right,topLeft,topRight,height,opacity;
        }
        [System.Serializable] class Bands {public Band[] strips;}
        SpriteRenderer foreground;
        Sprite frontArt;
        float frontOpacity;

        // Copy just the painted lip in front of the props. Author in the same
        // central 550 px reference square as the support audit. No texture copies.
        public void BindForeground(int room)
        {
            if(!singlePainting || !cleanRenderer.sprite) return;
            var asset=Resources.Load<TextAsset>("Tidy/ForegroundBands");
            if(!asset) return;
            foreach(var strip in JsonUtility.FromJson<Bands>(asset.text).strips)
            {
                if(strip.room!=room) continue;
                var source=cleanRenderer.sprite;
                if(source.packed) return;
                float ppu=source.rect.width/PaintWidth;
                float scale=6.2f/550f*ppu;
                Vector2 Corner(float x,float y)=>source.rect.center+new Vector2(x-275,275-y)*scale;
                var left=Corner(strip.left,strip.topLeft);
                var right=Corner(strip.right,strip.topRight);
                float depth=strip.height*scale;
                var crop=Rect.MinMaxRect(left.x,Mathf.Min(left.y,right.y)-depth,right.x,Mathf.Max(left.y,right.y));
                if(!source.rect.Contains(crop.min) || !source.rect.Contains(crop.max)) return;
                frontArt=Sprite.Create(source.texture,crop,Vector2.one*.5f,ppu,0,SpriteMeshType.FullRect);
                var a=left-crop.min;
                var b=right-crop.min;
                frontArt.OverrideGeometry(new[]{a,b,b-Vector2.up*depth,a-Vector2.up*depth},new ushort[]{0,1,2,0,2,3});
                foreground=new GameObject("Painted support lip").AddComponent<SpriteRenderer>();
                foreground.transform.position=(crop.center-source.rect.center)/ppu;
                foreground.sprite=frontArt;
                foreground.sortingOrder=Core.DragDrop.RoomOrder.Tray-1;
                frontOpacity=strip.opacity;
                return;
            }
        }

        const float PaintWidth=6.5f;

        void FitPainting()
        {
            var size = messyRenderer.sprite.bounds.size;
            // The room is authored to the usable width. Extend spare ceiling and
            // floor into the HUD bands instead of cutting furniture off the sides.
            float baseScale = PaintWidth / size.x;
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
            if(foreground) foreground.color=messyRenderer.color*new Color(1,1,1,frontOpacity);
        }

        void OnDestroy()
        {
            if (layout) layout.LayoutChanged -= FitPainting;
            if (edgeMaterial) Destroy(edgeMaterial);
            if(foreground) Destroy(foreground.gameObject);
            if(frontArt) Destroy(frontArt);
        }
    }
}
