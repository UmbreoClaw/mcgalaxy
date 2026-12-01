#!/usr/bin/env python3
"""
MCGalaxy locale checker - validates translation files in the locale/ folder.

Needs only Python 3 (no extra packages). Run it from the repository root.

  python3 tools/check_locale.py               check every locale file against en.lang
  python3 tools/check_locale.py fr            check only locale/fr.lang
  python3 tools/check_locale.py fr --missing  also list every key fr.lang still lacks
  python3 tools/check_locale.py --new fr      create locale/fr.lang as a starter copy of en.lang
  python3 tools/check_locale.py --code        developer check (also used by CI): everything above,
                                              plus every Locale.Get("key") in the C# source exists
                                              in en.lang and each call passes enough arguments
                                              for the placeholders of every language

Exit code is 1 if any ERROR is found (so it can be used in CI), otherwise 0.

What counts as an ERROR (these can break things in game):
  * a translation uses a placeholder like {2} that the English text doesn't have
    (the server only passes the arguments English needs -> crash when the message is shown)
  * an unknown player token such as λSHORT (only λNICK, λFULL, λACTOR, λTARGET exist)
  * the same key defined twice in one file, or a line that isn't "key = value"

What counts as a WARNING (safe, but worth a look):
  * a translation leaves out a placeholder the English has (that value just won't be shown)
  * keys missing from a translation (English is shown instead) or keys English doesn't have
"""
import glob
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
LOCALE_DIR = os.path.join(ROOT, "locale")
VALID_TOKENS = {"NICK", "FULL", "ACTOR", "TARGET"}

PLACEHOLDER = re.compile(r"(?<!\{)\{(\d+)(?:[,:][^}]*)?\}")
TOKEN = re.compile(r"\u03bb([A-Z]+)")


def load(path):
    """Parse a .lang file the same way MCGalaxy's Locale.cs does."""
    entries, dups, bad = {}, [], []
    with open(path, encoding="utf-8-sig") as f:
        for num, line in enumerate(f.read().split("\n"), 1):
            line = line.rstrip("\r")
            stripped = line.strip()
            if not stripped or stripped.startswith("#"):
                continue
            if "=" not in line:
                bad.append((num, line))
                continue
            key, value = line.split("=", 1)
            key = key.strip()
            if not key:
                bad.append((num, line))
                continue
            if value.startswith(" "):
                value = value[1:]
            if key in entries:
                dups.append((num, key))
            entries[key] = value
    return entries, dups, bad


def placeholders(text):
    return {int(n) for n in PLACEHOLDER.findall(text)}


def check_file(code, english, show_missing):
    path = os.path.join(LOCALE_DIR, code + ".lang")
    trans, dups, bad = load(path)
    errors, warnings = [], []

    for num, key in dups:
        errors.append("line %d: key defined twice: %s" % (num, key))
    for num, line in bad:
        errors.append("line %d: not a 'key = value' line: %s" % (num, line[:60]))

    for key, value in trans.items():
        for tok in TOKEN.findall(value):
            if tok not in VALID_TOKENS:
                errors.append("%s: unknown token \u03bb%s" % (key, tok))
        if key not in english:
            continue
        mine, theirs = placeholders(value), placeholders(english[key])
        extra = sorted(mine - theirs)
        if extra:
            errors.append("%s: uses %s but English only has %s" % (
                key, ", ".join("{%d}" % n for n in extra),
                ", ".join("{%d}" % n for n in sorted(theirs)) or "no placeholders"))
        elif theirs - mine:
            warnings.append("%s: leaves out %s" % (
                key, ", ".join("{%d}" % n for n in sorted(theirs - mine))))

    missing = [k for k in english if k not in trans]
    unknown = [k for k in trans if k not in english]
    same = [k for k in english if k in trans and trans[k] == english[k] and re.search("[A-Za-z]{4}", trans[k])]
    covered = len(english) - len(missing)
    pct = 100.0 * covered / len(english) if english else 100.0

    print("== %s.lang: %d/%d English keys translated (%.1f%%)" % (code, covered, len(english), pct))
    if missing:
        print("   %d keys missing (English will be shown for these)" % len(missing))
        if show_missing:
            for k in missing:
                print("     - %s = %s" % (k, english[k]))
    if unknown:
        print("   %d keys not in en.lang (unused, safe to delete)" % len(unknown))
    if same and code != "en":
        print("   %d values identical to English (may be untranslated, or fine as-is)" % len(same))
    for e in errors:
        print("   ERROR   " + e)
    for w in warnings:
        print("   warning " + w)
    if not errors and not warnings:
        print("   no problems found")
    return len(errors)


def split_args(src, start):
    """Split the top-level comma-separated arguments of a call. src[start] is just after '('."""
    depth, i, cur, args, quote, escape = 0, start, "", [], None, False
    while i < len(src):
        c = src[i]
        if quote:
            cur += c
            if escape:
                escape = False
            elif c == "\\" and quote == '"':
                escape = True
            elif c == quote:
                quote = None
        elif c in "\"'":
            quote = c
            cur += c
        elif c in "([{":
            depth += 1
            cur += c
        elif c in ")]}":
            if depth == 0:
                args.append(cur.strip())
                return args
            depth -= 1
            cur += c
        elif c == "," and depth == 0:
            args.append(cur.strip())
            cur = ""
        else:
            cur += c
        i += 1
    return args


def check_code(english):
    """Developer check: keys referenced from C# exist, and calls pass enough format arguments."""
    others = {}
    for path in glob.glob(os.path.join(LOCALE_DIR, "*.lang")):
        code = os.path.splitext(os.path.basename(path))[0]
        if code != "en":
            others[code] = load(path)[0]

    errors, count = [], 0
    files = []
    for folder in ("MCGalaxy", "GUI", "CLI"):
        files += glob.glob(os.path.join(ROOT, folder, "**", "*.cs"), recursive=True)
    call = re.compile(r'Locale\.Get\(\s*"([^"\\]*)"\s*(\+)?')
    for path in files:
        with open(path, encoding="utf-8-sig", errors="replace") as f:
            src = f.read()
        rel = os.path.relpath(path, ROOT)
        for m in call.finditer(src):
            count += 1
            key, dynamic = m.group(1), bool(m.group(2))
            line = src.count("\n", 0, m.start()) + 1
            if dynamic:  # e.g. Locale.Get("access.type_" + Type, p)
                if not any(k.startswith(key) for k in english):
                    errors.append("%s:%d: no key starts with '%s'" % (rel, line, key))
                continue
            if key not in english:
                errors.append("%s:%d: key missing from en.lang: %s" % (rel, line, key))
                continue
            before = src[max(0, m.start() - 40):m.start()]
            if not re.search(r"(Message|Format|MessageGlobal)\(\s*$", before):
                continue
            args = split_args(src, m.start())
            if not args or not args[0].startswith("Locale.Get"):
                continue
            passed = len(args) - 1
            if passed == 0:
                continue  # unformatted message: placeholders are shown literally, never crash
            for code, values in [("en", english)] + sorted(others.items()):
                if key in values:
                    need = max(placeholders(values[key]) | {-1}) + 1
                    if need > passed:
                        errors.append("%s:%d: %s.lang '%s' needs %d argument(s), code passes %d"
                                      % (rel, line, code, key, need, passed))

    print("== source code: %d Locale.Get calls checked" % count)
    for e in errors:
        print("   ERROR   " + e)
    if not errors:
        print("   no problems found")
    return len(errors)


def new_locale(code):
    if not re.match(r"^[A-Za-z]{2,3}([_-][A-Za-z0-9]+)?$", code):
        sys.exit("'%s' doesn't look like a language code (examples: fr, de, pt_BR)" % code)
    dest = os.path.join(LOCALE_DIR, code + ".lang")
    if os.path.exists(dest):
        sys.exit("%s already exists - not overwriting it" % dest)
    with open(os.path.join(LOCALE_DIR, "en.lang"), encoding="utf-8") as f:
        body = [l for l in f.read().split("\n") if not l.startswith("#")]
    header = [
        "# MCGalaxy locale file: %s" % code,
        "# Translate the text after ' = ' on each line. Do not change the keys (before the '=').",
        "# Keep {0}, {1}, ... placeholders, &X colour codes and \u03bbNICK / \u03bbFULL / \u03bbACTOR / \u03bbTARGET tokens.",
        "# Lines you delete or leave out simply fall back to English.",
        "# Check your work with:  python3 tools/check_locale.py %s" % code,
        "",
    ]
    with open(dest, "w", encoding="utf-8") as f:
        f.write("\n".join(header + body))
    print("Created %s with %d keys to translate." % (dest, sum(1 for l in body if "=" in l)))
    print("In game, run /Language reload and then /Language %s to try it." % code)


def main(argv):
    if "--new" in argv:
        i = argv.index("--new")
        if i + 1 >= len(argv):
            sys.exit("usage: check_locale.py --new <code>")
        new_locale(argv[i + 1])
        return 0

    en_path = os.path.join(LOCALE_DIR, "en.lang")
    english, dups, bad = load(en_path)
    errors = 0
    for num, key in dups:
        print("ERROR   en.lang line %d: key defined twice: %s" % (num, key))
        errors += 1
    for num, line in bad:
        print("ERROR   en.lang line %d: not a 'key = value' line" % num)
        errors += 1

    if "--code" in argv:
        errors += check_code(english)

    show_missing = "--missing" in argv
    codes = [a for a in argv if not a.startswith("--")]
    if not codes:
        codes = sorted(os.path.splitext(os.path.basename(p))[0]
                       for p in glob.glob(os.path.join(LOCALE_DIR, "*.lang")))
        codes = [c for c in codes if c != "en"]
    for code in codes:
        if not os.path.exists(os.path.join(LOCALE_DIR, code + ".lang")):
            print("locale/%s.lang does not exist (create it with --new %s)" % (code, code))
            errors += 1
            continue
        errors += check_file(code, english, show_missing)
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
