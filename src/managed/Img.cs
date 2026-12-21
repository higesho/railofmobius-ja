// 文字入りの UI 画像の差し替え。
// RailOfMobius_JP\img\<テクスチャ名>_<幅>x<高さ>.png は「重ね画像」: A=0 は元の画素のまま、A=1 は透明、A>=2 はその画素に置き換え。
// 元の画素は実行時に GPU から読み戻して合成するので、配布物に元の絵は入らない。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace ROMJP
{
    public static class Img
    {
        static readonly Dictionary<string, string> files = new Dictionary<string, string>();
        static readonly Dictionary<Sprite, Sprite> made = new Dictionary<Sprite, Sprite>();
        static readonly HashSet<Sprite> ours = new HashSet<Sprite>();
        static readonly HashSet<Sprite> skip = new HashSet<Sprite>();

        public static void Load()
        {
            var d = Path.Combine(Loader.Dir, "img");
            if (!Directory.Exists(d)) return;
            foreach (var f in Directory.GetFiles(d, "*.png"))
                files[Path.GetFileNameWithoutExtension(f)] = f;
            Loader.Log("images " + files.Count);
        }

        static string Key(Texture t) { return t.name + "_" + t.width + "x" + t.height; }

        public static Sprite Get(Sprite s)
        {
            if (s == null || ours.Contains(s) || skip.Contains(s)) return null;
            Sprite r;
            if (made.TryGetValue(s, out r)) return r;
            var tex = s.texture;
            string path;
            if (tex == null || !files.TryGetValue(Key(tex), out path)) { skip.Add(s); return null; }
            r = Make(s, path);
            made[s] = r;
            if (r != null) ours.Add(r); else skip.Add(s);
            return r;
        }

        static readonly Dictionary<Texture, Texture2D> madeTex = new Dictionary<Texture, Texture2D>();
        static readonly HashSet<Texture> oursTex = new HashSet<Texture>();
        static readonly HashSet<Texture> skipTex = new HashSet<Texture>();

        public static Texture2D GetTex(Texture t)
        {
            if (t == null || oursTex.Contains(t) || skipTex.Contains(t)) return null;
            Texture2D r;
            if (madeTex.TryGetValue(t, out r)) return r;
            string path;
            if (!files.TryGetValue(Key(t), out path)) { skipTex.Add(t); return null; }
            r = MakeTex(t, path);
            madeTex[t] = r;
            if (r != null) oursTex.Add(r); else skipTex.Add(t);
            return r;
        }

        static Sprite Make(Sprite s, string path)
        {
            var t = GetTex(s.texture);
            if (t == null) return null;
            var rect = s.rect;
            var pivot = new Vector2(s.pivot.x / rect.width, s.pivot.y / rect.height);
            var ns = Sprite.Create(t, rect, pivot, s.pixelsPerUnit, 0, SpriteMeshType.FullRect, s.border);
            ns.name = s.name;
            return ns;
        }

        static Texture2D MakeTex(Texture src, string path)
        {
            int w = src.width, h = src.height;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var ov = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ov.LoadImage(File.ReadAllBytes(path)) || ov.width != w || ov.height != h)
            {
                Loader.Log("image size mismatch " + path);
                return null;
            }
            var a = t.GetPixels32();
            var b = ov.GetPixels32();
            for (int i = 0; i < a.Length; i++)
            {
                var o = b[i];
                if (o.a == 0) continue;
                a[i] = o.a == 1 ? new Color32(0, 0, 0, 0) : o;
            }
            t.SetPixels32(a);
            t.wrapMode = src.wrapMode;
            t.filterMode = src.filterMode;
            t.Apply(false, true);
            t.name = src.name + "_jp";
            UnityEngine.Object.Destroy(ov);
            Loader.Log("image " + Key(src) + " replaced");
            return t;
        }

        public static void Tick()
        {
            if (files.Count == 0 || Loader.Frame % 3 != 1) return;
            foreach (var im in UnityEngine.Object.FindObjectsOfType<Image>())
            {
                var r = Get(im.sprite);
                if (r != null) im.sprite = r;
                var sel = im.GetComponent<Selectable>();
                if (sel != null && sel.transition == Selectable.Transition.SpriteSwap)
                {
                    var st = sel.spriteState;
                    bool ch = false;
                    var x = Get(st.highlightedSprite); if (x != null) { st.highlightedSprite = x; ch = true; }
                    x = Get(st.pressedSprite); if (x != null) { st.pressedSprite = x; ch = true; }
                    x = Get(st.disabledSprite); if (x != null) { st.disabledSprite = x; ch = true; }
                    if (ch) sel.spriteState = st;
                }
            }
            foreach (var ri in UnityEngine.Object.FindObjectsOfType<RawImage>())
            {
                var r = GetTex(ri.texture);
                if (r != null) ri.texture = r;
            }
            foreach (var sr in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>())
            {
                var r = Get(sr.sprite);
                if (r != null) sr.sprite = r;
            }
        }
    }
}
