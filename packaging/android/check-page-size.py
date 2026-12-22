#!/usr/bin/env python3
# CHECK 16 KB PAGES: Google Play takes only apps whose native libraries work on phones with 16 KB memory pages
# (Android 15 and later). A library works there when every loadable part of it starts on a 16 KB boundary: in the
# ELF file, each PT_LOAD program header's alignment (p_align) must be at least 16384. This script opens an APK or
# Android App Bundle, reads the program headers of every .so file inside, and fails if any is aligned to less.
# Plain Python, no Android tools needed, so CI can run it straight after the build.
#
# Usage: check-page-size.py <file.apk or file.aab> [...]

import struct
import sys
import zipfile

PAGE = 16384
PT_LOAD = 1


def load_alignments(data):
    """The alignment of each loadable segment in an ELF file, or None if it is not a 64- or 32-bit ELF file."""
    if data[:4] != b"\x7fELF":
        return None
    is64 = data[4] == 2
    little = data[5] == 1
    order = "<" if little else ">"
    if is64:
        phoff = struct.unpack_from(order + "Q", data, 0x20)[0]
        phentsize, phnum = struct.unpack_from(order + "HH", data, 0x36)
    else:
        phoff = struct.unpack_from(order + "I", data, 0x1C)[0]
        phentsize, phnum = struct.unpack_from(order + "HH", data, 0x2A)
    alignments = []
    for i in range(phnum):
        start = phoff + i * phentsize
        p_type = struct.unpack_from(order + "I", data, start)[0]
        if p_type != PT_LOAD:
            continue
        if is64:
            p_align = struct.unpack_from(order + "Q", data, start + 0x30)[0]
        else:
            p_align = struct.unpack_from(order + "I", data, start + 0x1C)[0]
        alignments.append(p_align)
    return alignments


def check(path):
    """Check every native library in one package; returns the number of libraries that fail."""
    failures = 0
    checked = 0
    with zipfile.ZipFile(path) as package:
        for name in package.namelist():
            if not name.endswith(".so"):
                continue
            alignments = load_alignments(package.read(name))
            if alignments is None:
                continue
            checked += 1
            worst = min(alignments) if alignments else 0
            if worst < PAGE:
                failures += 1
                print(f"NOT 16 KB ALIGNED ({worst}): {name}")
    print(f"{path}: {checked} native libraries checked, {failures} not aligned to 16 KB.")
    return failures


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__ or "Usage: check-page-size.py <file.apk or file.aab> [...]")
    total = sum(check(path) for path in sys.argv[1:])
    sys.exit(1 if total else 0)
