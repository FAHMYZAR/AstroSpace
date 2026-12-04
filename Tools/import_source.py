"""Audit or extract assets from the standalone Astro Space HTML without executing JS.

Requires Pillow with WebP support. Run with --help for output options.
"""
import argparse
import base64
import hashlib
from html.parser import HTMLParser
import io
import json
from pathlib import Path
import re

from PIL import Image

PROJECT = Path(__file__).resolve().parents[1]
DEFAULT_SOURCE = PROJECT.parent / "Refrence" / "Astro-Space-v1.1.1.html"
DEST = PROJECT / "Assets" / "AstroSpace" / "Resources" / "AstroSpace"
TOKEN = re.compile(r'\s*(?:("(?:[^"\\]|\\.)*")|(0x[0-9a-fA-F]+|-?\d+(?:\.\d+)?)|([A-Za-z_$][\w$]*)|([{}\[\]:,]))', re.ASCII)
NUMBER = r"(-?\d+(?:\.\d+)?)"
CATALOG_NAMES = ("SOLAR_OBJECTS", "moonData", "STAR_OBJECTS", "GALAXY_OBJECTS",
                 "lean", "flattening", "spinRates", "profiles")


class ScriptFinder(HTMLParser):
    def __init__(self):
        super().__init__()
        self.scripts = []
        self.inside_inline = False

    def handle_starttag(self, tag, attrs):
        if tag == "script":
            self.inside_inline = "src" not in dict(attrs)

    def handle_endtag(self, tag):
        if tag == "script":
            self.inside_inline = False

    def handle_data(self, data):
        if self.inside_inline and re.search(r"^\s*const\s+atlas\s*=", data, re.M):
            self.scripts.append(data)


def literal(source, name):
    """Parse the limited object/array/scalar syntax used by the bundle."""
    matches = list(re.finditer(rf"^\s*const\s+{name}\s*=", source, re.M))
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one declaration of {name}, found {len(matches)}")
    pos = matches[0].end()

    def read():
        nonlocal pos
        match = TOKEN.match(source, pos)
        if match is None:
            raise ValueError(f"Unsupported literal syntax in {name} at offset {pos}")
        pos = match.end()
        return match.groups()

    def value(token):
        string, number, identifier, punctuation = token
        if punctuation in ("[", "{"):
            closing = "]" if punctuation == "[" else "}"
            result = [] if closing == "]" else {}
            item = read()
            while item[3] != closing:
                if closing == "]":
                    result.append(value(item))
                else:
                    key = json.loads(item[0]) if item[0] else item[2]
                    if key is None or read()[3] != ":":
                        raise ValueError(f"Expected property in {name}")
                    if key in result:
                        raise ValueError(f"Duplicate property {key} in {name}")
                    result[key] = value(read())
                separator = read()[3]
                if separator == closing:
                    break
                if separator != ",":
                    raise ValueError(f"Expected separator in {name}")
                item = read()
            return result
        if string is not None:
            return json.loads(string)
        if number is not None:
            return float(number) if "." in number else int(number, 0)
        if identifier in ("true", "false", "null"):
            return {"true": True, "false": False, "null": None}[identifier]
        raise ValueError(f"Unexpected token {token} in {name}")

    result = value(read())
    if not source[pos:].lstrip().startswith(";"):
        raise ValueError(f"Expected a complete constant literal for {name}")
    return result


def script_number(script, expression):
    matches = re.findall(expression + r"\s*" + NUMBER + r"\s*(?=;|\*\s*dt;)", script)
    if len(matches) != 1:
        raise ValueError(f"Expected one numeric source setting for {expression}")
    return float(matches[0])


def build_catalog(script, source):
    lean, flattening, spin = (source[name] for name in ("lean", "flattening", "spinRates"))
    sun_spin = script_number(script, r"sunMesh\.rotation\.y\s*\+=")
    moon_tilt = script_number(script, r"moonPivot\.rotation\.z\s*=")
    moon = dict(source["moonData"],
                orbitRadius=script_number(script, r"moonMesh\.position\.x\s*="),
                orbitSpeed=script_number(script, r"moonPivot\.rotation\.y\s*\+="),
                tilt=[0, 0, moon_tilt], spin=0, flattening=1)
    # The Moon inherits its orbit rotation; the reference has no separate spin.
    planets = [dict(item, axialTilt=lean.get(item["id"], 0),
                    flattening=flattening.get(item["id"], 1),
                    spin=sun_spin if item["id"] == "sun" else spin[item["id"]])
               for item in source["SOLAR_OBJECTS"]]
    galaxies = [dict(item, profile=source["profiles"][item["id"]])
                for item in source["GALAXY_OBJECTS"]]
    records = []
    for group, items in (("solar", planets[:4] + [moon] + planets[4:]),
                         ("star", source["STAR_OBJECTS"]), ("galaxy", galaxies)):
        for item in items:
            # Preserve the existing Unity JsonUtility string[] representation.
            metrics = [f"{m['label']}: {m['value']}" for m in item["metrics"]]
            records.append(dict(item, metrics=metrics, group=group))
    if len(records) != 24 or len({r['id'] for r in records}) != 24 or any(len(r['metrics']) != 4 for r in records):
        raise ValueError("Expected 24 unique catalog entries with four metrics each")
    return {"records": records}


def read_reference(path):
    html = path.read_bytes()
    finder = ScriptFinder()
    finder.feed(html.decode("utf-8-sig"))
    finder.close()
    if len(finder.scripts) != 1:
        raise ValueError("Expected a single application script with an inline atlas")
    script = finder.scripts[0]
    source_catalog = {name: literal(script, name) for name in CATALOG_NAMES}
    catalog = build_catalog(script, source_catalog)
    atlas = literal(script, "atlas")
    if len(atlas) != 30:
        raise ValueError("Expected 30 atlas entries")
    payloads, images, manifest = {}, {}, []
    for key, uri in sorted(atlas.items()):
        match = re.fullmatch(r"data:image/(webp|png);base64,([A-Za-z0-9+/=]+)", uri)
        if not re.fullmatch(r"[a-z][a-z0-9_]*", key) or not match:
            raise ValueError(f"Invalid atlas key or data URI: {key}")
        ext, encoded = match.groups()
        payload = base64.b64decode(encoded, validate=True)
        with Image.open(io.BytesIO(payload)) as image:
            if image.format != ext.upper() or image.mode not in ("RGB", "RGBA"):
                raise ValueError(f"Unexpected format or channels for {key}: {image.format}, {image.mode}")
            images[key] = image.copy()
        width, height = images[key].size
        filename = f"{key}.{ext}"
        payloads[filename] = payload
        manifest.append(dict(key=key, source=filename, width=width, height=height,
                             mode=images[key].mode, sourceSha256=hashlib.sha256(payload).hexdigest()))
    return hashlib.sha256(html).hexdigest(), source_catalog, catalog, {"textures": manifest}, payloads, images


def png_matches(path, expected):
    try:
        with Image.open(path) as native:
            return (native.format == "PNG" and native.size == expected.size and
                    native.mode == expected.mode and native.tobytes() == expected.tobytes())
    except OSError:
        return False


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")


def write_native(dest, catalog, manifest, payloads, images):
    maps = dest / "Maps"
    maps.mkdir(parents=True, exist_ok=True)
    for key, image in images.items():
        path = maps / f"{key}.png"
        if not png_matches(path, image):
            if f"{key}.png" in payloads:
                path.write_bytes(payloads[f"{key}.png"])
            else:
                image.save(path, format="PNG", optimize=True)
    for filename, expected in (("Catalog.json", catalog), ("TextureManifest.json", manifest)):
        path = dest / filename
        if read_native_json(path) != expected:
            write_json(path, expected)


def read_native_json(path):
    try:
        return json.loads(path.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError):
        return None


def audit(dest, catalog, manifest, images):
    ok = True
    for filename, key, id_key, expected in (("Catalog.json", "records", "id", catalog),
                                           ("TextureManifest.json", "textures", "key", manifest)):
        actual = read_native_json(dest / filename)
        if actual != expected:
            ok = False
            print(f"DRIFT: {filename}")
            old = actual.get(key, []) if isinstance(actual, dict) else []
            old_by_id = {item[id_key]: item for item in old if isinstance(item, dict) and id_key in item} if isinstance(old, list) else {}
            new_by_id = {item[id_key]: item for item in expected[key]}
            for name in sorted(old_by_id.keys() | new_by_id.keys()):
                if old_by_id.get(name) != new_by_id.get(name):
                    print(f"  {name}: missing, extra or changed entry")
        else:
            print(f"PASS: {filename} ({len(expected[key])} entries)")
    for extra in sorted({path.stem for path in (dest / "Maps").glob("*.png")} - images.keys()):
        ok = False
        print(f"DRIFT: unexpected Maps/{extra}.png")
    mismatches = [key for key, image in images.items() if not png_matches(dest / "Maps" / f"{key}.png", image)]
    for key in mismatches:
        print(f"DRIFT: Maps/{key}.png missing, unreadable or different decoded pixels")
    if not mismatches:
        print(f"PASS: all {len(images)} native PNGs match decoded atlas pixels and channels")
    return ok and not mismatches


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", nargs="?", type=Path, default=DEFAULT_SOURCE)
    parser.add_argument("--native-dir", type=Path, default=DEST, help="Native resource directory to audit or regenerate")
    parser.add_argument("--write-native", action="store_true", help="Regenerate PNGs and JSON from the reference HTML; leaves Unity .meta import settings untouched")
    parser.add_argument("--extract", type=Path, metavar="DIR", help="Export original atlas payloads and unflattened catalog literals outside Unity")
    args = parser.parse_args()
    try:
        source = args.source.resolve(strict=True)
        digest, literals, catalog, manifest, payloads, images = read_reference(source)
        print(f"HTML SHA-256: {digest} ({source})")
        if args.extract:
            output = args.extract.resolve()
            if output.is_relative_to(PROJECT / "Assets") or output.is_relative_to(source.parent):
                raise ValueError("Raw extract directory must be outside Unity Assets and the HTML source folder")
            (output / "Atlas").mkdir(parents=True, exist_ok=True)
            for filename, payload in payloads.items():
                (output / "Atlas" / filename).write_bytes(payload)
            write_json(output / "CatalogSource.json", literals)
            write_json(output / "TextureManifest.json", manifest)
            print(f"Exported original atlas payloads and catalog literals to {output}")
        if args.write_native:
            if args.native_dir.resolve().is_relative_to(source.parent):
                raise ValueError("Native output must be outside the HTML source folder")
            write_native(args.native_dir, catalog, manifest, payloads, images)
        if not args.extract or args.write_native:
            return 0 if audit(args.native_dir, catalog, manifest, images) else 1
        return 0
    except (OSError, ValueError, KeyError) as error:
        parser.exit(2, f"error: {error}\n")


if __name__ == "__main__":
    raise SystemExit(main())
