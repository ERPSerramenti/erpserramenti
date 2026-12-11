#!/bin/bash
set -euo pipefail

# ── Percorsi e versione ─────────────────────────────────────────────────────
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
VERSION="${1:-0.1.0}"

echo "=== Creazione pacchetto ErpSerramenti.pkg (versione $VERSION) ==="

# ── 1. Crea l'app con make-app.sh ──────────────────────────────────────────
echo "Creo l'applicazione ..."
bash "$ROOT/scripts/macos/make-app.sh"

# ── 2. Directory di lavoro temporanea ───────────────────────────────────────
# make-app.sh pubblica per l'architettura di questo Mac: il pacchetto vale solo per quella
if [[ "$(uname -m)" == "arm64" ]]; then HOST_ARCH="arm64"; else HOST_ARCH="x86_64"; fi

WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT

# ── 3. Componente: applicazione ─────────────────────────────────────────────
echo "Creo il componente per l'applicazione ..."

mkdir -p "$WORK/app-root"
ditto "$ROOT/dist/ErpSerramenti.app" "$WORK/app-root/ErpSerramenti.app"

# Component plist con BundleIsRelocatable = false
pkgbuild --analyze --root "$WORK/app-root" "$WORK/app-component.plist"
plutil -replace 0.BundleIsRelocatable -bool NO "$WORK/app-component.plist"

pkgbuild \
    --root "$WORK/app-root" \
    --component-plist "$WORK/app-component.plist" \
    --install-location /Applications \
    --identifier org.erpserramenti.app \
    --version "$VERSION" \
    "$WORK/app.pkg"

echo "Componente app.pkg creato."

# ── 4. Componente: server (solo script, nessun payload) ─────────────────────
echo "Creo il componente per il server ..."

chmod +x "$ROOT/scripts/macos/server/postinstall"

pkgbuild \
    --nopayload \
    --scripts "$ROOT/scripts/macos/server" \
    --identifier org.erpserramenti.server \
    --version "$VERSION" \
    "$WORK/server.pkg"

echo "Componente server.pkg creato."

# ── 5. Distribution XML ─────────────────────────────────────────────────────
echo "Creo il file di distribuzione ..."

cat > "$WORK/distribution.xml" <<DISTEOF
<?xml version="1.0" encoding="utf-8"?>
<installer-gui-script minSpecVersion="2">
    <title>ErpSerramenti</title>
    <options customize="always" require-scripts="false" hostArchitectures="$HOST_ARCH"/>
    <domains enable_localSystem="true"/>

    <choices-outline>
        <line choice="app"/>
        <line choice="server"/>
    </choices-outline>

    <choice id="app" title="ErpSerramenti" description="Il programma." enabled="false" selected="true">
        <pkg-ref id="org.erpserramenti.app" version="$VERSION" onConclusion="none">app.pkg</pkg-ref>
    </choice>

    <choice id="server" title="Server del database (PostgreSQL)" description="Solo sul computer che fa da server: scarica da internet (circa 370 MB) e prepara il database per tutte le postazioni." start_selected="false">
        <pkg-ref id="org.erpserramenti.server" version="$VERSION" onConclusion="none">server.pkg</pkg-ref>
    </choice>
</installer-gui-script>
DISTEOF

# ── 6. Compilazione del pacchetto finale ─────────────────────────────────────
echo "Compilo il pacchetto finale ..."

mkdir -p "$ROOT/dist"

productbuild \
    --distribution "$WORK/distribution.xml" \
    --package-path "$WORK" \
    "$ROOT/dist/ErpSerramenti.pkg"

echo ""
echo "Creato dist/ErpSerramenti.pkg (senza firma: al primo avvio fai clic destro > Apri)."
