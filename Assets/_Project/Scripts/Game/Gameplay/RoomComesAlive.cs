using System.Collections;
using System.Collections.Generic;
using Core.Audio;
using Core.DragDrop;
using Core.Services;
using Core.VFX;
using TidyRoom.UI;
using UnityEngine;
using Pose = TidyRoom.UI.Pose;

namespace TidyRoom.Gameplay
{
    /// <summary>Post-win interactions never touch puzzle slots, score or rewards.</summary>
    public sealed class RoomComesAlive : MonoBehaviour
    {
        Camera view;
        RoomDecorDisplay decor;
        List<DraggableItem2D> items;
        List<DropZone2D> zones;
        readonly Dictionary<Transform,(Quaternion rotation,Vector3 scale)> reacting =
            new Dictionary<Transform,(Quaternion rotation,Vector3 scale)>(4);
        Coroutine twinkling, previewMotion;
        Transform bubble;
        SpriteRenderer preview;
        int previewIndex;
        SpriteRenderer pet, petShadow, sun;
        Vector3 glowOrigin;
        Color warmth;
        Vector3 landing = new Vector3(.03f,-2.75f,-.8f);
        bool jumping, tracking, moved;
        int finger;
        Vector2 origin, grab, saved;
        RoomDecorDisplay.Piece selected;
        public bool Exploring { get; private set; }
        public bool Rearranged { get; private set; }
        public int Reactions { get; private set; }
        public bool PetArrived => pet && !jumping;

        public void Initialize(RoomDecorDisplay furniture, List<DraggableItem2D> placed, List<DropZone2D> targets, int roomNumber)
        {
            // Rest between the side pieces so Pip never covers the lamp.
            var data=GetComponent<LevelManager>().currentLevel;
            glowOrigin=new Vector3(data ? -data.posterAnchor.x : 0,1.92f,-.5f);
            warmth=data && data.chapterName=="Creative" ? new Color(1,.64f,.42f) :
                data && data.levelTitle.Contains("Garden") ? new Color(.82f,1,.53f) : new Color(1,.76f,.28f);
            view=Camera.main;
            decor=furniture;
            items=placed;
            zones=targets;
            enabled=false;
        }

        public IEnumerator WarmUp(BeforeAfterController room)
        {
            sun=new GameObject("Afternoon sunlight").AddComponent<SpriteRenderer>();
            sun.transform.position=glowOrigin;
            sun.transform.localScale=new Vector3(10,11,1);
            sun.sprite=RoomSprites.Halo;
            sun.sortingOrder=RoomOrder.Light;
            sun.color=Color.clear;
            if (!ProgressionManager.Instance || ProgressionManager.Instance.Data.petEnabled)
            {
                pet=new GameObject("Pip").AddComponent<SpriteRenderer>();
                pet.sortingOrder=RoomOrder.Pet;
                petShadow=RoomSprites.Shadow(transform,1,.3f,0,32);
                StartCoroutine(Jump(true));
            }
            for(float t=0;t<1;t+=Time.unscaledDeltaTime*.84f)
            {
                Light(room,Mathf.SmoothStep(0,1,Mathf.Min(1,t*1.3f)));
                yield return null;
            }
            Light(room,1);
            while(jumping) yield return null;
        }

        void Light(BeforeAfterController room,float t)
        {
            room.SetReveal(t);
            if (decor)
            {
                decor.Reveal(Mathf.InverseLerp(.15f,.68f,t));
                decor.SetWarmth(t);
            }
            sun.transform.position=Vector3.Lerp(glowOrigin, new Vector3(glowOrigin.x*.48f,1.44f,-.5f),t);
            warmth.a=.17f*t;
            sun.color=warmth;
        }

        IEnumerator Jump(bool entrance)
        {
            jumping=true;
            Vector3 from=entrance ? landing+Vector3.left*4.1f : landing;
            pet.transform.position=from;
            pet.sprite=RoomSprites.Get(Pose.Crouch);
            petShadow.transform.position=from;
            yield return new WaitForSecondsRealtime(entrance?.22f:.09f);
            pet.sprite=RoomSprites.Get(Pose.Jump);
            AudioManager.Instance?.Chirp();
            for (float t=0;t<1;t+=Time.unscaledDeltaTime*(entrance ? 1.78f : 2.4f))
            {
                float height=4*t*(1-t);
                Vector3 basePoint=Vector3.Lerp(from,landing,t);
                pet.transform.position=basePoint+Vector3.up*height*(entrance?1.7f:1.07f);
                pet.transform.rotation=Quaternion.Euler(0,0,(entrance ? -13 : 8)*(1-2*t)*height);
                petShadow.transform.position=basePoint;
                petShadow.transform.localScale=new Vector3(1.36f,.35f,1)*(1-.36f*height);
                petShadow.color=new Color(.22f,.1f,.05f,.47f-.29f*height);
                yield return null;
            }
            pet.transform.position=landing;
            pet.transform.rotation=Quaternion.identity;
            petShadow.transform.position=landing;
            petShadow.transform.localScale=new Vector3(1.4f,.38f,1);
            pet.sprite=RoomSprites.Get(Pose.Crouch);
            JuiceEffects.Puff(landing);
            yield return new WaitForSecondsRealtime(.08f);
            pet.sprite=RoomSprites.Get(Pose.Wave);
            JuiceEffects.SpawnSparkles(landing+Vector3.up*.62f,RoomArt.Gold);
            yield return new WaitForSecondsRealtime(.24f);
            pet.sprite=RoomSprites.Get(Pose.Sit);
            jumping=false;
        }

        public void SetExploring(bool active)
        {
            if (!active)
            {
                // A photo taken immediately after tapping must capture the
                // saved arrangement, even during a jump or a wobble.
                CancelTouch();
                StopAllCoroutines();
                foreach (var entry in reacting)
                {
                    entry.Key.localRotation=entry.Value.rotation;
                    entry.Key.localScale=entry.Value.scale;
                }
                reacting.Clear();
                if (bubble) bubble.gameObject.SetActive(false);
                previewMotion=null;
                foreach (var zone in zones) zone.Finish();
                if (decor) decor.SetWarmth(1);
                twinkling=null;
                if (pet && jumping)
                {
                    pet.transform.SetPositionAndRotation(landing,Quaternion.identity);
                    pet.sprite=RoomSprites.Get(Pose.Sit);
                    petShadow.transform.position=landing;
                    petShadow.transform.localScale=new Vector3(1.4f,.38f,1);
                    petShadow.color=new Color(.22f,.1f,.05f,.47f);
                    jumping=false;
                }
            }
            else Rearranged=false;
            Exploring=enabled=active;
        }

        void Update()
        {
            if (!tracking)
            {
                if (Input.touchCount>0)
                {
                    var touch=Input.GetTouch(0);
                    if (touch.phase==TouchPhase.Began && Press(touch.position)) finger=touch.fingerId;
                }
                else if (Input.GetMouseButtonDown(0) && Press(Input.mousePosition)) finger=-1;
                return;
            }
            if (finger<0)
            {
                if (Input.GetMouseButtonUp(0)) Release(Input.mousePosition);
                else if (Input.GetMouseButton(0)) Move(Input.mousePosition);
                else CancelTouch();
                return;
            }
            for(int i=0;i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                if (t.fingerId!=finger) continue;
                if (t.phase==TouchPhase.Canceled) CancelTouch();
                else if (t.phase==TouchPhase.Ended) Release(t.position);
                else Move(t.position);
                return;
            }
            CancelTouch();
        }

        Vector2 World(Vector2 screen) => PlacementGeometry.Pointer(view,screen,0);

        public bool Press(Vector2 screen)
        {
            if (!Exploring || tracking) return false;
            origin=World(screen);
            if (Mathf.Abs(origin.x)>3.1f || Mathf.Abs(origin.y)>3.36f) return false;
            selected=decor ? decor.Hit(origin) : null;
            if (selected!=null)
            {
                saved=selected.Root.position;
                grab=saved-origin;
            }
            tracking=true;
            moved=false;
            return true;
        }

        public void Move(Vector2 screen)
        {
            if (!tracking) return;
            var point=World(screen);
            if (!moved && (point-origin).sqrMagnitude<.0144f) return;
            moved=true;
            if(selected!=null)
            {
                selected.Place(point+grab);
                selected.ShowValidity(decor.CanSave(selected));
            }
        }

        public void Release(Vector2 screen)
        {
            if (!tracking) return;
            Move(screen);
            if (moved && selected!=null)
            {
                selected.ShowValidity(true);
                if(decor.Save(selected))
                {
                    Rearranged=true;
                    HapticManager.LightImpact();
                    JuiceEffects.SpawnSparkles(selected.Root.position,RoomArt.Gold);
                    AudioManager.Instance?.Tap();
                }
                else selected.Restore(saved);
            }
            else if (!moved) Tap(origin);
            tracking=false;
            selected=null;
        }

        void OnApplicationFocus(bool focus) { if (!focus) CancelTouch(); }
        void OnApplicationPause(bool paused) { if (paused) CancelTouch(); }

        void CancelTouch()
        {
            if (tracking && selected!=null) selected.Restore(saved);
            selected=null;
            tracking=false;
        }

        void Tap(Vector2 p)
        {
            if (pet && !jumping && ((Vector2)(landing+Vector3.up*.5f)-p).sqrMagnitude<.36f)
            {
                Reactions++;
                StartCoroutine(Jump(false));
                return;
            }
            Transform hit=null;
            int highest=int.MinValue;
            foreach (var item in items)
            {
                if (!item.gameObject.activeSelf || !item.IsPlaced) continue;
                var sr=item.GetComponent<SpriteRenderer>();
                var visible=PlacementGeometry.Visible(sr);
                var bounds=visible;
                bounds.size=Vector2.Max(bounds.size,Vector2.one*.45f);
                bounds.center=visible.center;
                if (bounds.Contains(p) && sr.sortingOrder>highest) { hit=item.transform; highest=sr.sortingOrder; }
            }
            if (!hit && selected!=null) hit=selected.Root;
            if (!hit)
            {
                DropZone2D nearest=null;
                float best=float.PositiveInfinity;
                foreach (var zone in zones)
                {
                    float d=(p-(Vector2)zone.transform.position).sqrMagnitude;
                    if (d>=best || !zone.IsWithinSnapRadius(p)) continue;
                    best=d;
                    nearest=zone;
                }
                if (nearest)
                {
                    nearest.PulseOpenClose();
                    nearest.HintGlow();
                    InspectContainer(nearest);
                }
            }
            else if (!reacting.ContainsKey(hit)) StartCoroutine(Nudge(hit));
            if (selected!=null && (selected.Id=="fairy_lights" || selected.Id=="reading_lamp"))
            {
                if (twinkling!=null) StopCoroutine(twinkling);
                twinkling=StartCoroutine(Twinkle());
            }
            Reactions++;
            JuiceEffects.SpawnSparkles(p,RoomArt.Gold);
            AudioManager.Instance?.Tap();
        }

        // Reuse one little display bubble across drawers, toy boxes and
        // wardrobes. The stored puzzle pieces stay exactly where they were.
        void InspectContainer(DropZone2D zone)
        {
            if (zone.StoredCount==0 || items.Count==0) return;
            for(int i=0;i<items.Count;i++)
            {
                int index=(previewIndex+i)%items.Count;
                var item=items[index];
                if (item.PlacedZone!=zone || !item.IsPlaced) continue;
                previewIndex=(index+1)%items.Count;
                if (!bubble)
                {
                    var rim=new GameObject("Stored item preview").AddComponent<SpriteRenderer>();
                    rim.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
                    bubble=rim.transform;
                    bubble.SetParent(transform,false);
                    rim.sprite=RoomArt.Icon("dot");
                    rim.color=RoomArt.Ink;
                    rim.sortingOrder=40;
                    var face=new GameObject("Paper").AddComponent<SpriteRenderer>();
                    face.gameObject.layer=rim.gameObject.layer;
                    face.transform.SetParent(bubble,false);
                    face.sprite=rim.sprite;
                    face.transform.localScale=Vector3.one*.925f;
                    face.color=RoomArt.Cream;
                    face.sortingOrder=41;
                    preview=new GameObject("Contents").AddComponent<SpriteRenderer>();
                    preview.gameObject.layer=rim.gameObject.layer;
                    preview.transform.SetParent(bubble,false);
                    preview.sortingOrder=42;
                }
                if (previewMotion!=null) StopCoroutine(previewMotion);
                preview.sprite=item.FoldedSprite ? item.FoldedSprite : item.OriginalArt;
                Vector2 size=preview.sprite.bounds.size;
                preview.transform.localScale=Vector3.one*(.77f/Mathf.Max(size.x,size.y));
                bubble.gameObject.SetActive(true);
                previewMotion=StartCoroutine(Peek(zone.transform.position));
                return;
            }
        }

        IEnumerator Peek(Vector3 position)
        {
            position.x=Mathf.Clamp(position.x,-2.45f,2.45f);
            position.y=Mathf.Min(position.y,1.82f);
            for(float t=0;t<1;t+=Time.unscaledDeltaTime*.83f)
            {
                float bounce=Mathf.Sin(t*Mathf.PI);
                float scale=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*5.5f);
                bubble.position=position+Vector3.up*(.14f+.46f*bounce);
                bubble.localScale=Vector3.one*(.04f+scale*(.96f+.08f*bounce));
                bubble.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*Mathf.PI*4)*7*bounce);
                yield return null;
            }
            bubble.gameObject.SetActive(false);
            previewMotion=null;
        }

        IEnumerator Twinkle()
        {
            for (float t=0;t<1;t+=Time.unscaledDeltaTime*1.3f)
            {
                decor.SetWarmth(.5f+.5f*Mathf.Cos(t*4*Mathf.PI));
                yield return null;
            }
            decor.SetWarmth(1);
            twinkling=null;
        }

        IEnumerator Nudge(Transform target)
        {
            var rotation=target.localRotation;
            var scale=target.localScale;
            reacting.Add(target,(rotation,scale));
            for(float t=0;t<1;t+=Time.unscaledDeltaTime*1.93f)
            {
                float wobble=Mathf.Sin(4*Mathf.PI*t)*(1-t);
                target.localRotation=rotation*Quaternion.Euler(0,0,13*wobble);
                target.localScale=scale*(1+.13f*Mathf.Sin(Mathf.PI*t));
                yield return null;
            }
            target.localScale=scale;
            target.localRotation=rotation;
            reacting.Remove(target);
        }
    }
}
