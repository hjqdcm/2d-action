"""Export static GLBs from Tools/Slash Demo/Validate 360 Blood Saber or Ascension.

Run without arguments for Blood Saber, --ascension for the four challengers, or --fox for the cavern elite.
"""
import argparse
import json
import math
import struct
from pathlib import Path

root = Path(__file__).resolve().parents[1]
wilderness = ("RockBear", "JadeSnake", "MountainApe")

def export(name):
    filename = "BloodSaberCultivator-Front-v3" if name == "BloodSaber" else name + "-v1"
    source = root / "Verification/Artifacts" / (name + ".bin")
    portrait = root / "Assets/SlashDemo/Resources/SlashDemo/Cultivators" / (filename + ".png")
    if name == "RedFoxElite" or name in wilderness:
        portrait = portrait.parent.parent / portrait.name
    output = root / "ArtDrafts" / (name + ".glb")
    with source.open("rb") as stream:
        count, = struct.unpack("<I", stream.read(4))
        positions = [(-x, y, z) for x, y, z in struct.iter_unpack("<3f", stream.read(12 * count))]
        normals = []
        for x, y, z in struct.iter_unpack("<3f", stream.read(12 * count)):
            length = math.sqrt(x*x + y*y + z*z)
            normals.append((-x/length, y/length, z/length) if length > 1e-6 else (0, 1, 0))
        uv = list(struct.iter_unpack("<2f", stream.read(8 * count)))
        colors = list(struct.iter_unpack("<4f", stream.read(16 * count)))
        groups = [[], [], []]
        for a, b, c in struct.iter_unpack("<3H", stream.read()):
            edge = sum(colors[i][3] for i in (a, b, c)) > 4
            groups[2 if edge else int(uv[a][0] == 0)].extend((a, c, b))

    data = bytearray()
    views, accessors, primitives = [], [], []


    def add_view(raw):
        views.append(dict(buffer=0, byteOffset=len(data), byteLength=len(raw)))
        data.extend(raw)
        data.extend(bytes(-len(data) % 4))
        return len(views) - 1


    def attribute(rows, size, bounds=False):
        assert len(rows) == count
        raw = b"".join(struct.pack("<" + "f" * size, *row) for row in rows)
        accessor = dict(bufferView=add_view(raw), componentType=5126, count=count, type=f"VEC{size}")
        if bounds:
            accessor.update(min=list(map(min, zip(*rows))), max=list(map(max, zip(*rows))))
        accessors.append(accessor)
        return len(accessors) - 1


    rgb = [tuple(min(1, max(0, channel)) for channel in c[:3]) for c in colors]
    attributes = dict(POSITION=attribute(positions, 3, True), NORMAL=attribute(normals, 3),
                      TEXCOORD_0=attribute(uv, 2), COLOR_0=attribute(rgb, 3))
    for material, indices in enumerate(groups):
        if not indices:
            continue
        assert max(indices) < count and len(indices) % 3 == 0
        view = add_view(struct.pack(f"<{len(indices)}H", *indices))
        accessors.append(dict(bufferView=view, componentType=5123, count=len(indices), type="SCALAR"))
        primitives.append(dict(attributes=attributes, indices=len(accessors)-1, material=material))

    texture = add_view(portrait.read_bytes())
    materials = [
        dict(name=name+" skin" if name in wilderness else "Red fox fur" if name == "RedFoxElite" else "Painted silk", doubleSided=True,
             pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicFactor=0, roughnessFactor=.85)),
        dict(name="Trim", doubleSided=True, pbrMetallicRoughness=dict(metallicFactor=.19, roughnessFactor=.55)),
        dict(name="Crimson", doubleSided=True, emissiveFactor=[1, .012, .025],
             pbrMetallicRoughness=dict(metallicFactor=.2, roughnessFactor=.4))
    ]
    document = dict(asset=dict(version="2.0"), scene=0, scenes=[dict(nodes=[0])],
                    nodes=[dict(name="Blood Saber" if name=="BloodSaber" else name, mesh=0)], meshes=[dict(primitives=primitives)],
                    materials=materials[:len(primitives)], textures=[dict(source=0)], images=[dict(bufferView=texture, mimeType="image/png")],
                    buffers=[dict(byteLength=len(data))], bufferViews=views, accessors=accessors)
    header = json.dumps(document, separators=(",", ":")).encode()
    header += b" " * (-len(header) % 4)
    with output.open("wb") as target:
        target.write(struct.pack("<4sII", b"glTF", 2, 28 + len(header) + len(data)))
        target.write(struct.pack("<I4s", len(header), b"JSON") + header)
        target.write(struct.pack("<I4s", len(data), b"BIN\0") + data)
    print(output, count, "vertices,", sum(map(len, groups)) // 3, "triangles")



if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--ascension", action="store_true")
    group.add_argument("--fox", action="store_true")
    group.add_argument("--wilderness", action="store_true")
    args = parser.parse_args()
    if args.wilderness:
        for name in wilderness:
            export(name)
    elif args.fox:
        export("RedFoxElite")
    elif args.ascension:
        for path in ("Body", "Sword", "Spell", "Talisman"):
            export(path + "Cultivator")
    else:
        export("BloodSaber")
