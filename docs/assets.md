# Asset provenance

- Bundled stylized mesh: Kenney Car Kit, CC0, https://kenney.nl/assets/car-kit . The previous prototype contains a compact derivative mesh.
- Default sedan: procedural geometry preserved from the previous prototype.
- Optional Quaternius Cars Pack: https://quaternius.com/packs/cars.html (CC0). The inherited prototype fetches a third-party hosted GLB on explicit user action; availability and binary provenance must be checked before bundling. It is not part of the static build.
- User-supplied GLB: local import, existing parser supports only uncompressed triangle geometry and base colors, not textures. No automatic upload.

Future vehicle assets require a source URL, license, attribution if applicable, asset hash, coordinate system, dimensions and separate body/wheel/panel mapping. Do not assume the project's license covers third-party assets.

## Gourami (first car of the game)

- Source: [Gourami - Luxury Saloon](https://sketchfab.com/3d-models/gourami-luxury-saloon-bf29aca039c447ab913608e3f6818875) by Fishboe (https://sketchfab.com/ministephen), glTF download, SHA-256 of the zip `28bb7e9a7e42ed54e3bafba0e9d06a6f70c35574af611511da89d64425e30bbc`.
- License: CC BY 4.0. This work is based on "Gourami - Luxury Saloon" by Fishboe licensed under CC-BY-4.0. Full note: `Assets/VectorLab/Game/Cars/Gourami-license.txt`. The main menu names the maker when the car row has the focus.
- Changes: scaled to .93, wheelbase stretched to 3.3 m and overhangs shortened to fit the soft body frame, long triangles split, one wheel taken out and used four times, scene floor removed, glass made transparent, a plain cabin (seats, dashboard, steering wheel, lining) added.
- Result: `Assets/VectorLab/Game/Cars/Resources/Gourami.bytes`, made by `node tools/CarImport/gourami.cjs <gltf folder> <output>`, SHA-256 `2d29a7127a0de70b81dd6c6043c511162725616485833bcee84d5851e7119f57`. +X right, +Y up from the ground, +Z forward, metres. Body, glass, wheel and caliper are separate parts; seven windows; no separate doors or bonnet.

## Rocketbox people (the town)

- Source: [Microsoft Rocketbox Avatar Library](https://github.com/microsoft/Microsoft-Rocketbox), branch master, 104 files (16 adults, 10 moves, licence), each checked against the git hash GitHub lists for it.
- License: MIT, copyright (c) 2020 Microsoft. Full text: `Assets/VectorLab/Game/City/Rocketbox-license.txt`; it has to travel with every release.
- People: Female_Adult 01, 03, 05, 08, 11, 14; Male_Adult 01, 04, 05, 08, 12, 16; Business_Female 01, 03; Business_Male 01, 04. No children, because people can be hit by cars.
- Changes: 81 bones joined into 22, two simpler shapes for further away, pictures shrunk to 1024 pixels, one standing move and two walks for women and for men.
- Pictures: `node tools/PeopleImport/textures.cjs <library> <png folder>`, then `tools/PeopleImport/convert.ps1`.
- Result: `Assets/VectorLab/Game/City/Resources/People/People.bytes`, made in Unity by `VectorLab.PeopleImport.Create` with `VECTOR_ROCKETBOX` naming the library's folder, SHA-256 `83fc736a0b71e7488f54c1895570dbeff67676e195cbef1e269aa57d82533a5b`. +X right, +Y up from the soles, +Z forward, metres.
