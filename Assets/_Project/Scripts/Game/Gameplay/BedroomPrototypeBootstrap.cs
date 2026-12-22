using System.Collections.Generic;
using Core.DragDrop;
using Core.Services;
using TidyRoom.Data;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Phase 3 Playable Prototype:
    /// Builds a complete 8-item messy Bedroom with placeholder art, drop zones,
    /// drag & drop, snapping, rotation button, progress counter, and win message.
    /// Just attach this script to an empty GameObject in a 2D scene and press Play!
    /// </summary>
    public class BedroomPrototypeBootstrap : MonoBehaviour
    {
        private readonly List<DraggableItem2D> spawnedItems = new List<DraggableItem2D>();
        private DraggableItem2D selectedItem;
        private IAnalyticsService analytics;
        private int placedCount;
        private bool levelComplete;
        private string statusMessage = "Drag items to their matching zone!";

        private void Start()
        {
            analytics = new MockAnalyticsService();
            analytics.LogLevelStart("bedroom_01_prototype");

            SetupCamera();
            CreateDropZones();
            CreateEightBedroomItems();
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = new Color(0.97f, 0.94f, 0.89f); // Warm cozy cream
            cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        private void CreateDropZones()
        {
            // Portrait-friendly layout (roughly x: -2.5 to +2.5, y: -4.2 to +4.2)
            SpawnZone("wardrobe", "Wardrobe\n(Clothes)", new Vector2(-1.6f, 2.8f), new Vector2(2.2f, 1.8f), new Color(0.65f, 0.78f, 0.95f, 0.45f));
            SpawnZone("bookshelf", "Bookshelf\n(Books)", new Vector2(1.6f, 2.8f), new Vector2(2.2f, 1.8f), new Color(0.92f, 0.80f, 0.60f, 0.45f));
            SpawnZone("desk_left", "Desk Left\n(Pens - Clue!)", new Vector2(-1.6f, 0.6f), new Vector2(2.0f, 1.3f), new Color(0.75f, 0.90f, 0.75f, 0.45f));
            SpawnZone("toy_box", "Toy Box\n(Toys)", new Vector2(1.6f, 0.6f), new Vector2(2.0f, 1.3f), new Color(0.98f, 0.82f, 0.65f, 0.45f));
            SpawnZone("bed", "Bed\n(Pillow/Throw)", new Vector2(-0.8f, -1.6f), new Vector2(2.6f, 1.5f), new Color(0.88f, 0.78f, 0.95f, 0.45f));
            SpawnZone("dustbin", "Dustbin\n(Trash)", new Vector2(2.0f, -1.6f), new Vector2(1.3f, 1.4f), new Color(0.75f, 0.75f, 0.78f, 0.50f));
        }

        private void CreateEightBedroomItems()
        {
            // 8 messy bedroom items scattered near the bottom/floor area
            SpawnItem("shirt_blue", "Shirt", new Vector2(-2.1f, -3.5f), new Vector2(1.0f, 0.85f), new Color(0.28f, 0.55f, 0.90f), 15f, new List<string> { "wardrobe" });
            SpawnItem("jeans", "Jeans", new Vector2(-1.0f, -3.8f), new Vector2(0.85f, 1.05f), new Color(0.20f, 0.35f, 0.65f), -20f, new List<string> { "wardrobe" });
            SpawnItem("book_red", "Sketchbook", new Vector2(0.1f, -3.4f), new Vector2(0.85f, 1.0f), new Color(0.88f, 0.32f, 0.32f), 25f, new List<string> { "bookshelf", "bed" });
            SpawnItem("book_green", "Novel", new Vector2(1.1f, -3.9f), new Vector2(0.75f, 0.95f), new Color(0.30f, 0.70f, 0.45f), -12f, new List<string> { "bookshelf" });
            SpawnItem("pens", "Pens", new Vector2(2.1f, -3.4f), new Vector2(0.65f, 0.90f), new Color(0.95f, 0.78f, 0.20f), 30f, new List<string> { "desk_left" });
            SpawnItem("plushie", "Teddy", new Vector2(-1.8f, -4.5f), new Vector2(0.90f, 0.90f), new Color(0.82f, 0.52f, 0.32f), -15f, new List<string> { "toy_box", "bed" });
            SpawnItem("pillow", "Pillow", new Vector2(-0.3f, -4.5f), new Vector2(1.1f, 0.75f), new Color(0.78f, 0.58f, 0.92f), 10f, new List<string> { "bed" });
            SpawnItem("paper_ball", "Paper Trash", new Vector2(1.5f, -4.5f), new Vector2(0.65f, 0.65f), new Color(0.85f, 0.85f, 0.82f), 40f, new List<string> { "dustbin" });
        }

        private void SpawnZone(string id, string label, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject($"Zone_{id}");
            go.transform.position = new Vector3(pos.x, pos.y, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderSpriteFactory.GetSquareSprite();
            sr.sortingOrder = 0;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            DropZone2D zone = go.AddComponent<DropZone2D>();
            zone.Configure(id, label, size, color, sr);
        }

        private void SpawnItem(string id, string displayName, Vector2 startPos, Vector2 size, Color color, float rotZ, List<string> validZones)
        {
            GameObject go = new GameObject($"Item_{id}");
            go.transform.position = new Vector3(startPos.x, startPos.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderSpriteFactory.GetSquareSprite();
            sr.color = color;
            sr.sortingOrder = 10;

            go.AddComponent<BoxCollider2D>();

            DraggableItem2D item = go.AddComponent<DraggableItem2D>();
            item.Initialize(id, displayName, validZones, true);
            item.OnSelected += HandleItemSelected;
            item.OnPlaced += HandleItemPlaced;
            item.OnRejected += HandleItemRejected;

            spawnedItems.Add(item);
        }

        private void HandleItemSelected(DraggableItem2D item)
        {
            selectedItem = item;
            statusMessage = $"Selected: {item.displayName}";
        }

        private void HandleItemPlaced(DraggableItem2D item, DropZone2D zone)
        {
            placedCount++;
            statusMessage = $"Nice! {item.displayName} placed in {zone.zoneId}.";

            if (placedCount >= spawnedItems.Count)
            {
                levelComplete = true;
                statusMessage = "Room Tidy! All 8 items organized!";
                analytics.LogLevelComplete("bedroom_01_prototype", 3, 100);
            }
        }

        private void HandleItemRejected(DraggableItem2D item)
        {
            statusMessage = $"Try a different spot for {item.displayName}.";
        }

        /// <summary>
        /// Simple prototype HUD so you can test immediately with zero Canvas setup.
        /// </summary>
        private void OnGUI()
        {
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            titleStyle.normal.textColor = new Color(0.22f, 0.18f, 0.15f);

            GUIStyle infoStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter
            };
            infoStyle.normal.textColor = new Color(0.32f, 0.28f, 0.25f);

            GUI.Label(new Rect(0, 12, Screen.width, 36), $"Maya's Bedroom  |  {placedCount} / {spawnedItems.Count}", titleStyle);
            GUI.Label(new Rect(0, 48, Screen.width, 28), statusMessage, infoStyle);

            // Rotate button for the currently selected item
            if (selectedItem != null && !selectedItem.IsPlaced)
            {
                if (GUI.Button(new Rect(Screen.width * 0.5f - 85, Screen.height - 85, 170, 55), "Rotate 90°"))
                {
                    selectedItem.Rotate90();
                }
            }

            if (levelComplete)
            {
                if (GUI.Button(new Rect(Screen.width * 0.5f - 100, Screen.height * 0.5f - 30, 200, 60), "Play Again"))
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene(
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
                    );
                }
            }
        }
    }
}
