#!/usr/bin/env bash
set -euo pipefail

APP_NAME="nusantara-heroes"
INSTALL_DIR="${HOME}/.local/share/${APP_NAME}"
BIN_DIR="${HOME}/.local/bin"
DESKTOP_DIR="${HOME}/.local/share/applications"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "Installing Nusantara Heroes: Rise of the Archipelago (Syubadubin Studios)..."
mkdir -p "${INSTALL_DIR}" "${BIN_DIR}" "${DESKTOP_DIR}"

cp -a "${SCRIPT_DIR}/app/." "${INSTALL_DIR}/"
chmod +x "${INSTALL_DIR}/NusantaraHeroes.Desktop"
ln -sf "${INSTALL_DIR}/NusantaraHeroes.Desktop" "${BIN_DIR}/${APP_NAME}"

cat > "${DESKTOP_DIR}/${APP_NAME}.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Nusantara Heroes: Rise of the Archipelago
Comment=Turn-based fantasy strategy RPG with Indonesian soul — Syubadubin Studios
Exec=${INSTALL_DIR}/NusantaraHeroes.Desktop
Icon=${INSTALL_DIR}/assets/icons/items/surya_majapahit.png
Categories=Game;StrategyGame;RolePlaying;
Terminal=false
EOF

cat > "${INSTALL_DIR}/uninstall.sh" <<EOF
#!/usr/bin/env bash
rm -rf "${INSTALL_DIR}" "${BIN_DIR}/${APP_NAME}" "${DESKTOP_DIR}/${APP_NAME}.desktop"
echo "Uninstalled Nusantara Heroes."
EOF
chmod +x "${INSTALL_DIR}/uninstall.sh"

echo "Done! Launch via your Applications Menu or run: ${APP_NAME}"
