#!/bin/bash
# Turns the frames from the PreviewCapture test (Logs/preview/<clip>/NNNNN.jpg) into App Store preview clips:
# H.264, 886 x 1920, 30 fps, yuv420p, silent (the video editor adds the game's own music:
# Assets/MetroSort/Resources/Audio/menu_theme.wav and gameplay_loop.wav). Output: Logs/preview/<clip>.mp4, then the frames
# are deleted.   Usage: bash Tools/store/preview_encode.sh
set -euo pipefail
cd "$(dirname "$0")/../../Logs/preview"
for d in */; do
  clip="${d%/}"
  ffmpeg -loglevel error -y -framerate 30 -i "$clip/%05d.jpg" -vf "scale=out_range=tv,format=yuv420p" -c:v libx264 -profile:v high -pix_fmt yuv420p \
    -crf 16 -preset slow -movflags +faststart "$clip.mp4"
  rm -rf "$clip"
  echo "$clip.mp4 $(ffprobe -v error -show_entries format=duration -of csv=p=0 "$clip.mp4") s"
done
