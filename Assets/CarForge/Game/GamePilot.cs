using System;
using System.Collections;
using System.IO;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CarForge.Game
{
    /// <summary>
    /// Developer self-check. "-cfgame folder" (with "-cfonly": established companies only) plays through a company using the same commands as the buttons, saves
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
        IEnumerator Shot(string name) { yield return Wait(12); if (App != null && App.UiRoot != null) foreach (var b in App.UiRoot.GetComponentsInChildren<UnityEngine.UI.Button>()) { bool drawn = false; foreach (var r in b.GetComponentsInChildren<UnityEngine.UI.RawImage>()) drawn |= r.enabled && r.texture != null; foreach (var t in b.GetComponentsInChildren<UnityEngine.UI.Text>()) drawn |= t.text.Length > 0; if (!drawn && b.name.StartsWith("Button_") && b.GetComponent<RectTransform>().rect.width > 0) { Check($"{name}: a button is empty: {b.name} in {b.transform.parent.name}", false); break; } } yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png")); yield return Wait(3); }
        void Days(int n) { int d = S.day + n; while (S.day < d && !S.bankrupt) Sim.Line.Tick(); }
        IEnumerator Page_(Page p, string name) { App.Go(p); yield return Shot(name); }

        IEnumerator Start()
        {
            dir = Arg; Directory.CreateDirectory(dir); App.SaveFolder = Path.Combine(dir, "saves"); Directory.CreateDirectory(App.SaveFolder);
            Application.logMessageReceived += (m, s, t) => { if (t != LogType.Log) { errors++; Note($"{t} after {step}: {m}\n{s}"); } };
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 120; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; mouse = InputSystem.AddDevice<Mouse>("PilotMouse"); yield return Wait(20); yield return Shot("01_menu");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cfonly") >= 0) { yield return Mature(); Note($"Warnings and errors: {errors}, failed checks: {failed}"); Application.Quit(); yield break; }
            App.NewCompany(); yield return Shot("02_choose_city_detroit"); App.Founding.Pick("copenhagen", App.Data); yield return Shot("03_choose_city_copenhagen"); App.CloseDialog();
            foreach (var c in App.Data.cities) if (c.start) { App.StartNew("Trial", "Trial", 3, c.id); Check($"a company starts in {c.name}", S.home == c.id && Sim.Line.Lines.Count == 1 && Sim.Line.Lines[0].Sound && Sim.OutletOf(0, c) != null); }

            App.StartNew("Hartwell Motor Co.", "Alex Hartwell", 11, "detroit"); double start = Sim.Equity; yield return Wait(40); yield return Shot("04_company_start"); yield return Page_(Page.Factory, "05_garage_live"); App.Floor.SetPlanning(true); App.Floor.Select(Sim.Line.Lines[0]); yield return Shot("06_garage_planning");
            yield return Page_(Page.Design, "07_design"); var cat = App.Content.Catalog; for (int i = 1; i < cat.Data.presets.Length; i++) { App.Design.Use(cat.FromPreset(cat.Data.presets[i]), null, cat.Data.presets[i].name); yield return Shot("08_car_" + i); }

            Check("release", Sim.Release(cat.FromPreset(cat.Data.presets[0]), new[] { 1, 1, 1 }, 1, 600, out var car) == null); Days(12); Check("ready for production", car.status == ModelStatus.Ready); var first = Sim.Line.Lines[0]; if (first.Model != car.id) Check("model assigned", Sim.AssignModel(first, car) == null);
            Check("buy parts", Sim.BuySets(car, 2) == null); yield return Page_(Page.Supplies, "09_supplies"); App.Go(Page.Factory); App.Floor.SetPlanning(false); int guard = 0; while (S.totalBuilt == 0 && guard++ < 20000) Sim.Line.Tick(); yield return Wait(90); Check("newspaper shows the first car", App.Paper.Open); yield return Shot("10_newspaper"); App.Paper.Close();
            car.keepParts = 1; guard = 0; while (S.totalSold == 0 && guard++ < 40000) Sim.Line.Tick(); Note($"first sale on day {S.day}"); Sim.Hire(S.applicants[0]); Sim.FounderTo(true); var research = Sim.Data.techs[0]; foreach (var t in Sim.Data.techs) if (Sim.ResearchProblem(t) == null) { research = t; break; } Check("research begins", Sim.StartResearch(research) == null); Days(6); Check("research moves on", Sim.DoneDays(research) > 0); yield return Page_(Page.Research, "11_research_first"); Sim.FounderTo(false);
            guard = 0; while (S.cash < 2300 && guard++ < 14) { Days(30); App.Paper.Clear(); } Check($"workshop bought in month {Sim.Month}", Sim.Expand() == null); App.Floor.Fit(); guard = 0; while (S.cash < 3400 && guard++ < 20) { Days(30); App.Paper.Clear(); }

            // the second line is drawn with the mouse, exactly as a player does it, while the clock stands still
            App.Paused = true; App.Memos.Clear(); App.Go(Page.Factory); App.Floor.SetPlanning(true); yield return Wait(10); int day = S.day; int width = Sim.Line.Width, row = Row(); Check($"room for a second route in row {row}", row > 0); App.Floor.StartRoute(); yield return Point(1, row); yield return Shot("12_route_begin"); yield return Click(1, row);
            yield return Point(width - 5, row); yield return Shot("13_route_drawing"); yield return Click(width - 5, row); Check("the first stretch is laid", Sim.Line.Lines.Count == 2 && Sim.Line.Lines[1].Cells.Count == width - 5); yield return Point(width, row); yield return Shot("14_route_doorway"); yield return Click(width, row);
            var line = Sim.Line.Lines[1]; Check("the route ends at a new doorway", line.Door != null && line.Cells.Count == width - 1); yield return Point(5, row + (row > 5 ? -4 : 4)); yield return Shot("15_route_issues"); Check("a route without stations is reported", !line.Sound);
            string[] shops = { "prep", "assembly", "finish" }; for (int i = 0; i < 3; i++) { yield return Press(Sim.StationDef(shops[i]).name); yield return Point(3 + i * 3, row); if (i == 1) yield return Shot("16_station_preview"); yield return Click(3 + i * 3, row); Check($"{shops[i]} stands on the route", Sim.Line.StationsOf(line).Count == i + 1); }
            yield return Point(1, 1); Check("line complete without time passing", line.Sound && S.day == day); yield return Shot("17_line_complete");

            var better = cat.FromPreset(cat.Data.presets[1]); better.name = cat.Data.presets[1].name; Sim.S.cash += 3000; Sim.Book.cashLoan += 3000; S.loan += 3000; Check("second model released", Sim.Release(better, new[] { 1, 1, 1 }, 1, 900, out var second) == null); guard = 0; while (second.status != ModelStatus.Ready && guard++ < 60) Days(1); App.Paper.Clear(); if (line.Model == 0) Sim.AssignModel(line, car); if (first.Model != car.id) Sim.AssignModel(first, car);
            foreach (var s in Sim.Line.StationsOf(line)) { if (S.applicants.Count == 0) Days(30); if (S.applicants.Count > 0) { var w = S.applicants[0]; Sim.Hire(w); Sim.Assign(w, s); } } car.keepParts = 4; car.stockLimit = 12; second.keepParts = 4; second.stockLimit = 8; Days(25); App.Paper.Clear();
            App.Go(Page.Factory); App.Floor.SetPlanning(false); App.Floor.Fit(); App.Memos.Clear(); yield return Shot("18_two_lines_live"); App.Floor.Select(line); App.Floor.ChooseModel(line, second); yield return Shot("19_assign_model"); var plan = Sim.PlanRetooling(line, second); Note($"retooling: {plan.Steps.Count} stations, {plan.Days:0.0} days, {plan.Cost} dollars, {plan.Cars} cars to finish"); App.CloseDialog();
            Check("change ordered", line.Model == second.id || Sim.AssignModel(line, second) == null); guard = 0; while (!line.Retooling && line.Model != second.id && guard++ < 40) Days(1); Days(1); App.Paper.Clear(); App.Go(Page.Factory); yield return Shot("20_retooling"); guard = 0; while (line.Retooling && guard++ < 80) Days(1); Check($"retooled after {guard + 1} days", line.Model == second.id && !line.Retooling); Days(20); App.Paper.Clear(); App.Memos.Clear(); App.Floor.Select(line); yield return Shot("21_two_models_live"); App.Floor.SetPlanning(true); yield return Shot("22_two_models_planning"); App.Floor.SetPlanning(false); guard = 0; while (!Sim.Line.Routes.Exists(r => FactorySim.IsDoor(r.To) && r.Units.Exists(u => u.S > r.Length - 5)) && guard++ < 20000) Sim.Line.Tick(); Check("a finished car drives to the doorway", guard < 20000); App.Floor.Select((Station)null); yield return Shot("22b_car_at_doorway"); guard = 0; while (!Sim.Line.Stations.Exists(s => FactorySim.IsDoor(s) && s.Unit != null) && guard++ < 2000) Sim.Line.Tick(); yield return Shot("22c_car_leaving");
            Check("both lines build their own model", first.Model != line.Model && line.Built > 0);

            // troubles: paused on purpose is silent, a missing person is reported once
            Sim.PauseLine(line, true); int memos = S.memos.Count; Days(8); int about = 0; for (int i = memos; i < S.memos.Count; i++) if (S.memos[i].line == line.Id) about++; Check("a paused line sends no warnings", about == 0); Sim.PauseLine(line, false); var shop = Sim.Line.StationsOf(line)[1]; foreach (var w in Sim.CrewOf(shop).ToArray()) Sim.Assign(w, null); memos = S.memos.Count; Days(12); about = 0; Memo crew = null; for (int i = memos; i < S.memos.Count; i++) if (S.memos[i].kind == "crew") { about++; crew = S.memos[i]; } Check($"a missing person is reported once ({about})", about == 1); App.Paper.Clear(); yield return Wait(50); yield return Shot("23_memo_slip");
            App.OpenInbox(crew); yield return Shot("24_inbox_handwritten"); var typed = S.memos.FindLast(x => x.typed); if (typed != null) { App.OpenInbox(typed); yield return Shot("25_inbox_typed"); } if (crew != null) { App.Follow(crew); yield return Wait(3); Check("the memo leads to the factory", App.Current == Page.Factory || App.Current == Page.People); } foreach (var w in S.workers) if (!w.founder && !CompanySim.InOffice(w) && w.station == 0) { Sim.Assign(w, shop); break; } Days(12); Check("the problem is settled", crew == null || crew.solved >= 0);

            // expansion and research
            S.cash += 9000; Sim.Book.cashLoan += 9000; S.loan += 9000; { var eng = S.engineers.Find(w => w.engineer); Check("engineer engaged", eng != null && Sim.HireStaff(eng) == null); }; Check("agency in New York", Sim.Invest(Sim.City("newyork")) == null); Sim.OutletOf(0, Sim.City("newyork"), true).marketing = 2; if (S.project == "") foreach (var t in Sim.Data.techs) if (Sim.ResearchProblem(t) == null) { Sim.StartResearch(t); break; } Days(120); App.Paper.Clear(); App.Memos.Clear();
            var ny = Sim.OutletOf(0, Sim.City("newyork")); Check($"New York sells ({ny?.soldLast} last month)", ny != null && ny.soldLast + ny.soldMonth > 0); Check($"research completed ({S.techs.Count})", S.techs.Count > 0); foreach (var t in S.techs) foreach (var part in Sim.Tech(t).parts) Check($"{part} can be used", Sim.Access(part) == PartAccess.Available); yield return Page_(Page.World, "26_world"); ((WorldPage)App.PageOf(Page.World)).Show("newyork"); yield return Shot("27_world_new_york"); ((WorldPage)App.PageOf(Page.World)).Show("paris"); yield return Shot("28_world_paris"); yield return Page_(Page.Research, "29_research");

            yield return Bigger();
            // presentation must not touch the simulation, and a loaded company must continue identically
            string before = State(); App.Floor.SetPlanning(false); yield return Wait(5); App.Floor.SetPlanning(true); foreach (Page p in Enum.GetValues(typeof(Page))) if (p != Page.Menu) { App.Go(p); yield return Wait(3); } Check("views do not change the company", Same(before, State()));
            App.Floor.SetPlanning(false); Check("save", App.Write("check")); string file = Path.Combine(App.SaveFolder, "check.json"); Days(100); string a = State(); Check("load", App.LoadFile(file)); Days(100); string b = State(); Check("loaded company continues identically", Same(a, b)); if (a != b) { File.WriteAllText(Path.Combine(dir, "a.json"), a); File.WriteAllText(Path.Combine(dir, "b.json"), b); } App.Paper.Clear(); App.Memos.Clear();
            double profit = 0; foreach (var m in S.books) profit += m.Profit; Check($"worth equals starting worth plus all profits (difference {Sim.Equity - start - profit:0.00})", Math.Abs(Sim.Equity - start - profit) < 1); Check($"cars built {S.totalBuilt} = sold {S.totalSold} + unsold {S.yard.Count}", S.totalBuilt == S.totalSold + S.yard.Count);
            yield return Page_(Page.Company, "30_company"); yield return Page_(Page.Supplies, "31_supplies"); yield return Page_(Page.People, "32_people"); yield return Page_(Page.Market, "33_market"); ((MarketPage)App.PageOf(Page.Market)).Cars(true); yield return Shot("33b_market_cars"); ((MarketPage)App.PageOf(Page.Market)).Cars(false); yield return Page_(Page.Offices, "33c_offices"); App.SoundDialog(); yield return Shot("33d_sound"); App.CloseDialog(); yield return Page_(Page.Finance, "34_finance"); yield return Page_(Page.News, "35_news");
            yield return Page_(Page.Factory, "36_factory"); App.Paused = false; App.Speed = 8; Application.targetFrameRate = -1; float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; while (Time.realtimeSinceStartup - t0 < 5) { App.Paper.Clear(); yield return null; } Note($"Live factory at 8x, no vsync: {(Time.frameCount - f0) / 5f:0} fps, {App.Content.Cache.Count} sprites cached");
            yield return Clicks(); profit = 0; foreach (var m in S.books) profit += m.Profit; Check($"accounts still balance after pressing every button (difference {Sim.Equity - start - profit:0.00})", Math.Abs(Sim.Equity - start - profit) < 1); Check("stock still balances", S.totalBuilt == S.totalSold + S.yard.Count);
            yield return OldSaves(); yield return Mature();
            LabApp.Leave = null; var game = App; App.OpenLab(); yield return Wait(40); var lab = FindAnyObjectByType<LabApp>(); Check("the lab opens from the menu", lab != null && LabApp.Leave != null); yield return Shot("40_lab"); LabApp.Leave(); yield return Wait(40); Check("the lab returns to the menu", App != null && App != game && App.Current == Page.Menu); yield return Shot("41_menu_again");
            Note($"Warnings and errors: {errors}, failed checks: {failed}"); Application.Quit(errors + failed > 0 ? 1 : 0);
        }

        /// <summary>M003: larger premises, a second route that joins the first, a storage track, offices, newer equipment.</summary>
        IEnumerator Bigger()
        {
            step = "larger works"; S.cash += 190000; Sim.Book.cashLoan += 190000; S.loan += 190000; while (S.hall < 4) if (Sim.Expand() != null) break; Check("the works have become a plant", S.hall == 4); App.Paused = true; App.Go(Page.Factory); App.Floor.SetPlanning(true); App.Floor.Fit(); App.Memos.Clear(); yield return Wait(10); int row = Row(), width = Sim.Line.Width; Check($"room for a long line in row {row}", row > 6);
            Check("doorway", Sim.BuyStation(Sim.StationDef("dispatch"), width - 1, row, out var door) == null); var path = Sim.Line.Trace((0, row), 1, (width - 1, row), 1, false, out _); var main = Sim.DrawRoute(null, path, door); foreach (var (op, x) in new[] { ("prep", 2), ("buffer", 11), ("assembly", 15), ("finish", 20) }) Check($"{op} placed", Sim.BuyStation(Sim.StationDef(op), x, row, out _) == null);
            App.Floor.StartRoute(); yield return Click(0, row - 4); yield return Point(7, row); yield return Shot("29b_joining_route"); yield return Click(7, row); var side = Sim.Line.Lines[Sim.Line.Lines.Count - 1]; Check($"the mouse joins a route to {main.Name}", side != main && side.Into == main.Id); Check("frame shop on the joining route", Sim.BuyStation(Sim.StationDef("prep"), 2, row - 4, out _) == null); Check("both routes are complete", side.Sound && main.Sound);
            var model = Sim.Own.FindLast(m => m.status == ModelStatus.Ready); Check("the joined routes get one model", Sim.AssignModel(main, model) == null && side.Model == model.id); model.keepParts = 20; model.stockLimit = 60; for (int k = 0; k < 6; k++) { foreach (var s in Sim.StationsOf(main)) if (CompanySim.NeedsCrew(s.Def) && Sim.CrewOf(s).Count == 0 && S.applicants.Count > 0) { var w = S.applicants[0]; Sim.Hire(w); Sim.Assign(w, s); } Days(30); App.Paper.Clear(); }
            App.Floor.Select(side); yield return Shot("29c_joined_planning"); App.Floor.SetPlanning(false); App.Floor.Select(Sim.Line.StationsOf(main)[1]); App.Memos.Clear(); yield return Shot("29d_storage_live"); App.Floor.Output(); yield return Shot("29e_output"); App.CloseDialog(); Check($"cars from both routes ({main.Built} and {side.Built})", main.Built + side.Built > 0 && Sim.Line.StationsOf(side)[0].Completed > 0);
            foreach (var d in Sim.Data.departments) { while (Sim.OfficeStaff >= Sim.Desks) if (Sim.ExpandOffice() != null) break; var c = S.engineers.Find(w => CompanySim.RoleOf(w) == d.id); if (c != null) Sim.HireStaff(c); Check($"{d.name} has people", Sim.StaffOf(d.id).Count > 0); } Check("clerks and buyers have an effect", Sim.Cover("admin") > 0 && Sim.BuyerDiscount > 0); yield return Page_(Page.Offices, "29f_offices"); Days(30); App.Paper.Clear(); App.Memos.Clear();
        }

        /// <summary>Shows long-established companies when some were given with "-cfmature folder". They were played by the balance check, not by hand.</summary>
        IEnumerator Mature()
        {
            var args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-cfmature"); if (at < 0 || at + 1 >= args.Length) { Note("not run: no established companies were given"); yield break; }
            foreach (var f in Directory.GetFiles(args[at + 1], "*.json"))
            {
                string n = Path.GetFileNameWithoutExtension(f); step = "established company " + n; App.Memos.Clear(); string path = Path.Combine(App.SaveFolder, n + ".json"); File.Copy(f, path, true); Check($"{step} loads", App.LoadFile(path)); App.Paused = true; Days(6); App.Paper.Clear(); App.Memos.Clear(); S.guideDone = true; Note($"        {Sim.Today}: {S.workers.Count} people, {Sim.Line.Lines.Count} lines, {S.totalSold} cars sold");
                yield return Page_(Page.Factory, n + "_01_live"); App.Floor.SetPlanning(true); App.Floor.Fit(); yield return Shot(n + "_02_planning"); App.Floor.Select(Sim.Line.Lines[Sim.Line.Lines.Count - 1]); App.Floor.SetPlanning(false); yield return Shot(n + "_03_line"); App.Floor.Output(); yield return Shot(n + "_04_output"); App.CloseDialog(); App.Stage.Scale = 3 * GameApp.FactoryDensity; yield return Shot(n + "_05_close"); App.Floor.Fit(); yield return Page_(Page.Offices, n + "_06_offices"); yield return Page_(Page.Company, n + "_07_company"); yield return Page_(Page.Design, n + "_08_design"); yield return Page_(Page.Research, n + "_09_research"); yield return Page_(Page.Market, n + "_10_market"); ((MarketPage)App.PageOf(Page.Market)).Cars(true); yield return Shot(n + "_11_cars"); yield return Page_(Page.World, n + "_12_world"); yield return Page_(Page.People, n + "_13_people"); yield return Page_(Page.Supplies, n + "_14_supplies"); yield return Page_(Page.Finance, n + "_15_finance"); yield return Page_(Page.News, n + "_16_news");
                App.Go(Page.Factory); App.Floor.Select((Station)null); App.Paused = false; App.Speed = 8; Application.targetFrameRate = -1; float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; while (Time.realtimeSinceStartup - t0 < 4) { App.Paper.Clear(); yield return null; } Note($"        {n} live at 8x, no vsync: {(Time.frameCount - f0) / 4f:0} fps, {App.Content.Cache.Count} sprites cached"); App.Paused = true;
                yield return Workshop(n);
            }
        }

        /// <summary>M004: an engine of the company's own, made in its works and built into the next generation; quality, contracts, history.</summary>
        IEnumerator Workshop(string n)
        {
            App.Paused = true; Application.targetFrameRate = 120; double start = Sim.Equity, before = 0; foreach (var b in S.books) before += b.Profit; void Lent(int v) { S.cash += v; Sim.CurrentBook().cashLoan += v; S.loan += v; } Lent(400000); int guard = 0;
            void On(int days) { Days(days); App.Paper.Clear(); App.Memos.Clear(); }
            while (Sim.Engineers == 0 && guard++ < 6) { var eng = S.engineers.Find(w => w.engineer); if (eng != null) Sim.HireStaff(eng); else On(30); }
            var old = Sim.Own.FindAll(m => m.status == ModelStatus.Ready && Sim.Builds(m)); old.Sort((a, b) => b.soldLast.CompareTo(a.soldLast)); Check("      a model is in production", old.Count > 0); if (old.Count == 0) yield break; var car = old[0]; yield return Page_(Page.Engines, n + "_20_engines"); while (Sim.Developing != null && guard++ < 60) On(10);
            var e = Sim.Draft(car.design.modules[(int)Slot.Engine]); e.make = 2; e.test = 2; Sim.Figure(e); ((EnginesPage)App.PageOf(Page.Engines)).NewEngine(e); yield return Shot(n + "_19_new_engine"); App.CloseDialog(); string why = Sim.DevelopEngine(e); Check("      an engine is in development " + why, why == null); if (why != null) yield break; On(20); yield return Page_(Page.Engines, n + "_21_engine_developing"); guard = 0; while (e.status == EngineStatus.Developing && guard++ < 60) On(10); Check($"      the {e.Title} is ready ({e.hp:0} hp)", e.status == EngineStatus.Ready);
            Check("      engine works built", S.shop.Count > 0 || Sim.BuildShop() == null); On(14); for (int k = 0; k < 4; k++) { Sim.EnlargeStage(k); for (int p = 0; p < 2; p++) { guard = 0; while (S.applicants.Count == 0 && guard++ < 4) On(30); if (S.applicants.Count == 0) break; var w = S.applicants[0]; if (Sim.Hire(w) == null) Sim.AssignStage(w, k); } } On(14);
            var v = car.design.Clone(); v.engine = e.id; v.name = car.name + " II"; guard = 0; while (Sim.Own.Count >= CompanySim.MaxModels && guard++ < 6) { var spare = Sim.Own.Find(m => m.status == ModelStatus.Ready && m != car); if (spare == null) break; Sim.Retire(spare); }
            why = Sim.Release(v, car.grades, 1, car.price, out var next, car, true); Check("      next generation released " + why, why == null); if (why != null) yield break; Check("      it costs less than a new design", Sim.NewShare(v, car.grades, out _) < 0.6f); guard = 0; while (next.status != ModelStatus.Ready && guard++ < 20) On(5);
            var line = Sim.Line.Lines.Find(l => l.Model == car.id); next.keepParts = car.keepParts; next.stockLimit = car.stockLimit; if (line != null) Check("      the line changes over", Sim.AssignModel(line, next) == null); guard = 0; while (next.built < 4 && guard++ < 30) On(10); Check($"      cars leave with our engine ({next.built} built, {e.made} engines made)", next.built >= 4 && e.made >= next.built);
            Sim.Investigate(car); On(30); guard = 0; while (!S.contracts.Exists(c => c.state == 0) && guard++ < 12) On(10); App.Paper.Clear(); yield return Page_(Page.Contracts, n + "_18_offers"); var offer = S.contracts.Find(c => c.state == 0); if (offer != null) foreach (var m in Sim.Own) if (m.status == ModelStatus.Ready && Sim.Accept(offer, m) == null) break;
            App.Paper.Clear(); App.Memos.Clear(); App.Paused = false; App.Speed = 1; yield return Page_(Page.Engines, n + "_22_engine_works"); App.Paused = true; App.Paper.Clear(); App.Memos.Clear(); ((QualityPage)App.PageOf(Page.Quality)).Pick(car); yield return Page_(Page.Quality, n + "_23_quality"); yield return Page_(Page.Contracts, n + "_24_contracts"); yield return Page_(Page.History, n + "_25_history"); yield return Page_(Page.News, n + "_26_news"); App.Go(Page.Design); App.Design.Follow(next, true); App.Design.TakeEngine(e); yield return Shot(n + "_27_next_generation"); yield return Page_(Page.Company, n + "_28_company");
            double after = 0; foreach (var b in S.books) after += b.Profit; Check($"      books balance (difference {Sim.Equity - start - (after - before):0.00})", Math.Abs(Sim.Equity - start - (after - before)) < 1); string file = Path.Combine(App.SaveFolder, n + "_check.json"); Check("      saves", App.Write(n + "_check")); Days(40); string a = State(); Check("      loads", App.LoadFile(file)); Days(40); Check("      and continues identically", Same(a, State()));
        }

        // ------------------------------------------------------------ a second mouse, so the real one is left alone

        Mouse mouse; void Send(int x, int z, bool down) { var p = App.Stage.WorldToScreen(FloorPainter.At(x, z)); var s = new MouseState { position = p }; if (down) s = s.WithButton(MouseButton.Left); InputSystem.QueueStateEvent(mouse, s); }
        IEnumerator Point(int x, int z) { Send(x, z, false); yield return Wait(3); }
        IEnumerator Click(int x, int z) { Send(x, z, false); yield return Wait(2); Send(x, z, true); yield return Wait(2); Send(x, z, false); yield return Wait(3); }
        IEnumerator Press(string tip) { foreach (var b in App.UiRoot.GetComponentsInChildren<UnityEngine.UI.Button>()) { var t = b.GetComponent<Tip>(); if (t != null && t.Text != null && t.Text().StartsWith($"<b>{tip}</b>")) { b.onClick.Invoke(); break; } } yield return Wait(2); }
        /// <summary>A row with room for stations from wall to wall.</summary>
        int Row() { for (int z = Sim.Line.Depth - 3; z > 1; z--) { bool free = true; for (int x = 0; x < Sim.Line.Width && free; x++) for (int d = -2; d <= 2; d++) if (Sim.Line.StationAt(x, z + d) != null || Sim.Line.LineAt(x, z + d, out _) != null) free = false; if (free && Sim.Line.DoorSpot(Sim.Line.Width, z, out _, out _, out int side) == null && side == 1) return z; } return -1; }

        /// <summary>Loads companies saved by earlier milestones when some were given with "-cfold folder". The original file must survive.</summary>
        IEnumerator OldSaves()
        {
            var args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-cfold"); if (at < 0 || at + 1 >= args.Length) { Note("not run: no old saves were given"); yield break; } int n = 0;
            foreach (var f in Directory.GetFiles(args[at + 1], "*.json"))
            {
                step = "old save " + Path.GetFileName(f); string name = "old" + ++n, path = Path.Combine(App.SaveFolder, name + ".json"), text = File.ReadAllText(f); File.Copy(f, path, true); var old = JsonUtility.FromJson<CompanyState>(text); Check($"{step} loads", App.LoadFile(path)); App.Paused = true; var doors = Sim.Line.Stations.FindAll(FactorySim.IsDoor);
                Note($"        {S.company}: {S.workers.Count} people, {Sim.Line.Lines.Count} lines, {Sim.Line.Stations.Count - doors.Count} stations, {doors.Count} doorways, cash {old.cash:0} -> {S.cash:0}"); foreach (var l in Sim.Line.Lines) Note($"        {l.Name}: {(l.Sound ? "complete" : l.Issues[0].Text)}, model {Sim.Model(l.Model)?.name}");
                double back = Sim.CurrentBook().cashEquipment - (old.books.Count > 0 ? old.books[old.books.Count - 1].cashEquipment : 0); Check($"      cash kept, stations refunded with {back:0}, sales and models kept", Math.Abs(old.cash + back - S.cash) < 1 && back >= 0 && old.totalSold == S.totalSold && old.models.Count <= S.models.Count); App.Go(Page.Factory); App.Floor.SetPlanning(true); App.Floor.Fit(); yield return Shot("38_old_save_" + n); Days(60); App.Paper.Clear(); App.Memos.Clear(); Check("      goes on for two months", !S.bankrupt || old.cash < 0); App.Write(name); string kept = Path.Combine(App.SaveFolder, name + $"_M00{old.version}.json"); Check("      the original file is kept unchanged", File.Exists(kept) && File.ReadAllText(kept) == text);
            }
        }

        /// <summary>The company without what only records what was looked at.</summary>
        string State() { Sim.CurrentBook(); foreach (var n in S.news) n.read = true; return JsonUtility.ToJson(Sim.Save()); }
        /// <summary>Compares two companies number by number. Text files round the 16th digit of money, so a part in a thousand million may differ; everything else must be equal.</summary>
        bool Same(string a, string b)
        {
            const string number = @"-?\d+\.\d+(?:[eE][-+]?\d+)?"; var x = System.Text.RegularExpressions.Regex.Matches(a, number); var y = System.Text.RegularExpressions.Regex.Matches(b, number); int from = 0, other = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i <= Math.Min(x.Count, y.Count); i++)
            {
                bool last = i == x.Count || i == y.Count; int to = last ? a.Length : x[i].Index, too = last ? b.Length : y[i].Index; bool same = to - from == too - other && string.CompareOrdinal(a, from, b, other, to - from) == 0; if (same && last) return x.Count == y.Count;
                if (same) { double v = double.Parse(x[i].Value, inv), w = double.Parse(y[i].Value, inv); same = Math.Abs(v - w) <= 1e-9 * Math.Max(1, Math.Abs(v)); }
                if (!same) { int k = Math.Max(0, from - 80); Note("        first difference: " + a.Substring(k, Math.Min(260, a.Length - k)) + "\n        against: " + b.Substring(Math.Max(0, other - 80), Math.Min(260, b.Length - Math.Max(0, other - 80)))); return false; }
                from = to + x[i].Length; other = too + y[i].Length;
            }
            return false;
        }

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
                     yield return Wait(3); Days(9); App.Paper.Clear(); App.Memos.Clear(); App.CloseDialog();
                }
            Note($"{pressed} buttons pressed");
        }
    }
}
