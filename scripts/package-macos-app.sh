#!/usr/bin/env bash
# Packages Traktor4Tsi.Gui as a real traktor4-tsi.app bundle with a custom
# Dock icon. A plain `dotnet run`/`dotnet publish` binary shows the generic
# dotnet/terminal icon in the Dock regardless of Window.Icon -- macOS only
# picks up a custom Dock icon from a proper .app bundle's Info.plist +
# .icns, so this script builds that bundle structure around a self-contained
# publish output.
#
# Usage: ./scripts/package-macos-app.sh [osx-arm64|osx-x64]
set -euo pipefail

RID="${1:-osx-arm64}"
REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
GUI_PROJECT="$REPO_ROOT/src/Traktor4Tsi.Gui/Traktor4Tsi.Gui.csproj"
ICNS="$REPO_ROOT/src/Traktor4Tsi.Gui/Assets/AppIcon.icns"
OUT_DIR="$REPO_ROOT/dist"
APP_NAME="traktor4-tsi.app"
APP_PATH="$OUT_DIR/$APP_NAME"
PUBLISH_DIR="$OUT_DIR/publish-$RID"

if [ ! -f "$ICNS" ]; then
  echo "Missing $ICNS -- nothing to bundle an icon from." >&2
  exit 1
fi

echo "Publishing self-contained $RID build..."
dotnet publish "$GUI_PROJECT" -c Release -r "$RID" --self-contained true \
  -p:PublishSingleFile=true -o "$PUBLISH_DIR"

echo "Assembling $APP_NAME..."
rm -rf "$APP_PATH"
mkdir -p "$APP_PATH/Contents/MacOS" "$APP_PATH/Contents/Resources"

cp "$PUBLISH_DIR/Traktor4Tsi.Gui" "$APP_PATH/Contents/MacOS/traktor4-tsi"
chmod +x "$APP_PATH/Contents/MacOS/traktor4-tsi"
cp "$ICNS" "$APP_PATH/Contents/Resources/AppIcon.icns"

cat > "$APP_PATH/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>traktor4-tsi</string>
    <key>CFBundleDisplayName</key>
    <string>traktor4-tsi</string>
    <key>CFBundleIdentifier</key>
    <string>systems.m-tech.traktor4tsi</string>
    <key>CFBundleVersion</key>
    <string>0.1.0</string>
    <key>CFBundleShortVersionString</key>
    <string>0.1.0</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleExecutable</key>
    <string>traktor4-tsi</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon.icns</string>
    <key>NSHighResolutionCapable</key>
    <true/>
    <key>LSMinimumSystemVersion</key>
    <string>11.0</string>
</dict>
</plist>
PLIST

# Clear macOS's icon/app cache for this bundle so Finder/Dock picks up the
# new icon immediately instead of showing a stale generic one.
touch "$APP_PATH"

echo "Done: $APP_PATH"
echo "Run it with: open \"$APP_PATH\""
