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
# Official podspec specifies the source tag and exact dependent core version.
clone_tag() {
  local repo="$1" version="$2" dest="$3"
  if git ls-remote --exit-code --tags "$repo" "refs/tags/$version" >/dev/null; then
    git clone --depth 1 --branch "$version" "$repo" "$dest"
  else
    git clone --depth 1 --branch "v$version" "$repo" "$dest"
  fi
  git -C "$dest" rev-parse HEAD
}
clone_tag https://github.com/razorpay/razorpay-pod.git 1.5.9 "$temp/standard"
clone_tag https://github.com/razorpay/razorpay-customui-pod.git 1.0.9 "$temp/core"
# Select only top-level vendor frameworks. Do not silently compile without core.
python3 - "$temp" "$work/vendor" <<'PY'
import pathlib, shutil, sys
source, dest = map(pathlib.Path, sys.argv[1:])
for folder in ("standard","core"):
    frameworks = [x for x in (source/folder/"Pod").glob("*.xcframework") if x.is_dir()]
    if not frameworks:
        raise SystemExit(f"Missing {folder} XCFramework")
    for framework in frameworks:
        target = dest/framework.name
        if target.exists(): shutil.rmtree(target)
        shutil.copytree(framework,target,symlinks=True)
PY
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
