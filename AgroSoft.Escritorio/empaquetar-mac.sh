#!/bin/bash
set -e
cd "$(dirname "$0")"

if [ "$(uname -m)" = "arm64" ]; then RID=osx-arm64; else RID=osx-x64; fi
SALIDA=publicar
APP="$SALIDA/AgroSoft.app"

rm -rf "$SALIDA"
dotnet publish AgroSoft.Escritorio.csproj -c Release -r "$RID" --self-contained true -o "$SALIDA/bin"

mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$SALIDA/bin/." "$APP/Contents/MacOS/"
cp Info.plist "$APP/Contents/Info.plist"

ICONOS="$SALIDA/AgroSoft.iconset"
mkdir -p "$ICONOS"
for t in 16 32 128 256 512; do
  sips -z $t $t Assets/agrosoft-icono.png --out "$ICONOS/icon_${t}x${t}.png" > /dev/null
  sips -z $((t * 2)) $((t * 2)) Assets/agrosoft-icono.png --out "$ICONOS/icon_${t}x${t}@2x.png" > /dev/null
done
iconutil -c icns "$ICONOS" -o "$APP/Contents/Resources/AgroSoft.icns"

codesign --force --deep --sign - "$APP"

dotnet restore AgroSoft.Escritorio.csproj > /dev/null
echo "Listo: $APP"
