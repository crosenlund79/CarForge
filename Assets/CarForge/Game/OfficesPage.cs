using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    /// <summary>
    /// The offices behind the works as a cutaway: one room for each department, a desk for every post, and the people who
    /// really are on the payroll. Beside it, what each department has to do and whether it copes.
    /// </summary>
    public class OfficesPage : PageView
    {
        public OfficesPage(GameApp app) : base(app, "Offices", false) { BuildLabels(); }
        class RoomPlan { public DeptDef Dept; public float X, W; public int Desks; public RectTransform Label; public UnityEngine.UI.Text Text; public UnityEngine.UI.RawImage Icon; }
        readonly List<RoomPlan> rooms = new List<RoomPlan>(); RectTransform labels; float anim; Worker leaving; float until; string open = "";
        static readonly Dictionary<string, string[]> Desk = new Dictionary<string, string[]> { ["admin"] = new[] { "of_typist", "of_desk" }, ["engineer"] = new[] { "of_board" }, ["planner"] = new[] { "of_desk", "of_phone" }, ["sales"] = new[] { "of_phone", "of_typist" }, ["buyer"] = new[] { "of_phone", "of_desk" } };
        static readonly Dictionary<string, string[]> Back = new Dictionary<string, string[]> { ["admin"] = new[] { "of_safe", "of_books", "of_files", "of_files", "of_books" }, ["engineer"] = new[] { "of_books", "of_plan", "of_files", "of_books" }, ["planner"] = new[] { "of_plan", "of_files", "of_plan" }, ["sales"] = new[] { "of_books", "of_plant", "of_plan", "of_files" }, ["buyer"] = new[] { "of_files", "of_plan", "of_files", "of_books" } };

        protected override string Key() { string k = S.office + "|" + S.hall + "|" + open + "|" + S.engineers.Count + "|" + S.books.Count + "|" + S.founderResearch + Sim.Founder.station; foreach (var w in S.workers) if (CompanySim.InOffice(w)) k += "," + w.id; return k; }
        void BuildLabels() { labels = Ui.Node(Root, "Rooms"); labels.SetAsFirstSibling(); labels.anchorMin = labels.anchorMax = labels.pivot = Vector2.zero; }

        // ------------------------------------------------------------ the rooms

        /// <summary>Shares the floor among the departments: everybody employed has a desk, the free ones are spread by the work that waits.</summary>
        void Arrange()
        {
            var o = Sim.Office; var d = Sim.Data.departments; var desks = new int[d.Length]; int left = o.desks; for (int i = 0; i < d.Length; i++) { desks[i] = Sim.StaffOf(d[i].id).Count; left -= desks[i]; }
            while (left-- > 0) { int best = 0; float most = float.MinValue; for (int i = 0; i < d.Length; i++) { float need = Sim.Load(d[i].id) + 0.6f - desks[i]; if (need > most) { most = need; best = i; } } desks[best]++; }
            float width = o.width * 2, sum = 0; for (int i = 0; i < d.Length; i++) sum += Weight(desks[i]); float x = 0; foreach (var r in rooms) if (r.Label != null) UnityEngine.Object.Destroy(r.Label.gameObject); rooms.Clear();
            for (int i = 0; i < d.Length; i++) { if (o.desks < 6 && desks[i] == 0) { sum -= Weight(0); } }
            for (int i = 0; i < d.Length; i++)
            {
                if (o.desks < 6 && desks[i] == 0) continue; float w = width * Weight(desks[i]) / sum; var r = new RoomPlan { Dept = d[i], X = x, W = w, Desks = desks[i] }; x += w; rooms.Add(r);
                r.Label = Ui.Box(labels, "Room").Pin(0, 0, 0, 0, 190, 34); r.Label.pivot = new Vector2(0.5f, 0); r.Icon = Ui.Picture(r.Label, Icons.Get(r.Dept.icon)); r.Icon.Pin(0, 0.5f, 6, 0, 24, 24); r.Text = Ui.Label(r.Label, r.Dept.name, 14).Pin(0, 0.5f, 36, 0, 150, 30); r.Label.GetComponent<UnityEngine.UI.Image>().raycastTarget = false; float need = r.Text.preferredWidth; r.Text.rectTransform.sizeDelta = new Vector2(need + 4, 30); r.Label.sizeDelta = new Vector2(need + 48, 34);
            }
        }
        static float Weight(int desks) => 1.6f + Mathf.Sqrt(desks) * 1.25f;

        public override void Tick() { base.Tick(); }

        /// <summary>Draws the cutaway behind the page.</summary>
        public void Draw(float dt)
        {
            anim += dt; var c = App.Content; var o = Sim.Office; float w = o.width * 2, d = o.depth * 2; if (rooms.Count == 0) Arrange(); var stage = App.Stage; var size = (w + d) * 0.7072f; float room = Screen.width * 0.60f; stage.Zoom = Mathf.Clamp(Mathf.Floor(room / (size * GameApp.FactoryDensity) * 2) / 2, 1, 5);
            stage.Centre = c.View.Project(new Vector3(w / 2, 0.8f, d / 2)) + new Vector2(Screen.width * 0.178f / stage.Scale, 10 / stage.Scale); stage.Begin(); stage.Draw(c.Hall(o.width, o.depth, "wood", new List<int>()), Vector3.zero); bool board = S.founderResearch && Sim.Founder.station == 0, desk = Sim.FounderInOffice; float k = ((RectTransform)App.UiRoot).rect.width / Screen.width;
            for (int n = 0; n < rooms.Count; n++)
            {
                var r = rooms[n]; if (n > 0) for (float z = d - 2.1f; z > d * 0.42f; z -= 4) Prop("of_wall", r.X, z, 0); var staff = Sim.StaffOf(r.Dept.id);
                bool boss = r.Dept.id == "engineer" ? board : r.Dept.id == "admin" && desk; int posts = r.Desks + (boss ? 1 : 0), across = Mathf.Max(1, Mathf.FloorToInt((r.W - 0.5f) / 2.15f)); float gap = (r.W - 0.3f) / across; int rows = Mathf.Max(1, Mathf.FloorToInt((d - 2.2f) / 2.5f)); var kinds = Desk[r.Dept.id];
                float bx = r.X + 0.5f; foreach (var p in Back[r.Dept.id]) { var i = c.PropInfo(p); if (bx + i.w > r.X + r.W - 0.25f) break; Prop(p, bx + i.w / 2, d - 0.35f - i.d / 2, 0); bx += i.w + 0.35f; }
                int placed = 0; for (int row = 0; row < rows && placed < posts; row++) for (int col = 0; col < across && placed < posts; col++)
                {
                    float x = r.X + 0.15f + gap * (col + 0.5f), z = d - 2.75f - row * 2.5f; Prop(kinds[placed % kinds.Length], x, z, 0); bool founder = boss && placed == 0; int who = placed - (boss ? 1 : 0); if (founder || who < staff.Count) Person(x, z, founder, placed + n * 3); placed++;
                }
                float free = d - 2.75f - Mathf.CeilToInt((float)posts / across) * 2.5f; if (free > 0.2f) { if (r.Dept.id == "sales") Prop("of_counter", r.X + r.W / 2, free, 0); else if (r.Dept.id == "buyer") Prop("of_parcels", r.X + r.W / 2, free, 0); else if (r.Dept.id == "engineer") Prop("of_model", r.X + r.W / 2, free, 0); else Prop("of_plant", r.X + 0.7f, free, 0); }
                var at = stage.WorldToScreen(new Vector3(r.X + r.W / 2, 4.9f, d)) * k; r.Label.anchoredPosition = at + new Vector2(0, 4);
            }
            stage.End(new Color(0.045f, 0.045f, 0.055f));
            void Prop(string id, float x, float z, int turn) => stage.Draw(c.Prop(id, turn), new Vector3(x, 0, z));
            void Person(float x, float z, bool founder, int i) { bool busy = Mathf.Repeat(anim * 0.11f + i * 0.37f, 1) > 0.3f; stage.Draw(c.Worker(0, busy ? (int)(anim * 3 + i) & 3 : 0, founder), new Vector3(x, 0, z - 0.95f)); }
        }

        // ------------------------------------------------------------ what the departments do

        protected override void Build()
        {
            Arrange(); float x = 1010, y = 0; var o = Sim.Office; var head = Card(x, y, 550, 104); Text(head, 18, 8, 330, 30, o.name, 20); Live(head, 18, 38, 330, 24, () => $"{Sim.OfficeStaff} of {Sim.Desks} desks taken", 16, TextAnchor.MiddleLeft, Ui.Dim); Text(head, 18, 62, 340, 34, o.tip, 13, TextAnchor.UpperLeft, Ui.Dim);
            if (S.office + 1 < Sim.Data.offices.Length) { var next = Sim.Data.offices[S.office + 1]; var b = Do(head, 352, 22, 184, "home", $"{next.name}\n{Gui.Money(Sim.OfficeCost(S.office + 1))}", () => $"<b>{next.name}</b>\n{next.tip}\nRoom for {next.desks} instead of {Sim.Desks}", () => Try(Sim.ExpandOffice(), $"Welcome to the new {next.name.ToLowerInvariant()}"), 60); b.Label.fontSize = 14; b.Label.color = S.cash >= Sim.OfficeCost(S.office + 1) ? Ui.Ink : Ui.Bad; }
            y = 114; foreach (var dep in Sim.Data.departments)
            {
                var d = dep; var c = Card(x, y, 550, 142); y += 149; var staff = Sim.StaffOf(d.id); Ui.Picture(c, Icons.Get(d.icon)).Pin(0, 1, 14, -10, 34, 34); var t = Text(c, 58, 6, 250, 28, d.name, 18); Hover(t, () => d.tip);
                bool founder = d.id == "engineer" ? S.founderResearch && Sim.Founder.station == 0 : d.id == "admin" && Sim.FounderInOffice; Live(c, 300, 6, 236, 28, () => { float l = Sim.Load(d.id); return l <= 0.01f ? "Nothing to do" : $"Work for {l:0.0}, done by {Sim.Capacity(d.id):0.0}"; }, 14, TextAnchor.MiddleRight, Ui.Dim);
                var track = Ui.Node(c, "Cover").Pin(0, 1, 58, -37, 478, 12); track.gameObject.AddComponent<UnityEngine.UI.Image>().color = Gui.Dark; var fill = Gui.Fill(track, 0, 0, 1, 12, Ui.Good); Hover(track, () => $"<b>{Sim.Cover(d.id) * 100:0} % of the work gets done</b>\nThe work grows with the company. Skilled people do more of it");
                Live(c, 58, 52, 478, 40, () => { float v = Sim.Cover(d.id); fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(1, 478 * v), 12); fill.color = v < 0.5f ? (Color)new Color32(214, 140, 60, 255) : Ui.Good; return Sim.EffectText(d.id); }, 14);
                float px = 58; int shown = 0; if (founder) { var f = Ui.Picture(c, Icons.Get("star")); f.Pin(0, 1, px, -98, 32, 32); Hover(f, () => $"{S.founder} works here"); px += 36; }
                foreach (var w in staff) { if (shown++ > 5) { Text(c, px, 98, 50, 32, $"+{staff.Count - 6}", 16); break; } var who = w; Icon(c, px, 98, "worker", () => $"<b>{who.name}</b>, {d.role.ToLowerInvariant()}\nSkill {who.skill * 100:0}, {Gui.Money(Sim.Pay(who))} a month\n<color=#9ea4b2>Click twice to dismiss. Two weeks' wages are due</color>", () => { if (leaving != who || Time.unscaledTime > until) { leaving = who; until = Time.unscaledTime + 5; App.Toast($"Dismiss {who.name} and pay {Gui.Money(Sim.Pay(who) * 0.5)}? Click again to confirm"); } else Try(Sim.Dismiss(who), $"{who.name} has left"); }, 34); px += 38; }
                Worker best = null; foreach (var w in S.engineers) if (CompanySim.RoleOf(w) == d.id && (best == null || w.skill > best.skill)) best = w;
                if (d.id == "engineer") Icon(c, 304, 98, "research", () => "Research", () => App.Go(Page.Research), 34);
                if (best == null) Text(c, 346, 98, 190, 34, "Nobody is looking for this post", 13, TextAnchor.MiddleRight, Ui.Dim); else { var b = Do(c, 346, 96, 190, "plus", $"{d.role}, {Gui.Money(Sim.Pay(best))}", () => $"Engage <b>{best.name}</b>\nSkill {best.skill * 100:0}, {Gui.Money(Sim.Pay(best))} a month\nNew people apply every month", () => Try(Sim.HireStaff(best), $"{best.name} joins {d.name.ToLowerInvariant()}"), 38); b.Label.fontSize = 14; b.Enabled = Sim.OfficeStaff < Sim.Desks; }
            }
        }
    }
}
