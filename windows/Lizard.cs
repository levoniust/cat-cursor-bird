using System;
using static M;

/// The bearded dragon. Low and wide, with its elbows out, a spiky beard and spines along its sides. The same as Lizard.swift on the Mac.
sealed partial class Animator
{
    void prop(ref Pose p) {     // sitting: propped up on its front legs, belly on the ground
        float b = sin(time * 1.9f);
        p.hip = new V3(-15, 0, 13); p.chest = new V3(3, 0, 24 + b * 0.4f); p.head = new V3(11, 0, 47 + b * 0.7f); p.hipR = 13.5f + b * 0.3f; p.chestR = 12.5f + b * 0.3f; p.headPitch = 0.3f;
        p.fl = new V3(11, 14, 3); p.fr = new V3(11, -14, 3); p.hl = new V3(-9, 19, 3); p.hr = new V3(-9, -19, 3);
        p.tailBase = new V3(-10, 0, -5); p.tailUp = -0.1f; p.tailCurl = 0.02f; p.tailSide = 0.55f + sin(time * 0.8f) * 0.08f; p.tailSideCurl = 0.17f; p.tailWave = 0;
    }
    void pancake(ref Pose p) {  // flat out, the way they sleep and bask
        float b = sin(time * 1.5f);
        p.hip = new V3(-17, 0, 10 + b * 0.4f); p.chest = new V3(3, 0, 11 + b * 0.3f); p.head = new V3(18, 0, 20 + b * 0.4f); p.hipR = 13.5f + b * 0.5f; p.chestR = 12.5f; p.headPitch = 0.02f; p.headRoll = 0.1f;
        p.fl = new V3(5, 20, 3); p.fr = new V3(5, -20, 3); p.hl = new V3(-26, 17, 3); p.hr = new V3(-26, -17, 3);
        p.tailBase = new V3(-10, 0, -3); p.tailUp = -0.05f; p.tailCurl = 0; p.tailSide = 0.35f; p.tailSideCurl = 0.24f; p.tailWave = 0;
    }
    void lizardOnBack(ref Pose p) {
        float k = sin(time * 9) * 2.5f;
        p.rollX = PI * 0.9f; p.lift = 2; p.hip = new V3(-16, 0, 32); p.chest = new V3(6, 0, 33); p.head = new V3(27, 0, 34); p.headPitch = -0.7f; p.headYaw = 0.35f * viewSide;
        p.fl = new V3(9 + k, 15, 4); p.fr = new V3(5 - k, -15, 4); p.hl = new V3(-18 - k, 15, 4); p.hr = new V3(-14 + k, -15, 4); p.tailUp = 0.02f; p.tailCurl = 0.01f; p.tongue = 0.5f;
    }
    /// On its hind legs, arms dangling: how they really sprint.
    void sprint(ref Pose p, float w) {
        float s = sin(w), c = cos(w * 2);
        p.hip = new V3(-9, s * 1.5f, 27 + c * 1.5f); p.chest = new V3(6, -s * 1.5f, 42 + c * 1.2f); p.head = new V3(17, 0, 61 + c * 1.6f); p.hipR = 12.5f; p.chestR = 11.5f; p.headPitch = 0.12f; p.headRoll = s * 0.07f;
        p.fl = new V3(21 + s * 4, 10, 32 - s * 4); p.fr = new V3(21 - s * 4, -10, 32 + s * 4);
        p.hl = new V3(-7 + s * 19, 9, 4 + max(0, cos(w)) * 13); p.hr = new V3(-7 - s * 19, -9, 4 + max(0, -cos(w)) * 13);
        p.lift = abs(s) * 4; p.tailBase = new V3(-10, 0, 0); p.tailUp = 0.12f + c * 0.08f; p.tailCurl = 0.05f; p.tailSide = s * 0.35f; p.tailWave = 0.2f; p.squash = c * 0.03f; p.beard = 0.15f;
    }

    void lizardMove(ref Pose p) {
        p.hip = new V3(-15, 0, 16); p.chest = new V3(6, 0, 20); p.head = new V3(16, 0, 42); p.hipR = 14; p.chestR = 13.5f; p.headPitch = 0.26f;
        p.fl = new V3(13, 15, 3); p.fr = new V3(13, -15, 3); p.hl = new V3(-15, 17, 3); p.hr = new V3(-15, -17, 3);
        p.tailBase = new V3(-10, 0, -1); p.tailUp = 0; p.tailCurl = 0.02f; p.tailSide = 0; p.tailSideCurl = 0; p.tailWave = 0.05f;
        float w = phase * 2 * PI, breathe = sin(time * 2.2f), lick = frac(time * 0.23f); if (lick < 0.05f && (act == Act.idle || act == Act.sit)) p.tongue = 0.6f;
        switch (act) {
        case Act.idle:
            p.head.z += breathe * 0.6f; p.chest.z += breathe * 0.4f; p.headRoll = (smooth(sin(time * 0.7f) * 4 - 2.4f) - smooth(-sin(time * 0.7f + 0.8f) * 4 - 2.4f)) * 0.2f; p.tailSide = sin(time * 1.1f) * 0.25f; p.tailSideCurl = sin(time * 1.1f - 0.9f) * 0.1f;
        break; case Act.walk:   // low to the ground, the whole spine swings from side to side
            p.fl += foot(phase, 10, 7); p.hr += foot(phase + 0.06f, 10, 6); p.fr += foot(phase + 0.5f, 10, 7); p.hl += foot(phase + 0.56f, 10, 6);
            p.hip.y = sin(w) * 3; p.chest.y = -sin(w) * 2.4f; p.head.y = sin(w + 0.5f) * 1.6f; p.headYaw = sin(w) * 0.1f; p.hip.z += abs(cos(w)) * 1.4f; p.chest.z += abs(cos(w)) * 1.2f; p.head.z += cos(w * 2) * 1.2f; p.head.x += 2;
            p.tailSide = sin(w - 0.6f) * 0.4f; p.tailSideCurl = -sin(w - 1.4f) * 0.16f; p.tailWave = 0.16f; p.tailUp = 0.08f; p.headRoll = sin(w) * 0.05f;
        break; case Act.run: sprint(ref p, w);
        break; case Act.sit: prop(ref p);
            float u = t % 9;
            if (u > 2 && u < 6) {   // the arm wave: slow circles with one front leg
                float k = smooth((u - 2) / 0.5f) * smooth((6 - u) / 0.5f), a = (u - 2) * 3.4f; float side = viewSide; var up = new V3(-3 + cos(a) * 4, side * 42, 47 + sin(a) * 9);        // the leg nearest to the viewer
                if (side > 0) p.fl = V3.Mix(p.fl, up, k); else p.fr = V3.Mix(p.fr, up, k); p.chest.y = -2 * k * side; p.head.y = -3 * k * side; p.headRoll = -0.14f * k * side; p.hip.y = -1 * k * side;
            }
            else if (u > 7) { p.headPitch += abs(sin((u - 7) * 9)) * 0.22f - 0.1f; p.head.z += abs(sin((u - 7) * 9)) * 3; p.beard = 0.3f; }     // and a bob of the head
        break; case Act.loading: prop(ref p); p.headRoll = clamp(sin(time * 2.6f) * 1.8f, -1, 1) * 0.34f; p.head.y = -p.headRoll * 7;
        break; case Act.sleep: if (t < 0.45f) prop(ref p); else pancake(ref p);
        break; case Act.wake: if (t < 0.12f) pancake(ref p); else if (t < 0.65f) { prop(ref p); p.headRoll = sin(time * 34) * 0.25f; p.tailSide = sin(time * 30) * 0.4f; }
        break; case Act.stretch:    // a press-up with the mouth wide open, as when they are warm
            if (t < 1.1f) { p.chest = new V3(6, 0, 31); p.head = new V3(14, 0, 56); p.headPitch = 0.55f; p.mouth = 0.8f; p.beard = 0.5f; p.fl = new V3(13, 12, 3); p.fr = new V3(13, -12, 3); p.hl.x = -26; p.hr.x = -26; p.tailUp = 0.3f; p.tailCurl = 0.1f; }
        break; case Act.drag:       // bites and is pulled along
            p.fl = new V3(20, 14, 3) + foot(phase, 7, 5); p.fr = new V3(20, -14, 3) + foot(phase + 0.5f, 7, 5); p.hr += foot(phase, 7, 5); p.hl += foot(phase + 0.5f, 7, 5);
            p.hip = new V3(-13, -sin(w) * 2, 19); p.chest = new V3(6, sin(w), 17); p.head = new V3(19, 0, 26); p.headPitch = -0.45f; p.headRoll = sin(w) * 0.14f; p.mouth = 0.25f; p.tailUp = 0.3f; p.tailSide = sin(w) * 0.5f; p.tailWave = 0.15f;
        break; case Act.roll:
            p.hip = new V3(-6, 0, 21); p.chest = new V3(6, 0, 23); p.head = new V3(10, 0, 27); p.hipR = 16; p.chestR = 15.5f; p.fl = new V3(12, 8, 10); p.fr = new V3(12, -8, 10); p.hl = new V3(2, 10, 7); p.hr = new V3(2, -10, 7);
            p.headPitch = -0.7f; p.tuck = 0.5f; p.tailBase = new V3(-9, 0, -4); p.tailUp = -1.6f; p.tailCurl = -0.4f; p.tailSide = 0; p.tailSideCurl = 0; p.tailWave = 0; p.rollY = rollAngle;      // the tail wraps under the belly, up to the chin
        break; case Act.fall: if (t < 0.8f) { sprint(ref p, time * 30); p.beard = 0.8f; } else if (t < 2.15f) lizardOnBack(ref p); else pancake(ref p);
        break; case Act.bonk:
            if (t < 0.16f) { p.hip = new V3(-1, 0, 24); p.chest = new V3(8, 0, 38); p.head = new V3(14, 0, 57); p.headPitch = 0.5f; p.squash = 0.14f; p.fl = new V3(23, 19, 50); p.fr = new V3(23, -19, 50); p.hl = new V3(8, 17, 10); p.hr = new V3(8, -17, 10); p.tailUp = -0.5f; }
            else if (t < 2.35f) lizardOnBack(ref p); else pancake(ref p);
        break; case Act.leftPaw:    // a pat
            if (t < 0.07f) { p.squash = 0.06f; p.fl = new V3(25, 9, 30); p.chest.z += 5; p.head += new V3(-2, 0, 5); }
            else if (t < 0.3f) { p.chest = new V3(11, 0, 19); p.head = new V3(20, 0, 38); p.headPitch = 0.05f; p.fl = new V3(33, 4, 4); p.squash = -0.06f; }
        break; case Act.rightPaw:   // the tongue shoots out
            if (t < 0.05f) { p.head = new V3(12, 0, 42); p.headPitch = 0.1f; p.mouth = 0.4f; }
            else if (t < 0.28f) { p.hip.x = -20; p.chest = new V3(-1, 0, 19); p.head = new V3(0, 0, 35); p.headPitch = -0.36f; p.mouth = 0.45f; p.tongue = 1; p.grip = 1; p.squash = -0.04f; }
        break; case Act.bothPaws:   // stamps with both
            if (t < 0.07f) { p.squash = 0.08f; p.lift = 9; p.fl = new V3(25, 10, 30); p.fr = new V3(25, -10, 30); p.chest.z += 8; p.head.z += 8; p.beard = 1; }
            else if (t < 0.3f) { p.chest = new V3(12, 0, 18); p.head = new V3(21, 0, 38); p.fl = new V3(33, 6, 4); p.fr = new V3(33, -6, 4); p.squash = -0.12f; p.beard = 1; p.tailUp = 0.5f; }
        break; case Act.meow: {     // the beard puffs up and goes black, and the head bobs
            float k = smooth(t / 0.12f) * (1 - smooth((t - 0.8f) / 0.25f)), bob = abs(sin(t * 11));
            p.chest.z += 6 * k; p.head += new V3(1 * k, 0, (6 + 5 * bob) * k); p.headPitch = 0.26f + (0.22f - 0.2f * bob) * k; p.mouth = 0.75f * k; p.beard = 1.1f * k; p.squash = 0.05f * k; p.tailUp += 0.35f * k; p.chestR += 1.5f * k;
        } break; case Act.purr: {   // stamps its feet, tail swinging
            float s = sin(time * 9); p.fl.z += max(0, s) * 9; p.hr.z += max(0, s) * 6; p.fr.z += max(0, -s) * 9; p.hl.z += max(0, -s) * 6; p.head.z += abs(s) * 4; p.headRoll = s * 0.18f; p.hip.y = s * 3; p.chest.y = -s * 2; p.tailUp = 0.45f; p.tailSide = s * 0.7f; p.tailWave = 0.2f;
        } break; case Act.play: {   // the cat's games, from lower down
            toy.Pose(ref p, t); bool over = abs(p.rollX) > 0.5f; float wide = over ? 1.3f : 1.7f; p.fl.y *= p.fl.x > 28 ? 1.1f : wide; p.fr.y *= p.fr.x > 28 ? 1.1f : wide; p.hl.y *= wide; p.hr.y *= wide; p.hipR = 13; p.chestR = 12.5f;
            if (!over) { p.hip.z *= 0.55f; p.chest.z *= 0.78f; p.head.z *= 0.84f; p.head.x -= 1; p.fl.z = max(3, p.fl.z - 2); p.fr.z = max(3, p.fr.z - 2); p.hl.z = p.hr.z = 3; p.tailBase = new V3(-10, 0, -1); p.tailUp *= 0.35f; if (sin(t * 5) > 0.92f) p.tongue = 0.6f; }
        } break;
        }
        if (grab && (act == Act.idle || act == Act.walk || act == Act.run)) {      // its tongue sticks to the pointer and it trots along behind
            p.chest.z -= 2; p.head = new V3(12 + p.head.x - 18, p.head.y, 31 + sin(w * 2) * 0.8f); p.headPitch = -0.3f; p.headYaw = clamp((float)Math.Atan2(pose.aim.y, max(10, pose.aim.x)), -0.6f, 0.6f); p.headRoll = sin(w) * 0.05f; p.mouth = 0.45f; p.tongue = 1; p.grip = 1;
        }
    }
}

sealed partial class Rig
{
    void Spike(V3 at, V3 dir, float len, float r) => Add(at, r, at + dir.Unit * len, 0.7f, Part.spike, 1, dir);

    void LizardHead(Style s)
    {
        // A broad wedge: wide at the cheeks, blunt at the nose.
        foreach (float y in new[] { 1f, -1f }) { Add(H(-4, y * 11, -3), 11 * hs, H(6, y * 7, -6), 9.5f * hs, Part.head, 6, U); Add(H(-1, y * 9, 5), 7 * hs, H(9, y * 8.5f, 4), 6 * hs, Part.head, 6, U); }
        Add(H(9, 0, -5), 11.5f * hs, H(20, 0, -7.5f), 7 * hs, Part.muzzle, 5, U);
        Tongue(H(25, 0, -10), 14, false);
        // The beard: a pouch under the chin with a fringe of spikes. It fills with air and turns dark.
        float b = clamp(pose.beard, 0, 1.3f), e = s.ears, len = (5 + 7 * b) * e;
        Add(H(4, 0, -13 - 2 * b), (9 + 3.5f * b) * hs, H(11, 0, -12.5f - 2 * b), (6.5f + 3 * b) * hs, Part.beard, 4, U, 0, 1, clamp01(b));
        for (int i = -3; i <= 3; i++)
        {
            float a = i / 3f * (1.35f + 0.4f * min(b, 1)), r = 12.5f + 1.5f * abs(a) + 2.5f * b; V3 outw = F * cos(a) + L * sin(a);
            var at = H(0, 0, -13.5f - 2.5f * b + abs(a) * 3.2f) + outw * (r * hs); var dir = outw * (1.0f + 0.6f * b) + U * -1 + new V3(0, 0, -0.1f);
            Add(at, (3 + b) * hs, at + dir.Unit * (len * hs), 0.8f, Part.beard, 1.5f, U, 0, 1, clamp01(b));
        }
        if (s.accessory != Accessory.santa) foreach (float y in new[] { 1f, -1f }) { Spike(H(-12, y * 6, 8), F * -1 + L * (y * 0.5f) + U * 0.5f, 8.5f * e * hs, 3.6f * hs); Spike(H(-11, y * 14, 4), F * -1 + L * (y * 0.9f) + U * 0.2f, 9.5f * e * hs, 3.8f * hs); Spike(H(-9, y * 19, -4), F * -0.8f + L * y, 9.5f * e * hs, 3.8f * hs); }
    }
    /// Comes out between the lips; the snake's is forked.
    void Tongue(V3 from, float reach, bool fork)
    {
        float k = pose.tongue; if (k < 0.06f) return; float r = reach * k * hs; var tip = from + (F * 1 - U * (fork ? 0.12f : 0.3f)).Unit * r; if (!fork) tip = V3.Mix(tip, pose.aim, pose.grip);
        if (!fork) { Add(from, 2.4f, tip, 3, Part.tongue, 1, U); return; }
        var mid = V3.Mix(from, tip, 0.6f); Add(from, 1.7f, mid, 1.5f, Part.tongue, 1, U); foreach (float y in new[] { 1f, -1f }) Add(mid, 1.5f, tip + L * (y * r * 0.28f) + U * (sin(o.u.view.w * 30) * r * 0.1f), 1.1f, Part.tongue, 1, U);
    }

    void LizardLeg(V3 root, V3 foot, float side, bool front)
    {
        var knee = V3.Mix(root, foot, 0.5f) + new V3(front ? -3 : 3, side * 4.5f, 3.5f);
        Add(root, front ? 6 : 7.2f, knee, 4.8f, front ? Part.foreleg : Part.hindleg, 4, t1: 0.5f); Add(knee, 4.8f, foot + new V3(0, 0, 1), 3.8f, front ? Part.forelow : Part.hindlow, 2, t0: 0.5f);
        for (int i = -1; i <= 1; i++) Add(foot, 3, foot + new V3(6.2f - abs(i) * 1.2f, i * 4 + side * 1.2f, -0.6f), 1.7f, Part.paw, 1.5f);
        o.bones.Add(new[] { Flat(root), Flat(knee), Flat(foot), Flat(foot + new V3(6, 0, 0)) });
    }
    void LizardBody(Style s, float hr, float cr, V3 dorsal)
    {
        // Two more bones beside the spine make the body flat and wide.
        var lat = new V3(0, 1, 0); float spine = 7.5f * (0.4f + 0.6f * s.fluff);
        foreach (float y in new[] { 1f, -1f })
        {
            V3 a = pose.hip + lat * (y * hr * 0.42f) - dorsal * 2, b = pose.chest + lat * (y * cr * 0.42f) - dorsal * 2; Add(a, hr * 0.78f, b, cr * 0.76f, Part.body, 5, dorsal);
            for (int i = 0; i < 5; i++) { var at = V3.Mix(a, b, i / 4f * 0.95f) + lat * (y * mix(hr, cr, i / 4f) * 0.7f); Spike(at, lat * y + (pose.hip - pose.chest).Unit * 0.75f + dorsal * 0.15f, spine, 3.4f); }
        }
        LizardLeg(pose.chest + new V3(0, 8, -3), pose.fl, 1, true); LizardLeg(pose.chest + new V3(0, -8, -3), pose.fr, -1, true); LizardLeg(pose.hip + new V3(-2, 8, -2), pose.hl, 1, false); LizardLeg(pose.hip + new V3(-2, -8, -2), pose.hr, -1, false);
    }
}
