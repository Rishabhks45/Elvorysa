#!/usr/bin/env bash
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
runtime="${1:-iossimulator-arm64}"
case "$runtime" in
  iossimulator-arm64) sdk=iphonesimulator; target=arm64-apple-ios15.0-simulator ;;
  ios-arm64) sdk=iphoneos; target=arm64-apple-ios15.0 ;;
  *) echo "Unsupported runtime: $runtime" >&2; exit 1 ;;
esac
work="$here/.sdk"
mkdir -p "$work/vendor"
temp="$(mktemp -d)"
trap 'rm -rf "$temp"' EXIT
# Binary targets and SHA-256 digests from the official Standard 1.5.9 Package.swift
# at razorpay/razorpay-pod commit 5f7eb7e716309ad31fdd485138d46be7bdf5b919.
fetch_framework() {
  local name="$1" release="$2" digest="$3"
  local archive="$temp/$name.zip"
  curl --fail --location --silent --show-error --retry 3 \
    "https://github.com/razorpay/razorpay-pod/releases/download/$release/$name.xcframework.zip" -o "$archive"
  printf '%s  %s\n' "$digest" "$archive" | shasum -a 256 -c -
  ditto -x -k "$archive" "$temp/$name"
  test -f "$temp/$name/$name.xcframework/Info.plist"
}
fetch_framework Razorpay 1.5.8 4c22de51214f93927ee87dceb07e1c72ffa9fc3be9735eaeda22ab4e4788a4c1
fetch_framework RazorpayStandard 1.5.9 cf5baa110763f3800c3739d470dcd6e4a083d625b524fe039d74ee5bcaeffbc3
fetch_framework RazorpayCore 1.5.8 e1011f0f2ffd411cc9f3db7832493fe1617f312412c8f6a42f937c42bd77c740
for name in Razorpay RazorpayStandard RazorpayCore; do
  rm -rf "$work/vendor/$name.xcframework"
  mv "$temp/$name/$name.xcframework" "$work/vendor/"
done
# Resolve the real arm64 slice from each vendor plist, not guessed identifiers.
args=()
while IFS= read -r path; do args+=("-F" "$path"); done < <(python3 - "$work/vendor" "$runtime" <<'PY'
import pathlib, plistlib, sys
root=pathlib.Path(sys.argv[1]); simulator=sys.argv[2].startswith("iossimulator")
for framework in sorted(root.glob("*.xcframework")):
    info=plistlib.loads((framework/"Info.plist").read_bytes())
    matching=[x for x in info["AvailableLibraries"] if x["SupportedPlatform"]=="ios" and "arm64" in x["SupportedArchitectures"] and (x.get("SupportedPlatformVariant")=="simulator")==simulator]
    if len(matching)!=1: raise SystemExit(f"Missing/ambiguous arm64 slice in {framework.name}")
    print(framework/matching[0]["LibraryIdentifier"])
PY
)
test "${#args[@]}" -ge 4
xcrun --sdk "$sdk" swiftc -swift-version 5 -target "$target" -sdk "$(xcrun --sdk "$sdk" --show-sdk-path)" "${args[@]}" -parse-as-library -emit-library -static -module-name ElvorysaRazorpayBridge "$here/CheckoutBridge.swift" -o "$work/libElvorysaRazorpayBridge.a"
echo "Compiled native bridge for $runtime"
