using System.Collections.Generic;
using System.IO;
using TidyRoom.Data;
using UnityEditor;
using UnityEngine;

namespace TidyRoom.Editor
{
    /// <summary>
    /// One-click Unity Editor tool to generate all 6 data-driven LevelData assets
    /// inside Assets/_Project/ScriptableObjects/Levels/.
    /// </summary>
    public static class TidyRoomLevelGenerator
    {
        private const string OutputFolder = "Assets/_Project/ScriptableObjects/Levels";

        [MenuItem("Tidy Room/Generate Levels 1-8 Assets")]
        public static void GenerateAllLevels()
        {
            EnsureFolder(OutputFolder);
            SliceAllItemSheets();

            CreateBedroomLevel();
            CreateKitchenLevel();
            CreateBathroomLevel();
            CreateLivingRoomLevel();
            CreateOfficeLevel();
            CreateKidsRoomLevel();
            CreateArtStudioLevel();
            CreateGreenhouseLevel();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TidyRoom] Generated Levels 1-8 ScriptableObjects with cartoon item sprites in " + OutputFolder);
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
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

        private static void CreateBedroomLevel()
        {
            LevelData level = CreateOrLoadAsset("Level_01_Bedroom.asset");
            level.levelId = "level_01_bedroom";
            level.levelTitle = "Cozy Bedroom";
            level.characterName = "Maya";
            level.roomType = RoomType.Bedroom;
            level.timedModeSeconds = 120f;
            level.coinReward = 50;
            level.roomBackgroundColor = new Color(0.97f, 0.94f, 0.89f);
            level.backgroundMessy = LoadSpriteAt("Assets/_Project/Art/Rooms/room_bedroom.jpg");
            level.backgroundClean = level.backgroundMessy;

            level.clues = new List<ClueEntry>
            {
                new ClueEntry
                {
                    clueId = "maya_left_handed",
                    description = "Maya is left-handed, so she keeps her pens on the left side of her desk.",
                    targetItemId = "pens",
                    preferredZoneId = "desk_left"
                },
                new ClueEntry
                {
                    clueId = "maya_reading_bed",
                    description = "Maya likes keeping her sketchbook on the bookshelf when she is done drawing.",
                    targetItemId = "sketchbook",
                    preferredZoneId = "bookshelf"
                }
            };

            level.zones = new List<DropZoneData>
            {
                Zone("wardrobe", "Wardrobe", -1.9f, 0.2f, 1.5f, 2.5f, new Color(0.65f, 0.78f, 0.95f, 0.1f)),
                Zone("bookshelf", "Bookshelf", 2.0f, 0.4f, 1.4f, 2.4f, new Color(0.92f, 0.80f, 0.60f, 0.1f)),
                Zone("desk_left", "Desk Left", -0.8f, 0.3f, 1.4f, 1.2f, new Color(0.75f, 0.90f, 0.75f, 0.1f)),
                Zone("toy_box", "Toy Box", 1.4f, -1.3f, 1.6f, 1.2f, new Color(0.98f, 0.82f, 0.65f, 0.1f)),
                Zone("bed", "Bed", 0.5f, 0.4f, 2.0f, 1.5f, new Color(0.88f, 0.78f, 0.95f, 0.1f)),
                Zone("dustbin", "Dustbin", -2.0f, -2.0f, 1.2f, 1.2f, new Color(0.75f, 0.75f, 0.78f, 0.25f), isDustbin: true)
            };

            level.stains = new List<StainData>
            {
                Stain("paint_drip", -0.3f, -2.6f, 1.1f, 0.8f, new Color(0.45f, 0.60f, 0.82f, 0.78f))
            };

            level.items = new List<RoomItemData>
            {
                Item("shirt_blue", "Shirt", ItemCategory.Clothes, -2.0f, -3.5f, 1.0f, 0.85f, new Color(0.28f, 0.55f, 0.90f), 15f, "wardrobe"),
                Item("jeans", "Jeans", ItemCategory.Clothes, -0.9f, -3.8f, 0.85f, 1.05f, new Color(0.20f, 0.35f, 0.65f), -20f, "wardrobe"),
                Item("sketchbook", "Sketchbook", ItemCategory.Books, 0.2f, -3.4f, 0.85f, 1.0f, new Color(0.88f, 0.32f, 0.32f), 25f, "bookshelf", "bed"),
                Item("novel", "Novel", ItemCategory.Books, 1.2f, -3.9f, 0.75f, 0.95f, new Color(0.30f, 0.70f, 0.45f), -12f, "bookshelf"),
                Item("pens", "Pens", ItemCategory.Stationery, 2.1f, -3.4f, 0.65f, 0.90f, new Color(0.95f, 0.78f, 0.20f), 30f, "desk_left"),
                Item("plushie", "Teddy", ItemCategory.Toys, -1.7f, -4.5f, 0.90f, 0.90f, new Color(0.82f, 0.52f, 0.32f), -15f, "toy_box", "bed"),
                Item("pillow", "Pillow", ItemCategory.Furniture, -0.2f, -4.5f, 1.1f, 0.75f, new Color(0.78f, 0.58f, 0.92f), 10f, "bed"),
                Item("paper_ball", "Paper Trash", ItemCategory.Trash, 1.5f, -4.5f, 0.65f, 0.65f, new Color(0.85f, 0.85f, 0.82f), 40f, "dustbin"),
                HiddenItem("maya_ticket", "Concert Ticket", -1.1f, -1.7f, new Color(0.98f, 0.88f, 0.35f), "Maya kept a ticket from her first art gallery opening!")
            };

            EditorUtility.SetDirty(level);
        }

        private static void CreateKitchenLevel()
        {
            LevelData level = CreateOrLoadAsset("Level_02_Kitchen.asset");
            level.levelId = "level_02_kitchen";
            level.levelTitle = "Sunny Kitchen";
            level.characterName = "Chef Leo";
            level.roomType = RoomType.Kitchen;
            level.timedModeSeconds = 130f;
            level.coinReward = 60;
            level.roomBackgroundColor = new Color(0.95f, 0.97f, 0.92f);
            level.backgroundMessy = LoadSpriteAt("Assets/_Project/Art/Rooms/room_kitchen.jpg");
            level.backgroundClean = level.backgroundMessy;

            level.clues = new List<ClueEntry>
            {
                new ClueEntry
                {
                    clueId = "leo_spices_stove",
                    description = "Leo keeps his favorite spice jar right next to the stove counter.",
                    targetItemId = "spice_jar",
                    preferredZoneId = "stove_counter"
                }
            };

            level.zones = new List<DropZoneData>
            {
                Zone("dish_rack", "Dish Rack", -1.6f, 2.8f, 2.2f, 1.6f, new Color(0.70f, 0.88f, 0.95f, 0.45f)),
                Zone("pantry", "Pantry Shelf", 1.6f, 2.8f, 2.2f, 1.6f, new Color(0.92f, 0.82f, 0.62f, 0.45f)),
                Zone("stove_counter", "Stove Counter", -1.5f, 0.5f, 2.2f, 1.4f, new Color(0.95f, 0.78f, 0.70f, 0.45f)),
                Zone("fridge", "Fridge", 1.6f, 0.5f, 2.0f, 1.6f, new Color(0.80f, 0.92f, 0.96f, 0.45f)),
                Zone("dustbin", "Compost Bin", 1.9f, -1.6f, 1.3f, 1.4f, new Color(0.68f, 0.78f, 0.68f, 0.50f), isDustbin: true)
            };

            level.stains = new List<StainData>
            {
                Stain("coffee_spill", -0.6f, -1.5f, 1.2f, 0.9f, new Color(0.45f, 0.28f, 0.16f, 0.80f))
            };

            level.items = new List<RoomItemData>
            {
                Item("plate_stack", "Plates", ItemCategory.Utensils, -2.0f, -3.5f, 0.95f, 0.95f, new Color(0.95f, 0.95f, 0.92f), 10f, "dish_rack"),
                Item("spatula", "Spatula", ItemCategory.Utensils, -0.8f, -3.7f, 0.65f, 1.1f, new Color(0.75f, 0.78f, 0.82f), -35f, "stove_counter", "dish_rack"),
                Item("spice_jar", "Spice Jar", ItemCategory.Groceries, 0.3f, -3.4f, 0.70f, 0.85f, new Color(0.88f, 0.42f, 0.25f), 15f, "stove_counter", "pantry"),
                Item("pasta_box", "Pasta Box", ItemCategory.Groceries, 1.3f, -3.8f, 0.85f, 1.0f, new Color(0.95f, 0.80f, 0.30f), -18f, "pantry"),
                Item("milk_carton", "Milk", ItemCategory.Groceries, -1.5f, -4.4f, 0.75f, 1.05f, new Color(0.85f, 0.92f, 0.98f), 12f, "fridge"),
                Item("peel_trash", "Fruit Peels", ItemCategory.Trash, 1.2f, -4.5f, 0.70f, 0.70f, new Color(0.85f, 0.72f, 0.25f), 25f, "dustbin"),
                HiddenItem("leo_recipe", "Grandma's Recipe", 0.4f, -1.8f, new Color(0.98f, 0.90f, 0.65f), "Leo's secret soup recipe has a handwritten note from his grandma.")
            };

            EditorUtility.SetDirty(level);
        }

        private static void CreateBathroomLevel()
        {
            LevelData level = CreateOrLoadAsset("Level_03_Bathroom.asset");
            level.levelId = "level_03_bathroom";
            level.levelTitle = "Spa Bathroom";
            level.characterName = "Nora";
            level.roomType = RoomType.Bathroom;
            level.timedModeSeconds = 110f;
            level.coinReward = 65;
            level.roomBackgroundColor = new Color(0.90f, 0.96f, 0.98f);
            level.backgroundMessy = LoadSpriteAt("Assets/_Project/Art/Rooms/room_bathroom.jpg");
            level.backgroundClean = level.backgroundMessy;

            level.clues = new List<ClueEntry>
            {
                new ClueEntry
                {
                    clueId = "nora_towels_warm",
                    description = "Nora hangs her bath towel on the heated rack, not the shelf.",
                    targetItemId = "bath_towel",
                    preferredZoneId = "towel_rack"
                }
            };

            level.zones = new List<DropZoneData>
            {
                Zone("towel_rack", "Towel Rack", -1.6f, 2.7f, 2.1f, 1.6f, new Color(0.75f, 0.88f, 0.95f, 0.45f)),
                Zone("vanity_shelf", "Vanity Shelf", 1.6f, 2.7f, 2.1f, 1.6f, new Color(0.85f, 0.92f, 0.88f, 0.45f)),
                Zone("sink_counter", "Sink Counter", -0.6f, 0.4f, 2.4f, 1.4f, new Color(0.88f, 0.95f, 0.98f, 0.45f)),
                Zone("dustbin", "Trash Bin", 1.9f, -1.5f, 1.3f, 1.4f, new Color(0.76f, 0.80f, 0.82f, 0.50f), isDustbin: true)
            };

            level.stains = new List<StainData>
            {
                Stain("soap_foam", -1.0f, -1.4f, 1.2f, 0.85f, new Color(0.72f, 0.88f, 0.95f, 0.78f))
            };

            level.items = new List<RoomItemData>
            {
                Item("bath_towel", "Bath Towel", ItemCategory.Toiletries, -1.9f, -3.5f, 0.95f, 1.1f, new Color(0.55f, 0.80f, 0.92f), 20f, "towel_rack", "vanity_shelf"),
                Item("toothbrush", "Toothbrush Cup", ItemCategory.Toiletries, -0.6f, -3.6f, 0.65f, 0.95f, new Color(0.45f, 0.85f, 0.72f), -15f, "sink_counter"),
                Item("lotion", "Lotion Bottle", ItemCategory.Toiletries, 0.6f, -3.4f, 0.70f, 0.95f, new Color(0.95f, 0.78f, 0.82f), 12f, "vanity_shelf", "sink_counter"),
                Item("shampoo", "Shampoo", ItemCategory.Toiletries, 1.7f, -3.8f, 0.70f, 1.0f, new Color(0.65f, 0.72f, 0.95f), -25f, "vanity_shelf"),
                Item("tissue_trash", "Used Tissues", ItemCategory.Trash, 0.8f, -4.5f, 0.70f, 0.65f, new Color(0.90f, 0.90f, 0.92f), 35f, "dustbin"),
                HiddenItem("nora_postcard", "Seaside Postcard", 0.2f, 0.3f, new Color(0.98f, 0.85f, 0.55f), "Nora dreams of opening a seaside wellness retreat.")
            };

            EditorUtility.SetDirty(level);
        }

        private static void CreateLivingRoomLevel()
        {
            LevelData level = CreateOrLoadAsset("Level_04_LivingRoom.asset");
            level.levelId = "level_04_living";
            level.levelTitle = "Warm Living Room";
            level.characterName = "Sam";
            level.roomType = RoomType.LivingRoom;
            level.timedModeSeconds = 130f;
            level.coinReward = 70;
            level.roomBackgroundColor = new Color(0.96f, 0.93f, 0.88f);
            level.backgroundMessy = LoadSpriteAt("Assets/_Project/Art/Rooms/room_living.jpg");
            level.backgroundClean = level.backgroundMessy;

            level.clues = new List<ClueEntry>
            {
                new ClueEntry
                {
                    clueId = "sam_remote_table",
                    description = "Sam always puts the TV remote on the coffee table so it doesn't get lost in the sofa.",
                    targetItemId = "remote",
                    preferredZoneId = "coffee_table"
                }
            };

            level.zones = new List<DropZoneData>
            {
                Zone("sofa", "Sofa", -1.2f, 2.5f, 2.8f, 1.6f, new Color(0.85f, 0.75f, 0.68f, 0.45f)),
                Zone("tv_stand", "TV Stand", 1.7f, 2.5f, 1.8f, 1.5f, new Color(0.72f, 0.76f, 0.82f, 0.45f)),
                Zone("coffee_table", "Coffee Table", -0.5f, 0.2f, 2.4f, 1.4f, new Color(0.88f, 0.80f, 0.66f, 0.45f)),
                Zone("decor_shelf", "Decor Shelf", 1.7f, 0.2f, 1.8f, 1.4f, new Color(0.78f, 0.88f, 0.75f, 0.45f)),
                Zone("dustbin", "Waste Basket", 1.9f, -1.7f, 1.3f, 1.3f, new Color(0.75f, 0.75f, 0.78f, 0.50f), isDustbin: true)
            };

            level.stains = new List<StainData>
            {
                Stain("tea_ring", -0.5f, 0.2f, 0.9f, 0.9f, new Color(0.55f, 0.38f, 0.22f, 0.78f))
            };

            level.items = new List<RoomItemData>
            {
                Item("cushion_1", "Mustard Cushion", ItemCategory.Decor, -1.9f, -3.5f, 0.95f, 0.90f, new Color(0.92f, 0.72f, 0.22f), 20f, "sofa"),
                Item("throw_blanket", "Throw Blanket", ItemCategory.Clothes, -0.7f, -3.7f, 1.1f, 0.85f, new Color(0.78f, 0.42f, 0.38f), -18f, "sofa"),
                Item("remote", "TV Remote", ItemCategory.Decor, 0.5f, -3.4f, 0.55f, 0.95f, new Color(0.32f, 0.34f, 0.38f), 28f, "coffee_table", "tv_stand"),
                Item("potted_plant", "Succulent", ItemCategory.Decor, 1.6f, -3.6f, 0.80f, 0.95f, new Color(0.35f, 0.72f, 0.42f), 10f, "decor_shelf", "coffee_table"),
                Item("snack_wrapper", "Snack Wrapper", ItemCategory.Trash, 0.2f, -4.5f, 0.75f, 0.65f, new Color(0.88f, 0.45f, 0.45f), -30f, "dustbin"),
                HiddenItem("sam_polaroid", "Family Polaroid", -1.4f, 2.3f, new Color(0.95f, 0.95f, 0.98f), "Sam's favorite polaroid from last summer's road trip.")
            };

            EditorUtility.SetDirty(level);
        }

        private static void CreateOfficeLevel()
        {
            LevelData level = CreateOrLoadAsset("Level_05_Office.asset");
            level.levelId = "level_05_office";
            level.levelTitle = "Home Office";
            level.characterName = "Alex";
            level.roomType = RoomType.Office;
            level.timedModeSeconds = 135f;
            level.coinReward = 75;
            level.roomBackgroundColor = new Color(0.93f, 0.94f, 0.96f);
            level.backgroundMessy = LoadSpriteAt("Assets/_Project/Art/Rooms/room_office.jpg");
            level.backgroundClean = level.backgroundMessy;

            level.clues = new List<ClueEntry>
            {
                new ClueEntry
                {
                    clueId = "alex_files_cabinet",
                    description = "Alex archives all client folders in the filing cabinet, never on the desk.",
                    targetItemId = "client_folder",
                    preferredZoneId = "file_cabinet"
                }
            };

            level.zones = new List<DropZoneData>
            {
                Zone("desk_center", "Main Desk", -0.9f, 2.4f, 2.6f, 1.6f, new Color(0.78f, 0.84f, 0.92f, 0.45f)),
                Zone("file_cabinet", "File Cabinet", 1.7f, 2.4f, 1.8f, 1.6f, new Color(0.72f, 0.78f, 0.84f, 0.45f)),
                Zone("book_rack", "Reference Shelf", -1.5f, 0.2f, 2.1f, 1.4f, new Color(0.85f, 0.80f, 0.72f, 0.45f)),
                Zone("dustbin", "Paper Bin", 1.8f, -1.6f, 1.3f, 1.4f, new Color(0.75f, 0.75f, 0.78f, 0.50f), isDustbin: true)
            };

            level.stains = new List<StainData>
            {
                Stain("ink_blot", -0.8f, 2.2f, 0.85f, 0.80f, new Color(0.18f, 0.24f, 0.45f, 0.80f))
            };

            level.items = new List<RoomItemData>
            {
                Item("laptop", "Laptop", ItemCategory.Stationery, -1.8f, -3.5f, 1.15f, 0.85f, new Color(0.45f, 0.48f, 0.54f), 12f, "desk_center"),
                Item("client_folder", "Client Folder", ItemCategory.Stationery, -0.4f, -3.6f, 0.85f, 1.0f, new Color(0.92f, 0.75f, 0.35f), -20f, "file_cabinet", "desk_center"),
                Item("notebook", "Notebook", ItemCategory.Books, 0.8f, -3.5f, 0.80f, 0.95f, new Color(0.32f, 0.58f, 0.82f), 18f, "book_rack", "desk_center"),
                Item("stapler", "Stapler", ItemCategory.Stationery, 1.9f, -3.7f, 0.75f, 0.55f, new Color(0.82f, 0.32f, 0.32f), -14f, "desk_center"),
                Item("sticky_trash", "Crumpled Notes", ItemCategory.Trash, -0.2f, -4.5f, 0.70f, 0.70f, new Color(0.96f, 0.90f, 0.45f), 32f, "dustbin"),
                HiddenItem("alex_letter", "Acceptance Letter", 1.2f, -2.0f, new Color(0.95f, 0.92f, 0.80f), "Alex finally got approved for the design fellowship!")
            };

            EditorUtility.SetDirty(level);
        }

        private static void CreateKidsRoomLevel()
        {
            LevelData level = CreateOrLoadAsset("Level_06_KidsRoom.asset");
            level.levelId = "level_06_kids";
            level.levelTitle = "Playful Kids' Room";
            level.characterName = "Timmy";
            level.roomType = RoomType.KidsRoom;
            level.timedModeSeconds = 140f;
            level.coinReward = 85;
            level.roomBackgroundColor = new Color(0.99f, 0.95f, 0.92f);
            level.backgroundMessy = LoadSpriteAt("Assets/_Project/Art/Rooms/room_kids.jpg");
            level.backgroundClean = level.backgroundMessy;

            level.clues = new List<ClueEntry>
            {
                new ClueEntry
                {
                    clueId = "timmy_blocks_bin",
                    description = "Timmy sorts building blocks into the Blue Bin and plushies into the Yellow Bin.",
                    targetItemId = "blocks",
                    preferredZoneId = "blue_bin"
                }
            };

            level.zones = new List<DropZoneData>
            {
                Zone("blue_bin", "Blue Bin (Blocks)", -1.6f, 2.7f, 2.1f, 1.5f, new Color(0.55f, 0.78f, 0.96f, 0.50f)),
                Zone("yellow_bin", "Yellow Bin (Plush)", 1.6f, 2.7f, 2.1f, 1.5f, new Color(0.98f, 0.88f, 0.48f, 0.50f)),
                Zone("story_shelf", "Storybook Shelf", -1.5f, 0.3f, 2.1f, 1.4f, new Color(0.85f, 0.75f, 0.95f, 0.45f)),
                Zone("clothes_basket", "Clothes Basket", 1.6f, 0.3f, 2.0f, 1.4f, new Color(0.75f, 0.90f, 0.78f, 0.45f)),
                Zone("dustbin", "Trash Bin", 1.9f, -1.7f, 1.3f, 1.3f, new Color(0.75f, 0.75f, 0.78f, 0.50f), isDustbin: true)
            };

            level.stains = new List<StainData>
            {
                Stain("crayon_smudge", -0.5f, -1.5f, 1.15f, 0.85f, new Color(0.92f, 0.42f, 0.52f, 0.78f))
            };

            level.items = new List<RoomItemData>
            {
                Item("blocks", "Wooden Blocks", ItemCategory.Toys, -1.9f, -3.5f, 0.90f, 0.90f, new Color(0.30f, 0.65f, 0.92f), 22f, "blue_bin"),
                Item("dino_plush", "Dino Plush", ItemCategory.Toys, -0.7f, -3.7f, 0.95f, 0.95f, new Color(0.42f, 0.82f, 0.48f), -16f, "yellow_bin"),
                Item("picture_book", "Picture Book", ItemCategory.Books, 0.6f, -3.5f, 0.85f, 1.0f, new Color(0.92f, 0.52f, 0.35f), 14f, "story_shelf"),
                Item("hoodie", "Striped Hoodie", ItemCategory.Clothes, 1.7f, -3.7f, 0.95f, 0.90f, new Color(0.95f, 0.62f, 0.32f), -22f, "clothes_basket"),
                Item("juice_box", "Empty Juice Box", ItemCategory.Trash, 0.2f, -4.5f, 0.65f, 0.80f, new Color(0.95f, 0.75f, 0.25f), 28f, "dustbin"),
                HiddenItem("timmy_drawing", "Crayon Rocket", -1.2f, -2.0f, new Color(0.98f, 0.82f, 0.45f), "Timmy drew a rocket ship for his whole family!")
            };

            EditorUtility.SetDirty(level);
        }

        private static void CreateArtStudioLevel()
        {
            LevelData level = CreateOrLoadAsset("Level_07_ArtStudio.asset");
            level.levelId = "level_07_studio";
            level.levelTitle = "Sunny Art Studio";
            level.characterName = "Elena";
            level.roomType = RoomType.ArtStudio;
            level.timedModeSeconds = 140f;
            level.coinReward = 95;
            level.roomBackgroundColor = new Color(0.99f, 0.93f, 0.86f);
            level.backgroundMessy = LoadSpriteAt("Assets/_Project/Art/Rooms/room_studio.jpg");
            level.backgroundClean = level.backgroundMessy;

            level.clues = new List<ClueEntry>
            {
                new ClueEntry
                {
                    clueId = "elena_brushes_pegboard",
                    description = "Elena hangs her clean paintbrushes on the wall pegboard, never on the stool.",
                    targetItemId = "brushes",
                    preferredZoneId = "pegboard"
                }
            };

            level.zones = new List<DropZoneData>
            {
                Zone("easel", "Easel", -1.4f, 2.5f, 2.0f, 1.8f, new Color(0.95f, 0.80f, 0.60f, 0.45f)),
                Zone("pegboard", "Wall Pegboard", 1.2f, 2.6f, 2.2f, 1.5f, new Color(0.85f, 0.88f, 0.72f, 0.45f)),
                Zone("studio_shelf", "Supply Shelf", 1.6f, 0.3f, 1.9f, 1.4f, new Color(0.78f, 0.85f, 0.95f, 0.45f)),
                Zone("dustbin", "Studio Bin", 1.9f, -1.7f, 1.3f, 1.3f, new Color(0.75f, 0.75f, 0.78f, 0.50f), isDustbin: true)
            };

            level.stains = new List<StainData>
            {
                Stain("acrylic_splash", -0.6f, -1.5f, 1.2f, 0.9f, new Color(0.88f, 0.36f, 0.52f, 0.78f))
            };

            level.items = new List<RoomItemData>
            {
                Item("canvas", "Landscape Canvas", ItemCategory.ArtSupplies, -1.9f, -3.5f, 1.1f, 1.0f, new Color(0.55f, 0.82f, 0.92f), 14f, "easel"),
                Item("brushes", "Paintbrushes", ItemCategory.ArtSupplies, -0.6f, -3.7f, 0.70f, 1.05f, new Color(0.92f, 0.65f, 0.25f), -24f, "pegboard", "studio_shelf"),
                Item("palette", "Paint Palette", ItemCategory.ArtSupplies, 0.7f, -3.4f, 0.95f, 0.80f, new Color(0.95f, 0.88f, 0.75f), 20f, "studio_shelf", "easel"),
                Item("paint_jars", "Paint Jars", ItemCategory.ArtSupplies, 1.8f, -3.7f, 0.80f, 0.85f, new Color(0.82f, 0.45f, 0.65f), -12f, "studio_shelf"),
                Item("rag_trash", "Dried Paint Rag", ItemCategory.Trash, 0.2f, -4.5f, 0.75f, 0.65f, new Color(0.82f, 0.78f, 0.72f), 32f, "dustbin"),
                HiddenItem("elena_badge", "Gallery Pass", -1.2f, -2.1f, new Color(0.98f, 0.85f, 0.35f), "Elena's VIP pass from her first solo exhibition!")
            };

            EditorUtility.SetDirty(level);
        }

        private static void CreateGreenhouseLevel()
        {
            LevelData level = CreateOrLoadAsset("Level_08_Greenhouse.asset");
            level.levelId = "level_08_greenhouse";
            level.levelTitle = "Garden Sunroom";
            level.characterName = "Grandpa Gus";
            level.roomType = RoomType.Greenhouse;
            level.timedModeSeconds = 150f;
            level.coinReward = 110;
            level.roomBackgroundColor = new Color(0.91f, 0.96f, 0.89f);
            level.backgroundMessy = LoadSpriteAt("Assets/_Project/Art/Rooms/room_greenhouse.jpg");
            level.backgroundClean = level.backgroundMessy;

            level.clues = new List<ClueEntry>
            {
                new ClueEntry
                {
                    clueId = "gus_watering_bench",
                    description = "Gus keeps his brass watering can on the potting bench so it's always ready.",
                    targetItemId = "watering_can",
                    preferredZoneId = "potting_bench"
                }
            };

            level.zones = new List<DropZoneData>
            {
                Zone("plant_shelf", "Plant Shelf", -1.5f, 2.7f, 2.2f, 1.6f, new Color(0.65f, 0.88f, 0.68f, 0.45f)),
                Zone("potting_bench", "Potting Bench", 1.5f, 2.5f, 2.2f, 1.6f, new Color(0.88f, 0.76f, 0.62f, 0.45f)),
                Zone("wicker_chair", "Wicker Chair", -1.4f, 0.2f, 2.0f, 1.5f, new Color(0.92f, 0.85f, 0.68f, 0.45f)),
                Zone("dustbin", "Compost Bin", 1.8f, -1.6f, 1.3f, 1.4f, new Color(0.62f, 0.78f, 0.58f, 0.50f), isDustbin: true)
            };

            level.stains = new List<StainData>
            {
                Stain("soil_spill", -0.3f, -1.5f, 1.25f, 0.90f, new Color(0.38f, 0.26f, 0.18f, 0.82f))
            };

            level.items = new List<RoomItemData>
            {
                Item("terracotta_pot", "Herb Pot", ItemCategory.Gardening, -1.9f, -3.5f, 0.85f, 0.95f, new Color(0.82f, 0.46f, 0.30f), 15f, "plant_shelf", "potting_bench"),
                Item("watering_can", "Watering Can", ItemCategory.Gardening, -0.6f, -3.7f, 1.0f, 0.85f, new Color(0.45f, 0.78f, 0.82f), -18f, "potting_bench", "plant_shelf"),
                Item("seed_packets", "Seed Packets", ItemCategory.Gardening, 0.7f, -3.4f, 0.75f, 0.90f, new Color(0.92f, 0.82f, 0.42f), 22f, "potting_bench"),
                Item("sun_hat", "Garden Hat", ItemCategory.Clothes, 1.8f, -3.6f, 1.05f, 0.80f, new Color(0.95f, 0.85f, 0.58f), -12f, "wicker_chair"),
                Item("dry_leaves", "Dry Leaves", ItemCategory.Trash, 0.2f, -4.5f, 0.80f, 0.70f, new Color(0.68f, 0.52f, 0.28f), 35f, "dustbin"),
                HiddenItem("gus_seeds", "Golden Sunflowers", -1.1f, -2.0f, new Color(0.98f, 0.86f, 0.25f), "Gus saved prize-winning sunflower seeds from 1998!")
            };

            EditorUtility.SetDirty(level);
        }

        private static DropZoneData Zone(string id, string label, float x, float y, float w, float h, Color color, bool isDustbin = false)
        {
            return new DropZoneData
            {
                zoneId = id,
                label = label,
                position = new Vector2(x, y),
                size = new Vector2(w, h),
                placeholderColor = color,
                snapRadius = 1.6f,
                isDustbin = isDustbin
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

        private static RoomItemData Item(string id, string name, ItemCategory cat, float x, float y, float w, float h, Color color, float rotZ, params string[] zones)
        {
            return new RoomItemData
            {
                itemId = id,
                displayName = name,
                category = cat,
                sprite = LoadSpriteAt($"Assets/_Project/Art/Items/{id}.png"),
                startPosition = new Vector2(x, y),
                itemSize = new Vector2(w, h),
                placeholderColor = color,
                startRotationZ = rotZ,
                allowRotation = true,
                isHiddenStoryItem = false,
                validZoneIds = new List<string>(zones)
            };
        }

        private static RoomItemData HiddenItem(string id, string name, float x, float y, Color color, string snippet)
        {
            return new RoomItemData
            {
                itemId = id,
                displayName = name,
                category = ItemCategory.Decor,
                sprite = LoadSpriteAt($"Assets/_Project/Art/Items/{id}.png"),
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
