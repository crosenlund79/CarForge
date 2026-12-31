using System;
using System.Collections.Generic;
using UnityEngine;

namespace CarForge.Lab
{
    /// <summary>Original 24x24 pixel pictograms drawn from primitives, so they stay consistent and need no imported art.</summary>
    public static class Icons
    {
        const int N = 24;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static Color32[] px;
        static readonly Color32 W = new Color32(236, 232, 220, 255), Y = new Color32(240, 180, 60, 255), G = new Color32(110, 200, 120, 255),
            R = new Color32(226, 84, 70, 255), B = new Color32(110, 170, 215, 255), S = new Color32(140, 150, 165, 255), K = new Color32(28, 28, 38, 255);

        static void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < N && y < N) px[(N - 1 - y) * N + x] = c; } // y down
        static void Box(int x, int y, int w, int h, Color32 c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) P(x + i, y + j, c); }
        static void Disc(float cx, float cy, float r, Color32 c, float inner = -1)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (d <= r && d > inner) P(x, y, c);
            }
        }
        static void Line(float x0, float y0, float x1, float y1, Color32 c, int t = 2)
        {
            int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
            for (int i = 0; i <= n; i++)
            {
                float k = n == 0 ? 0 : (float)i / n;
                Box(Mathf.RoundToInt(Mathf.Lerp(x0, x1, k)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, k)), t, t, c);
            }
        }
        static void TriR(int x, int y, int h, Color32 c) { for (int j = 0; j < h; j++) { int w = Mathf.Min(j, h - 1 - j) + 1; Box(x, y + j, w, 1, c); } }
        static void TriL(int x, int y, int h, Color32 c) { for (int j = 0; j < h; j++) { int w = Mathf.Min(j, h - 1 - j) + 1; Box(x - w, y + j, w, 1, c); } }
        static void Car(int x, int y, Color32 c) { Box(x, y + 4, 16, 4, c); Box(x + 3, y, 9, 4, c); Box(x + 5, y + 1, 2, 3, B); Box(x + 8, y + 1, 3, 3, B); Disc(x + 4, y + 8, 2, K); Disc(x + 12, y + 8, 2, K); P(x + 4, y + 8, S); P(x + 12, y + 8, S); }
        static void Ball(int cell)
        {   // the same shaded ball at different pixel sizes
            for (int y = 0; y < N; y += cell) for (int x = 0; x < N; x += cell)
            {
                float dx = x + cell / 2f - 12, dy = y + cell / 2f - 12; if (dx * dx + dy * dy > 118) continue;
                float l = -dx * 0.5f - dy * 0.8f; Box(x, y, cell, cell, l > 5 ? W : l > -3 ? Y : R);
            }
        }
        static void Gear(float cx, float cy, float r, Color32 c)
        {
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Box(Mathf.RoundToInt(cx + Mathf.Cos(a) * r) - 1, Mathf.RoundToInt(cy + Mathf.Sin(a) * r) - 1, 3, 3, c); }
            Disc(cx, cy, r, c, r * 0.4f);
        }

        static readonly Dictionary<string, Action> draw = new Dictionary<string, Action>
        {
            ["workshop"] = () => { Car(4, 9, R); Line(3, 3, 8, 6, S); Disc(3, 3, 2, S); },
            ["factory"] = () => { Box(2, 12, 20, 9, S); Box(3, 4, 3, 9, R); Box(3, 6, 3, 1, W); for (int i = 0; i < 3; i++) { TriR(8 + i * 5, 8, 7, S); Box(8 + i * 5, 15, 3, 3, Y); } },
            ["compare"] = () => { Box(2, 5, 9, 14, B); Box(13, 5, 9, 14, Y); Box(4, 10, 5, 4, K); Box(15, 8, 5, 8, K); },
            ["dev"] = () => { for (int i = 0; i < 3; i++) Box(3, 5 + i * 6, 18, 2, S); Box(14, 3, 4, 6, Y); Box(5, 9, 4, 6, B); Box(11, 15, 4, 6, G); },
            ["dice"] = () => { Box(4, 4, 16, 16, W); foreach (var p in new[] { (7, 7), (15, 7), (11, 11), (7, 15), (15, 15) }) Box(p.Item1, p.Item2, 3, 3, R); },
            ["left"] = () => { Disc(12, 12, 8, W, 5.4f); Box(3, 12, 8, 9, new Color32(0, 0, 0, 0)); TriL(8, 6, 9, W); },
            ["right"] = () => { Disc(12, 12, 8, W, 5.4f); Box(13, 12, 8, 9, new Color32(0, 0, 0, 0)); TriR(16, 6, 9, W); },
            ["iso"] = () => { for (int i = 0; i < 10; i++) { Box(12 - i * 1, 3 + i / 2, i * 2, 1, W); Box(12 - (9 - i), 8 + i / 2, (9 - i) * 2, 1, W); } for (int i = 0; i < 9; i++) { Box(3 + i, 9 + i / 2, 1, 8, B); Box(20 - i, 9 + i / 2, 1, 8, S); } },
            ["top"] = () => { Box(4, 3, 16, 11, W); Box(4, 14, 16, 7, S); Line(12, 5, 12, 10, R, 1); TriL(13, 8, 1, R); Box(10, 9, 5, 1, R); Box(11, 10, 3, 1, R); },
            ["cube"] = () => { Line(4, 8, 12, 4, W, 1); Line(12, 4, 20, 8, W, 1); Line(4, 8, 12, 12, W, 1); Line(12, 12, 20, 8, W, 1); Line(4, 8, 4, 17, W, 1); Line(20, 8, 20, 17, W, 1); Line(12, 12, 12, 21, W, 1); Line(4, 17, 12, 21, W, 1); Line(12, 21, 20, 17, W, 1); },
            ["px16"] = () => Ball(6), ["px24"] = () => Ball(4), ["px32"] = () => Ball(3), ["px48"] = () => Ball(2),
            ["pixels"] = () => { for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) Box(4 + i * 4, 4 + j * 4, 4, 4, (i + j) % 3 == 0 ? R : (i + j) % 3 == 1 ? Y : B); },
            ["explode"] = () => { Box(9, 9, 6, 6, Y); Line(4, 4, 7, 7, W); Line(19, 4, 16, 7, W); Line(4, 19, 7, 16, W); Line(19, 19, 16, 16, W); Box(2, 2, 4, 4, B); Box(18, 2, 4, 4, B); Box(2, 18, 4, 4, B); Box(18, 18, 4, 4, B); },
            ["save"] = () => { Box(10, 4, 4, 16, G); Box(4, 10, 16, 4, G); },
            ["play"] = () => { TriR(7, 3, 19, G); },
            ["pause"] = () => { Box(6, 4, 4, 16, Y); Box(14, 4, 4, 16, Y); },
            ["speed"] = () => { TriR(4, 5, 14, W); TriR(12, 5, 14, W); },
            ["reset"] = () => { Disc(12, 12, 8, Y, 5.4f); Box(13, 3, 8, 7, new Color32(0, 0, 0, 0)); TriR(12, 1, 9, Y); },
            ["move"] = () => { Box(11, 5, 2, 14, W); Box(5, 11, 14, 2, W); for (int i = 0; i < 4; i++) { Box(11 - i, 2 + i, 2 + i * 2, 1, W); Box(11 - i, 21 - i, 2 + i * 2, 1, W); Box(2 + i, 11 - i, 1, 2 + i * 2, W); Box(21 - i, 11 - i, 1, 2 + i * 2, W); } },
            ["connect"] = () => { Box(2, 8, 7, 8, B); Box(15, 8, 7, 8, B); Box(9, 11, 3, 2, Y); TriR(11, 8, 8, Y); },
            ["trash"] = () => { Box(5, 5, 14, 2, R); Box(10, 3, 4, 2, R); Box(6, 8, 12, 13, R); Box(9, 10, 1, 9, K); Box(12, 10, 1, 9, K); Box(15, 10, 1, 9, K); },
            ["worker"] = () => { Disc(12, 7, 4, new Color32(217, 160, 116, 255)); Box(7, 2, 10, 3, R); Box(6, 12, 12, 9, B); Box(9, 12, 6, 9, S); },
            ["plus"] = () => { Box(10, 5, 4, 14, W); Box(5, 10, 14, 4, W); },
            ["minus"] = () => { Box(5, 10, 14, 4, W); },
            ["work"] = () => { Gear(12, 12, 8, G); },
            ["wait"] = () => { Box(5, 3, 14, 2, B); Box(5, 19, 14, 2, B); for (int i = 0; i < 7; i++) { Box(6 + i, 5 + i, 12 - i * 2 + 1, 1, B); Box(12 - i, 12 + i, i * 2 + 1, 1, B); } },
            ["block"] = () => { Disc(12, 12, 9, Y); Box(6, 10, 12, 4, K); },
            ["unplug"] = () => { Line(4, 20, 9, 15, S); Box(8, 10, 6, 6, S); Line(19, 4, 16, 7, S); Box(14, 5, 5, 5, S); Line(4, 4, 20, 20, R); },
            ["alert"] = () => { for (int i = 0; i < 18; i++) Box(12 - i / 2 - 1, 3 + i, i / 2 * 2 + 2, 1, R); Box(11, 9, 2, 6, W); Box(11, 17, 2, 2, W); },
            ["mail"] = () => { Box(2, 5, 20, 14, W); Line(2, 5, 11, 12, S, 1); Line(21, 5, 12, 12, S, 1); Line(2, 18, 8, 12, S, 1); Line(21, 18, 15, 12, S, 1); Disc(12, 13, 2.6f, R); },
            ["research"] = () => { Disc(12, 9, 7, Y); Box(9, 14, 6, 3, Y); Box(9, 17, 6, 2, S); Box(10, 19, 4, 2, S); Line(9, 9, 11, 12, K, 1); Line(14, 9, 12, 12, K, 1); Box(8, 6, 2, 3, W); },
            ["world"] = () => { Disc(12, 12, 10, B); Box(5, 6, 6, 5, G); Box(7, 11, 4, 5, G); Box(14, 5, 5, 7, G); Box(15, 12, 4, 4, G); Box(12, 2, 1, 20, W); Box(2, 12, 20, 1, W); },
            ["lock"] = () => { Disc(12, 9, 6, S, 3.6f); Box(5, 10, 14, 11, Y); Box(11, 13, 2, 5, K); },
            ["tools"] = () => { Line(5, 19, 14, 10, S, 3); Box(13, 4, 7, 5, S); Line(4, 5, 18, 19, Y, 3); Box(3, 3, 5, 5, Y); },
            ["route"] = () => { Box(3, 16, 10, 3, Y); Box(10, 6, 3, 13, Y); Box(10, 6, 7, 3, Y); TriR(16, 2, 11, Y); Disc(4, 17, 3, W); },
            ["undo"] = () => { Disc(13, 13, 7, W, 4.4f); Box(4, 13, 8, 8, new Color32(0, 0, 0, 0)); TriL(9, 4, 9, W); Box(8, 7, 5, 3, W); },
            ["door"] = () => { Box(3, 3, 18, 18, R); Box(6, 7, 12, 14, K); Box(6, 7, 3, 14, new Color32(150, 98, 58, 255)); Box(15, 7, 3, 14, new Color32(150, 98, 58, 255)); },
            ["springs"] = () => { for (int i = 0; i < 4; i++) { Line(2 + i * 3, 8 + i * 2, 12, 11 + i * 2, S, 2); Line(20 - i * 3, 8 + i * 2, 12, 11 + i * 2, S, 2); } Disc(3, 8, 2, W); Disc(21, 8, 2, W); },
            ["brakes"] = () => { Disc(12, 12, 10, S); Disc(12, 12, 7, K); Disc(12, 12, 6.4f, R, 4); Box(11, 4, 2, 16, K); Disc(12, 12, 2, W); },
            ["gearbox"] = () => { Gear(8, 9, 6, S); Gear(16, 16, 5, Y); },
            ["ship"] = () => { Box(3, 14, 18, 4, S); Box(5, 18, 14, 2, S); Box(8, 9, 9, 5, W); Box(11, 3, 3, 6, R); Box(2, 21, 20, 1, B); },
            ["megaphone"] = () => { for (int i = 0; i < 9; i++) Box(8 + i, 9 - i / 2, 1, 6 + i, Y); Box(4, 9, 4, 6, W); Box(6, 15, 3, 5, W); Box(19, 11, 3, 2, W); },
            ["check"] = () => { Line(4, 12, 9, 17, G, 3); Line(9, 17, 19, 6, G, 3); },
            ["swap"] = () => { Box(4, 7, 11, 2, Y); TriR(15, 3, 10, Y); Box(9, 15, 11, 2, Y); TriL(9, 11, 10, Y); },
            ["flag"] = () => { Box(5, 3, 2, 18, S); for (int j = 0; j < 4; j++) for (int i = 0; i < 6; i++) Box(7 + i * 2, 4 + j * 2, 2, 2, (i + j) % 2 == 0 ? W : K); },
            ["clock"] = () => { Disc(12, 13, 9, W); Disc(12, 13, 7, K); Box(11, 8, 2, 6, Y); Box(12, 12, 5, 2, Y); Box(10, 1, 4, 3, W); },
            ["wip"] = () => { Box(2, 17, 20, 3, S); Car(4, 6, Y); },
            ["scrap"] = () => { Car(4, 8, S); Line(4, 4, 19, 20, R); },
            ["export"] = () => { Box(4, 15, 3, 6, W); Box(17, 15, 3, 6, W); Box(4, 19, 16, 2, W); Box(11, 8, 2, 9, G); for (int i = 0; i < 6; i++) Box(11 - i, 3 + i, 2 + i * 2, 1, G); },
            ["screen"] = () => { Box(3, 4, 7, 2, W); Box(3, 4, 2, 7, W); Box(14, 4, 7, 2, W); Box(19, 4, 2, 7, W); Box(3, 18, 7, 2, W); Box(3, 13, 2, 7, W); Box(14, 18, 7, 2, W); Box(19, 13, 2, 7, W); },
            ["quit"] = () => { Line(5, 5, 17, 17, R, 3); Line(17, 5, 5, 17, R, 3); },
            ["help"] = () => { Disc(12, 12, 10, B); Box(8, 6, 8, 2, W); Box(14, 7, 2, 5, W); Box(11, 11, 4, 2, W); Box(11, 12, 2, 3, W); Box(11, 17, 2, 2, W); },
            ["length"] = () => { Box(3, 11, 18, 2, W); TriL(8, 7, 10, W); TriR(16, 7, 10, W); },
            ["wheel"] = () => { Disc(12, 12, 9, K); Disc(12, 12, 9, S, 7); Disc(12, 12, 4, W); },
            ["engine"] = () => { Box(5, 8, 13, 10, S); Box(7, 5, 9, 3, Y); Box(18, 10, 3, 6, W); Box(3, 11, 2, 4, W); },
            ["paint"] = () => { Box(4, 4, 14, 6, R); Box(18, 6, 3, 2, S); Box(19, 6, 2, 7, S); Box(11, 12, 10, 2, S); Box(11, 12, 3, 9, W); },
            ["crate"] = () => { Box(3, 6, 18, 15, new Color32(185, 138, 82, 255)); Box(3, 6, 18, 2, new Color32(120, 82, 46, 255)); Box(3, 19, 18, 2, new Color32(120, 82, 46, 255)); Line(5, 9, 17, 17, new Color32(120, 82, 46, 255)); },
            ["home"] = () => { for (int i = 0; i < 9; i++) Box(12 - i, 3 + i, i * 2 + 1, 1, R); Box(5, 12, 15, 9, W); Box(10, 15, 5, 6, S); },
            ["design"] = () => { Box(2, 3, 20, 14, B); Car(4, 6, W); Line(12, 20, 20, 12, Y, 3); Box(10, 20, 3, 2, W); },
            ["people"] = () => { Disc(7, 8, 3, new Color32(217, 160, 116, 255)); Box(3, 12, 9, 8, S); Disc(16, 7, 3.4f, new Color32(217, 160, 116, 255)); Box(11, 11, 11, 10, B); Box(12, 3, 9, 2, R); },
            ["market"] = () => { Box(3, 13, 4, 8, S); Box(9, 9, 4, 12, B); Box(15, 5, 4, 16, Y); Line(3, 10, 9, 5, G); Line(9, 5, 17, 2, G); },
            ["money"] = () => { for (int i = 0; i < 3; i++) { Disc(9, 18 - i * 4, 6, new Color32(150, 104, 30, 255)); Disc(9, 17 - i * 4, 6, Y); } Disc(17, 15, 5, new Color32(150, 104, 30, 255)); Disc(17, 14, 5, Y); Box(16, 11, 2, 6, W); },
            ["news"] = () => { Box(3, 3, 18, 18, W); Box(5, 5, 14, 3, K); Box(5, 10, 6, 6, S); for (int i = 0; i < 4; i++) Box(13, 10 + i * 2, 6, 1, K); Box(5, 18, 14, 1, K); },
            ["menu"] = () => { for (int i = 0; i < 3; i++) Box(4, 5 + i * 6, 16, 3, W); },
            ["purse"] = () => { Disc(12, 14, 8, new Color32(150, 98, 58, 255)); Box(8, 4, 8, 3, Y); Box(11, 11, 3, 6, Y); },
            ["bag"] = () => { Box(3, 8, 18, 12, new Color32(84, 62, 48, 255)); Box(8, 4, 8, 2, S); Box(8, 4, 2, 4, S); Box(14, 4, 2, 4, S); Box(11, 10, 2, 8, W); Box(8, 13, 8, 2, W); },
            ["hat"] = () => { Box(6, 3, 12, 14, K); Box(6, 3, 12, 14, new Color32(70, 66, 84, 255)); Box(6, 12, 12, 3, R); Box(2, 17, 20, 3, new Color32(70, 66, 84, 255)); },
            ["star"] = () => { for (int i = 0; i < 8; i++) Box(12 - i / 3, 2 + i, i / 3 * 2 + 1, 1, Y); Box(3, 9, 19, 3, Y); for (int i = 0; i < 5; i++) Box(5 + i, 12 + i, 15 - i * 2, 1, Y); Line(6, 19, 10, 15, Y); Line(17, 19, 14, 15, Y); },
            ["wrench"] = () => { Line(6, 18, 15, 9, S, 3); Disc(17, 7, 5, S, 2.2f); Box(17, 1, 4, 5, new Color32(0, 0, 0, 0)); },
            ["seat"] = () => { Box(6, 4, 5, 12, new Color32(160, 88, 58, 255)); Box(6, 13, 13, 5, new Color32(160, 88, 58, 255)); Box(7, 18, 2, 3, S); Box(16, 18, 2, 3, S); },
            ["room"] = () => { Disc(6, 8, 2.6f, W); Disc(17, 8, 2.6f, W); Disc(12, 6, 3, Y); Box(3, 11, 6, 8, W); Box(15, 11, 6, 8, W); Box(9, 10, 6, 10, Y); },
            ["dial"] = () => { Disc(12, 13, 9, W); Disc(12, 13, 7, K); Line(12, 13, 17, 8, R); Disc(12, 13, 1.6f, W); },
            ["shine"] = () => { Box(11, 2, 2, 20, W); Box(2, 11, 20, 2, W); Disc(12, 12, 4, Y); },
            ["plan"] = () => { Box(3, 3, 18, 18, B); for (int i = 0; i < 3; i++) { Box(3, 7 + i * 5, 18, 1, W); Box(7 + i * 5, 3, 1, 18, W); } Box(8, 8, 9, 4, Y); },
            ["eye"] = () => { Disc(12, 12, 9, W); Box(0, 0, 24, 6, new Color32(0, 0, 0, 0)); Box(0, 18, 24, 6, new Color32(0, 0, 0, 0)); Disc(12, 12, 4, B); Disc(12, 12, 2, K); },
            ["tag"] = () => { Box(8, 5, 13, 13, Y); for (int i = 0; i < 7; i++) Box(8 - i, 5 + i, 1, 13 - i * 2, Y); Disc(7, 11, 1.5f, K); Box(12, 9, 6, 1, K); Box(12, 12, 6, 1, K); },
            ["desk"] = () => { Box(2, 10, 20, 3, new Color32(150, 98, 58, 255)); Box(3, 13, 3, 8, new Color32(120, 78, 46, 255)); Box(18, 13, 3, 8, new Color32(120, 78, 46, 255)); Box(7, 7, 7, 3, W); Box(16, 4, 4, 3, G); Box(17, 7, 1, 3, Y); },
            ["electrics"] = () => { Line(13, 2, 7, 12, Y, 3); Line(8, 12, 15, 12, Y, 2); Line(15, 12, 9, 21, Y, 3); },
            ["sound"] = () => { Box(3, 9, 4, 6, W); for (int i = 0; i < 6; i++) Box(7 + i, 9 - i, 1, 6 + i * 2, W); Disc(12, 12, 6, Y, 4.6f); Disc(12, 12, 10, Y, 8.6f); Box(3, 0, 10, 4, new Color32(0, 0, 0, 0)); Box(0, 2, 3, 20, new Color32(0, 0, 0, 0)); },
            ["doc"] = () => { Box(5, 2, 14, 20, W); for (int i = 0; i < 5; i++) Box(7, 5 + i * 3, i == 4 ? 6 : 10, 1, K); },
            ["bank"] = () => { for (int i = 0; i < 6; i++) Box(12 - i * 2, 2 + i, i * 4 + 1, 1, W); Box(2, 8, 20, 2, W); for (int i = 0; i < 4; i++) Box(4 + i * 5, 10, 2, 8, S); Box(2, 18, 20, 3, W); },
            ["lab"] = () => { Ball(3); Box(1, 1, 7, 7, K); Box(2, 2, 5, 5, G); },
            ["load"] = () => { Box(3, 6, 8, 3, Y); Box(3, 8, 18, 12, Y); Box(5, 11, 18, 9, new Color32(250, 210, 110, 255)); },
            ["disk"] = () => { Box(3, 3, 18, 18, B); Box(7, 3, 10, 6, W); Box(6, 12, 12, 9, W); Box(8, 14, 8, 1, K); Box(8, 17, 8, 1, K); },
            ["bottleneck"] = () => { for (int i = 0; i < 9; i++) { Box(4 + i / 1, 3 + i, 16 - i * 2 < 3 ? 3 : 16 - i * 2, 1, R); } Box(11, 11, 3, 10, R); Box(3, 1, 18, 2, W); },
        };

        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var t) && t != null) return t;
            px = new Color32[N * N];
            if (draw.TryGetValue(name, out var d)) d();
            else { Debug.LogWarning("[CarForge] missing icon " + name); Box(4, 4, 16, 16, R); }
            // dark contour keeps the pictograms readable on any background
            var src = (Color32[])px.Clone();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                if (src[y * N + x].a > 0) continue;
                bool near = x > 0 && src[y * N + x - 1].a > 0 || x < N - 1 && src[y * N + x + 1].a > 0 || y > 0 && src[(y - 1) * N + x].a > 0 || y < N - 1 && src[(y + 1) * N + x].a > 0;
                if (near) px[y * N + x] = K;
            }
            t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "icon_" + name };
            t.SetPixels32(px); t.Apply();
            cache[name] = t;
            return t;
        }
    }
}
