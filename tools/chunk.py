"""units.json → work/chunks/cNNN.txt（会話順、話者付き、重複は最初の1回だけ）
行の形: ID<TAB>話者（英語表示名、地の文は空）<TAB>英文（改行は \\n）
"""
import json, os, sys
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
N = int(sys.argv[1]) if len(sys.argv) > 1 else 250
u = json.load(open(os.path.join(ROOT, 'work/units.json'), encoding='utf-8'))
seen = set()
items = []
for x in u:
    if x['en'] in seen: continue
    seen.add(x['en'])
    items.append(x)
d = os.path.join(ROOT, 'work/chunks')
os.makedirs(d, exist_ok=True)
for f in os.listdir(d): os.remove(os.path.join(d, f))
chunks = []
cur = []
for x in items:
    if len(cur) >= N and (x['name'] == '' or len(cur) >= N + 40):
        chunks.append(cur); cur = []
    cur.append(x)
if cur: chunks.append(cur)
for i, c in enumerate(chunks):
    with open(os.path.join(d, 'c%03d.txt' % i), 'w', encoding='utf-8', newline='\n') as f:
        for x in c:
            f.write('%d\t%s\t%s\n' % (x['id'], x['name'], x['en'].replace('\n', '\\n')))
print(len(items), 'lines', len(chunks), 'chunks')
