"""python -I check_headers.py
Can LLL's known-moons list be built from bundle HEADERS alone (no Unity, nothing unpacked)?
Compares each scene bundle's header with the scenebundles.txt that LLL wrote itself in MoonMem-Test. Read-only."""
import os, struct, time
from UnityPy.helpers import CompressionHelper
P = os.path.join(os.environ["APPDATA"], "Thunderstore Mod Manager", "DataFolder", "LethalCompany", "profiles", "MoonMem-Test", "BepInEx")

def cstr(f):
    b = bytearray()
    while (c := f.read(1)) not in (b"\0", b""): b += c
    return b.decode()

def nodes(p):
    with open(p, "rb") as f:
        if f.read(8) != b"UnityFS\0": return None, None, 0
        ver = struct.unpack(">I", f.read(4))[0]; cstr(f); cstr(f)
        _, c, u, flags = struct.unpack(">qIII", f.read(20))
        if ver >= 7: f.seek((f.tell() + 15) // 16 * 16)
        if flags & 0x80: f.seek(os.path.getsize(p) - c)
        raw = f.read(c)
    kind = flags & 0x3F
    if kind == 1: return None, "header is LZMA", c
    d = raw if kind == 0 else CompressionHelper.decompress_lz4(raw, u)
    o = 16; n = struct.unpack_from(">I", d, o)[0]; o += 4 + 10 * n
    n = struct.unpack_from(">I", d, o)[0]; o += 4
    out = []
    for _ in range(n):
        o += 20; e = d.index(b"\0", o); out.append(d[o:e].decode()); o = e + 1
    return out, f"header type {kind}", c

known = {}
for line in open(os.path.join(P, "cache", "scenebundles.txt"), encoding="utf-8-sig").read().splitlines()[1:]:
    f, name, ticks, paths = line.split(";"); known[f] = (name, int(ticks), paths.split(","))
found, ok, kinds, size, t = set(), 0, {}, 0, time.time()
for dp, _, fs in os.walk(os.path.join(P, "plugins")):
    for f in fs:
        if not f.endswith(".lethalbundle"): continue
        names, kind, c = nodes(os.path.join(dp, f)); size += c; kinds[kind] = kinds.get(kind, 0) + 1
        if not names: print("can't read", f, kind); continue
        scenes = [n[len("BuildPlayer-"):] for n in names if n.startswith("BuildPlayer-") and not n.endswith((".sharedAssets", ".resource", ".resS"))]
        if not scenes:
            if f in known: print("MISSED", f, names)
            continue
        found.add(f)
        if f not in known: print("EXTRA", f, scenes); continue
        want = [os.path.splitext(os.path.basename(x))[0] for x in known[f][2]]
        if sorted(want) == sorted(scenes): ok += 1
        else: print("DIFFERENT", f, "header", scenes, "LLL", want, names[:6])
print(f"LLL's list: {len(known)} | found in headers: {len(found)} | scene names match: {ok} | missing: {sorted(set(known) - found)}")
print(f"header types {kinds}; read {size / 1024:.0f} KB of directory data in {time.time() - t:.2f} s")
print("bundle name differs from file name:", [(f, v[0]) for f, v in known.items() if v[0] != f])
