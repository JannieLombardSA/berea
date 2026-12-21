#!/usr/bin/env bash
# BUILD THE LINUX DOWNLOAD: packs a self-contained linux-x64 publish of Berea.Desktop into one .tar.gz with the
# installer. The same file is what people download and what Berea's updater fetches (ProgramFolderUpdate.cs).
#
# Usage, from the repository root (CI runs it this way):
#   packaging/linux/make-archive.sh <publish folder> <output .tar.gz>
# The publish folder comes from:
#   dotnet publish src/Berea.Desktop -c Release -r linux-x64 --self-contained -o <publish folder>
#
# Layout inside the archive:
#   berea/install.sh  berea/uninstall.sh  berea/berea.png  berea/program/Berea  berea/program/…

set -euo pipefail

publish="$1"
output="$2"
here="$(cd "$(dirname "$0")" && pwd)"
stage="$(mktemp -d)"

mkdir -p "$stage/berea/program"
cp -a "$publish"/. "$stage/berea/program/"
cp "$here/install.sh" "$here/uninstall.sh" "$stage/berea/"
cp "$here/../../src/Berea.App/Assets/Images/berea-icon.png" "$stage/berea/berea.png"
chmod 755 "$stage/berea/install.sh" "$stage/berea/uninstall.sh" "$stage/berea/program/Berea"

# --owner/--group 0: the archive says nothing about the build machine's users.
tar --owner=0 --group=0 -czf "$output" -C "$stage" berea
rm -rf "$stage"
