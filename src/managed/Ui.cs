// uGUI の文字: 固定の英語を訳に替え、フォントをゲームに入っている日本語フォント（ほのか丸ゴシック）に替える
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ROMJP
{
    public static class Ui
    {
        public const string JaFontName = "font_1_honokamarugo_1.1";
        public static Font JaFont;
        static readonly HashSet<int> fontDone = new HashSet<int>();
        static int lastAll;

        static Font FindFont()
        {
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                if (f.name == JaFontName) return f;
            return null;
        }

        public static bool SkipFont(Font f)
        {
            return f == null || f == JaFont || f.name == "arial" || f.name == "Arial";
        }

        public static void Tick()
        {
            if (JaFont == null)
            {
                if (Loader.Frame % 30 != 2) return;
                JaFont = FindFont();
                if (JaFont == null) return;
                Loader.Log("ja font " + JaFont.name);
            }
            // プレハブを含む全部の Text のフォント（新しく読み込まれた物のため、ときどき）
            if (Loader.Frame - lastAll >= 30)
            {
                lastAll = Loader.Frame;
                foreach (var t in Resources.FindObjectsOfTypeAll<Text>()) Fix(t);
            }
            if (Loader.Frame % 3 == 0)
                foreach (var t in UnityEngine.Object.FindObjectsOfType<Text>()) Fix(t);
        }

        public static void Late() { }

        public static void Fix(Text t)
        {
            if (t == null) return;
            var s = t.text;
            string ja;
            if (!string.IsNullOrEmpty(s) && !Tr.JaSet.Contains(s) && Tr.TryGet(s, out ja)) { t.text = ja; }
            int id = t.GetInstanceID();
            if (t.font != JaFont && !SkipFont(t.font))
            {
                t.font = JaFont;
                fontDone.Add(id);
            }
            else if (t.font != JaFont && t.font != null && Tr.HasJa(t.text))
            {
                t.font = JaFont;   // Arial の物に日本語が入ったとき
            }
        }

        // Utage の UguiLocalize を表から読み直させる
        public static void RefreshLocalize()
        {
            Type tl = null;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                if (a.GetName().Name == "Assembly-CSharp") tl = a.GetType("Utage.UguiLocalizeBase");
            if (tl == null) return;
            var m = tl.GetMethod("OnLocalize");
            int n = 0;
            foreach (var o in Resources.FindObjectsOfTypeAll(tl))
            {
                var c = o as Component;
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                try { m.Invoke(o, null); n++; } catch { }
            }
            Loader.Log("relocalize " + n);
        }
    }
}
