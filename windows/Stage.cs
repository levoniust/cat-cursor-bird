using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// Which screens are filled by a full-screen program: a game, a film, a presentation.
static class Stage
{
    public struct Screen { public Native.RECT r; public bool taken; }
    /// One window. ghost: cannot be the program somebody is using (see-through for the mouse, part of Windows, or hidden). framed: has a title bar, so it is only maximized. front: the one in use.
    public struct Pane { public Native.RECT r; public bool ghost, framed, front; }

    /// `panes` from front to back. A small window left on top changes nothing, unless it is the one in use.
    public static bool Taken(Native.RECT s, IEnumerable<Pane> panes)
    {
        foreach (var p in panes)
        {
            double w = Math.Min(p.r.r, s.r) - Math.Max(p.r.l, s.l), h = Math.Min(p.r.b, s.b) - Math.Max(p.r.t, s.t); if (p.ghost || w <= 0 || h <= 0) continue;
            if (!p.framed && p.r.l <= s.l && p.r.t <= s.t && p.r.r >= s.r && p.r.b >= s.b) return true;
            if (p.front || w * h > 0.6 * (s.r - s.l) * (s.b - s.t)) return false;
        }
        return false;
    }

    static readonly string[] Shell = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "ForegroundStaging", "MultitaskingViewFrame" };
    public static List<Screen> Now()
    {
        var panes = new List<Pane>(); var front = Native.GetForegroundWindow(); var name = new StringBuilder(64);
        Native.EnumWindows((h, _) =>
        {
            if (!Native.IsWindowVisible(h) || Native.IsIconic(h) || !Native.GetWindowRect(h, out var r) || r.r - r.l < 40 || r.b - r.t < 40) return true;
            int style = Native.GetWindowLong(h, -16), ex = Native.GetWindowLong(h, -20); name.Clear(); Native.GetClassName(h, name, 64);
            bool hidden = Native.DwmGetWindowAttribute(h, 14, out int cloaked, 4) == 0 && cloaked != 0;
            panes.Add(new Pane { r = r, front = h == front, framed = (style & 0xC00000) == 0xC00000, ghost = hidden || (ex & (0x20 | 0x80 | 0x08000000)) != 0 || Shell.Contains(name.ToString()) });       // click-through, tool window, never active
            return true;
        }, IntPtr.Zero);
        var l = new List<Screen>(); var mine = front == IntPtr.Zero || Native.SHQueryUserNotificationState(out int q) != 0 || q != 3 ? IntPtr.Zero : Native.MonitorFromWindow(front, 2);        // 3: a game that has the screen to itself
        Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr m, IntPtr dc, ref Native.RECT r, IntPtr _) => { l.Add(new Screen { r = r, taken = m == mine || Taken(r, panes) }); return true; }, IntPtr.Zero);
        return l;
    }
}

/// A screen with a full-screen program is a wall for the pet. When the pointer goes there, the pet runs into the edge of its own screen, falls over, and waits on that side. Pixels, y down.
sealed class Wall
{
    public enum State { open, up, gone }        // gone: no screen left to stand on
    public State now = State.open;
    public P2 at;                               // where the pet should go instead of to the pointer
    public P2? jump;                            // set for one frame: the pet was on the wrong side, so it starts here
    public float? hit;                          // set for the one frame it hits the wall: which way it was running
    Native.RECT home; bool known, struck; double age; P2 back; float heading;

    static bool Holds(Native.RECT r, double x, double y) => x >= r.l && x < r.r && y >= r.t && y < r.b;
    static double Far(Native.RECT r, P2 p) => M.hypot(Math.Max(0, Math.Max(r.l - p.x, p.x - r.r)), Math.Max(0, Math.Max(r.t - p.y, p.y - r.b)));
    static double Between(double x, double a, double b) => a > b ? (a + b) / 2 : Math.Max(a, Math.Min(b, x));

    /// `unit`: pixels per canvas unit on a screen. `feet`: where the pet stands.
    public void Step(double dt, P2 pointer, List<Stage.Screen> screens, Func<Native.RECT, double> unit, P2 feet)
    {
        jump = null; hit = null;
        int here = screens.FindIndex(s => Holds(s.r, pointer.x, pointer.y));
        if (here < 0 || !screens[here].taken) { now = State.open; if (here >= 0) { home = screens[here].r; known = true; } return; }
        var free = screens.Where(s => !s.taken).Select(s => s.r).ToList(); if (free.Count == 0) { now = State.gone; return; }
        bool stay = known && free.Any(r => r.l == home.l && r.t == home.t && r.r == home.r && r.b == home.b);
        if (now != State.up || !stay)
        {
            if (!stay) home = free.OrderBy(r => Far(r, pointer)).First();
            known = true; now = State.up; age = 0; struck = false; double u = unit(home);
            double ox = pointer.x < home.l ? pointer.x - home.l : pointer.x >= home.r ? pointer.x - home.r + 1 : 0, oy = pointer.y < home.t ? pointer.y - home.t : pointer.y >= home.b ? pointer.y - home.b + 1 : 0;
            bool side = Math.Abs(ox) >= Math.Abs(oy); int dx = side ? Math.Sign(ox) : 0, dy = side ? 0 : Math.Sign(oy);
            heading = dx > 0 ? 0 : dx < 0 ? M.PI : dy < 0 ? 1.57f : -1.57f;
            P2 In(double gap, double up, double down) => new P2(Between(pointer.x, home.l + (dx < 0 ? gap : 80) * u, home.r - (dx > 0 ? gap : 80) * u), Between(pointer.y, home.t + up * u, home.b - down * u));
            at = In(8, dy < 0 ? 72 : 100, dy > 0 ? 6 : 20); back = In(80, 105, dy > 0 ? 45 : 20);      // it is about 80 units tall, 90 wide, and stands 33 behind the point it goes to
            if (!Holds(home, feet.x, feet.y)) jump = feet = new P2(at.x - (dx == 0 ? 0 : dx * 130) * u, at.y - dy * 100 * u);
        }
        age += dt;
        if (!struck && (age > 0.45 || age > 0.08 && M.hypot(feet.x - at.x, feet.y - at.y) < 46 * unit(home))) { struck = true; hit = heading; at = back; }
    }
}
