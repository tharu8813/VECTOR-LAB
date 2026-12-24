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
