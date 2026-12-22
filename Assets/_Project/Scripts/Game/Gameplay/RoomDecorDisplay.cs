using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    [Serializable]
    public class RoomDecorVisual
    {
        public string decorId;
        public string displayName;
        public Vector2 position;
        public Vector2 size = new Vector2(1.0f, 1.0f);
        public Color placeholderColor = new Color(0.95f, 0.85f, 0.35f);
        public Sprite sprite;
    }

    /// <summary>
    /// Spawns unlocked cosmetic decorations bought in DecorShopUI inside the room.
    /// </summary>
    public class RoomDecorDisplay : MonoBehaviour
    {
        [SerializeField] private List<RoomDecorVisual> decorVisuals = new List<RoomDecorVisual>
        {
            new RoomDecorVisual
            {
                decorId = "fairy_lights",
                displayName = "Fairy Lights",
                position = new Vector2(0f, 2.92f),
                size = new Vector2(4.2f, 0.35f),
                placeholderColor = new Color(1.0f, 0.92f, 0.45f)
            },
            new RoomDecorVisual
            {
                decorId = "cozy_rug",
                displayName = "Cozy Rug",
                position = new Vector2(0f, -2.6f),
                size = new Vector2(3.2f, 1.2f),
                placeholderColor = new Color(0.88f, 0.65f, 0.58f, 0.75f)
            },
            new RoomDecorVisual
            {
                decorId = "wall_poster",
                displayName = "Art Poster",
                position = new Vector2(0f, 2.8f),
                size = new Vector2(0.9f, 1.2f),
                placeholderColor = new Color(0.62f, 0.82f, 0.92f)
            }
        };

        private void Start()
        {
            RefreshDecor();
        }

        public void RefreshDecor()
        {
            if (ProgressionManager.Instance == null) return;
            List<string> equipped = ProgressionManager.Instance.Data.equippedDecorIds;
            if (equipped == null || equipped.Count == 0) return;
            foreach (RoomDecorVisual visual in decorVisuals)
            {
                if (!equipped.Contains(visual.decorId)) continue;

                GameObject go = new GameObject($"Decor_{visual.decorId}");
                go.transform.SetParent(transform);
                go.transform.position = new Vector3(visual.position.x, visual.position.y, 0.5f);
                go.transform.localScale = new Vector3(visual.size.x, visual.size.y, 1f);

                if (visual.decorId == "fairy_lights")
                {
                    go.transform.localScale=Vector3.one;
                    for(int i=-8;i<=8;i++)
                    {
                        var bulb=new GameObject("Bulb").AddComponent<SpriteRenderer>();
                        bulb.transform.SetParent(go.transform,false);
                        bulb.transform.localPosition=new Vector3(i*.32f, .005f*i*i-.22f,0);
                        bulb.sprite=PlaceholderSpriteFactory.GetCircleSprite();
                        bulb.transform.localScale=Vector3.one*(.16f/bulb.sprite.bounds.size.x);
                        bulb.color=i%2==0?new Color(1,.94f,.37f):new Color(1,.67f,.58f);
                        bulb.sortingOrder=-4;
                    }
                    continue;
                }
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = visual.sprite != null ? visual.sprite : PlaceholderSpriteFactory.GetSquareSprite();
                sr.color = visual.sprite != null ? Color.white : visual.placeholderColor;
                sr.sortingOrder = -5;
                if(visual.decorId=="cozy_rug") sr.sprite=PlaceholderSpriteFactory.GetCircleSprite();
                if(visual.decorId=="wall_poster")
                {
                    var star=new GameObject("Star").AddComponent<SpriteRenderer>();
                    star.transform.SetParent(go.transform,false);
                    star.sprite=PlaceholderSpriteFactory.GetSparkleSprite();
                    star.color=new Color(1f,.86f,.25f);
                    star.sortingOrder=-4;
                }
            }
        }
    }
}
