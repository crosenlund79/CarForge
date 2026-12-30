using System;
using System.Collections;
using System.IO;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    /// <summary>
    /// Developer self-check. "-cfgame folder" plays through a company using the same commands as the buttons, saves
    /// screenshots of every page and writes game_report.txt, then quits. Uses its own save folder.
    /// </summary>
    public class GamePilot : MonoBehaviour
    {
        public GameApp App; static string Arg { get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-cfgame"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; } }
        public static bool Requested => Arg != null; static GamePilot one;
        public static void Attach(GameApp app) { if (one == null) { one = new GameObject("GamePilot").AddComponent<GamePilot>(); DontDestroyOnLoad(one.gameObject); } one.App = app; }
        string dir; string step = ""; int errors, failed; void Note(string line) => File.AppendAllText(Path.Combine(dir, "game_report.txt"), line + "\n"); CompanySim Sim => App.Sim; CompanyState S => App.Sim.S;

        void Check(string what, bool ok) { Note((ok ? "ok      " : "FAILED  ") + what); if (!ok) failed++; }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
        IEnumerator Shot(string name) { yield return Wait(12); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png")); yield return Wait(3); }
        void Days(int n) { int d = S.day + n; while (S.day < d && !S.bankrupt) Sim.Line.Tick(); }
        IEnumerator Page_(Page p, string name) { App.Go(p); yield return Shot(name); }

        IEnumerator Start()
        {
            dir = Arg; Directory.CreateDirectory(dir); App.SaveFolder = Path.Combine(dir, "saves");
            Application.logMessageReceived += (m, s, t) => { if (t != LogType.Log) { errors++; Note($"{t} after {step}: {m}\n{s}"); } };
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 120; yield return Wait(20); yield return Shot("01_menu");
            App.StartNew("Hartwell Motor Co.", "Alex Hartwell", 11); yield return Shot("02_company_start"); yield return Page_(Page.Factory, "03_garage_live"); App.Floor.SetPlanning(true); yield return Shot("04_garage_planning"); App.Floor.SetPlanning(false);
            yield return Page_(Page.Design, "05_design"); var cat = App.Content.Catalog;
            for (int i = 1; i < cat.Data.presets.Length; i++) { App.Design.Use(cat.FromPreset(cat.Data.presets[i]), null, cat.Data.presets[i].name); yield return Shot("06_car_" + i); }

            double start = Sim.Equity; Check("release", Sim.Release(cat.FromPreset(cat.Data.presets[0]), new[] { 1, 1, 1 }, 1, 600, out var car) == null); Days(9); Check("ready for production", car.status == ModelStatus.Ready);
            Check("buy parts", Sim.BuySets(car, 2) == null); yield return Page_(Page.Supplies, "07_supplies"); App.Go(Page.Factory);
            foreach (float p in new[] { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f }) { int guard = 0; var bay = Sim.Line.Stations[0]; while ((bay.Unit == null || bay.Progress < p) && guard++ < 6000) Sim.Line.Tick(); yield return Shot($"08_craft_{p * 100:00}"); }
            int g2 = 0; while (S.totalBuilt == 0 && g2++ < 20000) Sim.Line.Tick(); yield return Wait(90); Check("newspaper shows the first car", App.Paper.Open); yield return Shot("09_newspaper"); App.Paper.Close();
            car.keepParts = 1; g2 = 0; while (S.totalSold == 0 && g2++ < 40000) Sim.Line.Tick(); Note($"first sale on day {S.day}"); yield return Page_(Page.People, "10_people_first"); Sim.Hire(S.applicants[0]); Sim.Assign(Sim.Founder, null);
            g2 = 0; while (S.cash < 2300 && g2++ < 14) { Days(30); App.Paper.Clear(); } Check($"workshop bought in month {Sim.Month}", Sim.Expand() == null); App.Floor.Fit(); g2 = 0; while (S.cash < 2500 && g2++ < 20) { Days(30); App.Paper.Clear(); }
            Line3(); car.keepParts = 3; car.stockLimit = 8; while (S.workers.Count < 5 && S.applicants.Count > 0) Sim.Hire(S.applicants[0]); Days(50); App.Paper.Clear(); App.Paused = true;
            yield return Page_(Page.Factory, "11_workshop_live"); App.Floor.SetPlanning(true); yield return Shot("12_workshop_planning"); App.Floor.Select(Sim.Line.Stations[2]); yield return Shot("13_planning_detail");

            // presentation must not touch the simulation, and a loaded company must continue identically
            string before = State(); App.Floor.SetPlanning(false); yield return Wait(5); App.Floor.SetPlanning(true); foreach (Page p in Enum.GetValues(typeof(Page))) if (p != Page.Menu) { App.Go(p); yield return Wait(3); } Check("views do not change the company", before == State());
            App.Floor.SetPlanning(false); Check("save", App.Write("check")); string file = Path.Combine(App.SaveFolder, "check.json"); Days(100); string a = State(); Check("load", App.LoadFile(file)); Days(100); string b = State(); Check("loaded company continues identically", a == b); if (a != b) { File.WriteAllText(Path.Combine(dir, "a.json"), a); File.WriteAllText(Path.Combine(dir, "b.json"), b); } App.Paper.Clear(); car = Sim.Own[0];
            double profit = 0; foreach (var m in S.books) profit += m.Profit; Check($"worth equals starting worth plus all profits (difference {Sim.CurrentBook().Equity - start - profit:0.00})", Math.Abs(Sim.Equity - start - profit) < 1);
            Check($"cars built {S.totalBuilt} = sold {S.totalSold} + unsold {S.yard.Count}", S.totalBuilt == S.totalSold + S.yard.Count);

            Sim.Release(cat.FromPreset(cat.Data.presets[3]), new[] { 1, 1, 1 }, 1, 2000, out _); Days(20); App.Paper.Clear(); yield return Page_(Page.Company, "14_company"); yield return Page_(Page.Supplies, "15_supplies"); yield return Page_(Page.People, "16_people"); yield return Page_(Page.Market, "17_market"); yield return Page_(Page.Finance, "18_finance"); yield return Page_(Page.News, "19_news");
            yield return Page_(Page.Factory, "20_factory"); App.Paused = false; App.Speed = 8; Application.targetFrameRate = -1; float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; while (Time.realtimeSinceStartup - t0 < 5) { App.Paper.Clear(); yield return null; } Note($"Live factory at 8x, no vsync: {(Time.frameCount - f0) / 5f:0} fps, {App.Content.Cache.Count} sprites cached");
            yield return Clicks(); profit = 0; foreach (var m in S.books) profit += m.Profit; Check($"accounts still balance after pressing every button (difference {Sim.CurrentBook().Equity - start - profit:0.00})", Math.Abs(Sim.Equity - start - profit) < 1); Check("stock still balances", S.totalBuilt == S.totalSold + S.yard.Count);
            LabApp.Leave = null; var game = App; App.OpenLab(); yield return Wait(40); var lab = FindAnyObjectByType<LabApp>(); Check("the lab opens from the menu", lab != null && LabApp.Leave != null); yield return Shot("21_lab"); LabApp.Leave(); yield return Wait(40); Check("the lab returns to the menu", App != null && App != game && App.Current == Page.Menu); yield return Shot("22_menu_again");
            Note($"Warnings and errors: {errors}, failed checks: {failed}"); Application.Quit(errors + failed > 0 ? 1 : 0);
        }

        /// <summary>The company without what only records what was looked at. Money is compared to 12 digits, as text files round the 16th.</summary>
        string State() { Sim.CurrentBook(); foreach (var n in S.news) n.read = true; return System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(Sim.Save()), @"-?\d+\.\d{8,}", m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture).ToString("G12", System.Globalization.CultureInfo.InvariantCulture)); }

        /// <summary>Presses every button of every page, a few rounds, with time passing in between.</summary>
        IEnumerator Clicks()
        {
            App.Paused = true; int pressed = 0; Note("pressing buttons"); S.cash += 20000; Sim.Book.cashLoan += 20000; S.loan += 20000; // a loan, so that everything is affordable and the books stay honest
            for (int round = 0; round < 3; round++)
                foreach (Page p in Enum.GetValues(typeof(Page)))
                {
                    if (p == Page.Menu) continue; App.Go(p); if (p == Page.Factory) App.Floor.SetPlanning(true); yield return Wait(3);
                    foreach (var b in App.UiRoot.GetComponentsInChildren<UnityEngine.UI.Button>())
                    {
                        if (b == null || !b.isActiveAndEnabled || !b.interactable) continue; var top = b.transform; while (top.parent != App.UiRoot) top = top.parent; if (top.name == "TopBar" || top.name == "Menu" || top.name == "Dialog") continue;
                        step = $"{p} {b.name} {b.GetComponentInChildren<UnityEngine.UI.Text>()?.text}".Replace("\n", " "); b.onClick.Invoke(); pressed++; if (App.Current != p) App.Go(p);
                    }
                     yield return Wait(3); Days(9); App.Paper.Clear();
                }
            Note($"{pressed} buttons pressed");
        }

        /// <summary>Frame, assembly and paint shops in a row above the craft bay, leaving by the same doors.</summary>
        void Line3()
        {
            var l = Sim.Line; var doors = l.Stations.Find(s => s.Def.id == "dispatch"); string p = Sim.BuyStation(Sim.StationDef("prep"), 2, 7, 1, out var a) ?? Sim.BuyStation(Sim.StationDef("assembly"), 6, 7, 1, out var b) ?? Sim.BuyStation(Sim.StationDef("finish"), 10, 7, 1, out var c); Check("three shops bought " + p, p == null); if (p != null) return;
            a = l.Stations.Find(s => s.Def.id == "prep"); b = l.Stations.Find(s => s.Def.id == "assembly"); c = l.Stations.Find(s => s.Def.id == "finish"); l.Move(doors, 9, 2, 1);
            Check("line connected", l.Connect(a, b) == null & l.Connect(b, c) == null & l.Connect(c, doors) == null); foreach (var w in S.workers) if (!w.founder) { Sim.Assign(w, a); break; }
        }
    }
}
