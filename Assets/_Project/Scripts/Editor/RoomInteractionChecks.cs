using System;
using System.Linq;
using System.Reflection;
using Core.DragDrop;
using TidyRoom.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace TidyRoom.Editor
{
    public static partial class RoomFlowCheck
    {
        static System.Collections.IEnumerator gesture, firstVisit;

        // Replay from a second, entirely new profile with no shop fixtures.
        static System.Collections.IEnumerator CheckFirstVisit()
        {
            var progress=ProgressionManager.Instance;
            Require(progress.Data.equippedDecorIds.Count==0 && progress.Data.coins==115,"Fresh profile");
            Click("PlayButton");
            yield return null;
            Click("LevelBtn_1");
            Click("StartRoom");
            LevelManager manager;
            do
            {
                yield return null;
                manager=Object.FindAnyObjectByType<LevelManager>();
            } while(!manager || !manager.didStart);
            Require(manager.currentLevel.number==1 && !manager.timedModeEnabled,"Unexpected first room");
            var shirt=manager.NextRequired;
            Require(shirt.itemId=="shirt_blue" && shirt.FoldOnPlacement,"Expected a foldable shirt");
            var wardrobe=Object.FindObjectsByType<DropZone2D>().Single(z=>z.zoneId=="wardrobe");
            var rotation=shirt.transform.rotation;
            float clock=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=1f/30;
                bool prompted=false;
                float start=Time.time;
                while(Time.time-start<6.7f)
                {
                    prompted |= Quaternion.Angle(rotation,shirt.transform.rotation)>2f;
                    yield return null;
                }
                Require(prompted && Quaternion.Angle(rotation,shirt.transform.rotation)<.1f,"No idle wiggle or it failed to settle");
                Require(progress.Data.guideStep==1 && Object.FindAnyObjectByType<TutorialHandPointer>(),"Drag demonstration missing");
                CapturePortrait(1920,"PipDrag");
                var cam=Camera.main;
                var art=shirt.GetComponent<SpriteRenderer>();
                var unfolded=art.sprite;
                Physics2D.SyncTransforms();
                Require(shirt.BeginDrag(cam.WorldToScreenPoint(shirt.transform.position)),"First shirt");
                shirt.MoveDrag(cam.WorldToScreenPoint(wardrobe.transform.position));
                shirt.EndDrag();
                Require(shirt.IsPlaced && shirt.PlacedZone==wardrobe && art.sprite==shirt.FoldedSprite &&
                    art.sprite!=unfolded, "Wrong shirt artwork on release");
                // The two drawings have different bounds. Compare the first displayed
                // frame of the new sprite to the following squash, in the same units.
                var scale=shirt.transform.localScale;
                bool folded=false;
                while(shirt.gameObject.activeSelf && Time.time-start<8f)
                {
                    Vector3 s=shirt.transform.localScale;
                    folded |= s.x/scale.x<.86f && s.y/scale.y>.90f;
                    yield return null;
                }
                Require(folded && !shirt.gameObject.activeSelf && shirt.IsPlaced,
                    $"Fold animation {folded}, hidden in wardrobe {!shirt.gameObject.activeSelf}, placed {shirt.IsPlaced}");
            }
            finally { Time.captureDeltaTime=clock; }
            while(progress.Data.guideStep<3) yield return null;
            yield return null;
            CapturePortrait(1920,"PipScrub");
            var mark=manager.FirstStain;
            Require(mark,"No scrub target");
            var center=Camera.main.WorldToScreenPoint(mark.transform.position);
            for(int i=0;i<200 && !mark.IsCleaned;i++) mark.ScrubAt(center,.016f);
            Require(mark.IsCleaned,"Guided scrub");
            while(progress.Data.guideStep<4) yield return null;
            CapturePortrait(1920,"PipHint");
            while(progress.Data.guideStep<5) yield return null;
            yield return null;
            CapturePortrait(1920,"PipUndo");
            while(progress.Data.guideStep<6) yield return null;
            Solve(manager);
            bool warmed=false, jumped=false;
            var reveal=Object.FindAnyObjectByType<BeforeAfterController>();
            while(!GameObject.Find("ResultsPanel"))
            {
                warmed |= reveal.RevealValue>.05f && reveal.RevealValue<.95f;
                var pet=GameObject.Find("Pip");
                jumped |= pet && pet.transform.position.y>-1.65f;
                yield return null;
            }
            var saved=progress.Data.levelProgress.Single(p=>p.levelId==manager.currentLevel.levelId);
            Require(saved.bestStars==3 && progress.Data.coins==215 && progress.Data.foundStoryIds.Count==0,
                "Perfect win must be possible without spending or collecting a keepsake");
            Require(warmed && jumped && manager.FinishedRoom.PetArrived && !GameObject.Find("Decor_fairy_lights"),
                "Missing warm-up or jump in an undecorated room");
            float end=Time.unscaledTime+2.25f;
            while(Time.unscaledTime<end) yield return null;
            Require(GameObject.Find("WelcomeGift") && progress.Data.welcomeClaimed,"Welcome gift");
            CapturePortrait(1920,"FirstWin");
            Click("ExploreRoom");
            CapturePortrait(1920,"FirstVisit");
            var pens=Object.FindObjectsByType<DraggableItem2D>().Single(p=>p.itemId=="pens");
            var turn=pens.transform.rotation;
            Vector2 touch=Camera.main.WorldToScreenPoint(pens.transform.position);
            var visit=manager.FinishedRoom;
            Require(visit.Press(touch),"Cannot touch pens");
            visit.Release(touch);
            bool animated=false;
            end=Time.unscaledTime+.7f;
            while(Time.unscaledTime<end)
            {
                animated |= Quaternion.Angle(turn,pens.transform.rotation)>1;
                yield return null;
            }
            Require(animated && Quaternion.Angle(turn,pens.transform.rotation)<.1f,"Tap did not animate and settle");
            Click("RoomResults");
            Require(progress.Data.coins==215,"A room visit paid twice");
            progress.LoadProgress();
            Require(progress.Data.welcomeClaimed && progress.Data.guideStep==6,"Lost tutorial completion");
            Click("MainMenuBtn");
            while(!GameObject.Find("PlayButton")) yield return null;
            yield return null;
            Click("ProfileTab");
            Click("NavSettingsBtn");
            Click("ReplayTutorial");
            while(!GameObject.Find("SkipGuide")) yield return null;
            Click("SkipGuide");
            progress.LoadProgress();
            Require(!GameObject.Find("PipGuide") && progress.Data.guideStep==6 && progress.Data.welcomeClaimed,"Skip was lost");
            manager=Object.FindAnyObjectByType<LevelManager>();
            Solve(manager);
            while(!GameObject.Find("ResultsPanel")) yield return null;
            Require(!manager.WelcomeGift && progress.Data.coins==265,"Repeat gift on replay");
            Click("ReplayBtn");
            while(manager) yield return null;
            do {yield return null;manager=Object.FindAnyObjectByType<LevelManager>();} while(!manager || !manager.didStart);
            Require(!GameObject.Find("PipGuide"),"Guide repeated after skip");
            Debug.Log("[FlowCheck] PASS replay tutorial, skip, disk reload and no repeated welcome gift");
            Debug.Log("[FlowCheck] PASS new player, idle wiggle, fold, optional keepsake, three stars, warm light, pet jump and animated tap without purchases");
        }

        static System.Collections.IEnumerator FollowDrag(LevelManager manager)
        {
            var packing=CheckPacking();
            while(packing.MoveNext()) yield return null;
            // Exercise actual LateUpdate, snap and landing across multiple frames.
            var cam=Camera.main;
            var pens=Object.FindObjectsByType<DraggableItem2D>().First(item=>item.itemId=="pens");
            var desk=Object.FindObjectsByType<DropZone2D>().First(z=>z.zoneId=="desk_left");
            var origin=pens.transform.position;
            var destination=desk.transform.position;
            var startScale=pens.transform.localScale;
            var sparkles=GameObject.Find("Sparkles").GetComponent<ParticleSystem>();
            Physics2D.SyncTransforms();
            Require(pens.BeginDrag(cam.WorldToScreenPoint(origin)),"Couldn't pick up pens");
            float clock=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/60;
            int frame=Time.frameCount;
            for(int i=1;i<=24;i++)
            {
                pens.MoveDrag(cam.WorldToScreenPoint(Vector3.Lerp(origin,destination,Mathf.Min(i/17f,1))));
                do { yield return null; } while (Time.frameCount==frame);
                frame=Time.frameCount;
                if(i==9) Require(pens.transform.position.y>origin.y+.3f && pens.transform.position.y<destination.y &&
                    pens.transform.localScale.x>startScale.x*1.06f,"Dragged item did not follow and lift");
            }
            Require(desk.IsHighlighted && !pens.IsPlaced,"Approaching the target did not light it");
            Require(Application.targetFrameRate==60,"Unexpected frame rate target");
            Vector2 hover=cam.WorldToScreenPoint(destination);
            pens.MoveDrag(hover);
            long startBytes=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<1000;i++) pens.MoveDrag(hover+Vector2.right*(i%3));
            long bytes=GC.GetAllocatedBytesForCurrentThread()-startBytes;
            Debug.Log($"[FlowCheck] 1000 steady drag updates allocated {bytes} managed bytes on the editor thread");
            CapturePortrait(1920,"Drag");
            pens.EndDrag();
            Require(pens.IsPlaced && !desk.IsHighlighted,"Release did not clear highlight and snap");
            bool bounced=false, sparkled=false;
            for(int i=0;i<35;i++)
            {
                do { yield return null; } while (Time.frameCount==frame);
                frame=Time.frameCount;
                var s=pens.transform.localScale;
                var landing=pens.Placement;
                Require(Mathf.Abs(s.x-s.y)<.001f,"Landing stretched the artwork");
                var ink=PlacementGeometry.Visible(pens.GetComponent<SpriteRenderer>());
                bounced |= s.x<landing.finalScale.x*.97f &&
                    Mathf.Abs(ink.yMin-landing.ink.yMin)<.001f && Mathf.Abs(ink.center.x-landing.ink.center.x)<.001f;
                sparkled |= sparkles.particleCount>0;
            }
            Time.captureDeltaTime=clock;
            Require(Vector3.Distance(pens.transform.position,pens.PlacedPosition)<.01f && bounced && sparkled,
                $"Landing failed. Bounce {bounced}, sparkles {sparkled}");
            Click("UndoBtn");
            Require(!pens.IsPlaced && !pens.ShadowVisible && Vector2.Distance(origin,pens.transform.position)<.01f,"Undo did not restore tray");
            Debug.Log("[FlowCheck] PASS multi-frame drag, lift, glow, snap, landing bounce, pooled sparkles and undo");
        }

        // A sample arrangement for the album. The player can still drop anywhere inside the room.
        static readonly Vector3[] dreamRoomPhoto =
        {
            new(-2.45f,1.05f), new(2.55f,.30f), new(-2.45f,.35f), new(1.35f,.55f),
            new(-2.45f,2.33f), new(-1.46f,.55f), new(-.75f,.55f), new(-.03f,.55f),
            new(2.12f,.10f), new(.68f,.55f), new(1.86f,-.81f), new(-2.45f,-.34f),
            new(-1.79f,-1.52f), new(-1.07f,-1.38f)
        };

        static void Solve(LevelManager manager)
        {
            var data=manager.currentLevel;
            var zones=Object.FindObjectsByType<DropZone2D>();
            bool scrubFirst=room==27 || (CollectionOnly && room==1);
            if(scrubFirst)
            {
                CleanStains(manager);
                Require(!DraggableItem2D.InputLocked && !GameObject.Find("ResultsPanel"),
                    "Clean stains alone must not finish a room");
            }
            int count=0;
            var checkedIds=new System.Collections.Generic.HashSet<string>();
            while (true)
            {
                var tray = Object.FindObjectsByType<DraggableItem2D>().Where(i => !i.IsPlaced).ToArray();
                if (tray.Length == 0) break;
                Require(tray.Length <= 6 && tray.Select(i => i.TraySlot).Distinct().Count() == tray.Length, "Tray overlap");
                var item = data.Ordered ? manager.NextRequired : tray.OrderBy(i=>data.items.FindIndex(d=>d.itemId==i.itemId)).First();
                if (room==11 && count==0)
                    item=tray.First(i=>i!=item && i.OriginalArt==item.OriginalArt);
                if (item.NeedsTurn)
                {
                    Physics2D.SyncTransforms();
                    Require(item.BeginDrag(Camera.main.WorldToScreenPoint(item.transform.position)), "Tray hit test");
                    item.EndDrag();
                    Click("RotateBtn");
                    Require(!item.NeedsTurn, "Rotation failed");
                }
                var clue=data.clues.Find(c=>c.targetItemId==item.itemId);
                var zone=zones.First(z=>z.zoneId==(clue?.preferredZoneId ?? item.validZoneIds[0]));
                if (room<=24 && checkedIds.Add(item.itemId))
                {
                    foreach(var alt in item.validZoneIds.Where(candidate=>candidate!=zone.zoneId))
                    {
                        Physics2D.SyncTransforms();
                        Require(item.BeginDrag(Camera.main.WorldToScreenPoint(item.transform.position)),"Alternate drag");
                        var other=zones.Single(z=>z.zoneId==alt);
                        item.MoveDrag(Camera.main.WorldToScreenPoint(other.transform.position));
                        item.EndDrag();
                        Require(item.IsPlaced && item.PlacedZone==other,"Alternate target "+alt+" failed in "+room);
                        manager.UndoLastPlacement();
                        Require(!item.IsPlaced,"Undo alternate target "+alt);
                        alternateDrops++;
                    }
                }
                Physics2D.SyncTransforms();
                Require(item.BeginDrag(Camera.main.WorldToScreenPoint(item.transform.position)), "Tray hit test");
                var destination = item.FreePlacement
                    ? dreamRoomPhoto[data.items.FindIndex(d=>d.itemId==item.itemId)]
                    : zone.transform.position;
                item.MoveDrag(Camera.main.WorldToScreenPoint(destination));
                Require(item.PreviewValid && (zone.Grid!=null || zone.IsHighlighted),"Invalid preview on "+zone.zoneId+" for "+item.itemId);
                var preview=item.PreviewCenter;
                item.EndDrag();
                Require(!item.HasVisiblePreview,"Preview survived release");
                Require(item.IsPlaced && ++count < 100, "Placement failed");
                Require(Vector2.Distance(preview,item.PlacedCenter)<.0001f,"Preview changed on release");
                if (count == 1) Require(GameObject.Find("MascotIcon").GetComponent<RawImage>().uvRect.x==.5f,"Mascot did not smile");
                if (count == 1) manager.UndoLastPlacement();
            }
            Require(count > 1, "No items");
            foreach(var bin in Object.FindObjectsByType<DustbinController>())
                Require(!bin.HasVisibleTrash,"Bin duplicated an item during flight");
            settling=FinishDrops(manager,scrubFirst || !manager.FirstStain);
        }

        static System.Collections.IEnumerator settling;
        static System.Collections.IEnumerator FinishDrops(LevelManager manager,bool scrubFirst)
        {
            if (!scrubFirst)
            {
                var bins=Object.FindObjectsByType<DustbinController>();
                if (bins.Length>0)
                {
                    float until=Time.time+1f;
                    while (Time.time<until && bins.Any(b=>!b.HasVisibleTrash)) yield return null;
                }
                foreach(var bin in bins)
                    Require(bin.NeedsEmptying && bin.HasVisibleTrash,"Bin contents not visible before cleanup in "+room);
                CleanStains(manager);
            }
            Require(DraggableItem2D.InputLocked,"Input still active after last objective");
            if(scrubFirst) Debug.Log("[FlowCheck] PASS a final drop after all stains were already clean");
            Require(Object.FindObjectsByType<ParticleSystem>().Length==3,"Effect pool grew during play");
            waitingForWin=true;
        }

        static void CleanStains(LevelManager manager)
        {
            var stains = Object.FindObjectsByType<StainCleaner>();
            if (stains.Length > 0) Require(!GameObject.Find("ResultsPanel") && !DraggableItem2D.InputLocked, "Early victory");
            foreach (var stain in stains)
            {
                Physics2D.SyncTransforms();
                var point=Camera.main.WorldToScreenPoint(stain.transform.position);
                stain.ScrubAt(Camera.main.WorldToScreenPoint(Vector3.up*3.7f),1f);
                manager.SetPaused(true);
                stain.ScrubAt(point,1f);
                manager.SetPaused(false);
                Require(stain.CleanProgress==0,"Stationary off-stain or paused input cleaned a stain");
                float alpha=stain.GetComponent<SpriteRenderer>().color.a;
                stain.ScrubAt(point,.18f);
                Require(stain.CleanProgress>0 && stain.CleanProgress<1 &&
                    stain.GetComponent<SpriteRenderer>().color.a<alpha,"Stain did not fade");
                for(int i=0;i<250 && !stain.IsCleaned;i++) stain.ScrubAt(point,1f/60);
                if(room<=24) scrubs++;
                Require(stain.IsCleaned, "Scrub failed");
            }
        }

        static System.Collections.IEnumerator CheckStorageTap(LevelManager manager)
        {
            string file=Core.Save.SaveManager.GetPath($"room-{room}-after.jpg");
            var after=System.IO.File.ReadAllBytes(file);
            var zone=Object.FindObjectsByType<DropZone2D>().First(z=>z.StoredCount>0);
            var position=Camera.main.WorldToScreenPoint(zone.transform.position);
            var scene=manager.FinishedRoom;
            int balance=ProgressionManager.Instance.Data.coins;
            Click("ExploreRoom");
            Require(scene.Press(position),"Storage press failed");
            scene.Release(position);
            float started=Time.unscaledTime;
            while(Time.unscaledTime-started<.38f) yield return null;
            var bubble=GameObject.Find("Stored item preview");
            Require(bubble && bubble.transform.localScale.x>.96f && bubble.transform.Find("Contents").GetComponent<SpriteRenderer>().sprite,
                "Storage did not show a stashed object in "+room);
            if (room==1) CapturePortrait(1920,"Peek");
            Click("RoomResults");
            Require(!GameObject.Find("Stored item preview") && balance==ProgressionManager.Instance.Data.coins &&
                after.SequenceEqual(System.IO.File.ReadAllBytes(file)),"Storage peek leaked a change to results");
            Debug.Log($"[FlowCheck] PASS storage tap {room} without modifying save photo or rewards");
        }

        static void CheckComparison(Slider slider,string screen)
        {
            var area=(RectTransform)slider.transform;
            Canvas.ForceUpdateCanvases();
            var from=area.TransformPoint(new Vector3(-.05f*area.rect.width,0));
            var to=area.TransformPoint(new Vector3(.22f*area.rect.width,0));
            var drag=new PointerEventData(EventSystem.current) { position=from, button=PointerEventData.InputButton.Left };
            var results=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(drag,results);
            Require(results.Count>0 && ExecuteEvents.GetEventHandler<IDragHandler>(results[0].gameObject)==slider.gameObject,
                "Cannot swipe "+screen);
            ExecuteEvents.Execute(slider.gameObject,drag,ExecuteEvents.pointerDownHandler);
            drag.position=to;
            ExecuteEvents.Execute(slider.gameObject,drag,ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(slider.gameObject,drag,ExecuteEvents.pointerUpHandler);
            Require(slider.value>.65f && slider.value<.8f,"Photo did not follow swipe in "+screen);
            Click("ViewBefore");
            Require(slider.value==1 && GameObject.Find("Reveal").GetComponent<RectTransform>().anchorMax.x==1,screen+" before");
            Click("ViewAfter");
            Require(slider.value==0 && GameObject.Find("Reveal").GetComponent<RectTransform>().anchorMax.x==0,screen+" after");
            CapturePortrait(1920,screen+"After");
            Click("ViewAfter");
            Require(slider.value>.2f && slider.value<.8f,screen+" comparison reset");
        }

        static void CheckWin(LevelManager manager)
        {
            try
            {
                var occupied=new System.Collections.Generic.List<SlotPlacement>();
                foreach(var piece in Object.FindObjectsByType<DraggableItem2D>())
                {
                    var sr=piece.GetComponent<SpriteRenderer>();
                    var actual=PlacementGeometry.Visible(sr);
                    var area=piece.PlacedZone.Grid?.Bounds ?? piece.PlacedZone.RoomBounds;
                    Require(piece.IsPlaced && (piece.FreePlacement ? Vector2.Distance(actual.center,piece.Placement.ink.center)<.001f :
                        Vector2.Distance(piece.PlacedCenter,sr.bounds.center)<.001f) &&
                        PlacementGeometry.Contains(area,actual) && piece.PlacedZone.Accepts(piece),
                        $"Misaligned {piece.itemId} {actual} in {area}");
                    var slot=piece.Placement;
                    if(slot.support!=null)
                        Require(Mathf.Abs((slot.mounted ? actual.center.y : actual.yMin)-slot.support.Height(actual.center.x))<.001f,
                            "Floating or clipped "+piece.itemId);
                    Require(!piece.HasVisiblePreview && sr.sortingOrder==slot.sortingOrder,"Preview or sorting "+piece.itemId);
                    if(piece.FreePlacement && slot.grid!=null)
                    {
                        float fill=Mathf.Max(actual.width/slot.size.x,actual.height/slot.size.y);
                        Require(fill>=.85f && fill<=.951f && Mathf.Abs(actual.yMin-slot.worldPosition.y+slot.size.y*.5f)<.002f &&
                            Mathf.Abs(actual.center.x-slot.worldPosition.x)<.002f,"Grid contact "+piece.itemId);
                    }
                    slot.ink=actual;
                    if(slot.support!=null)
                    {
                        Require(Mathf.Abs(Mathf.DeltaAngle(piece.transform.eulerAngles.z,slot.rotationZ))<.001f,
                            "Incorrect resting angle "+piece.itemId);
                        Require(piece.ShadowVisible==(!slot.mounted && piece.ContactShadow.a>0),
                            "Incorrect contact shadow "+piece.itemId);
                        var profile=PlacementGeometry.SizeFor(piece.ArtKey);
                        Require(profile!=null && slot.support.Allows(piece.ArtKey),"Missing scale or invalid mount "+piece.ArtKey);
                        float side=Mathf.Max(actual.width,actual.height);
                        float fill=Mathf.Max(actual.width/slot.size.x,actual.height/slot.size.y);
                        Require(side>=profile.minimum-.001f && fill>=.85f && fill<=.951f,"Scale outside slot "+piece.itemId);
                        Debug.Log($"[Slot] {room} {piece.itemId} fill={fill:F3} tray={Mathf.Max(piece.TrayInk.x,piece.TrayInk.y):F3} final={side:F3}");
                        if(room==10 || room==12 || room==13 || room==16)
                            Debug.Log($"[SurfaceCheck] {room} {piece.itemId} {piece.PlacedZoneId} visible={actual:F3} depth={sr.sortingOrder} mounted={slot.mounted}");
                        Require(Mathf.Abs(piece.transform.lossyScale.x-piece.transform.lossyScale.y)<.001f &&
                            actual.xMin>=slot.support.x-.001f && actual.xMax<=slot.support.endX+.001f &&
                            actual.height<=slot.support.clearance+.001f,"Distorted or overhanging "+piece.itemId);
                    }
                    Require(!occupied.Any(b=>PlacementGeometry.Conflict(slot,b)),"Overlapping sprite "+piece.itemId);
                    occupied.Add(slot);
                }
                string id=manager.currentLevel.levelId;
                Require(GameObject.Find("Comparison") && DraggableItem2D.InputLocked, "Missing win or photos");
                if(room>=26)
                {
                    Require(ProgressionManager.Instance.Data.coins==coins+75,"Daily award");
                    Require(!GameObject.Find("NextLevelBtn"),"Daily next");
                    if(room==26)
                    {
                        room++;
                        Click("ReplayBtn");
                    }
                    else
                    {
                        Debug.Log("[FlowCheck] PASS daily and replay");
                        room=28;
                        Click("MainMenuBtn");
                    }
                    return;
                }
                Require(!Object.FindObjectsByType<DustbinController>().Any(b => b.NeedsEmptying || b.HasVisibleTrash || b.GetComponent<DropZone2D>().StoredCount!=0), "Bin full");
                Require(ProgressionManager.Instance.IsLevelCompleted(id), "Progress did not save");
                var saved = ProgressionManager.Instance.Data.levelProgress.Find(p=>p.levelId==id);
                var disk=Core.Save.SaveManager.Load<TidyRoom.Data.PlayerSaveData>("tidy_room_save.json").levelProgress.Find(p=>p.levelId==id);
                var snapshots=Object.FindObjectsByType<DraggableItem2D>(FindObjectsInactive.Include)
                    .OrderBy(p=>p.itemId,StringComparer.Ordinal).Select(p=>p.Snapshot).ToArray();
                Require(disk?.arrangements!=null && disk.arrangements.Any(a=>a.pieces.SequenceEqual(snapshots)),
                    "Saved layout differs from the committed placements in "+id);
                Require(saved.bestScore==100,"Placed objects did not satisfy clues in "+id+" score "+saved.bestScore);
                CheckFinishedRoom(manager);
                if(room==1)
                {
                    var scoring = new ScoringSystem();
                    var placed = Object.FindObjectsByType<DraggableItem2D>(FindObjectsInactive.Include).Where(i=>i.IsPlaced).ToList();
                    int Stars(int mistakes,int hints) => scoring.Evaluate(placed,manager.currentLevel.clues,false,mistakes,hints).stars;
                    Require(Stars(0,0)==3 && Stars(1,0)==3 && Stars(0,1)==2 && Stars(2,0)==2 &&
                        Stars(4,0)==2 && Stars(5,0)==1,"Incorrect star thresholds");
                    Debug.Log("[FlowCheck] PASS star thresholds for mistakes and paid hints");
                    CapturePortrait(1920,"Win");
                    var slider=GameObject.Find("BeforeAfterSlider").GetComponent<Slider>();
                    CheckComparison(slider,"Win");
                    slider.value=.33f;
                    Require(Mathf.Abs(GameObject.Find("Reveal").GetComponent<RectTransform>().anchorMax.x-.33f)<.01f,"Album wipe");
                    slider.value=1;
                }
                if(room==5)
                {
                    Require(ProgressionManager.Instance.Data.weeklyRoomsCompleted==5 &&
                        ProgressionManager.Instance.Data.weeklyItemsCleaned>=20,"Missions did not unlock");
                }
                if(room==5) ProgressionManager.Instance.SetPetEnabled(false);
                if(room==6) ProgressionManager.Instance.SetPetEnabled(true);
                Debug.Log("[FlowCheck] PASS " + id);
                if(CollectionOnly)
                {
                    room=30;
                    Click("MainMenuBtn");
                    return;
                }
                room++;
                if(room==25)
                {
                    if(!Application.isBatchMode) {Finish(0);return;}
                    Require(!GameObject.Find("NextLevelBtn"),"Final Next visible");
                    Debug.Log($"[FlowCheck] PASS {alternateDrops} alternate destinations and {scrubs} stain hit tests");
                    Click("ReplayBtn");
                    return;
                }
                Click("NextLevelBtn");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Finish(1);
            }
        }

        // Stress view only. Alternate slots are mutually exclusive in a real
        // playthrough. These renderers have no drag, save or scoring components.
        static void CaptureCapacity()
        {
            var root=new GameObject("Temporary slot capacity check");
            try
            {
                var pieces=Object.FindObjectsByType<DraggableItem2D>(FindObjectsInactive.Include);
                foreach(var zone in Object.FindObjectsByType<DropZone2D>())
                foreach(var seat in zone.VacantSeats())
                {
                    var slot=seat;
                    var source=pieces.FirstOrDefault(p=>seat.support.Allows(p.ArtKey));
                    if(!source || !source.AlignToSupport(ref slot,zone.RoomBounds))
                    {
                        Debug.LogWarning($"[Capacity] Check alternate room {room} {zone.zoneId} slot {seat.index}");
                        continue;
                    }
                    var t=new GameObject("Preview "+source.ArtKey).transform;
                    t.SetParent(root.transform,false);
                    var sr=t.gameObject.AddComponent<SpriteRenderer>();
                    sr.sprite=source.OriginalArt;
                    sr.sortingOrder=slot.sortingOrder;
                    t.localScale=slot.finalScale;
                    t.rotation=Quaternion.Euler(0,0,slot.rotationZ);
                    t.position=slot.worldPosition-t.rotation*Vector3.Scale(sr.sprite.bounds.center,t.localScale);
                }
                CapturePortrait(1920,$"Filled{room:00}");
                Debug.Log($"[Capacity] {room} added {root.transform.childCount} alternate previews");
            }
            finally {root.SetActive(false); Object.Destroy(root);}
        }

        static void CheckFinishedRoom(LevelManager manager)
        {
            var pm=ProgressionManager.Instance;
            var scene=manager.FinishedRoom;
            var cam=Camera.main;
            var chair=GameObject.Find("Decor_reading_chair");
            var lights=GameObject.Find("Decor_fairy_lights");
            Require(scene && !scene.Exploring && chair && lights,"Equipped furniture missing");
            Require(Object.FindAnyObjectByType<BeforeAfterController>().RevealValue==1,"Lighting not warmed");
            Require(scene.PetArrived==pm.Data.petEnabled,"Pet setting ignored");
            foreach (var id in pm.Data.equippedDecorIds)
                Require(GameObject.Find("Decor_"+id),"Missing "+id);
            Require(!Object.FindAnyObjectByType<HiddenStoryItem>(),"Uncollected keepsake in clean photograph");
            Require(lights.GetComponentsInChildren<SpriteRenderer>().Length>=18,"Missing string lights");
            foreach (var bin in Object.FindObjectsByType<DustbinController>())
                Require(Vector2.Distance(bin.transform.position,chair.transform.position)>1.15f,"Furniture overlaps bin");
            foreach (var item in Object.FindObjectsByType<DraggableItem2D>())
            {
                var bounds=PlacementGeometry.Visible(item.GetComponent<SpriteRenderer>());
                Require(bounds.xMax<3.11f && bounds.xMin> -3.11f && bounds.yMax<3.1f && bounds.yMin> -3.1f,
                    "Item off-screen in "+manager.currentLevel.levelTitle+" "+item.itemId+" at "+bounds);
            }
            int money=pm.Data.coins, weekly=pm.Data.weeklyItemsCleaned;
            Vector2 Screen(Vector3 p) => cam.WorldToScreenPoint(p);
            Require(!scene.Press(Screen(chair.transform.position)),"Furniture touched behind popup");
            Click("ExploreRoom");
            Require(scene.Exploring && !GameObject.Find("ResultsPanel") && DraggableItem2D.InputLocked,"Visit did not start");
            if(room==10 || room==12 || room==17)
                Require(GameObject.Find("Painted support lip"),"Missing foreground in "+room);
            if(manager.HasKeepsake)
            {
                Click("RecallMemory");
                string memory=manager.currentLevel.items.Find(i=>i.isHiddenStoryItem).storySnippet;
                Require(GameObject.Find("Visit").GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text==memory),"Incorrect restored memory");
            }
            CapturePortrait(1920,$"After{room:00}");
            if(!CollectionOnly && room<=24) CaptureCapacity();
            if(room==10 || room==12 || room==13 || room==16)
            {
                CapturePortrait(1280,$"After{room:00}",720);
                CapturePortrait(2400,$"After{room:00}",1080,new Rect(24,86,1056,2180));
                CapturePortrait(1600,$"After{room:00}",1200);
            }
            if(room==1)
            {
                CapturePortrait(2400,"Visit");
                foreach(var id in pm.Data.equippedDecorIds)
                {
                    var piece=GameObject.Find("Decor_"+id).transform;
                    var place=piece.position;
                    var delta=new Vector3(.11f,place.y>0 ? -.21f : .21f,0);
                    Require(scene.Press(Screen(place)),"Furniture cannot be pressed "+id);
                    scene.Move(Screen(place+delta));
                    scene.Release(Screen(place+delta));
                    Require(Vector2.Distance(piece.position,place+delta)<.02f,"Failed to move "+id);
                    scene.Press(Screen(piece.position));
                    scene.Release(Screen(place));
                    Require(Vector2.Distance(piece.position,place)<.02f,"Cannot move back "+id);
                }
                Debug.Log("[FlowCheck] PASS moving all equipped decor and returning each piece to its default");
                foreach(var id in new[]{"reading_chair",CollectionOnly?"fairy_lights":"wall_poster"})
                {
                    var piece=GameObject.Find("Decor_"+id).transform;
                    var before=piece.position;
                    var previous=pm.DecorLocation(manager.currentLevel.levelId,id,Vector2.zero);
                    Require(scene.Press(Screen(before)),"Invalid support test pickup "+id);
                    scene.Release(Screen(new Vector3(0,id=="reading_chair"?2:-2)));
                    Require(Vector3.Distance(piece.position,before)<.001f &&
                        pm.DecorLocation(manager.currentLevel.levelId,id,Vector2.zero)==previous,"Invalid support saved "+id);
                }
                Debug.Log("[FlowCheck] PASS wall and floor rejection with original decor positions preserved");
                Vector2 press=Screen(chair.transform.position);
                Require(scene.Press(press),"No grab");
                var beyond=Screen(new Vector3(5f,-4.5f,0));
                scene.Move(beyond);
                scene.Release(beyond);
                Require(Mathf.Abs(chair.transform.position.x-2.31f)<.02f &&
                    Mathf.Abs(chair.transform.position.y+2.30f)<.02f,"Chair escaped room edge");
                Require(scene.Press(Screen(chair.transform.position)),"Clamped chair cannot be reached");
                var destination=new Vector3(2.24f,-1.64f,0);
                scene.Move(Screen(destination));
                scene.Release(Screen(destination));
                var saved=pm.DecorLocation(manager.currentLevel.levelId,"reading_chair",Vector2.zero);
                Require(Vector2.Distance(saved,destination)<.015f && Vector2.Distance(chair.transform.position,destination)<.015f,
                    "Moved chair did not save");
                var restored=JsonUtility.FromJson<TidyRoom.Data.PlayerSaveData>(JsonUtility.ToJson(pm.Data));
                Require(restored.decorPositions.Exists(p=>p.decorId=="reading_chair" && Mathf.Abs(p.x-saved.x)<.01f),
                    "Furniture save did not round-trip");
                CapturePortrait(1920,"Moved");
                var cat=GameObject.Find("Pip").transform;
                var spot=Screen(cat.position+Vector3.up*.4f);
                scene.Press(spot);
                scene.Release(spot);
                Require(!scene.PetArrived,"Kitten didn't respond");
            }
            if (room==2)
                Require(Mathf.Abs(chair.transform.position.x-2.12f)<.01f,"Decor location leaked into another room");
            var placed=Object.FindObjectsByType<DraggableItem2D>().FirstOrDefault(i=>i.IsPlaced);
            var tap=Screen(placed ? placed.transform.position : lights.transform.position);
            int n=scene.Reactions;
            Require(scene.Press(tap),"Room object out of reach");
            scene.Release(tap);
            Require(scene.Reactions==n+1,"Room tap ignored");
            Click("RoomResults");
            Require(scene.PetArrived==pm.Data.petEnabled,"Unsettled kitten in album photo");
            Require(!scene.Exploring && GameObject.Find("ResultsPanel") && pm.Data.coins==money &&
                pm.Data.weeklyItemsCleaned==weekly,"Room visit changed rewards or exit failed");
        }
    }
}
