using System;
using System.Collections.Generic;
using System.Linq;
using static M;

struct P2 { public double x, y; public P2(double x, double y) { this.x = x; this.y = y; } }

/// One frame of mouse state. The live app reads it from Windows; the self-test feeds a script. y points up.
struct MouseSample
{
    public P2 p;
    public bool left, right, other;                     // currently held
    public int leftClicks, rightClicks, otherClicks;    // new presses since last frame
    public double scroll;
    public float? volume;                               // set when the volume just changed
    public bool busy, small, typed;
    public float? hit;                                  // it just ran into a wall, facing this way
}

/// Decides what the cat does and where it stands. Position is the cat's feet.
sealed class Follower
{
    public readonly Animator anim = new Animator();
    public P2 pos = new P2(400, 400);
    public double size = 1;             // points per rig unit
    public bool allowSleep = true;
    public Plaything toy = Plaything.none;      // what it plays with when nothing happens
    public double calm; double playFrom = 12, playFor = 15;   // calm: no mouse and no keyboard
    public double shrink = 1, idle, gap;
    public Act? cue;                    // set for the one frame where a move with a sound begins
    P2? last, trail, downAt, sideAt;            // trail: dragged behind the pointer like a leash, so the cat faces where it is going
    double velocity, scrollIdle = 9, dirX, runX, runStart, clock, lastTow = -9, loose = -1, cooldown, nextStretch = 14;
    float wanted = -2.3f; bool dragging, carried;
    P2[] rope;           // the snake, towed by the tip of its tail: places along its body on the ground, the first one at the pointer
    readonly List<(double at, double speed)> reversals = new List<(double, double)>();

    public void step(double dt, MouseSample m)
    {
        clock += dt; cooldown -= dt; cue = null;
        var from = last ?? m.p; last = m.p;
        double dx = m.p.x - from.x, moved = hypot(dx, m.p.y - from.y), wasIdle = idle;
        if (moved > 0.5 || m.leftClicks + m.rightClicks + m.otherClicks > 0 || m.scroll != 0) idle = 0; else idle += dt;
        if (idle < wasIdle) nextStretch = random(12, 17);
        if (idle == 0 || m.typed) { if (calm > 0) { playFrom = random(11, 14); playFor = random(14, 20); } calm = 0; } else calm += dt;
        shrink += ((m.small ? 0.62 : 1) - shrink) * (1 - Math.Exp(-12 * dt));
        double k = size * shrink; var act = anim.act; var was = pos;

        // Hold the right or the middle button and move: it lets go of the tap and walks along. The bird, the dragon and the snake do not let go of the pointer.
        if (m.rightClicks + m.otherClicks > 0) { sideAt = m.p; carried = false; }
        if (!m.right && !m.other) { sideAt = null; carried = false; } else if (sideAt is P2 side && hypot(m.p.x - side.x, m.p.y - side.y) > 6) carried = true;
        var kind = anim.kind; bool holds = kind == Animal.bird || kind == Animal.lizard || kind == Animal.snake, busyNow = (act == Act.fall || act == Act.purr || act == Act.bonk) && !anim.finished;
        anim.grab = holds && carried && m.right && !m.left && m.hit == null && !busyNow; if (anim.grab) idle = 0; else { rope = null; loose = -1; }

        // Shake: several quick left-right reversals. Speed tells petting from shaking.
        if (dx != 0)
        {
            if (dx * dirX < 0)
            {
                if (Math.Abs(runX) > 14 && clock - runStart < 0.6) reversals.Add((clock, Math.Abs(runX) / Math.Max(0.01, clock - runStart)));
                runX = 0; runStart = clock;
            }
            if (runX == 0) runStart = clock - dt;
            runX += dx; dirX = dx;
        }
        reversals.RemoveAll(r => clock - r.at > 1.3);
        Act? shake = null;
        if (reversals.Count >= 5 && cooldown <= 0 && !m.left && !anim.grab) { shake = reversals.Average(r => r.speed) > 1100 ? Act.fall : Act.purr; reversals.Clear(); cooldown = 3; }

        // Where to look and stand: paws just behind the pointer.
        P2 to = new P2(m.p.x - pos.x, m.p.y - pos.y); double dist = hypot(to.x, to.y);
        var tail = trail ?? m.p; double px = m.p.x - tail.x, py = m.p.y - tail.y, leash = hypot(px, py), reachLeash = 12 * k;
        trail = tail;
        if (leash > reachLeash)
        {
            trail = new P2(m.p.x - px / leash * reachLeash, m.p.y - py / leash * reachLeash);
            wanted = (float)Math.Atan2(py / (anim.kind == Animal.snake ? 0.42 : 0.62), px);     // the snake lies along its path, so it needs the true angle
        }
        // Settle facing the viewer, so the body never hides what the pointer is on for long.
        else if (idle > 0.35 && !m.left && act != Act.fall && act != Act.purr && act != Act.bonk) wanted = cos(wanted) <= 0 ? -2.35f : -0.8f;
        const double Tilt = 0.42; P2 stand = default; double slack = 0;       // Tilt: how flat the ground looks
        if (anim.grab) stand = Tow(m.p, k, Tilt, out slack);
        bool locked = (act == Act.fall || act == Act.purr || act == Act.bonk) && !anim.finished;
        if (!locked)
        {
            float turn = wrapAngle(wanted - anim.heading);
            // Turn around through the front, so the face stays in view.
            if (abs(turn) > 2.2f && sin(wanted) < 0.4f && sin(anim.heading + turn / 2) > 0.1f) turn -= turn > 0 ? 2 * PI : -2 * PI;
            float maxTurn = (float)dt * 15, now = clamp(turn * (float)(1 - Math.Exp(-18 * dt)), -maxTurn, maxTurn);
            anim.heading = wrapAngle(anim.heading + now);
            anim.turnRate += (now / (float)dt - anim.turnRate) * (float)(1 - Math.Exp(-20 * dt));
        }
        else anim.turnRate = 0;
        float ahead = kind == Animal.lizard && m.right && act == Act.rightPaw ? 46 : 33;       // room for its tongue
        var g = Rig.ProjectGround(cos(anim.heading) * ahead, sin(anim.heading) * ahead);
        double ex = m.p.x - g.x * k - pos.x, ey = m.p.y - (g.y * k - 1) - pos.y; if (anim.grab) { ex = stand.x - pos.x; ey = stand.y - pos.y; }
        double err = hypot(ex, ey), speed = 0;
        gap = dist;
        // Busy spinning or purring: stay put, but glide along if the pointer leaves.
        double pullIn = locked && act != Act.bonk ? Math.Max(0, 1 - 90 / Math.Max(err, 1)) : 1;
        if (pullIn > 0)
        {
            double f = (1 - Math.Exp(-(m.left || anim.grab && kind != Animal.snake ? 22.0 : 11.0) * dt)) * pullIn;
            if (anim.grab) { double off = hypot(ex, ey / Tilt); if (loose < 0) loose = off; loose *= Math.Exp(-9 * dt); slack = Math.Max(slack, loose); double behind = off * (1 - f); if (behind > slack) f = 1 - slack / hypot(ex, ey / Tilt); }      // never so far behind that it would lose its hold
            pos.x += ex * f; pos.y += ey * f; speed = err * f / dt;
        }
        double unit = speed / k;        // rig units per second
        double push = (unit - velocity) * (1 - Math.Exp(-9 * dt)); velocity += push;
        anim.push = clamp((float)(push / dt) / 2200, -1, 1);

        // Pick the move, most urgent first.
        anim.held = m.left || (m.right || m.other) && !carried;
        if (m.leftClicks > 0) downAt = m.p;
        if (!m.left) { downAt = null; dragging = false; } else if (downAt is P2 d && hypot(m.p.x - d.x, m.p.y - d.y) > 6) dragging = true;
        scrollIdle = m.scroll != 0 ? 0 : scrollIdle + dt;
        bool moving = unit > 26 || err > 9 * k;
        void Hit(Act a) { anim.play(a, true); cue = a; }
        if (m.hit is float wall) { anim.heading = wanted = wall; anim.straighten(); reversals.Clear(); Hit(Act.bonk); }
        else if (shake is Act s)
        {
            if (s == Act.fall) { anim.heading = cos(anim.heading) <= 0 ? -2.75f : -0.4f; wanted = anim.heading; anim.straighten(); }
            Hit(s);
        }
        else if (m.leftClicks > 0) Hit(Act.leftPaw);
        else if (m.rightClicks > 0) Hit(Act.rightPaw);
        else if (m.otherClicks > 0) Hit(Act.bothPaws);
        else if (dragging) anim.play(Act.drag);
        else if (anim.grab && (act != Act.rightPaw || anim.t > 0.16f)) { if (moving) lastTow = clock; anim.play(clock - lastTow < 0.25 ? Act.walk : Act.idle); }
        else if (m.volume is float v)
        {
            anim.loudness = v; bool again = act == Act.meow; Hit(Act.meow);
            if (again) anim.step(0.13f);        // already talking: skip the pop-in
        }
        else if (act.Duration() != null && !anim.finished && !(moving && (act == Act.stretch || act == Act.wake || act == Act.bonk && anim.t > 0.6f) && dist > 70 * k) && !(carried && moving && (act == Act.rightPaw || act == Act.bothPaws) && anim.t > 0.16f)) { }
        else if (scrollIdle < 0.32 && (Math.Abs(m.scroll) > 0 || act == Act.roll)) { if (act != Act.roll) cue = Act.roll; anim.play(Act.roll); }
        else if (moving)
        {
            if (act == Act.sleep && anim.t > 3 && dist < 90 * k) anim.play(Act.wake);
            else anim.play(unit > (act == Act.run ? 190 : 260) ? Act.run : Act.walk);
        }
        else if (m.busy) anim.play(Act.loading);
        else if (act == Act.sleep && idle < 0.1) anim.play(Act.wake);
        else if (idle > (toy == Plaything.none ? 40 : 80) && allowSleep) anim.play(Act.sleep);
        else if (toy != Plaything.none && calm > playFrom)
        {
            anim.toys = toy;
            if (calm < playFrom + playFor) anim.play(Act.play); else { playFrom = calm + random(8, 14); playFor = random(14, 20); anim.play(Act.sit); }
        }
        else if (idle > 6) { if (idle > nextStretch) { nextStretch = idle + random(14, 24); anim.play(Act.stretch, true); } else anim.play(Act.sit); }
        else anim.play(Act.idle);

        anim.gait = anim.act == Act.run ? (float)Math.Min(3.4, Math.Max(2, unit / 120)) : (float)Math.Min(2.6, Math.Max(1.1, unit / 55));
        if (m.scroll != 0) anim.rollSpeed = clamp((float)Math.Abs(m.scroll) * 1.1f + 4, 4, 16) * (m.scroll > 0 ? -1 : 1);
        if (anim.grab && kind == Animal.bird) anim.gait = (float)Math.Min(3, Math.Max(1.9, unit / 60));
        if (anim.kind == Animal.snake) anim.gait = anim.travel((float)((pos.x - was.x) / k), (float)((pos.y - was.y) / k / 0.42), (float)dt);
        anim.spot = new V2((float)((m.p.x - pos.x) / k), (float)((m.p.y - pos.y) / k)); anim.step((float)dt);
    }
    /// It holds the pointer and is towed: where it should stand, and how far it may fall behind that.
    P2 Tow(P2 at, double k, double tilt, out double slack)
    {
        double gx = at.x, gy = at.y / tilt, bx = pos.x - gx, by = pos.y / tilt - gy, far = hypot(bx, by); if (far < 1) { bx = -cos(anim.heading); by = -sin(anim.heading); far = 1; }
        bx /= far; by /= far;       // from the pointer to the pet
        if (anim.kind != Animal.snake)
        {
            double d = (anim.kind == Animal.lizard ? 50 : 32) * k; slack = (anim.kind == Animal.lizard ? 26 : 10) * k; wanted = (float)Math.Atan2(-by, -bx);
            return new P2(gx + bx * d, (gy + by * d) * tilt);
        }
        const int n = 12; double seg = Animator.Length * k / n; slack = 20 * k;      // it can hardly keep up
        if (rope == null) { rope = new P2[n + 1]; for (int i = 0; i <= n; i++) rope[i] = new P2(gx + bx * seg * i, gy + by * seg * i); }
        rope[0] = new P2(gx, gy);
        for (int i = 1; i <= n; i++) { double x = rope[i].x - rope[i - 1].x, y = rope[i].y - rope[i - 1].y, l = Math.Max(1e-6, hypot(x, y)); rope[i] = new P2(rope[i - 1].x + x / l * seg, rope[i - 1].y + y / l * seg); }
        P2 end = rope[n], near = rope[n / 2]; wanted = (float)Math.Atan2(end.y - near.y, end.x - near.x);      // its head points away from the pointer
        float before = wanted + PI, turn = 0;
        for (int j = 0; j < 6; j++) { P2 a = rope[n - 2 * j], b = rope[n - 2 * j - 2]; float to = (float)Math.Atan2(b.y - a.y, b.x - a.x); turn += clamp(wrapAngle(to - before), -1.2f, 1.2f); before = to; anim.rope[j] = turn; }
        anim.slack = (float)(Animator.Length - hypot(end.x - gx, end.y - gy) / k); double front = Animator.Front * k;
        return new P2(end.x - cos(wanted) * front, (end.y - sin(wanted) * front) * tilt);
    }
    public void jump(P2 p) { pos = p; last = p; trail = null; anim.straighten(); }
}
