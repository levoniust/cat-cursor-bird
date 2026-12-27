// The Mac shader, in HLSL.
struct Prim { float4 a, b, sh, up, info; };
struct U { float4 view, headC, headF, headL, headU, fur, fur2, eye, pupil, outline, lineC, inner, acc, p1, p2, p3; };
cbuffer C0 : register(b0) { U u; };
cbuffer C1 : register(b1) { Prim pr[100]; };
cbuffer C2 : register(b2) { int4 cl[1024]; };       // the bones that can reach each small square of the picture, see Cells
int bone(int k) { return cl[k >> 2][k & 3]; }
float4 vs(uint i : SV_VertexID) : SV_Position { float2 p = float2(i & 2, (i << 1) & 2); return float4(p * 2 - 1, 0, 1); }

float cross2(float2 a, float2 b) { return a.x * b.y - a.y * b.x; }
// Exact distance to a capsule whose ends have different radii.
float cone(float2 p, float2 a, float2 b, float ra, float rb) {
    float2 ba = b - a; float l2 = dot(ba, ba), dr = ra - rb;
    if (l2 <= dr * dr + 1e-4) return min(length(p - a) - ra, length(p - b) - rb);
    float l = sqrt(l2); float2 d = ba / l, q = p - a; float2 w = float2(abs(cross2(d, q)), dot(d, q));
    float s = dr / l, c = sqrt(1 - s * s), k = dot(w, float2(-s, c));
    if (k < 0) return length(w) - ra;
    if (k > c * l) return length(w - float2(0, l)) - rb;
    return dot(w, float2(c, s)) - ra;
}
float smin(float a, float b, float k) { if (k < .01) return min(a, b); float h = max(k - abs(a - b), 0.0) / k; return min(a, b) - h * h * k * .25; }
float cover(float d, float aa) { return clamp(.5 - d / aa, 0.0, 1.0); }
float hash(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 43758.5); }

// The bird's feathers. Colours and patterns are laid out over the whole bird, not bone by bone, so there is no seam where two bones meet.
// at0 = the point on the surface, nrm = which way it faces, tip = how far that is along the bone, T = place on the bone, kind = which feather.
float bars(float x) { return smoothstep(.50, .74, abs(frac(x) - .5) * 2); }
float3 plumage(int part, float T, float kind, float3 at0, float3 nrm, float tip) {
    float3 green = u.fur.rgb, sun = u.fur2.rgb, blush = u.inner.rgb, cream = float3(.91, .86, .75), red = lerp(blush, float3(.90, .22, .08), .68), orange = lerp(sun, float3(.96, .47, .20), .72);
    bool jenday = u.headF.w > .5; int pat = int(u.p1.x); float m = 0; float3 c = green, root = green;
    if (part >= 4 && part <= 7) return jenday ? float3(.47, .43, .44) : float3(.89, .68, .64);
    if (part == 13) return (jenday ? lerp(float3(.27, .25, .28), float3(.13, .12, .14), smoothstep(.45, 1.0, T)) : lerp(float3(.93, .87, .79), float3(.72, .62, .58), smoothstep(.45, 1.0, T))) * lerp(.90, 1.03, clamp(nrm.y + .5, 0.0, 1.0));
    if (part == 15) return float3(.70, .20, .24);
    if (part == 16) return lerp(lerp(float3(1.0, .91, .60), float3(.80, .50, .20), 1 - smoothstep(.05, .20, T + .45 * tip)), float3(.70, .44, .16), smoothstep(.70, .90, length(nrm.xy)));     // the fry it holds
    if (part == 1 || part == 2 || part == 8) {                                         // head and crest: h = forward, sideways, up
        float3 v = normalize(at0 - u.headC.xyz + float3(0, 0, 1e-3)); float f = dot(v, u.headF.xyz), l = dot(v, u.headL.xyz), uu = dot(v, u.headU.xyz); float3 h = float3(f, abs(l), uu);
        if (jenday) {
            c = lerp(sun, blush, .55 * (1 - smoothstep(.25, .75, length((h - float3(.80, .52, .05)) * float3(1, 1, .9)))));  // orange around the eyes,
            c = lerp(c, blush, .45 * (1 - smoothstep(.15, .50, length(h - float3(.92, .0, .38)))));                            // over the beak
            c = lerp(c, blush, .60 * (1 - smoothstep(.12, .42, length(h - float3(.42, .86, -.22)))));                          // and on the cheek
            c = lerp(c, lerp(sun, cream, .45), smoothstep(.45, .95, h.z) * .6);
        } else {
            c = lerp(orange, sun, smoothstep(-.25, -.85, h.z) * .7);
            c = lerp(c, lerp(orange, cream, .45), smoothstep(.40, .95, h.z) * .8);                                        // a little paler on top
            c = lerp(c, lerp(orange, red, .35), 1 - smoothstep(.22, .46, length((h - float3(.90, .0, .34)) * float3(1, .75, 1.3)))); // warm brow
            c = lerp(c, lerp(sun, green, .10), 1 - smoothstep(.34, .62, length(h - float3(.80, .25, -.42))));     // gold around the beak
            c = lerp(c, lerp(blush, red, .55), 1 - smoothstep(.16, .40, length(h - float3(.42, .86, -.20))));    // rosy cheek
            c = lerp(c, green, smoothstep(-.10, .22, -f * .95 - max(uu, 0.0) * .28 + (part == 8 ? .12 * T : 0.0)));             // green from the nape down
        }
        float rear = 1 - smoothstep(.10, .35, f), low = smoothstep(-.65, -.25, uu);
        if (pat == 1) m = bars(uu * 2.1 + .1) * rear * low * (1 - smoothstep(.55, .75, uu));
        if (pat == 2) m = smoothstep(.0, .16, f - uu * .9 - .12);
        if (pat == 3) m = rear * low * smoothstep(.0, .12, l * 1.1 + uu * .55 - .28 + .06 * sin(uu * 9));
        if (pat == 4) m = 1 - smoothstep(.45, .85, length(float2(l, uu + .10)) + (f < 0 ? 1.0 : 0.0));
        if (pat == 5) { float2 g = float2(l, uu) * 2.6 + 7, k = floor(g), o = frac(g) - .5; float r = hash(k); m = rear * low * (r > .3 ? 1 - smoothstep(.18, .30, length(o - (r - .5) * .3)) : 0.0); }
    }
    float3 crown = c;
    if (part <= 1 || part == 3 || (part == 14 && kind < .5)) {                  // body, neck and thighs: a = 0 at the hip, 1 at the chest, 1.6 under the head
        float3 A = pr[0].a.xyz, B = pr[0].b.xyz, N = pr[1].b.xyz, up0 = pr[0].up.xyz, ax = normalize(B - A + float3(0, 0, 1e-3)), an = normalize(N - B + float3(0, 0, 1e-3));
        float len = max(length(B - A), 6.0), ln = max(length(N - B), 6.0), a0 = dot(at0 - A, ax) / len, a1 = dot(at0 - B, an) / ln, on = smoothstep(-.15, .65, a1);
        float3 u0 = normalize(up0 - ax * dot(up0, ax)), u1 = normalize(up0 - an * dot(up0, an)), r0 = at0 - lerp(A, B, clamp(a0, 0.0, 1.0)), r1 = at0 - lerp(B, N, clamp(a1, 0.0, 1.0));
        float3 v0 = normalize(r0 + float3(0, 0, 1e-3)), v1 = normalize(r1 + float3(0, 0, 1e-3));
        float a = lerp(min(a0, 1.2), 1 + max(a1, 0.0) * .6, on), dorsal = lerp(dot(v0, u0), dot(v1, u1), on), lat = lerp(dot(v0, cross(ax, u0)), dot(v1, cross(an, u1)), on), back;
        float wings = smoothstep(.15, .55, a) * (1 - smoothstep(1.15, 1.6, a));
        if (jenday) {
            c = lerp(sun, blush, 1 - smoothstep(.75, 1.45, a));                                                     // yellow neck, orange-red front
            c = lerp(c, red, (1 - smoothstep(.25, .85, length(float2(a - .25, lat * .8)))) * smoothstep(.0, .5, -dorsal) * .55);
            c = lerp(c, green, smoothstep(-.25, -.60, a) * .6);
            back = smoothstep(-.12, .20, dorsal + .60 * abs(lat) * wings) * (1 - smoothstep(1.0, 1.4, a));
            c = lerp(c, green, back);
        } else {
            c = lerp(lerp(sun, blush, .10 * smoothstep(.15, .55, a)), lerp(sun, orange, .45), smoothstep(1.1, 1.6, a));
            c = lerp(c, red, (1 - smoothstep(.25, .62, length(float2((a - .12) * 1.25, lat * .8)))) * smoothstep(.0, .5, -dorsal));
            c = lerp(c, lerp(sun, green, .35), smoothstep(-.28, -.45, a) * .7);
            back = smoothstep(-.12, .18, dorsal + .60 * abs(lat) * wings);
            c = lerp(c, green, back);
        }
        if (part == 1) c = lerp(c, crown, smoothstep(1.20, 1.60, a));          // the neck takes the colours of the head as it gets there
        m = 0; if (part == 3) { c = lerp(c, lerp(jenday ? blush : sun, green, .10), .7 * (1 - back)); }
        float free = smoothstep(-.05, .25, dorsal) * (1 - smoothstep(.75, 1.10, a)) * (part == 3 ? 0.0 : 1.0);
        if (pat == 1) m = bars(a * 2.2) * free;
        if (pat == 2) m = part == 3 ? 1.0 : 1 - back;
        if (pat == 3) m = free * smoothstep(.0, .14, sin(a * 5 + dorsal * 1.5));
        if (pat == 5) { float2 g = float2(a * 2.6 + 3, lat * 1.6 + 9.5), k = floor(g), o = frac(g) - .5; float r = hash(k); m = free * (r > .3 ? 1 - smoothstep(.18, .30, length(o - (r - .5) * .3)) : 0.0); }
        root = lerp(green, c, smoothstep(.50, .95, dorsal));                   // what the arm of the wing grows out of
    }
    if (part == 9 || part == 14) {                                      // tail and wings, feather by feather
        float3 blue = lerp(green * float3(.35, .45, .75), float3(.13, .33, .66), .75);
        if (part == 9) c = lerp(green * .92, jenday ? blue : blush * float3(.70, .38, .32), smoothstep(.38, .95, T)) * (1 - .10 * (kind - 1));
        else {
            c = lerp(green, jenday ? blue : green * float3(.50, .60, .70), smoothstep(.42, .95, T));              // darker towards the tips,
            c = kind < .5 ? lerp(root, c, smoothstep(.0, .22, T)) : lerp(c, (jenday ? c : green) * 1.12 + .05, smoothstep(.62, .95, length(nrm.xy)) * .75 * smoothstep(.30, .46, T)); // each feather with a light edge
        }
        float free = smoothstep(.32, .48, T); m = 0;                                  // markings start where the feathers come apart
        if (pat == 1) m = bars(T * 3.3) * free;
        if (pat == 2) m = smoothstep(.66, .80, T);
        if (pat == 3) m = (kind == 2 || kind == 4 ? 1.0 : 0.0) * free;
        if (pat == 4) m = smoothstep(.45, .80, T);
        if (pat == 5) { float2 g = float2(T * 5 + kind * 1.7, dot(nrm.xy, nrm.yx) + 9.5), k = floor(g), o = frac(g) - .5; float r = hash(k); m = free * (r > .3 ? 1 - smoothstep(.20, .34, length(o * float2(1, .8))) : 0.0); }
    }
    // A marking on feathers that already have its colour takes the main colour instead.
    float same = pat == 2 || pat == 4 ? 0.0 : 1 - smoothstep(.10, .45, length(c - sun));
    return lerp(c, lerp(sun, green, same), clamp(m, 0.0, 1.0));
}

// The skin of the bearded dragon and the snake. Like the feathers, the markings follow the whole animal: T runs on from one bone to the next.
float3 scales(int part, float T, float kind, float3 at0, float3 nrm, float dorsal) {
    float3 back = u.fur.rgb, belly = u.fur2.rgb, mark = u.inner.rgb, c = back; bool snake = u.p3.z > 6.5, cleo = snake && u.headF.w > .5; int pat = int(u.p1.x); float m = 0, own = pat == 0 || pat == 2 || pat == 4 ? 1.0 : 0.0;
    if (part == 15) return float3(.80, .20, .26);
    if (part == 17) return lerp(back, belly, .10 + .50 * T);                             // spines, paler at the tips
    if (part == 18) return lerp(lerp(lerp(back, belly, .35), mark, .42 + .18 * T), mark * .75, smoothstep(.0, .8, kind));   // the beard, dark when it is puffed up
    if (part == 2 || part == 12) {                                                  // head: h = forward, sideways, up
        float3 v = normalize(at0 - u.headC.xyz + float3(0, 0, 1e-3)); float f = dot(v, u.headF.xyz), l = dot(v, u.headL.xyz), uu = dot(v, u.headU.xyz); float3 h = float3(f, abs(l), uu);
        c = lerp(back, belly, smoothstep(-.28, -.46, uu) * .9);                                                     // pale lips and chin
        if (snake) {
            float spear = max(1 - smoothstep(.10, .16, abs(h.y - .10 - .38 * clamp(.80 - f, 0.0, 1.0))), 1 - smoothstep(.10, .16, length(float2(h.y, (f - .62) * .8)))) * smoothstep(.45, .60, uu + .25 * max(-f, 0.0)) * smoothstep(-.75, -.45, f);
            float stripe = (1 - smoothstep(.07, .12, abs(uu - .06 + .30 * (.6 - f)))) * smoothstep(.62, .74, h.y) * (1 - smoothstep(.45, .60, f));
            if (cleo) {     // red crown, golden nose, white lips, and a broken pale line around the mark on her head
                float3 gold = lerp(back, float3(1.0, .78, .28), .75); float crown = smoothstep(.02, .30, uu) * (1 - smoothstep(.50, .74, f)), line_ = spear * (1 - spear) * 4;
                c = lerp(back, mark, .74 * crown); c = lerp(c, gold, smoothstep(.74, .97, f) * .95); c = lerp(c, gold, (1 - smoothstep(.06, .22, abs(uu + .16))) * .45);
                c = lerp(c, belly, smoothstep(-.24, -.32, uu)); c = lerp(c, lerp(back, belly, .55), line_ * .6 * smoothstep(.25, .45, hash(floor(float2(f, l) * 7 + 20))) * step(.1, uu));
            } else c = lerp(c, mark, max(spear, stripe) * .9);
        } else {
            float stripe = (1 - smoothstep(.10, .20, abs(uu - .10 + .25 * (.5 - f)))) * smoothstep(.60, .78, h.y) * (1 - smoothstep(.40, .60, f));
            c = lerp(c, lerp(back, mark, .55), stripe); c = lerp(c, lerp(back, belly, .55), (1 - smoothstep(.16, .34, length(h - float3(.55, .30, .78)))) * .7);
        }
        c = lerp(c, mark * .6, 1 - smoothstep(.035, .060, length(h - float3(.965, .115, -.235))));                      // nostrils
        float rear = 1 - smoothstep(.15, .40, f), low = smoothstep(-.45, -.20, uu);
        if (pat == 1) m = bars(uu * 2.1 + .1) * rear * low;
        if (pat == 2) m = smoothstep(.02, -.10, uu);
        if (pat == 3) m = low * smoothstep(.0, .12, l * 1.1 + uu * .55 - .28 + .06 * sin(uu * 9));
        if (pat == 4) return lerp(c, mark, (1 - smoothstep(.45, .85, length(float2(l, uu + .10)) + (f < 0 ? 1.0 : 0.0))) * .8);
        if (pat == 5) { float2 g = float2(l, uu) * 2.6 + 7, k = floor(g), o = frac(g) - .5; float r = hash(k); m = rear * low * (r > .3 ? 1 - smoothstep(.18, .30, length(o - (r - .5) * .3)) : 0.0); }
        return lerp(c, belly, clamp(m, 0.0, 1.0));
    }
    if (snake) {                                                                    // T: 0 behind the head, 1 at the tip of the tail
        float under = smoothstep(-.02, -.22, dorsal), n = T * 10, k = frac(n) - .5, r = length(float2(k / .37, (1 - max(dorsal, 0.0)) / .66)) + (dorsal < 0 ? 1.0 : 0.0), thin = (1 - smoothstep(.93, .97, T)) * (1 - smoothstep(.07, .10, T) * (1 - smoothstep(.17, .20, T)));     // none where the neck turns up
        if (cleo) {         // red saddles nearly as wide as the gaps are narrow, golden sides, and pale scales where the two meet
            float round_ = acos(clamp(dorsal, -1.0, 1.0)); float2 g = float2(T * 40, round_ * 2.3 + 6); g.y += .5 * frac(floor(g.x) * .5) * 2; float2 q = floor(g), o = frac(g) - .5; float s = hash(q), gap = smoothstep(.34, .50, max(abs(o.x), abs(o.y)));
            r = length(float2(k / .47, max(round_ - .12, 0.0) / 1.3)) + (s - .5) * .16; float edge = smoothstep(.86, .96, r) * (1 - smoothstep(1.04, 1.16, r));
            c = lerp(c, lerp(back, float3(.98, .70, .22), .7), smoothstep(.70, .05, dorsal) * .75);
            c = lerp(c, mark, (1 - smoothstep(.90, 1.02, r)) * own * thin); c = lerp(c, belly, gap * .16 * (1 - under));
            c = lerp(c, belly, edge * own * thin * smoothstep(.36, .46, s) * .85); c = lerp(c, belly, step(.95, s) * (1 - smoothstep(.30, .42, length(o))) * .7 * thin);
            c = lerp(c, lerp(back, belly, .6), smoothstep(.94, 1.0, T));
        } else {
        c = lerp(c, mark * .55, (1 - smoothstep(1.00, 1.10, r)) * own * thin); c = lerp(c, mark, (1 - smoothstep(.80, .88, r)) * own * thin);      // saddles with a dark edge
        }
        c = lerp(c, belly, under);
        if (pat == 1) m = bars(n) * (1 - under);
        if (pat == 2) m = max(smoothstep(.42, .30, dorsal), smoothstep(.90, .92, T));
        if (pat == 3) m = smoothstep(.0, .14, sin(T * 21 + 1) + .35 * sin(T * 47) + dorsal * .3 - .2);
        if (pat == 4) c = lerp(c, mark, max(smoothstep(.78, .94, T), 1 - smoothstep(.05, .14, T)) * .85);
        if (pat == 5) { float2 g = float2(T * 22, dorsal * 1.3 + 9.2), q = floor(g), o = frac(g) - .5; float s = hash(q); m = s > .25 ? 1 - smoothstep(.24, .36, length(o - (s - .5) * .3)) : 0.0; }
        return lerp(c, belly, clamp(m, 0.0, 1.0));
    }
    float dark = 0;
    if (part <= 1) {                                                                // body and neck: a = 0 at the hip, 1 at the chest
        float3 A = pr[0].a.xyz, B = pr[0].b.xyz, up = pr[0].up.xyz, ax = normalize(B - A + float3(0, 0, 1e-3)); float len = max(length(B - A), 8.0), a = dot(at0 - A, ax) / len; float3 off = at0 - A - ax * a * len;
        float3 w = off / (pr[0].a.w * 1.25); float top = dot(w, up), side = dot(w, cross(ax, up)), on = smoothstep(-.05, .30, top) * (1 - smoothstep(1.05, 1.35, a));
        dark = bars(a * 2.1 + .12 + .10 * abs(side)) * on; float oval = (1 - smoothstep(.55, .85, length(float2((frac(a * 2.1 + .62) - .5) * 2.4, (abs(side) - .42) * 3.6)))) * on;
        c = lerp(c, lerp(back, belly, .75), oval * own); c = lerp(c, belly, smoothstep(-.10, -.45, top) * .9);
        float free = smoothstep(-.35, .0, a) * (1 - smoothstep(1.0, 1.3, a));
        if (pat == 1) m = bars(a * 3.1) * on;
        if (pat == 2) m = smoothstep(.10, -.10, top);
        if (pat == 3) m = free * smoothstep(.0, .14, sin(a * 5 + side * 2.5));
        if (pat == 5) { float2 g = float2(a * 2.6 + 3, side * 1.9 + 9.5), k = floor(g), o = frac(g) - .5; float r = hash(k); m = free * (r > .3 ? 1 - smoothstep(.18, .30, length(o - (r - .5) * .3)) : 0.0); }
    } else if (part == 9) {
        float free = smoothstep(.10, .22, T); dark = bars(T * 6.5) * free; c = lerp(c, belly, smoothstep(-.25, -.6, dorsal) * .8);
        if (pat == 1) m = dark; if (pat == 2) m = smoothstep(.80, .84, T); if (pat == 3) m = step(.45, T); if (pat == 4) { c = lerp(c, mark, smoothstep(.35, .85, T) * .8); dark = 0; }
        if (pat == 5) m = bars(T * 5 + .3) * free * step(.0, dorsal);
    } else {                                                                        // legs and feet
        float free = smoothstep(.22, .36, T); if (part != 7) dark = bars(T * 3.2 + .15) * free; else T = 1;
        if (pat == 1 && part != 7) m = dark; if (pat == 2 && part == 7) m = 1; if (pat == 4) { c = lerp(c, mark, smoothstep(.45, 1.0, T) * .8); dark = 0; }
    }
    c = lerp(c, lerp(back, mark, .42), dark * own * (dorsal < -.3 ? 0.0 : 1.0));
    return lerp(c, belly, clamp(m, 0.0, 1.0));
}

// What one point of the picture hits: the outline, the bone on top there, and how near the parts are that cast a crease.
struct Hit { float D, best, nearest, wt, dh, headZ, dl, legZ, dEar, dEar2, dw, wingZ; int win; uint2 touch; };
static const float2 corner[4] = { float2(-.125, -.375), float2(.375, -.125), float2(-.375, .125), float2(.125, .375) };

float4 cone4(float4 qx, float4 qy, float2 ba, float ra, float rb) {       // cone() for four points at once
    float l2 = dot(ba, ba), dr = ra - rb; float4 ea = sqrt(qx * qx + qy * qy) - ra; float4 bx = qx - ba.x, by = qy - ba.y; float4 eb = sqrt(bx * bx + by * by) - rb, wyl;
    if (l2 <= dr * dr + 1e-4) return min(ea, eb);
    float l = sqrt(l2); float2 d = ba / l; float4 wx = abs(d.x * qy - d.y * qx), wy = d.x * qx + d.y * qy;
    float s = dr / l, c = sqrt(1 - s * s); float4 k = wy * c - wx * s; wyl = wy - l;
    return k < 0 ? sqrt(wx * wx + wy * wy) - ra : (k > c * l ? sqrt(wx * wx + wyl * wyl) - rb : wx * c + wy * s - ra);
}
/// The bones, once, for the four samples of a pixel. The same as the first loop of shade().
void find4(float2 at, int4 cell, out Hit o[4]) {
    float s = u.view.x; float4 px, py; [unroll] for (int k = 0; k < 4; k++) { px[k] = (at.x + corner[k].x) / s; py[k] = (u.view.y - at.y - corner[k].y) / s; }
    float4 D = 1e3, best = -1e4, nearest = 1e3, dh = 1e3, headZ = -1e4, dl = 1e3, legZ = -1e4, dEar = 1e3, dEar2 = 1e3, dw = 1e3, wingZ = -1e4, wt = 0, nt = 0; int4 win = 0, near = 0; uint4 ta = 0, tb = 0;
    [loop] for (int e = 0; e < cell.y; e++) {
        int i = bone(cell.x + e); Prim q = pr[i]; float2 ba = q.b.xy - q.a.xy; float4 qx = px - q.a.x, qy = py - q.a.y;
        float4 d = cone4(qx, qy, ba, q.a.w, q.b.w);
        if (q.up.w < .01) D = min(D, d); else { float4 h = max(q.up.w - abs(D - d), 0.0) / q.up.w; D = min(D, d) - h * h * q.up.w * .25; }
        uint4 on = (d < 0 || d < nearest + 3.5) ? 1u : 0u; if (e < 32) ta |= on << uint(e); else tb |= on << uint(e & 31);
        [branch] if (all(d > 4 && d >= nearest)) continue;
        float4 t = clamp((qx * ba.x + qy * ba.y) / max(dot(ba, ba), 1e-3), 0.0, 1.0), r = lerp(q.a.w, q.b.w, t), z = lerp(q.a.z, q.b.z, t);
        int part = int(q.info.x); bool worn = u.p3.z >= 5 && (part == 10 || part == 11 || part == 13 || part == 15 || part >= 19);
        near = d < nearest ? i : near; nt = d < nearest ? t : nt; nearest = min(nearest, d);
        float4 ox = px - lerp(q.a.x, q.b.x, t), oy = py - lerp(q.a.y, q.b.y, t), zz = z + sqrt(max(r * r - (ox * ox + oy * oy), 0.0)) + (worn ? (part == 13 && abs(q.info.z - .85) > .01 ? 1.4 : 3.0) : 0.0);
        bool4 top = d < 0 && zz > best; best = top ? zz : best; win = top ? i : win; wt = top ? t : wt;
        if (part == 2) { headZ = d < dh ? z : headZ; dh = min(dh, d); }
        if (part == 4 || part == 6) { bool4 n = d > 0 && d < dl; legZ = n ? z : legZ; dl = n ? d : dl; }
        if (part == 8) { if (q.info.w > 0) dEar = min(dEar, d); else dEar2 = min(dEar2, d); }
        if (part == 14 && q.info.w > 0) { wingZ = d < dw ? z : wingZ; dw = min(dw, d); }
    }
    bool4 none = best < -9e3; win = none ? near : win; wt = none ? nt : wt;
    [unroll] for (int j = 0; j < 4; j++) { Hit h; h.D = D[j]; h.best = best[j]; h.nearest = nearest[j]; h.wt = wt[j]; h.dh = dh[j]; h.headZ = headZ[j]; h.dl = dl[j]; h.legZ = legZ[j]; h.dEar = dEar[j]; h.dEar2 = dEar2[j]; h.dw = dw[j]; h.wingZ = wingZ[j]; h.win = win[j]; h.touch = uint2(ta[j], tb[j]); o[j] = h; }
}

/// The bones at one point.
Hit find(float2 at, int4 cell) {
    float2 p = float2(at.x, u.view.y - at.y) / u.view.x;
    float D = 1e3, best = -1e4, nearest = 1e3, dh = 1e3, headZ = -1e4, dl = 1e3, legZ = -1e4;
    float dEar = 1e3, dEar2 = 1e3, dw = 1e3, wingZ = -1e4; int win = 0, near = 0; uint2 touch = uint2(0, 0); float wt = 0, nt = 0;
    [loop] for (int e = 0; e < cell.y; e++) {
        int i = bone(cell.x + e); Prim q = pr[i];
        float d = cone(p, q.a.xy, q.b.xy, q.a.w, q.b.w);
        D = smin(D, d, q.up.w);
        if (d < 0 || d < nearest + 3.5) { if (e < 32) touch.x |= 1u << uint(e); else touch.y |= 1u << uint(e & 31); }    // these may lend their colour
        [branch] if (d > 4 && d >= nearest) continue;                                    // too far to matter for anything below
        float2 ba = q.b.xy - q.a.xy; float t = clamp(dot(p - q.a.xy, ba) / max(dot(ba, ba), 1e-3), 0.0, 1.0);
        float r = lerp(q.a.w, q.b.w, t), z = lerp(q.a.z, q.b.z, t);
        int part = int(q.info.x); bool worn = u.p3.z >= 5 && (part == 10 || part == 11 || part == 13 || part == 15 || part >= 19);
        if (d < nearest) { nearest = d; near = i; nt = t; }
        if (d < 0) {
            float2 off = p - lerp(q.a.xy, q.b.xy, t); float h = sqrt(max(r * r - dot(off, off), 0.0));
            float zz = z + h + (worn ? (part == 13 && abs(q.info.z - .85) > .01 ? 1.4 : 3.0) : 0.0);
            if (zz > best) { best = zz; win = i; wt = t; }
        }
        if (part == 2) { if (d < dh) { dh = d; headZ = z; } }
        if ((part == 4 || part == 6) && d > 0 && d < dl) { dl = d; legZ = z; }
        if (part == 8) { if (q.info.w > 0) dEar = min(dEar, d); else dEar2 = min(dEar2, d); }
        if (part == 14 && q.info.w > 0 && d < dw) { dw = d; wingZ = z; }
    }
    if (best < -9e3) { win = near; wt = nt; }
    Hit o; o.D = D; o.best = best; o.nearest = nearest; o.wt = wt; o.dh = dh; o.headZ = headZ; o.dl = dl; o.legZ = legZ; o.dEar = dEar; o.dEar2 = dEar2; o.dw = dw; o.wingZ = wingZ; o.win = win; o.touch = touch; return o;
}
// `shadow` below zero: work it out. It is soft, so the four samples of an edge can share one.
float4 paint(float2 at, Hit o, int4 cell, inout float shadow) {
    float s = u.view.x, aa = 1.3 / s;
    float2 p = float2(at.x, u.view.y - at.y) / s;
    float D = o.D, best = o.best, nearest = o.nearest, wt = o.wt, dh = o.dh, headZ = o.headZ, dl = o.dl, legZ = o.legZ, dEar = o.dEar, dEar2 = o.dEar2, dw = o.dw, wingZ = o.wingZ, S = 1e3, contact = 1e3; int win = o.win; uint2 touch = o.touch;
    float inside = cover(D, aa), ow = u.p1.y, rim = cover(D - ow, aa);
    [branch] if (rim < 1 && shadow < 0) [loop] for (int j = 0; j < cell.w; j++) { // the shadow, where the animal does not hide it
        // It lies on the ground, so it is as squashed as the ground is.
        Prim q = pr[bone(cell.z + j)]; float2 gy = float2(1, 2.1); float ds = cone(p * gy, q.sh.xy * gy, q.sh.zw * gy, q.a.w * .85, q.b.w * .85);
        S = smin(S, ds, 6); if (int(q.info.x) == 7) contact = min(contact, ds);
    }
    if (shadow < 0) shadow = rim < 1 ? u.p3.x * (.85 * smoothstep(9.0, -12.0, S) + .75 * smoothstep(8.0, -5.0, contact)) : -1.0;
    float halo = .10 * smoothstep(ow + 3.5, ow, D);                             // keeps the white edge readable on white pages
    float4 c = float4(0, 0, 0, max(max(shadow, 0.0), halo));
    c = c * (1 - rim) + float4(u.outline.rgb, 1) * rim;
    if (D > aa) return c;                                                       // outside the outline: no colour to work out
    Prim w = pr[win]; float3 nrm = float3(0, 0, 1);
    if (best > -9e3) { float r = lerp(w.a.w, w.b.w, wt); float2 off = p - lerp(w.a.xy, w.b.xy, wt); nrm = float3(off, sqrt(max(r * r - dot(off, off), 0.0))) / r; }
    int part = int(w.info.x), pat = int(u.p1.x);
    float T = lerp(w.info.y, w.info.z, wt), dorsal = dot(nrm, w.up.xyz);
    float3 vF = u.headF.xyz, vL = u.headL.xyz, vU = u.headU.xyz;
    float2 hq = (p - u.headC.xy) / u.headC.w; float hh = 1 - dot(hq, hq);
    float3 hv = float3(hq, sqrt(max(hh, 0.0)));
    float f = dot(hv, vF), l = dot(hv, vL), uu = dot(hv, vU);
    bool isHead = part == 2 || part == 12, bird = u.p3.z == 5, own = u.p3.z >= 5;       // own: with feathers or scales

    float3 col = u.fur.rgb, crease = u.lineC.rgb; float m = 0;
    if (own && part != 10 && part != 11 && part < 19) {
        // Feathers melt into each other where two parts meet, so nothing jumps when they turn. Beak, feet and the fry keep their edges.
        bool soft = part <= 3 || part == 8 || part == 9 || part == 14, open = best < -9e3; float3 sum = float3(0, 0, 0); float all = 0;
        [loop] for (int e = 0; e < cell.y; e++) {
            if (e < 64 && (((e < 32 ? touch.x : touch.y) >> uint(e & 31)) & 1u) == 0u) continue;
            int i = bone(cell.x + e); Prim q = pr[i]; int o = int(q.info.x);
            if (i != win && (!soft || !(o <= 3 || o == 8 || o == 9 || o == 14))) continue;
            float2 ba = q.b.xy - q.a.xy; float t = clamp(dot(p - q.a.xy, ba) / max(dot(ba, ba), 1e-3), 0.0, 1.0), r = lerp(q.a.w, q.b.w, t), z = lerp(q.a.z, q.b.z, t);
            float2 off = p - lerp(q.a.xy, q.b.xy, t); float d = length(off) - r, h = sqrt(max(r * r - dot(off, off), 0.0));
            float k = i == win ? 1.0 : open ? clamp(1 - (d - nearest) / 3, 0.0, 1.0) : d < 0 ? clamp(1 - (best - z - h) / 5, 0.0, 1.0) : 0.0;
            if (k <= 0) continue;
            float3 nn = float3(off, h) / max(length(float3(off, h)), .001);
            float3 one; float along = lerp(q.info.y, q.info.z, t);
            if (u.p3.z == 7 && (o == 9 || o == 1) && !open) {                    // the snake's skin runs on past the end of each bone: every bone measures the same point, so the joints do not show
                float3 ax = q.b.xyz - q.a.xyz, at3 = float3(p, best) - q.a.xyz; float tt = dot(at3, ax) / max(dot(ax, ax), 1e-3), past = max(max(-tt, tt - 1), 0.0);
                if (i != win && past > .8) continue; k *= 1 - .9 * smoothstep(.0, .8, past); along = lerp(q.info.y, q.info.z, clamp(tt, -.8, 1.8)); nn = normalize(at3 - ax * tt + float3(0, 0, 1e-3));
            }
            if (u.p3.z == 7 && i != win && abs(along - T) > .06) continue;       // one coil does not shine through another
            [branch] if (bird) one = plumage(o, along, q.info.w, float3(p, z + h), nn, dot(nn, normalize(q.b.xyz - q.a.xyz + float3(0, 0, 1e-3)))); else one = scales(o, along, q.info.w, float3(p, z + h), nn, dot(nn, q.up.xyz));
            sum += k * k * one; all += k * k;
        }
        col = sum / all; crease = col * .72;
    }
    if (part <= 9 || part == 12 || part == 14) {
        if (own && pat < 6) {                                                 // done in plumage()
        } else if (pat == 1) {
            float wv = .04 * sin(dorsal * 5);
            if (part == 0 || part == 1) { float b = abs(frac((T + (part == 1 ? .1 : 0.0) + wv) * 3.4) - .5) * 2; m = smoothstep(0.0, .12, b - lerp(1.02, .60, clamp(dorsal * .75 + .55, 0.0, 1.0))); }
            else if (part == 9) { float b = abs(frac(T * 5.5) - .5) * 2; m = smoothstep(.0, .15, b - .5); }
            else if (part >= 3 && part <= 6) { float b = abs(frac(T * 4 + .2) - .5) * 2; m = smoothstep(.0, .15, b - .72) * step(.2, T); }
            else if (part == 2 && hh > 0) {
                float a = max(0.0, 1 - smoothstep(.35, .95, uu));
                [unroll] for (int k = -1; k <= 1; k++) { float len = k == 0 ? .30 : .42; m = max(m, (1 - smoothstep(.03, .065, abs(l - k * .2))) * smoothstep(len, len + .08, uu)); }
                if (abs(l) > .72) m = max(m, 1 - smoothstep(.03, .06, min(abs(uu - .02), abs(uu + .24))));
                
            }
        } else if (pat == 2) {
            if (part == 0) m = smoothstep(.12, .2, -dorsal - .1);
            if (part == 1) m = smoothstep(.0, .1, -dorsal - .15);
            if (part == 7) m = 1;
            if (part == 4 || part == 6) m = smoothstep(.72, .76, T);
            if (part == 9) m = smoothstep(.74, .76, T);
            if (part == 2 && hh > 0 && f > 0) m = max(smoothstep(.0, .06, .50 - length(float2(l * .95, uu + .52))), smoothstep(0.0, .03, .10 - abs(l) - max(0.0, uu) * .12) * step(uu, .7) * step(-.5, uu) * (u.p3.z == 1 ? 0.0 : 1.0));
            if (part == 12) m = step(dorsal, .25);
        } else if (pat == 3) {
            if (part == 0) m = step(.42, sin(T * 6.5 + 1.2) * .7 + dorsal * .75);
            if (part == 2 && hh > 0) m = step(.0, l * 1.1 + uu * .55 - .28 + .06 * sin(uu * 9));
            if (part == 8) m = w.info.w > 0 ? 1 : 0;
            if (part == 9) m = step(.35, T);
            if (part == 5) m = step(T, .3);
            if (u.p3.z == 4 && part == 8) m = 1;
        } else if (pat == 4) {
            if (part >= 7 && part <= 9) m = 1;
            if (part == 4 || part == 6) m = smoothstep(.45, 1.0, T);
            if (part == 2 && hh > 0) m = 1 - smoothstep(.45, .95, length(float2(l, uu + .22)) + (f < 0 ? 1.0 : 0.0));
            if (part == 12) m = 1;
        } else if (pat == 5) {
            float2 g = part == 2 ? float2(l, uu) * 2.6 + 7 : float2(T * 4 + part * 3.1, dorsal * 2.1 + 9);
            float2 c = floor(g), o = frac(g) - .5; float r = hash(c);
            m = r > .3 ? 1 - smoothstep(.2, .28, length(o - (r - .5) * .3)) : 0;
            if (part == 2 && f > .3 && uu < .25) m = 0;
            if (part == 7) m = 0;
        }
        col = lerp(col, u.fur2.rgb, clamp(m, 0.0, 1.0));
        if (u.p3.z == 1 && part == 7) col = u.inner.rgb;                       // fox socks
        if (u.p3.z == 3 && part == 12) col = u.fur2.rgb;                       // bear muzzle
        if (part == 8 && u.p3.z < 4) {                         // inside of the ear
            float d = w.info.w > 0 ? dEar : dEar2, low = u.p3.z == 3 ? 1.0 : smoothstep(.12, .5, T);
            col = lerp(col, u.inner.rgb, cover(d + 2.9, aa * 2) * smoothstep(.15, .4, vF.z) * low);
        }
    } else if (part == 10) col = u.acc.rgb * lerp(.86, 1.0, clamp(nrm.y + .7, 0.0, 1.0));
    else if (part == 11) col = float3(.985, .98, .96) * lerp(.9, 1.0, clamp(nrm.y + .8, 0.0, 1.0));
    else if (part >= 19) {                                                     // crown and tiara: gold, silver, jewels in the colour of the clothes
        float lit = dot(nrm, float3(-.40, .69, .60)), spark = smoothstep(.86, .97, lit);
        if (part == 21) col = lerp(u.acc.rgb * lerp(.55, 1.08, smoothstep(-.3, .8, lit)), ((float3)(1)), spark * .9);
        else {
            float3 low = part == 19 ? float3(.70, .40, .06) : float3(.47, .53, .66), mid = part == 19 ? float3(.98, .74, .20) : float3(.80, .85, .92), high = part == 19 ? float3(1.0, .95, .68) : float3(1, 1, 1);
            col = lerp(lerp(low, mid, smoothstep(-.25, .45, lit)), high, smoothstep(.72, .96, lit) * .85) * lerp(.74, 1.0, smoothstep(.10, .45, nrm.z));      // a darker edge, so it shows on a coat of the same colour
        }
    }
    if (part == 11 && u.p2.z < 5 && u.p3.w == 1) col = float3(.95, .75, .25) * lerp(.8, 1.05, clamp(nrm.y + .7, 0.0, 1.0));

    // Gently darker towards the ground, which gives light coats some volume
    col *= lerp(float3(.945, .925, .90), ((float3)(1)), smoothstep(-3.0, -.6, (p.y - u.headC.y) / u.headC.w));

    // Soft crease where the head or a leg overlaps the body
    if (!isHead && part != 8 && part < 10 && headZ > best && dh > 0) col = lerp(col, crease, cover(abs(dh - .5) - .3, aa) * (own ? .7 * smoothstep(1.0, 8.0, headZ - best) : .85) * smoothstep(.12, .4, vF.z) * smoothstep(-.35, .75, dot(normalize(p - u.headC.xy), normalize(float2(-vF.x, -.45)))));
    if (part < 8 && !isHead && legZ + 2 > best && dl < 2) col = lerp(col, crease, cover(abs(dl - .4) - .25, aa) * .55);

    if (bird && part < 9 && part != 8 && !isHead && dw > 0) col = lerp(col, crease, cover(abs(dw - .5) - .3, aa) * .7 * smoothstep(-5.0, 1.0, wingZ - best));

    // Face
    if (isHead && hh > 0 && f > 0) {
        float es = .245 * u.p2.w, ex = own ? .50 : .43;
        float2 e = float2(abs(l) - ex, uu - (own ? .12 : .03)) / es; float fw = max(aa / u.headC.w / es * 1.1 / max(.3, abs(f)), .02);
        if (abs(l) < 1) {
            int mode = int(u.p1.z); float open = u.p1.w;
            if (mode == 0 && open < .25) mode = 2;
            if (mode == 0) {
                float2 g = float2(e.x, e.y / lerp(.4, 1.0, open)); float r = length(g);
                col = lerp(col, u.eye.rgb, cover(r - 1, fw));
                col = lerp(col, u.pupil.rgb, cover(r - u.p3.y, fw));
                float gl = u.p3.y > .8 ? .24 : .15;                              // a glint, on the same side in both eyes
                col = lerp(col, ((float3)(1)), cover(length(g - float2(-.24, .30)) - gl, fw));
            } else if (mode == 3) {
                float r = length(e), a = atan2(e.y, e.x) / 6.28318 * (l > 0 ? 1 : -1);
                float sp = abs(frac(r * 2.1 - a - u.view.w * 1.5) - .5) * 2;
                col = lerp(col, own ? u.pupil.rgb : u.eye.rgb, cover(r - 1.05, fw) * smoothstep(.35, .6, sp));
            } else {
                float sg = mode == 1 ? 1 : -1; float2 g = float2(e.x, (e.y * sg + .45));
                float arc = max(abs(length(g) - 1) - .17, -(g.y - .25));
                float3 ec = dot(abs(u.eye.rgb - u.fur.rgb), ((float3)(1))) > .5 && u.p3.y < .8 ? u.eye.rgb : u.pupil.rgb;
                if (dot(abs(ec - u.fur.rgb), ((float3)(1))) < .3) ec = u.eye.rgb;
                if (own) ec = u.pupil.rgb;
                col = lerp(col, ec, cover(arc, fw));
            }
        }
        float fa = aa / u.headC.w * 1.2;
        if (u.p2.x > .03 && !bird) {                                                  // open mouth
            float k = u.p2.x; float2 g = float2(l, uu + .42);
            float mth = max(length(g / float2(.20, .30 * k)) - 1, (g.y - .12 * k) / .2) * .2;
            col = lerp(col, float3(.66, .13, .18), cover(mth, fa));
            col = lerp(col, float3(.95, .50, .52), cover(max(mth, (length((g + float2(0, .22 * k)) / float2(.13, .12)) - 1) * .12), fa));
            float tooth = max(abs(abs(l) - .09) - .035 * clamp((g.y + .02) / (.12 * k) , 0.0, 1.0), -g.y - .02);
            col = lerp(col, ((float3)(1)), cover(max(tooth, mth), fa) * step(.4, k));
        }
        if (u.p2.y >= 0) {                                                      // loading spinner on the forehead
            float2 g = float2(l, uu - .52); float r = length(g), a = atan2(g.x, g.y) / 6.28318;
            float cell = floor(a * 8 + .5), ca = cell / 8 * 6.28318; float2 c = float2(sin(ca), cos(ca)) * .155;
            float on = frac(cell / 8 - u.p2.y);
            float3 sc = dot(u.fur.rgb, ((float3)(.33))) > .5 ? ((float3)(.1)) : ((float3)(1));
            col = lerp(col, sc, cover(length(g - c) - .036, fa) * lerp(.15, 1.0, on * on) * step(r, .3));
        }
    }
    if ((u.p2.z > 0 || u.p3.z == 1 || u.p3.z == 4) && isHead && !own && vF.z > -.25) { // nose, sits on the muzzle tip
        float reach = u.p3.z == 1 ? 1.34 : (u.p3.z == 4 ? 1.36 : (u.p3.z == 3 ? 1.12 : .97));
        float2 c = u.headC.xy + (vF.xy * reach - vU.xy * (reach > 1.05 ? .24 : .26)) * u.headC.w;
        float2 g = (p - c) / u.headC.w; float3 nc = reach > 1.05 ? float3(.1, .07, .07) : float3(.93, .50, .55);
        float w2 = (reach > 1.05 ? .15 : .085) * max(.55, abs(vF.z)), h2 = reach > 1.05 ? .11 : .06;
        col = lerp(col, nc, cover((length(g / float2(w2, h2)) - 1) * h2, aa / u.headC.w));
    }

    c = c * (1 - inside) + float4(col, 1) * inside;
    return c;
}
// Coat markings have hard edges, so pixels where the colour changes are drawn from four samples.
float4 fs(float4 pos : SV_Position) : SV_Target {
    float2 at = pos.xy; float4 grid = asfloat(cl[0]); int side = cl[1].x;
    int2 sq = int2(floor((float2(at.x, u.view.y - at.y) / u.view.x - grid.xy) * grid.zw)); int4 cell = int4(0, 0, 0, 0);
    if (sq.x >= 0 && sq.y >= 0 && sq.x < side && sq.y < side) cell = cl[2 + sq.y * side + sq.x];
    float shadow = -1; float4 c = float4(0, 0, 0, 0); [branch] if (cell.y + cell.w > 0) c = paint(at, find(at, cell), cell, shadow);
    float3 e = fwidth(c.rgb);
    if (max(e.x, max(e.y, e.z)) < .06 || cell.y == 0) return c;
    float4 sum = 0; Hit o[4]; find4(at, cell, o);
    [loop] for (int i = 0; i < 4; i++) sum += paint(at + corner[i], o[i], cell, shadow);      // a loop, because written out four times it takes the compiler four times as long
    return sum * .25;
}
