import Foundation

/// Which screens are filled by a full-screen program: a game, a film, a presentation. The same rules as windows/Stage.cs.
enum Stage {
    struct Screen { var r: CGRect, taken: Bool }
    /// One window. ghost: cannot be the program somebody is using. framed: has a title bar, so it only fills the screen. front: the one in use.
    struct Pane { var r: CGRect, ghost = false, framed = false, front = false }

    /// `panes` from front to back. A small window left on top changes nothing, unless it is the one in use.
    static func taken(_ s: CGRect, _ panes: [Pane]) -> Bool {
        for p in panes {
            let o = p.r.intersection(s); if p.ghost || o.isNull || o.width <= 0 || o.height <= 0 { continue }
            if !p.framed, p.r.minX <= s.minX, p.r.minY <= s.minY, p.r.maxX >= s.maxX, p.r.maxY >= s.maxY { return true }
            if p.front || o.width * o.height > 0.6 * s.width * s.height { return false }
        }
        return false
    }
}

/// A screen with a full-screen program is a wall for the pet. When the pointer goes there, the pet runs into the edge of its own screen, falls over, and waits on that side. Screen points, y up.
final class Wall {
    enum State { case open, up, gone }                  // gone: no screen left to stand on
    private(set) var now = State.open
    private(set) var at = CGPoint.zero                  // where the pet should go instead of to the pointer
    private(set) var jump: CGPoint?                     // set for one frame: the pet was on the wrong side, so it starts here
    private(set) var hit: Float?                        // set for the one frame it hits the wall: which way it was running
    private var home: CGRect?, struck = false, age = 0.0, back = CGPoint.zero, heading: Float = 0

    private static func holds(_ r: CGRect, _ p: CGPoint) -> Bool { p.x >= r.minX && p.x < r.maxX && p.y >= r.minY && p.y < r.maxY }
    private static func far(_ r: CGRect, _ p: CGPoint) -> CGFloat { hypot(max(0, r.minX - p.x, p.x - r.maxX), max(0, r.minY - p.y, p.y - r.maxY)) }
    private static func between(_ x: CGFloat, _ a: CGFloat, _ b: CGFloat) -> CGFloat { a > b ? (a + b) / 2 : max(a, min(b, x)) }

    /// `u`: points per canvas unit. `feet`: where the pet stands.
    func step(_ dt: Double, _ pointer: CGPoint, _ screens: [Stage.Screen], _ u: CGFloat, _ start: CGPoint) {
        jump = nil; hit = nil; var feet = start
        let under = screens.first { Self.holds($0.r, pointer) }
        guard let here = under, here.taken else { now = .open; if let r = under?.r { home = r }; return }
        let free = screens.filter { !$0.taken }.map(\.r); if free.isEmpty { now = .gone; return }
        let stay = home.map { free.contains($0) } ?? false
        if now != .up || !stay {
            let h = stay ? home! : free.min { Self.far($0, pointer) < Self.far($1, pointer) }!
            home = h; now = .up; age = 0; struck = false
            let ox = pointer.x < h.minX ? pointer.x - h.minX : pointer.x >= h.maxX ? pointer.x - h.maxX + 1 : 0, oy = pointer.y < h.minY ? pointer.y - h.minY : pointer.y >= h.maxY ? pointer.y - h.maxY + 1 : 0
            let side = abs(ox) >= abs(oy), dx: CGFloat = side ? (ox > 0 ? 1 : ox < 0 ? -1 : 0) : 0, dy: CGFloat = side ? 0 : (oy > 0 ? 1 : -1)
            heading = dx > 0 ? 0 : dx < 0 ? .pi : dy > 0 ? 1.57 : -1.57
            func inside(_ gap: CGFloat, _ up: CGFloat, _ down: CGFloat) -> CGPoint {
                CGPoint(x: Self.between(pointer.x, h.minX + (dx < 0 ? gap : 80) * u, h.maxX - (dx > 0 ? gap : 80) * u), y: Self.between(pointer.y, h.minY + down * u, h.maxY - up * u))
            }
            at = inside(8, dy > 0 ? 72 : 100, dy < 0 ? 6 : 20); back = inside(80, 105, dy < 0 ? 45 : 20)       // it is about 80 units tall, 90 wide, and stands 33 behind the point it goes to
            if !Self.holds(h, feet) { feet = CGPoint(x: at.x - dx * 130 * u, y: at.y - dy * 100 * u); jump = feet }
        }
        age += dt
        if !struck, age > 0.45 || age > 0.08 && hypot(feet.x - at.x, feet.y - at.y) < 46 * u { struck = true; hit = heading; at = back }
    }
}
