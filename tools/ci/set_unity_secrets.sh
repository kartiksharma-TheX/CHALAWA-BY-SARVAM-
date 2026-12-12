#!/usr/bin/env bash
# Push the three Unity secrets into the GitHub repo so CI can activate a Personal license.
# Usage: bash tools/ci/set_unity_secrets.sh <owner/repo>
set -euo pipefail

REPO="${1:?usage: set_unity_secrets.sh <owner/repo>}"

# 1. Where Unity Hub writes the Personal license, per OS.
case "$(uname -s)" in
  Darwin) ULF="/Library/Application Support/Unity/Unity_lic.ulf" ;;
  Linux)  ULF="$HOME/.local/share/unity3d/Unity/Unity_lic.ulf" ;;
  MINGW*|MSYS*|CYGWIN*) ULF="/c/ProgramData/Unity/Unity_lic.ulf" ;;
  *) ULF="" ;;
esac

if [ -z "$ULF" ] || [ ! -f "$ULF" ]; then
  echo "Unity_lic.ulf not found."
  echo "Open Unity Hub > Preferences > Licenses > Add > Get a free personal license, then rerun."
  echo "Windows path: C:\\ProgramData\\Unity\\Unity_lic.ulf"
  echo "macOS path:   /Library/Application Support/Unity/Unity_lic.ulf"
  echo "Linux path:   ~/.local/share/unity3d/Unity/Unity_lic.ulf"
  exit 1
fi

read -r -p "Unity account email: " UNITY_EMAIL
read -r -s -p "Unity account password (letters and digits only, no symbols): " UNITY_PASSWORD
echo

gh secret set UNITY_LICENSE  --repo "$REPO" < "$ULF"
gh secret set UNITY_EMAIL    --repo "$REPO" --body "$UNITY_EMAIL"
gh secret set UNITY_PASSWORD --repo "$REPO" --body "$UNITY_PASSWORD"

echo "Secrets set on $REPO:"
gh secret list --repo "$REPO"
echo
echo "Now sign out of Unity Hub: for Personal licenses that is how Unity returns the seat to CI."
