import os, re, sys

ROOT = os.path.abspath(sys.argv[1])
md_files = []
for dp, dn, fn in os.walk(ROOT):
    dn[:] = [d for d in dn if d not in ('.git', 'build', '.dotnet', 'node_modules')]
    for f in fn:
        if f.lower().endswith('.md'):
            md_files.append(os.path.join(dp, f))

link_re = re.compile(r'!?\[[^\]]*\]\(([^)]+)\)')
broken = []
for p in md_files:
    with open(p, 'r', encoding='utf-8') as fh:
        text = fh.read()
    for m in link_re.finditer(text):
        url = m.group(1).strip()
        if url.startswith(('http://', 'https://', 'mailto:', '#', 'data:')):
            continue
        target = url.split('#')[0].split('?')[0]
        if not target:
            continue
        dest = os.path.normpath(os.path.join(os.path.dirname(p), target))
        if not os.path.exists(dest):
            broken.append((os.path.relpath(p, ROOT).replace('\\', '/'), url))

print(f'checked {len(md_files)} md files, broken relative links: {len(broken)}')
for a, b in broken:
    print('  BROKEN', a, '->', b)
sys.exit(1 if broken else 0)
