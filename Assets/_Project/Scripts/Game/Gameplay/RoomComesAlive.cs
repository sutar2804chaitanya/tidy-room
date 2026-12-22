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
        Coroutine twinkling;
        SpriteRenderer pet, petShadow, sun;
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
            // Leave room for the easel stool in the art studio.
            if (roomNumber==10) landing.x=.64f;
            view=Camera.main;
            decor=furniture;
            items=placed;
            zones=targets;
            enabled=false;
        }

        public IEnumerator WarmUp(BeforeAfterController room)
        {
            sun=new GameObject("Afternoon sunlight").AddComponent<SpriteRenderer>();
            sun.transform.position=new Vector3(-1.26f,1.92f,-.5f);
            sun.transform.localScale=new Vector3(10,11,1);
            sun.sprite=RoomSprites.Halo;
            sun.sortingOrder=23;
            sun.color=Color.clear;
            if (!ProgressionManager.Instance || ProgressionManager.Instance.Data.petEnabled)
            {
                pet=new GameObject("Pip").AddComponent<SpriteRenderer>();
                pet.sortingOrder=34;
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
            sun.color=new Color(1,.76f,.28f,.17f*t);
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

        Vector2 World(Vector2 screen) => view.ScreenToWorldPoint(new Vector3(screen.x,screen.y,-view.transform.position.z));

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
            selected?.Place(point+grab);
        }

        public void Release(Vector2 screen)
        {
            if (!tracking) return;
            Move(screen);
            if (moved && selected!=null)
            {
                decor.Save(selected);
                Rearranged=true;
                HapticManager.LightImpact();
                JuiceEffects.SpawnSparkles(selected.Root.position,RoomArt.Gold);
                AudioManager.Instance?.Tap();
            }
            else if (!moved) Tap(origin);
            tracking=false;
            selected=null;
        }

        void CancelTouch()
        {
            if (tracking && selected!=null) selected.Place(saved);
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
            float distance=.48f*.48f;
            foreach (var item in items)
            {
                if (!item.gameObject.activeSelf || !item.IsPlaced) continue;
                float d=(p-(Vector2)item.transform.position).sqrMagnitude;
                if (d<distance) { hit=item.transform; distance=d; }
            }
            if (!hit && selected!=null) hit=selected.Root;
            if (!hit)
            {
                foreach (var zone in zones)
                {
                    if (!zone.IsWithinSnapRadius(p)) continue;
                    zone.PulseOpenClose();
                    zone.HintGlow();
                    break;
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
