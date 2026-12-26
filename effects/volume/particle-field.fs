# Name
name: Particle Field
class: ParticleField
category: Volume
description: Thousands of glowing particles that light up the room: a swarm that flies from light to light, a whirlwind with you inside, fireflies, snow, embers, glints, a galaxy, rain that splashes and fireworks
resolution: 48
speed: 40
particles: 6144
global: speed brightness frequency detail size fps color surface bands count
pattern_label: Mode:
pattern_key: pf_mode
pattern: Swarm | Flocks of light that fly round you, from one light to the next.
pattern: Whirlwind | Sparks race round the walls and up, with you inside.
pattern: Float / Fuzzy | Fireflies on a slow breeze.
pattern: Snow | Flakes that sway down from the ceiling.
pattern: Embers | They rush off the floor, curl and cool.
pattern: Sparkle | Glints that open and fade all over.
pattern: Attract | A galaxy that turns round its bright heart.
pattern: Rain | Drops that fall past you and splash on the floor.
pattern: Fireworks | Rockets climb, burst and light up the walls.
slider: pf_size 0 140 78 unit pct | Particle size: | How big each particle is (0 = off)
slider: pf_thickness 0 140 70 unit pct | Softness: | How soft and wide they glow (0 = sharpest)
slider: pf_motion 10 250 75 unit | Motion: | How fast they drift, fall and fly
slider: pf_noise 0 150 45 unit pct | Noise: | How much the air swirls them about (0 = straight paths)
slider: pf_fill 0 160 100 unit pct | Fill: | How far they spread (0 = close together)
slider: aim 0 100 50 unit pct | Near your lights: | How many of them keep to where your lights are (0 = all over the room)
slider: twinkle 0 100 35 unit pct | Twinkle: | How much they shimmer (0 = steady)
slider: glow 0 100 55 unit pct | Room light: | How strongly they light the walls and your things (0 = only the particles)
slider: stretch 0 100 50 unit pct | Trails: | How long a trail they draw (0 = none)
param: motion_clock
param: pattern
param: gcount 8 48
param: size_star
param: ndetail
param: freq_n
param: unit pf_size
param: unit pf_thickness
param: unit pf_motion
param: unit pf_noise
param: unit pf_fill
param: unit aim
param: unit twinkle
param: unit glow
param: unit stretch
colors: 1E3A8A 3F6BFF A05CFF FF7AD0 FFC24D
finish: light

# Effect
/* Each particle is born, lives and goes out on its own clock, so nothing has to be remembered. Places are worked
   out in 0..1 of the box, ways and sizes in true proportions (p01 * u_shape.xyz). */
const int kSwarm = 0, kWhirl = 1, kFloat = 2, kSnow = 3, kEmbers = 4, kSparkle = 5, kGalaxy = 6, kRain = 7, kFireworks = 8;
const int kAll = 6144;
const float kTau = 6.2831853;

float pfRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }
vec3 pfRand3(float i, float salt) { return vec3(pfRand(i, salt), pfRand(i, salt + 1.7), pfRand(i, salt + 3.1)); }
/* Even over a ball. */
vec3 pfBall(vec3 r)
{
    float y = 1.0 - 2.0 * r.x;
    float turn = kTau * r.y;
    float flat_r = sqrt(max(1.0 - y * y, 0.0));
    return vec3(cos(turn) * flat_r, y, sin(turn) * flat_r) * pow(r.z, 0.3333);
}
float pfTime() { return u_params[0] * 0.84 * pow(clamp(u_params[8], 0.05, 2.5), 0.6) * mix(2.4, 4.6, clamp(u_params[5], 0.0, 1.0)); }

/* Somewhere in the room, or close to one of the lights. */
vec3 pfPlace(float id, float salt)
{
    float fill = clamp(u_params[10], 0.0, 1.6);
    vec3 r = pfRand3(id, salt);
    if(u_light_count > 0 && pfRand(id, salt + 9.0) < u_params[11])
        return vfxLightPlace(pfRand(id, salt + 5.0)) + pfBall(r) * (0.03 + 0.09 * fill) / u_shape.xyz;
    return 0.5 + (r - 0.5) * mix(0.15, 1.0, min(fill, 1.0));
}

/* Where a flock is: it flies in a bow from one light to the next. */
vec3 pfFlock(float flock, float t)
{
    float clock = t * mix(0.42, 0.62, pfRand(flock, 1.0)) + pfRand(flock, 2.0) * 7.0;
    float leg = floor(clock);
    float s = clock - leg;
    vec3 from = pfRand3(flock * 31.0 + leg, 4.0);
    vec3 to = pfRand3(flock * 31.0 + leg + 1.0, 4.0);
    if(u_light_count > 0)
    {
        from = vfxLightPlace(from.x);
        to = vfxLightPlace(to.x);
    }
    float bow = sin(s * 3.14159);
    vec3 out_by = (pfRand3(flock * 17.0 + leg, 8.0) - 0.5) * 0.45 * bow * bow;
    return mix(from, to, s * s * (3.0 - 2.0 * s)) + out_by;
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = int(u_params[1] + 0.5);
    float many = clamp((u_params[2] - 8.0) / 40.0, 0.0, 1.0);
    float detail = clamp(u_params[4], 0.0, 1.0);
    float swirl = clamp(u_params[9], 0.0, 1.5);
    float fill = clamp(u_params[10], 0.0, 1.6);
    float trails = clamp(u_params[14], 0.0, 1.0);
    float soft = clamp(u_params[7], 0.0, 1.4);
    float n = float(i);
    float t = pfTime();
    vec3 shape = u_shape.xyz;

    /* How many this mode takes at most, how big they are and how bright. */
    float most = mode == kSwarm ? 5000.0 : mode == kWhirl ? 3600.0 : mode == kFloat ? 420.0 : mode == kSnow ? 1500.0
               : mode == kEmbers ? 1800.0 : mode == kSparkle ? 900.0 : mode == kGalaxy ? 5000.0 : mode == kRain ? 3000.0 : 6144.0;
    float use = most * mix(0.10, 1.0, many) * mix(0.75, 1.15, detail);
    if(mode != kFireworks && (n >= use || i >= kAll)) return;
    if(u_params[6] < 0.01) return;

    vec3 at = vec3(0.5);    /* 0..1 */
    vec3 way = vec3(0.0);   /* true proportions, for each unit of t */
    float radius = 0.016;
    float light = 1.0;
    float hue = pfRand(n, 20.0);
    float hot = 0.15;
    float tail = 0.10;
    vec3 air_at = vec3(0.0); /* where in the swirling air */
    float push = 0.0;         /* how far that air carries it */
    float drag = 0.0;         /* and how much it turns its way */

    if(mode == kSwarm)
    {
        const float kFlocks = 8.0;
        float flock = mod(n, kFlocks);
        vec3 seat = pfBall(pfRand3(n, 5.0));
        /* The ones behind follow a moment later: the flock stretches as it flies. */
        float late = t - 0.55 * pfRand(n, 9.0);
        float spread = mix(0.04, 0.17, min(fill, 1.0)) * (1.0 + 0.5 * max(fill - 1.0, 0.0));
        float turn = late * mix(1.2, 2.6, pfRand(n, 11.0));
        vec3 seat_now = vfxRotY(vfxRotX(seat, 0.7 * turn), turn) * spread;
        vec3 heart = pfFlock(flock, late);
        at = heart + seat_now / shape;
        air_at = heart * shape * 2.0 + seat * 0.8 + 0.2 * late;
        push = 0.07 * swirl;
        way = (heart - pfFlock(flock, late - 0.08)) * shape / 0.08 + cross(vec3(0.3, 1.0, 0.2), seat_now) * 1.6;
        hue = 0.12 + 0.76 * fract(flock * 0.381966 + 0.1) + 0.22 * (pfRand(n, 20.0) - 0.5);
        light = 0.55 * mix(0.5, 1.2, pfRand(n, 21.0));
        hot = 0.25 * smoothstep(0.8, 1.0, pfRand(n, 21.0));
        tail = 0.16;
    }
    else if(mode == kWhirl)
    {
        float life = mix(3.0, 6.0, pfRand(n, 1.0));
        float clock = t / life + pfRand(n, 2.0);
        float key = n + 613.0 * mod(floor(clock), 97.0);
        float u = fract(clock);
        /* Six arms of a screw that climbs; they are torn, not neat. */
        float arm = floor(pfRand(key, 3.0) * 4.0) / 4.0;
        float loose = pfRand(key, 4.0) * pfRand(key, 5.0);
        float turn = kTau * (arm + 0.16 * loose) + t * 1.25 + u * 2.4 + 0.5 * swirl * (vfxNoise3(vec3(n * 0.37, u * 3.0, 1.0)) - 0.5);
        vec2 round_you = vec2(cos(turn), sin(turn));
        /* Out to the walls, where the lights are. */
        vec2 square = round_you / max(abs(round_you.x), abs(round_you.y));
        float out_to = mix(0.16, 0.49, min(fill, 1.0)) * (1.0 - 0.45 * loose);
        at = vec3(0.5) + vec3(mix(round_you, square, 0.8) * out_to, 0.0).xzy;
        at.y = u * 1.06 - 0.03 + 0.05 * swirl * (vfxNoise3(vec3(turn * 1.3, n * 0.11, t * 0.4)) - 0.5);
        way = vec3(-round_you.y, 0.0, round_you.x) * out_to * 1.65 * shape + vec3(0.0, shape.y / life, 0.0);
        light = 0.75 * smoothstep(0.0, 0.10, u) * smoothstep(1.0, 0.85, u);
        hue = fract(arm * 2.0 + 0.13) * 0.55 + 0.45 * u;
        hot = 0.30 * (1.0 - loose);
        tail = 0.17;
    }
    else if(mode == kFloat)
    {
        float life = mix(5.0, 9.0, pfRand(n, 1.0));
        float clock = t / life + pfRand(n, 2.0);
        float key = n + 613.0 * mod(floor(clock), 97.0);
        float u = fract(clock);
        at = pfPlace(key, 3.0);
        way = vec3(0.0, 0.02, 0.0);
        air_at = at * shape * 2.2 + vec3(0.0, 0.14 * t, pfRand(n, 6.0));
        drag = 0.05 + 0.10 * swirl;
        push = drag * (u - 0.5) * life * 0.7;
        light = 1.5 * smoothstep(0.0, 0.2, u) * smoothstep(1.0, 0.75, u) * (0.45 + 0.55 * sin(t * mix(0.8, 1.5, pfRand(n, 21.0)) + n));
        radius = 0.034 * mix(0.7, 1.4, pfRand(n, 4.0));
        hot = 0.35;
        tail = 0.5;
    }
    else if(mode == kSnow)
    {
        float life = mix(5.0, 9.0, pfRand(n, 1.0));
        float clock = t / life + pfRand(n, 2.0);
        float key = n + 613.0 * mod(floor(clock), 97.0);
        float u = fract(clock);
        at = pfPlace(key, 3.0);
        at.y = 1.04 - 1.08 * u;
        vec2 sway = vec2(sin(t * 0.9 + n), cos(t * 0.7 + n * 1.7)) * 0.02;
        air_at = (at * shape + vec3(0.0, 0.2 * t, 0.0)) * 1.6;
        push = 0.09 * swirl;
        drag = 0.3 * push;
        at += vec3(sway.x, 0.0, sway.y) / shape;
        way = vec3(sway.y, -1.08 * shape.y / life, -sway.x);
        light = 0.95 * smoothstep(0.0, 0.06, u) * smoothstep(1.0, 0.93, u);
        radius = 0.022 * mix(0.7, 1.35, pfRand(n, 4.0));
        hot = 0.45;
        tail = 0.30;
    }
    else if(mode == kEmbers)
    {
        float life = mix(2.4, 5.0, pfRand(n, 1.0));
        float clock = t / life + pfRand(n, 2.0);
        float key = n + 613.0 * mod(floor(clock), 97.0);
        float u = fract(clock);
        at = pfPlace(key, 3.0);
        at.y = 0.0;
        /* They rush up, slow down and curl. */
        float high = mix(0.35, 1.05, pfRand(key, 8.0));
        const int kSteps = 6;
        float step_len = u / float(kSteps);
        KEEP_LOOP for(int s = 0; s < kSteps; ++s)
        {
            float age = (float(s) + 0.5) * step_len;
            float when = t - (u - age) * life;
            vec3 air = vfxCurl3(vec3(at.x * shape.x, at.y * shape.y - 0.3 * when, at.z * shape.z) * 2.4);
            way = vec3(0.0, high * shape.y * 2.0 * (1.0 - age) / life, 0.0) + air * (0.05 + 0.22 * swirl) * age;
            at += way * step_len * life / shape;
        }
        light = 1.5 * smoothstep(0.0, 0.06, u) * pow(1.0 - u, 1.1);
        radius = 0.017;
        hue = 0.95 - 0.95 * u + 0.25 * (pfRand(n, 20.0) - 0.5);
        hot = 0.55 * (1.0 - u) * (1.0 - u);
        tail = 0.16;
    }
    else if(mode == kSparkle)
    {
        float life = mix(1.8, 4.2, pfRand(n, 1.0));
        float clock = t / life + pfRand(n, 2.0);
        float key = n + 613.0 * mod(floor(clock), 97.0);
        float u = fract(clock);
        at = pfPlace(key, 3.0);
        air_at = at * shape * 2.0 + 0.1 * t;
        push = 0.03 * swirl * u;
        way = vec3(0.0, -0.10, 0.0);
        light = 1.9 * smoothstep(0.0, 0.28, u) * pow(1.0 - u, 1.8);
        radius = 0.026 * mix(0.6, 1.3, pfRand(key, 4.0));
        hot = 0.75 * light * 0.5;
        hue = pfRand(key, 20.0);
        tail = 0.35;
    }
    else if(mode == kGalaxy)
    {
        float ring = pow(pfRand(n, 1.0), 0.75);
        float arm = floor(pfRand(n, 2.0) * 2.0) * 0.5;
        float loose = (pfRand(n, 3.0) - 0.5) * (pfRand(n, 4.0) + 0.3);
        /* The arms wind up, the inside runs ahead. */
        float turn = kTau * arm + 3.6 * log2(0.25 + ring) + loose * (0.6 + swirl) + t * 1.0;
        float breathe = 1.0 + 0.06 * sin(t * 0.4 + ring * 4.0);
        float r = ring * breathe * mix(0.12, 0.72, min(fill, 1.0)) * (1.0 + 0.4 * max(fill - 1.0, 0.0));
        float lift = (pfRand(n, 5.0) - 0.5) * 0.12 * (1.2 - ring);
        /* It leans over slowly, so that it passes floor, walls and ceiling. */
        float lean = 0.95 + 0.55 * sin(t * 0.30);
        vec3 flat_at = vec3(cos(turn) * r, lift, sin(turn) * r);
        at = vec3(0.5) + vfxRotX(flat_at, lean) * 1.15;
        way = vfxRotX(vec3(-sin(turn), 0.0, cos(turn)), lean) * r * shape;
        light = 0.42 + 0.25 * exp(-ring * 6.0);
        hue = 1.0 - 1.15 * ring + 0.15 * loose;
        hot = 0.75 * exp(-ring * 5.0);
        tail = 0.25;
    }
    else if(mode == kRain)
    {
        /* Four to a drop: one falls, then all four spring up where it lands. */
        float drop = floor(n / 4.0);
        float part = mod(n, 4.0);
        float life = mix(1.3, 2.3, pfRand(drop, 1.0));
        float clock = t / life + pfRand(drop, 2.0);
        float key = drop + 613.0 * mod(floor(clock), 97.0);
        float u = fract(clock);
        vec3 from = pfPlace(key, 3.0);
        float slant = 0.16 * swirl * sin(t * 0.11);
        const float kLand = 0.66;
        if(u < kLand)
        {
            if(part > 0.5) return;
            float fall = u / kLand;
            at = vec3(from.x + slant * (fall - 1.0), 1.05 - 1.05 * fall, from.z);
            way = vec3(slant * shape.x, -1.05 * shape.y, 0.0) / (kLand * life);
            light = 1.7 * smoothstep(0.0, 0.08, fall);
            radius = 0.015;
            hue = 0.20 + 0.45 * pfRand(key, 20.0);
            tail = 0.20;
        }
        else
        {
            float s = (u - kLand) / (1.0 - kLand);
            float turn = kTau * (part / 4.0 + pfRand(key, 6.0));
            float hop = mix(0.5, 1.0, pfRand(key + part, 7.0));
            vec3 off = vec3(cos(turn) * 0.13 * s, 0.38 * hop * s * (1.0 - s), sin(turn) * 0.13 * s);
            at = vec3(from.x, 0.015, from.z) + off / shape;
            way = vec3(0.0);
            light = 1.5 * smoothstep(0.0, 0.12, s) * (1.0 - s);
            radius = mix(0.026, 0.018, s);
            hue = 0.65 + 0.35 * pfRand(key, 20.0);
            hot = 0.35 * (1.0 - s);
        }
    }
    else
    {
        const float kSparks = 256.0;
        float shell = floor(n / kSparks);
        float spark = mod(n, kSparks);
        float shells = floor(mix(5.0, 24.0, many) + 0.5);
        if(shell >= shells) return;
        float life = 4.4 + 1.4 * pfRand(shell, 1.0);
        float clock = t / life + shell * 0.381966 + 0.1 * pfRand(shell, 2.0);
        float key = shell * 57.0 + mod(floor(clock), 97.0);
        float u = fract(clock);
        vec3 open_at = vec3(0.5) + (pfRand3(key, 3.0) - 0.5) * vec3(0.85, 0.40, 0.85) * min(fill, 1.0);
        open_at.y += 0.14;
        if(u_light_count > 0 && pfRand(key, 8.0) < u_params[11]) open_at = mix(open_at, vfxLightPlace(pfRand(key, 9.0)), 0.75);
        const float kOpen = 0.24;
        float shell_hue = pfRand(key, 38.0);
        if(u < kOpen)
        {
            if(spark > 11.5) return;
            float climb = clamp(u / kOpen - spark * 0.012, 0.0, 1.0);
            at = vec3(open_at.x, open_at.y * (1.0 - (1.0 - climb) * (1.0 - climb)), open_at.z);
            way = vec3(0.0, open_at.y * shape.y * 2.0 * (1.0 - climb) / (kOpen * life), 0.0);
            light = 0.35 * smoothstep(0.0, 0.2, climb) * smoothstep(1.0, 0.85, climb);
            hue = 0.9;
            hot = 0.4;
        }
        else
        {
            if(spark >= kSparks * mix(0.55, 1.0, detail)) return;
            float s = (u - kOpen) / (1.0 - kOpen);
            vec3 way_out = normalize(pfBall(pfRand3(n + key * 3.0, 11.0)) + 1e-3) * mix(0.35, 1.0, sqrt(pfRand(n, 13.0)));
            float reach = mix(0.18, 0.46, min(fill, 1.0)) * mix(0.8, 1.2, pfRand(key, 14.0));
            float open = 1.0 - exp(-9.0 * s);
            vec3 off = way_out * reach * open - vec3(0.0, 0.22 * s * s, 0.0);
            air_at = off * 5.0 + key;
            push = 0.05 * swirl * s;
            at = open_at + off / shape;
            way = (way_out * reach * 9.0 * exp(-9.0 * s) - vec3(0.0, 0.44 * s, 0.0)) / ((1.0 - kOpen) * life);
            light = 0.75 * smoothstep(0.0, 0.12, s) * pow(1.0 - s, 1.5);
            radius = mix(0.022, 0.014, s);
            hue = clamp(shell_hue + 0.30 * (pfRand(n, 39.0) - 0.5) + 0.25 * s * (0.5 - shell_hue), 0.0, 1.0);
            hot = 0.40 * exp(-12.0 * s);
            tail = 0.30;
        }
    }

    if(push != 0.0)
    {
        vec3 air = vfxCurl3(air_at);
        at += air * push / shape;
        way += air * drag;
    }

    /* Never faster than about one swing a second. */
    light *= 1.0 - 0.75 * clamp(u_params[12], 0.0, 1.0) * smoothstep(0.25, 0.75, vfxNoise3(vec3(n * 1.37, u_params[0] * 2.4, 5.0)));
    radius *= mix(0.60, 2.20, clamp(u_params[6] / 1.4, 0.0, 1.0)) * mix(0.85, 1.5, soft / 1.4) * sqrt(clamp(u_params[3], 0.35, 2.5))
            * mix(1.25, 0.90, detail);
    light *= mix(1.35, 0.75, soft / 1.4);

    a = vec4(at, radius);
    b = vec4(light, clamp(hue, 0.0, 1.0), clamp(hot, 0.0, 1.0), 0.0);
    vec3 trail = way * tail * 2.0 * trails;
    float len = length(trail);
    trail *= min(1.0, 0.28 / max(len, 1e-4));
    c = vec4(at - trail / shape, trails > 0.01 ? 1.0 : 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 here = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float soft = clamp(u_params[7] / 1.4, 0.0, 1.0);
    /* Their light lands on walls, floor, ceiling and the things with lights; the air stays dark. */
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = exp(-min(to_wall.x, min(to_wall.y, to_wall.z)) * 9.0);
    wall = max(wall, vfxLightsNear(p01));
    /* Few particles light the room as much as many. */
    const float kRoom[9] = float[9](2.0, 1.2, 5.0, 1.8, 3.2, 5.0, 1.6, 2.2, 3.5);
    float gain = kRoom[clamp(int(u_params[1] + 0.5), 0, 8)];
    /* It stays well below the particles themselves. */
    float reach = 6.0 * gain * far.x;
    reach = 0.9 * reach / (0.8 + reach) * clamp(u_params[13], 0.0, 1.0) * mix(0.04, 1.0, wall);
    /* A light also shows what passes between it and the middle of the room. */
    vec3 pass = vec3(0.0);
    const int kLook = 7;
    KEEP_LOOP for(int k = 0; k < kLook; ++k)
    {
        float in_by = (float(k) + 1.0) / float(kLook);
        vec3 seen = particlesAt(mix(p01, vec3(0.5), 0.85 * in_by));
        pass += seen.x * vec3(1.0, seen.yz) * (1.0 - 0.75 * in_by);
    }
    vec3 off_middle = abs(p01 - 0.5);
    float edge = smoothstep(0.40, 0.49, max(off_middle.x, max(off_middle.y, off_middle.z)));
    pass *= wall * wall * edge * clamp(u_params[13], 0.0, 1.0) * 1.2;
    float sum = here.x + pass.x;
    here = vec3(sum, (here.x * here.yz + pass.yz) / max(sum, 1e-5));
    float own = 3.0 * pow(here.x, mix(1.25, 0.90, soft));
    float light = own + 0.55 * reach;
    float of_own = own / max(light, 1e-4);
    /* Where many mix, one part of the room leans to one end of the colours and another part to the other. */
    int mode = int(u_params[1] + 0.5);
    float lean = mode == kSwarm ? 0.6 : mode == kGalaxy ? 1.0 : 1.5;
    float tone = mix(far.y, here.y, of_own);
    tone = 0.5 + (tone - 0.5) * 1.7 + lean * (vfxNoise3(p01 * u_shape.xyz * 2.2 + vec3(0.0, 0.0, 0.12 * pfTime())) - 0.5);
    out_color = vec4(1.0 - exp(-light), clamp(tone, 0.0, 1.0), here.z * of_own * clamp(own, 0.0, 1.0), 1.0);
}
