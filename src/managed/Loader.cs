// Rail of Mobius 日本語化: Utage のシナリオ表（Text 列）と Localize の表をメモリ上で日本語に差し替え、
// 日本語の入った uGUI の文字はゲームに入っている「ほのか丸ゴシック」で描く。
// 訳文はゲームのフォルダの RailOfMobius_JP\*.txt（UTF-8、英語<TAB>訳）。フォルダか version.dll を消せば英語に戻る。
// ゲームのクラスはすべて名前で探す（版が変わっても位置に依存しない）。
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ROMJP
{
    public static class Loader
    {
        public static string Dir;
        public static int Frame;

        public static void Log(string s)
        {
#if ROMJP_TEST
            try { File.AppendAllText(Path.Combine(Dir ?? ".", "romjp_cs.txt"), "[" + Frame + "] " + s + "\n"); } catch { }
#endif
        }

        public static void Init()
        {
            Dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "RailOfMobius_JP");
            if (!Directory.Exists(Dir)) return;
            Log("init " + Dir);
            try { Tr.Load(); } catch (Exception e) { Log("load: " + e); }
            try { Img.Load(); } catch (Exception e) { Log("img load: " + e); }
            try { Movie.Load(); } catch (Exception e) { Log("movie load: " + e); }
            var go = new GameObject("ROMJP");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<Runner>();
#if ROMJP_TEST
            Application.runInBackground = true;
#endif
        }
    }

    public class Runner : MonoBehaviour
    {
        void Update()
        {
            Loader.Frame++;
            try { Scen.Tick(); } catch (Exception e) { Loader.Log("Scen.Tick: " + e); }
            try { Ui.Tick(); } catch (Exception e) { Loader.Log("Ui.Tick: " + e); }
            try { Img.Tick(); } catch (Exception e) { Loader.Log("Img.Tick: " + e); }
            try { Movie.Tick(); } catch (Exception e) { Loader.Log("Movie.Tick: " + e); }
#if ROMJP_TEST
            try { Test.Tick(); } catch (Exception e) { Loader.Log("Test.Tick: " + e); }
#endif
        }

        void LateUpdate()
        {
            try { Ui.Late(); } catch (Exception e) { Loader.Log("Ui.Late: " + e); }
        }
    }

    // 訳の表: 英語（原文そのまま）→ 日本語
    public static class Tr
    {
        public static Dictionary<string, string> Map = new Dictionary<string, string>();
        public static HashSet<string> JaSet = new HashSet<string>();

        public static string Unesc(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char d = s[++i];
                    if (d == 'n') sb.Append('\n');
                    else if (d == 't') sb.Append('\t');
                    else if (d == 'r') sb.Append('\r');
                    else if (d == '\\') sb.Append('\\');
                    else { sb.Append('\\'); sb.Append(d); }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static void Load()
        {
            var files = new List<string>(Directory.GetFiles(Loader.Dir, "*.txt"));
            files.Sort(StringComparer.OrdinalIgnoreCase);
            string user = null;
            foreach (var f in files)
            {
                var n = Path.GetFileName(f).ToLowerInvariant();
                if (n.StartsWith("romjp_") || n.StartsWith("readme") || n.StartsWith("miss")) continue;
                if (n == "user.txt") { user = f; continue; }
                LoadFile(f);
            }
            if (user != null) LoadFile(user);
            Loader.Log("entries " + Map.Count);
        }

        static void LoadFile(string f)
        {
            foreach (var line in File.ReadAllLines(f, Encoding.UTF8))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                int t = line.IndexOf('\t');
                if (t <= 0) continue;
                var en = Unesc(line.Substring(0, t));
                var ja = Unesc(line.Substring(t + 1));
                if (ja.Length == 0) continue;
                Map[en] = ja;
                JaSet.Add(ja);
            }
        }

        public static bool TryGet(string en, out string ja)
        {
            ja = null;
            if (string.IsNullOrEmpty(en)) return false;
            if (Map.TryGetValue(en, out ja)) return true;
            // 前後の空白・改行だけ違うもの
            var t = en.Trim();
            if (t.Length != en.Length && Map.TryGetValue(t, out ja))
            {
                int a = en.IndexOf(t, StringComparison.Ordinal);
                ja = en.Substring(0, a) + ja + en.Substring(a + t.Length);
                return true;
            }
            return false;
        }

        public static bool HasJa(string s)
        {
            if (s == null) return false;
            foreach (char c in s) if (c >= 0x3040 && c <= 0x30ff) return true;
            return false;
        }
    }

    // シナリオ表: AdvImportBook の各シートの Text 列と、エンジンが持つコマンドの行
    public static class Scen
    {
        static readonly BindingFlags IF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static Type tBook, tEngine, tLangMgr;
        static readonly HashSet<int> doneBooks = new HashSet<int>();
        static readonly HashSet<object> doneRows = new HashSet<object>();
        static int lastScenCount = -1, langCount = -1;
        public static int Replaced;

        static Type T(string n)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name != "Assembly-CSharp") continue;
                return a.GetType(n);
            }
            return null;
        }

        public static void Tick()
        {
            if (tBook == null) { tBook = T("Utage.AdvImportBook"); tEngine = T("Utage.AdvEngine"); tLangMgr = T("Utage.LanguageManagerBase"); }
            if (tBook == null) return;
            if (Loader.Frame % 15 != 1) return;
            foreach (var b in Resources.FindObjectsOfTypeAll(tBook))
            {
                if (doneBooks.Contains(b.GetInstanceID())) continue;
                doneBooks.Add(b.GetInstanceID());
                var list = tBook.GetProperty("ImportGridList").GetValue(b, null) as IList;
                int n = 0;
                foreach (var g in list) n += PatchGrid(g);
                Loader.Log("book " + b.name + " sheets " + list.Count + " replaced " + n);
            }
            PatchEngine();
            PatchLang();
        }

        static int PatchGrid(object grid)
        {
            var gt = grid.GetType();
            var rows = gt.GetProperty("Rows").GetValue(grid, null) as IList;
            int col = ColIndex(grid, "Text");
            if (col < 0) return 0;
            int arg = ColIndex(grid, "Arg1");
            int n = 0;
            foreach (var r in rows) { n += PatchRow(r, col); PatchArg(r, arg); }
            return n;
        }

        public static int ColIndex(object grid, string name)
        {
            var gt = grid.GetType();
            var m = gt.GetMethod("TryGetColumnIndex");
            var args = new object[] { name, 0 };
            try { if (m != null && (bool)m.Invoke(grid, args)) return (int)args[1]; } catch { }
            // 見出しがまだ解析されていないとき: 見出し行から探す
            var rows = gt.GetProperty("Rows").GetValue(grid, null) as IList;
            int hr = (int)gt.GetProperty("HeaderRow").GetValue(grid, null);
            if (rows == null || rows.Count <= hr) return -1;
            var hs = Strings(rows[hr]);
            return hs == null ? -1 : Array.IndexOf(hs, name);
        }

        static string[] Strings(object row)
        {
            return row.GetType().GetProperty("Strings").GetValue(row, null) as string[];
        }

        static int PatchRow(object row, int col)
        {
            if (row == null || doneRows.Contains(row)) return 0;
            var s = Strings(row);
            if (s == null || col >= s.Length) return 0;
            string ja;
            if (Tr.TryGet(s[col], out ja)) { s[col] = ja; doneRows.Add(row); Replaced++; return 1; }
            return 0;
        }

        // Arg1 の値（Param の表示名など）: 表のキーは「@」＋元の値
        static readonly HashSet<object> doneArgs = new HashSet<object>();
        static void PatchArg(object row, int col)
        {
            if (col < 0 || row == null || doneArgs.Contains(row)) return;
            var s = Strings(row);
            if (s == null || col >= s.Length || string.IsNullOrEmpty(s[col])) return;
            string ja;
            if (Tr.Map.TryGetValue("@" + s[col], out ja)) { s[col] = ja; doneArgs.Add(row); }
        }

        // エンジンが解析済みのコマンド（マクロで作られた行を含む）
        static void PatchEngine()
        {
            var eng = UnityEngine.Object.FindObjectOfType(tEngine);
            if (eng == null) return;
            var dm = tEngine.GetProperty("DataManager").GetValue(eng, null);
            if (dm == null) return;
            var tbl = dm.GetType().GetProperty("ScenarioDataTbl").GetValue(dm, null) as IDictionary;
            if (tbl == null || tbl.Count == lastScenCount) return;
            lastScenCount = tbl.Count;
            int n = 0;
            foreach (var sd in tbl.Values)
            {
                var labels = sd.GetType().GetProperty("ScenarioLabels").GetValue(sd, null) as IDictionary;
                if (labels == null) continue;
                foreach (var ld in labels.Values)
                {
                    var pages = ld.GetType().GetProperty("PageDataList").GetValue(ld, null) as IList;
                    if (pages == null) continue;
                    foreach (var pd in pages)
                    {
                        var cmds = pd.GetType().GetProperty("CommandList").GetValue(pd, null) as IList;
                        if (cmds == null) continue;
                        foreach (var c in cmds)
                        {
                            var row = c.GetType().GetProperty("RowData", IF).GetValue(c, null);
                            if (row == null) continue;
                            var grid = row.GetType().GetProperty("Grid").GetValue(row, null);
                            if (grid == null) continue;
                            int col = ColIndex(grid, "Text");
                            if (col >= 0) n += PatchRow(row, col);
                            PatchArg(row, ColIndex(grid, "Arg1"));
                        }
                    }
                }
            }
            Loader.Log("engine scenarios " + tbl.Count + " replaced " + n);
        }

        // Localize の表（名前、システムの文言）
        static void PatchLang()
        {
            var inst = tLangMgr.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public).GetValue(null, null);
            if (inst == null) return;
            var data = tLangMgr.GetProperty("Data", IF).GetValue(inst, null);
            if (data == null) return;
            var tbl = data.GetType().GetField("dataTbl", IF).GetValue(data) as IDictionary;
            if (tbl == null || tbl.Count == langCount) return;
            langCount = tbl.Count;
            int n = 0;
            foreach (DictionaryEntry e in tbl)
            {
                var ls = e.Value;
                var list = ls.GetType().GetProperty("Strings").GetValue(ls, null) as List<string>;
                if (list == null) continue;
                for (int i = 0; i < list.Count; i++)
                {
                    string ja;
                    if (Tr.TryGet(list[i], out ja)) { list[i] = ja; n++; }
                }
            }
            Loader.Log("language keys " + tbl.Count + " replaced " + n);
            Ui.RefreshLocalize();
        }
    }
}
