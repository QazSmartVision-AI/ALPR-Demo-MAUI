#!/bin/bash
# Builds QsvalprMauiBridge.framework (the Swift bridge) against the ALPR SDK's iPhone device slice.
set -euo pipefail
sdk_xcframework=$1
output=$2
bridge_source="$(cd "$(dirname "$0")" && pwd)/Bridge.swift"
slice="$sdk_xcframework/ios-arm64"
if [[ ! -f "$slice/ALPRSDK.framework/ALPRSDK" ]]; then
    echo "Missing iPhone device slice in $sdk_xcframework" >&2
    exit 1
fi
mkdir -p "$output"
sdk_path=$(xcrun --sdk iphoneos --show-sdk-path)
xcrun --sdk iphoneos swiftc -sdk "$sdk_path" -target arm64-apple-ios16.0 \
    -module-cache-path "$output/../swift-module-cache" \
    -O -emit-library -module-name QsvalprMauiBridge \
    -F "$slice" -framework ALPRSDK \
    -Xlinker -install_name -Xlinker @rpath/QsvalprMauiBridge.framework/QsvalprMauiBridge \
    "$bridge_source" -o "$output/QsvalprMauiBridge"
cat > "$output/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>QsvalprMauiBridge</string>
<key>CFBundleIdentifier</key><string>ai.qazsmartvision.alpr.maui.bridge</string>
<key>CFBundleName</key><string>QsvalprMauiBridge</string>
<key>CFBundlePackageType</key><string>FMWK</string>
<key>CFBundleShortVersionString</key><string>1.0</string>
<key>CFBundleVersion</key><string>1</string>
<key>CFBundleSupportedPlatforms</key><array><string>iPhoneOS</string></array>
<key>MinimumOSVersion</key><string>16.0</string>
</dict></plist>
PLIST
