# 메뉴 사진

차량·맵 선택 창에 나오는 사진(`Assets/VectorLab/Game/Menu/Resources/MenuPictures/*.bytes`, 내용은 1120 × 630 JPEG)은 게임이 직접 찍는다. 차나 맵을 더하거나 모양을 바꾸면 다시 찍는다.

1. `shots.txt`에 줄을 더한다. 이름은 `Car.<차 이름>` 또는 `Map.<맵 이름>`이다. `C`는 차를 기준으로 한 오른쪽·위·앞 거리(m), `W`는 맵 좌표다.
2. 찍을 줄이 담긴 `shots.txt`를 빈 폴더에 넣고 실행한다. 폴더에 PNG가 생기고 게임은 스스로 끝난다.

   ```powershell
   .\VectorLab.exe -screen-fullscreen 0 -screen-width 1680 -screen-height 945 -vector-menu-check C:\사진폴더 -vector-menu-pictures
   ```

3. 줄여서 JPEG로 바꾼다.

   ```powershell
   ffmpeg -i Car.Sedan.png -vf scale=1120:630:flags=lanczos -q:v 3 -f mjpeg -update 1 Car.Sedan.bytes
   ```

사진이 없는 차나 맵은 검사 `menu-text`가 알려 준다.
