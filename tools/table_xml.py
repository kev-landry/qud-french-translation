"""Table identity and byte-preserving XML edits for the language tools."""
import re
from collections import Counter
from pathlib import Path
from xml.parsers import expat
from xml.sax.saxutils import escape, quoteattr


# 2.0.212.33 LanguageXml.IsKey declarations, grouped by document root.
# In strings, Context defaults to "" and ID includes all whitespace.
# Untagged prose, pages, naming fragments and repeated unkeyed siblings
# have no engine ID. Keep their occurrence within their keyed parent.
KEYS = {
    "strings": {"string": ("Context", "ID")},
    "activatedabilities": {"ability": ("Command",)},
    "books": {"book": ("ID",)},
    "embarkmodules": {"module": ("Class",), "window": ("ID",), "mode": ("ID",),
                      "location": ("ID",), "pregen": ("ID",), "type": ("ID",)},
    "factions": {"faction": ("Name",), "rank": ("Name",),
                 "interest": ("Tags", "WillBuy", "WillSell", "MatchAny", "Inverse")},
    "genotypes": {"genotype": ("Name",), "stat": ("Name",)},
    "help": {"topic": ("name",)},
    "mods": {"mod": ("Part",)},
    "mutations": {"category": ("Name",), "mutation": ("Name",)},
    "naming": {"namestyle": ("Name",), "templatevar": ("Name",)},
    "objects": {tag: ("Name",) for tag in ("object", "part", "builder", "tag", "stag", "property")},
    "options": {"option": ("ID",)},
    "pronounsets": {"pronounset": ("Name",)},
    "quests": {"quest": ("ID",), "step": ("ID",), "property": ("Name",)},
    # Name doubles as localized display text. A different name is not a deletion.
    "relics": {"relictypemapping": ("Name", "Type")},
    "skills": {"skill": ("Name",), "power": ("Name",)},
    "sparkingbaetyls": {"reward": ("Name",)},
    "subtypes": {"class": ("ID",), "category": ("Name",), "subtype": ("Name",)},
    "templates": {"template": ("ID",), "statDefaultUnit": ("Name",)},
    "worlds": {"world": ("Name",), "cell": ("Name",), "zone": ("Level", "x", "y")},
    # Additional exported tables: use the identifiers in the export itself.
    "biomes": {"biome": ("Name",), "variant": ("Name",)},
    "damagetypes": {"damage": ("Name",), "deathCategory": ("Name",)},
    "inventoryactions": {"inventoryAction": ("Name",)},
    "liquids": {"liquid": ("Name",), "part": ("Name",), "freezeObject": ("Name",)},
    "propertydescriptions": {"propertyDescription": ("Name",)},
    "statistics": {"statistic": ("Name",)},
}
# LanguageXml.TemplateElement embeds markup inside a text field. Use the
# exported selectors there; they are not document-level IsKey attributes.
for family in ("activatedabilities", "templates", "mutations"):
    KEYS[family].update(stat=("Name",), statline=("Name",), switch=("Name",), case=("Value",))

# Values that the engine reads as dictionary keys, enum names or single characters
# (2.0.212.33), although the export marks them as translatable: the hands of ArmsOnEquip;
# the category of a modification, which the schemasoft implant and the data disks compare
# with an English list; the letter of a tinkering bit, of which the game keeps one character.
ENGINE_LOOKUPS = re.compile(
    r"part\[Name=ArmsOnEquip\]#\d+/@(BaseHands|BaseHand|BaseArm|Category)$"
    r"|mod\[Part=[^\]]+\]#\d+/@TinkerCategory$"
    r"|tag\[Name=DisplayCharacter\]#\d+/@Value$"
)


def indexed_nodes(root):
    """Keep the actual parent and track whether a path is safe for deletion.

    A sibling number disambiguates a display path, not an engine identity.
    A unique child of a positional ancestor is still positional.
    """
    family = root.tag.lower()
    schema = KEYS.get(family, {})

    def identity(elem):
        return elem.tag, tuple((a, elem.get(a, "")) for a in schema.get(elem.tag, ()))

    def walk(parent, path, stable):
        frequencies = Counter(map(identity, parent))
        counts = Counter()
        for child in parent:
            key = identity(child)
            fields = key[1]
            ident = ",".join(f"{a}={v}" for a, v in fields)
            label = f"{child.tag}[{ident}]"
            counts[key] += 1
            child_path = f"{path}/{label}#{counts[key]}"
            safe = stable and bool(fields) and all(v.strip() for _, v in fields) and frequencies[key] == 1
            yield child_path, child, parent, safe
            yield from walk(child, child_path, safe)

    yield from walk(root, family, True)


def nodes(root):
    for path, child, _, _ in indexed_nodes(root):
        yield path, child


def structural_slots(root):
    for key, child in nodes(root):
        for name, value in child.attrib.items():
            yield f"{key}/@{name}", value
        if child.text and child.text.strip():
            yield f"{key}/text()", child.text.strip()


START = re.compile(rb'''<(?:[^>"']|"[^"]*"|'[^']*')*>''')
ATTRIBUTE = re.compile(rb'''\s+([\w:.-]+)\s*=\s*("[^"]*"|'[^']*')''')


def rewrite(path, root, edits):
    """Apply {element: None | {attribute (or None for text): value}}.

    Expat locates elements by byte offset, including self-closing tags. Leave
    all unrelated content, comments, whitespace, BOM and entities untouched.
    """
    data = Path(path).read_bytes()
    if not edits:
        return data
    parser = expat.ParserCreate()
    elements = iter(root.iter())
    stack, patches = [], []

    def start(tag, attrs):
        elem = next(elements)
        if tag != elem.tag:
            raise ValueError(f"XML changed while reading {path}")
        stack.append((elem, parser.CurrentByteIndex))

    def end(tag):
        elem, pos = stack.pop()
        if elem not in edits:
            return
        changes = edits[elem]
        opening = START.match(data, pos)
        close = parser.CurrentByteIndex
        if changes is None:
            stop = close if opening[0].endswith(b"/>") else data.index(b">", close) + 1
            line = data.rfind(b"\n", 0, pos) + 1
            if not data[line:pos].strip():
                pos = line
                newline = re.compile(rb"[ \t]*\r?\n").match(data, stop)
                if newline:
                    stop = newline.end()
            patches.append((pos, stop, b""))
            return
        attrs = {m[1].decode(): m for m in ATTRIBUTE.finditer(data, pos, opening.end())}
        for field, value in changes.items():
            if field is None:
                if b"<" in data[opening.end():close] or close == pos:
                    raise ValueError(f"cannot replace mixed content in {path}: {tag}")
                text = escape(value).encode()
                if b"\r\n" in data[opening.end():close]:
                    text = text.replace(b"\n", b"\r\n")
                patches.append((opening.end(), close, text))
            elif value is None:
                patches.append((*attrs[field].span(), b""))
            elif field not in attrs:
                # A context-free string may acquire a context in a later export.
                insert = opening.end() - (2 if opening[0].endswith(b"/>") else 1)
                patches.append((insert, insert, f" {field}={quoteattr(value)}".encode()))
            else:
                patches.append((*attrs[field].span(2), quoteattr(value).encode()))

    parser.StartElementHandler = start
    parser.EndElementHandler = end
    parser.Parse(data, True)
    chunks, offset = [], 0
    for begin, stop, replacement in sorted(patches):
        if begin < offset:
            raise ValueError(f"overlapping edits in {path}")
        chunks.extend((data[offset:begin], replacement))
        offset = stop
    chunks.append(data[offset:])
    return b"".join(chunks)
