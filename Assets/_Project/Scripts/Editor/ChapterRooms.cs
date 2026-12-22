using System.Collections.Generic;
using System.IO;
using TidyRoom.Data;
using UnityEditor;
using UnityEngine;

namespace TidyRoom.Editor
{
    internal static class ChapterRooms
    {
        static readonly string[] Titles = {
            "Bedroom","Kitchen","Bathroom","Living Room","Kids' Room","Laundry","Messy Kitchen","Playroom",
            "Office","Art Room","Library","Craft Room","Luxury Bedroom","Garden","Balcony","Guest Room",
            "Café","Pet Room","Beach House","Classroom","Mystery Room","Old House","Family Home","Dream Room"
        };
        static readonly string[] Stories = {
            "Maya lost her concert ticket. Can you help her tidy up before the show?",
            "The cousins are visiting. Timmy wants the toys and laundry ready before they arrive.",
            "Alex and Elena are making a picture book for the family. Help them set up their workspace.",
            "Grandpa Gus is growing a welcome garden for the first guests at the new house.",
            "The neighbours are planning a street party. Help each host get ready.",
            "An old letter holds the key to the family home. Restore it and design your own room."
        };
        static readonly string[] Mechanics = {
            "Place","Stack plates","Scrub","Rotate the remote","Sort toys","Fold laundry","Sort groceries","Pack toys",
            "Desk order","Arrange paints","Small to large","Store tools","Decorate","Pot, seed, water","Arrange plants","Prepare the bed",
            "Serve in order","Sort toys","Beach cleanup","School supplies","Follow clues","Restore","Family cleanup","Free decorating"
        };
        static readonly int[] Frames = {6,7,8,11,12,13,14,15,16,17,18,19,20,21,22,23};
        const string Root="Assets/_Project/Art/Rooms/";

        public static void ImportFrames()
        {
            var src=new Texture2D(2,2);
            src.LoadImage(File.ReadAllBytes("Assets/_Project/Art/Sheets/rooms_v2.png"));
            int w=src.width/4,h=src.height/4;
            for(int i=0;i<Frames.Length;i++)
            {
                var tile=new Texture2D(w-8,h-8,TextureFormat.RGB24,false);
                tile.SetPixels(src.GetPixels(i%4*w+4,(3-i/4)*h+4,w-8,h-8));
                tile.Apply();
                string path=Root+$"chapter_{Frames[i]:00}.png";
                if(!File.Exists(path)) File.WriteAllBytes(path,tile.EncodeToPNG());
                Object.DestroyImmediate(tile);
            }
            Object.DestroyImmediate(src);
            string[] props={"fold_shirt","fold_jeans","fold_hoodie","fold_blanket",
                "cupcake","coffee","tongs","teapot","biscuit","pet_brush","yarn","bowl",
                "brass_key","envelope","pearls","magnifier"};
            var sheet=new Texture2D(2,2);
            sheet.LoadImage(File.ReadAllBytes("Assets/_Project/Art/Sheets/props_v2.png"));
            int side=sheet.width/4;
            for(int i=0;i<props.Length;i++)
            {
                string path=$"Assets/_Project/Art/Items/{props[i]}.png";
                if(File.Exists(path)) continue;
                var tile=new Texture2D(side,side,TextureFormat.RGBA32,false);
                tile.SetPixels(sheet.GetPixels(i%4*side,(3-i/4)*side,side,side));
                tile.Apply();
                File.WriteAllBytes(path,tile.EncodeToPNG());
                Object.DestroyImmediate(tile);
            }
            Object.DestroyImmediate(sheet);
            AssetDatabase.Refresh();
        }

        public static void Apply(LevelData level,int n)
        {
            level.number=n;
            level.levelTitle=Titles[n-1];
            level.chapterStory=Stories[(n-1)/4];
            level.mechanicTag=Mechanics[n-1];
            if(System.Array.IndexOf(Frames,n)>=0)
                level.backgroundClean=level.backgroundMessy=TidyRoomLevelGenerator.LoadSpriteAt(Root+$"chapter_{n:00}.png");

            void Position(string id,float x,float y)
            {
                level.zones.Find(z=>z.zoneId==id).position=new Vector2(x,y);
            }
            void Pool(params string[] ids)
            {
                level.clues.Clear();
                var list=level.items;
                for(int i=0;i<list.Count-1;i++)
                {
                    string[] spec=ids[i%ids.Length].Split('/');
                    var item=list[i];
                    item.itemId=spec[0]+"_"+i;
                    item.displayName=spec[0].Replace('_',' ');
                    item.sprite=TidyRoomLevelGenerator.LoadSpriteAt("Assets/_Project/Art/Items/"+spec[0]+".png");
                    item.validZoneIds=new List<string>{spec[1]};
                    item.allowRotation=false;
                    item.category=n==6 ? ItemCategory.Clothes : n==11 ? ItemCategory.Books : ItemCategory.Decor;
                    if(n==11) item.itemSize=Vector2.one*(.47f+.15f*(i%3));
                }
            }
            switch(n)
            {
                case 3:
                    level.backgroundClean=level.backgroundMessy=TidyRoomLevelGenerator.LoadSpriteAt(Root+"bath_v2.png");
                    Position("tub",-2.08f,-2.25f);
                    Position("towel_rack",-2.45f,.88f);
                    Position("vanity_shelf",2.33f,1.3f);
                    Position("sink_counter",0,-.55f);
                    level.stains[0].position=new Vector2(-.52f,1.44f);
                    level.stains[1].position=new Vector2(0,-1.72f);
                    level.stains[2].position=new Vector2(.6f,.96f);
                    break;
                case 6:
                    level.zones.Clear();
                    level.zones.Add(new DropZoneData{zoneId="basket",label="Basket",position=new Vector2(-2.3f,-2),behavior=ZoneBehavior.Container});
                    level.zones.Add(new DropZoneData{zoneId="linen_shelf",label="Linen shelf",position=new Vector2(1.36f,1.15f),behavior=ZoneBehavior.Shelf});
                    Pool("shirt_blue/basket","jeans/basket","bath_towel/linen_shelf","hoodie/basket");
                    break;
                case 7: Position("stove_counter",.75f,-.56f);Position("pantry",-1.1f,1.45f);break;
                case 18:
                    Position("block_cubby",-.96f,-.56f); Position("toy_box",.74f,-.51f);
                    Pool("biscuit/block_cubby","pet_brush/toy_box","yarn/toy_box","bowl/block_cubby");
                    break;
                case 8:
                    Position("block_cubby",-.9f,-.6f);Position("toy_box",1.15f,-.8f);
                    Pool("blocks/block_cubby","dino_plush/toy_box","plushie/toy_box","rubber_duck/block_cubby");
                    break;
                case 11:
                    Position("book_rack",-.74f,1.08f);
                    Pool("novel/book_rack","notebook/book_rack","sketchbook/book_rack");
                    break;
                case 13: case 16:
                    Pool("pillow/bed","throw_blanket/bed","shirt_blue/wardrobe","plushie/bed","jeans/wardrobe");
                    break;
                case 14:
                    Position("plant_shelf",-1.38f,-1.31f);
                    Position("potting_bench",1.23f,.63f);
                    Pool("terracotta_pot/plant_shelf","seed_packets/potting_bench","watering_can/potting_bench");
                    break;
                case 15:
                    Pool("potted_plant/plant_shelf","watering_can/potting_bench","sun_hat/wicker_chair");
                    break;
                case 17:
                    Position("dish_rack",-1.26f,-.42f);Position("pantry",.08f,1.28f);
                    Pool("cupcake/dish_rack","coffee/stove_counter","tongs/pantry","teapot/pantry");
                    break;
                case 20:
                    Position("desk_center",-1.66f,-.76f); Position("book_rack",.98f,-1.25f);
                    Pool("pens/desk_center","notebook/book_rack","laptop/desk_center","novel/book_rack");
                    break;
                case 21:
                    Position("easel",-2.22f,-.2f);
                    Pool("envelope/easel","magnifier/studio_shelf","brass_key/pegboard","pearls/studio_shelf");
                    level.clues.Add(new ClueEntry { clueId="attic",targetItemId="envelope_0",preferredZoneId="easel",description="Put the letter on the easel. Take the magnifier to the shelf, hang the key above it, then put away the pearls." });
                    break;
                case 22:
                    level.backgroundClean=TidyRoomLevelGenerator.LoadSpriteAt(Root+"bath_v2.png");
                    Position("towel_rack",2.12f,1);
                    Pool("bath_towel/towel_rack","toothbrush/sink_counter","lotion/sink_counter","tissue_trash/dustbin");
                    break;
                case 24:
                    level.backgroundClean=level.backgroundMessy=TidyRoomLevelGenerator.LoadSpriteAt(Root+"dream_v2.png");
                    Pool("potted_plant/plant_shelf","plushie/wicker_chair","paint_jars/potting_bench","pillow/wicker_chair","novel/plant_shelf");
                    break;
            }
            string[] memories={"maya_ticket","envelope","pearls","sam_polaroid","brass_key","alex_letter"};
            var memory=level.items.Find(it=>it.isHiddenStoryItem);
            memory.sprite=TidyRoomLevelGenerator.LoadSpriteAt("Assets/_Project/Art/Items/"+memories[(n-1)%6]+".png");
            memory.itemSize=Vector2.one*.55f;
            foreach(var item in level.items)
            {
                string folded=item.itemId.StartsWith("shirt_blue")?"fold_shirt":
                    item.itemId.StartsWith("jeans")?"fold_jeans":item.itemId.StartsWith("hoodie")?"fold_hoodie":
                    item.itemId.StartsWith("throw_blanket")?"fold_blanket":null;
                if(folded!=null)
                {
                    item.category=ItemCategory.Clothes;
                    item.foldedSprite=TidyRoomLevelGenerator.LoadSpriteAt($"Assets/_Project/Art/Items/{folded}.png");
                }
            }
        }
    }
}
