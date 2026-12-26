import Foundation

/// Divides the picture into small squares and lists, for each, the few bones that can reach it, so a pixel need not look at all of them.
/// The lists are generous: a bone may only be left out when it cannot change the colour. The same as windows/Cells.cs.
struct Cells {
    static let most = 1024                          // four numbers each: 16 KB
    /// 0: left, bottom, squares per unit across and up (these four are fractions). 1: squares per side. Then for every square: first bone, bones, first shadow, shadows. Then the lists.
    private(set) var data = [Int32](repeating: 0, count: most * 4)
    private(set) var left: Float = 1e9, bottom: Float = 1e9, right: Float = -1e9, top: Float = -1e9      // the part of the canvas that has anything in it
    // One bone per place: where it starts, its direction, 1 / length squared, thinnest and thickest, softness; the same for its shadow; and how near to the viewer it comes.
    private struct Bone { var x, y, dx, dy, k, thin, thick, soft, sx, sy, sdx, sdy, sk, back, front: Float; var foot, keep: Bool }     // keep: these cast creases, which need the nearest one even when it is hidden

    /// `slack`: how far a sample may lie outside its square, in canvas units.
    init(_ prims: [Prim], outline: Float, slack: Float) {
        let edge = outline + 9                      // the glow ends 3.5 outside the outline, and soft joints bulge a little
        for q in prims {
            let r = max(q.a.w, q.b.w), e = r + edge, s = r * 0.85 + 13
            left = min(left, min(q.a.x, q.b.x) - e, min(q.sh.x, q.sh.z) - s); right = max(right, max(q.a.x, q.b.x) + e, max(q.sh.x, q.sh.z) + s)
            bottom = min(bottom, min(q.a.y, q.b.y) - e, min(q.sh.y, q.sh.w) - s / 2.1); top = max(top, max(q.a.y, q.b.y) + e, max(q.sh.y, q.sh.w) + s / 2.1)
        }
        if prims.isEmpty { left = 0; bottom = 0; right = 1; top = 1 }
        let bones = prims.map { q -> Bone in
            let part = Int(q.info.x), dx = q.b.x - q.a.x, dy = q.b.y - q.a.y, sdx = q.sh.z - q.sh.x, sdy = (q.sh.w - q.sh.y) * 2.1, thick = max(q.a.w, q.b.w)
            return Bone(x: q.a.x, y: q.a.y, dx: dx, dy: dy, k: 1 / max(dx * dx + dy * dy, 1e-3), thin: min(q.a.w, q.b.w), thick: thick, soft: q.up.w, sx: q.sh.x, sy: q.sh.y * 2.1, sdx: sdx, sdy: sdy, sk: 1 / max(sdx * sdx + sdy * sdy, 1e-3),
                        back: min(q.a.z, q.b.z), front: max(q.a.z, q.b.z) + thick + 3, foot: part == 7, keep: part == 4 || part == 6 || part == 14)
        }
        var side = 10
        while !lists(bones, outline, slack, side) { side /= 2 }
    }
    private static func reach(_ qx: Float, _ qy: Float, _ dx: Float, _ dy: Float, _ k: Float) -> Float {
        let t = min(1, max(0, (qx * dx + qy * dy) * k)), x = qx - dx * t, y = qy - dy * t; return (x * x + y * y).squareRoot()
    }
    private mutating func lists(_ bones: [Bone], _ outline: Float, _ slack: Float, _ side: Int) -> Bool {
        let w = (right - left) / Float(side), h = (top - bottom) / Float(side), hx = w / 2 + slack, hy = h / 2 + slack; var at = (2 + side * side) * 4
        data[0] = Int32(bitPattern: left.bitPattern); data[1] = Int32(bitPattern: bottom.bitPattern); data[2] = Int32(bitPattern: (1 / w).bitPattern); data[3] = Int32(bitPattern: (1 / h).bitPattern); data[4] = Int32(side)
        let R = (hx * hx + hy * hy).squareRoot(), Rs = (hx * hx + hy * hy * 4.41).squareRoot(); var far = [Float](repeating: 0, count: bones.count)
        for c in 0..<side * side {
            let x = left + (Float(c % side) + 0.5) * w, y = bottom + (Float(c / side) + 0.5) * h, head = (2 + c) * 4; var near: Float = 1e9, wall: Float = -1e9
            for (i, q) in bones.enumerated() {
                var d = Self.reach(x - q.x, y - q.y, q.dx, q.dy, q.k); far[i] = d; near = min(near, d - q.thin)
                d += R; if d < q.thin - 1.5 { wall = max(wall, q.back + (q.thin * q.thin - d * d).squareRoot()) }       // it fills the whole square: what lies well behind it cannot be seen
            }
            near += R; data[head] = Int32(at)
            for (i, q) in bones.enumerated() {
                let d = far[i] - q.thick - R
                if d <= outline + 13, d <= max(near + q.soft + 9, 4), q.front > wall - 6 || q.keep { if at >= data.count { return false }; data[at] = Int32(i); at += 1 }
            }
            data[head + 1] = Int32(at) - data[head]; data[head + 2] = Int32(at); data[head + 3] = 0; if near < outline - 1.5 { continue }      // no shadow to be seen here
            near = 1e9; let ys = y * 2.1
            for (i, q) in bones.enumerated() { let d = Self.reach(x - q.sx, ys - q.sy, q.sdx, q.sdy, q.sk); far[i] = d; near = min(near, d - q.thin * 0.85) }
            near += Rs
            for (i, q) in bones.enumerated() { let d = far[i] - q.thick * 0.85 - Rs; if d <= 15, d <= near + 12 || q.foot { if at >= data.count { return false }; data[at] = Int32(i); at += 1 } }
            data[head + 3] = Int32(at) - data[head + 2]
        }
        return true
    }
}
