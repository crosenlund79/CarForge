using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CarForge.Game
{
    /// <summary>Small additions to the shared UI factory for text-carrying controls.</summary>
    public static class Gui
    {
        public static readonly Color[] Maker = { new Color32(0xD0, 0x7A, 0x22, 255), new Color32(0x3F, 0x8F, 0xD6, 255), new Color32(0xC0, 0x65, 0xA8, 255), new Color32(0x8A, 0x9A, 0x2C, 255), new Color32(0x7C, 0x74, 0xE6, 255), new Color32(0x1F, 0xA6, 0xA0, 255) }; // fixed per company
        public static readonly Color Nobody = new Color32(92, 97, 112, 255), Dark = new Color32(26, 28, 37, 255);
        static Font serif;
        public static Font Serif => serif != null ? serif : serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Liberation Serif", "DejaVu Serif" }, 32) ?? Ui.Font;

        public static string Money(double v) => v < -0.5 ? $"-${-v:N0}" : $"${v:N0}";
        public static string Signed(double v) => v < -0.5 ? $"<color=#ec6858>-${-v:N0}</color>" : v > 0.5 ? $"<color=#78cd82>+${v:N0}</color>" : "$0";

        /// <summary>Button with an icon and a short label, for decisions that need words.</summary>
        public static IconButton Action(Transform parent, string icon, string label, Func<string> tip, Action click, float w, float h = 44)
        {
            var b = Ui.Button(parent, icon, tip, click, h); ((RectTransform)b.Root.transform).sizeDelta = new Vector2(w, h);
            float s = icon == null ? 0 : 28; if (icon != null) b.Picture.Pin(0, 0.5f, 10, 0, s, s); else b.Picture.enabled = false;
            b.Label = Ui.Label(b.Root.transform, label, 17, icon == null ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft).Pin(0, 0.5f, icon == null ? 4 : 46, 0, w - (icon == null ? 8 : 52), h);
            return b;
        }

        public static UnityEngine.UI.InputField Input(Transform parent, string value, string hint, Action<string> changed, int max = 24)
        {
            var box = Ui.Box(parent, "Input", new Color32(24, 26, 34, 255)); var f = box.gameObject.AddComponent<UnityEngine.UI.InputField>();
            var text = Ui.Label(box, "", 19); Stretch(text.rectTransform); text.supportRichText = false; var h = Ui.Label(box, hint, 19, TextAnchor.MiddleLeft, Ui.Dim); Stretch(h.rectTransform);
            f.textComponent = text; f.placeholder = h; f.characterLimit = max; f.SetTextWithoutNotify(value); f.targetGraphic = box.GetComponent<UnityEngine.UI.Image>(); f.customCaretColor = true; f.caretColor = Ui.Ink; f.caretWidth = 2;
            f.onValueChanged.AddListener(v => changed(v)); return f;
        }
        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(12, 2); r.offsetMax = new Vector2(-12, -2); }

        public static UnityEngine.UI.Image Fill(Transform parent, float x, float y, float w, float h, Color c)
        {
            var i = Ui.Node(parent, "Fill").gameObject.AddComponent<UnityEngine.UI.Image>(); i.color = c; i.raycastTarget = false; return i.Pin(0, 1, x, y, w, h);
        }

        /// <summary>Icon, track and value on a 0 to 1 scale.</summary>
        public static void Meter(Transform parent, float x, float y, float w, string icon, string tip, float value, string text = null, float mark = -1)
        {
            var row = Ui.Node(parent, "Meter").Pin(0, 1, x, y, w, 26); row.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear; Ui.Tooltip(row, () => tip);
            Ui.Picture(row, Icons.Get(icon)).Pin(0, 0.5f, 0, 0, 24, 24); float tw = w - 32 - 58; Fill(row, 32, -8, tw, 10, Dark);
            Fill(row, 32, -8, tw * Mathf.Clamp01(value), 10, value < 0.35f ? (Color)new Color32(198, 120, 92, 255) : value < 0.65f ? (Color)new Color32(176, 178, 186, 255) : Ui.Good);
            if (mark >= 0) Fill(row, 31 + tw * Mathf.Clamp01(mark), -5, 2, 16, Ui.Ink);
            Ui.Label(row, text ?? $"{value * 100:0}", 16, TextAnchor.MiddleRight).Pin(1, 0.5f, 0, 0, 56, 26);
        }

        static readonly Dictionary<string, Vector2> scrolled = new Dictionary<string, Vector2>();
        /// <summary>A window on something larger, moved with the wheel or by dragging. It stays where it was when the page is rebuilt.</summary>
        public static RectTransform Scroll(Transform parent, string id, float x, float y, float w, float h, Vector2 size, bool across = false)
        {
            var view = Ui.Node(parent, "Scroll").Pin(0, 1, x, -y, w, h); view.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.001f); view.gameObject.AddComponent<UnityEngine.UI.RectMask2D>(); var body = Ui.Node(view, "Content").Pin(0, 1, 0, 0, size.x, size.y);
            var s = view.gameObject.AddComponent<UnityEngine.UI.ScrollRect>(); s.viewport = view; s.content = body; s.horizontal = across; s.vertical = !across; s.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped; s.scrollSensitivity = across ? -60 : 45; s.inertia = false; float room = across ? size.x - w : size.y - h; if (room <= 1) { s.enabled = false; return body; }
            var track = Fill(view, across ? 0 : w - 5, across ? -h + 5 : 0, across ? w : 5, across ? 5 : h, Dark); float len = across ? w * w / size.x : h * h / size.y; var knob = Fill(track.transform, 0, 0, across ? len : 5, across ? 5 : len, Ui.Dim); void Place() { scrolled[id] = body.anchoredPosition; float p = Mathf.Clamp01((across ? -body.anchoredPosition.x : body.anchoredPosition.y) / room); knob.rectTransform.anchoredPosition = across ? new Vector2(p * (w - len), 0) : new Vector2(0, -p * (h - len)); }
            if (scrolled.TryGetValue(id, out var at)) body.anchoredPosition = across ? new Vector2(Mathf.Clamp(at.x, -room, 0), 0) : new Vector2(0, Mathf.Clamp(at.y, 0, room)); Place(); s.onValueChanged.AddListener(_ => Place()); return body;
        }

        public static bool Typing { get { var o = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject; return o != null && o.GetComponent<UnityEngine.UI.InputField>() is UnityEngine.UI.InputField f && f.isFocused; } }
    }

    /// <summary>
    /// One full-screen management page. The layout is rebuilt only when its key changes; numbers refresh in place, so
    /// buttons and tooltips stay put while time runs.
    /// </summary>
    public abstract class PageView
    {
        protected readonly GameApp App; protected readonly RectTransform Root, Body;
        protected CompanySim Sim => App.Sim; protected CompanyState S => App.Sim.S;
        readonly List<(UnityEngine.UI.Text text, Func<string> value)> live = new List<(UnityEngine.UI.Text, Func<string>)>();
        string key; float next; bool shown;
        public const float W = 1560, H = 860;

        protected PageView(GameApp app, string name, bool shade = true)
        {
            App = app; Root = Ui.Node(app.UiRoot, name); Root.anchorMin = Vector2.zero; Root.anchorMax = Vector2.one; Root.offsetMin = Vector2.zero; Root.offsetMax = new Vector2(0, -68);
            if (shade) { var i = Root.gameObject.AddComponent<UnityEngine.UI.Image>(); i.color = new Color(0.05f, 0.055f, 0.08f, 0.82f); }
            Body = Ui.Node(Root, "Body").Pin(0.5f, 1, 0, -14, W, H); Root.gameObject.SetActive(false);
        }

        protected abstract string Key(); protected abstract void Build();
        public virtual void Show(bool on) { Root.gameObject.SetActive(on); if (on && !shown) Refresh(); shown = on; }
        public void Refresh() { key = null; next = 0; }
        public virtual void Tick()
        {
            if (Time.unscaledTime < next && key != null) return; next = Time.unscaledTime + 0.2f;
            string k = Key(); bool held = Mouse.current != null && Mouse.current.leftButton.isPressed;
            if (k != key && (key == null || !held)) { key = k; live.Clear(); Ui.Clear(Body); Build(); }
            foreach (var l in live) if (l.text != null) { var v = l.value(); if (l.text.text != v) l.text.text = v; }
        }

        protected RectTransform Card(float x, float y, float w, float h, string title = null, Transform on = null)
        {
            var c = Ui.Box(on != null ? on : Body, "Card").Pin(0, 1, x, -y, w, h); if (title != null) Ui.Label(c, title, 20, TextAnchor.MiddleLeft).Pin(0, 1, 18, -10, w - 36, 28); return c;
        }
        protected UnityEngine.UI.Text Text(Transform p, float x, float y, float w, float h, string s, int size = 17, TextAnchor a = TextAnchor.MiddleLeft, Color? c = null) => Ui.Label(p, s, size, a, c).Pin(0, 1, x, -y, w, h);
        protected UnityEngine.UI.Text Live(Transform p, float x, float y, float w, float h, Func<string> f, int size = 17, TextAnchor a = TextAnchor.MiddleLeft, Color? c = null) { var t = Text(p, x, y, w, h, f(), size, a, c); live.Add((t, f)); return t; }
        protected IconButton Icon(Transform p, float x, float y, string icon, Func<string> tip, Action act, float size = 40) { var b = Ui.Button(p, icon, tip, act, size); b.Root.transform.Pin(0, 1, x, -y, size, size); return b; }
        protected IconButton Do(Transform p, float x, float y, float w, string icon, string label, Func<string> tip, Action act, float h = 44) { var b = Gui.Action(p, icon, label, tip, act, w, h); b.Root.transform.Pin(0, 1, x, -y, w, h); return b; }
        /// <summary>Runs a company command and shows its reason when it was refused.</summary>
        protected void Try(string problem, string done = null) { if (problem != null) App.Toast(problem); else { if (done != null) App.Toast(done); Refresh(); } }
        protected UnityEngine.UI.RawImage Car(Transform p, float x, float y, float w, float h, VehicleDefinition v, int density = 26)
        {
            var s = App.CarPicture(v, density); var i = Ui.Picture(p, s.Color); float k = Mathf.Min(w / s.Width, h / s.Height); if (k > 1) k = Mathf.Floor(k); i.Pin(0, 1, x + (w - s.Width * k) / 2, -y - (h - s.Height * k) / 2, s.Width * k, s.Height * k); return i;
        }
        protected void Hover(Component c, Func<string> tip) { if (c.GetComponent<UnityEngine.UI.Graphic>() == null) c.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear; c.GetComponent<UnityEngine.UI.Graphic>().raycastTarget = true; Ui.Tooltip(c, tip); }
    }
}
