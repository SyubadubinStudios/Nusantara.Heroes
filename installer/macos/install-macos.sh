#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TARGET="/Applications/Nusantara Heroes.app"

echo "Installing Nusantara Heroes.app to /Applications..."
rm -rf "${TARGET}"
cp -R "${SCRIPT_DIR}/Nusantara Heroes.app" "${TARGET}"
chmod +x "${TARGET}/Contents/MacOS/NusantaraHeroes.Desktop"
xattr -dr com.apple.quarantine "${TARGET}" 2>/dev/null || true

echo "Done! Launch 'Nusantara Heroes' from Applications or Spotlight."
