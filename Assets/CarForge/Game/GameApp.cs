using System;
using System.Collections.Generic;
using System.IO;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CarForge.Game
{
    public enum Page { Menu, Company, Design, Research, Factory, Supplies, People, Market, World, Finance, News, Offices, Engines, Quality, Contracts, History }

    /// <summary>The game: main menu, navigation, clock, saving and everything shown on top of the company simulation.</summary>
    public class GameApp : MonoBehaviour
    {
        public const int FactoryDensity = 24, StudioDensity = 32; // owner's decision for M001
        public LabContent Content { get; private set; } public Stage Stage { get; private set; } public Transform UiRoot { get; private set; }
        public CompanySim Sim { get; private set; } public bool Playing { get; private set; }
        public Page Current { get; private set; } = Page.Menu; public FloorView Floor { get; private set; } public DesignView Design { get; private set; }
        public int Speed = 1; public bool Paused = true; public Newspaper Paper { get; private set; } public Atlas Atlas { get; } = new Atlas(); public Memos Memos { get; private set; } public FoundingPlan Founding { get; private set; } public GameData Data => data;
        GameData data; readonly Dictionary<Page, PageView> pages = new Dictionary<Page, PageView>();
        RectTransform topBar, menu, dialog, guide, toastBox, tipBox; UnityEngine.UI.Text tipText, toastText, dateText, cashText, nameText; float toastUntil;
        readonly IconButton[] nav = new IconButton[14]; readonly IconButton[] speeds = new IconButton[5]; IconButton newsButton, mailButton; UnityEngine.UI.Text mailText;
        readonly Dictionary<string, PixelSprite> pictures = new Dictionary<string, PixelSprite>();
        float studioScale = 160, menuTurn; PixelSprite menuCar; string menuKey = ""; int menuPick; public string SaveFolder; public string WorldTip; OfficesPage offices; EnginesPage engines; Sound sound; IconButton eraButton; string eraKey = "";

        void Awake()
        {
            if (Autopilot.Requested) { OpenLab(); enabled = false; return; }
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            QualitySettings.vSyncCount = 1; Application.runInBackground = true; Ui.EnsureEventSystem();
            UiRoot = Ui.Canvas("GameUi", 10, true).transform; SaveFolder = Path.Combine(Application.persistentDataPath, "companies");
            try
            {
                Content = new LabContent("game_vehicles", "game_factory", true); data = LabContent.Load<GameData>("game"); Content.Cache.BudgetBytes = 384L << 20;
                Sim = NewSim();
            }
            catch (Exception e) { Debug.LogException(e); Ui.Label(UiRoot, "CarForge could not start: " + e.Message, 26, TextAnchor.MiddleCenter, Ui.Bad).Pin(0.5f, 0.5f, 0, 0, 1400, 200); enabled = false; return; }
            Stage = new Stage(Content); Floor = new FloorView(this); Design = new DesignView(this);
            pages[Page.Company] = new CompanyPage(this); pages[Page.Supplies] = new SuppliesPage(this); pages[Page.People] = new PeoplePage(this);
            pages[Page.Market] = new MarketPage(this); pages[Page.Finance] = new FinancePage(this); pages[Page.News] = new NewsPage(this); pages[Page.Research] = new ResearchPage(this); pages[Page.World] = new WorldPage(this); pages[Page.Offices] = offices = new OfficesPage(this); pages[Page.Engines] = engines = new EnginesPage(this); pages[Page.Quality] = new QualityPage(this); pages[Page.Contracts] = new ContractsPage(this); pages[Page.History] = new HistoryPage(this); sound = Sound.Attach(this);
            BuildTopBar(); BuildOverlays(); Paper = new Newspaper(this);
            Go(Page.Menu);
            if (GamePilot.Requested) GamePilot.Attach(this);
        }

        CompanySim NewSim()
        {
            var s = new CompanySim(data, Content.Catalog, Content.Factory);
            s.Notice += Toast; s.Published += n => { if (n.major) Paper.Queue(n); }; s.Memoed += m => Memos.Queue(m); s.MonthClosed += () => { if (Playing) Write("autosave"); };
            return s;
        }

        void OnApplicationQuit() { if (Playing && !GamePilot.Requested) Write("autosave"); }

        public void OpenLab()
        {
            LabApp.Leave = Autopilot.Requested ? (Action)null : () => SceneManager.LoadScene("Main");
            SceneManager.LoadScene("VisualLab");
        }

        // ------------------------------------------------------------ navigation

        public static string IconOf(Page p) => NavIcon[(int)p];
        static readonly string[] NavIcon = { "menu", "home", "design", "research", "factory", "crate", "people", "market", "world", "money", "news", "desk", "engine", "wrench", "doc", "clock" }; static readonly int[] NavOrder = { 0, 1, 2, 3, 12, 4, 5, 6, 11, 13, 7, 8, 9, 10 };
        static readonly string[] NavTip = { "Menu: save, load, leave  [Esc]", "Company overview  [1]", "Vehicle design  [2]", "Research and development  [3]", "Factory  [4]", "Supplies and production orders  [5]", "Workforce  [6]", "Market and competitors  [7]", "World map and sales offices  [8]", "Financial reports  [9]", "News archive  [0]", "Offices and departments  [F]", "Engines of our own  [E]", "Quality, repairs and recalls  [Q]", "Contracts", "Everything ever built" };

        public void Go(Page p)
        {
            if (p != Page.Menu && !Playing) return;
            if (Current == Page.Design && p != Page.Design) studioScale = Stage.Scale;
            var before = Current; Current = p; Tip.Current = null;
            foreach (var v in pages) v.Value.Show(v.Key == p);
            bool studio = p == Page.Design || p == Page.Menu; if (p != before && Playing) Sound.Say("page", 0.35f);
            if (studio) { Floor.StoreScale(before); Content.Style.Density = StudioDensity; Content.View = ViewMode.Isometric; Stage.Scale = p == Page.Menu ? 192 : studioScale; }
            Design.Show(p == Page.Design); Floor.Show(p == Page.Factory, !studio);
            topBar.gameObject.SetActive(p != Page.Menu); menu.gameObject.SetActive(p == Page.Menu); if (p == Page.Menu) BuildMenu();
            for (int i = 1; i < nav.Length; i++) nav[i].On = i == (int)(p == Page.Contracts ? Page.Market : p == Page.History ? Page.News : p);
            CloseDialog();
        }
        public PageView PageOf(Page p) => pages.TryGetValue(p, out var v) ? v : null;

        void BuildTopBar()
        {
            topBar = Ui.Box(UiRoot, "TopBar"); topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = Vector2.one; topBar.pivot = new Vector2(0.5f, 1); topBar.sizeDelta = new Vector2(0, 68); topBar.anchoredPosition = Vector2.zero;
            for (int i = 0; i < nav.Length; i++)
            {
                int k = i; nav[i] = Ui.Button(topBar, NavIcon[i], () => NavTip[k], () => { if (k == 0) PauseMenu(); else Go((Page)k); });
                int at = Array.IndexOf(NavOrder, i); nav[i].Root.transform.Pin(0, 0.5f, 10 + at * 56 + (at > 0 ? 10 : 0), 0, 52, 52);
            }
            newsButton = nav[10]; mailButton = Ui.Button(topBar, "mail", () => Sim.UnreadMemos > 0 ? $"{Sim.UnreadMemos} unread message{(Sim.UnreadMemos > 1 ? "s" : "")}  [M]" : "Messages  [M]", () => OpenInbox(null)); mailButton.Root.transform.Pin(0, 0.5f, 10 + 14 * 56 + 20, 0, 52, 52); mailText = Ui.Label(Ui.Box(mailButton.Root.transform, "Count", new Color32(176, 44, 36, 255)).Pin(1, 1, 6, 6, 28, 24), "", 16, TextAnchor.MiddleCenter).Pin(0.5f, 0.5f, 0, 0, 28, 24); mailText.fontStyle = FontStyle.Bold; mailText.transform.parent.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            nameText = Ui.Label(topBar, "", 21, TextAnchor.MiddleCenter).Pin(0.5f, 0.5f, 142, 13, 340, 28); dateText = Ui.Label(topBar, "", 17, TextAnchor.MiddleCenter, Ui.Dim).Pin(0.5f, 0.5f, 142, -14, 340, 26); eraButton = Ui.Button(topBar, "news", EraText, () => Go(Page.World), 34); eraButton.Root.transform.Pin(1, 0.5f, -490, 0, 34, 34); eraButton.On = true;
            string[] icons = { "pause", "play", "speed", "speed", "speed" }; int[] rates = { 0, 1, 2, 4, 8 };
            for (int i = 0; i < 5; i++)
            {
                int k = i; speeds[i] = Ui.Button(topBar, icons[i], () => k == 0 ? "Pause  [Space]" : $"Speed {rates[k]}x  [+ and -]\nAt normal speed a month takes a minute and a half", () => { if (k == 0) Paused = true; else { Speed = rates[k]; Paused = false; } }, 46);
                speeds[i].Root.transform.Pin(1, 0.5f, -14 - (4 - i) * 50, 0, 46, 46); if (i > 1) Ui.Label(speeds[i].Root.transform, rates[i] + "x", 14, TextAnchor.LowerRight).Pin(1, 0, -5, 2, 40, 18);
            }
            var cash = Ui.Node(topBar, "Cash").Pin(1, 0.5f, -276, 0, 200, 52); cash.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear; Ui.Picture(cash, Icons.Get("money")).Pin(0, 0.5f, 0, 0, 36, 36);
            cashText = Ui.Label(cash, "", 23).Pin(0, 0.5f, 46, 0, 154, 50);
            Ui.Tooltip(cash, () => { var b = Sim.CurrentBook(); return $"<b>Cash in hand</b>\nThis month so far {Gui.Signed(b.CashChange)}\nDue at month end: wages {Gui.Money(Sim.WageBill)}, rent {Gui.Money(Sim.Rent)}" + (Sim.S.loan > 0 ? $", interest {Gui.Money(Sim.S.loan * CompanySim.LoanRate)}" : "") + (Sim.S.cash < 0 ? $"\n<color=#ec6858>Overdrawn for {Sim.S.overdraftDays} days. After {CompanySim.Overtime} the bank closes the company</color>" : ""); });
        }

        /// <summary>What is going on in the countries where the company does business.</summary>
        List<EventDef> Affairs() { var l = new List<EventDef>(); foreach (var e in Sim.Happening()) if (e.months < 200 && Array.Exists(Sim.Data.cities, c => Sim.SellsIn(0, c) && (e.countries.Length == 0 || Array.IndexOf(e.countries, c.country) >= 0))) l.Add(e); return l; }
        string EraText() { string t = ""; foreach (var e in Affairs()) t += $"{(t == "" ? "" : "\n")}<b>{e.name}</b>{(e.countries.Length == 0 ? "" : $"  <color=#9ea4b2>{string.Join(", ", e.countries)}</color>")}\n{e.tip}, until about {Sim.MonthText(Sim.StartOf(e) + e.months)}"; return t; }

        // ------------------------------------------------------------ main menu and dialogs

        void BuildMenu()
        {
            Ui.Clear(menu); var box = Ui.Box(menu, "MenuBox").Pin(0, 0.5f, 110, -60, 380, 492);
            var title = Ui.Label(menu, "CARFORGE", 92, TextAnchor.MiddleLeft); title.font = Gui.Serif; title.Pin(0, 1, 110, -70, 900, 110);
            var sub = Ui.Label(menu, "From garage to factory", 28, TextAnchor.MiddleLeft, Ui.Dim); sub.font = Gui.Serif; sub.Pin(0, 1, 116, -176, 800, 40);
            float y = 22; IconButton B(string icon, string label, string tip, Action act) { var b = Gui.Action(box, icon, label, () => tip, act, 336, 64); b.Root.transform.Pin(0.5f, 1, 0, -y, 336, 64); b.Label.fontSize = 22; y += 78; return b; }
            var saves = Saves(); B("save", "New company", "Found a motor company in the spring of 1908", NewCompany);
            var c = B("play", "Continue", saves.Count > 0 ? "Return to the company saved last" : "No company saved yet", () => LoadFile(saves[0])); c.Enabled = saves.Count > 0;
            var l = B("load", "Load company", "Choose a saved company", LoadDialog); l.Enabled = saves.Count > 0;
            B("sound", "Sound", "Volumes", SoundDialog); B("lab", "Visual Lab", "Developer tool: later eras, all pixel densities and rendering controls", OpenLab);
            B("quit", "Quit", "Leave CarForge", Application.Quit);
            Ui.Label(menu, "M004 Engineering and Reputation", 16, TextAnchor.LowerLeft, Ui.Dim).Pin(0, 0, 24, 16, 400, 24);
        }

        public RectTransform Dialog(string title, float w, float h)
        {
            CloseDialog(); var shade = Ui.Node(UiRoot, "Dialog"); shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one; shade.offsetMin = shade.offsetMax = Vector2.zero; shade.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.03f, 0.03f, 0.05f, 0.72f);
            dialog = shade; var box = Ui.Box(shade, "Box").Pin(0.5f, 0.5f, 0, 0, w, h); Ui.Label(box, title, 26, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -18, w - 40, 36);
            Ui.Button(box, "quit", () => "Close  [Esc]", CloseDialog, 36).Root.transform.Pin(1, 1, -10, -10, 36, 36); return box;
        }
        public void CloseDialog() { if (dialog != null) { dialog.gameObject.SetActive(false); Destroy(dialog.gameObject); dialog = null; } }

        public void NewCompany() { Founding = new FoundingPlan(this, data); }

        public void StartNew(string company, string founder, ulong seed, string city = "detroit")
        {
            Sim = NewSim(); Sim.NewGame(company, founder, seed, city); Enter(); Paused = true; Go(Page.Company);
        }
        void Enter() { Playing = true; Paper.Clear(); Memos.Clear(); foreach (var m in Sim.S.memos) if (!m.read && m.kind == "welcome") Memos.Queue(m); Floor.Attach(); Design.Attach(); foreach (var p in pages.Values) p.Refresh(); Speed = 1; nameText.text = Sim.S.company; Current = Page.Menu; }

        void PauseMenu()
        {
            if (dialog != null) { CloseDialog(); return; }
            Paused = true; var d = Dialog("Paused", 440, 486); float y = 76; void B(string icon, string label, string tip, Action act) { Gui.Action(d, icon, label, () => tip, act, 340, 56).Root.transform.Pin(0.5f, 1, 0, -y, 340, 56); y += 66; }
            B("play", "Back to work", "Close this menu", CloseDialog); B("disk", "Save company", "Writes " + SaveName(Sim.S.company), () => { if (Write(SaveName(Sim.S.company))) { CloseDialog(); Toast("Company saved"); } });
            B("load", "Load company", "Choose a saved company", LoadDialog); B("sound", "Sound", "Volumes", SoundDialog); B("home", "Main menu", "Your company is saved automatically before leaving", () => { Write("autosave"); Playing = false; Go(Page.Menu); }); B("quit", "Quit game", "Your company is saved automatically before leaving", Application.Quit);
        }

        public void SoundDialog()
        {
            var d = Dialog("Sound", 560, 350); float y = 84; void Row(string label, string tip, float now, Action<float> set, string sample) { var l = Ui.Label(d, label, 18).Pin(0, 1, 34, -y, 170, 34); l.raycastTarget = true; Ui.Tooltip(l, () => tip); var v = Ui.Label(d, $"{now * 100:0} %", 17, TextAnchor.MiddleRight, Ui.Dim).Pin(1, 1, -30, -y, 70, 34); Ui.Slider(d, 0, 20, true, now * 20, x => { set(x / 20); v.text = $"{x * 5:0} %"; Sound.Say(sample); }).Pin(0, 1, 210, -y - 4, 230, 26); y += 58; }
            Row("Everything", "Overall volume", Sound.Master, x => Sound.Master = x, "bell"); Row("Factory", "Tools, engines and the hall. Silent while the clock stands still", Sound.Works, x => Sound.Works = x, "click"); Row("News and messages", "Newspapers, memos and the cash register", Sound.Notices, x => Sound.Notices = x, "page"); Row("Buttons", "A soft click", Sound.Clicks, x => Sound.Clicks = x, "click");
        }

        void LoadDialog()
        {
            var d = Dialog("Load company", 760, 640); float y = 74; int n = 0;
            foreach (var f in Saves())
            {
                if (n++ >= 8) break; var file = f; string line = Path.GetFileNameWithoutExtension(f), sub = "";
                try { var s = JsonUtility.FromJson<CompanyState>(File.ReadAllText(f)); line = s.company + (line == "autosave" ? "  (automatic)" : ""); sub = $"{NewSim().DateText(s.day)}, {Gui.Money(s.cash)}, {s.totalSold} cars sold{(s.version < 4 ? $", from M00{s.version}" : "")}"; } catch (Exception) { sub = "Unreadable file"; }
                var b = Gui.Action(d, "load", line + $"   <color=#9ea4b2>{sub}</color>", () => "Saved " + File.GetLastWriteTime(file).ToString("d MMMM yyyy HH:mm"), () => LoadFile(file), 680, 54); b.Root.transform.Pin(0.5f, 1, 0, -y, 680, 54); y += 62;
            }
            if (n == 0) Ui.Label(d, "No saved companies", 20, TextAnchor.MiddleCenter, Ui.Dim).Pin(0.5f, 0.5f, 0, 0, 500, 40);
        }

        // ------------------------------------------------------------ files

        static string SaveName(string company) { var s = new System.Text.StringBuilder(); foreach (char c in company) s.Append(char.IsLetterOrDigit(c) ? c : '_'); return s.ToString().Trim('_') is var r && r.Length > 0 && r != "autosave" ? r : "company"; }
        List<string> Saves()
        {
            var l = new List<string>(); try { if (Directory.Exists(SaveFolder)) l.AddRange(Directory.GetFiles(SaveFolder, "*.json")); } catch (Exception e) { Debug.LogWarning("[CarForge] saves not readable: " + e.Message); }
            l.Sort((a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a))); return l;
        }
        /// <summary>Written beside the old file first, so a failure cannot damage an existing save.</summary>
        public bool Write(string name)
        {
            string path = Path.Combine(SaveFolder, name + ".json"), temp = path + ".new";
            try { Directory.CreateDirectory(SaveFolder); KeepOld(path); File.WriteAllText(temp, JsonUtility.ToJson(Sim.Save())); if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path); return true; }
            catch (Exception e) { Debug.LogWarning("[CarForge] could not save: " + e.Message); Toast("The company could not be saved: " + e.Message); return false; }
        }
        /// <summary>A company saved by an earlier milestone is copied to "name_M001.json", "name_M002.json" or "name_M003.json" before anything can replace it. That version can still open the copy.</summary>
        static void KeepOld(string path)
        {
            if (!File.Exists(path)) return; string text = File.ReadAllText(path), tag = text.StartsWith("{\"version\":1,") ? "_M001" : text.StartsWith("{\"version\":2,") ? "_M002" : text.StartsWith("{\"version\":3,") ? "_M003" : null; string kept = path.Substring(0, path.Length - 5); if (tag == null || kept.Contains(tag)) return; string name = kept + tag + ".json"; for (int i = 2; File.Exists(name); i++) { if (File.ReadAllText(name) == text) return; name = $"{kept}{tag}_{i}.json"; } File.Copy(path, name);
        }
        /// <summary>Opens the inbox, at a message when one is given.</summary>
        public void OpenInbox(Memo m) { if (Playing) Memos.Open(m); }
        /// <summary>Goes to the line, station or page a message is about.</summary>
        public void Follow(Memo m)
        {
            m.read = true; CloseDialog(); if (!Enum.TryParse(m.page, out Page p)) return; Go(p); var line = Sim.Line.LineById(m.line); var s = Sim.Station(m.station); if (p == Page.Factory) { if (m.kind == "route" || m.kind == "welcome") Floor.SetPlanning(true); if (s != null) Floor.Select(s); else if (line != null) Floor.Select(line); }
        }
        public bool LoadFile(string path)
        {
            try { KeepOld(path); string text = File.ReadAllText(path); var s = NewSim(); s.Load(JsonUtility.FromJson<CompanyState>(text)); Sim = s; Enter(); Paused = true; Go(Page.Company); return true; }
            catch (Exception e) { Debug.LogWarning("[CarForge] could not load: " + e.Message); Toast("This company could not be loaded: " + e.Message); return false; }
        }

        // ------------------------------------------------------------ overlays

        void BuildOverlays()
        {
            menu = Ui.Node(UiRoot, "Menu"); menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one; menu.offsetMin = menu.offsetMax = Vector2.zero;
            var over = Ui.Canvas("Overlay", 30, true); guide = Ui.Box(over.transform, "Guide", new Color32(58, 52, 40, 250)).Pin(0, 0, 14, 14, 440, 112);
            toastBox = Ui.Box(over.transform, "Toast", new Color32(20, 22, 30, 250)).Pin(0.5f, 0, 60, 116, 960, 44); toastText = Ui.Label(toastBox, "", 18, TextAnchor.MiddleCenter).Pin(0.5f, 0.5f, 0, 0, 930, 44); toastBox.GetComponent<UnityEngine.UI.Image>().raycastTarget = false; toastBox.gameObject.SetActive(false);
            Memos = new Memos(this, over.transform); var top = Ui.Canvas("Tooltips", 50, true); Destroy(top.GetComponent<UnityEngine.UI.GraphicRaycaster>());
            tipBox = Ui.Box(top.transform, "Tooltip", new Color32(20, 22, 30, 252)).Pin(0, 0, 0, 0, 100, 40); tipText = Ui.Label(tipBox, "", 17, TextAnchor.UpperLeft).Pin(0, 1, 10, -8, 420, 200); tipBox.GetComponent<UnityEngine.UI.Image>().raycastTarget = false; tipBox.gameObject.SetActive(false);
        }
        public void Toast(string s) { toastText.text = s; toastUntil = Time.unscaledTime + 5; toastBox.gameObject.SetActive(true); }

        /// <summary>Small picture of a design, shared by all pages.</summary>
        public PixelSprite CarPicture(VehicleDefinition v, int density)
        {
            string key = v.Key + "|" + density; if (pictures.TryGetValue(key, out var s) && s.Alive) return s;
            if (pictures.Count > 260) { foreach (var p in pictures.Values) p.Release(); pictures.Clear(); foreach (var p in pages.Values) p.Refresh(); Design.Refresh(); }
            return pictures[key] = Content.VehicleOnce(v, AssemblyState.Finished, 180, ViewMode.Isometric, new SpriteStyle { Density = density });
        }
        public PixelSprite PartPicture(string module, int size)
        {
            string key = module + "#" + size; if (pictures.TryGetValue(key, out var s) && s.Alive) return s;
            return pictures[key] = Content.ModuleThumb(Content.Catalog.Get(module), Content.Catalog.FromPreset(Content.Catalog.Data.presets[0]), size);
        }

        /// <summary>Small picture of a kind of station.</summary>
        public PixelSprite StationPicture(string id, int size)
        {
            string key = id + "@" + size; if (pictures.TryGetValue(key, out var s) && s.Alive) return s; return pictures[key] = Content.StationThumb(Sim.StationDef(id), Content.Catalog.FromPreset(Content.Catalog.Data.presets[1]), size);
        }

        // ------------------------------------------------------------ introductory guidance

        string guideKey = "";
        (string icon, string text, Page page) NextStep()
        {
            var s = Sim.S; var own = Sim.Own; var ready = own.Find(m => m.status == ModelStatus.Ready); bool working = Sim.Line.InProgress > 0;
            if (own.Count == 0 && s.totalSold == 0) return ("design", "<b>1. Design your first motor car.</b> Start from the runabout, look at who would buy it, then approve it.", Page.Design);
            if (ready == null && s.totalSold == 0) return ("clock", $"<b>2. The {own[0].name} is being developed.</b> {Math.Ceiling(own[0].devLeft)} days left. Let the clock run.", Page.Company);
            if (s.totalBuilt == 0 && !working && ready != null && s.orders.Count == 0 && Sim.SetsInStore(ready) == 0) return ("crate", $"<b>3. Buy parts.</b> One or two sets for the {ready.name} will do; cash is short.", Page.Supplies);
            if (s.totalBuilt == 0) return Sim.Line.Lines.Exists(l => l.Sound) ? ("factory", $"<b>4. {s.founder} builds the first car by hand.</b> Watch it in the factory, or speed up the clock.", Page.Factory) : ("route", "<b>4. The garage needs a complete line.</b> In factory planning, draw a route to the doorway and put a craft bay on it.", Page.Factory);
            if (s.totalSold == 0) return ("market", "<b>5. The first car is for sale.</b> If nobody buys within two weeks, check the price in the market.", Page.Market);
            if (s.guideHired == 0) return ("people", "<b>6. Your first sale!</b> Turn on automatic parts under Supplies, then hire someone so the founder can leave the floor.", Page.People);
            if (s.hall == 0) return ("factory", $"<b>7. The garage is full.</b> Save for a workshop ({Gui.Money(Sim.HallCost(1))}) and buy it in factory planning.", Page.Factory);
            if (Sim.Line.Stations.FindAll(x => x.Def.id == "prep").Count == 0) return ("route", "<b>8. Split up the work.</b> Draw a second route to a doorway and put a frame shop, an assembly bay and a paint shop on it.", Page.Factory);
            if (s.techs.Count == 0 && s.project == "") return ("research", "<b>9. Look ahead.</b> Research opens better parts and methods. The founder can begin, an engineer does it faster.", Page.Research);
            if (s.outlets.FindAll(o => o.maker == 0).Count == 1) return ("world", "<b>10. Beyond the city.</b> An agency in another region finds new buyers. Look at carriage, duty and who already sells there.", Page.World);
            if (Sim.OfficeStaff == 0) return ("desk", "<b>11. More than a workshop.</b> Clerks, buyers, planners and salesmen each lift the whole company. Engage the first in the offices.", Page.Offices);
            if (s.hall >= 2 && s.engines.Count == 0) return ("engine", "<b>12. The heart of the car.</b> With an engineer the company can design an engine of its own, and later build it. Not needed, but it sets a maker apart.", Page.Engines);
            return ("star", "<b>13. The company is yours.</b> Give each line its own model, watch the rivals, and answer your messages. Close this note when you like.", Page.Market);
        }

        void UpdateGuide()
        {
            bool on = Playing && Current != Page.Menu && Current != Page.Design && !Sim.S.guideDone && !Paper.Open; if (guide.gameObject.activeSelf != on) guide.gameObject.SetActive(on); if (!on) return;
            var n = NextStep(); if (n.text == guideKey) return; guideKey = n.text; Ui.Clear(guide);
            var go = Ui.Button(guide, n.icon, () => "Show me", () => Go(NextStep().page), 64); go.Root.transform.Pin(0, 0.5f, 12, 0, 64, 64);
            Ui.Label(guide, n.text, 17).Pin(0, 0.5f, 90, 0, 310, 100); Ui.Button(guide, "quit", () => "Put the founder's notes away", () => Sim.S.guideDone = true, 26).Root.transform.Pin(1, 1, -4, -4, 26, 26);
        }

        // ------------------------------------------------------------ frame

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null && !Gui.Typing && Playing && Current != Page.Menu)
            {
                if (Paper.Open) { if (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Paper.Close(); }
                else
                {
                    Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };
                    if (kb.fKey.wasPressedThisFrame) Go(Page.Offices); if (kb.eKey.wasPressedThisFrame) Go(Page.Engines); if (kb.qKey.wasPressedThisFrame) Go(Page.Quality); if (kb.mKey.wasPressedThisFrame) { if (dialog != null) CloseDialog(); else OpenInbox(null); }
                    for (int i = 0; i < 10; i++) if (kb[keys[i]].wasPressedThisFrame) Go((Page)(i + 1));
                    if (kb.spaceKey.wasPressedThisFrame) { UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null); Paused = !Paused; }
                    if (kb.numpadPlusKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame) { Speed = Mathf.Min(8, Speed * 2); Paused = false; } if (kb.numpadMinusKey.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame) Speed = Mathf.Max(1, Speed / 2);
                    if (kb.escapeKey.wasPressedThisFrame && !(Current == Page.Factory && Floor.Cancel())) PauseMenu();
                }
            }
            if (kb != null && Current == Page.Menu && kb.escapeKey.wasPressedThisFrame) CloseDialog();
            if (kb != null && kb.f11Key.wasPressedThisFrame) { if (Screen.fullScreen) Screen.SetResolution(1600, 900, FullScreenMode.Windowed); else { var r = Screen.currentResolution; Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow); } }
            Paper.Tick(); bool run = Playing && !Paused && !Paper.Open && dialog == null && Current != Page.Menu;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); if (run) Sim.Advance(dt * Speed);
            WorldTip = null;
            if (Current == Page.Menu) DrawMenu(); else if (Current == Page.Design) Design.Tick(); else if (Current == Page.Offices) { Content.Powered = Sim.Knows("moving"); offices.Tick(); offices.Draw(run ? dt : 0); } else if (Current == Page.Engines) { engines.Tick(); engines.Draw(run ? dt : 0); } else { Floor.Tick(run ? dt * Mathf.Min(Speed, 3) : 0); PageOf(Current)?.Tick(); }
            if (Playing && Current != Page.Menu)
            {
                var s = Sim.S; dateText.text = Sim.Today; cashText.text = Gui.Money(s.cash); cashText.color = s.cash < 0 ? Ui.Bad : Ui.Ink; int rate = Paused ? 0 : Speed;
                for (int i = 0; i < 5; i++) speeds[i].On = rate == new[] { 0, 1, 2, 4, 8 }[i];
                bool unread = false; foreach (var n in s.news) if (!n.read) unread = true; newsButton.SetBadge(unread ? "alert" : null);
                if (s.bankrupt && dialog == null && !Paper.Open) Closed();
            }
            if (Playing) { int u = Sim.UnreadMemos; mailText.text = u > 99 ? "99" : u.ToString(); if (mailText.transform.parent.gameObject.activeSelf != u > 0) mailText.transform.parent.gameObject.SetActive(u > 0); } Memos.Tick(Playing && Current != Page.Menu && dialog == null && !Paper.Open);
            if (Playing) { string k = ""; foreach (var e in Affairs()) k += e.id; if (k != eraKey) { eraKey = k; } if (eraButton.Root.activeSelf != (k != "")) eraButton.Root.SetActive(k != ""); } sound.Tick(run);
            UpdateGuide(); UpdateTooltip(mouse); if (toastBox.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastBox.gameObject.SetActive(false);
        }

        void Closed()
        {
            var d = Dialog("The company has closed", 620, 330); Ui.Label(d, $"{Sim.S.company} traded for {Sim.Month} months, built {Sim.S.totalBuilt} cars and sold {Sim.S.totalSold}.\nIt could not pay its debts for {CompanySim.Overtime} days.", 19, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -80, 560, 90);
            Gui.Action(d, "home", "Main menu", () => "Start again or load an earlier company", () => { Playing = false; Go(Page.Menu); }, 260, 56).Root.transform.Pin(0.5f, 0, 0, 30, 260, 56);
        }

        /// <summary>The menu shows the actual catalogue cars turning on a stand.</summary>
        void DrawMenu()
        {
            menuTurn += Time.unscaledDeltaTime * 24; if (menuTurn > 360) { menuTurn -= 360; menuPick++; }
            var presets = Content.Catalog.Data.presets; float heading = Mathf.Round((135 + menuTurn) / 7.5f) * 7.5f; int pick = (menuPick + 3) % presets.Length; string key = pick + "|" + heading;
            if (key != menuKey || menuCar == null || !menuCar.Alive) { menuKey = key; menuCar?.Release(); menuCar = Content.VehicleOnce(Content.Catalog.FromPreset(presets[pick]), AssemblyState.Finished, heading, Content.View, Content.Style); }
            Stage.Centre = Content.View.Project(new Vector3(0, 0.8f, 0)) - new Vector2(330f * Screen.width / 1920 / Stage.Scale, 0); Stage.Begin();
            Stage.Draw(Design.Plinth(), new Vector3(0, -0.02f, 0)); Stage.Draw(menuCar, Vector3.zero); Stage.End(new Color(0.055f, 0.05f, 0.06f));
        }

        void UpdateTooltip(Mouse mouse)
        {
            string text = Tip.Current != null && Tip.Current.Text != null ? Tip.Current.Text() : Ui.PointerOverUi ? null : WorldTip; bool show = !string.IsNullOrEmpty(text);
            if (tipBox.gameObject.activeSelf != show) tipBox.gameObject.SetActive(show); if (!show) return;
            tipText.text = text; tipText.rectTransform.sizeDelta = new Vector2(420, 200); float w = Mathf.Min(tipText.preferredWidth, 420); tipText.rectTransform.sizeDelta = new Vector2(w + 2, 200); float h = tipText.preferredHeight; tipText.rectTransform.sizeDelta = new Vector2(w + 2, h); tipBox.sizeDelta = new Vector2(w + 24, h + 18);
            var canvas = (RectTransform)tipBox.parent; float k = canvas.rect.width / Screen.width;
            Vector2 p = Tip.Current != null && Tip.FromFocus || mouse == null ? (Tip.Current == null ? Vector2.zero : (Vector2)Tip.Current.transform.position * k + new Vector2(30, -20 - tipBox.sizeDelta.y)) : mouse.position.ReadValue() * k + new Vector2(18, -18 - tipBox.sizeDelta.y);
            p.x = Mathf.Clamp(p.x, 4, canvas.rect.width - tipBox.sizeDelta.x - 4); if (p.y < 4) p.y += tipBox.sizeDelta.y + 40; tipBox.anchoredPosition = p;
        }
    }

    /// <summary>Important news: a period newspaper spins into view. The clock waits until it has been read.</summary>
    public class Newspaper
    {
        readonly GameApp app; readonly Queue<NewsItem> queue = new Queue<NewsItem>(); readonly RectTransform root, paper; float t; PixelSprite picture;
        public bool Open => root.gameObject.activeSelf;
        static readonly Color Paper = new Color32(233, 222, 194, 255), Ink = new Color32(40, 34, 28, 255);

        public Newspaper(GameApp app)
        {
            this.app = app; var c = Ui.Canvas("Newspaper", 40, true); root = Ui.Node(c.transform, "News"); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.02f, 0.02f, 0.03f, 0.75f); root.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => { if (t > 0.5f) Close(); });
            paper = Ui.Node(root, "Paper").Pin(0.5f, 0.5f, 0, 0, 760, 930); root.gameObject.SetActive(false);
        }
        public void Queue(NewsItem n) => queue.Enqueue(n);
        public void Clear() { queue.Clear(); root.gameObject.SetActive(false); }
        public void Close() { root.gameObject.SetActive(false); }

        public void Tick()
        {
            if (!Open)
            {
                if (queue.Count == 0) return; var n = queue.Dequeue(); n.read = true; Sound.Say("press"); Ui.Clear(paper); picture?.Release(); picture = Page(app, paper, n, 760, 930);
                Ui.Label(paper, "Click to continue", 15, TextAnchor.LowerCenter, new Color32(120, 104, 84, 255)).Pin(0.5f, 0, 0, 14, 300, 20); t = 0; root.gameObject.SetActive(true);
            }
            t = Mathf.Min(1, t + Time.unscaledDeltaTime / 0.95f); float e = 1 - Mathf.Pow(1 - t, 3);
            paper.localScale = Vector3.one * Mathf.Lerp(0.04f, 1, e); paper.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(1080, 0, e) - 2.5f * e);
        }

        static string Masthead(string kind) => kind == "trouble" ? "The Motorist's Observer" : kind == "economy" || kind == "world" ? "The Financial Ledger" : "The County Courier";

        /// <summary>Lays out one front page; also used by the archive. The caller owns the returned picture.</summary>
        public static PixelSprite Page(GameApp app, RectTransform p, NewsItem n, float w, float h)
        {
            PixelSprite pic = null; var back = p.gameObject.GetComponent<UnityEngine.UI.Image>() ?? p.gameObject.AddComponent<UnityEngine.UI.Image>(); back.color = Paper; back.raycastTarget = false; float m = 40, iw = w - 2 * m, y = 26;
            UnityEngine.UI.Text T(string s, int size, float height, TextAnchor a, FontStyle st = FontStyle.Normal) { var l = Ui.Label(p, s, size, a, Ink); l.font = Gui.Serif; l.fontStyle = st; l.supportRichText = false; l.Pin(0, 1, m, -y, iw, height); return l; }
            void Rule(float thick) { Gui.Fill(p, m, -y, iw, thick, Ink); y += thick + 5; }
            Rule(2); T(Masthead(n.kind), (int)(w * 0.071f), w * 0.088f, TextAnchor.MiddleCenter, FontStyle.Bold); y += w * 0.09f; Rule(1); T(app.Sim.DateText(n.day), 17, 24, TextAnchor.MiddleLeft); T("Price one penny", 17, 24, TextAnchor.MiddleRight); y += 26; Rule(3); y += 8;
            var head = T(n.headline, (int)(w * 0.058f), 100, TextAnchor.UpperCenter, FontStyle.Bold); float hh = head.preferredHeight; head.rectTransform.sizeDelta = new Vector2(iw, hh); y += hh + 14;
            if (n.hasCar)
            {
                float ph = h * 0.38f; Gui.Fill(p, m, -y, iw, ph, Ink); Gui.Fill(p, m + 2, -y - 2, iw - 4, ph - 4, new Color32(204, 191, 160, 255)); Gui.Fill(p, m + 2, -y - ph * 0.62f, iw - 4, ph * 0.38f - 2, new Color32(182, 168, 138, 255));
                pic = app.Content.VehicleOnce(n.car, AssemblyState.Finished, 180, ViewMode.Isometric, new SpriteStyle { Density = 48, Saturation = 0, Contrast = 1.25f, Steps = 7, Dither = 0.6f });
                var i = Ui.Picture(p, pic.Color); i.color = new Color(1, 0.94f, 0.82f); float k = Mathf.Min((iw - 30) / pic.Width, (ph - 20) / pic.Height); if (k > 1) k = Mathf.Floor(k * 2) / 2; i.Pin(0, 1, m + (iw - pic.Width * k) / 2, -y - (ph - pic.Height * k) / 2, pic.Width * k, pic.Height * k);
                y += ph + 6; T(n.caption, 16, 24, TextAnchor.MiddleCenter, FontStyle.Italic); y += 34;
            }
            else { Rule(1); y += 6; }
            var b = T(n.body, (int)(w * 0.032f), h - y - 40, TextAnchor.UpperLeft); b.lineSpacing = 1.15f; y += b.preferredHeight + 18;
            var ads = string.IsNullOrEmpty(n.extra) ? new string[0] : n.extra.TrimEnd('\n').Split('\n'); int rows = Mathf.Min(ads.Length, Mathf.FloorToInt((h - y - 74) / 24)); // what buyers could choose from on that day
            if (rows > 0) { Rule(1); T("Motor cars now offered", 18, 26, TextAnchor.MiddleCenter, FontStyle.Bold); y += 30; for (int i = 0; i < rows; i++) { var cut = ads[i].Split('\t'); T(cut[0], 17, 24, TextAnchor.MiddleLeft); T(cut[cut.Length - 1], 17, 24, TextAnchor.MiddleRight); y += 24; } }
            return pic;
        }
    }
}
