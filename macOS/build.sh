#!/bin/bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
ARCH="${1:-$(uname -m)}"
OUT="${2:-$ROOT/.build/macos-$ARCH}"
VERSION=1.0.6
case "$ARCH" in arm64|x86_64) ;; *) echo 'Expected arm64 or x86_64'; exit 1;; esac
APP="$OUT/拍速节拍器.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources/Assets" "$OUT/checks"
shasum -a 256 "$ROOT"/Assets/*.wav > "$OUT/checks/samples.sha256"
xcrun swiftc -swift-version 5 -O -target "$ARCH-apple-macosx13.0" -sdk "$(xcrun --sdk macosx --show-sdk-path)" \
  "$ROOT/macOS/TempoEstimator.swift" "$ROOT/macOS/AudioEngine.swift" "$ROOT/macOS/App.swift" "$ROOT/macOS/SelfTest.swift" "$ROOT/macOS/main.swift" \
  -framework AppKit -framework AVFoundation -framework CoreText -o "$APP/Contents/MacOS/QingTapTempo"
cp "$ROOT"/Assets/*.wav "$ROOT/Assets/patterns.json" "$ROOT/Assets/meters.json" "$APP/Contents/Resources/Assets/"
cp "$ROOT/LICENSE" "$ROOT/THIRD_PARTY_NOTICES.md" "$APP/Contents/Resources/"
if [ -f "$ROOT/docs/使用说明.txt" ]; then cp "$ROOT/docs/使用说明.txt" "$APP/Contents/Resources/"; fi
cat > "$APP/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>QingTapTempo</string>
<key>CFBundleIdentifier</key><string>com.qingaudio.taptempo</string>
<key>CFBundleName</key><string>拍速节拍器</string>
<key>CFBundleDisplayName</key><string>拍速节拍器</string>
<key>CFBundleShortVersionString</key><string>$VERSION</string>
<key>CFBundleVersion</key><string>$VERSION</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
<key>NSHighResolutionCapable</key><true/>
<key>NSHumanReadableCopyright</key><string>Copyright © 2026 Qing Audio / Ziqing Gu.</string>
<key>CFBundleDevelopmentRegion</key><string>zh_CN</string>
<key>CFBundleLocalizations</key><array><string>zh_CN</string></array>
</dict></plist>
EOF
plutil -lint "$APP/Contents/Info.plist"
codesign --force --sign - --timestamp=none "$APP"
codesign --verify --deep --strict --verbose=2 "$APP"
test "$(lipo -archs "$APP/Contents/MacOS/QingTapTempo")" = "$ARCH"
"$APP/Contents/MacOS/QingTapTempo" --self-test "$OUT/checks"
STAGE="$OUT/dmg-content"
mkdir -p "$STAGE"
ditto "$APP" "$STAGE/拍速节拍器.app"
ln -s /Applications "$STAGE/Applications"
cp "$ROOT/docs/使用说明.txt" "$STAGE/使用说明.txt"
NAME="QingTapTempo-$VERSION-macOS-$ARCH.dmg"
hdiutil create -volname "拍速节拍器 $VERSION" -srcfolder "$STAGE" -ov -format UDZO "$OUT/$NAME"
hdiutil verify "$OUT/$NAME"
shasum -a 256 "$OUT/$NAME" > "$OUT/checks/dmg.sha256"
file "$APP/Contents/MacOS/QingTapTempo" > "$OUT/checks/architecture.txt"
codesign -dv --verbose=4 "$APP" 2> "$OUT/checks/signature.txt"
echo "$OUT/$NAME"
