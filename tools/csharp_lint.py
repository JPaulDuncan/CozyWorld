#!/usr/bin/env python3
"""Static structural checks for the Slowglass C#.

WHAT THIS IS NOT: a compiler. There is no .NET SDK in the environment this project
was built in (the installer host is blocked by the outbound proxy), so the C# has
never been compiled. This tool catches the class of mistakes that survive careful
writing but would stop a build — unbalanced braces, a class that doesn't match its
file, a type referenced but never defined, a `using` that a Core file is forbidden
to have. It cannot catch type errors, overload resolution, or nullability.

That limitation is stated plainly in README.md and docs/08 rather than papered over.

Usage:  python3 tools/csharp_lint.py unity/
"""
from __future__ import annotations

import os
import re
import sys
from collections import defaultdict

# Types from the BCL and UnityEngine that we expect to see referenced but will
# never find a definition for in this tree.
KNOWN_EXTERNAL = {
    # BCL
    "System", "Math", "Array", "String", "Convert", "Exception", "FormatException",
    "ArgumentNullException", "ArgumentException", "InvalidOperationException",
    "StringBuilder", "CultureInfo", "NumberStyles", "IEnumerable", "IEnumerator",
    "IReadOnlyList", "IReadOnlyDictionary", "IList", "ICollection", "List",
    "Dictionary", "HashSet", "KeyValuePair", "StringComparer", "Path", "File",
    "Random", "Action", "Func", "Nullable", "Comparison", "IComparable",
    "IDisposable", "Object", "Type", "Enum",
    # UnityEngine
    "MonoBehaviour", "ScriptableObject", "GameObject", "Transform", "Component",
    "Vector2", "Vector3", "Vector4", "Vector2Int", "Vector3Int", "Quaternion",
    "Color", "Color32", "Mathf", "Debug", "Time", "Texture3D", "Texture2D",
    "TextureFormat", "TextureWrapMode", "FilterMode", "Shader", "Material",
    "Bounds", "Rect", "LayerMask", "Physics", "RaycastHit", "Animator",
    "Application", "Coroutine", "WaitForSeconds", "Resources", "Screen",
    "SerializeField", "Tooltip", "Header", "Range", "DefaultExecutionOrder",
    "RequireComponent", "System.Serializable", "Serializable",
    "UnityWebRequest", "DownloadHandler", "AudioSource", "ParticleSystem",
    "Camera", "Renderer", "MeshRenderer", "Collider", "Rigidbody",
}

TYPE_DECL = re.compile(
    r'^\s*(?:\[[^\]]*\]\s*)*'
    r'(?:public|internal|private|protected|\s)*'
    r'(?:static\s+|sealed\s+|abstract\s+|partial\s+|readonly\s+|unsafe\s+)*'
    r'(class|struct|interface|enum)\s+([A-Za-z_]\w*)',
    re.MULTILINE)

USING = re.compile(r'^\s*using\s+([A-Za-z_][\w.]*)\s*;', re.MULTILINE)
NAMESPACE = re.compile(r'^\s*namespace\s+([A-Za-z_][\w.]*)', re.MULTILINE)

# Identifiers used in a position that implies a TYPE rather than a member.
#
# The member-access form `Foo.Bar` is the tricky one: `db.Goods.TryGetValue` has
# `Goods` in exactly the same shape as a static type reference, but it is a
# property. Two guards handle it — a negative lookbehind for a preceding dot, and
# an exclusion list of every member name declared anywhere in the tree.
TYPE_USE = re.compile(
    r'\bnew\s+([A-Z]\w*)'
    r'|:\s*([A-Z]\w*)\s*(?:,|\{|$)'
    r'|(?<![.\w])([A-Z]\w*)\s*\.\s*[A-Za-z_]'
    r'|<\s*([A-Z]\w*)\s*>')

# Member declarations: `public readonly Dictionary<..> Goods = ...`, `public float
# Held => ...`, `void OnHour(float h)`, `public string Id;` and so on.
MEMBER_DECL = re.compile(
    r'\b(?:public|private|protected|internal)\s+'
    r'(?:static\s+|readonly\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|const\s+|event\s+|async\s+)*'
    r'(?:[\w<>\[\],\s.?]+?)\s+'
    r'([A-Za-z_]\w*)\s*(?:[;={(]|=>)')


class Finding:
    def __init__(self, path, line, severity, message):
        self.path, self.line, self.severity, self.message = path, line, severity, message

    def __str__(self):
        loc = f"{self.path}:{self.line}" if self.line else self.path
        return f"  {self.severity:<7} {loc}\n            {self.message}"


def strip_comments_and_strings(text):
    """Blank out comments and string literals so they can't produce false matches.
    Preserves line structure so reported line numbers stay correct."""
    out = []
    i, n = 0, len(text)
    while i < n:
        ch = text[i]
        if ch == '/' and i + 1 < n and text[i + 1] == '/':
            while i < n and text[i] != '\n':
                out.append(' ')
                i += 1
        elif ch == '/' and i + 1 < n and text[i + 1] == '*':
            while i < n and not (text[i] == '*' and i + 1 < n and text[i + 1] == '/'):
                out.append('\n' if text[i] == '\n' else ' ')
                i += 1
            out.append('  ')
            i += 2
        elif ch == '"':
            verbatim = i > 0 and text[i - 1] == '@'
            out.append(' ')
            i += 1
            while i < n:
                if not verbatim and text[i] == '\\':
                    out.append('  ')
                    i += 2
                    continue
                if text[i] == '"':
                    out.append(' ')
                    i += 1
                    break
                out.append('\n' if text[i] == '\n' else ' ')
                i += 1
        elif ch == "'":
            out.append(' ')
            i += 1
            while i < n and text[i] != "'":
                if text[i] == '\\':
                    out.append('  ')
                    i += 2
                    continue
                out.append(' ')
                i += 1
            if i < n:
                out.append(' ')
                i += 1
        else:
            out.append(ch)
            i += 1
    return ''.join(out)


def line_of(text, index):
    return text.count('\n', 0, index) + 1


def collect(root):
    files = []
    for dirpath, _dirs, names in os.walk(root):
        for name in names:
            if name.endswith('.cs'):
                files.append(os.path.join(dirpath, name))
    return sorted(files)


def main(argv):
    root = argv[1] if len(argv) > 1 else 'unity/'
    files = collect(root)
    if not files:
        print(f"No .cs files under {root}")
        return 1

    findings = []
    declared = {}                       # type name -> path
    declared_per_file = defaultdict(list)
    usings_per_file = {}
    namespace_per_file = {}
    sources = {}

    # --- pass 1: declarations, braces, purity ------------------------------
    for path in files:
        raw = open(path, encoding='utf-8').read()
        code = strip_comments_and_strings(raw)
        sources[path] = code

        depth = 0
        for i, ch in enumerate(code):
            if ch == '{':
                depth += 1
            elif ch == '}':
                depth -= 1
                if depth < 0:
                    findings.append(Finding(path, line_of(code, i), "ERROR",
                                            "closing brace with no matching open"))
                    break
        if depth > 0:
            findings.append(Finding(path, None, "ERROR",
                                    f"{depth} unclosed brace(s) at end of file"))

        for m in TYPE_DECL.finditer(code):
            name = m.group(2)
            declared_per_file[path].append(name)
            if name in declared and declared[name] != path:
                findings.append(Finding(path, line_of(code, m.start()), "ERROR",
                                        f"type '{name}' is also declared in {declared[name]}"))
            declared[name] = path

        usings_per_file[path] = set(USING.findall(code))
        ns = NAMESPACE.search(code)
        namespace_per_file[path] = ns.group(1) if ns else None

        # THE PURITY RULE. Slowglass.Core is compiled with noEngineReferences so the
        # balance layer runs in tests and in the Python simulator. A single stray
        # `using UnityEngine` silently breaks that and nobody notices until someone
        # tries to run the model headless.
        if os.sep + 'Core' + os.sep in path:
            for u in usings_per_file[path]:
                if u.startswith('UnityEngine') or u.startswith('UnityEditor'):
                    findings.append(Finding(path, None, "ERROR",
                        f"Slowglass.Core must not import '{u}'. Core is the engine-free, "
                        "testable layer — see docs/00 and the asmdef's noEngineReferences."))
            if re.search(r'\bUnityEngine\s*\.', code):
                findings.append(Finding(path, None, "ERROR",
                    "Slowglass.Core references UnityEngine by qualified name."))

        # File/type agreement, so navigation and the build both behave.
        stem = os.path.splitext(os.path.basename(path))[0]
        if declared_per_file[path] and stem not in declared_per_file[path]:
            findings.append(Finding(path, None, "WARN",
                f"no type named '{stem}' in this file (declares: "
                f"{', '.join(declared_per_file[path][:4])})"))

    # --- pass 2: unresolved type references --------------------------------
    # Every member name declared anywhere is a legitimate thing to see before a
    # dot, so it must not be reported as an unknown type.
    members = set()
    for code in sources.values():
        for m in MEMBER_DECL.finditer(code):
            members.add(m.group(1))
        # enum members and object-initialiser keys read the same way
        for m in re.finditer(r'^\s*([A-Z]\w*)\s*(?:=|,|$)', code, re.MULTILINE):
            members.add(m.group(1))

    all_known = set(declared) | KNOWN_EXTERNAL
    for path, code in sources.items():
        unresolved = {}
        for m in TYPE_USE.finditer(code):
            name = next((g for g in m.groups() if g), None)
            if not name or name in all_known or name in members:
                continue
            # Namespace prefixes and generic parameters produce noise; skip the
            # obvious ones rather than reporting a wall of false positives.
            if name in ('Slowglass', 'Core', 'Unity', 'UnityEngine', 'System', 'T'):
                continue
            if len(name) <= 2:
                continue
            unresolved.setdefault(name, line_of(code, m.start()))
        for name, line in sorted(unresolved.items()):
            findings.append(Finding(path, line, "ERROR",
                                    f"type '{name}' is referenced but never declared"))

    # --- pass 3: namespace / assembly hygiene ------------------------------
    for path, ns in namespace_per_file.items():
        if ns is None:
            findings.append(Finding(path, None, "WARN", "file declares no namespace"))
            continue
        expected = 'Slowglass.Core' if os.sep + 'Core' + os.sep in path else 'Slowglass.Unity'
        if ns != expected:
            findings.append(Finding(path, None, "WARN",
                                    f"namespace is '{ns}', expected '{expected}' for its assembly"))

    # --- report -------------------------------------------------------------
    errors = [f for f in findings if f.severity == "ERROR"]
    warns = [f for f in findings if f.severity == "WARN"]

    print(f"Slowglass C# lint — {len(files)} files, {len(declared)} types, "
          f"{len(members)} members\n")
    if errors:
        print(f"{len(errors)} error(s):")
        for f in errors:
            print(f)
        print()
    if warns:
        print(f"{len(warns)} warning(s):")
        for f in warns:
            print(f)
        print()
    if not findings:
        print("Clean.\n")

    print("Checked: brace balance, duplicate type names, file/type agreement,")
    print("unresolved type references, namespace/assembly agreement, and the")
    print("Core-must-not-import-UnityEngine purity rule.")
    print("NOT checked (needs a real compiler, unavailable here): type correctness,")
    print("overload resolution, nullability, generic constraints.")

    return 1 if errors else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv))
