# 試験用の操作（前面の窓ではなく、タイトル ROMJP_TEST の窓だけを相手にする）
#   python tools/win.py start          試験版 DLL を入れて RailOfMobius.exe を窓で起動（画面の外に置く）
#   python tools/win.py shot NAME      窓の中身を capture/NAME.png に保存
#   python tools/win.py cmd 'LINE' ..  romjp_cmd.txt に命令を書き、romjp_out.txt を待って表示
#   python tools/win.py stop           ゲームを終わらせ、DLL と steam_appid.txt を外す
#   python tools/win.py clean          試験で増えた設定（レジストリ）とセーブを消す（初回起動前の状態に戻す）
import sys, os, time, struct, subprocess, shutil, ctypes, ctypes.wintypes as W
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
GAME = os.path.abspath(os.path.join(ROOT, '..'))
TITLE = 'ROMJP_TEST'
EXE = 'RailOfMobius.exe'
u = ctypes.windll.user32; g = ctypes.windll.gdi32
u.SetProcessDPIAware()
sys.stdout.reconfigure(encoding='utf-8')


def hwnd(must=True):
    h = u.FindWindowW(None, TITLE)
    if not h and must: raise SystemExit('窓 %s が見つからない' % TITLE)
    return h


def offscreen(h):
    r = W.RECT(); u.GetWindowRect(h, ctypes.byref(r))
    if r.left > -2000:
        # SWP_NOSIZE|SWP_NOZORDER|SWP_NOACTIVATE
        u.SetWindowPos(h, 0, -4000, 100, 0, 0, 0x1 | 0x4 | 0x10)


def shot(name):
    from PIL import Image
    h = hwnd()
    r = W.RECT(); u.GetClientRect(h, ctypes.byref(r))
    w, hh = r.right, r.bottom
    hdc = u.GetDC(h); mdc = g.CreateCompatibleDC(hdc); bmp = g.CreateCompatibleBitmap(hdc, w, hh)
    g.SelectObject(mdc, bmp)
    u.PrintWindow(h, mdc, 3)
    buf = ctypes.create_string_buffer(w * hh * 4)
    bi = struct.pack('<IiiHHIIiiII', 40, w, -hh, 1, 32, 0, 0, 0, 0, 0, 0)
    g.GetDIBits(mdc, bmp, 0, hh, buf, ctypes.create_string_buffer(bi, len(bi)), 0)
    g.DeleteObject(bmp); g.DeleteDC(mdc); u.ReleaseDC(h, hdc)
    im = Image.frombuffer('RGB', (w, hh), buf, 'raw', 'BGRX', 0, 1)
    os.makedirs(os.path.join(ROOT, 'capture'), exist_ok=True)
    out = os.path.join(ROOT, 'capture', name + '.png')
    im.save(out); print(out, im.size)


def cmd(lines, timeout=60):
    out = os.path.join(GAME, 'romjp_out.txt')
    if os.path.exists(out): os.remove(out)
    open(os.path.join(GAME, 'romjp_cmd.txt'), 'w', encoding='utf-8').write('\n'.join(lines) + '\n')
    for i in range(timeout * 10):
        time.sleep(0.1)
        if os.path.exists(out):
            s = open(out, encoding='utf-8').read()
            if '#done' in s:
                return s
    return '(no answer)'


ARGS = ['-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720']


def game_pid():
    r = subprocess.run('tasklist /fi "imagename eq %s" /fo csv /nh' % EXE, shell=True, capture_output=True, text=True)
    for l in r.stdout.splitlines():
        if EXE.split('.')[0] in l: return int(l.split(',')[1].strip('"'))
    return 0


def start():
    shutil.copy(os.path.join(ROOT, 'build', 'test', 'version.dll'), os.path.join(GAME, 'version.dll'))
    open(os.path.join(GAME, 'steam_appid.txt'), 'w').write('1479500')
    for f in ('romjp_log.txt', 'RailOfMobius_JP/romjp_cs.txt', 'romjp_out.txt', 'romjp_cmd.txt'):
        p = os.path.join(GAME, f)
        if os.path.exists(p): os.remove(p)
    os.makedirs(os.path.join(ROOT, 'capture'), exist_ok=True)
    si = subprocess.STARTUPINFO(); si.dwFlags = 1; si.wShowWindow = 4   # SW_SHOWNOACTIVATE
    subprocess.Popen([os.path.join(GAME, EXE)] + ARGS + sys.argv[2:], cwd=GAME, startupinfo=si,
                     stdout=open(os.path.join(ROOT, 'capture', 'player.log'), 'w'), stderr=subprocess.STDOUT)
    for i in range(120):
        time.sleep(0.5)
        h = hwnd(False)
        if h:
            offscreen(h); print('started'); return
    print('窓が出ない')


def stop():
    for i in range(30):
        subprocess.run('taskkill /f /im %s' % EXE, shell=True, capture_output=True)
        time.sleep(1)
        if not game_pid(): break
    time.sleep(1)
    for f in ('version.dll', 'steam_appid.txt', 'romjp_cmd.txt', 'romjp_out.txt'):
        p = os.path.join(GAME, f)
        for i in range(10):
            try:
                if os.path.exists(p): os.remove(p)
                break
            except PermissionError: time.sleep(0.5)
    print('stopped')


def clean():
    # 試験で増えた設定（レジストリ）とセーブ（LocalLow）を消す。初回起動前は両方なかった
    subprocess.run(r'reg delete "HKCU\Software\PHOSEPO.INC" /f', shell=True, capture_output=True)
    ll = os.path.join(os.environ['USERPROFILE'], 'AppData', 'LocalLow', 'PHOSEPO.INC')
    if os.path.isdir(ll): shutil.rmtree(ll)
    print('cleaned')


if __name__ == '__main__':
    c = sys.argv[1]
    if c == 'start': start()
    elif c == 'stop': stop()
    elif c == 'shot':
        offscreen(hwnd())
        p = os.path.join(ROOT, 'capture', sys.argv[2] + '.png')
        if os.path.exists(p): os.remove(p)
        print(cmd(['shot ' + p]).strip())
        for i in range(50):
            time.sleep(0.2)
            if os.path.exists(p): time.sleep(0.5); print(p); break
    elif c == 'cmd': print(cmd(sys.argv[2:]))
    elif c == 'clean': clean()
    elif c == 'off': offscreen(hwnd())


VK = {'esc': 0x1b, 'enter': 0x0d, 'space': 0x20, 'tab': 0x09, 'back': 0x08, 'up': 0x26, 'down': 0x28,
      'left': 0x25, 'right': 0x27}


def key(k):
    h = hwnd()
    vk = VK.get(k) or ord(k.upper())
    sc = u.MapVirtualKeyW(vk, 0)
    u.PostMessageW(h, 0x100, vk, 1 | (sc << 16)); time.sleep(0.08)
    u.PostMessageW(h, 0x101, vk, 1 | (sc << 16) | 0xc0000000); time.sleep(0.3)


if __name__ == '__main__' and sys.argv[1] == 'key':
    for k in sys.argv[2:]: key(k)
