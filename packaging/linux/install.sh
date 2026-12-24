#!/bin/sh
# BEREA INSTALLER for Linux.
#
# Double-click this file in the unpacked "berea" folder and choose "Run" / "Execute" (or run: sh install.sh).
# It copies Berea into your home folder and adds it to the application menu. No password is needed. Running it
# again repairs the install, and running a newer download's installer updates it: Berea tells you when a newer
# version is out and opens the download page, but installs nothing itself.
set -e
cd "$(dirname "$0")"

# Where Berea lives: the same folder as its settings.
ROOT="$HOME/.local/share/Berea"
MENU="$HOME/.local/share/applications"
ICONS="$HOME/.local/share/icons/hicolor/256x256/apps"
ID="io.github.jannielombardsa.berea"
TITLE="Waterpoort"

# Messages in a window where the desktop has one (KDE or GNOME), and in the terminal as well.
say() {
    echo "$1"
    if command -v kdialog >/dev/null 2>&1; then kdialog --title "$TITLE" --msgbox "$1" 2>/dev/null || true
    elif command -v zenity >/dev/null 2>&1; then zenity --info --title="$TITLE" --text="$1" 2>/dev/null || true
    fi
}
fail() {
    echo "FOUT: $1"
    if command -v kdialog >/dev/null 2>&1; then kdialog --title "$TITLE" --error "$1" 2>/dev/null || true
    elif command -v zenity >/dev/null 2>&1; then zenity --error --title="$TITLE" --text="$1" 2>/dev/null || true
    fi
    exit 1
}
ask() {
    if command -v kdialog >/dev/null 2>&1; then kdialog --title "$TITLE" --yesno "$1" 2>/dev/null
    elif command -v zenity >/dev/null 2>&1; then zenity --question --title="$TITLE" --text="$1" 2>/dev/null
    else return 1
    fi
}

[ -x program/Berea ] || fail "Begin dit uit die uitgepakte waterpoort-gids. (Run this from inside the unpacked waterpoort folder.)"

# The program: copied next to the old one, then swapped in, so a failed copy never breaks a working install.
mkdir -p "$ROOT" "$MENU" "$ICONS"
rm -rf "$ROOT/program.new"
cp -r program "$ROOT/program.new"
rm -rf "$ROOT/program"
mv "$ROOT/program.new" "$ROOT/program"
cp waterpoort.png "$ICONS/$ID.png"
cp uninstall.sh "$ROOT/uninstall.sh"

# The menu entry, with this computer's own path to the program.
cat > "$MENU/$ID.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Waterpoort
GenericName=Bybelstudiegids
Comment=’n Afrikaanse Bybelstudiegids: kategismus, belydenisse en geskiedenis
Comment[en]=An Afrikaans Bible study guide: catechism, confessions and history
Exec=$ROOT/program/Berea
Icon=$ID
Terminal=false
Categories=Education;
Keywords=Bybel;Kategismus;Heidelberg;Hervormd;Bible;Catechism;
StartupWMClass=Berea
EOF
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$MENU" >/dev/null 2>&1 || true

echo "Installed in $ROOT"
if ask "Waterpoort is geïnstalleer. Jy kry dit in die programkieslys.

Maak dit nou oop?"; then
    "$ROOT/program/Berea" >/dev/null 2>&1 &
elif ! command -v kdialog >/dev/null 2>&1 && ! command -v zenity >/dev/null 2>&1; then
    echo "Klaar. Soek Waterpoort in die programkieslys."
fi
