using System;
using System.Collections.Generic;
using static M;

/// The snake. One long body that coils up, slithers and rolls like a hoop. It has no legs, so it does everything with its head and its tail. The same as Snake.swift on the Mac.
/// In its poses `hip` is the middle of the coil, `chest` is where the neck leaves the ground, and `fr` is where the tip of the tail goes when `wag` is 1.
sealed partial class Animator
{
    void strike(ref Pose p, float x, float y = 0, float z = 20) { p.chest = new V3(12, y * 0.5f, 8); p.head = new V3(x - 19, y, z + 5); p.headPitch = -0.35f; }

    void snakeMove(ref Pose p) {
        float w = phase * 2 * PI, easy = min(1, 1.8f / gait), breathe = sin(time * 2), look = smooth(sin(time * 0.77f) * 4 - 2.2f) - smooth(-sin(time * 0.77f + 0.9f) * 4 - 2.4f);
        p.hip = new V3(-5, 0, 0); p.chest = new V3(16, 0, 8); p.head = new V3(12, 0, 53); p.headPitch = 0.22f; p.coil = 1; p.tailWave = 0; p.fr = new V3(33, -4, 5); p.tailUp = 0; p.tailCurl = 0; p.fl = new V3(28, 0, 5); p.side = rollSide; p.bendA = pose.bendA; p.bendB = pose.bendB; if (tip.x != 0) p.fr = tip;
        // Two quick flicks of the tongue, then a pause.
        float f = frac(time * 0.42f) * 2.4f; bool calm = act == Act.idle || act == Act.sit || act == Act.walk || act == Act.loading; if (calm && f < 0.5f) p.tongue = abs(sin(f / 0.5f * 2 * PI));
        switch (act) {
        case Act.idle: p.head.z += breathe * 0.8f; p.headRoll = look * 0.25f; p.head.y = -look * 3; p.coil = 0.96f + breathe * 0.01f;
        break; case Act.walk: p.coil = 0; p.tailWave = 1.1f * flat; p.chest.x = 20; p.head = new V3(26, sin(w + 0.7f) * 3 * easy, 40 + cos(w * 2) * 1.2f * easy); p.headYaw = sin(w) * 0.1f * easy; p.headRoll = sin(w) * 0.07f * easy;
        break; case Act.run: p.coil = 0; p.tailWave = flat; p.chest.x = 18; p.head = new V3(29, sin(w + 0.7f) * 3.5f * easy, 27 + cos(w * 2) * easy); p.headPitch = 0.05f; p.headYaw = sin(w) * 0.12f * easy; p.squash = sin(w * 2) * 0.03f * easy; p.earBack = 0.4f;
        break; case Act.sit: p.head = new V3(7, sin(time * 0.9f) * 4, 58 + breathe); p.headRoll = sin(time * 0.9f) * 0.12f + look * 0.15f;
            float u = t % 10; if (u > 5 && u < 7) { p.wag = smooth((u - 5) / 0.3f) * smooth((7 - u) / 0.3f); p.fr = new V3(-34, -6, 30 + sin(t * 40) * 1.5f); }     // the tip of the tail buzzes
        break; case Act.loading: { float tip = clamp(sin(time * 2.6f) * 1.8f, -1, 1); p.head = new V3(8, -tip * 6, 57); p.headRoll = tip * 0.42f; }
        break; case Act.sleep: if (t > 0.45f) { p.head = new V3(13, 2, 36 + breathe * 0.6f); p.headPitch = 0; p.headRoll = 0.14f; }
        break; case Act.wake: if (t < 0.12f) p.head = new V3(13, 2, 36); else if (t < 0.65f) { p.head.z = 56; p.headRoll = sin(time * 36) * 0.3f; }
        break; case Act.stretch: if (t < 1.1f) { p.head = new V3(4, 0, 72); p.headPitch = 0.5f; p.mouth = 0.9f; }      // straight up, with a big yawn
        break; case Act.drag: p.coil = 0; p.tailWave = 0.9f; p.chest = new V3(12, 0, 8); p.head = new V3(18, sin(w) * 1.5f, 24); p.headPitch = -0.4f; p.headRoll = sin(w) * 0.14f; p.mouth = 0.25f;
        break; case Act.roll: p.hoop = 1; p.coil = 0; p.head = new V3(Rig.Ring - 2, 0, 23); p.headPitch = rollSide > 0 ? -PI / 2 - 0.25f : PI / 2 + 0.6f; p.lift = Rig.Ring - 14; p.mouth = 0.3f; p.rollY = rollAngle;      // down: on its back; up: on its belly. Always head first
        break; case Act.fall: if (t < 0.8f) { p.head = new V3(3, 0, 58); p.headRoll = sin(time * 20) * 0.3f; p.tongue = 0.8f; } else if (t < 2.15f) limp(ref p); else { p.head = new V3(13, 2, 37); p.headPitch = 0; }
        break; case Act.bonk: if (t < 0.16f) { p.coil = 0.25f; p.tailWave = 0.9f; p.chest = new V3(8, 0, 20); p.head = new V3(15, 0, 50); p.headPitch = 0.5f; p.squash = 0.15f; p.tongue = 1; } else if (t < 2.35f) limp(ref p); else { p.head = new V3(13, 2, 37); p.headPitch = 0; }
        break; case Act.leftPaw: if (t < 0.07f) { p.head = new V3(0, 0, 54); p.headPitch = 0.1f; p.squash = 0.06f; } else if (t < 0.3f) { strike(ref p, 38); p.squash = -0.05f; }     // a tap with its nose
        break; case Act.rightPaw: p.wag = t < 0.3f ? 1 : 0; p.head = new V3(4, 5, 54); p.headYaw = -0.2f; p.fr = t < 0.07f ? new V3(24, -14, 34) : new V3(33, -4, 5); p.grip = t >= 0.07f && t < 0.3f ? 1 : 0;      // a slap with its tail
        break; case Act.bothPaws: if (t < 0.07f) { p.lift = 12; p.squash = 0.1f; p.head.z = 62; } else if (t < 0.3f) { strike(ref p, 40); p.squash = -0.14f; p.mouth = 0.5f; p.wag = 1; p.fr = new V3(-34, -4, 38); }
        break; case Act.meow: {     // rears up and hisses
            float k = smooth(t / 0.12f) * (1 - smooth((t - 0.8f) / 0.25f)); p.head = new V3(12 + 7 * k, sin(t * 30) * 0.8f * k, 53 + 8 * k); p.headPitch = 0.22f + 0.1f * k; p.mouth = 0.85f * k; p.tongue = k * (0.8f + 0.2f * sin(t * 40)); p.squash = 0.05f * k; p.wag = k; p.fr = new V3(-33, -6, 32 + sin(t * 45) * 2);
        } break; case Act.purr: {   // dances as if somebody played the flute
            float s = sin(time * 6); p.head = new V3(6, s * 11, 60 + cos(time * 12) * 3); p.headRoll = -s * 0.3f; p.wag = 1; p.fr = new V3(-32, -6 - s * 5, 32);
        } break; case Act.play: snakePlay(ref p); break;
        }
        if (grab && (act == Act.idle || act == Act.walk || act == Act.run)) {      // an inchworm in reverse: the tip of its tail stays on the pointer, the middle stands up as the front is drawn in, then the tail pulls it flat again
            // The faster the pointer runs away, the more frantic: it wriggles, pants, and peers back past one side of its body and then the other.
            float e = effort, reach = cos(w), peer = clamp(sin(time * 8.5f) * 2.5f, -1, 1) * e, shake = sin(time * 31) * e; p.coil = 0; p.tailWave = 0.5f * e; p.arch = pose.arch; p.chest = new V3(Front + (19 - 5 * e) * reach, sin(w) * 5 * e, 8 + 3 * e * abs(sin(w))); p.wag = 1; p.grip = 1;
            p.squash = sin(w * 2) * 0.05f * e; p.head = new V3(p.chest.x + 1 + shake * 1.2f, peer * 12, 45 + 3 * sin(w) + (5 * abs(sin(time * 13)) - 1) * e); p.headRoll = -peer * 0.26f + shake * 0.04f; p.earBack = 0;
            p.tongue = e * (0.55f + 0.3f * sin(time * 17)); p.worry = e;
        }
        if (grab && p.grip > 0 || act == Act.rightPaw) Watch(ref p);
    }
    /// Looks at the pointer, also back over its own body.
    void Watch(ref Pose p)
    {
        float x = pose.aim.x - pose.head.x, y = pose.aim.y - pose.head.y, to = pose.headYaw + wrapAngle((float)Math.Atan2(y, x) - pose.headYaw);      // the short way round
        p.headYaw = to; p.headPitch = clamp(0.12f - (float)Math.Atan2(pose.head.z - 8, max(20, hypot(x, y))) * 0.7f, -0.5f, 0.1f);
    }
    public const float Front = 42, Length = 118;       // while it is towed by its tail: where its neck is, and how far that is from the tip
    public readonly float[] rope = new float[6]; public float slack;        // how its body bends behind the pointer, and how much shorter that makes it
    // The path it took over the ground, so that its body can lie on it. Newest point last, in rig units.
    readonly List<V2> path = new List<V2>(); V2 ground; V3 tip; readonly float[] bend = new float[6], bent = new float[6], lately = new float[6]; public float effort; float pace, flat = 1, rollSide = 1;     // flat: the faster it goes, the smaller its waves
    public void straighten() { path.Clear(); Array.Clear(bent, 0, 6); Array.Clear(lately, 0, 6); pose.bendA = pose.bendB = default; }
    /// The follower moved it this far. Answers how fast its waves must run, so that they stay where they are on the ground.
    public float travel(float dx, float dy, float dt) {
        ground = new V2(ground.x + dx, ground.y + dy); pace += (hypot(dx, dy) / dt - pace) * (1 - (float)Math.Exp(-25 * dt));
        float hard = grab ? smooth((pace - 15) / 190) : 0; effort += (hard - effort) * (1 - (float)Math.Exp(-(hard > effort ? 9 : grab ? 1.1f : 5) * dt));      // it takes a while to get its breath back
        if (grab) return pace < 8 ? 0 : clamp(pace / 62, 0.9f, 3.8f);
        float need = pace / 90; flat = clamp(3.5f / max(need, 0.01f), 0.12f, 1); return clamp(pace * 1.3f / (150 * Along), 0.6f, 7);
    }
    float Along => 1 - pose.tailWave * pose.tailWave * 0.25f - pose.arch * pose.arch * 0.16f;       // how much ground a piece of its winding body covers
    void snakeStep(Pose goal, float dt) {
        if (act == Act.roll) { rollSide = rollSpeed < 0 ? -1 : 1; if (pose.hoop < 0.2f) { pose.side = rollSide; motion.side = 0; } }
        if (goal.wag > 0) tip = goal.fr; if (pose.wag < 0.05f) { pose.fr = goal.fr; motion.fr = default; }      // the tail starts where it lies, not where it last was

        if (grab)
        {
            path.Clear(); Array.Clear(bent, 0, 6); for (int i = 0; i < 6; i++) lately[i] += clamp(rope[i] - lately[i], -26 * dt, 26 * dt);
            pose.bendA = new V3(lately[0], lately[1], lately[2]); pose.bendB = new V3(lately[3], lately[4], lately[5]); motion.bendA = motion.bendB = default;
            float long_ = (hypot(pose.chest.x - pose.aim.x, pose.chest.y - pose.aim.y) + slack) / 150, up = (float)Math.Sqrt(clamp((1 - long_) / 0.16f, 0, 2.4f)); pose.arch += (up - pose.arch) * (1 - (float)Math.Exp(-30 * dt)); motion.arch = 0; return;
        }
        const float tight = 1.4f; const int points = 6; float reach = 150 / points * Along;       // how far apart the six places are, and how much it may bend from one to the next
        float c = cos(heading), s = sin(heading); float front = pose.chest.x; var at = new V2(ground.x + c * front, ground.y + s * front);
        if (pose.coil > 0.6f || pose.hoop > 0.5f) { path.Clear(); Array.Clear(bent, 0, 6); }             // wound up: the old path no longer counts
        if (path.Count == 0) path.Add(new V2(at.x - c * 200, at.y - s * 200));
        var end = path[path.Count - 1]; if (hypot(at.x - end.x, at.y - end.y) > 2) path.Add(at);
        float left = reach, before = heading + PI, turn = 0; int done = 0; V2 from = at, node = at; 
        for (int i = path.Count - 1; i >= 0 && done < points; i--)
        {
            float d = hypot(path[i].x - from.x, path[i].y - from.y);
            while (d >= left && done < points)
            {
                from = new V2(from.x + (path[i].x - from.x) * left / d, from.y + (path[i].y - from.y) * left / d); d -= left; left = reach;
                float a = (float)Math.Atan2(from.y - node.y, from.x - node.x), off = wrapAngle(a - before); if (abs(off) > 1.8f && off * bent[done] < 0) off += off < 0 ? 2 * PI : -2 * PI;      // half a turn: keep bending the way it already bends
                float step = clamp(off, -tight, tight); bent[done] = step; before += step; turn += step; bend[done++] = turn; node = from;
            }
            left -= d; from = path[i]; if (done == points && i > 0) path.RemoveRange(0, i);
        }
        while (done < points) { bend[done] = turn; done++; }
        for (int i = 0; i < points; i++) lately[i] = bend[i] = lately[i] + clamp(bend[i] - lately[i], -26 * dt, 26 * dt);
        pose.bendA = new V3(bend[0], bend[1], bend[2]); pose.bendB = new V3(bend[3], bend[4], bend[5]); motion.bendA = motion.bendB = default;
    }
    void limp(ref Pose p) {         // a heap, chin up, tongue out
        p.coil = 0.15f; p.tailWave = 0.9f; p.chest = new V3(4, 0, 8); p.hip = new V3(-10, 0, 0); p.tuck = 1; p.head = new V3(20, 0, 17 + sin(time * 5) * 0.6f); p.headRoll = 2.75f; p.headPitch = 0.25f; p.headYaw = 0.35f * viewSide; p.tongue = 0.9f;
    }
    void snakePlay(ref Pose p) {
        var at = toy.At(t).p; float x = at.x, y = at.y, z = at.z;
        switch (toy) {
        case Plaything.mouse: { float u = t % 5.6f;
            if (u < 2.8f) { float eager = u > 1.7f ? 1 : 0.3f; p.head = new V3(10, y * 0.35f, 36); p.headYaw = y * 0.034f; p.headPitch = -0.12f; p.wag = eager; p.fr = new V3(-33, -6, 22 + sin(t * 40) * 2 * eager); p.tongue = max(0, sin(t * 9)); }
            else if (u < 3.1f) { p.head = new V3(18, 0, 42); p.lift = 8 * sin((u - 2.8f) / 0.3f * PI); p.mouth = 0.9f; }
            else if (u < 4.6f) { float b = sin(t * 12); strike(ref p, 40, 0, 17 + b * 1.5f); p.headRoll = b * 0.12f; p.squash = u < 3.25f ? -0.1f : 0; }
            else { p.headRoll = 0.35f; p.headPitch = -0.1f; }
        } break; case Plaything.feather: {
            float c = t / 0.7f, q = frac(c); bool jump = (int)c % 4 == 3; p.head = new V3(6, y * 0.6f, 56); p.headYaw = y * 0.03f; p.headPitch = 0.12f + (z - 47) * 0.02f; p.headRoll = y * 0.014f;
            if (q < 0.45f) { float k = sin(q / 0.45f * PI); p.head += new V3(9 * k, y * 0.2f * k, (z - 47) * 0.4f * k); p.mouth = 0.8f * k; if (jump) p.lift = 10 * k; }
        } break; case Plaything.fish: { float u = t % 6.4f;
            if (u < 2.1f) { float q = frac(u / 0.7f); if (q > 0.86f || q < 0.12f) strike(ref p, 39, 0, 17); else { p.head = new V3(9, 0, 46 + (z - 6) * 0.4f); p.headPitch = -0.25f + (z - 6) * 0.025f; } }
            else if (u < 5.4f) { float k = smooth((u - 2.1f) / 0.4f); p.head = new V3(-3, sin(t * 7.5f) * 1.5f, mix(46, 37, k)); p.headPitch = 0.12f; p.headRoll = sin(t * 7.5f) * 0.08f; }       // balances it on its head
            else { p.head = new V3(9, 0, 46); p.headPitch = -0.2f; }
        } break; default: {         // heads the ball from side to side
            float q = frac(t / 0.75f); bool high = (int)(t / 0.75f) % 5 == 4; if (q > 0.84f || q < 0.1f) strike(ref p, 39, y * 0.8f, 18);
            else { p.head = new V3(9, y * 0.5f, 46); p.headYaw = y * 0.035f; p.headRoll = -y * 0.014f; p.headPitch = -0.15f; if (high) { p.head.z += (z - 8) * 0.2f; p.headPitch += (z - 8) * 0.022f; } }
        } break;
        }
    }
}

sealed partial class Rig
{
    V3 snout => H(25, 0, -8);

    void SnakeHead(Style s)
    {
        foreach (float y in new[] { 1f, -1f }) { Add(H(-5, y * 7.5f, -2), 11 * hs, H(5, y * 5.5f, -5.5f), 9.5f * hs, Part.head, 6, U); Add(H(0, y * 8.5f, 4), 6.5f * hs, H(8, y * 8, 3.5f), 6 * hs, Part.head, 6, U); }
        Add(H(9, 0, -5), 11 * hs, H(20, 0, -6.5f), 7.6f * hs, Part.muzzle, 5, U); Tongue(H(26, 0, -10), 15 * s.ears, true);
    }
    /// How big it is when it rolls.
    public const float Ring = 27;
    /// Which way the body points at u (0 = neck, 1 = tail), compared with a straight one.
    float Bend(float u)
    {
        float x = u * 6 - 0.5f; int i = (int)Math.Floor(x); float Get(int n) => n < 0 ? pose.bendA.x * 0.4f : n == 0 ? pose.bendA.x : n == 1 ? pose.bendA.y : n == 2 ? pose.bendA.z : n == 3 ? pose.bendB.x : n == 4 ? pose.bendB.y : pose.bendB.z;
        return mix(Get(i), Get(i + 1), x - i);
    }
    /// The body: a chain whose bends are blended between a wave along its path and a coil, so it winds itself up and unrolls like a real one.
    void SnakeBody(Style s, List<V2> line)
    {
        const int n = 30, m = 6; float len = 150 * (0.7f + 0.3f * s.tail), seg = len / n, coil = clamp(pose.coil, 0, 1.05f), hoop = clamp01(pose.hoop), wag = clamp01(pose.wag) * (1 - hoop), thick = 8.6f * s.chub, ang = mix(PI, PI * 0.5f, coil), belly = 1 - 2 * pose.tuck;
        var q = new V3[n + 1]; V3 mean = default; float a = 0, sway = 0, swayMean = 0; var hump = new float[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float u = (float)i / n;
            if (i > 0)
            {
                float wave = pose.tailWave * min(1, 0.35f + u * 1.6f) * sin(2 * PI * (1.3f * u - pose.swim)) * (1 - coil), dir = ang + a + wave + Bend(u - 0.5f / n) * (1 - coil);
                float slope = pose.arch * (1 - coil) * sin(2 * PI * clamp01((u - 0.5f / n - 0.08f) / 0.8f)), flat = cos(slope);
                q[i] = q[i - 1] + new V3(cos(dir) * flat, sin(dir) * flat, 0) * seg; hump[i] = hump[i - 1] + sin(slope) * seg; sway += sin(ang + a + wave) * seg; a += seg / mix(10, 23, u) * coil;
            }
            mean += q[i] * (1f / (n + 1)); swayMean += sway / (n + 1);
        }
        var shift = V3.Mix(new V3(pose.chest.x, pose.chest.y - swayMean, 0), new V3(pose.hip.x - mean.x, pose.hip.y - mean.y, 0), coil);
        float Fat(float u) => max(1.3f, thick * (u < 0.55f ? 1 : 1 - 0.86f * (float)Math.Pow((u - 0.55f) / 0.45f, 1.5)) + (s.fluff - 1) * 4.5f * (float)Math.Exp(-(u - 0.36f) * (u - 0.36f) * 90));
        for (int i = 0; i <= n; i++) { float u = (float)i / n, up = coil * coil; q[i] += shift; q[i].z = Fat(u) - 1 + 15 * up * (1 - smooth(u * 1.25f)) + (pose.chest.z - 8) * (1 - smooth(u * 4)) * (1 - coil) + max(0, hump[i]); }
        if (wag > 0)
        {   // To the back the tip just lifts off the ground; to the front the tail reaches around the coil.
            const float start = 0.55f; V3 far = pose.fr - q[n], root = q[(int)(start * n)]; float front = smooth((pose.fr.x + 6) / 20);
            for (int i = (int)(start * n) + 1; i <= n; i++) { float k = ((float)i / n - start) / (1 - start); var back = q[i] + far * (float)Math.Pow(k, 1.7); var around = V3.Mix(root, pose.fr, k) + new V3(4, -14, 10) * sin(k * PI); q[i] = V3.Mix(q[i], V3.Mix(back, around, front), wag * smooth(k * 2.5f)); }
        }
        // The neck: from the coil up to the head in an S.
        V3 end = V3.Mix(H(-5, 0, -9), H(-9, 0, -2), hoop), t0 = (q[0] - q[1]).Unit; float half = (1 - pose.side) * 0.5f * PI, hs1 = sin(half), hc1 = cos(half);
        V3 Radial(float r) => new V3(cos(r), hs1 * sin(r), hc1 * sin(r)); float Round(float u) => 0.85f + u * (2 * PI - 0.95f - 0.85f);
        V3 Outside(float r) { V3 o = Radial(r), along = new V3(-sin(r), hs1 * cos(r), hc1 * cos(r)); return o * hc1 + V3.Cross(along, o) * hs1; }       // the side of the skin that faces out: its back, or half a turn on, its belly
        if (hoop > 0)
        {
            var center = new V3(0, 0, 23); var bite = H(21, 0, -8) - (center + Radial(Round(1)) * Ring);
            for (int i = 0; i <= n; i++) { float u = (float)i / n; q[i] = V3.Mix(q[i], center + Radial(Round(u)) * Ring + bite * smooth((u - 0.55f) / 0.45f), hoop); }
            t0 = (q[0] - q[1]).Unit;
        }
        V3 c1 = q[0] + t0 * (min(13, (end - q[0]).Length * 0.4f) * (1 - 0.3f * hoop)) + new V3(0, 0, 3 * coil), c2 = end + V3.Mix(F * -7 + U * -13, F * -6, hoop), last = q[0], behind = new V3(-1, 0, 0); float part = 0.17f; var neck = new List<V2> { Flat(q[0]) };
        float low = coil * smooth((34 - end.z) / 16); c1.z += 7 * low; c2.z = max(c2.z, 27 * coil);        // over its own coils, not through them
        V3 Neck(float k) { float j = 1 - k; return q[0] * (j * j * j) + c1 * (3 * j * j * k) + c2 * (3 * j * k * k) + end * (k * k * k); }
        if (hoop < 1) Apart(q, Fat, seg, thick, 1 - hoop, new[] { (Neck(0.45f), thick), (Neck(0.75f), thick), (pose.head, 14 * hs) });
        if (pose.grip > 0) { var off = (pose.aim - q[n]) * (pose.grip * (1 - hoop)); for (int i = n / 2; i <= n; i++) q[i] += off * smooth((float)(i - n / 2) / (n - n / 2)); }      // the tip is exactly on the pointer
        V3 Upper(V3 d, float back) { var v = new V3(0, 0, 1) + behind * back; v = v - d * V3.Dot(v, d); return (v + new V3(-0.001f, 0, 0)).Unit * belly; }
        V3 Skin(V3 v, V3 round) => hoop <= 0 ? v : (V3.Mix(v, round, hoop) + new V3(0.0007f, 0.0011f, 0)).Unit;
        for (int i = 1; i <= m; i++)
        {
            float k = (float)i / m, j = 1 - k; var to = Neck(k); var d = (to - last).Unit;
            Add(last, thick + (i - 1) * 0.12f, to, thick + i * 0.12f, Part.neck, 1.5f, Skin(Upper(d, 1.4f * k), V3.Mix(Outside(Round(0)), U, k).Unit), part * (1 - (float)(i - 1) / m), part * j); neck.Add(Flat(to));
            if (i == 4) { collar = V3.Mix(last, to, 0.5f); collarDir = d; }
            last = to;
        }
        neck.Reverse(); foreach (var x in neck) line.Add(x);
        for (int i = 0; i < n; i++) { float u0 = (float)i / n, u1 = (i + 1f) / n; Add(q[i], Fat(u0), q[i + 1], Fat(u1), Part.tail, 1.5f, Skin(Upper((q[i] - q[i + 1]).Unit, 0), Outside(Round((u0 + u1) / 2))), mix(part, 1, u0), mix(part, 1, u1)); line.Add(Flat(q[i + 1])); }
    }
    /// Pushes parts of the body that cut into each other apart. The part nearer to the tail gives way, and nothing goes through the ground.
    static void Apart(V3[] q, Func<float, float> fat, float seg, float thick, float amount, (V3 at, float r)[] fixedParts)
    {
        int n = q.Length - 1; var r = new float[n + 1]; for (int i = 0; i <= n; i++) r[i] = fat((float)i / n);
        for (int pass = 0; pass < 10; pass++)
        {
            for (int j = 4; j <= n; j++)
            {
                for (int i = 0; i < j; i++)
                {
                    float want = (r[i] + r[j]) * 0.96f; if ((j - i) * seg < want * 1.6f) break;
                    var d = q[j] - q[i]; float l = d.Length; if (l >= want || l < 0.01f) continue;
                    var push = d * ((want - l) / l * 0.5f * amount); q[j] += push * 0.8f; if (i > 1) q[i] = q[i] - push * 0.2f;
                }
                foreach (var (at, wide) in fixedParts) { if (j * seg < (wide + r[j]) * 1.6f) continue; var d = q[j] - at; float l = d.Length, want = (wide + r[j]) * 0.96f; if (l < want && l > 0.01f) q[j] += d * ((want - l) / l * 0.5f * amount); }
            }
            for (int j = 2; j <= n; j++) { var mid = j < n ? (q[j - 1] + q[j + 1]) * 0.5f : q[j]; q[j] = V3.Mix(q[j], mid, 0.12f * amount); q[j].z = max(q[j].z, r[j] - 1); }      // stays a smooth line, above the ground
        }
    }
    V3 collar, collarDir;
}
