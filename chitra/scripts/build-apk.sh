#!/usr/bin/env bash
# =============================================================================
# Chitra — build a real Android APK from the React Native (Expo) client.
#
#   ./scripts/build-apk.sh                 # release APK (unsigned, universal)
#   ./scripts/build-apk.sh --debug         # fast debug APK (for local testing)
#   ./scripts/build-apk.sh --api http://192.168.1.20:4000   # bake in your LAN API
#
# Requirements on the machine that runs this (NOT installable inside this
# sandbox — no JVM/Android SDK and Google's hosts are blocked):
#   * Node 20+            (node -v)
#   * JDK 17              (java -version)
#   * Android SDK + platform-tools, with ANDROID_HOME (or ANDROID_SDK_ROOT)
#     set — easiest way: install Android Studio, then it is already there.
#   * For signed bundles: `npm i -g eas-cli && eas login`
# =============================================================================
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
MOBILE="$ROOT/mobile"
BUILD_TYPE="release"
API_URL="${EXPO_PUBLIC_CHITRA_API_URL:-http://10.0.2.2:4000}"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --debug) BUILD_TYPE="debug"; shift ;;
    --api) API_URL="${2:?--api needs a URL}"; shift 2 ;;
    --eas) shift; exec bash "$0" --eas-build "$@" ;;
    --eas-build)
      cd "$MOBILE"
      command -v eas >/dev/null || { echo "Install the EAS CLI first: npm i -g eas-cli"; exit 1; }
      eas build --platform android --profile preview --non-interactive
      exit $? ;;
    -h|--help) sed -n '2,20p' "$0"; exit 0 ;;
    *) echo "Unknown flag: $1"; exit 1 ;;
  esac
done

# ---------------------------------------------------------------- preflights
if ! command -v java >/dev/null 2>&1; then
  echo "✗ Java not found. Install JDK 17 (e.g. 'sudo apt install openjdk-17-jdk')."
  exit 1
fi
if [[ -z "${ANDROID_HOME:-}" && -z "${ANDROID_SDK_ROOT:-}" ]]; then
  if [[ -d "$HOME/Android/Sdk" ]]; then export ANDROID_HOME="$HOME/Android/Sdk";
  elif [[ -d "$HOME/Library/Android/sdk" ]]; then export ANDROID_HOME="$HOME/Library/Android/sdk";
  elif [[ -d "/opt/android-sdk" ]]; then export ANDROID_HOME="/opt/android-sdk"; fi
fi
if [[ -z "${ANDROID_HOME:-}${ANDROID_SDK_ROOT:-}" ]]; then
  echo "✗ ANDROID_HOME is not set. Install Android Studio (https://developer.android.com/studio)"
  echo "  then: export ANDROID_HOME=\$HOME/Android/Sdk"
  exit 1
fi
echo "✓ java        : $(java -version 2>&1 | head -1)"
echo "✓ android sdk : ${ANDROID_HOME:-$ANDROID_SDK_ROOT}"
echo "✓ api url     : $API_URL"

# ------------------------------------------------------------- 1. JS install
cd "$MOBILE"
if [[ ! -d node_modules ]]; then
  echo "→ installing JS dependencies…"
  npm install --no-audit --no-fund
fi
echo "→ typecheck…"
npx tsc --noEmit

# --------------------------------------------------- 2. generate native proj
export EXPO_PUBLIC_CHITRA_API_URL="$API_URL"
if [[ ! -d android ]]; then
  echo "→ expo prebuild (generates the android/ Gradle project)…"
  npx expo prebuild --platform android --no-install --yes
else
  echo "→ android/ already exists, skipping prebuild (delete it to regenerate)"
fi

# ------------------------------------------------ 3. Gradle -> APK
cd android
GRADLE_FLAVOR_ARGS=()
if [[ "$BUILD_TYPE" == "debug" ]]; then
  TASK="assembleDebug"
  OUT="app/build/outputs/apk/debug/app-debug.apk"
else
  TASK="bundleRelease"
  OUT="app/build/outputs/apk/release/app-release-unsigned.apk"
fi
echo "→ ./gradlew $TASK (first run downloads Gradle + deps, be patient)…"
chmod +x ./gradlew 2>/dev/null || true
./gradlew "$TASK" "${GRADLE_FLAVOR_ARGS[@]}" --console=plain

if [[ ! -f "$OUT" ]]; then
  # Release builds produced by a template without signing land here:
  FOUND="$(find app/build/outputs/apk -name '*.apk' | head -1 || true)"
  if [[ -n "$FOUND" ]]; then OUT="$FOUND"; else echo "✗ no APK found under app/build/outputs/apk"; exit 1; fi
fi
mkdir -p "$ROOT/dist"
cp "$OUT" "$ROOT/dist/chitra-$BUILD_TYPE.apk"

echo
echo "✓ APK ready: $ROOT/dist/chitra-$BUILD_TYPE.apk"
echo "  Install on your phone:  adb install -r $ROOT/dist/chitra-$BUILD_TYPE.apk"
echo "  Then start the backend:  cd $ROOT/server && npm install && npm start"
echo "  Demo login:             demo / chitra123"
