#!/usr/bin/env bash
# BUILD THE LINUX DOWNLOAD: packs a self-contained linux-x64 publish of Berea.Desktop into one .tar.gz with the
# installer. People download this file from the download page and run its installer, also to update.
#
# Usage, from the repository root (CI runs it this way):
#   packaging/linux/make-archive.sh <publish folder> <output .tar.gz>
# The publish folder comes from:
#   dotnet publish src/Berea.Desktop -c Release -r linux-x64 --self-contained -o <publish folder>
#
# Layout inside the archive (the folder people see is named after the programme; the program file inside keeps
# its internal name, Berea, which the menu entry and the installed copy use):
#   waterpoort/install.sh  waterpoort/uninstall.sh  waterpoort/waterpoort.png  waterpoort/program/Berea  …

set -euo pipefail

publish="$1"
output="$2"
here="$(cd "$(dirname "$0")" && pwd)"
stage="$(mktemp -d)"

mkdir -p "$stage/waterpoort/program"
cp -a "$publish"/. "$stage/waterpoort/program/"
cp "$here/install.sh" "$here/uninstall.sh" "$stage/waterpoort/"
cp "$here/../../src/Berea.App/Assets/Images/berea-icon.png" "$stage/waterpoort/waterpoort.png"
chmod 755 "$stage/waterpoort/install.sh" "$stage/waterpoort/uninstall.sh" "$stage/waterpoort/program/Berea"

# --owner/--group 0: the archive says nothing about the build machine's users.
tar --owner=0 --group=0 -czf "$output" -C "$stage" waterpoort
rm -rf "$stage"
