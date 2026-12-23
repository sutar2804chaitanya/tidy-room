using System;
using System.Collections;
using System.Linq;
using System.Text;
using TMPro;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using static TidyRoom.UI.RoomArt;

namespace TidyRoom.UI
{
    public partial class MainMenuUI
    {
        [Serializable] class Submission { public string token, invite; public int score; }
        [Serializable] class Standing { public string name; public int score, place, mine, streak; }
        [Serializable] class Rankings
        {
            public string name, code, message;
            public int coins, worldRank, friendRank;
            public Standing[] world, friends;
        }

        GameObject boardPanel;
        Rankings rankings;
        TMP_Text status, personal, codeLabel;
        TMP_InputField input;
        readonly TMP_Text[] rows=new TMP_Text[5];
        Button sync, copy, add;
        TMP_Text boardHeading, boardHint;
        bool worldwide, busy;
        int points;

        static string Endpoint()
        {
#if UNITY_EDITOR
            if(Environment.GetEnvironmentVariable("TIDY_LOCAL_BOARD")=="1") return "http://127.0.0.1:8787/board";
#endif
            var config=Resources.Load<TextAsset>("Tidy/LeaderboardUrl");
            if(config && Uri.TryCreate(config.text.Trim(),UriKind.Absolute,out var url)
                && url.Scheme=="https") return url.AbsoluteUri;
            return null;
        }

        void OpenBoard(bool world)
        {
            var pm=ProgressionManager.Instance;
            points=rooms.Rooms.Sum(room=>Mathf.Clamp(pm.Data.levelProgress
                .Find(p=>p.completed && p.levelId==room.levelId)?.bestScore ?? 0,0,100));
            if(!boardPanel)
            {
                var page=MakeTabPage("Leaderboard",out boardPanel);
                boardHeading=Text(page,"",0,615,858,123,75,Ink);
                boardHint=Text(page,"",0,505,864,88,40,Ink);
                for(int i=0;i<5;i++)
                {
                    var strip=Pic(page,"round",0,386-97*i,835,86,i%2==0?Blush:Cream);
                    rows[i]=Text(strip.transform,"",0,0,790,80,42,Ink);
                }
                personal=Text(page,"",0,-111,857,86,47,Green);
                codeLabel=Text(page,"",0,-208,842,81,40,Ink);
                copy=ActionButton(page,"CopyCode","Copy invite code",-211,-316,402,116,Honey,()=>{
                    GUIUtility.systemCopyBuffer=rankings.code;
                    status.text="Code copied. Send it to a friend.";
                },39);
                sync=ActionButton(page,"SyncBoard","Join",211,-316,402,116,Mint,()=>StartCoroutine(SyncBoard("")),40);
                var field=Pic(page,"round",-211,-454,402,110,Color.white);
                field.name="FriendCode";
                field.raycastTarget=true;
                var value=Text(field.transform,"",0,0,370,94,44,Ink);
                var hint=Text(field.transform,"Friend code",0,0,370,94,38,Ink);
                input=field.gameObject.AddComponent<TMP_InputField>();
                input.textViewport=field.rectTransform;
                input.textComponent=value;
                input.placeholder=hint;
                input.targetGraphic=field;
                input.characterLimit=8;
                input.characterValidation=TMP_InputField.CharacterValidation.Alphanumeric;
                add=ActionButton(page,"AddFriend","Add friend",211,-454,402,116,Honey,()=>{
                    string code=input.text.Trim().ToUpperInvariant();
                    if(code.Length!=8 || !code.All(Uri.IsHexDigit)) status.text="Enter an 8-digit code using 0-9 and A-F.";
                    else StartCoroutine(SyncBoard(code));
                },40);
                status=Text(page,"",0,-581,863,127,38,Ink);
                if(Endpoint()==null)
                {
                    foreach(var control in new Component[]{copy,sync,add,input,codeLabel})
                        control.gameObject.SetActive(false);
                    ActionButton(page,"BoardMissions","Weekly missions",0,-364,633,140,Honey,()=>{
                        GoHome();
                        OpenMissions();
                    },48);
                }
            }
            bool entering=!boardPanel.activeSelf || rankings==null;
            SelectTab(world?3:2);
            ShowBoard(world);
            if(!busy)
            {
                status.text=Endpoint()==null?"Online rankings are unavailable in this version.":
                    rankings==null?"Join to share your score under a generated name.":
                    world?"Tied scores share the same rank.":"Both open Friends daily (UTC) to grow a shared streak.";
                if(entering && !string.IsNullOrEmpty(pm.Data.boardToken) && Endpoint()!=null)
                    StartCoroutine(SyncBoard(""));
            }
        }


        static string Days(int count) => count==1?"1 day":$"{count} days";

        void ShowBoard(bool world)
        {
            worldwide=world;
            boardHeading.text=world?"WORLD RANKINGS":"FRIENDS";
            boardHint.text=world?"Best score per room added together":"Compare scores and build shared streaks";
            foreach(var control in new Component[]{copy,add,input,codeLabel})
                control.gameObject.SetActive(!world && Endpoint()!=null);
            Place(sync.transform,world?0:211,-316,402,116);
            if(world && rankings!=null)
                status.text="Your best room scores count. Coins do not affect rank.";
            var list=world?rankings?.world:rankings?.friends;
            for(int i=0;i<rows.Length;i++)
            {
                var row=list!=null && i<list.Length?list[i]:null;
                rows[i].text=row==null?"":$"{row.place}       {(row.mine==1?"You":row.name)}       {row.score} pts";
                if(!world && row!=null && row.mine==0)
                    rows[i].text+=row.streak>0?$"      {Days(row.streak)} together":"      No streak";
                rows[i].color=row?.mine==1?Green:Ink;
            }
            if(list==null)
            {
                var data=ProgressionManager.Instance.Data;
                rows[0].text=$"Your score    {points} / 2400";
                rows[1].text=$"Daily streak    {Days(data.dailyStreak)}";
                rows[2].text=$"Best streak    {Days(data.bestStreak)}";
                rows[3].text=$"Tomorrow's bonus    +{ProgressionManager.LoginBonus(data.dailyStreak+1)} coins";
                rows[4].text=world?"Compare your score worldwide":"Check in together to grow a streak";
            }
            else if(!world && list.Length==1) rows[2].text="Share your code to play with friends.";
            personal.text=rankings==null?"Play rooms to improve your score":
                $"{rankings.name}     Rank {(world?rankings.worldRank:rankings.friendRank)}     {points} pts";
            codeLabel.text=rankings==null?"First invite gives both players 25 coins":
                $"Code   {rankings.code}      Invite coins   {rankings.coins}/250";
            sync.GetComponentInChildren<TMP_Text>().text=rankings==null?"Join":"Refresh";
            sync.interactable=!busy && Endpoint()!=null;
            copy.interactable=add.interactable=input.interactable=!busy && rankings!=null;
            foreach(var b in new[]{sync,copy,add}) b.transform.Find("ButtonFace").GetComponent<Image>().color=
                !b.interactable?Blush:b==sync?Mint:Honey;
        }

        IEnumerator SyncBoard(string invite)
        {
            if(busy || Endpoint()==null) yield break;
            var pm=ProgressionManager.Instance;
            var data=pm.Data;
            if(string.IsNullOrEmpty(data.boardToken))
            {
                data.boardToken=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");
                pm.SaveProgress();
            }
            busy=true;
            ShowBoard(worldwide);
            status.text="Updating scores...";
            try
            {
                var request=new Submission{token=data.boardToken,score=points,invite=invite};
                using var web=new UnityWebRequest(Endpoint(),"POST");
                web.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(request)));
                web.downloadHandler=new DownloadHandlerBuffer();
                web.SetRequestHeader("Content-Type","application/json");
                web.timeout=8;
                yield return web.SendWebRequest();
                status.text="Offline. Scores may be out of date. Try again later.";
                if(web.result!=UnityWebRequest.Result.Success || pm.Data!=data) yield break;
                var result=JsonUtility.FromJson<Rankings>(web.downloadHandler.text);
                if(result?.friends==null || result.world==null || string.IsNullOrEmpty(result.code)
                    || result.coins<0 || result.coins>250) yield break;
                rankings=result;
                int earned=Math.Max(0,result.coins-data.inviteCoinsReceived);
                if(earned>0)
                {
                    data.coins+=earned;
                    data.inviteCoinsReceived=result.coins;
                    pm.SaveProgress();
                    RefreshUI();
                }
                status.text=earned>0?$"Invite bonus! +{earned} coins":!string.IsNullOrEmpty(result.message)?
                    result.message:"Both open this board daily (UTC) to grow a shared streak.";
                if(invite!="") input.text="";
            }
            finally
            {
                busy=false;
                if(boardPanel) ShowBoard(worldwide);
            }
        }
    }
}
