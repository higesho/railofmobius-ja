// 試験用（ROMJP_TEST のときだけ入る）: ゲームのフォルダの romjp_cmd.txt の命令を実行し、結果を romjp_out.txt に書く
//   texts [path]   表示中の Text（位置・フォント・文字）
//   alltexts       プレハブ・隠れた物を含む全部の Text の文字（重複なし）
//   fonts          読み込まれたフォント
//   buttons / click NAME / comp NAME
//   next           Utage のページ送り（IsInputTrig）
//   sel N          選択肢 N を選ぶ
//   jump LABEL     シナリオのラベルへ飛ぶ（*は付けない）
//   start LABEL    タイトルからそのラベルでゲームを始める
//   status         エンジンの状態（ラベル、選択肢、メッセージ）
//   lang           Localize の表
//   shot PATH      画面を PNG に
#if ROMJP_TEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ROMJP
{
    public static class Test
    {
        const string CMD = "romjp_cmd.txt", OUT = "romjp_out.txt";
        static readonly BindingFlags IF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly BindingFlags SF = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        static Assembly asm;

        public static void Tick()
        {
            Skipper.Tick();
            if (!File.Exists(CMD)) return;
            string[] lines;
            try { lines = File.ReadAllLines(CMD); File.Delete(CMD); } catch { return; }
            var sb = new StringBuilder();
            foreach (var line in lines)
            {
                try { Run(line.Trim(), sb); } catch (Exception e) { sb.AppendLine("ERR " + line + ": " + e); }
            }
            sb.AppendLine("#done");
            File.WriteAllText(OUT, sb.ToString(), Encoding.UTF8);
        }

        static Type T(string n)
        {
            if (asm == null)
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                    if (a.GetName().Name == "Assembly-CSharp") asm = a;
            return asm.GetType(n);
        }

        static string Path(Transform t)
        {
            var s = t.name;
            for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s;
        }

        static object P(object o, string name)
        {
            if (o == null) return null;
            for (var t = o.GetType(); t != null; t = t.BaseType)
            {
                var p = t.GetProperty(name, IF | BindingFlags.Static | BindingFlags.DeclaredOnly);
                if (p != null) return p.GetValue(o, null);
                var f = t.GetField(name, IF | BindingFlags.Static | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(o);
            }
            return null;
        }

        static object Engine() { return UnityEngine.Object.FindObjectOfType(T("Utage.AdvEngine")); }

        static void Run(string line, StringBuilder sb)
        {
            if (line.Length == 0) return;
            var a = line.Split(new[] { ' ' }, 2);
            switch (a[0])
            {
                case "texts":
                    sb.AppendLine("screen " + Screen.width + "x" + Screen.height);
                    foreach (var t in UnityEngine.Object.FindObjectsOfType<Text>())
                    {
                        if (!t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
                        var r = t.rectTransform; var c = new Vector3[4]; r.GetWorldCorners(c);
                        var cv = t.canvas; Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
                        var p0 = RectTransformUtility.WorldToScreenPoint(cam, c[1]);
                        var p1 = RectTransformUtility.WorldToScreenPoint(cam, c[3]);
                        sb.AppendLine(string.Format("{0},{1}-{2},{3}\t{4}\t{5}\t{6}\t{7}\t{8}", (int)p0.x, (int)(Screen.height - p0.y), (int)p1.x, (int)(Screen.height - p1.y),
                            a.Length > 1 ? Path(t.transform) : t.name, t.GetType().Name, t.font ? t.font.name : "-", t.fontSize, t.text.Replace("\n", "\\n")));
                    }
                    break;
                case "alltexts":
                    {
                        var seen = new HashSet<string>();
                        foreach (var t in Resources.FindObjectsOfTypeAll<Text>())
                        {
                            if (t == null || string.IsNullOrEmpty(t.text)) continue;
                            var k = t.text.Replace("\n", "\\n");
                            if (seen.Add(k)) sb.AppendLine(Path(t.transform) + "\t" + (t.font ? t.font.name : "-") + "\t" + k);
                        }
                    }
                    break;
                case "fonts":
                    foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                        sb.AppendLine("Font\t" + f.name + "\tdynamic " + f.dynamic + "\t" + string.Join(",", f.fontNames ?? new string[0]));
                    break;
                case "buttons":
                    foreach (var b in UnityEngine.Object.FindObjectsOfType<Selectable>())
                        if (b.gameObject.activeInHierarchy)
                            sb.AppendLine(b.GetType().Name + "\t" + Path(b.transform) + "\t" + (b.interactable ? "on" : "off"));
                    break;
                case "click":
                    {
                        int n = 0;
                        foreach (var t in UnityEngine.Object.FindObjectsOfType<Transform>())
                        {
                            if (!t.gameObject.activeInHierarchy) continue;
                            if (t.name != a[1] && Path(t) != a[1] && !Path(t).EndsWith("/" + a[1])) continue;
                            var go = t.gameObject;
                            var btn = go.GetComponent<Button>();
                            if (btn != null) btn.onClick.Invoke();
                            else
                            {
                                var tg = go.GetComponent<Toggle>();
                                if (tg != null) tg.isOn = !tg.isOn;
                                else
                                {
                                    var es = UnityEngine.EventSystems.EventSystem.current;
                                    var pd = new UnityEngine.EventSystems.PointerEventData(es);
                                    UnityEngine.EventSystems.ExecuteEvents.Execute(go, pd, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                                }
                            }
                            sb.AppendLine("clicked " + Path(t)); n++;
                            break;
                        }
                        if (n == 0) sb.AppendLine("not found " + a[1]);
                    }
                    break;
                case "comp":
                    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                    {
                        if (t.name != a[1] && Path(t) != a[1] && !Path(t).EndsWith("/" + a[1])) continue;
                        sb.AppendLine("== " + Path(t) + (t.gameObject.activeInHierarchy ? " (on)" : " (off)"));
                        foreach (var c in t.GetComponents<Component>())
                        {
                            if (c == null) continue;
                            sb.AppendLine("  " + c.GetType().FullName);
                            foreach (var f in c.GetType().GetFields(IF))
                                if (f.FieldType == typeof(string)) sb.AppendLine("    " + f.Name + " = " + f.GetValue(c));
                        }
                    }
                    break;
                case "next":
                    {
                        Skipper.Send(Engine());
                        sb.AppendLine("next");
                    }
                    break;
                case "sel":
                    {
                        var sm = P(Engine(), "SelectionManager");
                        sm.GetType().GetMethod("Select", new[] { typeof(int) }).Invoke(sm, new object[] { int.Parse(a[1]) });
                        sb.AppendLine("selected " + a[1]);
                    }
                    break;
                case "jump":
                    {
                        var e = Engine();
                        e.GetType().GetMethod("JumpScenario").Invoke(e, new object[] { a[1] });
                        sb.AppendLine("jump " + a[1]);
                    }
                    break;
                case "start":
                    {
                        var e = Engine();
                        e.GetType().GetMethod("StartGame", new[] { typeof(string) }).Invoke(e, new object[] { a[1] });
                        sb.AppendLine("start " + a[1]);
                    }
                    break;
                case "status":
                    {
                        var e = Engine();
                        if (e == null) { sb.AppendLine("no engine"); break; }
                        var page = P(e, "Page");
                        sb.AppendLine("label " + P(page, "ScenarioLabel") + " page " + P(page, "PageNo") + " status " + P(P(e, "UiManager"), "Status"));
                        sb.AppendLine("name " + P(page, "NameText"));
                        sb.AppendLine("text " + (P(page, "TextData") != null ? P(P(page, "TextData"), "OriginalText") : null));
                        var sm = P(e, "SelectionManager");
                        sb.AppendLine("selShowing " + P(sm, "IsShowing") + " wait " + P(sm, "IsWaitInput"));
                        var sels = P(sm, "Selections") as IList;
                        if (sels != null) foreach (var s in sels) sb.AppendLine("  sel " + P(s, "Text") + " -> " + P(s, "JumpLabel"));
                        sb.AppendLine("replaced " + Scen.Replaced + " entries " + Tr.Map.Count);
                    }
                    break;
                case "lang":
                    {
                        var lm = T("Utage.LanguageManagerBase").GetProperty("Instance", SF).GetValue(null, null);
                        sb.AppendLine("cur " + P(lm, "CurrentLanguage") + " def " + P(lm, "DefaultLanguage") + " data " + P(lm, "DataLanguage"));
                        var data = P(lm, "Data");
                        sb.AppendLine("langs " + string.Join(",", ((List<string>)P(data, "Languages")).ToArray()));
                        var tbl = P(data, "dataTbl") as IDictionary;
                        foreach (DictionaryEntry de in tbl)
                            sb.AppendLine(de.Key + "\t" + string.Join(" | ", ((List<string>)P(de.Value, "Strings")).ToArray()).Replace("\n", "\\n"));
                    }
                    break;
                case "uloc":
                    foreach (var o in Resources.FindObjectsOfTypeAll(T("Utage.UguiLocalizeBase")))
                    {
                        var c = o as Component;
                        sb.AppendLine(Path(c.transform) + "\t" + o.GetType().Name + "\t" + P(o, "key"));
                    }
                    break;
                case "shot":
                    ScreenCapture.CaptureScreenshot(a[1]);
                    sb.AppendLine("shot " + a[1]);
                    break;
                case "scenes":
                    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                        sb.AppendLine(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name);
                    break;
                case "skip":   // skip N: ページ送りを N 回（選択肢が出たら止まる）
                    {
                        int n = int.Parse(a[1]);
                        Skipper.Left = n;
                        sb.AppendLine("skip " + n);
                    }
                    break;
                case "dumpscen":   // 現在の全シナリオの Text 列（訳されていない行を探す）
                    {
                        var path = a.Length > 1 ? a[1] : "romjp_scen.txt";
                        var w = new StringBuilder();
                        foreach (var b in Resources.FindObjectsOfTypeAll(T("Utage.AdvImportBook")))
                        {
                            var list = P(b, "ImportGridList") as IList;
                            foreach (var g in list)
                            {
                                var rows = P(g, "Rows") as IList;
                                int col = Scen.ColIndex(g, "Text");
                                if (col < 0) continue;
                                foreach (var r in rows)
                                {
                                    var s = P(r, "Strings") as string[];
                                    if (s != null && col < s.Length && s[col].Length > 0) w.AppendLine(P(g, "Name") + "\t" + P(r, "RowIndex") + "\t" + s[0] + "\t" + (s.Length > 1 ? s[1] : "") + "\t" + s[col].Replace("\n", "\\n"));
                                }
                            }
                        }
                        File.WriteAllText(path, w.ToString(), Encoding.UTF8);
                        sb.AppendLine("wrote " + path);
                    }
                    break;
                default:
                    sb.AppendLine("unknown " + a[0]);
                    break;
            }
        }
    }

    // 試験用の自動ページ送り
    public static class Skipper
    {
        public static int Left;
        public static float Interval = 0.12f;
        static float next;
        public static void Tick()
        {
            if (Left <= 0 || Time.unscaledTime < next) return;
            next = Time.unscaledTime + Interval;
            var e = UnityEngine.Object.FindObjectOfType(System.Type.GetType("Utage.AdvEngine, Assembly-CSharp"));
            if (e == null) return;
            var sm = e.GetType().GetProperty("SelectionManager").GetValue(e, null);
            if ((bool)sm.GetType().GetProperty("IsShowing").GetValue(sm, null)) { Left = 0; return; }
            { var vp = UnityEngine.Object.FindObjectOfType<UnityEngine.Video.VideoPlayer>(); if (vp != null && vp.isPlaying) return; }   // ムービーは止めない
            Send(e);
            Left--;
        }

        public static void Send(object e)
        {
            var page = e.GetType().GetProperty("Page").GetValue(e, null);
            page.GetType().GetMethod("InputSendMessage").Invoke(page, null);
            var ui = e.GetType().GetProperty("UiManager").GetValue(e, null);
            ui.GetType().GetProperty("IsInputTrig").SetValue(ui, true, null);
        }
    }
}
#endif
