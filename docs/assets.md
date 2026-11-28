# Asset provenance

- Bundled stylized mesh: Kenney Car Kit, CC0, https://kenney.nl/assets/car-kit . The previous prototype contains a compact derivative mesh.
- Default sedan: procedural geometry preserved from the previous prototype.
- Optional Quaternius Cars Pack: https://quaternius.com/packs/cars.html (CC0). The inherited prototype fetches a third-party hosted GLB on explicit user action; availability and binary provenance must be checked before bundling. It is not part of the static build.
- User-supplied GLB: local import, existing parser supports only uncompressed triangle geometry and base colors, not textures. No automatic upload.

Future vehicle assets require a source URL, license, attribution if applicable, asset hash, coordinate system, dimensions and separate body/wheel/panel mapping. Do not assume the project's license covers third-party assets.
