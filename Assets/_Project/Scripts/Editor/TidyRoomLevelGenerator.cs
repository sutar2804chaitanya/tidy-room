using System.Collections.Generic;
using System.IO;
using TidyRoom.Data;
using UnityEditor;
using UnityEngine;

namespace TidyRoom.Editor
{
    /// <summary>
    /// Non-destructive Unity Editor generator for 24 progressive LevelData assets
    /// across 8 environments (3 tiers per room, 8 to 20 items, rising difficulty).
    /// </summary>
    public static class TidyRoomLevelGenerator
    {
        private const string OutputFolder = "Assets/_Project/ScriptableObjects/Levels";

        [MenuItem("Tidy Room/Generate All 24 Levels")]
        public static void GenerateAllLevels()
        {
            EnsureFolder(OutputFolder);
            SliceAllItemSheets();
            ChapterRooms.ImportFrames();

            // 8 environments x 3 progressive tiers = 24 levels (8 -> 20 items)
            BuildRoomTiers(RoomType.Bedroom, "Bedroom", "Maya", "room_bedroom.jpg", new Color(0.97f, 0.94f, 0.89f), 1,
                BedroomZones(), BedroomTierItems(), BedroomClues(), "maya_ticket", "Concert Ticket",
                "Maya kept a ticket from her first art gallery opening!");

            BuildRoomTiers(RoomType.Kitchen, "Kitchen", "Chef Leo", "room_kitchen.jpg", new Color(0.95f, 0.97f, 0.92f), 4,
                KitchenZones(), KitchenTierItems(), KitchenClues(), "leo_recipe", "Grandma's Recipe",
                "Leo's secret soup recipe has a handwritten note from his grandma.");

            BuildRoomTiers(RoomType.Bathroom, "Bathroom", "Nora", "room_bathroom.jpg", new Color(0.90f, 0.96f, 0.98f), 7,
                BathroomZones(), BathroomTierItems(), BathroomClues(), "nora_postcard", "Seaside Postcard",
                "Nora dreams of opening a seaside wellness retreat.");

            BuildRoomTiers(RoomType.LivingRoom, "Living Room", "Sam", "room_living.jpg", new Color(0.96f, 0.93f, 0.88f), 10,
                LivingZones(), LivingTierItems(), LivingClues(), "sam_polaroid", "Family Polaroid",
                "Sam's favorite polaroid from last summer's road trip.");

            BuildRoomTiers(RoomType.Office, "Home Office", "Alex", "room_office.jpg", new Color(0.93f, 0.94f, 0.96f), 13,
                OfficeZones(), OfficeTierItems(), OfficeClues(), "alex_letter", "Acceptance Letter",
                "Alex finally got approved for the design fellowship!");

            BuildRoomTiers(RoomType.KidsRoom, "Kids' Room", "Timmy", "room_kids.jpg", new Color(0.99f, 0.95f, 0.92f), 16,
                KidsZones(), KidsTierItems(), KidsClues(), "timmy_drawing", "Crayon Rocket",
                "Timmy drew a rocket ship for his whole family!");

            BuildRoomTiers(RoomType.ArtStudio, "Art Studio", "Elena", "room_studio.jpg", new Color(0.99f, 0.93f, 0.86f), 19,
                StudioZones(), StudioTierItems(), StudioClues(), "elena_badge", "Gallery Pass",
                "Elena's VIP pass from her first solo exhibition!");

            BuildRoomTiers(RoomType.Greenhouse, "Sunroom", "Grandpa Gus", "room_greenhouse.jpg", new Color(0.91f, 0.96f, 0.89f), 22,
                GreenhouseZones(), GreenhouseTierItems(), GreenhouseClues(), "gus_seeds", "Golden Sunflowers",
                "Gus saved prize-winning sunflower seeds from 1998!");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TidyRoom] Generated 24 progressive LevelData assets in " + OutputFolder);
        }

        private static void BuildRoomTiers(
            RoomType roomType, string roomTitle, string owner, string bgFile, Color bgColor, int startNum,
            List<DropZoneData> zones, List<RoomItemData> basePool, List<ClueEntry> clues,
            string hiddenId, string hiddenName, string hiddenSnippet)
        {
            int[] itemCounts = { 8, 11, 14 };
            int[] stainCounts = { 1, 2, 3 };
            string[] tierNames = { "Morning", "Busy", "Grand" };
            string[] tierPrefixes = { "", "Spare ", "Extra " };

            for (int t = 0; t < 3; t++)
            {
                int[] order = {1,13,16, 2,7,17, 3,6,22, 4,19,23, 9,11,20, 5,8,18, 10,12,21, 14,15,24};
                int num = order[startNum + t - 1];
                string fileName = $"Level_{num:00}.asset";
                string original = $"{OutputFolder}/Level_{startNum+t:00}_{roomType}.asset";
                if (AssetDatabase.LoadAssetAtPath<LevelData>(original) != null)
                {
                    string error = AssetDatabase.MoveAsset(original, $"{OutputFolder}/{fileName}");
                    if (!string.IsNullOrEmpty(error)) throw new System.Exception(error);
                }
                LevelData level = CreateOrLoadAsset(fileName);

                // Keep the hand-authored room notes and matching keepsake when tuning a level.
                var notes = level.clues;
                var tunedZones = level.zones;
                var marks = level.stains;
                var keepsake = level.items?.Find(item => item.isHiddenStoryItem);
                level.levelId = $"level_{num:00}_{roomType.ToString().ToLowerInvariant()}";
                level.levelTitle = num <= 5 ? roomTitle : $"{tierNames[t]} {roomTitle}";
                level.chapterName = GetChapterName(num);
                level.difficultyLabel = t == 0 ? "Easy" : (t == 1 ? "Medium" : "Hard");
                level.mechanicTag = GetMechanicTag(roomType, t);
                level.characterName = owner;
                level.roomType = roomType;
                level.timedModeSeconds = 150f;
                level.coinReward = 45 + num * 5;
                level.roomBackgroundColor = bgColor;

                // Preserve manual sprite edits if already assigned
                if (level.backgroundMessy == null)
                {
                    level.backgroundMessy = LoadSpriteAt($"Assets/_Project/Art/Rooms/{bgFile}");
                }
                if (level.backgroundClean == null)
                {
                    level.backgroundClean = level.backgroundMessy;
                }

                level.clues = new List<ClueEntry>(clues);
                level.zones = CloneZones(zones, snapScale: t == 2 ? 0.88f : 1.0f);

                if (num == 3) stainCounts[t] = 3;
                level.stains = new List<StainData>();
                for (int s = 0; s < stainCounts[t]; s++)
                {
                    float sx = -1.2f + s * 1.2f;
                    float sy = -1.05f - (s % 2) * 0.45f;
                    level.stains.Add(Stain($"stain_{num}_{s}", sx, sy, 0.95f, 0.78f, new Color(0.45f, 0.32f, 0.22f, 0.80f)));
                }

                level.items = new List<RoomItemData>();
                int targetItems = itemCounts[t]; // Exact GAME_SPEC.md: 8 / 11 / 14 items
                int cols = 5;
                for (int i = 0; i < targetItems; i++)
                {
                    RoomItemData template = basePool[i % basePool.Count];
                    int repeatCycle = i / basePool.Count;
                    int col = i % cols;
                    int row = i / cols;
                    float px = -1.96f + col * 0.98f;
                    float py = -1.85f - row * 0.62f;

                    string suffix = repeatCycle > 0 ? $"_v{repeatCycle}" : "";
                    string prefix = repeatCycle > 0 && repeatCycle < tierPrefixes.Length ? tierPrefixes[repeatCycle] : "";
                    level.items.Add(new RoomItemData
                    {
                        itemId = template.itemId + suffix,
                        displayName = prefix + template.displayName,
                        category = template.category,
                        sprite = template.sprite,
                        placeholderColor = template.placeholderColor,
                        startPosition = new Vector2(px, py),
                        itemSize = template.itemSize * (repeatCycle > 0 ? 0.92f : 1f),
                        startRotationZ = ((i * 19) % 44) - 22f,
                        allowRotation = roomType == RoomType.LivingRoom && template.itemId == "remote",
                        isHiddenStoryItem = false,
                        validZoneIds = new List<string>(template.validZoneIds)
                    });
                }

                level.items.Add(HiddenItem($"{hiddenId}_{num}", hiddenName, 1.9f - t * .45f, 2.12f, new Color(0.98f, 0.86f, 0.35f), hiddenSnippet));
                ChapterRooms.Apply(level,num);
                if (notes != null && notes.Count > 0 && notes.TrueForAll(note => level.items.Exists(item =>
                    item.itemId == note.targetItemId && item.validZoneIds.Contains(note.preferredZoneId))))
                    level.clues = notes;
                if (keepsake != null)
                {
                    var memory = level.items.Find(item => item.isHiddenStoryItem);
                    memory.startPosition = keepsake.startPosition;
                    memory.displayName = keepsake.displayName;
                    memory.storySnippet = keepsake.storySnippet;
                }
                if (tunedZones != null && tunedZones.Count > 0 &&
                    level.items.TrueForAll(i=>i.validZoneIds.TrueForAll(id=>tunedZones.Exists(z=>z.zoneId==id))))
                    level.zones=tunedZones;
                if (marks!=null && marks.Count==level.stains.Count) level.stains=marks;
                ApplyFurniture(level);
                EditorUtility.SetDirty(level);
            }
        }

        // Shared by regeneration and the in-place migration. Keep unique puzzle pieces,
        // keepsakes, stored items and any duplicate for which real seats exist.
        static void ApplyFurniture(LevelData level)
        {
            if(level.UsesRoomGrid) return;
            if(level.number==10 || level.number==12)
            {
                foreach(var p in level.items)
                {
                    if(p.isHiddenStoryItem || p.category!=ItemCategory.ArtSupplies) continue;
                    if(p.itemId.StartsWith("paint_jars"))
                        p.sprite=LoadSpriteAt("Assets/_Project/Art/Items/paint_row.png");
                    if(p.itemId.StartsWith("brushes"))
                    {
                        p.sprite=LoadSpriteAt("Assets/_Project/Art/Items/brush_jar.png");
                        p.displayName="Brush jar";
                    }
                    p.validZoneIds=new List<string>{p.itemId.StartsWith("canvas")?"easel":"studio_shelf"};
                }
                foreach(var clue in level.clues)
                    if(clue.targetItemId=="brushes")
                    {
                        clue.description="Stand the brush jar with the art supplies.";
                        clue.preferredZoneId="studio_shelf";
                    }
            }
            foreach(var z in level.zones)
            {
                var surface=Core.DragDrop.PlacementGeometry.Lookup(level.number,z.zoneId);
                z.customSlots=new List<ZoneSlotData>();
                if(surface==null || surface.lines.Length==0) continue;
                if(z.behavior==ZoneBehavior.Container) z.behavior=ZoneBehavior.Shelf;
                if(z.zoneId=="studio_shelf" && level.number!=21) z.label="Art supplies";
                foreach(var line in surface.lines)
                {
                    for(int k=0;k<line.count;k++)
                    {
                        float x=line.x+line.Width*(k+.5f);
                        z.customSlots.Add(new ZoneSlotData {
                            bottomCenter=new Vector2(x,line.Height(x)-(line.mounted?line.clearance*.5f:0)),
                            maxSize=new Vector2(line.Width,line.clearance),sortingOrder=line.depth,rotationZ=line.rotation
                        });
                    }
                }
            }
            var used=new Dictionary<string,int>();
            var kept=new List<RoomItemData>();
            foreach(var piece in level.items)
            {
                if(!piece.isHiddenStoryItem)
                {
                    string zone=piece.validZoneIds.Find(id=>(Core.DragDrop.PlacementGeometry.Lookup(level.number,id)?.lines?.Length??0)>0) ?? piece.validZoneIds[0];
                    var surface=Core.DragDrop.PlacementGeometry.Lookup(level.number,zone);
                    if(surface!=null && surface.lines.Length>0)
                    {
                        var art=piece.sprite.name;
                        string key=zone+"/"+art;
                        used.TryGetValue(key,out int n);
                        int capacity=0;
                        foreach(var line in surface.lines) if(line.Allows(art)) capacity+=line.count;
                        if(capacity==0) throw new System.InvalidOperationException(level.name+" missing support for "+key);
                        if(n>=capacity) continue;
                        used[key]=n+1;
                    }
                }
                kept.Add(piece);
            }
            level.items=kept;
        }

        [MenuItem("Tidy Room/Placement/Sync authored furniture")]
        public static void SyncFurniture()
        {
            for(int n=1;n<=24;n++)
            {
                var level=AssetDatabase.LoadAssetAtPath<LevelData>($"{OutputFolder}/Level_{n:00}.asset");
                ApplyFurniture(level);
                EditorUtility.SetDirty(level);
            }
            if(!TidyRoomLevelValidator.ValidateAllLevels()) throw new System.Exception("Furniture validation failed");
            AssetDatabase.SaveAssets();
        }

        private static string GetChapterName(int levelNum)
        {
            if (levelNum <= 4) return "Cozy Home";
            if (levelNum <= 8) return "Busy Family";
            if (levelNum <= 12) return "Creative";
            if (levelNum <= 16) return "Dream Home";
            if (levelNum <= 20) return "Special";
            return "Finale";
        }

        private static string GetMechanicTag(RoomType room, int tier)
        {
            switch (room)
            {
                case RoomType.Bedroom: return tier == 0 ? "Placement" : "Organize";
                case RoomType.Kitchen: return "Sort & Stack";
                case RoomType.Bathroom: return "Scrub";
                case RoomType.LivingRoom: return "Rotate";
                case RoomType.KidsRoom: return "Toys & Hidden";
                case RoomType.Office: return "Stationery";
                case RoomType.ArtStudio: return "Art Supplies";
                case RoomType.Greenhouse: return "Plant & Water";
                default: return "Tidy";
            }
        }

        private static List<DropZoneData> CloneZones(List<DropZoneData> src, float snapScale = 1f)
        {
            var list = new List<DropZoneData>();
            foreach (var z in src)
            {
                list.Add(new DropZoneData
                {
                    zoneId = z.zoneId,
                    label = z.label,
                    position = z.position,
                    size = z.size,
                    placeholderColor = z.placeholderColor,
                    snapRadius = z.snapRadius * snapScale,
                    isDustbin = z.isDustbin,
                    behavior = z.behavior,
                    customSlots = z.customSlots != null ? new List<ZoneSlotData>(z.customSlots) : new List<ZoneSlotData>()
                });
            }
            return list;
        }

        private static void SliceAllItemSheets()
        {
            string itemsOut = "Assets/_Project/Art/Items";
            EnsureFolder(itemsOut);

            SpriteSheetSlicer.SliceSheet4x3("Assets/_Project/Art/Sheets/sheet_1_bedroom_kids.jpg", itemsOut, new[]
            {
                "shirt_blue", "jeans", "sketchbook", "novel",
                "pens", "plushie", "pillow", "paper_ball",
                "maya_ticket", "hoodie", "blocks", "dino_plush"
            });

            SpriteSheetSlicer.SliceSheet4x3("Assets/_Project/Art/Sheets/sheet_2_kitchen_bath.jpg", itemsOut, new[]
            {
                "plate_stack", "spatula", "spice_jar", "pasta_box",
                "milk_carton", "peel_trash", "bath_towel", "toothbrush",
                "lotion", "shampoo", "tissue_trash", "rubber_duck"
            });

            SpriteSheetSlicer.SliceSheet4x3("Assets/_Project/Art/Sheets/sheet_3_living_office.jpg", itemsOut, new[]
            {
                "cushion_1", "throw_blanket", "remote", "potted_plant",
                "snack_wrapper", "laptop", "client_folder", "notebook",
                "stapler", "sticky_trash", "sam_polaroid", "alex_letter"
            });

            SpriteSheetSlicer.SliceSheet4x3("Assets/_Project/Art/Sheets/sheet_4_studio_garden.jpg", itemsOut, new[]
            {
                "canvas", "brushes", "palette", "paint_jars",
                "rag_trash", "terracotta_pot", "watering_can", "seed_packets",
                "sun_hat", "dry_leaves", "ui_dustbin", "ui_hand"
            });

            AssetDatabase.Refresh();
        }

        // --- ROOM DEFINITIONS (Zones with exact per-level shelf slots & behaviors) ---
        private static List<DropZoneData> BedroomZones()
        {
            DropZoneData shelf = Zone("bookshelf", "Bookshelf", 2.48f, 0.50f, 1.15f, 2.2f, new Color(0.92f, 0.80f, 0.60f, 0.08f), false, ZoneBehavior.Shelf);


            return new List<DropZoneData>
            {
                Zone("wardrobe", "Wardrobe", -2.4f, 0.2f, 1.5f, 2.5f, new Color(0.65f, 0.78f, 0.95f, 0.1f), false, ZoneBehavior.Container),
                shelf,
                Zone("desk_left", "Desk Left", -0.8f, 0.3f, 1.4f, 1.2f, new Color(0.75f, 0.90f, 0.75f, 0.1f), false, ZoneBehavior.Surface),
                Zone("toy_box", "Toy Box", 1.4f, -1.3f, 1.6f, 1.2f, new Color(0.98f, 0.82f, 0.65f, 0.1f), false, ZoneBehavior.Container),
                Zone("bed", "Bed", 1.1f, -.4f, 2.0f, 1.5f, new Color(0.88f, 0.78f, 0.95f, 0.1f), false, ZoneBehavior.Surface),
                Zone("dustbin", "Dustbin", -2.0f, -2.0f, 1.1f, 1.1f, new Color(0.75f, 0.75f, 0.78f, 0.2f), true, ZoneBehavior.Container)
            };
        }
        private static List<ClueEntry> BedroomClues() => new List<ClueEntry>
        {
            new ClueEntry { clueId = "maya_left", description = "Maya is left-handed, so she keeps pens on the left side of her desk.", targetItemId = "pens", preferredZoneId = "desk_left" },
            new ClueEntry { clueId = "maya_book", description = "Maya keeps her sketchbook on the bookshelf when done.", targetItemId = "sketchbook", preferredZoneId = "bookshelf" }
        };
        private static List<RoomItemData> BedroomTierItems() => new List<RoomItemData>
        {
            Item("shirt_blue", "Shirt", ItemCategory.Clothes, 0.95f, 0.90f, Color.blue, "wardrobe"),
            Item("jeans", "Jeans", ItemCategory.Clothes, 0.90f, 0.95f, Color.blue, "wardrobe"),
            Item("sketchbook", "Sketchbook", ItemCategory.Books, 0.85f, 0.95f, Color.red, "bookshelf", "bed"),
            Item("novel", "Novel", ItemCategory.Books, 0.80f, 0.90f, Color.green, "bookshelf"),
            Item("pens", "Pens", ItemCategory.Stationery, 0.75f, 0.90f, Color.yellow, "desk_left"),
            Item("plushie", "Teddy", ItemCategory.Toys, 0.90f, 0.90f, Color.yellow, "bed"),
            Item("pillow", "Pillow", ItemCategory.Furniture, 1.0f, 0.80f, Color.magenta, "bed"),
            Item("paper_ball", "Paper Trash", ItemCategory.Trash, 0.70f, 0.70f, Color.gray, "dustbin")
        };

        private static List<DropZoneData> KitchenZones() => new List<DropZoneData>
        {
            Zone("dish_rack", "Dish Rack", .35f, -.12f, 1.8f, 1.4f, Color.cyan, false, ZoneBehavior.Shelf),
            Zone("pantry", "Pantry", 1.7f, 1.2f, 1.8f, 1.5f, Color.yellow, false, ZoneBehavior.Shelf),
            Zone("stove_counter", "Stove", -1.42f, -.25f, 1.8f, 1.3f, Color.red, false, ZoneBehavior.Surface),
            Zone("fridge", "Fridge", 2.32f, -0.5f, 1.6f, 1.8f, Color.cyan, false, ZoneBehavior.Container),
            Zone("dustbin", "Compost", -2.0f, -1.9f, 1.1f, 1.1f, Color.green, true, ZoneBehavior.Container)
        };
        private static List<ClueEntry> KitchenClues() => new List<ClueEntry>
        {
            new ClueEntry { clueId = "leo_spice", description = "Leo keeps his spice jar right next to the stove counter.", targetItemId = "spice_jar", preferredZoneId = "stove_counter" }
        };
        private static List<RoomItemData> KitchenTierItems() => new List<RoomItemData>
        {
            Item("plate_stack", "Plates", ItemCategory.Utensils, 0.95f, 0.95f, Color.white, "dish_rack"),
            Item("spatula", "Spatula", ItemCategory.Utensils, 0.80f, 0.95f, Color.gray, "stove_counter", "dish_rack"),
            Item("spice_jar", "Spice Jar", ItemCategory.Groceries, 0.75f, 0.85f, Color.red, "stove_counter", "pantry"),
            Item("pasta_box", "Pasta Box", ItemCategory.Groceries, 0.85f, 0.95f, Color.yellow, "pantry"),
            Item("milk_carton", "Milk", ItemCategory.Groceries, 0.80f, 1.0f, Color.white, "fridge"),
            Item("peel_trash", "Fruit Peels", ItemCategory.Trash, 0.75f, 0.75f, Color.yellow, "dustbin")
        };

        private static List<DropZoneData> BathroomZones() => new List<DropZoneData>
        {
            Zone("tub", "Tub", -.16f, -2.48f, 1.6f, .65f, Color.blue, false, ZoneBehavior.Surface),
            Zone("towel_rack", "Towel Rack", -2.12f, .76f, 1.6f, 1.5f, Color.cyan, false, ZoneBehavior.Shelf),
            Zone("vanity_shelf", "Shelf", 2.33f, .94f, 1.8f, 1.4f, Color.green, false, ZoneBehavior.Shelf),
            Zone("sink_counter", "Sink", -.1f, -.92f, 2.0f, 1.3f, Color.white, false, ZoneBehavior.Surface),
            Zone("dustbin", "Bin", 1.9f, -1.8f, 1.1f, 1.1f, Color.gray, true, ZoneBehavior.Container)
        };
        private static List<ClueEntry> BathroomClues() => new List<ClueEntry>
        {
            new ClueEntry { clueId = "nora_towel", description = "Nora hangs her bath towel on the heated rack.", targetItemId = "bath_towel", preferredZoneId = "towel_rack" }
        };
        private static List<RoomItemData> BathroomTierItems() => new List<RoomItemData>
        {
            Item("bath_towel", "Bath Towel", ItemCategory.Toiletries, 0.95f, 0.95f, Color.cyan, "towel_rack", "vanity_shelf"),
            Item("toothbrush", "Toothbrush", ItemCategory.Toiletries, 0.75f, 0.90f, Color.green, "sink_counter"),
            Item("lotion", "Lotion", ItemCategory.Toiletries, 0.75f, 0.90f, Color.magenta, "vanity_shelf", "sink_counter"),
            Item("shampoo", "Shampoo", ItemCategory.Toiletries, 0.75f, 0.95f, Color.blue, "vanity_shelf"),
            Item("rubber_duck", "Rubber Duck", ItemCategory.Toys, 0.75f, 0.75f, Color.yellow, "tub"),
            Item("tissue_trash", "Used Tissues", ItemCategory.Trash, 0.70f, 0.70f, Color.white, "dustbin")
        };

        private static List<DropZoneData> LivingZones() => new List<DropZoneData>
        {
            Zone("sofa", "Sofa", 1.36f, -.3f, 2.2f, 1.6f, Color.green, false, ZoneBehavior.Surface),
            Zone("tv_stand", "TV Stand", -1.6f, 0.8f, 1.7f, 1.4f, Color.gray, false, ZoneBehavior.Surface),
            Zone("coffee_table", "Coffee Table", .05f, -1.54f, 2.0f, 1.3f, Color.yellow, false, ZoneBehavior.Surface),
            Zone("decor_shelf", "Decor Shelf", 1.5f, 2.0f, 1.8f, 1.2f, Color.cyan, false, ZoneBehavior.Shelf),
            Zone("dustbin", "Waste Bin", -2.0f, -1.9f, 1.1f, 1.1f, Color.gray, true, ZoneBehavior.Container)
        };
        private static List<ClueEntry> LivingClues() => new List<ClueEntry>
        {
            new ClueEntry { clueId = "sam_remote", description = "Sam keeps the TV remote on the coffee table.", targetItemId = "remote", preferredZoneId = "coffee_table" }
        };
        private static List<RoomItemData> LivingTierItems() => new List<RoomItemData>
        {
            Item("cushion_1", "Cushion", ItemCategory.Decor, 0.95f, 0.90f, Color.yellow, "sofa"),
            Item("throw_blanket", "Blanket", ItemCategory.Clothes, 1.0f, 0.85f, Color.red, "sofa"),
            Item("remote", "TV Remote", ItemCategory.Decor, 0.75f, 0.90f, Color.gray, "coffee_table", "tv_stand"),
            Item("potted_plant", "Succulent", ItemCategory.Decor, 0.85f, 0.95f, Color.green, "decor_shelf", "coffee_table"),
            Item("snack_wrapper", "Wrapper", ItemCategory.Trash, 0.75f, 0.70f, Color.red, "dustbin")
        };

        private static List<DropZoneData> OfficeZones() => new List<DropZoneData>
        {
            Zone("desk_center", "Main Desk", -0.4f, 0.2f, 2.2f, 1.5f, Color.blue, false, ZoneBehavior.Surface),
            Zone("file_cabinet", "Cabinet", 1.8f, 0.2f, 1.5f, 1.6f, Color.gray, false, ZoneBehavior.Container),
            Zone("book_rack", "Shelf", -1.8f, 1.3f, 1.7f, 1.4f, Color.yellow, false, ZoneBehavior.Shelf),
            Zone("dustbin", "Paper Bin", 1.9f, -1.8f, 1.1f, 1.1f, Color.gray, true, ZoneBehavior.Container)
        };
        private static List<ClueEntry> OfficeClues() => new List<ClueEntry>
        {
            new ClueEntry { clueId = "alex_files", description = "Alex archives client folders in the filing cabinet.", targetItemId = "client_folder", preferredZoneId = "file_cabinet" }
        };
        private static List<RoomItemData> OfficeTierItems() => new List<RoomItemData>
        {
            Item("laptop", "Laptop", ItemCategory.Stationery, 1.05f, 0.90f, Color.gray, "desk_center"),
            Item("client_folder", "Client Folder", ItemCategory.Stationery, 0.85f, 0.95f, Color.yellow, "file_cabinet", "desk_center"),
            Item("notebook", "Notebook", ItemCategory.Books, 0.85f, 0.95f, Color.blue, "book_rack", "desk_center"),
            Item("stapler", "Stapler", ItemCategory.Stationery, 0.80f, 0.65f, Color.red, "desk_center"),
            Item("sticky_trash", "Crumpled Notes", ItemCategory.Trash, 0.75f, 0.75f, Color.yellow, "dustbin")
        };

        private static List<DropZoneData> KidsZones() => new List<DropZoneData>
        {
            Zone("block_cubby", "Block Cubby", -1.5f, -.25f, 1.7f, 1.4f, Color.blue, false, ZoneBehavior.Container),
            Zone("toy_box", "Toy Box", .85f, -.2f, 1.7f, 1.4f, Color.yellow, false, ZoneBehavior.Container),
            Zone("story_shelf", "Story Shelf", 1.92f, 1.28f, 1.8f, 1.3f, Color.magenta, false, ZoneBehavior.Shelf),
            Zone("clothes_basket", "Clothes Basket", 1.65f, -.55f, 1.7f, 1.3f, Color.green, false, ZoneBehavior.Container),
            Zone("dustbin", "Trash Bin", 1.9f, -1.8f, 1.1f, 1.1f, Color.gray, true, ZoneBehavior.Container)
        };
        private static List<ClueEntry> KidsClues() => new List<ClueEntry>
        {
            new ClueEntry { clueId = "timmy_blocks", description = "Timmy puts wooden blocks in the left cubby.", targetItemId = "blocks", preferredZoneId = "block_cubby" }
        };
        private static List<RoomItemData> KidsTierItems() => new List<RoomItemData>
        {
            Item("blocks", "Blocks", ItemCategory.Toys, 0.90f, 0.90f, Color.blue, "block_cubby"),
            Item("dino_plush", "Dino Plush", ItemCategory.Toys, 0.95f, 0.95f, Color.green, "toy_box"),
            Item("novel", "Picture Book", ItemCategory.Books, 0.85f, 0.95f, Color.red, "story_shelf"),
            Item("hoodie", "Hoodie", ItemCategory.Clothes, 0.95f, 0.90f, Color.yellow, "clothes_basket"),
            Item("paper_ball", "Paper Trash", ItemCategory.Trash, 0.70f, 0.70f, Color.white, "dustbin")
        };

        private static List<DropZoneData> StudioZones() => new List<DropZoneData>
        {
            Zone("easel", "Easel", -1.3f, 0.6f, 1.8f, 1.8f, Color.yellow, false, ZoneBehavior.Surface),
            Zone("studio_shelf", "Supply Shelf", 1.6f, -0.3f, 1.7f, 1.4f, Color.cyan, false, ZoneBehavior.Shelf),
            Zone("dustbin", "Studio Bin", -2.0f, -1.8f, 1.1f, 1.1f, Color.gray, true, ZoneBehavior.Container)
        };
        private static List<ClueEntry> StudioClues() => new List<ClueEntry>
        {
            new ClueEntry { clueId = "elena_brushes", description = "Stand the brush jar with the art supplies.", targetItemId = "brushes", preferredZoneId = "studio_shelf" }
        };
        private static List<RoomItemData> StudioTierItems() => new List<RoomItemData>
        {
            Item("canvas", "Canvas", ItemCategory.ArtSupplies, 1.05f, 1.0f, Color.cyan, "easel"),
            Item("brushes", "Paintbrushes", ItemCategory.ArtSupplies, 0.80f, 1.0f, Color.yellow, "studio_shelf"),
            Item("palette", "Palette", ItemCategory.ArtSupplies, 0.95f, 0.85f, Color.white, "studio_shelf"),
            Item("paint_jars", "Paint Jars", ItemCategory.ArtSupplies, 0.85f, 0.85f, Color.magenta, "studio_shelf"),
            Item("rag_trash", "Paint Rag", ItemCategory.Trash, 0.75f, 0.70f, Color.gray, "dustbin")
        };

        private static List<DropZoneData> GreenhouseZones() => new List<DropZoneData>
        {
            Zone("plant_shelf", "Plant Shelf", -1.5f, 1.0f, 1.9f, 1.5f, Color.green, false, ZoneBehavior.Shelf),
            Zone("potting_bench", "Potting Bench", 1.4f, 0.6f, 2.0f, 1.5f, Color.yellow, false, ZoneBehavior.Surface),
            Zone("wicker_chair", "Wicker Chair", -1.3f, -0.7f, 1.8f, 1.4f, Color.white, false, ZoneBehavior.Surface),
            Zone("dustbin", "Compost Bin", 1.9f, -1.8f, 1.1f, 1.1f, Color.green, true, ZoneBehavior.Container)
        };
        private static List<ClueEntry> GreenhouseClues() => new List<ClueEntry>
        {
            new ClueEntry { clueId = "gus_can", description = "Gus keeps his watering can on the potting bench.", targetItemId = "watering_can", preferredZoneId = "potting_bench" }
        };
        private static List<RoomItemData> GreenhouseTierItems() => new List<RoomItemData>
        {
            Item("terracotta_pot", "Herb Pot", ItemCategory.Gardening, 0.85f, 0.95f, Color.red, "plant_shelf", "potting_bench"),
            Item("watering_can", "Watering Can", ItemCategory.Gardening, 0.95f, 0.90f, Color.blue, "potting_bench", "plant_shelf"),
            Item("seed_packets", "Seed Packets", ItemCategory.Gardening, 0.80f, 0.90f, Color.yellow, "potting_bench"),
            Item("sun_hat", "Garden Hat", ItemCategory.Clothes, 1.0f, 0.85f, Color.yellow, "wicker_chair"),
            Item("dry_leaves", "Dry Leaves", ItemCategory.Trash, 0.80f, 0.75f, Color.yellow, "dustbin")
        };

        // --- HELPERS ---
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static LevelData CreateOrLoadAsset(string fileName)
        {
            string assetPath = Path.Combine(OutputFolder, fileName).Replace("\\", "/");
            LevelData existing = AssetDatabase.LoadAssetAtPath<LevelData>(assetPath);
            if (existing != null) return existing;

            LevelData asset = ScriptableObject.CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        public static Sprite LoadSpriteAt(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static DropZoneData Zone(string id, string label, float x, float y, float w, float h, Color color, bool isDustbin = false, ZoneBehavior behavior = ZoneBehavior.Surface)
        {
            return new DropZoneData
            {
                zoneId = id,
                label = label,
                position = new Vector2(x, y),
                size = new Vector2(w, h),
                placeholderColor = color,
                snapRadius = 1.6f,
                isDustbin = isDustbin,
                behavior = isDustbin ? ZoneBehavior.Container : behavior
            };
        }

        private static StainData Stain(string id, float x, float y, float w, float h, Color color)
        {
            return new StainData
            {
                stainId = id,
                position = new Vector2(x, y),
                size = new Vector2(w, h),
                placeholderColor = color
            };
        }

        private static RoomItemData Item(string id, string name, ItemCategory cat, float w, float h, Color color, params string[] zones)
        {
            return new RoomItemData
            {
                itemId = id,
                displayName = name,
                category = cat,
                sprite = LoadSpriteAt($"Assets/_Project/Art/Items/{id}.png"),
                itemSize = new Vector2(w, h),
                placeholderColor = color,
                allowRotation = true,
                isHiddenStoryItem = false,
                validZoneIds = new List<string>(zones)
            };
        }

        private static RoomItemData HiddenItem(string id, string name, float x, float y, Color color, string snippet)
        {
            string baseId = id;
            if (baseId.Contains("_"))
            {
                // Ensure sprite lookup uses base asset name
                Sprite s = LoadSpriteAt($"Assets/_Project/Art/Items/{baseId}.png");
                if (s == null) baseId = "maya_ticket";
            }
            return new RoomItemData
            {
                itemId = id,
                displayName = name,
                category = ItemCategory.Decor,
                sprite = LoadSpriteAt($"Assets/_Project/Art/Items/{baseId}.png") ?? LoadSpriteAt("Assets/_Project/Art/Items/maya_ticket.png"),
                startPosition = new Vector2(x, y),
                itemSize = new Vector2(0.75f, 0.75f),
                placeholderColor = color,
                startRotationZ = 8f,
                allowRotation = false,
                isHiddenStoryItem = true,
                storySnippet = snippet,
                validZoneIds = new List<string>()
            };
        }
    }
}
