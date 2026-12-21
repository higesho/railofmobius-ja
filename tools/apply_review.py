"""対訳チェックの結果（work/review/out/rNN.json）を text/fixes_review.tsv（英語<TAB>訳）にする。
鍵（ID）→ 英語は work/units.json から。タグと \\n の数が原文と違う直しは採らずに報告する。
text/review_reject.txt に書いた ID は採らない。"""
import os, re, json, glob
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
units = {str(u['id']): u['en'] for u in json.load(open(os.path.join(ROOT, 'work/units.json'), encoding='utf-8'))}
rej = set()
rp = os.path.join(ROOT, 'text/review_reject.txt')
if os.path.exists(rp):
    rej = {l.split()[0] for l in open(rp, encoding='utf-8') if l.strip() and not l.startswith('#')}
def tags(s): return sorted(re.findall(r'<[^>]*>', s))
def esc(s): return s.replace('\\', '\\\\').replace('\t', '\\t').replace('\n', '\\n')
out = {}; log = []; bad = 0
for f in sorted(glob.glob(os.path.join(ROOT, 'work/review/out/r*.json'))):
    for it in json.load(open(f, encoding='utf-8')):
        k = str(it['key']); ja = it['ja'].replace('\\n', '\n')
        if k in rej: continue
        en = units.get(k)
        if en is None: log.append('NOKEY %s %s' % (os.path.basename(f), k)); bad += 1; continue
        if tags(en) != tags(ja) or en.count('\n') != ja.count('\n'):
            log.append('FORM %s %s\n  EN %s\n  JA %s' % (os.path.basename(f), k, en, ja)); bad += 1; continue
        out[en] = ja
        log.append('%s\t%s\t%s\t%s' % (k, it.get('type', ''), it.get('why', ''), ja.replace('\n', '\\n')))
with open(os.path.join(ROOT, 'text/fixes_review.tsv'), 'w', encoding='utf-8', newline='\n') as w:
    for en, ja in out.items(): w.write(esc(en) + '\t' + esc(ja) + '\n')
open(os.path.join(ROOT, 'work/review_log.txt'), 'w', encoding='utf-8').write('\n'.join(log) + '\n')
print('applied', len(out), 'bad', bad)
