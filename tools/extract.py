"""シナリオ表から訳す単位を取り出す → work/units.json
各単位: id（通し番号）, sheet, row, cmd, spk（Arg1 の話者キー）, name（英語の表示名）, en（Text 列）
"""
import json, re, collections, os
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
b = json.load(open(os.path.join(ROOT, 'work/scen/-298457854328812067_TEST_13TH.book.json'), encoding='utf-8'))
c = json.load(open(os.path.join(ROOT, 'work/scen/5976529459962703795_Boot.chapter.json'), encoding='utf-8'))

loc = {}
chars = {}
for st in c['settingList']:
    if st['name'].endswith('Localize'):
        for r in st['rows'][1:]:
            s = r['strings'] + ['', '']
            if s[0]: loc[s[0]] = s[1]
    if st['name'].endswith('Character'):
        for r in st['rows'][1:]:
            s = r['strings'] + ['', '']
            if s[0] and s[0] not in chars: chars[s[0]] = s[1]

tagre = re.compile(r'<[^>]+>')
def disp(spk):
    nt = chars.get(spk, spk)
    if nt == '': nt = spk
    v = loc.get(nt, loc.get(spk, nt))
    return tagre.sub('', v).strip()

units = []
for g in b['importGridList']:
    sheet = g['name'].split(':')[-1]
    rows = g['rows']
    hdr = rows[0]['strings']
    if 'Text' not in hdr: continue
    ti = hdr.index('Text')
    for i, r in enumerate(rows[1:], 1):
        s = r['strings']
        if len(s) <= ti or not s[ti].strip(): continue
        cmd = s[0]
        if cmd.startswith('//'): continue
        spk = s[1] if cmd == '' else ''
        units.append({'id': len(units), 'sheet': sheet, 'row': i, 'cmd': cmd, 'spk': spk,
                      'name': disp(spk) if spk else '', 'en': s[ti]})
json.dump(units, open(os.path.join(ROOT, 'work/units.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
json.dump({'loc': loc, 'chars': chars}, open(os.path.join(ROOT, 'work/loc.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(units), 'unique', len(set(u['en'] for u in units)))
print(collections.Counter(u['cmd'] for u in units))
print(collections.Counter(u['name'] for u in units).most_common(50))
tags = collections.Counter()
for u in units:
    for t in re.findall(r'<[^>]*>|\[[^\]]*\]|\{[^}]*\}', u['en']): tags[re.sub(r'=.*', '=', t)] += 1
print(tags.most_common(40))
