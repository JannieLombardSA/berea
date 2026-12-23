#!/bin/sh
# BEREA UNINSTALLER for Linux. Double-click it (in the download's berea folder, or in ~/.local/share/Berea) and
# choose "Run". It removes the program and the menu entry, and asks before removing your settings and bookmarks.

ROOT="$HOME/.local/share/Berea"
ID="io.github.jannielombardsa.berea"
TITLE="Waterpoort"

ask() {
    if command -v kdialog >/dev/null 2>&1; then kdialog --title "$TITLE" --yesno "$1" 2>/dev/null
    elif command -v zenity >/dev/null 2>&1; then zenity --question --title="$TITLE" --text="$1" 2>/dev/null
    else
        printf '%s [j/n] ' "$1"
        read -r answer
        [ "$answer" = j ] || [ "$answer" = y ]
    fi
}

ask "Verwyder Waterpoort van hierdie rekenaar?" || exit 0

rm -rf "$ROOT/program" "$ROOT/program.new" "$ROOT/program.old" "$ROOT/.installed"
rm -f "$HOME/.local/share/applications/$ID.desktop" "$HOME/.local/share/icons/hicolor/256x256/apps/$ID.png"

if ask "Waterpoort is verwyder. Verwyder ook jou instellings en boekmerke?"; then
    rm -rf "$ROOT"
else
    rm -f "$ROOT/uninstall.sh"
fi
