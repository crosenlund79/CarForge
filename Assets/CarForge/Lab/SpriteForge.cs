using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarForge.Lab
{
    [Serializable] public class MaterialDef { public string name, hex; public int kind; public float priority = 1, gloss, noise; }
    [Serializable] class MaterialFile { public MaterialDef[] materials; }

    /// <summary>Surface table shared by all generated art. Index = the value stored in mesh vertices.</summary>
    public class Palette
    {
        public const int Max = 48;
        public readonly Vector4[] Color = new Vector4[Max], Props = new Vector4[Max];
        readonly Dictionary<string, int> index;

        public Palette(MaterialDef[] defs)
        {
            index = new Dictionary<string, int>();
            for (int i = 0; i < defs.Length && i < Max; i++)
            {
                index[defs[i].name] = i;
                Color[i] = Hex(defs[i].hex);
                Props[i] = new Vector4(defs[i].kind, defs[i].priority, defs[i].gloss, defs[i].noise);
            }
        }
        Palette(Palette p) { index = p.index; Color = (Vector4[])p.Color.Clone(); Props = (Vector4[])p.Props.Clone(); }

        public Palette Clone() => new Palette(this);
        public int Index(string name) => index.TryGetValue(name, out int i) ? i : throw new FormatException($"unknown material '{name}'");
        public void Set(string name, Color c, int? kind = null)
        {
            int i = Index(name); Color[i] = c;
            if (kind.HasValue) Props[i].x = kind.Value;
        }
        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : UnityEngine.Color.magenta;
    }

    /// <summary>Fixed camera angle. Vehicles and stations turn; the camera and light never do.</summary>
    public class ViewMode
    {
        public string Name; public float Yaw, Pitch;
        public Vector3 Right, Up, Forward;
        public ViewMode(string name, float yaw, float pitch)
        {
            Name = name; Yaw = yaw; Pitch = pitch;
            var q = Quaternion.Euler(pitch, yaw, 0);
            Right = q * Vector3.right; Up = q * Vector3.up; Forward = q * Vector3.forward;
        }
        public static ViewMode Isometric => new ViewMode("Isometric", 45, 30); // exact 2:1 pixel slope
        public static ViewMode TopDown => new ViewMode("Angled top-down", 0, 50);
        public Vector2 Project(Vector3 p) => new Vector2(Vector3.Dot(p, Right), Vector3.Dot(p, Up));
        /// <summary>Point on the ground (y = 0) seen at the given view-plane position.</summary>
        public Vector3 Unproject(Vector2 v)
        {
            var o = Right * v.x + Up * v.y;
            return o - Forward * (o.y / Forward.y);
        }
        public string Key => $"{Yaw:0.#}/{Pitch:0.#}";
    }

    /// <summary>All tunable look parameters. Part of every cache key.</summary>
    [Serializable]
    public class SpriteStyle
    {
        public int Density = 32;      // sprite pixels per metre
        public int Super = 4;         // supersampling per axis
        public float Steps = 9, Dither = 0.22f;
        public float Outline = 0.85f, Inner = 0.6f;
        public float LightAngle = 60, LightHeight = 48, Ambient = 0.42f, Shadow = 0.42f;
        public float Saturation = 1.08f, Contrast = 1.1f;

        public SpriteStyle Clone() => (SpriteStyle)MemberwiseClone();
        public string Key => FormattableString.Invariant(
            $"{Density},{Super},{Steps:0.##},{Dither:0.##},{Outline:0.##},{Inner:0.##},{LightAngle:0},{LightHeight:0},{Ambient:0.##},{Shadow:0.##},{Saturation:0.##},{Contrast:0.##}");
        /// <summary>High-resolution unstyled look, used for the 3D inspection view.</summary>
        public SpriteStyle Smooth(int density) { var s = Clone(); s.Density = density; s.Super = 2; s.Steps = 0; s.Dither = 0; s.Outline = 0; s.Inner = 0; return s; }
    }

    /// <summary>A generated sprite: colour plus per-pixel depth, both kept on the GPU.</summary>
    public class PixelSprite
    {
        public RenderTexture Color, Depth;
        public int Width, Height;
        public Vector2Int Pivot; // anchor pixel measured from the bottom-left corner
        public bool Solid = true, Shadow = true; // which layers it contains
        public long Bytes => (long)Width * Height * 8;
        public bool Alive => Color != null && Color.IsCreated();
        public void Release()
        {
            if (Color != null) { Color.Release(); UnityEngine.Object.Destroy(Color); }
            if (Depth != null) { Depth.Release(); UnityEngine.Object.Destroy(Depth); }
            Color = Depth = null;
        }
        public Texture2D ReadBack()
        {
            var t = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var old = RenderTexture.active;
            RenderTexture.active = Color;
            t.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); t.Apply();
            RenderTexture.active = old;
            return t;
        }
    }

    [Flags] public enum Layers { Solid = 1, Shadow = 2, Both = 3 }

    /// <summary>How a placed sprite is shown. The default value shows it unchanged.</summary>
    public struct Look
    {
        public Color Tint;
        public float Threshold; public bool Below;   // dither dissolve
        public float Height; public int Side;        // 1 keeps pixels below Height metres, -1 those above
        public static Look In(float t) => new Look { Threshold = Mathf.Clamp01(t), Below = true };
        public static Look Out(float t) => new Look { Threshold = Mathf.Clamp01(t) };
        public static Look Cut(float height, bool below) => new Look { Height = height, Side = below ? 1 : -1 };
        public Look With(Color tint) { var l = this; l.Tint = tint; return l; }
    }

    public struct DrawItem
    {
        public Mesh Mesh; public Matrix4x4 Matrix; public int Part;
        public DrawItem(Mesh mesh, Matrix4x4 matrix, int part) { Mesh = mesh; Matrix = matrix; Part = part; }
    }

    /// <summary>
    /// Converts assembled 3D geometry into pixel sprites and composes sprites with per-pixel depth.
    /// Uses explicit command buffers only: no cameras, scene lights or render-pipeline hooks.
    /// </summary>
    public class SpriteForge
    {
        const int MaxSize = 4096;
        readonly Material mat;
        readonly CommandBuffer cmd = new CommandBuffer { name = "CarForge sprites" };
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Mesh ground;

        static readonly int IdModel = Shader.PropertyToID("_Model"), IdNormal = Shader.PropertyToID("_NormalM"), IdPart = Shader.PropertyToID("_PartId"),
            IdVP = Shader.PropertyToID("_SpriteVP"), IdLightVP = Shader.PropertyToID("_LightVP"),
            IdSurf = Shader.PropertyToID("_Surf"), IdInfo = Shader.PropertyToID("_Info"), IdDepth = Shader.PropertyToID("_DepthTex"),
            IdSpriteCol = Shader.PropertyToID("_SpriteCol"), IdSpriteDepth = Shader.PropertyToID("_SpriteDepth"), IdRect = Shader.PropertyToID("_Rect"),
            IdTexSize = Shader.PropertyToID("_TexSize"), IdAnchor = Shader.PropertyToID("_AnchorDepth"), IdTint = Shader.PropertyToID("_Tint"),
            IdFade = Shader.PropertyToID("_Fade"), IdCut = Shader.PropertyToID("_Cut"), IdPivot = Shader.PropertyToID("_Anchor"),
            IdCanvasZ = Shader.PropertyToID("_CanvasZ"), IdGlow = Shader.PropertyToID("_Glow"), IdGlowCol = Shader.PropertyToID("_GlowCol");
        const float SprayBand = 0.24f; // metres over which fresh paint is dithered into primer

        /// <summary>Direction the light travels in, shared by sprite shading and moving shadows.</summary>
        public static Vector3 LightDir(ViewMode view, SpriteStyle style) => Quaternion.Euler(style.LightHeight, view.Yaw + style.LightAngle, 0) * Vector3.forward;

        public SpriteForge(int catcherMaterial)
        {
            var shader = Resources.Load<Shader>("CarForge/SpriteForge");
            if (shader == null || !shader.isSupported) throw new NotSupportedException("SpriteForge shader is missing or unsupported on this GPU");
            mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            ground = new Mesh { name = "ShadowCatcher" };
            ground.vertices = new[] { new Vector3(-1, 0.01f, -1), new Vector3(-1, 0.01f, 1), new Vector3(1, 0.01f, 1), new Vector3(1, 0.01f, -1) };
            ground.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            var uv = new Vector2(catcherMaterial, 0);
            ground.uv = new[] { uv, uv, uv, uv };
            ground.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        }

        static RenderTexture Temp(int w, int h, RenderTextureFormat f, int depth = 0)
        {
            var t = RenderTexture.GetTemporary(w, h, depth, f, RenderTextureReadWrite.Linear);
            t.filterMode = FilterMode.Point;
            return t;
        }

        static RenderTexture Keep(int w, int h, RenderTextureFormat f, RenderTextureReadWrite rw)
        {
            var t = new RenderTexture(w, h, 0, f, rw) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, useMipMap = false };
            t.Create();
            return t;
        }

        /// <summary>Renders the items into a new sprite anchored at the world origin.</summary>
        public PixelSprite Render(List<DrawItem> items, Palette palette, ViewMode view, SpriteStyle style, Layers layers = Layers.Both, int maxSuper = 4)
        {
            float ppm = style.Density; bool castShadow = (layers & Layers.Shadow) != 0, solid = (layers & Layers.Solid) != 0;
            var light = Quaternion.Euler(style.LightHeight, view.Yaw + style.LightAngle, 0);
            Vector3 ld = light * Vector3.forward, lr = light * Vector3.right, lu = light * Vector3.up;

            // Exact screen and light-space extents from the transformed mesh bounds, including the cast shadow.
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity, lmin = min, lmax = max;
            foreach (var it in items)
            {
                var b = it.Mesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    var p = it.Matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) * 2 - 1, (c & 2) - 1, (c >> 2) * 2 - 1)));
                    var s = view.Project(p); if (solid) { min = Vector2.Min(min, s); max = Vector2.Max(max, s); }
                    if (castShadow) { s = view.Project(p + ld * (Mathf.Max(0, p.y) / -ld.y)); min = Vector2.Min(min, s); max = Vector2.Max(max, s); }
                    var l = new Vector2(Vector3.Dot(p, lr), Vector3.Dot(p, lu)); lmin = Vector2.Min(lmin, l); lmax = Vector2.Max(lmax, l);
                }
            }
            if (items.Count == 0) min = max = lmin = lmax = Vector2.zero;
            int x0 = Mathf.FloorToInt(min.x * ppm) - 2, y0 = Mathf.FloorToInt(min.y * ppm) - 2;
            int w = Mathf.Clamp(Mathf.CeilToInt(max.x * ppm) + 2 - x0, 4, MaxSize), h = Mathf.Clamp(Mathf.CeilToInt(max.y * ppm) + 2 - y0, 4, MaxSize);
            int super = Mathf.Clamp(Mathf.Min(style.Super, maxSuper), 1, 4);
            while (super > 1 && (long)w * h * super * super > 10_000_000) super--;

            var viewM = Rows(view.Right, view.Up, -view.Forward);
            var proj = Matrix4x4.Ortho(x0 / ppm, (x0 + w) / ppm, y0 / ppm, (y0 + h) / ppm, -100, 100);
            var vp = GL.GetGPUProjectionMatrix(proj, true) * viewM;
            var lvp = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(lmin.x - 0.1f, lmax.x + 0.1f, lmin.y - 0.1f, lmax.y + 0.1f, -100, 100), true) * Rows(lr, lu, -ld);
            float span = Mathf.Max(lmax.x - lmin.x, lmax.y - lmin.y);
            int sm = span > 14 ? 2048 : 1024;

            var shadow = Temp(sm, sm, RenderTextureFormat.RFloat, 32);
            int W = w * super, H = h * super;
            var g0 = Temp(W, H, RenderTextureFormat.ARGB32, 32); var g1 = Temp(W, H, RenderTextureFormat.ARGBHalf); var g2 = Temp(W, H, RenderTextureFormat.RFloat);
            var r0 = Temp(w, h, RenderTextureFormat.ARGB32); var r1 = Temp(w, h, RenderTextureFormat.ARGBHalf); var r2 = Temp(w, h, RenderTextureFormat.RFloat);
            var sprite = new PixelSprite
            {
                Width = w, Height = h, Pivot = new Vector2Int(-x0, -y0), Solid = solid, Shadow = castShadow,
                Color = Keep(w, h, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB),
                Depth = Keep(w, h, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear)
            };

            cmd.Clear();
            cmd.SetGlobalVectorArray("_MatColor", palette.Color);
            cmd.SetGlobalVectorArray("_MatProps", palette.Props);
            cmd.SetGlobalVector("_CamFwd", view.Forward);
            cmd.SetGlobalVector("_LightDir", ld);
            cmd.SetGlobalMatrix(IdVP, vp);
            cmd.SetGlobalMatrix(IdLightVP, lvp);
            cmd.SetGlobalFloat("_Ambient", style.Ambient);
            cmd.SetGlobalFloat("_ShadowBias", 0.02f + 2.5f * span / sm);
            cmd.SetGlobalFloat("_ShadowSize", sm);

            cmd.SetRenderTarget(shadow);
            cmd.ClearRenderTarget(true, true, new Color(1000, 0, 0, 0), 1);
            foreach (var it in items) Draw(it, 0);

            cmd.SetGlobalTexture("_ShadowMap", shadow);
            cmd.SetRenderTarget(new RenderTargetIdentifier[] { g0, g1, g2 }, g0);
            cmd.ClearRenderTarget(true, true, Color.clear, 1);
            if (solid) foreach (var it in items) Draw(it, 1);
            if (castShadow) Draw(new DrawItem(ground, Matrix4x4.Scale(new Vector3(60, 1, 60)), 0), 1);

            block.Clear();
            block.SetTexture(IdSurf, g0); block.SetTexture(IdInfo, g1); block.SetTexture(IdDepth, g2);
            block.SetFloat("_Super", super);
            cmd.SetRenderTarget(new RenderTargetIdentifier[] { r0, r1, r2 }, r0);
            cmd.DrawProcedural(Matrix4x4.identity, mat, 2, MeshTopology.Triangles, 3, 1, block);

            block.Clear();
            block.SetTexture(IdSurf, r0); block.SetTexture(IdInfo, r1); block.SetTexture(IdDepth, r2);
            block.SetVector("_Size", new Vector4(w, h));
            block.SetFloat("_Steps", style.Steps); block.SetFloat("_Dither", style.Dither);
            block.SetFloat("_Outline", style.Outline); block.SetFloat("_Inner", style.Inner);
            block.SetFloat("_Shadow", style.Shadow); block.SetFloat("_Saturation", style.Saturation); block.SetFloat("_Contrast", style.Contrast);
            cmd.SetRenderTarget(new RenderTargetIdentifier[] { sprite.Color, sprite.Depth }, sprite.Color);
            cmd.DrawProcedural(Matrix4x4.identity, mat, 3, MeshTopology.Triangles, 3, 1, block);
            Graphics.ExecuteCommandBuffer(cmd);

            foreach (var t in new[] { shadow, g0, g1, g2, r0, r1, r2 }) RenderTexture.ReleaseTemporary(t);
            return sprite;
        }

        static Matrix4x4 Rows(Vector3 a, Vector3 b, Vector3 c)
        {
            var m = Matrix4x4.identity;
            m.SetRow(0, a); m.SetRow(1, b); m.SetRow(2, c);
            return m;
        }

        void Draw(DrawItem it, int pass)
        {
            block.Clear();
            block.SetMatrix(IdModel, it.Matrix);
            block.SetMatrix(IdNormal, it.Matrix.inverse.transpose);
            block.SetFloat(IdPart, it.Part);
            cmd.DrawMesh(it.Mesh, it.Matrix, mat, 0, pass, block);
        }

        // ------------------------------------------------------------ composition

        struct Placed { public PixelSprite Sprite; public int X, Y; public float Depth; public Look Look; }
        struct Light { public Vector4 At; public Color Color; }
        readonly List<Light> lights = new List<Light>();
        readonly List<Placed> placed = new List<Placed>();

        /// <summary>Queues a sprite with its anchor at the given canvas pixel. Order does not matter.</summary>
        public void Place(PixelSprite s, int x, int y, float depth, Look look = default)
        {
            if (s != null && s.Alive) placed.Add(new Placed { Sprite = s, X = x - s.Pivot.x, Y = y - s.Pivot.y, Depth = depth, Look = look });
        }

        /// <summary>Queues a light for the next Compose: canvas pixel, depth and reach in metres.</summary>
        public void Glow(float x, float y, float depth, float radius, Color color) => lights.Add(new Light { At = new Vector4(x, y, depth, radius), Color = color });

        public int PlacedCount { get; private set; }

        /// <summary>Draws everything queued since the last call into the canvas.</summary>
        public void Compose(RenderTexture canvas, RenderTexture canvasZ, Color background, ViewMode view, float density, float depthRange = 240)
        {
            cmd.Clear();
            cmd.SetRenderTarget(new RenderTargetIdentifier[] { canvas, canvasZ }, canvas);
            cmd.ClearRenderTarget(true, true, background, 1);
            cmd.SetGlobalMatrix(IdVP, GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(0, canvas.width, 0, canvas.height, -1, 1), true));
            cmd.SetGlobalFloat("_DepthRange", depthRange);
            for (int pass = 4; pass <= 5; pass++)
                foreach (var p in placed)
                {
                    if (pass == 4 ? !p.Sprite.Solid : !p.Sprite.Shadow) continue;
                    if (p.X >= canvas.width || p.Y >= canvas.height || p.X + p.Sprite.Width <= 0 || p.Y + p.Sprite.Height <= 0) continue;
                    block.Clear();
                    block.SetTexture(IdSpriteCol, p.Sprite.Color); block.SetTexture(IdSpriteDepth, p.Sprite.Depth);
                    block.SetVector(IdRect, new Vector4(p.X, p.Y, p.Sprite.Width, p.Sprite.Height));
                    block.SetVector(IdTexSize, new Vector4(p.Sprite.Width, p.Sprite.Height));
                    block.SetFloat(IdAnchor, p.Depth); block.SetColor(IdTint, p.Look.Tint);
                    block.SetVector(IdFade, new Vector4(p.Look.Threshold, p.Look.Below ? 1 : 0));
                    block.SetVector(IdCut, new Vector4(p.Look.Height, p.Look.Side, SprayBand, 1 / density));
                    block.SetVector(IdPivot, new Vector4(p.Sprite.Pivot.x, p.Sprite.Pivot.y, view.Up.y, view.Forward.y));
                    cmd.DrawProcedural(Matrix4x4.identity, mat, pass, MeshTopology.Triangles, 6, 1, block);
                }
            if (lights.Count > 0)
            {
                cmd.SetRenderTarget(canvas);
                cmd.SetGlobalTexture(IdCanvasZ, canvasZ); cmd.SetGlobalFloat("_Density", density);
                foreach (var l in lights)
                {
                    float r = Mathf.Ceil(l.At.w * density);
                    block.Clear();
                    block.SetVector(IdRect, new Vector4(Mathf.Floor(l.At.x) - r, Mathf.Floor(l.At.y) - r, 2 * r, 2 * r));
                    block.SetVector(IdGlow, l.At); block.SetVector(IdGlowCol, l.Color);
                    cmd.DrawProcedural(Matrix4x4.identity, mat, 6, MeshTopology.Triangles, 6, 1, block);
                }
                lights.Clear();
            }
            Graphics.ExecuteCommandBuffer(cmd);
            PlacedCount = placed.Count;
            placed.Clear();
        }
    }

    /// <summary>Least-recently-used sprite store with a memory budget.</summary>
    public class SpriteCache
    {
        class Entry { public PixelSprite Sprite; public LinkedListNode<string> Node; public int Frame; }
        readonly Dictionary<string, Entry> map = new Dictionary<string, Entry>();
        readonly LinkedList<string> order = new LinkedList<string>();
        public long BudgetBytes = 256L << 20;
        public long Bytes { get; private set; }
        public int Count => map.Count;
        public int Hits, Misses, Evictions;
        public float LastMs, TotalMs;

        public PixelSprite Get(string key, Func<PixelSprite> make)
        {
            if (map.TryGetValue(key, out var e))
            {
                if (e.Sprite.Alive)
                {
                    Hits++; e.Frame = Time.frameCount;
                    order.Remove(e.Node); order.AddLast(e.Node);
                    return e.Sprite;
                }
                Drop(key); // lost with the graphics device: regenerate
            }
            Misses++;
            var t = System.Diagnostics.Stopwatch.StartNew();
            var s = make();
            LastMs = (float)t.Elapsed.TotalMilliseconds; TotalMs += LastMs;
            map[key] = new Entry { Sprite = s, Node = order.AddLast(key), Frame = Time.frameCount };
            Bytes += s.Bytes;
            while (Bytes > BudgetBytes && order.First != null && map[order.First.Value].Frame < Time.frameCount - 1) { Drop(order.First.Value); Evictions++; }
            return s;
        }

        void Drop(string key)
        {
            var e = map[key]; Bytes -= e.Sprite.Bytes; e.Sprite.Release();
            order.Remove(e.Node); map.Remove(key);
        }

        public void Clear()
        {
            foreach (var e in map.Values) e.Sprite.Release();
            map.Clear(); order.Clear(); Bytes = 0; Hits = Misses = Evictions = 0; TotalMs = LastMs = 0;
        }
    }
}
