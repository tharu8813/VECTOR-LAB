#!/usr/bin/env bash
# Photographed surfaces for the inside of shops, stations and trains out of Poly Haven downloads (CC0): three sheets of eight, 2 by 4,
# which Unity takes for the layers of one picture each. Order: see VectorLabShopRoom.shader.
#   bash tools/RoomImport/surfaces.sh <folder with "Poly Haven" and "Poly Haven 실내"> <output folder>
# Colours are evened out to a middle grey: the room keeps its own colours and only takes the pattern from here.
set -euo pipefail
A=$1; O=$2; mkdir -p "$O"; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
list=("Poly Haven 실내/wood_floor" "Poly Haven 실내/laminate_floor_02" "Poly Haven/granite_tile_03" "Poly Haven 실내/terrazzo_tiles" "Poly Haven/white_stucco" "Poly Haven 실내/long_white_tiles" "Poly Haven 실내/rubber_tiles" "Poly Haven/red_brick_03")
i=0; for d in "${list[@]}"; do
  f(){ find "$A/$d" -maxdepth 1 -iname "*$1*.jpg" | head -1; }
  c=$(f diff); n=$(f nor_gl); m=$(f arm); [ -n "$c" ] && [ -n "$n" ] && [ -n "$m" ] || { echo "missing pictures in $d"; exit 1; }
  mean=$(ffmpeg -v error -nostdin -i "$c" -vf scale=1:1:flags=area,format=rgb24 -f rawvideo - | od -An -tu1 | awk '{print $1,$2,$3}'); read -r r g b <<<"$mean"
  ffmpeg -v error -nostdin -y -i "$c" -vf "scale=1024:1024:flags=lanczos,format=rgb24,lutrgb=r=clip(val*128/$r\,0\,255):g=clip(val*128/$g\,0\,255):b=clip(val*128/$b\,0\,255)" "$T/c$i.png" &
  ffmpeg -v error -nostdin -y -i "$n" -vf "scale=1024:1024:flags=lanczos,format=rgb24" "$T/n$i.png" &
  # Red shade, green roughness.
  ffmpeg -v error -nostdin -y -i "$m" -vf "scale=512:512:flags=lanczos,format=rgb24" "$T/m$i.png" & wait
  echo "$i $d mean $mean"; i=$((i+1)); done
ffmpeg -v error -nostdin -y -i "$T/c%d.png" -vf tile=2x4 -frames:v 1 -q:v 2 "$O/RoomSurfaces.jpg"
ffmpeg -v error -nostdin -y -i "$T/n%d.png" -vf tile=2x4 -frames:v 1 -q:v 2 "$O/RoomSurfacesNormal.jpg"
ffmpeg -v error -nostdin -y -i "$T/m%d.png" -vf tile=2x4 -frames:v 1 -q:v 2 "$O/RoomSurfacesMask.jpg"
