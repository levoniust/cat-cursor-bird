using System;
using System.Collections.Generic;

/// Divides the picture into small squares and lists, for each, the few bones that can reach it, so a pixel need not look at all of them.
/// The lists are generous: a bone may only be left out when it cannot change the colour. The same as Cells.swift on the Mac.
sealed class Cells
{
    public const int Most = 1024;                   // four numbers each: 16 KB
    /// 0: left, bottom, squares per unit across and up (these four are fractions). 1: squares per side. Then for every square: first bone, bones, first shadow, shadows. Then the lists.
    public readonly int[] data = new int[Most * 4]; public int used;
    public float left, bottom, right, top;          // the part of the canvas that has anything in it
    // One bone per place: where it starts, its direction, 1 / length squared, thinnest and thickest, softness; the same for its shadow; and how near to the viewer it comes.
    struct Bone { public float x, y, dx, dy, k, thin, thick, soft, sx, sy, sdx, sdy, sk, back, front; public bool foot, keep; }        // keep: these cast creases, which need the nearest one even when it is hidden
    readonly Bone[] bones = new Bone[100]; readonly float[] far = new float[100];

    /// `slack`: how far a sample may lie outside its square, in canvas units.
    public void Fill(List<Prim> prims, int n, float outline, float slack)
    {
        left = bottom = 1e9f; right = top = -1e9f; float edge = outline + 9;       // the glow ends 3.5 outside the outline, and soft joints bulge a little
        for (int i = 0; i < n; i++)
        {
            var q = prims[i]; float r = Math.Max(q.a.w, q.b.w), e = r + edge, s = r * 0.85f + 13;
            left = Math.Min(left, Math.Min(Math.Min(q.a.x, q.b.x) - e, Math.Min(q.sh.x, q.sh.z) - s)); right = Math.Max(right, Math.Max(Math.Max(q.a.x, q.b.x) + e, Math.Max(q.sh.x, q.sh.z) + s));
            bottom = Math.Min(bottom, Math.Min(Math.Min(q.a.y, q.b.y) - e, Math.Min(q.sh.y, q.sh.w) - s / 2.1f)); top = Math.Max(top, Math.Max(Math.Max(q.a.y, q.b.y) + e, Math.Max(q.sh.y, q.sh.w) + s / 2.1f));
        }
        if (n == 0) { left = bottom = 0; right = top = 1; }
        for (int i = 0; i < n; i++)
        {
            var q = prims[i]; int part = (int)q.info.x; ref var o = ref bones[i]; o.x = q.a.x; o.y = q.a.y; o.dx = q.b.x - q.a.x; o.dy = q.b.y - q.a.y; o.k = 1 / Math.Max(o.dx * o.dx + o.dy * o.dy, 1e-3f);
            o.thin = Math.Min(q.a.w, q.b.w); o.thick = Math.Max(q.a.w, q.b.w); o.soft = q.up.w; o.sx = q.sh.x; o.sy = q.sh.y * 2.1f; o.sdx = q.sh.z - q.sh.x; o.sdy = (q.sh.w - q.sh.y) * 2.1f; o.sk = 1 / Math.Max(o.sdx * o.sdx + o.sdy * o.sdy, 1e-3f);
            o.back = Math.Min(q.a.z, q.b.z); o.front = Math.Max(q.a.z, q.b.z) + o.thick + 3; o.foot = part == (int)Part.paw; o.keep = part == (int)Part.foreleg || part == (int)Part.hindleg || part == (int)Part.wing;
        }
        for (int side = 10; !Lists(n, outline, slack, side); side /= 2) { }
    }
    static float Reach(float qx, float qy, float x, float y, float k) { float t = (qx * x + qy * y) * k; if (t < 0) t = 0; else if (t > 1) t = 1; x = qx - x * t; y = qy - y * t; return (float)Math.Sqrt(x * x + y * y); }
    bool Lists(int n, float outline, float slack, int side)
    {
        float w = (right - left) / side, h = (top - bottom) / side, hx = w / 2 + slack, hy = h / 2 + slack; int at = (2 + side * side) * 4;
        Put(0, left); Put(1, bottom); Put(2, 1 / w); Put(3, 1 / h); data[4] = side; data[5] = data[6] = data[7] = 0;
        float R = (float)Math.Sqrt(hx * hx + hy * hy), Rs = (float)Math.Sqrt(hx * hx + hy * hy * 4.41f);
        for (int c = 0; c < side * side; c++)
        {
            float x = left + (c % side + 0.5f) * w, y = bottom + (c / side + 0.5f) * h, near = 1e9f, wall = -1e9f; int head = (2 + c) * 4;
            for (int i = 0; i < n; i++)
            {
                ref var q = ref bones[i]; float d = Reach(x - q.x, y - q.y, q.dx, q.dy, q.k); far[i] = d; if (d - q.thin < near) near = d - q.thin;
                d += R; if (d < q.thin - 1.5f) wall = Math.Max(wall, q.back + (float)Math.Sqrt(q.thin * q.thin - d * d));       // it fills the whole square: what lies well behind it cannot be seen
            }
            near += R; data[head] = at;
            for (int i = 0; i < n; i++)
            {
                ref var q = ref bones[i]; float d = far[i] - q.thick - R;
                if (d <= outline + 13 && d <= Math.Max(near + q.soft + 9, 4) && (q.front > wall - 6 || q.keep)) { if (at >= data.Length) return false; data[at++] = i; }
            }
            data[head + 1] = at - data[head]; data[head + 2] = at; data[head + 3] = 0; if (near < outline - 1.5f) continue;      // no shadow to be seen here
            near = 1e9f; float ys = y * 2.1f;
            for (int i = 0; i < n; i++) { ref var q = ref bones[i]; float d = far[i] = Reach(x - q.sx, ys - q.sy, q.sdx, q.sdy, q.sk); near = Math.Min(near, d - q.thin * 0.85f); }
            near += Rs;
            for (int i = 0; i < n; i++) { ref var q = ref bones[i]; float d = far[i] - q.thick * 0.85f - Rs; if (d <= 15 && (d <= near + 12 || q.foot)) { if (at >= data.Length) return false; data[at++] = i; } }
            data[head + 3] = at - data[head + 2];
        }
        used = (at + 3) / 4; return true;
    }
    unsafe void Put(int i, float v) => data[i] = *(int*)&v;
}
