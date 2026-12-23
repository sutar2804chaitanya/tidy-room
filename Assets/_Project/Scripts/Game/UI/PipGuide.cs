using Core.DragDrop;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static TidyRoom.UI.RoomArt;

namespace TidyRoom.UI
{
    // The puzzle owns input throughout. Only Skip intercepts a pointer.
    public sealed class PipGuide : MonoBehaviour
    {
        LevelManager manager;
        ProgressionManager pm;
        RectTransform banner, pointer;
        TMP_Text speech;
        readonly Image[] shade=new Image[4];
        Transform target;
        float elapsed, repeat;
        int step, phase;
        bool first,paused;
        const int Done=6;

        public void Begin(LevelManager level)
        {
            manager=level;
            pm=ProgressionManager.Instance;
            first=level.currentLevel.number==1;
            step=first?pm.Data.guideStep:Done;
            if(step==Done && (pm.Data.guideTips&3)==3) {enabled=false;return;}
            for(int i=0;i<shade.Length;i++)
            {
                var panel=Pic(transform,"dot",0,0,1,1,new Color(.12f,.07f,.14f,.38f));
                panel.sprite=null;
                panel.enabled=false;
                shade[i]=panel;
            }
            var box=Pic(transform,"round",0,0,1032,132,Cream);
            banner=box.rectTransform;
            Place(banner,0,-327,1032,132,1);
            box.name="PipGuide";
            Art(banner,RoomSprites.Get(Pose.Wave),-436,0,130,125);
            speech=Text(banner,"",2,0,702,112,40,Ink);
            ActionButton(banner,"SkipGuide","Skip",428,0,141,98,Honey,Skip,36);
            pointer=Art(transform,Resources.Load<Sprite>("Tidy/TutorialHand"),0,0,109,109).rectTransform;
            pointer.localRotation=Quaternion.Euler(0,0,150);
            pointer.gameObject.SetActive(false);
            if(step<Done) Enter(step);
            else banner.gameObject.SetActive(false);
        }

        void Hide()
        {
            foreach(var img in shade) img.enabled=false;
            banner.gameObject.SetActive(false);
            pointer.gameObject.SetActive(false);
            target=null;
        }

        void Skip()
        {
            if(first) pm.Data.guideStep=step=Done;
            pm.Data.guideTips=15;
            pm.SaveProgress();
            manager.StopGuide();
            Hide();
            enabled=false;
        }

        void Say(string words,Transform button=null)
        {
            elapsed=0;
            target=button;
            speech.text=words;
            banner.gameObject.SetActive(true);
            pointer.gameObject.SetActive(button);
        }

        void Enter(int next)
        {
            Hide();
            step=next;
            if(pm.Data.guideStep!=step)
            {
                pm.Data.guideStep=step;
                pm.SaveProgress();
            }
            repeat=0;
            switch(step)
            {
                case 0: Say("Let's tidy this room!");break;
                case 1: Say("Drag an item to its glowing spot.");break;
                case 2: manager.StopGuide();Say("Great!");break;
                case 3: Say("Rub the mark until it disappears.");break;
                case 4: manager.StopGuide(); Say(pm.Data.freeHintUsed?"Hint shows where to put an item.":"Your first hint is free.",transform.Find("HintBtn"));break;
                case 5: Say("Undo brings the last item back.",transform.Find("UndoBtn"));break;
            }
        }

        public void ExplainTurn(Transform button)
        {
            if(!enabled || !banner || step!=Done || !pm.FirstTip(1)) return;
            phase=1;
            Say("Tap Rotate to turn this item.",button);
        }

        void LateUpdate()
        {
            if(!manager || !banner) return;
            if(manager.GuidePaused)
            {
                if(!paused)
                {
                    paused=true;
                    banner.gameObject.SetActive(false);
                    foreach(var img in shade) img.enabled=false;
                    pointer.gameObject.SetActive(false);
                }
                return;
            }
            if(paused)
            {
                paused=false;
                banner.gameObject.SetActive(step<Done || phase!=0);
                pointer.gameObject.SetActive(target);
                repeat=0;
            }
            // If the player buys or requests a hint, let its hand finish
            // before pointing at a different control.
            if(target && manager.ShowingHand)
            {
                pointer.gameObject.SetActive(false);
                banner.gameObject.SetActive(false);
                return;
            }
            if(target && target.gameObject.activeInHierarchy)
            {
                pointer.gameObject.SetActive(true);
                banner.gameObject.SetActive(true);
            }
            elapsed+=Time.deltaTime;
            repeat-=Time.deltaTime;
            if(step==Done)
            {
                if(phase!=0 && (elapsed>3.6f || !target || !target.gameObject.activeInHierarchy))
                {
                    Hide();
                    phase=0;
                }
                if(phase==0 && pm.FirstTip(2))
                {
                    phase=2;
                    Say("Clues tell you what happened here.",transform.Find("ClueBtn"));
                }
            }
            else if(step<=1 && manager.ItemsPlaced>0) Enter(2);
            else if(step==0 && elapsed>1.6f) Enter(1);
            else if(step==1 || step==3)
            {
                bool scrub=step==3;
                if(scrub && (manager.Scrubbed>0 || !manager.FirstStain)) Enter(4);
                else
                {
                    var next=manager.NextRequired;
                    if(!scrub && !next) {Enter(2);return;}
                    bool dragging=Core.CameraTools.CameraController2D.IsDraggingItem;
                    if(!dragging && repeat<=0)
                    {
                        if(scrub) manager.GuideScrub(); else manager.GuideDrag();
                        repeat=scrub?4.6f:2.35f;
                    }
                    if(dragging) foreach(var img in shade) img.enabled=false;
                    else
                    {
                        Vector3 focus=scrub?manager.FirstStain.transform.position:next.transform.position;
                        if(!scrub) focus=manager.GuideTarget(next);
                        Spotlight(focus,scrub?112:145);
                    }
                }
            }
            else if(step==2 && elapsed>1.1f) Enter(3);
            else if((step==4 || step==5) && elapsed>3.3f) Enter(step+1);
            if(target)
            {
                pointer.position=target.position;
                pointer.anchoredPosition+=Vector2.up*(110+12*Mathf.Sin(elapsed*6));
            }
        }

        // Convert through both cameras. Leave the tray, status and controls clear.
        void Spotlight(Vector3 focus,float radius)
        {
            var root=(RectTransform)transform;
            var canvas=GetComponentInParent<Canvas>();
            var camera=Camera.main;
            if(!camera || !canvas) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,camera.WorldToScreenPoint(focus),
                canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var p);
            var r=root.rect;
            float top=r.yMax-394, bottom=r.yMin+424;
            float l=Mathf.Clamp(p.x-radius,r.xMin,r.xMax), right=Mathf.Clamp(p.x+radius,r.xMin,r.xMax);
            float low=Mathf.Clamp(p.y-radius,bottom,top), high=Mathf.Clamp(p.y+radius,bottom,top);
            Dim(0,r.xMin,bottom,l,top);
            Dim(1,right,bottom,r.xMax,top);
            Dim(2,l,bottom,right,low);
            Dim(3,l,high,right,top);
            void Dim(int i,float x,float y,float x2,float y2)
            {
                var img=shade[i];
                img.enabled=x2>x && y2>y;
                img.rectTransform.anchoredPosition=new Vector2((x+x2)*.5f,(y+y2)*.5f)-r.center;
                img.rectTransform.sizeDelta=new Vector2(x2-x,y2-y);
            }
        }
    }
}
