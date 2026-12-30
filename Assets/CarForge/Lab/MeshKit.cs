using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CarForge.Lab
{
    /// <summary>
    /// Turns text recipes from the content JSON into low-poly meshes. One line is one shape:
    ///   op material key=value ...      lists use ',' and ';'
    /// Ops:
    ///   box     s=x,y,z b=bevel
    ///   lathe   p=offset,radius;... seg=n   (around X)
    ///   cyl     r=radius[,radius2] l=length seg=n   (along X, centred)
    ///   beam    a=x,y,z to=x,y,z s=w,h
    ///   prism   p=z,y;... w=thickness       (side profile extruded along X)
    ///   fender  p=z,y;... w=halfWidth crown= skirt=
    ///   loft    st=z,y0,hw0,yw,hw,ys,hw1,y1,r;... [hard] [arch=z,r] [cut=z0,z1,hw,y] [hood=z0,z1,hw,y] [bed=material]
    ///           cross-section: floor (y0,hw0), waist (yw,hw), shoulder (ys,hw1,r), crown y1
    ///   cabin   belt= roof= zf= zfr= zrr= zr= hwb= hwr= dome= pil= posts=z,... frame=material
    /// Modifiers: at=x,y,z rot=x,y,z mirror rep=n,dx,dy,dz spin=n g=closed|open|fit
    /// Materials are names from the material table; each vertex stores its material index.
    /// </summary>
    public class MeshKit
    {
        public const string Always = "", Closed = "closed", Open = "open", Fit = "fit";
        const float HubY = Core.VehicleAssembly.NominalHub;

        class Buffer
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector2> U = new List<Vector2>();
        }

        readonly Func<string, int> material;
        readonly Dictionary<string, Buffer> groups = new Dictionary<string, Buffer>();
        // Triangles of the shape being built, before smoothing.
        readonly List<Vector3> tv = new List<Vector3>();
        readonly List<int> tm = new List<int>();

        public MeshKit(Func<string, int> material) { this.material = material; }

        /// <summary>Builds one mesh per visibility group.</summary>
        public static Dictionary<string, Mesh> Build(IEnumerable<string> recipe, Func<string, int> material, string label)
        {
            var kit = new MeshKit(material);
            foreach (var line in recipe)
            {
                try { kit.Shape(line); }
                catch (Exception e) { Debug.LogWarning($"[CarForge] {label}: skipped shape '{line}': {e.Message}"); kit.tv.Clear(); kit.tm.Clear(); }
            }
            var result = new Dictionary<string, Mesh>();
            foreach (var g in kit.groups)
            {
                var idx = new int[g.Value.V.Count];
                for (int i = 0; i < idx.Length; i++) idx[i] = i;
                var m = new Mesh { name = label + ":" + g.Key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(g.Value.V); m.SetNormals(g.Value.N); m.SetUVs(0, g.Value.U);
                m.SetIndices(idx, MeshTopology.Triangles, 0);
                m.RecalculateBounds();
                result[g.Key] = m;
            }
            return result;
        }

        // ------------------------------------------------------------ parsing

        Dictionary<string, string> args;
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        float[] L(string key, params float[] fallback)
        {
            if (!args.TryGetValue(key, out var s)) return fallback;
            var parts = s.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            var r = new float[parts.Length];
            for (int i = 0; i < r.Length; i++) r[i] = F(parts[i]);
            return r;
        }
        float A(string key, float fallback) => args.TryGetValue(key, out var s) ? F(s) : fallback;
        static Vector3 V3(float[] f) => new Vector3(f[0], f[1], f[2]);

        void Shape(string line)
        {
            var t = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int mat = material(t[1]);
            args = new Dictionary<string, string>();
            for (int i = 2; i < t.Length; i++)
            {
                int e = t[i].IndexOf('=');
                if (e < 0) args[t[i]] = "1"; else args[t[i].Substring(0, e)] = t[i].Substring(e + 1);
            }
            args.TryGetValue("g", out var group);
            group = group ?? Always;
            switch (t[0])
            {
                case "box": Box(mat, V3(L("s")), A("b", 0)); break;
                case "lathe": Lathe(mat, L("p"), (int)A("seg", 20)); break;
                case "cyl":
                {
                    var r = L("r"); float l = A("l", 1) * 0.5f, r2 = r.Length > 1 ? r[1] : r[0];
                    Lathe(mat, new[] { -l, 0, -l, r[0], l, r2, l, 0 }, (int)A("seg", 14));
                    break;
                }
                case "beam": Beam(mat, V3(L("a")), V3(L("to")), L("s")); break;
                case "prism": Prism(mat, L("p"), A("w", 0.1f)); break;
                case "fender": Fender(mat, L("p")); break;
                case "cabin": CabinShape(mat); break;
                case "loft":
                    if (args.ContainsKey("hood"))
                    {
                        Loft(mat, L("st"), null); Commit(Closed);
                        Loft(mat, L("st"), L("hood")); Commit(Open);
                        return;
                    }
                    Loft(mat, L("st"), L("cut", null));
                    break;
                default: throw new FormatException("unknown op " + t[0]);
            }
            Commit(group);
        }

        // ------------------------------------------------------------ output

        void Tri(Vector3 a, Vector3 b, Vector3 c, int m) { tv.Add(a); tv.Add(b); tv.Add(c); tm.Add(m); }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int m) { Tri(a, b, c, m); Tri(a, c, d, m); }

        /// <summary>Smooths normals below 42 degrees, then writes every transformed copy into the group.</summary>
        void Commit(string group)
        {
            if (!groups.TryGetValue(group, out var buf)) groups[group] = buf = new Buffer();
            int n = tm.Count;
            var face = new Vector3[n];
            var at = new Dictionary<Vector3Int, List<int>>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 2000);
            for (int i = 0; i < n; i++)
            {
                face[i] = Vector3.Cross(tv[i * 3 + 1] - tv[i * 3], tv[i * 3 + 2] - tv[i * 3]);
                for (int k = 0; k < 3; k++)
                {
                    var key = Key(tv[i * 3 + k]);
                    if (!at.TryGetValue(key, out var list)) at[key] = list = new List<int>();
                    list.Add(i);
                }
            }
            var normals = new Vector3[n * 3];
            for (int i = 0; i < n; i++)
                for (int k = 0; k < 3; k++)
                {
                    var own = face[i].normalized; var sum = Vector3.zero;
                    foreach (int j in at[Key(tv[i * 3 + k])]) if (Vector3.Dot(own, face[j].normalized) > 0.74f) sum += face[j];
                    normals[i * 3 + k] = sum.sqrMagnitude > 1e-14f ? sum.normalized : Vector3.up;
                }

            var pos = V3(L("at", 0, 0, 0)); var rot = Quaternion.Euler(V3(L("rot", 0, 0, 0)));
            var rep = L("rep", 1, 0, 0, 0); int spin = (int)A("spin", 1); int sides = args.ContainsKey("mirror") ? 2 : 1;
            for (int r = 0; r < (int)rep[0]; r++)
                for (int s = 0; s < spin; s++)
                    for (int side = 0; side < sides; side++)
                    {
                        var turn = Quaternion.Euler(360f * s / spin, 0, 0);
                        var offset = pos + new Vector3(rep[1], rep[2], rep[3]) * r;
                        for (int i = 0; i < n * 3; i++)
                        {
                            if (face[i / 3].sqrMagnitude < 1e-14f) continue;
                            var p = turn * (rot * tv[i] + offset); var nn = turn * (rot * normals[i]);
                            if (side == 1) { p.x = -p.x; nn.x = -nn.x; }
                            buf.V.Add(p); buf.N.Add(nn); buf.U.Add(new Vector2(tm[i / 3], 0));
                        }
                    }
            tv.Clear(); tm.Clear();
        }

        // ------------------------------------------------------------ primitives

        void Box(int m, Vector3 size, float bevel)
        {
            var h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            // Corner point belonging to the face on 'axis' at sign corner (x,y,z).
            Vector3 P(int axis, int x, int y, int z)
            {
                var p = new Vector3(x * (h.x - b), y * (h.y - b), z * (h.z - b));
                p[axis] = (axis == 0 ? x : axis == 1 ? y : z) * h[axis];
                return p;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Quad(P(0, s, -1, -1), P(0, s, s, -s), P(0, s, 1, 1), P(0, s, -s, s), m);
                Quad(P(1, -1, s, -1), P(1, -s, s, s), P(1, 1, s, 1), P(1, s, s, -s), m);
                Quad(P(2, -1, -1, s), P(2, s, -s, s), P(2, 1, 1, s), P(2, -s, s, s), m);
            }
            if (b <= 0) return;
            for (int s = -1; s <= 1; s += 2)
                for (int q = -1; q <= 1; q += 2)
                {
                    Quad(P(1, -1, s, q), P(1, 1, s, q), P(2, 1, s, q), P(2, -1, s, q), m);
                    Quad(P(0, s, -1, q), P(0, s, 1, q), P(2, s, 1, q), P(2, s, -1, q), m);
                    Quad(P(0, s, q, -1), P(0, s, q, 1), P(1, s, q, 1), P(1, s, q, -1), m);
                    for (int z = -1; z <= 1; z += 2) Tri(P(0, s, q, z), P(1, s, q, z), P(2, s, q, z), m);
                }
            // Bevel windings vary; make all faces point outwards so smoothing sees consistent normals.
            for (int i = 0; i < tm.Count; i++)
            {
                Vector3 a = tv[i * 3], c = tv[i * 3 + 1], d = tv[i * 3 + 2];
                if (Vector3.Dot(Vector3.Cross(c - a, d - a), a + c + d) < 0) { tv[i * 3 + 1] = d; tv[i * 3 + 2] = c; }
            }
        }

        void Lathe(int m, float[] p, int seg)
        {
            for (int i = 0; i + 3 < p.Length; i += 2)
                for (int s = 0; s < seg; s++)
                {
                    float a0 = s * Mathf.PI * 2 / seg, a1 = (s + 1) % seg * Mathf.PI * 2 / seg;
                    Vector3 R(int k, float a) => new Vector3(p[k], Mathf.Cos(a) * p[k + 1], Mathf.Sin(a) * p[k + 1]);
                    Quad(R(i, a0), R(i, a1), R(i + 2, a1), R(i + 2, a0), m);
                }
        }

        void Beam(int m, Vector3 a, Vector3 b, float[] s)
        {
            var dir = (b - a).normalized;
            var up = Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up;
            var x = Vector3.Cross(up, dir).normalized * (s[0] * 0.5f);
            var y = Vector3.Cross(dir, x).normalized * ((s.Length > 1 ? s[1] : s[0]) * 0.5f);
            Vector3[] c = { -x - y, x - y, x + y, -x + y };
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Quad(a + c[i], a + c[j], b + c[j], b + c[i], m); }
            Quad(a + c[3], a + c[2], a + c[1], a + c[0], m);
            Quad(b + c[0], b + c[1], b + c[2], b + c[3], m);
        }

        void Prism(int m, float[] p, float w)
        {
            int n = p.Length / 2; var mid = Vector3.zero;
            Vector3 At(int i, float x) => new Vector3(x, p[(i % n) * 2 + 1], p[(i % n) * 2]);
            for (int i = 0; i < n; i++) mid += At(i, 0) / n;
            for (int i = 0; i < n; i++)
            {
                Tri(mid + Vector3.right * w / 2, At(i, w / 2), At(i + 1, w / 2), m);
                Tri(mid - Vector3.right * w / 2, At(i + 1, -w / 2), At(i, -w / 2), m);
                Quad(At(i, w / 2), At(i, -w / 2), At(i + 1, -w / 2), At(i + 1, w / 2), m);
            }
        }

        /// <summary>Joins consecutive closed rings and caps both ends.</summary>
        void Rings(List<Vector3[]> rings, Func<int, int, int> mat)
        {
            int n = rings[0].Length;
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Quad(rings[r][i], rings[r][j], rings[r + 1][j], rings[r + 1][i], mat(r, i));
                }
            for (int e = 0; e < 2; e++)
            {
                var ring = rings[e == 0 ? 0 : rings.Count - 1]; var mid = Vector3.zero;
                foreach (var p in ring) mid += p / n;
                for (int i = 0; i < n; i++)
                    if (e == 0) Tri(mid, ring[(i + 1) % n], ring[i], mat(0, 3)); else Tri(mid, ring[i], ring[(i + 1) % n], mat(rings.Count - 2, 3));
            }
        }

        static float Spline(float a, float b, float c, float d, float t) =>
            0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

        void Fender(int m, float[] p)
        {
            int n = p.Length / 2; float hw = A("w", 0.16f), crown = A("crown", 0.07f), skirt = A("skirt", 0.03f);
            var path = new List<Vector2>(); // (z, y)
            Vector2 K(int i) { i = Mathf.Clamp(i, 0, n - 1); return new Vector2(p[i * 2], p[i * 2 + 1]); }
            for (int i = 0; i < n - 1; i++)
                for (int s = 0; s < 5; s++)
                {
                    Vector2 a = K(i - 1), b = K(i), c = K(i + 1), d = K(i + 2); float t = s / 5f;
                    path.Add(new Vector2(Spline(a.x, b.x, c.x, d.x, t), Spline(a.y, b.y, c.y, d.y, t)));
                }
            path.Add(K(n - 1));
            var rings = new List<Vector3[]>();
            for (int i = 0; i < path.Count; i++)
            {
                var tan = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                var nor = new Vector2(tan.y, -tan.x);
                var ring = new Vector3[11];
                for (int k = 0; k < 9; k++)
                {
                    float u = -1 + k / 4f, o = crown * Mathf.Sqrt(Mathf.Max(0, 1 - u * u)) - (k == 0 || k == 8 ? skirt : 0);
                    ring[k] = new Vector3(hw * u, path[i].y + nor.y * o, path[i].x + nor.x * o);
                }
                for (int k = 0; k < 2; k++)
                    ring[9 + k] = new Vector3(hw * (k == 0 ? 0.85f : -0.85f), path[i].y - nor.y * 0.02f, path[i].x - nor.x * 0.02f);
                rings.Add(ring);
            }
            int dark = material("dark");
            Rings(rings, (r, i) => i >= 8 ? dark : m);
        }

        void Loft(int m, float[] st, float[] cut)
        {
            const int P = 9; int n = st.Length / P;
            bool hard = args.ContainsKey("hard");
            var arch = L("arch", 0, 0);
            float zMin = Mathf.Min(st[0], st[(n - 1) * P]), zMax = Mathf.Max(st[0], st[(n - 1) * P]);
            bool descending = st[0] > st[(n - 1) * P];
            var zs = new SortedSet<float>();
            for (int i = 0; i < n; i++) zs.Add(st[i * P]);
            if (!hard) for (float z = zMin; z < zMax; z += Mathf.Max(0.06f, (zMax - zMin) / 26)) zs.Add(z);
            if (arch[1] > 0)
                for (int i = 0; i <= 14; i++) zs.Add(arch[0] - arch[1] * Mathf.Cos(Mathf.PI * i / 14));
            if (cut != null) { zs.Add(cut[0]); zs.Add(cut[0] + 0.004f); zs.Add(cut[1]); zs.Add(cut[1] - 0.004f); }
            zs.RemoveWhere(z => z < zMin || z > zMax);

            var rings = new List<Vector3[]>(); var isCut = new List<bool>();
            foreach (var z in zs)
            {
                int i = 0;
                while (i < n - 2 && (descending ? z < st[(i + 1) * P] : z > st[(i + 1) * P])) i++;
                float t = Mathf.InverseLerp(st[i * P], st[(i + 1) * P], z);
                float G(int k)
                {
                    float b = st[i * P + k], c = st[(i + 1) * P + k];
                    if (hard) return Mathf.Lerp(b, c, t);
                    return Spline(st[Mathf.Max(i - 1, 0) * P + k], b, c, st[Mathf.Min(i + 2, n - 1) * P + k], t);
                }
                float y0 = G(1), hw0 = G(2), yw = G(3), hw = G(4), ys = G(5), hw1 = G(6), y1 = G(7), rad = Mathf.Min(G(8), hw1 * 0.45f);
                float Side(float y) => y < yw ? Mathf.Lerp(hw0, hw, Mathf.InverseLerp(y0, yw, y)) : Mathf.Lerp(hw, hw1, Mathf.InverseLerp(yw, ys, y));
                if (arch[1] > 0 && Mathf.Abs(z - arch[0]) < arch[1])
                {
                    float ya = Mathf.Min(ys - 0.06f, HubY + Mathf.Sqrt(arch[1] * arch[1] - (z - arch[0]) * (z - arch[0])));
                    if (ya > y0)
                    {
                        float h0 = Side(ya), nyw = Mathf.Max(yw, ya + 0.012f), h1 = Side(nyw);
                        y0 = ya; hw0 = h0; yw = nyw; hw = h1;
                    }
                }
                float Crown(float x) => ys + (y1 - ys) * (1 - x * x / (hw1 * hw1));
                var shoulder = new Vector2(hw1, ys); var waist = new Vector2(hw, yw);
                var p1 = shoulder + Vector2.ClampMagnitude(waist - shoulder, rad); var p2 = new Vector2(hw1 - rad, Crown(hw1 - rad));
                var half = new List<Vector2> { new Vector2(hw0, y0), waist };
                for (int k = 0; k < 4; k++)
                {
                    float u = k / 3f;
                    half.Add((1 - u) * (1 - u) * p1 + 2 * u * (1 - u) * shoulder + u * u * p2);
                }
                bool c0 = cut != null && z > cut[0] + 0.002f && z < cut[1] - 0.002f;
                if (c0)
                {
                    float xc = Mathf.Min(cut[2], hw1 - rad - 0.005f);
                    half.Add(new Vector2(xc, Crown(xc))); half.Add(new Vector2(xc - 0.002f, cut[3]));
                }
                else { half.Add(new Vector2((hw1 - rad) * 0.66f, Crown((hw1 - rad) * 0.66f))); half.Add(new Vector2((hw1 - rad) * 0.33f, Crown((hw1 - rad) * 0.33f))); }
                int h = half.Count;
                var ring = new Vector3[h * 2 + 2];
                ring[0] = new Vector3(0, y0, z);
                for (int k = 0; k < h; k++) { ring[1 + k] = new Vector3(half[k].x, half[k].y, z); ring[ring.Length - 1 - k] = new Vector3(-half[k].x, half[k].y, z); }
                ring[h + 1] = new Vector3(0, c0 ? cut[3] : y1, z);
                rings.Add(ring); isCut.Add(c0);
            }
            int dark = material("dark"), bed = args.TryGetValue("bed", out var b2) ? material(b2) : dark;
            int len = rings[0].Length;
            Rings(rings, (r, i) =>
            {
                if (i == 0 || i == len - 1) return dark;                 // underside and arch ceiling
                bool inner = i >= 7 && i <= len - 8;                     // last segments up to the crown
                return inner && (isCut[r] || isCut[Mathf.Min(r + 1, isCut.Count - 1)]) ? bed : m;
            });
            if (arch[1] > 0)
            {   // inner wheel house, so arches read as depth instead of a hole through the car
                var keep = tv.Count;
                Box(dark, new Vector3(1.12f, 0.62f, arch[1] * 1.98f), 0);
                for (int i = keep; i < tv.Count; i++) tv[i] += new Vector3(0, 0.50f, arch[0]);
            }
        }

        void CabinShape(int glass)
        {
            float belt = A("belt", 0.94f), roof = A("roof", 1.4f), hb = A("hwb", 0.78f), hr = A("hwr", 0.6f);
            float zf = A("zf", 0), zfr = A("zfr", -0.25f), zrr = A("zrr", -0.8f), zr = A("zr", -1), pil = A("pil", 0.06f), dome = A("dome", 0.05f);
            int frame = material(args["frame"]);
            const float g = 0.02f;
            Vector3 B(float x, float z) => new Vector3(x * (hb - g), belt - 0.03f, z);
            Vector3 R(float x, float z) => new Vector3(x * (hr - g), roof, z);
            Quad(B(-1, zf), B(1, zf), R(1, zfr), R(-1, zfr), glass);
            Quad(B(1, zr), B(-1, zr), R(-1, zrr), R(1, zrr), glass);
            for (int s = -1; s <= 1; s += 2)
            {
                Quad(B(s, zf), B(s, zr), R(s, zrr), R(s, zfr), glass);
                float[] pw = { pil, pil * 0.7f };
                Beam(frame, new Vector3(s * hb, belt - 0.04f, zf), new Vector3(s * hr, roof, zfr), pw);
                Beam(frame, new Vector3(s * hb, belt - 0.04f, zr), new Vector3(s * hr, roof, zrr), pw);
                foreach (var z in L("posts"))
                {
                    float t = Mathf.InverseLerp(zf, zr, z);
                    Beam(frame, new Vector3(s * hb, belt - 0.04f, z), new Vector3(s * hr, roof, Mathf.Lerp(zfr, zrr, t)), new[] { pil, pil * 0.5f });
                }
            }
            args.Remove("cut"); args.Remove("arch"); args.Remove("hard"); args.Remove("bed");
            float[] S(float z, float y, float w) => new[] { z, roof - 0.045f, w * 0.96f, roof - 0.015f, w, roof + 0.015f, w * 0.93f, y, 0.07f };
            var st = new List<float>();
            st.AddRange(S(zfr + 0.015f, roof + 0.02f, hr * 1.0f)); st.AddRange(S(zfr - 0.06f, roof + dome * 0.7f, hr * 1.04f));
            st.AddRange(S((zfr + zrr) / 2, roof + dome, hr * 1.06f));
            st.AddRange(S(zrr + 0.06f, roof + dome * 0.7f, hr * 1.04f)); st.AddRange(S(zrr - 0.015f, roof + 0.02f, hr * 1.0f));
            Loft(frame, st.ToArray(), null);
        }
    }
}
