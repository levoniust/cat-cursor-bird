using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Threading;

/// The Mac app's checks, plus a few that only make sense on Windows. A scripted mouse is used, so the real pointer never moves.
static class SelfTest
{
    static readonly StringBuilder log = new StringBuilder(); static bool ok = true;
    static void Check(string n, bool b, object note = null) { log.AppendLine((b ? "PASS " : "FAIL ") + n + "  " + note); ok &= b; }
    static MouseSample At(double x, double y) => new MouseSample { p = new P2(x, y) };
    static HashSet<Act> Go(double secs, Follower f, Func<double, int, MouseSample> g) { var s = new HashSet<Act>(); for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); s.Add(f.anim.act); } return s; }
    static Follower Fresh() { var f = new Follower { size = 0.72 }; f.jump(new P2(500, 500)); Go(1.5, f, (t, i) => At(500, 500)); return f; }
    static List<Act> Cues(double secs, Func<double, int, MouseSample> g) { var f = Fresh(); var l = new List<Act>(); for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); if (f.cue is Act a) l.Add(a); } return l; }

    public static bool Logic(string path)
    {
        var f = Fresh(); Check("settles to idle", f.anim.act == Act.idle, f.anim.act);
        var paw = Rig.ProjectGround(M.cos(f.anim.heading) * 33, M.sin(f.anim.heading) * 33);
        Check("paws rest on the pointer", M.hypot(f.pos.x + paw.x * 0.72 - 500, f.pos.y + paw.y * 0.72 - 501) < 2);
        foreach (var (n, x, y) in new[] { ("right", 900.0, 500.0), ("left", 100, 500), ("up", 500, 900), ("down", 500, 100) }) { f = Fresh(); var r = Go(0.6, f, (t, i) => At(x, y)); Check("runs " + n, r.Contains(Act.run)); Check("catches up " + n, M.hypot(f.pos.x - x, f.pos.y - y) < 45, f.gap); }
        foreach (var (n, a) in new[] { ("right", 0f), ("left", M.PI), ("up", M.PI / 2), ("down", -M.PI / 2) }) foreach (var v in new[] { 60.0, 150, 400 })
            { f = Fresh(); Go(1, f, (t, i) => At(500 + Math.Cos(a) * v * t, 500 + Math.Sin(a) * v * t)); Check($"faces {n} when going {n} at {v}", M.abs(M.wrapAngle(f.anim.heading - a)) < 0.3f, f.anim.heading); }
        f = Fresh(); float worst = 0; Go(20, f, (t, i) =>
        {
            var m = At(500 + 380 * Math.Sin(t * 3.1) * Math.Cos(t * 1.7), 500 + 300 * Math.Sin(t * 2.3)); m.leftClicks = i % 47 == 0 ? 1 : 0; m.scroll = i % 200 < 30 ? 6 : 0;
            var p = f.anim.pose; worst = new[] { worst, p.head.Length, p.hip.Length, p.chest.Length, p.fl.Length }.Max(); if (float.IsNaN(worst)) worst = 999; return m;
        }); Check("body holds together", worst < 95, worst);
        f = Fresh(); for (int i = 0; i < 40; i++) { var m = At(900, 500); m.leftClicks = 1; f.step(0.5, m); } Check("survives a slow computer", f.anim.pose.head.Length < 95);
        // The snake: its body lies on the path it took, it rolls on the right side, and its tail stays out of its body.
        var snake = Style.Builtins.First(x => x.animal == Animal.snake); Follower Snake() { var q = new Follower { size = 0.72 }; q.anim.kind = Animal.snake; q.jump(new P2(500, 500)); Go(1.5, q, (t, i) => At(500, 500)); return q; }
        foreach (int way in new[] { 1, -1 })
        {
            f = Snake(); float most = 0, wrong = 0; Go(4, f, (t, i) => { if (t > 1.5) { float b = -f.anim.pose.bendB.x * way; most = Math.Max(most, b); wrong = Math.Min(wrong, b); } return At(500 + 170 * Math.Sin(t * 3 * way), 670 - 170 * Math.Cos(t * 3)); }); Check("snake bends along a circle " + way, most > 0.6f && wrong > -0.1f, most + " " + wrong);
            f = Snake(); Go(0.8, f, (t, i) => { var m = At(500, 500); m.scroll = i % 4 == 0 ? -6 * way : 0; return m; }); Check(way > 0 ? "snake rolls on its back when you scroll down" : "snake rolls on its belly when you scroll up", f.anim.pose.side * way > 0.9f && f.anim.pose.hoop > 0.9f, f.anim.pose.side);
        }
        foreach (var act in new[] { Act.sit, Act.purr, Act.meow, Act.bothPaws, Act.fall })
        {
            var an = new Animator { kind = Animal.snake }; for (int i = 0; i < 60; i++) an.step(1 / 60f); an.play(act); float least = 99;
            for (int i = 0; i < 420; i++)
            {
                an.step(1 / 60f); var body = Rig.Build(an.pose, snake, an.heading, an.eyes, -1, an.time).prims.Where(x => (int)x.info.x == (int)Part.tail).ToList(); var tip = body[body.Count - 1].b;
                foreach (var x in body.Take(18)) { float px = x.a.x - tip.x, py = x.a.y - tip.y, pz = x.a.z - tip.z; least = Math.Min(least, (float)Math.Sqrt(px * px + py * py + pz * pz) - x.a.w); }
            }
            Check("snake's tail stays out of its body: " + act, least > -1.5f, least);
        }
        f = Fresh(); Check("slow move walks", Go(1, f, (t, i) => At(500 + 90 * t, 500)).Contains(Act.walk));
        MouseSample Still500(Action<int, Box> c, int i) { var b = new Box { m = At(500, 500) }; c(i, b); return b.m; }
        bool Does(double secs, Act a, Action<int, Box> c) { f = Fresh(); return Go(secs, f, (t, i) => Still500(c, i)).Contains(a); }
        Check("left click", Does(0.1, Act.leftPaw, (i, b) => b.m.leftClicks = i == 2 ? 1 : 0)); Check("right click", Does(0.1, Act.rightPaw, (i, b) => b.m.rightClicks = i == 2 ? 1 : 0)); Check("middle click", Does(0.1, Act.bothPaws, (i, b) => b.m.otherClicks = i == 2 ? 1 : 0));
        f = Fresh(); Check("drag", Go(0.5, f, (t, i) => { var m = At(500 + 100 * t, 500); m.left = true; m.leftClicks = i == 0 ? 1 : 0; return m; }).Contains(Act.drag));
        Go(1, f, (t, i) => At(550, 500)); Check("drag ends", f.anim.act == Act.idle, f.anim.act);
        foreach (var kind in new[] { Animal.cat, Animal.bird, Animal.lizard, Animal.snake })
        {
            f = Fresh(); f.anim.kind = kind; var s0 = Go(1, f, (t, i) => { var m = At(500 + 150 * t, 500); m.right = true; m.rightClicks = i == 0 ? 1 : 0; return m; });
            Check("walks while the right button is held: " + kind, s0.Contains(Act.rightPaw) && f.anim.act == Act.walk, f.anim.act);
        }
        // The dragon's tongue, the bird's right foot and the snake's tail stay on the pointer while the right button is held.
        foreach (var kind in new[] { Animal.lizard, Animal.bird, Animal.snake })
        {
            var its = Style.Builtins.First(x => x.animal == kind);
            float Off(P2 p)
            {
                var g = Rig.Build(f.anim.pose, its, f.anim.heading, f.anim.eyes, -1, f.anim.time); var ends = g.prims.Where(x => (int)x.info.x == (int)(kind == Animal.lizard ? Part.tongue : kind == Animal.snake ? Part.tail : Part.forelow)).ToList();
                if (ends.Count == 0) return 999; var e = ends[ends.Count - 1].b; if (kind == Animal.bird) e.y -= 3.2f;      // its ankle is above its toes
                return (float)M.hypot(f.pos.x + (e.x - Rig.OriginX) * 0.72 - p.x, f.pos.y + (e.y - Rig.OriginY) * 0.72 - p.y);
            }
            foreach (var (name, course) in new (string, Func<double, P2>)[] { ("held still", t => new P2(500, 500)), ("dragged", t => new P2(500 + 170 * t, 500)), ("in a circle", t => new P2(500 + 100 * Math.Sin(t * 2.5), 600 - 100 * Math.Cos(t * 2.5))), ("fast", t => new P2(500 - 900 * t, 500 + 200 * t)), ("to and fro", t => new P2(500 + 150 * Math.Sin(t * 4), 500 + 10 * t)) })
            {
                f = new Follower { size = 0.72 }; f.anim.kind = kind; f.jump(new P2(500, 500)); Go(1.5, f, (t, i) => At(500, 500)); float most = 0, astray = 0; int away = 0; P2 pointer = new P2(500, 500);
                Go(3, f, (t, i) => { if (t > 0.17) { most = Math.Max(most, Off(pointer)); var q = f.anim.pose; astray = Math.Abs(M.wrapAngle(q.headYaw - (float)Math.Atan2(q.aim.y - q.head.y, q.aim.x - q.head.x))); if (astray > 0.6f && M.hypot(q.aim.y - q.head.y, q.aim.x - q.head.x) > 30) away++; } pointer = course(t); var m = At(pointer.x, pointer.y); m.right = true; m.rightClicks = i == 0 ? 1 : 0; return m; }); Check(kind + " keeps hold of the pointer, " + name, most < 3, most); if (kind == Animal.snake) Check("snake looks at the pointer, " + name, away < (name == "to and fro" ? 40 : 18), away + " frames of 170 not");      // to and fro: four half turns of its head
            }
        }
        foreach (var kind in new[] { Animal.bird, Animal.snake })
        {
            f = Fresh(); f.anim.kind = kind; float top = 0, ground = 99, high = 0, low = 9; Go(3, f, (t, i) => { if (t > 1) { var q = f.anim.pose; top = Math.Max(top, q.lift); ground = Math.Min(ground, q.lift); high = Math.Max(high, q.arch); low = Math.Min(low, q.arch); } var m = At(500 + 90 * t, 500); m.right = true; m.rightClicks = i == 0 ? 1 : 0; return m; });
            if (kind == Animal.snake) { Check("a fast pointer makes the snake frantic", f.anim.effort > 0.2f, f.anim.effort); var calm = new Follower { size = 0.72 }; calm.anim.kind = kind; calm.jump(new P2(500, 500)); Go(3, calm, (t, i) => { var m = At(500 + 12 * t, 500); m.right = true; m.rightClicks = i == 0 ? 1 : 0; return m; }); Check("a slow one does not", calm.anim.effort < 0.15f, calm.anim.effort); }
            if (kind == Animal.bird) Check("bird hops after its other foot", top > 8 && ground < 4, top + " " + ground); else Check("snake inches backwards, tail first", high > 1.1f && low < 0.9f && Math.Cos(f.anim.heading) < -0.9 && f.pos.x < 740, high + " " + low + " " + f.anim.heading);
            Go(1.5, f, (t, i) => At(770 + 90 * t, 500)); Check("and moves as usual when you let go: " + kind, f.anim.act == Act.walk && f.anim.pose.lift < 1 && f.anim.pose.arch < 0.1f && f.anim.pose.grip < 0.05f && Math.Cos(f.anim.heading) > 0.7, f.anim.act + " " + f.anim.pose.arch + " " + f.anim.heading);
        }
        f = Fresh(); Go(1, f, (t, i) => { var m = At(500, 500); m.right = true; m.rightClicks = i == 0 ? 1 : 0; return m; }); Check("right button held still keeps the tap", f.anim.act == Act.rightPaw, f.anim.act); Go(1, f, (t, i) => At(500, 500));
        Check("scroll rolls", Does(0.4, Act.roll, (i, b) => b.m.scroll = 4)); Go(1, f, (t, i) => At(500, 500)); Check("roll ends", f.anim.act == Act.idle, f.anim.act);
        Check("volume talks", Does(0.1, Act.meow, (i, b) => b.m.volume = i == 1 ? 0.5f : (float?)null)); Check("busy waits", Does(0.2, Act.loading, (i, b) => b.m.busy = true));
        f = Fresh(); var s = Go(1.6, f, (t, i) => At(500 + 35 * Math.Sin(t * 2 * Math.PI * 3), 500)); Check("gentle shake purrs", s.Contains(Act.purr) && !s.Contains(Act.fall));
        f = Fresh(); s = Go(1.6, f, (t, i) => At(500 + 150 * Math.Sin(t * 2 * Math.PI * 4), 500)); Check("hard shake falls", s.Contains(Act.fall) && !s.Contains(Act.purr));
        foreach (var (n, wide, fast, a) in new[] { ("spinning", 150.0, 4.0, Act.fall), ("purring", 35.0, 3.0, Act.purr) })
        {
            f = Fresh(); for (int i = 0; i < 200 && f.anim.act != a; i++) f.step(1 / 60.0, At(500 + wide * Math.Sin(i / 60.0 * 2 * Math.PI * fast), 500));
            int stalls = 0, busy = 0; double far = 0; for (int i = 0; i < 100; i++) { double q = i / 60.0 * 2.2; var p = f.pos; f.step(1 / 60.0, At(500 + 400 * Math.Sin(q), 900 - 400 * Math.Cos(q))); if (f.anim.act == a) busy++; if (i > 30) { far = Math.Max(far, f.gap); if (M.hypot(f.pos.x - p.x, f.pos.y - p.y) < 2) stalls++; } }
            Check("glides along while " + n, stalls == 0 && busy == 100 && far < 260, $"{stalls} stalls, {busy} frames, {far:0} away");
        }
        f = Fresh(); s = Go(60, f, (t, i) => At(500, 500)); Check("sits, then sleeps", s.Contains(Act.sit) && f.anim.act == Act.sleep); Check("wakes", Go(0.3, f, (t, i) => At(530, 500)).Contains(Act.wake));
        f = Fresh(); f.allowSleep = false; Check("no nap when off", !Go(60, f, (t, i) => At(500, 500)).Contains(Act.sleep));
        Follower Left(Plaything toy) { var q = Fresh(); q.toy = toy; return q; }
        f = Left(Plaything.yarn); Check("does not play too soon", !Go(8, f, (t, i) => At(500, 500)).Contains(Act.play)); s = Go(40, f, (t, i) => At(500, 500));
        Check("plays when left alone, with breaks", s.Contains(Act.play) && s.Contains(Act.sit) && !s.Contains(Act.sleep)); Go(40, f, (t, i) => At(500, 500)); Check("sleeps after playing", f.anim.act == Act.sleep);
        f = Left(Plaything.fish); Check("plays nothing while you type", !Go(60, f, (t, i) => { var m = At(500, 500); m.typed = i % 60 == 0; return m; }).Contains(Act.play));
        foreach (var toy in Toys.Real)
        {
            f = Left(toy); Go(18, f, (t, i) => At(500, 500)); Check("plays with " + toy, f.anim.act == Act.play && f.anim.toy == toy && f.anim.toyShow > 0.95f);
            float jump = 0, body = 0; var old = toy.At(0).p; for (int i = 1; i < 3000; i++) { var here = toy.At(i / 120f).p; jump = Math.Max(jump, (here - old).Length); old = here; }
            var a = new Animator { toys = toy }; a.play(Act.play); for (int i = 0; i < 1500; i++) { a.step(1 / 60f); body = new[] { body, a.pose.head.Length, a.pose.fl.Length, a.pose.hl.Length }.Max(); }
            Check(toy + " moves smoothly", jump < 5 && body < 95, jump + " " + body);
            Go(0.1, f, (t, i) => At(560, 500)); Check("drops the " + toy + " when the mouse moves", f.anim.act != Act.play); Go(0.4, f, (t, i) => At(560, 500)); Check("and it is gone", f.anim.toyShow < 0.02f);
        }
        f = Left(Plaything.none); Check("no toy, no play", !Go(39, f, (t, i) => At(500, 500)).Contains(Act.play)); f = Left(Plaything.any); Go(18, f, (t, i) => At(500, 500)); Check("surprise picks a real toy", Toys.Real.Contains(f.anim.toy) && f.anim.act == Act.play);
        Check("one sound per click", Cues(1, (t, i) => Still500((n, b) => b.m.leftClicks = n == 2 ? 1 : 0, i)).SequenceEqual(new[] { Act.leftPaw })); Check("one sound per scroll", Cues(1, (t, i) => Still500((n, b) => b.m.scroll = 4, i)).SequenceEqual(new[] { Act.roll }));
        Check("one sound per volume change", Cues(1, (t, i) => Still500((n, b) => b.m.volume = n == 1 ? 0.5f : (float?)null, i)).SequenceEqual(new[] { Act.meow }));
        Check("hard shake sounds once", Cues(1.6, (t, i) => At(500 + 150 * Math.Sin(t * 2 * Math.PI * 4), 500)).SequenceEqual(new[] { Act.fall })); Check("moving and resting are silent", Cues(60, (t, i) => At(500 + Math.Min(400, 300 * t), 500)).Count == 0);
        var broken = Sounds.Broken(); Check("every sound is there", broken.Length == 0, string.Join(" ", broken));
        f = Fresh(); Go(0.6, f, (t, i) => At(900, 500)); Go(1.5, f, (t, i) => At(900, 500)); Check("turns back to face you", M.abs(M.wrapAngle(f.anim.heading + 0.8f)) < 0.1f, f.anim.heading);
        var js = new System.Web.Script.Serialization.JavaScriptSerializer(); int lost = 0;
        for (int i = 0; i < 200; i++) { var r = Style.Surprise(); if (Style.FromJson(js.Deserialize<Dictionary<string, object>>(js.Serialize(r.ToJson()))).Key != r.Key) lost++; } Check("styles survive saving", lost == 0, lost);
        var mac = Style.FromJson(js.Deserialize<Dictionary<string, object>>("{\"id\":\"X\",\"name\":\"From a Mac\",\"animal\":\"fox\",\"pattern\":2,\"accessory\":\"bow\",\"fluff\":2.4000000953674316,\"nose\":true,\"emoji\":\"\U0001F438\"}")); Check("opens a style made on a Mac", mac.animal == Animal.fox && mac.pattern == Pattern.tuxedo && mac.accessory == Accessory.bow && mac.nose);
        // These have their own moves: every one must stay on the canvas, fit the shader's 100 bones and never jump.
        foreach (var mover in new[] { "jenday", "beardie", "cornsnake", "cleo" }.Select(id => Style.Builtins.First(x => x.id == id))) {
        float over = 0, leap = 0; int most = 0; string where = ""; foreach (float way in mover.animal == Animal.bird ? new[] { -2.3f } : new[] { 0, 0.8f, 1.57f, -2.3f }) foreach (Act act in Enum.GetValues(typeof(Act))) foreach (var toy in act == Act.play ? Toys.Real : new[] { Plaything.yarn })
        {
            var a = new Animator { kind = mover.animal, heading = way, toys = toy, gait = act == Act.run ? 2.6f : 1.6f }; float upTo = over; for (int i = 0; i < 60; i++) a.step(1 / 60f); a.play(act); var before = a.pose.head;
            for (int i = 0; i < 420; i++)
            {
                a.step(1 / 60f); var r = Rig.Build(a.pose, mover, a.heading + a.spin, a.eyes, -1, a.time); most = Math.Max(most, r.prims.Count);
                foreach (var q in r.prims) over = new[] { over, -q.a.x + q.a.w, q.a.x + q.a.w - Rig.CanvasW, -q.a.y + q.a.w, q.a.y + q.a.w - Rig.CanvasH, -q.b.x + q.b.w, q.b.x + q.b.w - Rig.CanvasW, -q.b.y + q.b.w, q.b.y + q.b.w - Rig.CanvasH }.Max();
                leap = Math.Max(leap, (a.pose.head - before).Length); before = a.pose.head;
            }
            if (over > upTo) where = act + " " + toy + " " + way;
        }
        Check(mover.id + ": the moves fit and flow", over <= 0 && most <= 100 && leap < 14, over + " " + most + " " + leap + " " + where); }
        {   // The lists for the shader: the bone on top of any point must be in the list of its square, and everything drawn must lie inside the box.
            int gone = 0, looked = 0, longest = 0; var cells = new Cells();
            foreach (var look in new[] { "midnight", "fox", "santa", "jenday", "beardie", "cornsnake", "cleo" }.Select(id => Style.Builtins.First(x => x.id == id))) foreach (Act act in Enum.GetValues(typeof(Act)))
            {
                var a = new Animator { kind = look.animal, heading = (int)act * 0.7f }; a.play(act); for (int i = 0; i < 40; i++) a.step(1 / 60f);
                var l = Rig.Build(a.pose, look, a.heading + a.spin, a.eyes, -1, a.time).prims; cells.Fill(l, l.Count, 3.4f, 0.5f); int side = cells.data[4]; float w = (cells.right - cells.left) / side, h = (cells.top - cells.bottom) / side;
                for (float x = 1; x < Rig.CanvasW; x += 3) for (float y = 1; y < Rig.CanvasH; y += 3)
                {
                    int top = -1; float best = -1e9f;
                    for (int i = 0; i < l.Count; i++)
                    {
                        var q = l[i]; float dx = q.b.x - q.a.x, dy = q.b.y - q.a.y, t = M.clamp01(((x - q.a.x) * dx + (y - q.a.y) * dy) / Math.Max(dx * dx + dy * dy, 1e-3f)), r = q.a.w + (q.b.w - q.a.w) * t, ex = x - q.a.x - dx * t, ey = y - q.a.y - dy * t, in2 = r * r - ex * ex - ey * ey;
                        if (in2 > 0 && q.a.z + (q.b.z - q.a.z) * t + (float)Math.Sqrt(in2) is float z && z > best) { best = z; top = i; }
                    }
                    if (top < 0) continue; looked++; int cx = (int)Math.Floor((x - cells.left) / w), cy = (int)Math.Floor((y - cells.bottom) / h); if (cx < 0 || cy < 0 || cx >= side || cy >= side) { gone++; continue; }
                    int head = (2 + cy * side + cx) * 4; longest = Math.Max(longest, cells.data[head + 1]); if (!cells.data.Skip(cells.data[head]).Take(cells.data[head + 1]).Contains(top)) gone++;
                }
            }
            Check("no bone is missing from the shader's lists", gone == 0 && looked > 10000, gone + " of " + looked + ", longest " + longest);
        }
        {   // Full-screen programs: which screens are taken, and what the pet does about it.
            Native.RECT R(int l, int t, int r, int b) => new Native.RECT { l = l, t = t, r = r, b = b };
            Native.RECT one = R(0, 0, 2560, 1440), two = R(2560, 0, 5120, 1440); Stage.Pane P(Native.RECT r, bool front = false, bool framed = false, bool ghost = false) => new Stage.Pane { r = r, front = front, framed = framed, ghost = ghost };
            Check("a borderless game takes its screen, not the other", Stage.Taken(one, new[] { P(one, true) }) && !Stage.Taken(two, new[] { P(one, true) }));
            Check("it still does while you work on the other screen", Stage.Taken(one, new[] { P(R(3000, 100, 4000, 900), true, true), P(one) }));
            Check("a maximized window takes nothing", !Stage.Taken(one, new[] { P(R(-8, -8, 2568, 1448), true, true) }) && !Stage.Taken(one, new[] { P(R(0, 0, 2560, 1400), true) }));
            Check("a window in use in front of a game brings the pet back", !Stage.Taken(one, new[] { P(R(500, 300, 1500, 1000), true, true), P(one) }) && Stage.Taken(one, new[] { P(R(2200, 1200, 2500, 1400), false, true), P(one) }));
            Check("a covered game takes nothing", !Stage.Taken(one, new[] { P(R(-8, -8, 2568, 1400), false, true), P(one) })); Check("see-through helpers take nothing", !Stage.Taken(one, new[] { P(one, false, false, true) }));

            // Runs the pet with the pointer going from screen two to the game on screen one and back.
            string Trip(Native.RECT game, Native.RECT free, P2 a, P2 b, out bool ok)
            {
                var w = new Wall(); var f = new Follower { size = 0.72 }; var l = new List<Stage.Screen> { new Stage.Screen { r = game, taken = true }, new Stage.Screen { r = free } }; f.jump(new P2(a.x, -a.y)); int hits = 0, inside = 0, sounds = 0; double worst = 0; bool lay = false, slept = false;
                for (int i = 0; i < 60 * 60; i++)
                {
                    double t = i / 60.0; var c = t < 1 ? a : t < 50 ? b : a; w.Step(1 / 60.0, c, l, r => 0.72, new P2(f.pos.x, -f.pos.y)); var to = w.now == Wall.State.up ? w.at : c; if (w.jump is P2 j) f.jump(new P2(j.x, -j.y));
                    f.step(1 / 60.0, new MouseSample { p = new P2(to.x, -to.y), hit = w.hit }); if (w.hit != null) hits++; if (f.cue == Act.bonk) sounds++; double x = f.pos.x, y = -f.pos.y; if (x < free.l || x > free.r || y < free.t || y > free.b) inside++; lay |= f.anim.act == Act.bonk; slept |= f.anim.act == Act.sleep;
                    if (t > 4 && t < 50) worst = Math.Max(worst, Math.Max(Math.Max(free.l - (x - 45 * 0.72), x + 45 * 0.72 - free.r), Math.Max(free.t - (y - 85 * 0.72), y + 8 * 0.72 - free.b)));
                }
                ok = hits == 1 && sounds == 1 && inside == 0 && lay && slept && worst <= 0 && M.hypot(f.pos.x - a.x, -f.pos.y - a.y) < 40; return $"{hits} hits, {sounds} sounds, {inside} pictures inside the game, sticks out {worst:0.0}, slept {slept}, ends {M.hypot(f.pos.x - a.x, -f.pos.y - a.y):0} away";
            }
            var below = R(0, 1440, 2560, 2880);
            string why = Trip(one, two, new P2(3000, 700), new P2(1200, 700), out bool fine); Check("runs into a game on the left", fine, why); why = Trip(two, one, new P2(2000, 700), new P2(3500, 1430), out fine); Check("runs into a game on the right", fine, why);
            why = Trip(one, below, new P2(900, 2000), new P2(900, 300), out fine); Check("runs into a game above", fine, why); why = Trip(below, one, new P2(900, 700), new P2(5, 2500), out fine); Check("runs into a game below", fine, why);
            {
                var w = new Wall(); var l = new List<Stage.Screen> { new Stage.Screen { r = one } }; w.Step(0.02, new P2(500, 500), l, r => 1, new P2(500, 500)); bool open = w.now == Wall.State.open; l[0] = new Stage.Screen { r = one, taken = true }; w.Step(0.02, new P2(500, 500), l, r => 1, new P2(500, 500)); Check("with one screen it goes away", open && w.now == Wall.State.gone);
                l.Add(new Stage.Screen { r = two }); w = new Wall(); w.Step(0.02, new P2(500, 500), l, r => 1, new P2(500, 500)); Check("a game that opens on top of it throws it onto the other screen", w.now == Wall.State.up && w.jump is P2 j && j.x > two.l && j.x < two.r);
            }
            // Every comic word fits in the picture, in every language, and no word comes twice in a row.
            var bird = new Animator(); int last = -1, twice = 0; var all = new HashSet<int>(); for (int i = 0; i < 200; i++) { bird.play(Act.bonk, true); if (bird.pow == last) twice++; last = bird.pow; all.Add(last); } Check("the comic words change", twice == 0 && all.Count == Animator.Pows, twice + " " + all.Count);
            var cut = new List<string>(); string spoke = Lang.Now.id;
            foreach (var lang in Lang.All.Where(x => x.file == null)) { Lang.Use(lang.id); foreach (float h in new[] { 0, 1.57f, 3.14f, -1.57f }) for (int n = 0; n < Animator.Pows; n++) foreach (float t in new[] { 0.09f, 0.6f }) using (var c = new Surface(240, 220))
                {
                    var a = new Animator { heading = h }; a.play(Act.bonk); a.pow = n; a.t = t; c.Clear(); using (var g = Graphics.FromImage(c.bmp)) { Effects.Setup(g, 220, 1); Effects.Draw(g, a, Rig.Build(a.pose, Style.Builtins[0], h, a.eyes, -1, 0), Style.Builtins[0]); }
                    bool edge = false; for (int x = 0; x < 240; x++) edge |= c.bmp.GetPixel(x, 0).A > 0 || c.bmp.GetPixel(x, 219).A > 0; for (int y = 0; y < 220; y++) edge |= c.bmp.GetPixel(0, y).A > 0 || c.bmp.GetPixel(239, y).A > 0; if (edge) cut.Add($"{lang.id} {n + 1} {h} {t}");
                } }
            Lang.Use(spoke); Check("every comic word fits", cut.Count == 0, string.Join(", ", cut.Take(6)));
        }
        {   // Every setting in the editor must do something to the bird, and it copies the other pets now and then.
            var plain = Style.Builtins.First(x => x.animal == Animal.bird); var a = new Animator { kind = Animal.bird }; a.play(Act.meow); a.seek(0.4f);
            string Shape(Style look) => string.Join(" ", Rig.Build(a.pose, look, -2.3f, a.eyes, -1, a.time).prims.SelectMany(q => new[] { q.a.x, q.a.y, q.a.w, q.b.x, q.b.y, q.b.w }).Select(x => x.ToString("F2")));
            var idle = new List<string>(); foreach (var field in new[] { "chub", "head", "ears", "tail", "fluff" }) { var one = plain.Copy(); typeof(Style).GetField(field).SetValue(one, 1.3f); if (Shape(one) == Shape(plain)) idle.Add(field); }
            Check("every shape setting changes the bird", idle.Count == 0, string.Join(" ", idle));
            var b = new Animator { kind = Animal.bird }; var said = new List<string>(); for (int i = 0; i < 9; i++) { b.play(Act.meow, true); for (int k = 0; k < 90; k++) b.step(1 / 60f); said.Add(plain.Voice(b.echo).ToString()); b.play(Act.idle); }
            Check("the bird copies the others", string.Join(" ", said) == "bird bird cat bird bird dog bird bird fox", string.Join(" ", said));
            var named = plain.Copy(); named.word = "HELLO"; Check("a bird with its own word keeps it", named.Call(Animal.cat) == "HELLO" && named.Voice(Animal.cat) == Animal.bird && Style.Builtins[0].Voice(Animal.dog) == Animal.cat);
            b.play(Act.sit); for (int k = 0; k < 300; k++) b.step(1 / 60f); float fry = b.pose.snack; b.play(Act.walk); for (int k = 0; k < 40; k++) b.step(1 / 60f); Check("the bird eats a fry, and drops it to leave", fry > 0.4f && b.pose.snack < 0.05f, fry + " " + b.pose.snack);
        }
        foreach (var plain in new[] { "beardie", "cornsnake" }.Select(id => Style.Builtins.First(x => x.id == id)))
        {   // The reptiles: every setting does something, the voice is there, clothes fit within the bones, and each has its habit.
            var a = new Animator { kind = plain.animal }; a.play(Act.meow); a.seek(0.4f); string Shape(Style look) => string.Join(" ", Rig.Build(a.pose, look, -2.3f, a.eyes, -1, a.time).prims.SelectMany(q => new[] { q.a.x, q.a.y, q.a.w, q.b.x, q.b.y, q.b.w }).Select(x => x.ToString("F2")));
            var idle = new List<string>(); foreach (var field in new[] { "chub", "head", "ears", "tail", "fluff" }) { var one = plain.Copy(); typeof(Style).GetField(field).SetValue(one, 1.3f); if (Shape(one) == Shape(plain)) idle.Add(field); }
            Check("every shape setting changes the " + plain.animal, idle.Count == 0, string.Join(" ", idle)); Check("the " + plain.animal + " survives saving", Style.FromJson(plain.ToJson()).Key == plain.Key && plain.word == Style.Word(plain.animal) && !plain.nose);
            int bones = 0; foreach (Accessory w in Enum.GetValues(typeof(Accessory))) { var one = plain.Copy(); one.accessory = w; bones = Math.Max(bones, Rig.Build(a.pose, one, -2.3f, a.eyes, -1, a.time).prims.Count); } Check("the " + plain.animal + " fits with clothes on", bones <= 100, bones);
            float wave = 0, flick = 0, beard = a.pose.beard; a.play(Act.sit); for (int k = 0; k < 540; k++) { a.step(1 / 60f); wave = Math.Max(wave, Math.Max(a.pose.fl.z, a.pose.fr.z)); flick = Math.Max(flick, a.pose.tongue); } a.play(Act.walk); for (int k = 0; k < 40; k++) a.step(1 / 60f);
            Check(plain.animal == Animal.lizard ? "the dragon waves an arm and puffs up its beard" : "the snake flicks its tongue, coils up and unrolls", plain.animal == Animal.lizard ? wave > 40 && beard > 0.9f && a.pose.fl.z < 20 : flick > 0.7f && a.pose.coil < 0.1f, wave + " " + flick + " " + beard + " " + a.pose.coil);
        }
        {   // Two birds: the jenday comes first, and one can be turned into the other.
            var birds = Style.Builtins.Where(x => x.animal == Animal.bird).ToList(); var other = birds[1].Copy(); other.Become("jenday"); var old = new Dictionary<string, object> { ["animal"] = "bird" };
            Check("the jenday is the first bird", string.Join(" ", birds.Select(x => x.id)) == "jenday conure" && string.Join(" ", Style.Breeds) == "jenday conure" && birds[0].breed == 1 && birds[1].breed == 0);
            { var c = Style.Builtins.First(x => x.id == "cornsnake").Copy(); c.Become("cleo"); Check("Cleo is the first snake, and a corn snake can become her", Style.Snakes[0] == "cleo" && Style.Builtins.First(x => x.animal == Animal.snake).id == "cleo" && c.breed == 1 && c.fur == Style.Builtins.First(x => x.id == "cleo").fur && Style.Snakes.All(n => Style.Builtins.Any(x => x.id == n && x.animal == Animal.snake))); }
            Check("a bird can become the other", other.breed == 1 && other.fur == birds[0].fur && other.inner == birds[0].inner && Style.FromJson(other.ToJson()).breed == 1 && Style.FromJson(old).breed == 0);
            var hat = birds[0].Copy(); hat.accessory = Accessory.santa; int Crest(Style s) => Rig.Build(new Animator { kind = Animal.bird }.pose, s, -2.3f, EyeMode.open, -1, 0).prims.Count(q => (int)q.info.x == (int)Part.ear); Check("no crest under a hat", Crest(birds[0]) == 3 && Crest(hat) == 0); hat.accessory = Accessory.crown; int under = Crest(hat); hat.accessory = Accessory.tiara; Check("no crest under a crown, and one behind a tiara", under == 0 && Crest(hat) == 3);
        }
        {   // Crown and tiara: on every pet, within the bones, with jewels, and kept when saved.
            var bad = new List<string>(); int most = 0;
            foreach (var pet in Style.Builtins.Where(x => x.animal != Animal.picture)) foreach (var w in new[] { Accessory.crown, Accessory.tiara }) foreach (var act in new[] { Act.idle, Act.run, Act.meow, Act.play })
            {
                var one = pet.Copy(); one.accessory = w; var an = new Animator { kind = pet.animal }; an.play(act); an.seek(0.4f); var worn = Rig.Build(an.pose, one, -2.3f, an.eyes, -1, an.time); most = Math.Max(most, worn.prims.Count);
                int Of(Part part) => worn.prims.Count(q => (int)q.info.x == (int)part); if (worn.prims.Count > 100 || Of(Part.gem) != 6 || Of(w == Accessory.crown ? Part.gold : Part.silver) < 10 || Style.FromJson(one.ToJson()).accessory != w) bad.Add(pet.id + " " + w + " " + act);
            }
            Check("a crown and a tiara fit every pet", bad.Count == 0, most + " bones " + string.Join(", ", bad));
        }
        var conure = Style.Builtins.FirstOrDefault(x => x.id == "conure"); Check("conure is a bird that squawks", conure != null && conure.animal == Animal.bird && conure.word == "SQUAWK!" && Style.Word(Animal.bird) == "SQUAWK!");
        var a1 = new Model(); a1.set.sounds = false; a1.set.saver = true; a1.set.soundVolume = 0.3; a1.Select("marmalade"); a1.Edit(x => x.fur = "3366FF"); a1.Edit(x => x.name = "Blue"); Check("editing a built-in makes one copy", a1.custom.Count == 1 && a1.Current.name == "Blue" && Style.Builtins[1].fur == "F08C2E");
        a1.Save(); var b1 = new Model(); Check("settings and styles survive a restart", b1.custom.Count == 1 && b1.Current.Key == a1.Current.Key && !b1.set.sounds && b1.set.saver && b1.set.soundVolume == 0.3); b1.Remove(b1.Current); Check("delete falls back to Midnight", b1.custom.Count == 0 && b1.Current.id == "midnight"); b1.Save();
        var en = Lang.English.texts; var ids = Lang.All.Where(l => l.file == null).Select(l => l.id).ToArray(); Check("ships five languages", new[] { "en", "zh-Hans", "fr", "ja", "es" }.All(ids.Contains), string.Join(" ", ids));
        foreach (var l in Lang.All.Where(l => l.file == null && l.id != "en")) { var gone = en.Keys.Where(k => Language.Base(k) == k && !l.texts.ContainsKey(k)).ToArray(); Check(l.code + " is complete", gone.Length == 0, string.Join(" ", gone)); }
        var need = Enum.GetNames(typeof(Act)).Select(x => "move." + x).Concat(Enum.GetNames(typeof(Plaything)).Select(x => "toy." + x)).Concat(Enum.GetNames(typeof(Animal)).Select(x => "animal." + x)).Concat(Enum.GetNames(typeof(Pattern)).Select(x => "pattern." + x)).Concat(Enum.GetNames(typeof(Accessory)).Select(x => "wear." + x)).Concat(Style.Builtins.Select(x => "style." + x.id)).Where(k => !en.ContainsKey(k)).ToArray(); Check("every move and style has a text", need.Length == 0, string.Join(" ", need));
        Lang.Use("en"); Check("English stays as it was", Style.Builtins.All(x => x.Title == x.name && x.Says == x.word) && Lang.L("menu.off") == "Turn off" && Lang.L("cursor.login") == "Open when I sign in");
        string Finds(params string[] w) => Lang.Match(w)?.id;
        Check("follows the computer", Finds("fr-CA") == "fr" && Finds("zh-CN") == "zh-Hans" && Finds("es-MX") == "es" && Finds("ja") == "ja" && Finds("xx", "ja-JP") == "ja" && Finds("en-GB", "fr") == "en" && Finds("") == null); Check("Traditional Chinese readers don't get Simplified", Finds("zh-Hant-TW") == null && Finds("zh-HK") == null);
        Lang.Use("fr"); var own = Style.Builtins[8].Copy(); string was = own.Title; own.id = "X"; own.word = "Hello"; Check("built-in styles are translated, own names and words are not", was == "Ours" && own.Title == "Bear" && own.Says == "Hello" && Style.Builtins[8].Says == "GROAR !");
        Check("a copy of a copy keeps its name", Model.CopyName("Ours") == "Ours à moi" && Model.CopyName("Ours à moi") == "Ours à moi"); Check("fills in words", Lang.L("delete.ask", "name", "{name} $1") == "Supprimer « {name} $1 » ?");
        Language Read(string t) { try { return new Language(t, "t", null, en); } catch (Language.Problem) { return null; } }
        var bits = Read("{\"language\":\"Test\",\"code\":\"xx\",\"texts\":{\"tab.style\":\"Look\",\"delete.ask\":\"Gone?\",\"nonsense\":\"x\",\"tab.cursor\":5,\"edit.nose\":\" \"}}"); Check("keeps only the good lines of a file", bits != null && bits.texts.Count == 1 && bits.texts["tab.style"] == "Look");
        Check("refuses broken files", Read("{") == null && Read("[]") == null && Read("{\"texts\":{\"tab.style\":\"x\"}}") == null && Read("{\"language\":\"A\",\"texts\":{}}") == null); Check("the file to translate opens again", Read(Lang.Template())?.texts.Count == en.Count && Lang.Template().Contains("My language"));
        string mineFile = Path.Combine(Store.Folder, "in.txt"); File.WriteAllText(mineFile, "{\"language\":\"Nederlands\",\"code\":\"nl\",\"author\":\"../../An na\",\"texts\":{\"tab.style\":\"Stijl\"}}"); var nl = Lang.Add(mineFile); int had = Lang.All.Count; Lang.Add(mineFile);
        b1.Speak(nl.id); Check("somebody's own language works", Lang.L("tab.style") == "Stijl" && Lang.L("tab.cursor") == "Cursor" && Finds("nl-BE") == nl.id, nl.id); Check("its file stays in its folder", Path.GetFullPath(Path.GetDirectoryName(nl.file)) == Path.GetFullPath(Lang.Folder)); Check("adding it again replaces it", Lang.All.Count == had);
        b1.Save(); Lang.Use("en"); var again = new Model(); Check("the language is remembered", again.set.language == nl.id && Lang.Now.id == nl.id); Lang.Remove(nl); again.Speak(""); Check("a language can be removed", Lang.All.Count == had - 1 && Lang.Now.file == null); again.Speak("en"); again.Save();
        b1.AtLogin = true; bool on = b1.AtLogin; b1.AtLogin = false; Check("opens at sign-in, and can be turned off", on && !b1.AtLogin);
        File.WriteAllText(path, log.ToString()); return ok;
    }
    sealed class Box { public MouseSample m; }

    static void Shot(string path) { var b = System.Windows.Forms.Screen.PrimaryScreen.Bounds; using (var i = new Bitmap(b.Width, b.Height)) { using (var g = Graphics.FromImage(i)) g.CopyFromScreen(b.X, b.Y, 0, 0, b.Size); i.Save(path, ImageFormat.Png); } }

    /// Puts the real overlay on the real screen, first with a scripted pointer, then with simulated mouse input.
    public static bool Screen(string dir)
    {
        var area = System.Windows.Forms.Screen.PrimaryScreen.Bounds; double cx = area.Width / 2.0, cy = -area.Height / 2.0; var seen = new HashSet<Act>(); int n = 0, frames = 0; double next = 0; var end = new ManualResetEvent(false);
        var model = new Model(); model.set.sounds = false; model.Select("marmalade");
        var o = new Overlay(model) { done = () => end.Set() };
        o.script = t =>
        {
            var m = At(cx, cy);
            if (t < 1.5) m.p = new P2(cx + 300 * Math.Cos(t * 3), cy + 160 * Math.Sin(t * 3));
            else if (t < 3) m.leftClicks = t > 2.2 && !seen.Contains(Act.leftPaw) ? 1 : 0;
            else if (t < 4) m.scroll = 5;
            else if (t < 5.5) m.volume = t > 4.4 && !seen.Contains(Act.meow) ? 0.8f : (float?)null;
            else if (t < 7) m.p = new P2(cx + 160 * Math.Sin(t * 25), cy);
            else if (t > 10) return null;
            return m;
        };
        o.watch = (t, s, f) => { frames++; seen.Add(f.anim.act); if (t > next) { next = t + 0.5; s.bmp.Save(Path.Combine(dir, $"frame{++n:00}.png"), ImageFormat.Png); } };
        var w = System.Diagnostics.Stopwatch.StartNew(); o.Start(); Thread.Sleep(4800); Shot(Path.Combine(dir, "screen.png")); end.WaitOne(20000); double secs = w.Elapsed.TotalSeconds; o.Stop();
        Check("the cat runs on screen", o.failed == null && frames > 50, $"{frames} frames in {secs:0.0} s, software drawing: {Renderer.Shared.Software} {o.failed}");
        foreach (var a in new[] { Act.run, Act.leftPaw, Act.roll, Act.meow, Act.fall }) Check("shows " + a, seen.Contains(a));

        // Real input, sent through Windows itself
        long arrow = SystemPointer.Fingerprint(); seen.Clear(); o = new Overlay(model); o.watch = (t, s, f) => { lock (seen) seen.Add(f.anim.act); };
        o.Start(); Thread.Sleep(1500); long dot = SystemPointer.Fingerprint(); Check("the arrow turns into a dot", dot != arrow);
        Thread.Sleep(9000); Check("Windows does not think the resting pet hangs", !o.Hung);
        void Send(int x, int y, int data, int flags) => Native.SendInput(1, new[] { new Native.MOUSEINPUT { dx = x, dy = y, data = data, flags = flags } }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MOUSEINPUT)));
        void Move(double x, double y) => Send((int)(x * 65535), (int)(y * 65535), 0, 0x8001);
        bool Saw(Act a) { lock (seen) return seen.Contains(a); }
        for (int i = 0; i < 40; i++) { Move(0.3 + i * 0.01, 0.5); Thread.Sleep(15); } Thread.Sleep(900); Native.GetCursorPos(out var at); Check("simulated mouse moves the pointer", Math.Abs(at.x - 0.69 * area.Width) < 5, at.x); Check("follows the real pointer", Saw(Act.run) || Saw(Act.walk)); double S = Native.Scale(at);
        Check("stands at the real pointer", M.hypot(o.follower.pos.x - at.x / S, o.follower.pos.y + at.y / S) < 45, $"{o.follower.pos.x:0},{o.follower.pos.y:0} pointer {at.x},{at.y}"); Shot(Path.Combine(dir, "live.png"));
        Send(0, 0, 0, 0x8); Send(0, 0, 0, 0x10); Thread.Sleep(600); Check("hears a right click", Saw(Act.rightPaw));
        for (int i = 0; i < 6; i++) { Send(0, 0, -120, 0x800); Thread.Sleep(60); } Thread.Sleep(300); Check("hears scrolling", Saw(Act.roll));
        o.ToggleYarn(); Thread.Sleep(500); Check("throws the yarn", o.HasYarn && o.failed == null); Shot(Path.Combine(dir, "yarn.png")); o.ToggleYarn(); Thread.Sleep(300); Check("puts the yarn away", !o.HasYarn);
        model.set.hidePointer = false; Thread.Sleep(500); Check("shows the arrow when asked", SystemPointer.Fingerprint() == arrow); model.set.hidePointer = true; Thread.Sleep(500);
        // Typing hides everything, but clicks in an administrator program must not be mistaken for typing.
        void Key() { foreach (int up in new[] { 0, 2 }) Native.SendInput(1, new[] { new Native.MOUSEINPUT { type = (IntPtr)1, dx = 0x10, dy = up } }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MOUSEINPUT))); }
        bool Soon(Func<bool> f) => SpinWait.SpinUntil(() => { Thread.Sleep(30); return f(); }, 3000);
        Check("asks Windows what it may hear", Reach.Now() == Hearing.all, Reach.Now());
        Key(); Check("typing hides the dot", Soon(() => SystemPointer.Fingerprint() != dot && SystemPointer.Fingerprint() != arrow));
        o.hearing = () => Hearing.administrator; Check("the dot is back in an administrator program", Soon(() => SystemPointer.Fingerprint() == dot));
        Key(); Thread.Sleep(700); Check("and stays there", SystemPointer.Fingerprint() == dot);
        o.hearing = () => Hearing.elsewhere; Check("the permission screen gets the normal arrow", Soon(() => SystemPointer.Fingerprint() == arrow));
        o.hearing = () => Hearing.all; Check("and the dot returns after it", Soon(() => SystemPointer.Fingerprint() == dot));
        o.Stop(); Check("gives the arrow back", SystemPointer.Fingerprint() == arrow); Check("no errors", o.failed == null, o.failed);
        File.WriteAllText(Path.Combine(dir, "screen.txt"), log.ToString()); return ok;
    }

    /// If a test gets stuck, writes down what every step was doing instead of just timing out.
    static string step = "start";
    static void Watch(string file, int seconds)
    {
        var main = Thread.CurrentThread;
        new Thread(() =>
        {
            Thread.Sleep(seconds * 1000);
#pragma warning disable 618
            string where; try { main.Suspend(); where = new System.Diagnostics.StackTrace(main, false).ToString(); } catch (Exception e) { where = e.Message; } finally { try { main.Resume(); } catch (ThreadStateException) { } }
#pragma warning restore 618
            File.WriteAllText(file, log + "FAIL stuck at " + step + "\n" + where); Environment.Exit(4);
        }) { IsBackground = true }.Start();
    }

    public static bool StudioTest(string dir)
    {
        Directory.CreateDirectory(dir); Watch(Path.Combine(dir, "studio.txt"), 240);
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown }; var model = new Model(); model.set.sounds = false; model.Select("tuxedo");
        var s = new Studio(model); s.Show(); Exception bad = null; app.DispatcherUnhandledException += (o, e) => { bad = e.Exception; e.Handled = true; };
        void Wait(double secs) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(secs) }; t.Tick += (o, e) => { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
        Wait(1.5); s.Snap(Path.Combine(dir, "studio-style.png")); Shot(Path.Combine(dir, "studio-screen.png")); int steps = 0;
        foreach (var now in s.ClickEverything()) { step = now; Wait(0.06); steps++; if (now == "cursor tab") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-cursor.png")); } if (now == "style Emoji") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-emoji.png")); } if (bad != null) { Check(now, false, bad); break; } }
        Check("every button works", bad == null, steps + " presses");
        foreach (var l in Lang.All)
        {
            step = "language " + l.id; model.Speak(l.id); var on = new[] { "bear", "fox", "marmalade", "santa", "midnight", "smoke" };
            foreach (var look in new[] { "yarn", "parts" })
            {
                s.Dress(look); for (int i = 0; i < 6; i++) { if (l.id != "en" && i != 5 && (look == "yarn") != (i % 2 == 0)) continue; model.Select(on[i]); s.OpenTab(i); Wait(0.2); s.Snap(Path.Combine(dir, l.id + "-" + look + "-" + i + ".png")); }
                Studio.Snap(s.Languages(), Path.Combine(dir, l.id + "-picker-" + look + ".png"));
            }
            s.Dress("yarn"); model.Select("frog"); s.OpenTab(0); Wait(0.2); s.Snap(Path.Combine(dir, l.id + "-emoji.png"));
            foreach (var id in new[] { "midnight", "bunny" }) using (var i = Still.Image(Style.Builtins.First(x => x.id == id), Act.meow, 0.5f)) i.Save(Path.Combine(dir, l.id + "-says-" + id + ".png"), ImageFormat.Png);
        }
        Check("switches languages while open", bad == null && model.custom.Count == 0, bad); step = "language menu"; var menu = s.Languages(); Check("the picker lists every language", Studio.Count(menu, "language") == Lang.All.Count + 1, Studio.Count(menu, "language")); s.OpenLanguages(true); Wait(0.3); Check("the picker opens", s.LanguagesOpen); Shot(Path.Combine(dir, "picker-screen.png")); s.OpenLanguages(false); Wait(0.3); Check("the picker closes", !s.LanguagesOpen && bad == null, bad); model.Speak("en");
        step = "own styles"; model.Select("fox"); model.Edit(x => x.fur = "3366FF"); model.Add(Style.Surprise()); Wait(0.6); s.Snap(Path.Combine(dir, "studio-own.png"));
        foreach (bool red in new[] { true, false }) { Model.Red = red; Still.AppIcon(Style.Builtins[1], 256).Save(Path.Combine(dir, red ? "icon-yarn.png" : "icon-parts.png")); }
        step = "every setting"; int pressed = 0; foreach (var look in new[] { "parts", "yarn" }) { s.Dress(look); for (int i = 0; i < 6; i++) { pressed += s.ClickForm(i); Wait(0.05); } } Check("every setting moves", pressed > 100 && bad == null, pressed + " " + bad); Check("the design is remembered", model.set.look == "yarn"); s.Snap(Path.Combine(dir, "studio-after.png")); Check("own styles appear", model.custom.Count == 2 && bad == null, bad);
        step = "closing"; s.Close(); Wait(0.2); Check("closes", bad == null, bad); File.WriteAllText(Path.Combine(dir, "studio.txt"), log.ToString()); return ok;
    }
}
