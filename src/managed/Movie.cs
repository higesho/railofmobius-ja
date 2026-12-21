// ムービーの字幕: OP に焼き込まれた英語の台詞に日本語字幕を重ねる。
// 字幕は RailOfMobius_JP\movie.txt（クリップ名<TAB>開始秒<TAB>終了秒<TAB>訳、\n で改行）。
// 再生中の VideoPlayer を探し、clip.name と再生位置（time）で出す字幕を決める。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ROMJP
{
    public static class Movie
    {
        class Line { public double s, e; public string t; }
        static readonly Dictionary<string, List<Line>> subs = new Dictionary<string, List<Line>>();
        static VideoPlayer cur;
        static GameObject root;
        static Text text;
        static Image band;
        static string shown;

        public static void Load()
        {
            string p = Path.Combine(Loader.Dir, "movie.txt");
            if (!File.Exists(p)) return;
            foreach (var raw in File.ReadAllLines(p, Encoding.UTF8))
            {
                if (raw.Length == 0 || raw[0] == '#') continue;
                var a = raw.Split('\t');
                if (a.Length < 4) continue;
                double s, e;
                if (!double.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out s)) continue;
                if (!double.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out e)) continue;
                List<Line> l;
                if (!subs.TryGetValue(a[0], out l)) subs[a[0]] = l = new List<Line>();
                l.Add(new Line { s = s, e = e, t = a[3].Replace("\\n", "\n") });
            }
            Loader.Log("movie subs " + subs.Count);
        }

        static void Make()
        {
            root = new GameObject("ROMJP_Sub");
            UnityEngine.Object.DontDestroyOnLoad(root);
            var cv = root.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 32000;
            var sc = root.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 1f;

            var bg = new GameObject("band");
            bg.transform.SetParent(root.transform, false);
            band = bg.AddComponent<Image>();
            band.color = new Color(0, 0, 0, 0.6f);
            band.raycastTarget = false;
            var br = band.rectTransform;
            br.anchorMin = new Vector2(0, 1); br.anchorMax = new Vector2(1, 1);   // 上端（焼き込みの英文は下や中央にあるので重ねない）
            br.pivot = new Vector2(0.5f, 1);
            br.anchoredPosition = Vector2.zero;
            br.sizeDelta = new Vector2(0, 120);

            var tg = new GameObject("text");
            tg.transform.SetParent(bg.transform, false);
            text = tg.AddComponent<Text>();
            text.font = Ui.JaFont;
            text.fontSize = 44;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var ol = tg.AddComponent<Outline>();
            ol.effectColor = new Color(0, 0, 0, 0.9f);
            ol.effectDistance = new Vector2(2, -2);
            var tr = text.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
            root.SetActive(false);
        }

        static void Show(string t)
        {
            if (t == shown) return;
            shown = t;
            if (t == null) { if (root != null) root.SetActive(false); return; }
            if (root == null) Make();
            if (text.font == null) text.font = Ui.JaFont;
            text.text = t;
            root.SetActive(true);
        }

        public static void Tick()
        {
            if (subs.Count == 0 || Ui.JaFont == null) return;
            if (cur == null)
            {
                Show(null);
                if (Loader.Frame % 10 != 0) return;
                foreach (var vp in UnityEngine.Object.FindObjectsOfType<VideoPlayer>())
                    if (vp.clip != null && subs.ContainsKey(vp.clip.name)) { cur = vp; Loader.Log("movie " + vp.clip.name); break; }
                if (cur == null) return;
            }
            if (cur.clip == null || !cur.isActiveAndEnabled) { cur = null; Show(null); return; }
            List<Line> l;
            if (!subs.TryGetValue(cur.clip.name, out l)) { cur = null; Show(null); return; }
            double t = cur.time;
            string hit = null;
            if (cur.isPlaying || cur.time > 0)
                foreach (var x in l) if (t >= x.s && t < x.e) { hit = x.t; break; }
            Show(hit);
        }
    }
}
