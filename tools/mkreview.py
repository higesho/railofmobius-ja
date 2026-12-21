"""対訳チェックのジョブを作る: work/chunks（会話順・話者付き）と build の text.txt から
work/review/rNN.txt（EN/JA 対訳、注意行付き）を作る。2 チャンク＝約 500 行で 1 ジョブ。"""
import os, re, glob, json
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
def unesc(s): return s.replace('\\n', '\n').replace('\\t', '\t').replace('\\\\', '\\')
tr = {}
for l in open(os.path.join(ROOT, 'build/RailOfMobius_JP/text.txt'), encoding='utf-8'):
    l = l.rstrip('\n')
    if '\t' in l:
        en, ja = l.split('\t', 1); tr[unesc(en)] = unesc(ja)
FP = {'Ren': ('俺',), 'Sol': ('俺',), 'Cecilia': ('私',), 'Luna': ('私',), 'Denes': ('私',), 'S': ('私',)}
BAD = {'Ren': ['僕', 'あたし', '私は', '私が'], 'Sol': ['僕', '私は'], 'Cecilia': ['俺', '僕', 'あたし', 'ですわ'],
       'Luna': ['俺', '僕', 'あたし', 'ですわ'], 'Denes': ['俺', '僕', 'あたし'], 'S': ['俺', '僕']}
out = os.path.join(ROOT, 'work/review'); os.makedirs(out, exist_ok=True)
chunks = sorted(glob.glob(os.path.join(ROOT, 'work/chunks/c*.txt')))
n = 0
for j in range(0, len(chunks), 2):
    lines = []
    for c in chunks[j:j + 2]:
        for l in open(c, encoding='utf-8'):
            l = l.rstrip('\n')
            if not l: continue
            i, name, en = l.split('\t', 2)
            en = unesc(en)
            ja = tr.get(en)
            if ja is None: continue
            spk = name or '地の文'
            lines.append('@%s 〔%s〕' % (i, spk))
            lines.append('EN: ' + en.replace('\n', '\\n'))
            lines.append('JA: ' + ja.replace('\n', '\\n'))
            for b in BAD.get(name, []):
                if b in re.sub(r'「[^」]*『[^』]*』', '', ja):
                    lines.append('注意: %s の台詞に「%s」（口調表と照合）' % (name, b))
            if not name and re.search(r'お前', ja) and not ja.startswith('「'):
                lines.append('注意: 地の文に「お前」')
    open(os.path.join(out, 'r%02d.txt' % n), 'w', encoding='utf-8').write('\n'.join(lines) + '\n')
    n += 1
print('jobs', n)
