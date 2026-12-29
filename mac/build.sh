#!/bin/bash
# Compila SpegniTra.app. Servono solo i Command Line Tools (xcode-select --install).
set -euo pipefail
cd "$(dirname "$0")"

out=build
app="$out/SpegniTra.app"
rm -rf "$app" "$out/obj"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources" "$out/obj/SpegniTra.iconset"

# App universale: Apple Silicon e Intel, compilate in parallelo.
pids=()
for arch in arm64 x86_64; do
  swiftc -O -swift-version 5 -target "$arch-apple-macos14.0" -o "$out/obj/$arch" Sources/*.swift &
  pids+=($!)
done
for pid in "${pids[@]}"; do wait "$pid"; done
lipo -create "$out/obj/arm64" "$out/obj/x86_64" -output "$app/Contents/MacOS/SpegniTra"

icon=../assets/icon-preview.png
for size in 16 32 128 256; do
  sips -z $size $size "$icon" --out "$out/obj/SpegniTra.iconset/icon_${size}x${size}.png" >/dev/null
done
for size in 16 128; do
  sips -z $((size * 2)) $((size * 2)) "$icon" --out "$out/obj/SpegniTra.iconset/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$out/obj/SpegniTra.iconset" -o "$app/Contents/Resources/SpegniTra.icns"

cp Info.plist "$app/Contents/Info.plist"
codesign --force --sign - "$app"
rm -rf "$out/obj"
echo "Compilazione riuscita: $PWD/$app"
