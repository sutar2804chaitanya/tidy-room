# Keepsill · Room Stories asset sources

Paths below are relative to Assets/_Project unless otherwise noted. This register describes provenance. It does not establish exclusive rights to generated imagery.

## Original work for this project

| Files | Source |
| --- | --- |
| Resources/Tidy/star_badge.png and coin_house.png | Original OpenAI image generation for Keepsill. A faceless enamel star with a glint and a house embossed on a coin. These replace both reward cells from StickerBook at runtime. |
| Resources/Tidy/Keepsill.png and Store/Icon.png | Original OpenAI image generation for this project. An arched sunset window and an envelope with a leaf. RoomFlowCheck exports the 512 px store copy. |
| Resources/Tidy/HomeWall.png | OpenAI built-in image generation, empty warm sunroom painting |
| Resources/Tidy/HomeKit.png | Same tool, transparent curtain, cloud, plant, chair, cabinet, lamp, books, rug and basket sheet |
| Resources/Tidy/HomePet.png and Sprig.png | Same tool, original blue and white kitten with leaf and gold scarf, animation parts and mascot poses |
| Art/Items/brush_jar.png | Same tool, illustrated ceramic jar of brushes |
| Art/Items/paint_row.png | Same tool, new three-jar row using the supplied paint_jars.png as a style reference. The original group remains available for free decorating. |
| Resources/Tidy/RoomGoods.png, StickerBook.png and Pip.png | Built-in image generation. See [recorded prompts](Assets/_Project/Art/PolishSources.md). Pip.png is the prior mascot sheet. |
| Art/Rooms/chapter_*_polish.png, chapter_22_restored.png and Art/Sheets/Keepsakes.png | Generated for this project, documented in the same art notes. Chapter paintings use earlier room illustrations as references. |
| Resources/Tidy/Birdsong.wav and Purr.wav | Synthesized with [HomeSounds.cjs](Tools/HomeSounds.cjs), no recorded samples |
| Audio/bgm_cozy.wav, Audio/sfx_{pick,place,reject,win}.wav, Resources/Tidy/{Tap,PipChirp,Bubbles,Coin,Star,Timeout}.wav | Original synthesis and composition in [ComposeTidyRoom.cjs](Tools/ComposeTidyRoom.cjs) |
| Audio/sfx_{click,coin,star,fail}.wav | Project tone sequences in Scripts/Editor/ProceduralAudioGenerator.cs |
| Home window frame, sky, foliage silhouettes, light and dust, room journal layout | Procedural graphics and UI composition in LiveHome.cs, RoomStyle.cs and LevelSelectUI.cs |

## Fonts

- Baloo 2 SemiBold and ExtraBold by Ek Type, distributed with the [SIL Open Font License](Assets/_Project/Resources/Tidy/OFL.txt). Keep that notice with redistributed fonts.
- Liberation Sans and its TextMesh Pro SDF, supplied via Unity TMP Essential Resources. Retain the [Liberation Sans OFL notice](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt).

## Legacy files pending source confirmation

The following were supplied with the project. Local filenames and repository history alone do not establish commercial permission. Confirm authorship or retain the vendor receipt and redistribution terms before release. This includes source sheets used for derivatives.

- Art/Rooms/room_*.jpg, bath_v2.png, dream_v2.png and original chapter_NN.png.
- Art/Sheets/sheet_1_bedroom_kids.jpg, sheet_2_kitchen_bath.jpg, sheet_3_living_office.jpg, sheet_4_studio_garden.jpg, props_v2.png and rooms_v2.png. Art/Items/*.png except brush_jar.png are inherited props and cutouts.
- Art/UI/btn_*.png, panel_*.png, splash_bg.jpg, TeddyFaces.png, TidyIcon.png and Resources/Tidy/TutorialHand.png.

Unity built-in engine and TextMesh Pro package resources remain subject to their respective package notices. No new third-party asset packs, recordings or fonts were imported for the live home.

## File inventory

The table covers the 160 PNG, JPG, font and sound source files in Assets at the time of the audit. Atlas entries and screenshots inherit their source rights. Stored historical screenshots and unused cells in StickerBook are not current promotional materials.

- **Generated** means project-specific OpenAI image output, subject to the generating account's applicable terms. No stock licence is claimed. Keep the generation record and confirm the account terms before commercial submission.
- **Generated from legacy** means generated art that used a project-supplied reference. Confirm rights to the reference.
- **Legacy** means the supplied project has no identified creator or licence on file. Release clearance is pending for each of these files.
- **HomeSounds**, **ComposeTidyRoom** and **ProceduralAudioGenerator** refer to the generator sources above. They are project compositions without third-party sample licences. Confirm ownership of the inherited project code and compositions.
- **OFL** refers to the font-specific SIL notices linked above.

| File | Origin and rights basis |
| --- | --- |
| `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` | OFL |
| `Assets/_Project/Art/Items/alex_letter.png` | Legacy |
| `Assets/_Project/Art/Items/bath_towel.png` | Legacy |
| `Assets/_Project/Art/Items/biscuit.png` | Legacy |
| `Assets/_Project/Art/Items/blocks.png` | Legacy |
| `Assets/_Project/Art/Items/bowl.png` | Legacy |
| `Assets/_Project/Art/Items/brass_key.png` | Legacy |
| `Assets/_Project/Art/Items/brushes.png` | Legacy |
| `Assets/_Project/Art/Items/brush_jar.png` | Generated |
| `Assets/_Project/Art/Items/canvas.png` | Legacy |
| `Assets/_Project/Art/Items/client_folder.png` | Legacy |
| `Assets/_Project/Art/Items/coffee.png` | Legacy |
| `Assets/_Project/Art/Items/cupcake.png` | Legacy |
| `Assets/_Project/Art/Items/cushion_1.png` | Legacy |
| `Assets/_Project/Art/Items/dino_plush.png` | Legacy |
| `Assets/_Project/Art/Items/dry_leaves.png` | Legacy |
| `Assets/_Project/Art/Items/envelope.png` | Legacy |
| `Assets/_Project/Art/Items/fold_blanket.png` | Legacy |
| `Assets/_Project/Art/Items/fold_hoodie.png` | Legacy |
| `Assets/_Project/Art/Items/fold_jeans.png` | Legacy |
| `Assets/_Project/Art/Items/fold_shirt.png` | Legacy |
| `Assets/_Project/Art/Items/hoodie.png` | Legacy |
| `Assets/_Project/Art/Items/jeans.png` | Legacy |
| `Assets/_Project/Art/Items/laptop.png` | Legacy |
| `Assets/_Project/Art/Items/lotion.png` | Legacy |
| `Assets/_Project/Art/Items/magnifier.png` | Legacy |
| `Assets/_Project/Art/Items/maya_ticket.png` | Legacy |
| `Assets/_Project/Art/Items/milk_carton.png` | Legacy |
| `Assets/_Project/Art/Items/notebook.png` | Legacy |
| `Assets/_Project/Art/Items/novel.png` | Legacy |
| `Assets/_Project/Art/Items/paint_jars.png` | Legacy |
| `Assets/_Project/Art/Items/paint_row.png` | Generated from legacy |
| `Assets/_Project/Art/Items/palette.png` | Legacy |
| `Assets/_Project/Art/Items/paper_ball.png` | Legacy |
| `Assets/_Project/Art/Items/pasta_box.png` | Legacy |
| `Assets/_Project/Art/Items/pearls.png` | Legacy |
| `Assets/_Project/Art/Items/peel_trash.png` | Legacy |
| `Assets/_Project/Art/Items/pens.png` | Legacy |
| `Assets/_Project/Art/Items/pet_brush.png` | Legacy |
| `Assets/_Project/Art/Items/pillow.png` | Legacy |
| `Assets/_Project/Art/Items/plate_stack.png` | Legacy |
| `Assets/_Project/Art/Items/plushie.png` | Legacy |
| `Assets/_Project/Art/Items/potted_plant.png` | Legacy |
| `Assets/_Project/Art/Items/rag_trash.png` | Legacy |
| `Assets/_Project/Art/Items/remote.png` | Legacy |
| `Assets/_Project/Art/Items/rubber_duck.png` | Legacy |
| `Assets/_Project/Art/Items/sam_polaroid.png` | Legacy |
| `Assets/_Project/Art/Items/seed_packets.png` | Legacy |
| `Assets/_Project/Art/Items/shampoo.png` | Legacy |
| `Assets/_Project/Art/Items/shirt_blue.png` | Legacy |
| `Assets/_Project/Art/Items/sketchbook.png` | Legacy |
| `Assets/_Project/Art/Items/snack_wrapper.png` | Legacy |
| `Assets/_Project/Art/Items/spatula.png` | Legacy |
| `Assets/_Project/Art/Items/spice_jar.png` | Legacy |
| `Assets/_Project/Art/Items/stapler.png` | Legacy |
| `Assets/_Project/Art/Items/sticky_trash.png` | Legacy |
| `Assets/_Project/Art/Items/sun_hat.png` | Legacy |
| `Assets/_Project/Art/Items/teapot.png` | Legacy |
| `Assets/_Project/Art/Items/terracotta_pot.png` | Legacy |
| `Assets/_Project/Art/Items/throw_blanket.png` | Legacy |
| `Assets/_Project/Art/Items/tissue_trash.png` | Legacy |
| `Assets/_Project/Art/Items/tongs.png` | Legacy |
| `Assets/_Project/Art/Items/toothbrush.png` | Legacy |
| `Assets/_Project/Art/Items/ui_dustbin.png` | Legacy |
| `Assets/_Project/Art/Items/ui_hand.png` | Legacy |
| `Assets/_Project/Art/Items/watering_can.png` | Legacy |
| `Assets/_Project/Art/Items/yarn.png` | Legacy |
| `Assets/_Project/Art/Rooms/bath_v2.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_06.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_06_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_07.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_07_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_08.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_08_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_11.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_11_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_12.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_12_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_13.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_13_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_14.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_14_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_15.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_15_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_16.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_16_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_17.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_17_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_18.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_18_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_19.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_19_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_20.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_20_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_21.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_21_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_22.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_22_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_22_restored.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/chapter_23.png` | Legacy |
| `Assets/_Project/Art/Rooms/chapter_23_polish.png` | Generated from legacy |
| `Assets/_Project/Art/Rooms/dream_v2.png` | Legacy |
| `Assets/_Project/Art/Rooms/room_bathroom.jpg` | Legacy |
| `Assets/_Project/Art/Rooms/room_bedroom.jpg` | Legacy |
| `Assets/_Project/Art/Rooms/room_greenhouse.jpg` | Legacy |
| `Assets/_Project/Art/Rooms/room_kids.jpg` | Legacy |
| `Assets/_Project/Art/Rooms/room_kitchen.jpg` | Legacy |
| `Assets/_Project/Art/Rooms/room_living.jpg` | Legacy |
| `Assets/_Project/Art/Rooms/room_office.jpg` | Legacy |
| `Assets/_Project/Art/Rooms/room_studio.jpg` | Legacy |
| `Assets/_Project/Art/Sheets/Keepsakes.png` | Generated |
| `Assets/_Project/Art/Sheets/props_v2.png` | Legacy |
| `Assets/_Project/Art/Sheets/rooms_v2.png` | Legacy |
| `Assets/_Project/Art/Sheets/sheet_1_bedroom_kids.jpg` | Legacy |
| `Assets/_Project/Art/Sheets/sheet_2_kitchen_bath.jpg` | Legacy |
| `Assets/_Project/Art/Sheets/sheet_3_living_office.jpg` | Legacy |
| `Assets/_Project/Art/Sheets/sheet_4_studio_garden.jpg` | Legacy |
| `Assets/_Project/Art/UI/btn_blue.png` | Legacy |
| `Assets/_Project/Art/UI/btn_green.png` | Legacy |
| `Assets/_Project/Art/UI/btn_grey.png` | Legacy |
| `Assets/_Project/Art/UI/btn_orange.png` | Legacy |
| `Assets/_Project/Art/UI/btn_purple.png` | Legacy |
| `Assets/_Project/Art/UI/btn_red.png` | Legacy |
| `Assets/_Project/Art/UI/panel_blue.png` | Legacy |
| `Assets/_Project/Art/UI/panel_cream.png` | Legacy |
| `Assets/_Project/Art/UI/splash_bg.jpg` | Legacy |
| `Assets/_Project/Art/UI/TeddyFaces.png` | Legacy |
| `Assets/_Project/Art/UI/KeepsillForeground.png` | Generated from the original Keepsill window and letter with the built-in image tool, transparent Android launcher foreground |
| `Assets/_Project/Art/UI/KeepsillTeal.png` | Original solid RGB (0,65,72) Android launcher backdrop, created locally, no third-party artwork |
| `Assets/_Project/Art/UI/TidyIcon.png` | Legacy |
| `Assets/_Project/Audio/bgm_cozy.wav` | ComposeTidyRoom |
| `Assets/_Project/Audio/sfx_click.wav` | ProceduralAudioGenerator |
| `Assets/_Project/Audio/sfx_coin.wav` | ProceduralAudioGenerator |
| `Assets/_Project/Audio/sfx_fail.wav` | ProceduralAudioGenerator |
| `Assets/_Project/Audio/sfx_pick.wav` | ComposeTidyRoom |
| `Assets/_Project/Audio/sfx_place.wav` | ComposeTidyRoom |
| `Assets/_Project/Audio/sfx_reject.wav` | ComposeTidyRoom |
| `Assets/_Project/Audio/sfx_star.wav` | ProceduralAudioGenerator |
| `Assets/_Project/Audio/sfx_win.wav` | ComposeTidyRoom |
| `Assets/_Project/Resources/Tidy/Baloo2-ExtraBold.ttf` | OFL |
| `Assets/_Project/Resources/Tidy/Baloo2-SemiBold.ttf` | OFL |
| `Assets/_Project/Resources/Tidy/Birdsong.wav` | HomeSounds |
| `Assets/_Project/Resources/Tidy/Bubbles.wav` | ComposeTidyRoom |
| `Assets/_Project/Resources/Tidy/Coin.wav` | ComposeTidyRoom |
| `Assets/_Project/Resources/Tidy/coin_house.png` | Generated |
| `Assets/_Project/Resources/Tidy/HomeKit.png` | Generated |
| `Assets/_Project/Resources/Tidy/HomePet.png` | Generated |
| `Assets/_Project/Resources/Tidy/HomeWall.png` | Generated |
| `Assets/_Project/Resources/Tidy/Keepsill.png` | Generated |
| `Assets/_Project/Resources/Tidy/Pip.png` | Generated |
| `Assets/_Project/Resources/Tidy/PipChirp.wav` | ComposeTidyRoom |
| `Assets/_Project/Resources/Tidy/Purr.wav` | HomeSounds |
| `Assets/_Project/Resources/Tidy/RoomGoods.png` | Generated |
| `Assets/_Project/Resources/Tidy/Sprig.png` | Generated |
| `Assets/_Project/Resources/Tidy/Star.wav` | ComposeTidyRoom |
| `Assets/_Project/Resources/Tidy/star_badge.png` | Generated |
| `Assets/_Project/Resources/Tidy/StickerBook.png` | Generated |
| `Assets/_Project/Resources/Tidy/Tap.wav` | ComposeTidyRoom |
| `Assets/_Project/Resources/Tidy/Timeout.wav` | ComposeTidyRoom |
| `Assets/_Project/Resources/Tidy/TutorialHand.png` | Legacy |
