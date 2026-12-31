using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace CarForge.Lab
{
    /// <summary>Hover and keyboard-focus tooltip source. Text is evaluated when shown, so it is always current.</summary>
    public class Tip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public Func<string> Text;
        public static Tip Current;
        public static bool FromFocus;
        public void OnPointerEnter(PointerEventData e) { Current = this; FromFocus = false; }
        public void OnPointerExit(PointerEventData e) { if (Current == this) Current = null; }
        public void OnSelect(BaseEventData e) { if (!(e is PointerEventData)) { Current = this; FromFocus = true; } }
        public void OnDeselect(BaseEventData e) { if (Current == this && FromFocus) Current = null; }
        void OnDisable() { if (Current == this) Current = null; }
    }

    /// <summary>Icon button with selectable frame, optional badge and picture.</summary>
    public class IconButton
    {
        public GameObject Root; public UnityEngine.UI.Image Frame; public UnityEngine.UI.RawImage Picture, Badge; public UnityEngine.UI.Button Button; public UnityEngine.UI.Text Label;
        public bool On { set => Frame.color = value ? Ui.Accent : Ui.Raised; }
        public bool Enabled { set { Button.interactable = value; Picture.color = value ? Color.white : new Color(1, 1, 1, 0.3f); } }
        public void SetBadge(string icon) { Badge.gameObject.SetActive(icon != null); if (icon != null) Badge.texture = Icons.Get(icon); }

        /// <summary>Shows a generated sprite at the largest scale that fits, integer when possible.</summary>
        public void SetPicture(Texture t, float w, float h, float box)
        {
            Picture.texture = t; Picture.enabled = t != null;
            float s = box / Mathf.Max(w, h);
            if (s >= 1) s = Mathf.Floor(s);
            Picture.rectTransform.sizeDelta = new Vector2(w * s, h * s);
        }
    }

    /// <summary>Small uGUI factory. Everything is built in code so there are no prefabs or imported UI assets.</summary>
    public static class Ui
    {
        public static Action Clicked; // the game attaches its click sound here
        public static readonly Color Panel = new Color32(38, 41, 52, 245), Raised = new Color32(66, 72, 88, 255), Accent = new Color32(226, 146, 56, 255),
            Ink = new Color32(236, 232, 220, 255), Dim = new Color32(158, 164, 178, 255), Bad = new Color32(236, 104, 88, 255), Good = new Color32(120, 205, 130, 255);
        static Font font; static Sprite frame;

        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Sprite FrameSprite
        {
            get
            {
                if (frame != null) return frame;
                const int n = 12; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    int e = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                    bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                    float v = e == 0 ? 0.30f : e == 1 ? (y > n / 2 || x == 1 ? 1.0f : 0.62f) : 0.84f;
                    t.SetPixel(x, y, corner ? Color.clear : new Color(v, v, v, 1));
                }
                t.Apply();
                return frame = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * 0.5f, 50, 0, SpriteMeshType.FullRect, Vector4.one * 3);
            }
        }

        public static Canvas Canvas(string name, int order, bool scaled)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            if (scaled)
            {
                var s = go.GetComponent<UnityEngine.UI.CanvasScaler>();
                s.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 0.5f;
            }
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static RectTransform Node(Transform parent, string name, params Type[] types)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            foreach (var t in types) go.AddComponent(t);
            return (RectTransform)go.transform;
        }

        /// <summary>Anchors and pivots an element to one point of its parent (0..1) with an offset.</summary>
        public static T Pin<T>(this T c, float ax, float ay, float x, float y, float w, float h) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
            return c;
        }

        public static RectTransform Box(Transform parent, string name, Color? color = null)
        {
            var r = Node(parent, name); var i = r.gameObject.AddComponent<UnityEngine.UI.Image>();
            i.sprite = FrameSprite; i.type = UnityEngine.UI.Image.Type.Sliced; i.color = color ?? Panel; i.pixelsPerUnitMultiplier = 0.5f;
            return r;
        }

        public static UnityEngine.UI.Text Label(Transform parent, string text, int size = 18, TextAnchor align = TextAnchor.MiddleLeft, Color? color = null)
        {
            var t = Node(parent, "Label").gameObject.AddComponent<UnityEngine.UI.Text>();
            t.font = Font; t.fontSize = size; t.text = text; t.alignment = align; t.color = color ?? Ink; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static UnityEngine.UI.RawImage Picture(Transform parent, Texture tex)
        {
            var i = Node(parent, "Picture").gameObject.AddComponent<UnityEngine.UI.RawImage>();
            i.texture = tex; i.raycastTarget = false;
            return i;
        }

        public static Tip Tooltip(Component c, Func<string> text)
        {
            var t = c.gameObject.GetComponent<Tip>() ?? c.gameObject.AddComponent<Tip>();
            t.Text = text;
            return t;
        }

        public static IconButton Button(Transform parent, string icon, Func<string> tip, Action click, float size = 52)
        {
            var root = Box(parent, "Button_" + icon, Raised);
            root.sizeDelta = new Vector2(size, size);
            var b = root.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = b.colors; colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f); colors.normalColor = new Color(0.9f, 0.9f, 0.9f); colors.selectedColor = new Color(1.1f, 1.1f, 1.1f); colors.disabledColor = new Color(0.55f, 0.55f, 0.55f); colors.fadeDuration = 0.05f;
            b.colors = colors;
            b.onClick.AddListener(() => { Clicked?.Invoke(); click(); });
            var pic = Picture(root, icon == null ? null : Icons.Get(icon)); pic.enabled = icon != null; float s = size >= 72 ? 48 : size >= 44 ? 36 : 24;
            pic.Pin(0.5f, 0.5f, 0, 0, s, s);
            var badge = Picture(root, null); badge.Pin(1, 0, -4, 4, 24, 24); badge.gameObject.SetActive(false);
            Tooltip(root, tip);
            return new IconButton { Root = root.gameObject, Frame = root.GetComponent<UnityEngine.UI.Image>(), Picture = pic, Badge = badge, Button = b };
        }

        public static UnityEngine.UI.Slider Slider(Transform parent, float min, float max, bool whole, float value, Action<float> changed)
        {
            var root = Node(parent, "Slider"); var s = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            var back = Box(root, "Track", new Color32(24, 26, 34, 255)); back.anchorMin = new Vector2(0, 0.35f); back.anchorMax = new Vector2(1, 0.65f); back.sizeDelta = Vector2.zero;
            var area = Node(root, "Area"); area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.offsetMin = new Vector2(6, 0); area.offsetMax = new Vector2(-6, 0);
            var knob = Box(area, "Knob", Accent); knob.sizeDelta = new Vector2(12, 0);
            s.targetGraphic = knob.GetComponent<UnityEngine.UI.Image>(); s.handleRect = knob; s.minValue = min; s.maxValue = max; s.wholeNumbers = whole;
            s.SetValueWithoutNotify(value);
            s.onValueChanged.AddListener(v => changed(v));
            return s;
        }

        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { t.GetChild(i).gameObject.SetActive(false); UnityEngine.Object.Destroy(t.GetChild(i).gameObject); } }
        public static bool PointerOverUi => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
