# Name
name: Noise fire column
class: NoiseFireColumn
category: Volume
description: Fire in four ways: a roaring pillar, a tornado whose funnel opens out over your walls, jets of flame that shoot up under your lights, and a bonfire you can stand inside
resolution: 44
speed: 40
particles: 8192
global: speed brightness frequency detail size fps color surface bands thickness
pattern_label: Mode:
pattern_key: fire_mode
pattern: Column | One roaring pillar of fire from the floor to the ceiling.
pattern: Fire tornado | A funnel of fire that spins, sways and opens out over the walls.
pattern: Pillars of fire | Jets of flame that roar up one after the other, most of them under your lights.
pattern: Bonfire | Flames that rise and curl from the floor; slide it out to stand inside a ring of fire.
slider: fuel 0 100 62 unit pct | Fuel: | How strongly it burns and how high it reaches
slider: flicker 0 100 55 unit pct | Flicker: | How lively and torn the flames are
slider: column 0 100 28 unit pct @fire_mode:0,1,2 | Column: | How tight the column is (higher = thinner)
slider: spin 0 100 55 unit pct @fire_mode:0,1,2 | Spin: | How fast the flames wind round (0 = straight up)
slider: ring 0 100 0 unit pct @fire_mode:3 | Around you: | 0 = one fire in the middle, 100 = a ring of fire along the walls with you inside
slider: aim 0 100 40 unit pct | Near your lights: | How much the fire goes to your lights: it burns under them or walks from one to the next (0 = stays put)
slider: wind 0 100 25 unit pct @fire_mode:3 | Wind: | How much the air pushes and swirls the flames
slider: embers 0 100 45 unit pct | Embers: | How many sparks fly off
slider: room_light 0 100 60 unit pct | Room light: | How strongly the fire lights your walls and things (0 = only the fire itself)
param: room_xmin
param: room_ymin
param: room_zmin
param: room_xmax
param: room_ymax
param: room_zmax
param: size_star
param: unit fuel
param: unit flicker
param: unit column
param: unit spin
param: unit embers
param: unit room_light
param: motion_clock
param: ndetail
param: gthickness
param: freq_n
param: pattern
param: unit ring
param: unit aim
param: unit wind
colors: 6A0600 C81E00 FF4A00 FF8A18 FFC24A FFEBC0
finish: light

# Effect
/* Measured in true proportions (p01 * u_shape.xyz). The first kFlames particles are lumps of burning gas, the
   rest sparks. Each is born, lives and burns out on its own clock, so nothing has to be remembered. */
const int kFlames = 6400;
const float kTau = 6.2831853;

vec3 nfLow() { return vec3(u_params[0], u_params[1], u_params[2]) * u_shape.xyz; }
vec3 nfHigh() { return vec3(u_params[3], u_params[4], u_params[5]) * u_shape.xyz; }
float nfTime() { return u_params[13] * mix(1.9, 3.6, clamp(u_params[16], 0.0, 1.0)); }
int nfMode() { return int(u_params[17] + 0.5); }

/* The middle of the fire at this height (0 floor, 1 ceiling): it sways, and the top follows later. */
vec2 nfAxis(float up, float t, float how)
{
    float then = t * 0.45 - up * 1.1;
    return (vec2(vfxNoise3(vec3(then, 2.0, 7.0)), vfxNoise3(vec3(then, 11.0, 3.0))) - 0.5) * how * (0.25 + 0.75 * up);
}

/* The foot of the fire walks from under one light to the next, and the top follows later. */
vec2 nfWalk(vec2 middle, float up, float t)
{
    float pull = clamp(u_params[19], 0.0, 1.0);
    if(u_light_count <= 0 || pull <= 0.0) return middle;
    float s = (t - 0.8 * up) * 0.10 + 5.0;
    float j = floor(s);
    vec2 now = vfxLightPlace(vfxHash11(mod(j, 311.0) + 0.7)).xz;
    vec2 next = vfxLightPlace(vfxHash11(mod(j + 1.0, 311.0) + 0.7)).xz;
    return mix(middle, mix(now, next, smoothstep(0.35, 1.0, fract(s))) * u_shape.xz, pull * pull);
}

/* Where the fire burns: a heap in the middle, a band along the walls, or under a light. x, z, how strong, and
   whether it is drawn to the middle. */
vec4 bfBase(vec4 r, float pick)
{
    vec2 lo = nfLow().xz;
    vec2 hi = nfHigh().xz;
    vec2 middle = clamp(0.5 * u_shape.xz, lo, hi);
    float ring = clamp(u_params[18], 0.0, 1.0);
    float size = clamp(u_params[6], 0.35, 2.5);
    float turn = 6.2831853 * r.x;
    float off = sqrt(r.y);
    vec2 heap = vec2(cos(turn), sin(turn)) * off * size * min(vec2(0.34), 0.40 * (hi - lo));
    /* Round the room: a circle pushed out to a square. */
    vec2 way = vec2(cos(turn), sin(turn));
    vec2 square = way / max(abs(way.x), abs(way.y));
    vec2 edge = mix(way, square, 0.8) * 0.5 * (hi - lo) * (0.98 - 0.12 * r.z);
    vec2 round_you = 0.5 * (lo + hi) + edge * ring;
    vec2 at = mix(middle + heap, round_you, smoothstep(0.0, 0.25, ring));
    if(u_light_count > 0 && pick < clamp(u_params[19], 0.0, 1.0))
    {
        vec3 light = vfxLightPlace(pick / max(u_params[19], 1e-3)) * u_shape.xyz;
        return vec4(clamp(light.xz + vec2(cos(turn), sin(turn)) * off * 0.07 * size, lo, hi), 0.8, 0.0);
    }
    return vec4(at, mix(1.0 - 0.55 * off, 0.8, smoothstep(0.0, 0.25, ring)), 1.0 - smoothstep(0.0, 0.25, ring));
}

void nfBonfire(int i, inout vec4 a, inout vec4 b, inout vec4 c)
{
    float t = nfTime();
    bool flame = i < kFlames;
    float wind = clamp(u_params[20], 0.0, 1.0);
    float fuel = clamp(u_params[7], 0.0, 1.0);
    float high = fuel * sqrt(fuel);
    float flick = clamp(u_params[8], 0.0, 1.0);
    float thick = clamp(u_params[15], 0.3, 3.0);
    float size = clamp(u_params[6], 0.35, 2.5);
    vec3 lo = nfLow();
    vec3 hi = nfHigh();
    float tall = max(hi.y - lo.y, 1e-3);
    vec3 room = hi - lo;
    /* As many particles in a smaller box: each gives less. */
    float share = clamp(sqrt(room.x * room.y * room.z / 2.4), 0.30, 1.0);

    float id = float(i);
    float life = flame ? mix(0.9, 1.7, vfxHash21(vec2(id, 1.0))) : mix(3.0, 6.0, vfxHash21(vec2(id, 1.0)));
    float clock = t / life + vfxHash21(vec2(id, 2.0));
    float born = floor(clock);
    float u = fract(clock); /* 0 born, 1 burnt out */
    vec2 seed = vec2(id + 0.5, mod(born, 997.0));
    vec4 r = vec4(vfxHash21(seed + 3.1), vfxHash21(seed + 7.7), vfxHash21(seed + 13.3), vfxHash21(seed + 21.9));
    if(!flame && r.w > clamp(u_params[11], 0.0, 1.0)) return;

    vec4 base = bfBase(r, vfxHash21(seed + 31.7));
    /* The fire breathes: tongues shoot up in one place, then in another. */
    float breath = smoothstep(0.25, 0.75, vfxNoise3(vec3(base.xy * 5.0, (t - u * life) * 1.1)));
    float strong = base.z * mix(0.9, mix(0.25, 1.5, breath), min(1.8 * flick, 1.2));
    vec3 at = vec3(base.x, lo.y + 0.02, base.y);
    vec3 before = at;
    float rise = flame ? mix(0.35, 1.30, high) * tall * strong : tall * mix(0.25, 0.75, r.z);
    vec2 middle = clamp(0.5 * u_shape.xz, lo.xz, hi.xz);

    const int kSteps = 9;
    float step_len = u * life / float(kSteps);
    KEEP_LOOP for(int s = 0; s < kSteps; ++s)
    {
        float age = (float(s) + 0.5) * step_len;
        float when = t - u * life + age;
        /* Hot gas speeds up, then cools and slows down. */
        float climb = rise / life * mix(0.6, 1.4, smoothstep(0.0, 0.5, age / life));
        /* The swirls rise too, slower than the flames. */
        vec3 swirl = vfxCurl3(vec3(at.x, at.y - 0.55 * when, at.z) * 2.6 + 0.15 * when);
        vec3 way = vec3(0.0, climb, 0.0) + swirl * (flame ? 0.32 + 0.55 * wind : 0.22 + 0.5 * wind) * mix(0.4, 1.0, age / life);
        way.xz += wind * 0.30 * vec2(vfxNoise3(vec3(when * 0.35, 3.0, 1.0)) - 0.5, vfxNoise3(vec3(when * 0.35, 9.0, 5.0)) - 0.5);
        /* Air rushes in from the sides and draws one fire together to a point. */
        if(flame) way.xz += (middle - at.xz) * 0.8 * base.w;
        before = at;
        at += way * step_len;
    }

    vec3 way = (at - before) / max(step_len, 1e-4);
    if(flame)
    {
        float grow = smoothstep(0.0, 0.18, u);
        float burnt = smoothstep(1.0, 0.35, u);
        float radius = mix(0.050, 0.016, u) * mix(0.7, 1.3, r.z) * sqrt(size) * mix(0.75, 1.25, clamp(thick / 1.5, 0.0, 1.0));
        a = vec4(at / u_shape.xyz, radius);
        /* White and yellow inside and low, red at the tips. */
        float hot = clamp(1.05 * pow(1.0 - u, 0.8) * (0.6 + 0.35 * strong) - 0.12 * r.w, 0.0, 1.0);
        b = vec4(0.17 * mix(0.40, 1.35, fuel) * share * grow * burnt * mix(0.4, 1.0, strong), hot, pow(hot, 3.0) * 0.55, 0.0);
    }
    else
    {
        float glow = smoothstep(0.0, 0.05, u) * pow(1.0 - u, 1.4) * mix(0.55, 1.0, vfxNoise3(vec3(id, t * 1.6, 0.0)));
        a = vec4(at / u_shape.xyz, 0.017);
        b = vec4(9.0 * share * glow, mix(0.85, 0.45, u), 0.25 * (1.0 - u), 0.0);
        c = vec4((at - way * 0.05) / u_shape.xyz, 1.0);
    }
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = nfMode();
    if(u_params[7] < 0.01) return;
    if(mode == 3)
    {
        nfBonfire(i, a, b, c);
        return;
    }
    float t = nfTime();
    bool flame = i < kFlames;
    float fuel = clamp(u_params[7], 0.0, 1.0);
    float flick = clamp(u_params[8], 0.0, 1.0);
    float tight = clamp(u_params[9], 0.0, 1.0);
    float spin = clamp(u_params[10], 0.0, 1.0);
    float size = clamp(u_params[6], 0.35, 2.5);
    float thick = clamp(u_params[15], 0.3, 3.0);
    vec3 lo = nfLow();
    vec3 hi = nfHigh();
    vec3 room = max(hi - lo, vec3(1e-3));
    vec2 middle = clamp(0.5 * u_shape.xz, lo.xz, hi.xz);
    float share = clamp(sqrt(room.x * room.y * room.z / 2.4), 0.30, 1.0);

    float id = float(i);
    float life = flame ? mix(1.0, 1.9, vfxHash21(vec2(id, 1.0))) : mix(2.4, 5.0, vfxHash21(vec2(id, 1.0)));
    float clock = t / life + vfxHash21(vec2(id, 2.0));
    float u = fract(clock); /* 0 born, 1 burnt out */
    vec2 seed = vec2(id + 0.5, mod(floor(clock), 997.0));
    vec4 r = vec4(vfxHash21(seed + 3.1), vfxHash21(seed + 7.7), vfxHash21(seed + 13.3), vfxHash21(seed + 21.9));
    if(!flame && r.w > clamp(u_params[11], 0.0, 1.0)) return;

    /* Fire comes in gusts: the whole column swells and sinks a little. */
    float gust = mix(1.0, 0.55 + 0.9 * vfxNoise3(vec3((t - u * life) * 0.9, 4.0, 9.0)), flick);
    float strong = gust;
    float high = mix(0.45, 1.25, fuel) * mix(0.45, 1.0, r.z) * gust;
    vec2 at_xz = middle;
    float turn = kTau * r.x;
    float wide = 0.0;
    float up = 0.0;
    float wind_up = 0.0; /* how fast it runs round, for the tail */
    float narrow = mix(0.30, 0.07, tight) * size;

    if(mode == 1)
    {
        up = pow(u, 0.85) * mix(0.75, 1.12, fuel) * mix(0.75, 1.0, r.z);
        /* Thin above the floor, wide open under the ceiling. */
        float mouth = mix(0.52, 0.34, tight) * min(room.x, room.z) * mix(0.8, 1.15, clamp(size - 0.35, 0.0, 1.0));
        wide = mix(0.4 * narrow + 0.02, mouth, pow(clamp(up, 0.0, 1.0), 1.5)) * mix(0.72, 1.08, sqrt(r.y));
        /* Three strands that wind round; the narrow part spins fastest. */
        float strand = floor(r.x * 3.0) / 3.0 + 0.13 * (r.w - 0.5) * (0.6 + flick);
        wind_up = mix(0.0, 5.0, spin);
        turn = kTau * strand + t * mix(0.0, 2.4, spin) + mix(1.0, 7.0, spin) * (1.0 - 0.55 * up) * up;
        at_xz = nfWalk(middle, up, t) + nfAxis(up, t, 0.55 * min(room.x, room.z) * (0.3 + 0.7 * flick));
    }
    else if(mode == 2)
    {
        const float kJets = 7.0;
        float jet = mod(id, kJets);
        float then = t - u * life;
        float beat = then * mix(0.18, 0.28, vfxHash11(jet + 3.0)) + vfxHash11(jet + 0.4);
        float trip = floor(beat);
        float s = beat - trip;
        float pick = vfxHash11(jet * 13.0 + mod(trip, 997.0) * 3.7);
        /* It roars up, holds, and sinks again. */
        float roar = smoothstep(0.0, 0.22, s) * smoothstep(0.95, 0.55, s);
        strong = roar * mix(0.85, 1.15, gust);
        up = pow(u, 0.8) * high * 1.2 * roar;
        wide = narrow * 0.42 * sqrt(r.y) * mix(1.1, 0.5, u);
        turn += t * 2.0 * spin + 5.0 * spin * up;
        wind_up = 3.0 * spin;
        float away = 1.0 - clamp(u_params[19], 0.0, 1.0);
        if(u_light_count > 0 && vfxHash11(jet * 7.0 + mod(trip, 997.0) * 1.9 + 0.2) >= away * away * away) at_xz = vfxLightPlace(pick).xz * u_shape.xz;
        else
        {
            vec2 way = vec2(cos(kTau * pick), sin(kTau * pick));
            at_xz = 0.5 * (lo.xz + hi.xz) + way / max(abs(way.x), abs(way.y)) * 0.45 * room.xz;
        }
    }
    else
    {
        up = pow(u, 0.80) * high * 1.45;
        wide = narrow * sqrt(r.y) * mix(0.95, 0.50, clamp(up, 0.0, 1.0)) * (0.8 + 0.5 * vfxNoise3(vec3(up * 3.0 - t * 1.3, 5.0, 2.0)));
        turn += t * 1.5 * spin + 4.5 * spin * up;
        wind_up = 2.2 * spin;
        at_xz = nfWalk(middle, up, t) + nfAxis(up, t, 0.30 * min(room.x, room.z) * flick);
    }

    vec2 round_it = vec2(cos(turn), sin(turn));
    vec3 at = vec3(at_xz + round_it * wide, lo.y + 0.01 + up * room.y).xzy;
    float climb = room.y / life;
    if(!flame)
    {
        /* Sparks are thrown out of the fire and fly on alone. */
        at.xz += round_it * u * (0.10 + 0.30 * r.y) * min(room.x, room.z);
        at.y = lo.y + (0.05 + mix(0.5, 1.1, r.z) * u) * room.y;
    }
    float loose = (flame ? 0.05 + 0.13 * flick : 0.16) * u;
    at += vfxCurl3(vec3(at.x, at.y - 0.6 * t, at.z) * 2.8) * loose;
    vec3 way = vec3(-round_it.y * wind_up * wide, climb, round_it.x * wind_up * wide);

    if(flame)
    {
        float radius = mix(0.050, 0.026, u) * mix(0.7, 1.3, r.z) * sqrt(size) * mix(0.75, 1.25, clamp(thick / 1.5, 0.0, 1.0));
        float fades = mode == 1 ? smoothstep(1.0, 0.70, u) : smoothstep(1.0, mode == 0 ? 0.55 : 0.40, u);
        float hot = clamp(1.10 * pow(1.0 - u, 0.7) * (0.65 + 0.35 * strong) - 0.12 * r.w, 0.0, 1.0);
        if(mode == 1) hot = clamp(1.05 - 0.62 * up - 0.20 * r.w, 0.0, 1.0);
        a = vec4(at / u_shape.xyz, radius);
        b = vec4((mode == 1 ? 0.21 * mix(0.7, 2.6, up) : mode == 2 ? 0.25 : 0.18) * share * mix(0.35, 1.25, fuel) * smoothstep(0.0, 0.12, u) * fades * strong,
                 hot, 0.50 * hot * hot * hot, 0.0);
        c = vec4((at - way * 0.06) / u_shape.xyz, 1.0);
    }
    else
    {
        float glow = strong * smoothstep(0.0, 0.05, u) * pow(1.0 - u, 1.3) * mix(0.5, 1.0, vfxNoise3(vec3(id, t * 1.2, 0.0)));
        a = vec4(at / u_shape.xyz, 0.018);
        b = vec4(5.0 * share * glow, mix(0.95, 0.45, u), 0.30 * (1.0 - u), 0.0);
        c = vec4((at - way * 0.06) / u_shape.xyz, 1.0);
    }
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    vec3 lo = nfLow();
    vec3 hi = nfHigh();
    float t = nfTime();
    float flick = clamp(u_params[8], 0.0, 1.0);
    float lit = clamp(u_params[12], 0.0, 1.0);
    bool bonfire = nfMode() == 3;

    /* Finer curls than the particles carry, rising with the gas. */
    vec3 lick = vec3(q.x, q.y - 0.9 * t, q.z) * mix(3.6, 9.0, clamp(u_params[14], 0.0, 1.0));
    vec3 bend = vec3(vfxNoise3(lick), vfxNoise3(lick + 19.7), vfxNoise3(lick + 41.3)) - 0.5;
    vec3 seen = particlesAt(p01 + bend * (0.04 + 0.08 * flick) / u_shape.xyz);
    float torn = smoothstep(0.15, 0.75, vfxNoise3(lick * vec3(1.0, 0.5, 1.0) + 7.0));
    float tear = mix(1.0, mix(0.20, 1.6, torn), 0.35 + 0.65 * flick);

    /* Light lands on walls, floor, ceiling and the things with lights; the air between them stays dark. */
    vec3 in_room = clamp((q - lo) / max(hi - lo, vec3(1e-3)), 0.0, 1.0);
    vec3 to_wall = min(in_room, 1.0 - in_room) * (hi - lo);
    float wall = exp(-min(to_wall.x, min(to_wall.y, to_wall.z)) * 9.0);
    wall = max(wall, vfxLightsNear(p01));

    /* A light at the edge also shows the fire between it and the middle of the room, at its own height. */
    vec3 pass = vec3(0.0);
    vec3 heart = vec3(0.5, mix(p01.y, 0.5, 0.25), 0.5);
    const int kLook = 7;
    KEEP_LOOP for(int k = 0; k < kLook; ++k)
    {
        float in_by = (float(k) + 1.0) / float(kLook);
        vec3 there = particlesAt(mix(p01, heart, in_by) + bend * 0.06);
        pass += there.x * vec3(1.0, there.yz) * (1.0 - 0.5 * in_by);
    }
    vec3 off_middle = abs(p01 - 0.5);
    float edge = smoothstep(0.38, 0.49, max(off_middle.x, off_middle.z));
    pass *= wall * wall * edge * lit * (bonfire ? 0.15 : 0.35);

    float sum = seen.x + pass.x;
    vec2 of_it = (seen.x * seen.yz + pass.yz) / max(sum, 1e-5);
    float fire = 1.7 * sum * sum / (sum + 0.30) * tear;

    vec3 far = particlesLight(p01);
    float dance = mix(1.0, mix(0.45, 1.35, vfxNoise3(vec3(q.x, q.y - 0.6 * t, q.z) * 1.6 + vec3(0.0, 0.0, 0.7 * t))), 0.3 + 0.7 * flick);
    float reach = 5.0 * far.x;
    reach = (bonfire ? 1.25 : nfMode() == 2 ? 1.1 : mix(0.75, 1.5, u_params[19] * u_params[19])) * reach / (0.8 + reach) * lit * dance * mix(0.03, 1.0, wall);

    if(bonfire)
    {
        /* Smoke under the ceiling shows the light from below. */
        reach *= 0.9 + 1.1 * smoothstep(0.55, 1.0, in_room.y) * vfxFbm3(vec3(q.x, q.y - 0.12 * t, q.z) * 2.2, 3.0);
    }

    float light = fire + reach;
    float of_fire = clamp(fire / max(light, 1e-4), 0.0, 1.0);
    float tone = mix(0.02 + 0.66 * (1.0 - exp(-2.0 * reach)), clamp(1.65 * of_it.x - 0.10, 0.0, 1.0), of_fire);
    out_color = vec4(pow(1.0 - exp(-light), 0.9), tone, of_it.y * of_fire * clamp(fire, 0.0, 1.0), 1.0);
}
