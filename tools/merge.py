"""訳の統合: work/out/*.txt（ID<TAB>訳）＋ text/fixes*.tsv（英語<TAB>訳、後勝ち）→ build/RailOfMobius_JP/text.txt
優先順位: fixes*.tsv > out。その後 text/postfix.tsv（置換前<TAB>置換後、正規表現可: 先頭 re:）で表記を揃える。
検査: タグ・<param>・\\n の数の一致、英字の残り、ID の欠け → work/check.txt
"""
import json, os, re, glob, sys, collections
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
sys.stdout.reconfigure(encoding='utf-8')
units = json.load(open(os.path.join(ROOT, 'work/units.json'), encoding='utf-8'))
by_id = {u['id']: u for u in units}

out = {}
for f in sorted(glob.glob(os.path.join(ROOT, 'work/out/c*.txt'))):
    for line in open(f, encoding='utf-8-sig'):
        line = line.rstrip('\r\n')
        if not line or '\t' not in line: continue
        i, ja = line.split('\t', 1)
        try: i = int(i)
        except ValueError: continue
        out[i] = ja

def esc(s): return s.replace('\\', '\\\\').replace('\t', '\\t').replace('\r', '').replace('\n', '\\n')
def unesc_n(s): return s.replace('\\n', '\n')

# 英語 → 訳（最初に出た ID の訳）
tr = {}
missing = []
for u in units:
    en = u['en']
    if en in tr: continue
    if u['id'] in out: tr[en] = unesc_n(out[u['id']])
for u in units:
    if u['en'] not in tr: missing.append(u)

fixes = {}
for f in sorted(glob.glob(os.path.join(ROOT, 'text/fixes*.tsv'))):
    for line in open(f, encoding='utf-8-sig'):
        line = line.rstrip('\r\n')
        if not line or line.startswith('#') or '\t' not in line: continue
        en, ja = line.split('\t', 1)
        fixes[unesc_n(en)] = unesc_n(ja)
for en, ja in fixes.items(): tr[en] = ja

post = []
pf = os.path.join(ROOT, 'text/postfix.tsv')
if os.path.exists(pf):
    for line in open(pf, encoding='utf-8-sig'):
        line = line.rstrip('\r\n')
        if not line or line.startswith('#') or '\t' not in line: continue
        a, b = line.split('\t', 1)
        post.append((re.compile(a[3:]) if a.startswith('re:') else a, b))

def postfix(s):
    for a, b in post:
        s = a.sub(b, s) if hasattr(a, 'sub') else s.replace(a, b)
    return s

tagre = re.compile(r'<[^>]+>')
probs = []
for en in list(tr):
    ja = postfix(tr[en])
    # 機械的な整え: 半角の ! ? を全角に（タグの外だけ）、... を …… に
    parts = re.split(r'(<[^>]+>)', ja)
    for k in range(0, len(parts), 2):
        p = parts[k]
        p = re.sub(r'(?<=[^\x00-\x7f])!', '！', p); p = re.sub(r'(?<=[^\x00-\x7f])\?', '？', p)
        p = re.sub(r'!(?=[^\x00-\x7f])', '！', p); p = re.sub(r'\?(?=[^\x00-\x7f])', '？', p)
        p = p.replace('...', '…')
        parts[k] = p
    ja = ''.join(parts)
    tr[en] = ja
    if sorted(tagre.findall(en)) != sorted(tagre.findall(ja)):
        probs.append(('tag', en, ja))
    if en.count('\n') != ja.count('\n'):
        probs.append(('nl', en, ja))
    if re.search(r'[A-Za-z]{4,}', tagre.sub('', ja)) and not re.search(r'Interaction|Perfection|Key Vision|VIP|Pikachu|Mode|HP|GT|XX', ja):
        probs.append(('latin', en, ja))
    if '\t' in ja: probs.append(('tab', en, ja))

os.makedirs(os.path.join(ROOT, 'build/RailOfMobius_JP'), exist_ok=True)
with open(os.path.join(ROOT, 'build/RailOfMobius_JP/text.txt'), 'w', encoding='utf-8', newline='\n') as f:
    f.write('# Rail of Mobius 日本語訳（英語<TAB>日本語、改行は \\n）。直したい行は user.txt に同じ形で書くと優先されます\n')
    for en, ja in tr.items():
        f.write(esc(en) + '\t' + esc(ja) + '\n')
with open(os.path.join(ROOT, 'work/check.txt'), 'w', encoding='utf-8') as f:
    for m in missing: f.write('MISSING\t%d\t%s\n' % (m['id'], esc(m['en'])))
    for k, en, ja in probs: f.write('%s\t%s\t%s\n' % (k, esc(en), esc(ja)))
print('entries', len(tr), 'missing', len(missing), 'problems', collections.Counter(p[0] for p in probs))
