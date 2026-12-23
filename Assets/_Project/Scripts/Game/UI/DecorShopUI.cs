using System;
using System.Collections.Generic;
using TMPro;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.UI;
using static TidyRoom.UI.RoomArt;

namespace TidyRoom.UI
{
    [Serializable]
    public class DecorShopEntry
    {
        public string decorId;
        public string displayName;
        public int coinCost = 50;
    }

    /// <summary>
    /// Simple cosmetic Decoration Shop using coins saved in ProgressionManager.
    /// </summary>
    public class DecorShopUI : MonoBehaviour
    {
        [SerializeField] private List<DecorShopEntry> catalog = new List<DecorShopEntry>();
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text feedbackText;

        readonly Button[] buy = new Button[6];
        readonly Image[] prices = new Image[6];
        readonly Image[] face = new Image[6];
        readonly Image[] check = new Image[6];

        void OnEnable()
        {
            if (!buy[0]) StyleShop();
            RefreshCoins();
            SetFeedback("Move your decor once the room is tidy.");
        }

        void StyleShop()
        {
            catalog.Add(new DecorShopEntry{decorId="reading_chair",displayName="Reading Chair",coinCost=100});
            catalog.Add(new DecorShopEntry{decorId="flower_table",displayName="Daisy Table",coinCost=80});
            catalog.Add(new DecorShopEntry{decorId="reading_lamp",displayName="Sunset Lamp",coinCost=60});
            Wallpaper(transform);
            Heading(transform.Find("ShopTitle").GetComponent<TMP_Text>(),Sticker.Shop,"ROOM SHOP",842);
            var purse=Pic(transform,"round",0,677,357,102,Cream);
            Badge(purse.transform,Sticker.Coin,-105,0,102);
            coinsText.transform.SetParent(purse.transform,false);
            FitLabel(coinsText,40,0,207,84,54);
            var ids=new[]{"BuyFairyLights","BuyCozyRug","BuyWallPoster","BuyChair","BuyTable","BuyLamp"};
            for(int i=0;i<buy.Length;i++)
            {
                int index=i;
                var tile=Card(transform,i%2==0?-247:247,400-412*(i/2),464,386,Cream);
                if(i%3==0) Tape(tile,88,186,-10);
                if(i==0)
                {
                    for(int j=-2;j<=2;j++)
                    {
                        float y=63+8*j*j;
                        if(j<2)
                        {
                            var wire=Pic(tile,"round",j*70+35,y+54+8*j,85,8,Ink);
                            wire.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(8*(2*j+1),70)*Mathf.Rad2Deg);
                        }
                        Badge(tile,Sticker.Bulb,j*70,y,110);
                    }
                }
                else Art(tile,RoomSprites.Get((Prop)((int)Prop.Rug+i-1)),0,76,236,199);
                Text(tile,catalog[i].displayName,0,-34,410,79,45,Ink);
                check[i]=Pic(tile,"dot",-169,127,71,71,Green);
                Pic(check[i].transform,"check",0,1,59,59,Color.white);
                if(i<3)
                {
                    buy[i]=transform.Find(ids[i]).GetComponent<Button>();
                    buy[i].transform.SetParent(tile,false);
                    Dress(buy[i],"",0,-119,348,106,Honey);
                }
                else buy[i]=ActionButton(tile,ids[i],"",0,-119,348,106,Honey,()=>BuyDecorByIndex(index));
                face[i]=buy[i].transform.Find("ButtonFace").GetComponent<Image>();
                prices[i]=Badge(buy[i].transform,Sticker.Coin,-82,5,78);
            }
            FitLabel(feedbackText,0,-700,976,113,41);
            Existing(transform,"ShopBackBtn","Back",0,-847,547,142,Green,54);
        }

        public void RefreshCoins()
        {
            if (!ProgressionManager.Instance) return;
            var d=ProgressionManager.Instance.Data;
            coinsText.text=d.coins.ToString();
            if (!buy[0]) return;
            for(int i=0;i<buy.Length;i++)
            {
                var entry=catalog[i];
                bool owned=d.unlockedDecorIds.Contains(entry.decorId);
                bool active=d.equippedDecorIds.Contains(entry.decorId);
                face[i].color=active?Mint:owned?Lilac:d.coins>=entry.coinCost?Honey:Blush;
                var text=buy[i].GetComponentInChildren<TMP_Text>();
                text.text=active?"Put away":owned?"Display":entry.coinCost.ToString();
                Place(text.transform,owned?0:36,5,owned?311:131,84);
                prices[i].enabled=!owned;
                check[i].gameObject.SetActive(active);
            }
        }

        public void BuyDecorByIndex(int index)
        {
            if (catalog == null || index < 0 || index >= catalog.Count) return;
            if (ProgressionManager.Instance == null) return;

            DecorShopEntry entry = catalog[index];
            if (ProgressionManager.Instance.Data.unlockedDecorIds.Contains(entry.decorId))
            {
                bool equipped = ProgressionManager.Instance.ToggleEquipDecor(entry.decorId);
                RefreshCoins();
                SetFeedback(equipped ? $"{entry.displayName} equipped!" : $"{entry.displayName} unequipped.");
                return;
            }

            if (ProgressionManager.Instance.TryUnlockDecor(entry.decorId, entry.coinCost))
            {
                ProgressionManager.Instance.ToggleEquipDecor(entry.decorId);
                RefreshCoins();
                SetFeedback($"{entry.displayName} added to your rooms!");
                Core.Services.HapticManager.LightImpact();
            }
            else
            {
                SetFeedback("Not enough coins yet. Tidy more rooms!");
                if (shake!=null) StopCoroutine(shake);
                shake=StartCoroutine(ShakePurse());
            }
        }

        Coroutine shake;
        System.Collections.IEnumerator ShakePurse()
        {
            var purse=(RectTransform)coinsText.transform.parent;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime*3.7f)
            {
                purse.anchoredPosition=new Vector2(19*Mathf.Sin(6*Mathf.PI*t)*(1-t),677);
                yield return null;
            }
            purse.anchoredPosition=new Vector2(0,677);
            shake=null;
        }

        void OnDisable()
        {
            if (shake!=null && coinsText)
                ((RectTransform)coinsText.transform.parent).anchoredPosition=new Vector2(0,677);
            shake=null;
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }
    }
}
