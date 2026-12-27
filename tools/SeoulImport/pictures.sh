#!/usr/bin/env bash
# Pictures for the rebuilt streets out of the Poly Haven downloads (CC0): one sheet for all things, those of leaves, wire, bark and six walls.
#   bash tools/SeoulImport/pictures.sh <folder with the downloads> <output folder>
# Masks are those of HDRP: metal, shade, nothing, gloss. Painted metal is made less metallic, or it would be black in the shade.
set -euo pipefail
A=$1; O=$2; mkdir -p "$O"; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
ff(){ ffmpeg -v error -nostdin -y "$@"; }
# folder, picture for colour, picture for the rest
things=(
 "exterior_aircon_unit exterior_aircon_unit_01 exterior_aircon_unit_01" "exterior_aircon_unit exterior_aircon_unit_rusted_01 exterior_aircon_unit_rusted_01"
 "rollershutter_door rollershutter_door rollershutter_door" "rollershutter_door rollershutter_door_graffiti rollershutter_door"
 "rollershutter_window_03 rollershutter_window_03 rollershutter_window_03" "power_box_01 power_box_01 power_box_01"
 "modular_metal_gutter modular_metal_gutter modular_metal_gutter" "modular_electric_cables modular_electric_cables_boxes modular_electric_cables_boxes"
 "utility_box_02 utility_box_02 utility_box_02" "plastic_monobloc_chair_01 plastic_monobloc_chair_01 plastic_monobloc_chair_01"
 "trashbag trashbag trashbag" "plastic_crate_02 plastic_crate_02 plastic_crate_02" "cardboard_box_01 cardboard_box_01 cardboard_box_01"
 "planter_box_02 planter_box_02 planter_box_02" "potted_plant_04 potted_plant_04 potted_plant_04" "modular_electricity_poles modular_electricity_poles_pieces modular_electricity_poles_pieces")
mask="format=gbrp,split=3[a][b][c];[a]extractplanes=r[ao];[b]extractplanes=g,lutyuv=y=255-val[gloss];[c]extractplanes=b,lutyuv=y=val*0.35[metal];color=black:s=SIZExSIZE,format=gray[none];[ao][none][metal][gloss]mergeplanes=0x00102030:gbrap"
turn(){ ff -i "$1" -filter_complex "[0]scale=$3:$3:flags=lanczos,${mask//SIZE/$3}" -frames:v 1 "$2"; }
i=0; for t in "${things[@]}"; do read -r d c r <<<"$t"; n=$(printf %02d $i);
 # The crate is white in its picture; its maker colours it orange. Here it is the blue of a drinks crate.
 tint=null; [ "$c" = plastic_crate_02 ] && tint="colorchannelmixer=rr=.16:gg=.34:bb=.72"
 # Rain pipes in Seoul are grey steel, not black iron.
 [ "$c" = modular_metal_gutter ] && tint="lutrgb=r=70+val*0.75:g=72+val*0.75:b=74+val*0.75"
 (ff -i "$A/$d/textures/${c}_diff_1k.jpg" -vf "scale=1024:1024,format=rgb24,$tint" "$T/c$n.png"; ff -i "$A/$d/textures/${r}_nor_gl_1k.jpg" -vf "scale=1024:1024,format=rgb24" "$T/n$n.png"; turn "$A/$d/textures/${r}_arm_1k.jpg" "$T/m$n.png" 512
  # Painted, not bare metal, and its shade was never baked: it is zero all over, which would be black.
  if [ "$c" = modular_metal_gutter ]; then ff -i "$T/m$n.png" -vf "format=rgba,lutrgb=r=0:g=255" "$T/p$n.png"; mv "$T/p$n.png" "$T/m$n.png"; fi) & i=$((i+1)); [ $((i%6)) = 0 ] && wait; done; wait
ff -i "$T/c%02d.png" -vf tile=4x4 -frames:v 1 -q:v 3 "$O/Things.jpg" & ff -i "$T/n%02d.png" -vf tile=4x4 -frames:v 1 -q:v 3 "$O/ThingsNormal.jpg" & ff -i "$T/m%02d.png" -vf tile=4x4 -frames:v 1 "$O/ThingsMask.png" & wait
# Leaves: whatever is not black. Colour bleeds outwards under the cut so that no dark edge shows.
cut="format=rgb24,split[c][k];[k]colorkey=black:0.10:0.04,format=rgba,alphaextract[a];[c]split[s][w];[w]boxblur=6:2,lutrgb=r=clip(val*2.2\,40\,110):g=clip(val*2.2\,60\,130):b=clip(val*2.2\,20\,60)[wide];[s]colorkey=black:0.10:0.04,format=rgba[front];[wide][front]overlay=format=rgb,format=rgb24[full];[full][a]alphamerge"
ff -i "$A/jacaranda_tree/textures/jacaranda_tree_leaves_diff_1k.jpg" -filter_complex "[0]$cut" -frames:v 1 "$O/Leaves.png"
# The wire before the fans is only a cut-out.
ff -f lavfi -i color=0x2c2d2e:s=1024x1024 -i "$A/exterior_aircon_unit/textures/exterior_aircon_unit_01_opacity_1k.jpg" -filter_complex "[1]format=gray,scale=1024:1024[a];[0]format=rgb24[c];[c][a]alphamerge" -frames:v 1 "$O/Grille.png"
ff -i "$A/jacaranda_tree/textures/jacaranda_tree_branches_diff_1k.jpg" -q:v 3 "$O/Trunk.jpg"; ff -i "$A/jacaranda_tree/textures/jacaranda_tree_branches_nor_gl_1k.jpg" -q:v 3 "$O/TrunkNormal.jpg"
for w in "rectangular_facade_tiles LongTile" "square_tiled_wall SquareTile" "red_brick_03 RedBrick" "white_stucco Stucco" "grey_plaster_03 Plaster" "granite_tile_03 Granite"; do read -r d n <<<"$w"
 # The long tiles are grey green; on the fronts of Seoul they are ivory.
 paint=null; [ "$n" = LongTile ] && paint="colorchannelmixer=rr=2:gg=1.9:bb=1.82"
 # These have ten brown stripes, loud from afar; the light rows are used twice instead, the second time further along.
 rows=null; if [ "$n" = SquareTile ]; then paint="colorchannelmixer=rr=1.3:gg=1.3:bb=1.3"; p='p(mod(X+gte(Y,512)*525,1024),mod(89.6+mod(floor(Y/51.2),10)*102.4+mod(Y,51.2),1024))'; rows="format=gbrp,geq=r='$p':g='$p':b='$p',format=rgb24"; fi
 (ff -i "$A/$d/${d}_diff_2k.jpg" -vf "scale=1024:1024:flags=lanczos,format=rgb24,$rows,$paint" -q:v 3 "$O/$n.jpg"; ff -i "$A/$d/${d}_nor_gl_2k.jpg" -vf "scale=1024:1024:flags=lanczos,format=rgb24,$rows" -q:v 3 "$O/${n}Normal.jpg"; ff -i "$A/$d/${d}_arm_2k.jpg" -vf "scale=1024:1024:flags=lanczos,format=rgb24,$rows" "$T/$n.png"; turn "$T/$n.png" "$O/${n}Mask.png" 512) & done; wait
# What fails in the background is not noticed there.
for n in Things Trunk LongTile SquareTile RedBrick Stucco Plaster Granite; do test -s "$O/$n.jpg"; test -s "$O/${n}Normal.jpg"; done; test -s "$O/Leaves.png"; test -s "$O/Grille.png"
