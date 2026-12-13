#!/usr/bin/env bash
set -euo pipefail

# Cartella radice del repository (ricavata dalla posizione di questo script)
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

# Determina l'architettura e il RID corrispondente
if [[ "$(uname -m)" == "arm64" ]]; then
    RID="osx-arm64"
else
    RID="osx-x64"
fi

# Percorsi di destinazione
DIST="$ROOT/dist"
APP="$DIST/ErpSerramenti.app"

# Rimuove l'app precedente se esiste
rm -rf "$APP"

# Crea la struttura delle cartelle del pacchetto .app
mkdir -p "$APP/Contents/MacOS"
mkdir -p "$APP/Contents/Resources"

# Pubblica l'applicazione in self-contained nella cartella MacOS
dotnet publish "$ROOT/src/ErpSerramenti.Desktop/ErpSerramenti.Desktop.csproj" \
    -c Release \
    -r "$RID" \
    --self-contained true \
    -p:UseAppHost=true \
    -o "$APP/Contents/MacOS"

# Server MCP (per comandare l'ERP da Claude Desktop o altre AI) nella stessa cartella
dotnet publish "$ROOT/src/ErpSerramenti.Mcp/ErpSerramenti.Mcp.csproj" \
    -c Release \
    -r "$RID" \
    --self-contained true \
    -p:UseAppHost=true \
    -o "$APP/Contents/MacOS"

# --- Generazione dell'icona .icns ---

# Cartella temporanea per l'iconset, rimossa automaticamente all'uscita
ICONSET_DIR="$(mktemp -d)/AppIcon.iconset"
mkdir -p "$ICONSET_DIR"
trap 'rm -rf "$(dirname "$ICONSET_DIR")"' EXIT

SRC_ICON="$ROOT/scripts/macos/AppIcon.png"

# Genera tutte le varianti richieste da sips (output rediretto su /dev/null)
sips -z 16   16   "$SRC_ICON" --out "$ICONSET_DIR/icon_16x16.png"      > /dev/null 2>&1
sips -z 32   32   "$SRC_ICON" --out "$ICONSET_DIR/icon_16x16@2x.png"   > /dev/null 2>&1
sips -z 32   32   "$SRC_ICON" --out "$ICONSET_DIR/icon_32x32.png"      > /dev/null 2>&1
sips -z 64   64   "$SRC_ICON" --out "$ICONSET_DIR/icon_32x32@2x.png"   > /dev/null 2>&1
sips -z 128  128  "$SRC_ICON" --out "$ICONSET_DIR/icon_128x128.png"    > /dev/null 2>&1
sips -z 256  256  "$SRC_ICON" --out "$ICONSET_DIR/icon_128x128@2x.png" > /dev/null 2>&1
sips -z 256  256  "$SRC_ICON" --out "$ICONSET_DIR/icon_256x256.png"    > /dev/null 2>&1
sips -z 512  512  "$SRC_ICON" --out "$ICONSET_DIR/icon_256x256@2x.png" > /dev/null 2>&1
sips -z 512  512  "$SRC_ICON" --out "$ICONSET_DIR/icon_512x512.png"    > /dev/null 2>&1
sips -z 1024 1024 "$SRC_ICON" --out "$ICONSET_DIR/icon_512x512@2x.png" > /dev/null 2>&1

# Compila l'iconset in un file .icns
iconutil -c icns "$ICONSET_DIR" -o "$APP/Contents/Resources/AppIcon.icns"

# --- Info.plist ---

cat > "$APP/Contents/Info.plist" << 'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>ErpSerramenti</string>
    <key>CFBundleDisplayName</key>
    <string>ErpSerramenti</string>
    <key>CFBundleIdentifier</key>
    <string>org.erpserramenti.desktop</string>
    <key>CFBundleExecutable</key>
    <string>ErpSerramenti.Desktop</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>0.1</string>
    <key>CFBundleVersion</key>
    <string>1</string>
    <key>LSMinimumSystemVersion</key>
    <string>12.0</string>
    <key>NSHighResolutionCapable</key>
    <true/>
    <key>NSPrincipalClass</key>
    <string>NSApplication</string>
</dict>
</plist>
PLIST

# Rende l'eseguibile eseguibile
chmod +x "$APP/Contents/MacOS/ErpSerramenti.Desktop"

# Tocca il pacchetto .app per forzare l'aggiornamento dell'icona nel Finder
touch "$APP"

echo "Creata $APP"
echo "Aprila con doppio clic, oppure trascinala in Applicazioni."