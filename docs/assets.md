# Asset provenance

- Research sedan (`Assets/VectorLab/Sedan.json`): procedural geometry made for this project.

Future vehicle assets require a source URL, license, attribution if applicable, asset hash, coordinate system, dimensions and separate body/wheel/panel mapping. Do not assume the project's license covers third-party assets.

## Gourami (first car of the game)

- Source: [Gourami - Luxury Saloon](https://sketchfab.com/3d-models/gourami-luxury-saloon-bf29aca039c447ab913608e3f6818875) by Fishboe (https://sketchfab.com/ministephen), glTF download, SHA-256 of the zip `28bb7e9a7e42ed54e3bafba0e9d06a6f70c35574af611511da89d64425e30bbc`.
- License: CC BY 4.0. This work is based on "Gourami - Luxury Saloon" by Fishboe licensed under CC-BY-4.0. Full note: `Assets/VectorLab/Game/Cars/Gourami-license.txt`. The main menu names the maker when the car row has the focus.
- Changes: scaled to .93, wheelbase stretched to 3.3 m and overhangs shortened to fit the soft body frame, long triangles split, one wheel taken out and used four times, scene floor removed, glass made transparent, a plain cabin (seats, dashboard, steering wheel, lining) added.
- Result: `Assets/VectorLab/Game/Cars/Resources/Gourami.bytes`, made by `node tools/CarImport/gourami.cjs <gltf folder> <output>` and then `node tools/CarImport/tuck.cjs <output>`, SHA-256 `f5c7516478336fe3c5e2e05af2130532fddaade157898cfcaca101868ce2129c`. +X right, +Y up from the ground, +Z forward, metres. Body, glass, wheel and caliper are separate parts; seven windows; no separate doors or bonnet.

## Rocketbox people (the town)

- Source: [Microsoft Rocketbox Avatar Library](https://github.com/microsoft/Microsoft-Rocketbox), branch master, 150 files (16 adults, 56 moves, licence), each checked against the git hash GitHub lists for it.
- License: MIT, copyright (c) 2020 Microsoft. Full text: `Assets/VectorLab/Game/City/Rocketbox-license.txt`; it has to travel with every release.
- People: Female_Adult 01, 03, 05, 08, 11, 14; Male_Adult 01, 04, 05, 08, 12, 16; Business_Female 01, 03; Business_Male 01, 04. No children, because people can be hit by cars.
- Changes: 81 bones joined into 22, two simpler shapes for further away, pictures shrunk to 1024 pixels, fifteen moves each for women and for men: standing (4 ways), three walks, three runs, telephone at the ear and in the hand, talking, listening, holding an umbrella and sitting, and seven that happen once: starting and stopping a walk and a run, and three turns on the spot. The fall and the way up again are our own (`PersonFall`).
- Pictures: `node tools/PeopleImport/textures.cjs <library> <png folder>`, then `tools/PeopleImport/convert.ps1`.
- Result: `Assets/VectorLab/Game/City/Resources/People/People.bytes`, made in Unity by `VectorLab.PeopleImport.Create` with `VECTOR_ROCKETBOX` naming the library's folders with ; between them, SHA-256 `b48b6867964a4fe8655f7b92506123cf0879f119b2d2aeaa7e54e4d2d4954a32`. +X right, +Y up from the soles, +Z forward, metres.
- Other clothes: `<name>_body_color_2.jpg` and `_3.jpg` beside them are the same pictures with the cloth dyed, made by `node tools/PeopleImport/variants.cjs <library> <out>` and then `convert.ps1`; skin and shoes stay.

## Street furniture (the town)

- Source: [Poly Haven](https://polyhaven.com/models), CC0, 1k glTF downloads: fire_hydrant, metal_trash_can, utility_box_01, planter_box_01, water_manhole_cover.
- License: CC0 1.0, nothing has to be named; we thank them anyway.
- Changes: 700 to 1700 triangles each, one sheet of pictures for all, the cover pressed nearly level with the road, painted metal made less shiny.
- Result: `Street.bytes` (SHA-256 `93aaccba2f2e684d886c8af2803cab44bf63ab5da94fc7c16cec79991a578184`) with its pictures in `Assets/VectorLab/Game/City/Resources/Street/`, made by `node tools/StreetImport/street.cjs <downloads> <out>` and `tools/StreetImport/maps.ps1`.

## Traffic, petrol pumps and umbrella (the town)

- Sources, all on Sketchfab, glTF downloads, CC BY 4.0:
  - [Generic passenger car pack](https://sketchfab.com/3d-models/generic-passenger-car-pack-20f9af9b8a404d5cb022ac6fe87f21f5) by Comrade1280, zip SHA-256 `a2d97d1a437d1e6dd6f02c4b0d879b7ccdac28993b056bd4b99896476dd96d4a`
  - [Generic civil service vehicles pack](https://sketchfab.com/3d-models/generic-civil-service-vehicles-pack-8ff2a13f30914932a70c7950cfa58465) by Comrade1280 (taxi, van and city bus), `febac26bb9f58346ba0c55ed8ed4edd86aba158230540d7faa4e39a987a670b4`
  - [Fuel dispenser - Free 3D Model](https://sketchfab.com/3d-models/fuel-dispenser-free-3d-model-1fea5ae6b223449b8f7ed6ecefda1c3d) by Horrd, `ae511f8ebb8fecceade24bfe772f57babb9a437b0599609f7ce4128f746c1725`
  - [Elegant umbrella](https://sketchfab.com/3d-models/elegant-umbrella-ca9bb8c8ffc640c6a9be8ad5f341c9c4) by Araon, `ebad9bedddcb59f482a6341ab321393dadb8206ab61abd4edd8bac12c3b3546e`
- Full notes: `Assets/VectorLab/Game/City/Fleet-license.txt`; it has to travel with every release.
- Changes: see the end of that file. Decals with writing were left out.
- Result: `Fleet.bytes` (SHA-256 `d92fa5cae8709bae0858e753ff38fcfc5fd1024da3f67f96f9861764b72be983`) and `Props.bytes` (`3e44028bb77b916bc981e4add0d213d7a2d559f7fc06b9212a8e82b3d87132f5`) with their pictures in `Assets/VectorLab/Game/City/Resources/Fleet/`, made by `make.cjs`, `props.cjs` and `jpg.ps1` in `tools/FleetImport` with `VECTOR_FLEET` naming the folder of the unpacked downloads. +X right, +Y up from the ground, +Z forward, metres.

The city bus is a file of its own: `Bus.bytes` (`3a5687034449f5b786127aae75572ea0c4024eab8af51f619908283aec77e97b`) with a picture for every line (`Bus_blue.jpg`, `Bus_green.jpg`, `Bus_yellow.jpg`), made by `node tools/FleetImport/make.cjs <out> bus` and `jpg.ps1`. Its doors are cut out and its inside is made when the game starts (`Game/City/BusModel.cs`).

## Photographed surfaces (ground, walls and trees)

- Source: [ambientCG](https://ambientcg.com), 2K-JPG packages, downloaded on 2026-12-26. Zip SHA-256:
  - Asphalt033 `ad7193b7635b1c7e20c1b70e3d55d0cf68166dd98c7b4c43850d13ffa1ac1b42`
  - Bark001 `bb7b274ed01fa4ec0a5df3d6ce6aa2bd613831f88fe6a747c54f7f3f9a92cc85`
  - Bricks105 `15056e8914909386c38a5d8e9a90b42f6bfae2749d2543a7bb423ff0ecf78060`
  - Concrete034 `fafd7cd3aee2b703abbb12b7810ef565ab76ac7ea3b1ea9a73b088e423e670b3`
  - Grass005 `89183d8dceabc3c23a26978f426e1662143dd2f84f1dc3586a1592d101e5234b`
  - LeafSet009 `10768ea431448f81285e6e0348c8e95cb3c22ddc3c1d1439b3ae29b0e54217cc`
  - PavingStones138 `fe4eba57099a904f120a23041ef0caa3d20cf2a48191594ca1bb3479493561ee`
- License: CC0 1.0, nothing has to be named; we thank them anyway.
- Use: grain of roads (Asphalt033), brick fronts (Bricks105), concrete, gutters, plastered fronts and paving blocks (Concrete034), lawns (Grass005), trunks (Bark001), leaves and the sprays of the street trees (LeafSet009), paths of the parks (PavingStones138).
- Changes: colours toned to the town, wide spots evened out so that repeats do not show, most of them turned into HDRP detail pictures over our own wide pictures, leaves cut out and put together in bunches.
- Result: `AsphaltDetail`, `Brick*`, `CastDetail`, `Concrete`, `GrassDetail`, `Bark*`, `LeafClump`, `Sprays` and `Cobbles*` in `Assets/VectorLab/Game/Hdrp/Resources/Surfaces/`, made by `tools/SurfaceMaps/raw.ps1` for each .jpg and then `node tools/SurfaceMaps/surfaces.cjs <Surfaces folder> <Name...>` with `PHOTOS` naming the folder of the .raw files.

## Streets made over (the old town of Seoyul)

- Source: [Poly Haven](https://polyhaven.com), CC0, downloaded on 2026-12-28, each file checked against the MD5 that the site lists for it.
  - Models, 1k glTF: jacaranda_tree, modular_electricity_poles, modular_electric_cables, exterior_aircon_unit, rollershutter_door, rollershutter_window_03, power_box_01, modular_metal_gutter, utility_box_02, plastic_monobloc_chair_01, trashbag, plastic_crate_02, cardboard_box_01, planter_box_02, potted_plant_04.
  - Walls, 2k JPG: rectangular_facade_tiles, square_tiled_wall, red_brick_03, white_stucco, grey_plaster_03, granite_tile_03.
- License: CC0 1.0, nothing has to be named; we thank them anyway.
- Changes: two or three plainer shapes of each thing; one sheet of pictures for all of them; painted metal made less metallic; the crate blue, the rain pipe grey and not metallic, the long tiles ivory; of the square tiles only the light rows, not the brown ones. Of the tree, every sprig became one flat card, the twigs under the leaves were left out, the stem was made longer and the crown narrower, so that it stands in a street.
- Not used yet: the shutters are converted but stand nowhere. shrub_03 and modular_pipes_plastic_01 were downloaded and left out.
- Result: `Models.bytes` (SHA-256 `aa63bfbc90309bb4c63c17eb58338b6a8098289351af83fdffef3c825ef3fa1a`) with its pictures in `Assets/VectorLab/Game/City/Resources/Seoul/`, made by `node --max-old-space-size=8000 tools/SeoulImport/models.cjs <downloads> <out>` and `bash tools/SeoulImport/pictures.sh <downloads> <out>`; the materials `Seoul*.mat` by `VectorLab.MapMaterialSetup.Create`. Placed all over the old town by `SpatialCityRebuilt.cs`, three of the walls a second time in other colours; `CityViewModels.cs` keeps only the things about the eye. `-vector-old-street` shows the town as it was.

## Inside shops, stations and trains

- Source: [Poly Haven](https://polyhaven.com), downloaded 2026-12-28: 1k glTF of BarberShopChair_01, SchoolChair_01, carrot_cake, coffee_table_round_01, croissant, dining_chair_02, fire_alarm, food_apple_01, hamburger_buns, korean_fire_extinguisher_01, long_life_food, metal_office_desk, metal_stool_01, modern_arm_chair_01, modern_ceiling_lamp_01, modular_airduct_rectangular_01, modular_street_seating, potted_plant_02 (with its leaves_alpha picture), round_wooden_table_01, security_camera_01, sofa_02, standing_chalkboard_01, strawberry_chocolate_cake, wall_clock; 2k pictures of wood_floor, laminate_floor_02, terrazzo_tiles, long_white_tiles, rubber_tiles, velour_velvet, fabric_leather_01; granite_tile_03, white_stucco and red_brick_03 from before.
- License: CC0 1.0, nothing has to be named; we thank them anyway.
- Changes: 100 to 2600 triangles each, one sheet of pictures for all, dark wood and leather made lighter, cloth and leather dyed for seats, the bench put together from its parts; the surfaces evened out to a middle grey, so that every room keeps its own colours and takes only the pattern.
- Result: `RoomModels.bytes` (SHA-256 `28244e9c9df9273f22c78edad24724ceb190b3efbadeee8b19700e0517014d7f`) with `RoomThings*.jpg`, made by `node tools/RoomImport/things.cjs <downloads> <out>`, and `RoomSurfaces*.jpg`, made by `bash tools/RoomImport/surfaces.sh <folder> <out>`, all in `Assets/VectorLab/Game/City/Resources/Rooms/`.

## Announcements of the underground

- Made on 2026-12-28 with speech models on this computer; only the recordings are part of the game, no model and no program.
  - Korean: [MeloTTS-Korean](https://huggingface.co/myshell-ai/MeloTTS-Korean), MIT, copyright (c) 2024 MyShell.ai.
  - English and Japanese: [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M), voices `af_heart` and `jf_alpha`, Apache-2.0.
  - Chinese: [Kokoro-82M-v1.1-zh](https://huggingface.co/hexgrad/Kokoro-82M-v1.1-zh), voice `zf_001`, Apache-2.0.
- For the melody of the Korean sentences MeloTTS reads the text with the language model [bert-kor-base](https://huggingface.co/kykim/bert-kor-base), which names no licence; nothing of it is in the game.
- Changes: silence cut off, all equally loud. The game itself makes them sound like the loudspeakers of a car or a station.
- The five stations of 2026-12-28 (Seoyul Station, City Hall, Gyeongbokgung, Ginkgo, Seoyul Nat'l Univ.) were recorded the same way; for Japanese the script also needs the dictionary [UniDic](https://pypi.org/project/unidic/) (BSD), of which nothing is in the game.
- Result: 134 Ogg files in `Assets/VectorLab/Game/City/Resources/Voices/Metro/`, made by `python tools/Announcements/make.py <MeloTTS checkout> <out>`. The words are in that script.

## Seoyul Station, City Hall, Gwanghwamun Square and Gyeongbokgung

- Nothing was taken from anywhere: no models, no photographs, no plans. The buildings are made in code, in `SpatialCityPalace.cs`, `SpatialCityCivic.cs`, `SpatialCityLandmarks.cs` and `SpatialCityMonuments.cs` under `Assets/VectorLab/Research/`, after what these places are generally known to look like. They are neither to scale nor surveyed.
- The beasts before the gate, those on its roofs and the two statues are kneaded from soft shapes in `SpatialCitySculpture.cs`. The faces of the statues are nobody's portrait.
- Their surfaces are calculated by `node tools/SurfaceMaps/surfaces.cjs` (`Ashlar`, `Giwa`, `Plaza`, `Court`, each with its `Normal`) or drawn as pages and photographed by a browser, `node tools/SurfaceMaps/pages.cjs palace|boards <picture> <work folder>` (`Dancheong`, `Boards`). The firms, trains and exhibitions on the boards are invented.
- The water of the fountains is a shader of our own, `VectorLabFountain.shader`. The coats, hats and spears of the guards are made in `CityViewVisitors.cs`; the people in them are the Rocketbox people above.
- Their name boards are `CitySign.png` in `Assets/VectorLab/Game/Hdrp/Resources/Surfaces/`, drawn by `node tools/SurfaceMaps/citysign.cjs <pictures> <work folder>`.
- The boards of the underground, `MetroSign.png`, are drawn by `node tools/SurfaceMaps/metro.cjs <pictures> <work folder>`.

## Smartphone UI, sounds and the tow truck

- Made in code for this project (no third-party copyrighted logos, fonts, icons or ringtones):
  - Smartphone frame, wallpapers, icons, status bar, animations, camera and apps (`Assets/VectorLab/Game/Phone/RefinedSkinPreviewPhone*.cs`, `PhoneOs.cs`).
  - Procedural UI tones, shutter and ringtone (`RefinedSkinPreviewPhone.cs`), reversing beep and winch of the tow truck (`RefinedSkinPreviewDispatch.cs`).

## Everyday city ambience, citizen voices and footsteps (`LivingAudio`)

- Studio foley & crowd ambience: [The Red Library](https://archive.org/details/Red_Library_Footsteps_1) on Internet Archive (`Red_Library_Footsteps_1..4`, `Red_Library_Crowds_Indoor_1`, `Red_Library_Crowds_Outdoor`, `Red_Library_Voices_Mixed`).
  - License: CC0 1.0 Universal Public Domain Dedication (`https://creativecommons.org/publicdomain/zero/1.0/`).
- Field recordings (including Seoul subway station, Seoul park birds, Yangjaecheon crickets, Korean conversation, cafe, mini-market, city fountain, and subway train ride): [Radio Aporee](https://archive.org/details/aporee_46845_53191) on Internet Archive (`aporee_46845_53191`, `aporee_17552_20430`, `aporee_31082_35727`, `aporee_74573_87272`, `aporee_36745_42107`, `aporee_46843_53189`, `aporee_46847_53193`, `aporee_51618_58912`).
  - License: Public Domain Mark 1.0 (`https://creativecommons.org/publicdomain/mark/1.0/`).
- Changes: footsteps and running breaths sliced at transient onsets into individual mono Ogg Vorbis clips (`Resources/LivingAudio/Steps/`, 64 files); ambiences normalized and overlap-crossfaded into seamless 9–16 s stereo loops including quiet/empty base layers for crowd-responsive mixing (`Resources/LivingAudio/Ambience/`, 13 files); laughter snippets (`Resources/LivingAudio/Voices/laugh_0..2.ogg`).
- Korean citizen phone & topic-matched conversation voices (`Resources/LivingAudio/Voices/{phone,street,dining,park,spot}_{m,w}_*.ogg`, 116 clips): generated at high bitrate (24 kHz 96 kbps / Opus) with Microsoft Edge Korean & Multilingual v2 Neural TTS (`ko-KR-InJoonNeural`, `ko-KR-HyunsuMultilingualNeural`, `ko-KR-SunHiNeural`, `en-US-BrianMultilingualNeural`, `en-US-AvaMultilingualNeural`, `en-US-EmmaMultilingualNeural`) across 6 male and 6 female vocal personas and 5 everyday Seoul topics.
  - Tow truck livery, Hangul stroke glyphs, amber lamps, mast, boom, hook, cable, wheel lift and the uniform of its driver (`Assets/VectorLab/Game/City/CityViewServices.cs`, built on top of the existing `Fleet.bytes` and `People.bytes` assets).
