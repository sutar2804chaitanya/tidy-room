using UnityEngine;
using UnityEngine.UI;
using Core.Audio;
using TidyRoom.Gameplay;
using static TidyRoom.UI.RoomArt;

namespace TidyRoom.UI
{
    // One clock drives the small UI layers. No video, runtime slicing of pixels,
    // per-frame instantiation or physics simulation.
    public sealed class LiveHome : MonoBehaviour
    {
        readonly Image[] motes=new Image[8];
        readonly Sprite[] cuts=new Sprite[13];
        int count;
        Image body,shade,light,leaf,books,sky,tail,curtainA,curtainB,ray,cloud,cloud2;
        RectTransform play,pet;
        Sprite sit,blink,stretch;
        AudioClip birds,purr;
        float time,flight=-1,hop=-1,rustle=-1,wobble=-1,nextBird=2,nextPlay=10,playing=-1;
        bool lit=true;
        public float FlightTime=>flight;
        public bool LampOn=>lit;
        public bool Restored {get;private set;}
        public int TouchCount {get;private set;}
        public int PlayCount {get;private set;}
        public bool Returning {get;private set;}

        Sprite Cut(Texture2D tex,int x,int y,int w,int h)
        {
            float sx=tex.width/1254f,sy=tex.height/1254f;
            var sprite=Sprite.Create(tex,new Rect(x*sx,(1254-y-h)*sy,w*sx,h*sy),
                Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            cuts[count++]=sprite;
            return sprite;
        }
        void OnDestroy(){for(int i=0;i<count;i++) if(cuts[i]) Destroy(cuts[i]);}

        public void Build(RectTransform button,bool returning)
        {
            play=button;
            Returning=returning;
            flight=returning?0:-1;
            var kit=Resources.Load<Texture2D>("Tidy/HomeKit");
            var cat=Resources.Load<Texture2D>("Tidy/HomePet");
            birds=Resources.Load<AudioClip>("Tidy/Birdsong");
            purr=Resources.Load<AudioClip>("Tidy/Purr");
            Image Draw(string name,Sprite sprite,float x,float y,float w,float h)
            {
                var im=Art(transform,sprite,x,y,w,h);
                im.name=name;
                return im;
            }
            void Tap(Image im,UnityEngine.Events.UnityAction act)
            {
                im.raycastTarget=true;
                var b=im.gameObject.AddComponent<Button>();
                b.targetGraphic=im;
                b.transition=Selectable.Transition.None;
                b.onClick.AddListener(()=>{TouchCount++;act();});
            }
            void Ground(float x,float y,float w,float h)
            {
                var s=Draw("Contact",RoomSprites.Halo,x,y,w,h);
                s.preserveAspect=false;
                s.color=new Color(.28f,.13f,.055f,.34f);
            }
            var wall=new GameObject("Sunroom",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            wall.transform.SetParent(transform,false);
            // Keep the skirting board behind the furniture feet across portrait ratios.
            var backdrop=wall.rectTransform;
            backdrop.anchorMin=Vector2.zero;
            backdrop.anchorMax=Vector2.one;
            backdrop.offsetMin=new Vector2(-360,-285);
            backdrop.offsetMax=new Vector2(360,903);
            wall.texture=Resources.Load<Texture2D>("Tidy/HomeWall");
            wall.raycastTarget=false;
            var oak=new Color32(152,87,57,255);
            var sill=new Color32(255,223,158,255);
            Pic(transform,"round",-105,210,600,466,oak).name="Window";
            Pic(transform,"round",-105,210,584,451,sill);
            sky=Pic(transform,"round",-105,210,550,424,new Color32(139,214,233,255));
            sky.gameObject.AddComponent<RectMask2D>();
            var puff=Cut(kit,419,86,400,250);
            cloud=Art(sky.transform,puff,0,79,210,112);
            cloud2=Art(sky.transform,puff,0,-25,139,81);
            for(int i=0;i<7;i++)
                Pic(sky.transform,"dot",-275+i*93,-220+38*Mathf.Sin(i*4),235,214,
                    i%2==0?new Color32(132,189,131,255):new Color32(183,212,132,255));
            Pic(transform,"round",-105,210,19,428,sill);
            Pic(transform,"round",-105,207,552,17,sill);
            Pic(transform,"round",-105,-15,644,35,oak);
            Pic(transform,"round",-105,-6,648,28,sill);
            Pic(transform,"round",-105,447,744,18,oak);
            var curtain=Cut(kit,63,8,280,405);
            curtainA=Draw("West curtain",curtain,-389,205,251,494);
            curtainB=Draw("East curtain",curtain,179,205,251,494);
            curtainB.transform.localScale=new Vector3(-1,1,1);
            foreach(var c in new[]{curtainA,curtainB})
            {
                c.rectTransform.pivot=new Vector2(.5f,1);
                c.rectTransform.anchoredPosition+=Vector2.up*247;
            }
            ray=Draw("Afternoon light",RoomSprites.Halo,-110,62,990,1500);
            ray.preserveAspect=false;
            Ground(-302,-158,560,125);
            Draw("Reading chair",Cut(kit,7,442,403,394),-305,1,380,370);
            Ground(303,-151,495,99);
            Draw("Book cabinet",Cut(kit,420,509,415,299),299,-7,405,296);
            light=Draw("Lamp glow",RoomSprites.Halo,390,309,521,521);
            light.color=new Color(1,.93f,.48f,.65f);
            var lamp=Draw("HomeLamp",Cut(kit,889,432,324,403),389,238,178,223);
            Tap(lamp,()=>{
                lit=!lit; light.enabled=lit;
                lamp.color=lit?Color.white:new Color(.74f,.72f,.76f);
                AudioManager.Instance?.Tap();
            });
            Ground(-95,-2,170,25);
            leaf=Draw("HomePlant",Cut(kit,844,17,401,393),-95,84,188,188);
            leaf.rectTransform.pivot=new Vector2(.5f,0);
            leaf.rectTransform.anchoredPosition= new Vector2(-95,-4);
            Tap(leaf,()=>{rustle=0;AudioManager.Instance?.Clean();});
            Draw("Woven rug",Cut(kit,403,925,426,280),0,-209,537,225).preserveAspect=false;
            Ground(390,-255,302,82);
            Draw("Foreground basket",Cut(kit,843,860,402,370),402,-156,250,226);
            books=Draw("HomeBooks",Cut(kit,14,905,371,313),192,196,156,132);
            Tap(books,()=>{wobble=0;AudioManager.Instance?.Tap();});
            pet=new GameObject("Window cat",typeof(RectTransform)).GetComponent<RectTransform>();
            pet.SetParent(transform,false);
            Place(pet,0,-215,240,240);
            var under=Art(pet,RoomSprites.Halo,0,4,290,58);
            under.preserveAspect=false; under.color=new Color(.26f,.11f,.06f,.42f);
            sit=Cut(cat,86,30,459,563);
            blink=Cut(cat,709,30,459,563);
            stretch=Cut(cat,664,719,542,495);
            tail=Art(pet,Cut(cat,192,780,292,366),38,13,101,128);
            tail.rectTransform.pivot=new Vector2(.18f,.1f);
            body=Art(pet,sit,0,0,233,251);
            body.name="HomePet";
            body.rectTransform.pivot=new Vector2(.5f,0);
            Tap(body,()=>{hop=0;playing=-1;AudioManager.Instance?.PlaySFX(purr,.84f);});
            for(int i=0;i<motes.Length;i++)
                motes[i]=Pic(transform,i%3==0?"star":"dot",0,0,i%3==0?14:7,i%3==0?14:7,Color.white);
            shade=Pic(transform,"dot",0,0,1080,1920,Color.clear);
            shade.sprite=null;
            UpdateRoom(0);
        }

        static float Step(float phase,float dt,float life) => phase<0 || phase+dt>life ? -1 : phase+dt;
        void Update() => UpdateRoom(Mathf.Min(Time.unscaledDeltaTime,.08f));
        void UpdateRoom(float dt)
        {
            if(!body) return;
            time+=dt;
            float t=time;
            float wave=Mathf.Sin(t*.86f);
            curtainA.transform.localRotation=Quaternion.Euler(0,0,1.5f*wave);
            curtainB.transform.localRotation=Quaternion.Euler(0,0,-1.35f*Mathf.Sin(t*.86f+.63f));
            cloud.rectTransform.anchoredPosition=new Vector2(Mathf.Repeat(224+t*12,780)-390,77);
            cloud2.rectTransform.anchoredPosition=new Vector2(Mathf.Repeat(500+t*8,730)-365,-22);
            ray.transform.localRotation=Quaternion.Euler(0,0,24+6*Mathf.Sin(.34f*t));
            ray.color=new Color(1,.96f,.66f,.21f+.06f*wave);
            for(int i=0;i<motes.Length;i++)
            {
                float u=Mathf.Repeat(t*.108f+i*.38197f,1);
                motes[i].rectTransform.anchoredPosition=new Vector2(-372+(i*137)%789+26*Mathf.Sin(i+t),-155+u*576);
                motes[i].color=new Color(1,.99f,.77f,.86f*Mathf.Sin(u*Mathf.PI));
            }
            if(t>=nextBird)
            {
                nextBird=t+9+3*Mathf.Cos(t*.43f);
                var mixer=AudioManager.Instance;
                if(mixer && mixer.MusicEnabled) mixer.PlaySFX(birds,.32f);
            }
            if(t>=nextPlay)
            {
                nextPlay=t+11.5f+3.4f*Mathf.Sin(t*.4f);
                if(hop<0){playing=0;PlayCount++;}
                else nextPlay=t+.65f;
            }
            var pm=ProgressionManager.Instance;
            bool show=!pm || pm.Data.petEnabled;
            if(pet.gameObject.activeSelf!=show) pet.gameObject.SetActive(show);
            playing=Step(playing,dt,1.95f);
            hop=Step(hop,dt,.62f);
            rustle=Step(rustle,dt,.75f);
            wobble=Step(wobble,dt,.65f);
            bool reaching=playing>.25f && playing<1.63f;
            body.sprite=reaching?stretch:Mathf.Repeat(t,3.65f)>3.49f?blink:sit;
            tail.enabled=!reaching;
            tail.transform.localRotation=Quaternion.Euler(0,0,-13+21*Mathf.Sin(t*2.1f));
            float lift=hop<0?0:124*Mathf.Sin(Mathf.PI*hop/.62f);
            float lean=playing<0?0:Mathf.Sin(playing/1.95f*Mathf.PI);
            body.rectTransform.anchoredPosition=new Vector2(31*lean,lift);
            tail.rectTransform.anchoredPosition=new Vector2(38+31*lean,13+lift);
            body.transform.localScale=new Vector3(1+.05f*lean,1+.018f*Mathf.Sin(2.6f*t)-.09f*lean,1);
            leaf.transform.localRotation=Quaternion.Euler(0,0,2*wave+(rustle<0?0:15*Mathf.Sin(24*rustle)*(1-rustle/.75f)));
            books.transform.localRotation=Quaternion.Euler(0,0,wobble<0?0:13*Mathf.Sin(22*wobble)*(1-wobble/.65f));
            play.localScale=Vector3.one*(1+.016f*Mathf.Sin(2.65f*t));
            if(flight>=0)
            {
                flight+=dt;
                float u=Mathf.SmoothStep(0,1,(flight-.28f)/.93f);
                books.rectTransform.anchoredPosition=Vector2.Lerp(new Vector2(-269,-192),new Vector2(192,196),u)+Vector2.up*(165*Mathf.Sin(Mathf.PI*u));
                books.transform.localRotation=Quaternion.Euler(0,0,-18*Mathf.Sin(Mathf.PI*u));
                shade.color=new Color(.22f,.12f,.23f,.21f*(1-Mathf.SmoothStep(0,1,(flight-1.21f)/.71f)));
                if(flight>=1.92f){Restored=true;flight=-1;}
            }
        }
    }
}
