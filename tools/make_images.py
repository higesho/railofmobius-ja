"""文字入りの UI 画像の日本語版を作る → build/img/<テクスチャ名>_<幅>x<高さ>.png
出力は「重ね画像」: 変えた範囲だけ画素が入り、マスク（アルファ 0 以外）以外の場所は元の画像のまま使われる。
  ・英字を消した背景は、文字の左右の画素から行ごとに補間して作る（元の画素は入れない）
  ・見出しは画像全体を新しく描く
実行時（Img.cs）は重ね画像の A=0 を「元のまま」、A>0 を「この画素に置き換え」と読む。
置き換え先を透明にしたい画素は (0,0,0,1) で表す（A=1 → 透明）。
フォントは Noto Sans JP / Noto Serif JP（SIL OFL 1.1、Windows 付属）。
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
SRC = os.path.join(ROOT, 'work', 'artui')
OUT = os.path.join(ROOT, 'build', 'img')
PREV = os.path.join(ROOT, 'capture', 'img_preview')
SANS = 'C:/Windows/Fonts/NotoSansJP-VF.ttf'
SERIF = 'C:/Windows/Fonts/NotoSerifJP-VF.ttf'


def font(path, size, wght):
    f = ImageFont.truetype(path, size)
    f.set_variation_by_axes([wght])
    return f


def src(name):
    if os.path.exists(os.path.join(SRC, name + '.png')):
        return Image.open(os.path.join(SRC, name + '.png')).convert('RGBA')
    for f in os.listdir(SRC):
        if f.endswith('__' + name + '.png'):
            return Image.open(os.path.join(SRC, f)).convert('RGBA')
    raise SystemExit('no ' + name)


def text_box(im, box, pred):
    """box の中で pred(画素) を満たす画素の外接矩形"""
    x0, y0, x1, y1 = box
    xs, ys = [], []
    for y in range(y0, y1):
        for x in range(x0, x1):
            if pred(im.getpixel((x, y))):
                xs.append(x); ys.append(y)
    if not xs: return None
    return min(xs), min(ys), max(xs) + 1, max(ys) + 1


def erase_rows(im, box, pad=2):
    """box（左右に pad 広げる）の中を、行ごとに左右端の画素の線形補間で塗る"""
    w, h = im.size
    x0, y0, x1, y1 = box
    x0 = max(0, x0 - pad); x1 = min(w - 1, x1 + pad); y0 = max(0, y0 - pad); y1 = min(h, y1 + pad)
    out = im.copy()
    for y in range(y0, y1):
        a = im.getpixel((x0, y)); b = im.getpixel((x1, y))
        for x in range(x0, x1 + 1):
            t = (x - x0) / max(1, (x1 - x0))
            out.putpixel((x, y), tuple(int(round(a[i] * (1 - t) + b[i] * t)) for i in range(4)))
    return out, (x0, y0, x1 + 1, y1)


def erase_rowmode(im, region, is_text, dil=1):
    """region の中で is_text の画素（dil 画素ふくらませる）を、その行の文字でない画素の最頻色で塗る"""
    import collections
    x0, y0, x1, y1 = region
    m = set()
    for y in range(y0, y1):
        for x in range(x0, x1):
            if is_text(im.getpixel((x, y))):
                for dy in range(-dil, dil + 1):
                    for dx in range(-dil, dil + 1):
                        if x0 <= x + dx < x1 and y0 <= y + dy < y1: m.add((x + dx, y + dy))
    out = im.copy()
    for y in range(y0, y1):
        c = collections.Counter(im.getpixel((x, y)) for x in range(x0, x1) if (x, y) not in m)
        if not c:   # 行が全部文字: 上の行の色
            col = out.getpixel((x0, y - 1))
        else:
            col = c.most_common(1)[0][0]
        for x in range(x0, x1):
            if (x, y) in m: out.putpixel((x, y), col)
    return out


def draw_text(im, text, fnt, center, fill, stroke=0, stroke_fill=None, glow=None, shadow=None):
    """center=(cx,cy) に文字を置く。glow=(色, 半径) で外側をぼかした光、shadow=(dx,dy,色)"""
    w, h = im.size
    layer = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    bb = d.textbbox((0, 0), text, font=fnt, stroke_width=stroke)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    x = center[0] - tw / 2 - bb[0]; y = center[1] - th / 2 - bb[1]
    if glow:
        g = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        ImageDraw.Draw(g).text((x, y), text, font=fnt, fill=glow[0], stroke_width=stroke + glow[1], stroke_fill=glow[0])
        g = g.filter(ImageFilter.GaussianBlur(glow[1]))
        im.alpha_composite(g)
    if shadow:
        s = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        ImageDraw.Draw(s).text((x + shadow[0], y + shadow[1]), text, font=fnt, fill=shadow[2], stroke_width=stroke, stroke_fill=shadow[2])
        im.alpha_composite(s)
    d.text((x, y), text, font=fnt, fill=fill, stroke_width=stroke, stroke_fill=stroke_fill or fill)
    im.alpha_composite(layer)
    return (x + bb[0], y + bb[1], x + bb[2], y + bb[3])


def save(name, orig, new, region):
    """region の中だけ new を重ね画像として保存"""
    w, h = orig.size
    ov = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    x0, y0, x1, y1 = [int(v) for v in region]
    for y in range(max(0, y0), min(h, y1)):
        for x in range(max(0, x0), min(w, x1)):
            p = new.getpixel((x, y))
            ov.putpixel((x, y), p if p[3] > 1 else (0, 0, 0, 1))
    os.makedirs(OUT, exist_ok=True); os.makedirs(PREV, exist_ok=True)
    tex = name.split('__')[-1]
    ov.save(os.path.join(OUT, '%s_%dx%d.png' % (tex, w, h)))
    # 確認用: 元と新を並べる（配布しない）
    pv = Image.new('RGBA', (w * 2 + 6, h), (255, 0, 255, 255))
    pv.alpha_composite(orig, (0, 0)); pv.alpha_composite(new, (w + 6, 0))
    pv.save(os.path.join(PREV, '%s_%dx%d.png' % (tex, w, h)))


white = lambda p: p[3] > 120 and p[0] > 200 and p[1] > 200 and p[2] > 200


# タイトルのボタン（408x56、横グラデーションの帯に白い明朝体＋濃い青の縁）
def title_btn(tex, label):
    im = src(tex)
    # 文字（白と縁取り）: 帯の中央付近で、帯の色より明るいか、縁の濃い色
    bb = text_box(im, (60, 0, 348, 56), lambda p: p[3] > 150 and (p[0] > 150 or (p[2] < 120 and p[0] < 40)))
    bb = (bb[0] - 3, 0, bb[2] + 3, 56)
    new, reg = erase_rows(im, bb, pad=3)
    f = font(SERIF, 27, 800)
    tb = draw_text(new, label, f, (im.width / 2, 27), (255, 255, 255, 255), stroke=2, stroke_fill=(10, 50, 110, 255),
                   glow=((120, 210, 255, 170), 3))
    reg = (min(reg[0], tb[0] - 8), 0, max(reg[2], tb[2] + 8), 56)
    save(tex, im, new, reg)


# メッセージ窓のボタン（78x57、アイコン＋下に小さい英字）
def mes_btn(tex, label):
    im = src(tex)
    reg = (18, 36, 63, 56)
    new = erase_rowmode(im, reg, lambda p: p[0] > 60)
    # 右の縁に掛かった英字（Config の g など）: 同じ列の文字より上の画素で置き換える
    rim = src('other__mes__config_a__Config_A' if tex.endswith('_A') else 'other__mes__config__Config')   # 縁の見本（アイコンが右端に掛からない）
    for x in range(61, 72):
        ref = rim.getpixel((x, 34))
        for y in range(36, 56):
            p = im.getpixel((x, y))
            if sum(abs(p[k] - ref[k]) for k in range(3)) > (90 if p[0] > 120 else 60):
                new.putpixel((x, y), rim.getpixel((x, 34)))
    reg = (reg[0], reg[1], 72, reg[3])
    size = 12 if len(label) <= 3 else 11
    f = font(SANS, size, 800)
    tb = draw_text(new, label, f, (40.5, 46), (235, 250, 255, 255), stroke=1, stroke_fill=(10, 60, 110, 255))
    save(tex, im, new, (min(reg[0], tb[0] - 1), min(reg[1], tb[1] - 1), max(reg[2], tb[2] + 1), max(reg[3], tb[3] + 1)))


# 平らな背景に白い字（AUTO SAVE / NO DATA, 270x150）
def flat(tex, label):
    im = src(tex)
    bg = im.getpixel((40, 75))
    far = lambda p: sum(abs(p[k] - bg[k]) for k in range(3)) > 12
    bb = text_box(im, (12, 12, 258, 138), far)
    reg = (bb[0] - 6, bb[1] - 6, bb[2] + 6, bb[3] + 6)
    new = erase_rowmode(im, reg, far, dil=2)
    f = font(SANS, 24, 800)
    tb = draw_text(new, label, f, (im.width / 2, (bb[1] + bb[3]) / 2), (255, 255, 255, 255), stroke=2, stroke_fill=(70, 150, 170, 255))
    save(tex, im, new, (min(reg[0], tb[0] - 3), min(reg[1], tb[1] - 3), max(reg[2], tb[2] + 3), max(reg[3], tb[3] + 3)))


# 画面の見出し（白い太字＋濃紺の縁、透明の背景）: 全体を描き直す
def heading(tex, label, size=None):
    im = src(tex)
    w, h = im.size
    new = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    s = size or int(h * 0.72)
    f = font(SANS, s, 900)
    while True:
        d = ImageDraw.Draw(new)
        bb = d.textbbox((0, 0), label, font=f, stroke_width=3)
        if bb[2] - bb[0] <= w - 4 or s < 10: break
        s -= 2; f = font(SANS, s, 900)
    bbo = text_box(im, (0, 0, w, h), lambda p: p[3] > 100)
    cy = (bbo[1] + bbo[3]) / 2 if bbo else h / 2
    # 元の見出しは左寄せ。日本語も左に寄せる
    tw = bb[2] - bb[0]
    left = bbo[0] if bbo else 2
    draw_text(new, label, f, (left + tw / 2 + 2, cy), (255, 255, 255, 255), stroke=3, stroke_fill=(0, 62, 115, 255),
              shadow=(2, 3, (0, 30, 60, 160)))
    save(tex, im, new, (0, 0, w, h))


TITLE = [('start_btn', 'はじめから'), ('start_btnA', 'はじめから'), ('load_btn', 'つづきから'), ('load_btnA', 'つづきから'),
         ('extra_btn', 'おまけ'), ('extra_btnA', 'おまけ'), ('config_btn', '設定'), ('config_btnA', '設定'),
         ('exit_btn', '終了'), ('exit_btnA', '終了')]
MES = [('auto', 'オート'), ('auto_A', 'オート'), ('skip', 'スキップ'), ('skip_A', 'スキップ'), ('Save', 'セーブ'), ('Save_A', 'セーブ'),
       ('Load', 'ロード'), ('Load_A', 'ロード'), ('Log', 'ログ'), ('Log_A', 'ログ'), ('Config', '設定'), ('Config_A', '設定')]

if __name__ == '__main__':
    for t, l in TITLE: title_btn(t, l)
    for t, l in MES:
        im = src(t)
        if im.size == (78, 57): mes_btn(t, l)
    flat('autosave', 'オートセーブ')
    flat('nodata', 'データなし')
    heading('Extra', 'おまけ')
    heading('Ｍusic', '音楽鑑賞')
    heading('log_TOP', '履歴')
    heading('Config_top', '設定')
    heading('save__load__Load', 'ロード')
    heading('save__save__save', 'セーブ')
    print('ok')
