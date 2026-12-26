# Name
name: Bouncing Ball
class: BouncingBall
category: Volume
description: Glowing balls that bounce off your floor, walls and lights - rings of light run out where they hit, sparks fly, or paint splashes over your walls
resolution: 48
speed: 40
particles: 6144
instances: 7
global: speed brightness frequency detail size fps color surface bands count
pattern_label: Mode:
pattern_key: ball_mode
pattern: Bouncy balls | Balls that drop, bounce up to your walls and lights and drop again.
pattern: Energy balls | Fast balls with long tails that shoot straight from wall to wall.
pattern: Paint balls | Each hit leaves a splash of colour that runs down your wall and fades.
slider: ball_size 0 140 72 unit pct | Ball size: | How big the balls are (0 = off)
slider: softness 0 160 60 unit pct | Softness: | How soft the edges of balls and rings are (0 = sharpest)
slider: trail 0 100 50 unit pct | Trail: | How long the tail behind a ball is (0 = off)
slider: squash 0 100 55 unit pct | Squash: | How flat a ball gets when it hits something (0 = stays round)
slider: gravity 0 100 60 unit pct @ball_mode:0,2 | Gravity: | How high they arc (0 = straight lines)
slider: impact 0 100 60 unit pct | Impact: | How strong the rings of light or splashes of paint are where they hit
slider: sparks 0 100 50 unit pct | Sparks: | How many sparks fly off when they hit
slider: aim 0 100 50 unit pct | Near your lights: | How often they bounce off your lights (0 = anywhere in the room)
slider: room_light 0 100 50 unit pct | Room light: | How strongly they light your walls and things
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: freq_n
param: gcount 2 32
param: unit ball_size
param: unit softness
param: unit trail
param: unit squash
param: unit gravity
param: unit impact
param: unit sparks
param: unit aim
param: unit room_light
colors: FFA52E FF4D2E FF2E88 7A5CFF 2EC4FF
finish: light

# Effect
/* Places are 0..1 of the box, everything else is measured in true proportions (p01 * u_shape.xyz).
   particleMain: 0..31 the balls, 32..159 where they hit last (four each), then their tails and sparks. */
const int kBalls = 32;
const int kHits = 4;
const int kDrawn = 160;
const float kTail = 48.0;

int bbMode() { return int(clamp(u_params[1], 0.0, 2.0) + 0.5); }
float bbTime() { return u_params[0] * mix(1.3, 2.6, clamp(u_params[4], 0.0, 1.0)); }
int bbCount() { return int(clamp(u_params[5], 2.0, 32.0) + 0.5); }
float bbRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }
float bbRadius()
{
    float whole = max(u_shape.x, max(u_shape.y, u_shape.z));
    return whole * (0.012 + 0.048 * clamp(u_params[6], 0.0, 1.4)) * sqrt(clamp(u_params[2], 0.35, 2.5));
}
float bbHue(float i, float t) { return i * 0.381966 + 0.035 * t; }
/* How many hits since the start, and how far to the next one. */
float bbClock(float i, float t)
{
    float hop = (bbMode() == 1 ? 1.25 : 2.0) * mix(0.8, 1.25, bbRand(i, 0.0, 1.0));
    return t / hop + 5.0 + bbRand(i, 0.0, 2.0);
}

/* What ball i hits at its hit k: a light, or a spot on the floor, a wall or the ceiling. */
vec3 bbHit(float i, float k)
{
    bool down = bbMode() == 0 && mod(k + i, 2.0) < 0.5;
    float r = bbRand(i, k, 3.0);
    if(!down && u_light_count > 0 && r < 0.9 * clamp(u_params[13], 0.0, 1.0)) return vfxLightPlace(bbRand(i, k, 4.0));
    vec2 spot = 0.08 + 0.84 * vec2(bbRand(i, k, 5.0), bbRand(i, k, 6.0));
    if(down) return vec3(spot.x, 0.0, spot.y);
    float side = step(0.5, bbRand(i, k, 7.0));
    /* Never the same pair of walls twice running. */
    float axis = mod(k + i, bbMode() == 0 ? 4.0 : 3.0);
    if(axis < 0.5) return vec3(spot.x, side, spot.y);
    if(axis < 1.5) return vec3(side, spot);
    return vec3(spot, side);
}
/* Which way it goes off again: away from the nearest wall. */
vec3 bbAway(vec3 hit)
{
    vec3 off = hit - 0.5;
    vec3 far_ = abs(off);
    if(far_.x > max(far_.y, far_.z)) return vec3(-sign(off.x), 0.0, 0.0);
    return far_.y > far_.z ? vec3(0.0, -sign(off.y), 0.0) : vec3(0.0, 0.0, -sign(off.z));
}

vec3 bbPlace(float i, float clock, float radius)
{
    float k = floor(clock);
    float u = clock - k;
    vec3 from = bbHit(i, k);
    vec3 to = bbHit(i, k + 1.0);
    vec3 lo = vec3(radius);
    vec3 hi = max(u_shape.xyz - radius, lo + 1e-3);
    vec3 a = clamp(from * u_shape.xyz + bbAway(from) * radius, lo, hi);
    vec3 b = clamp(to * u_shape.xyz + bbAway(to) * radius, lo, hi);
    vec3 at = mix(a, b, u);
    if(bbMode() != 1)
    {
        float arc = min(0.55 * u_shape.y, max(hi.y - 0.5 * (a.y + b.y), 0.0)) * clamp(u_params[10], 0.0, 1.0);
        at.y = min(at.y + arc * 4.0 * u * (1.0 - u), hi.y);
    }
    return at;
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int count = bbCount();
    float t = bbTime();
    float radius = bbRadius();
    if(u_params[6] < 0.01) return;

    if(i < kBalls)
    {
        if(i >= count) return;
        float n = float(i);
        float clock = bbClock(n, t);
        float u = fract(clock);
        float flat_ = max(exp(-u * 16.0), exp(-(1.0 - u) * 24.0));
        a = vec4(bbPlace(n, clock, radius), 1.0);
        c = vec4(bbAway(bbHit(n, floor(clock + 0.5))) * 0.55 * clamp(u_params[9], 0.0, 1.0) * flat_, 0.0);
        return;
    }
    if(i < kDrawn)
    {
        int ball = (i - kBalls) / kHits;
        if(ball >= count) return;
        float n = float(ball);
        float clock = bbClock(n, t);
        float k = floor(clock) - float((i - kBalls) % kHits);
        a = vec4(bbHit(n, k) * u_shape.xyz, 1.0);
        c = vec4(clock - k, bbRand(n, k, 8.0), 0.0, 0.0);
        return;
    }

    float n = float((i - kDrawn) % count);
    float m = float((i - kDrawn) / count);
    float clock = bbClock(n, t);
    float hue = bbHue(n, t);
    float trail = clamp(u_params[8], 0.0, 1.0);
    if(m < kTail)
    {
        /* The tail lies on the way the ball came, bounces and all. */
        if(trail < 0.01) return;
        float back = (m + 0.5) / kTail;
        float length_ = trail * (bbMode() == 1 ? 0.95 : 0.55);
        vec3 at = bbPlace(n, clock - back * length_, radius);
        vec3 next = bbPlace(n, clock - (back + 1.0 / kTail) * length_, radius);
        a = vec4(clamp(at / u_shape.xyz, 0.0, 1.0), radius * mix(0.75, 0.22, back));
        b = vec4(0.42 * pow(1.0 - back, 1.6), vfxLoop01(hue + 0.30 * back), 0.45 * (1.0 - back) * (1.0 - back), 0.0);
        c = vec4(clamp(next / u_shape.xyz, 0.0, 1.0), 1.0);
        return;
    }
    /* Sparks fly off where it hit, fall and go out. */
    float many = clamp(u_params[12], 0.0, 1.0);
    float s = m - kTail;
    if(s >= 150.0 * many) return;
    float k = floor(clock);
    float life = (clock - k) / mix(0.35, 0.95, bbRand(n, s, 21.0));
    if(life >= 1.0) return;
    vec3 hit = bbHit(n, k);
    vec3 away = bbAway(hit);
    vec3 way = vec3(bbRand(s, k, 22.0 + n), bbRand(s, k, 60.0 + n), bbRand(s, k, 100.0 + n)) * 2.0 - 1.0;
    way = normalize(way + 1e-3);
    way -= away * min(dot(way, away), 0.0) * 1.7;
    float reach = max(u_shape.x, max(u_shape.y, u_shape.z)) * mix(0.10, 0.36, bbRand(s, n, 23.0));
    float go = 1.0 - (1.0 - life) * (1.0 - life);
    vec3 at = hit * u_shape.xyz + way * reach * go;
    if(bbMode() != 1) at.y -= 0.22 * life * life;
    a = vec4(clamp(at / u_shape.xyz, 0.0, 1.0), 0.014);
    b = vec4(1.7 * smoothstep(0.0, 0.06, life) * (1.0 - life) * (1.0 - life), vfxLoop01(hue + 0.25 * bbRand(s, n, 24.0)), 0.6 * (1.0 - life), 0.0);
    c = vec4(clamp((at - way * 0.05 * (1.0 - life)) / u_shape.xyz, 0.0, 1.0), 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = bbMode();
    int count = bbCount();
    float t = bbTime();
    float radius = bbRadius();
    float fine = clamp(u_params[3], 0.0, 1.0);
    float soft01 = clamp(u_params[7], 0.0, 1.6) / 1.6;
    float impact = clamp(u_params[11], 0.0, 1.0);
    float lit = clamp(u_params[14], 0.0, 1.0);
    float whole = max(u_shape.x, max(u_shape.y, u_shape.z));
    vec3 q = p01 * u_shape.xyz;
    vec3 eye = 0.5 * u_shape.xyz;
    vec3 out_way = q - eye;
    float far_off = max(length(out_way), 1e-3);
    out_way /= far_off;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    vec3 off_middle = abs(p01 - 0.5);
    float edge = wall * smoothstep(0.36, 0.48, max(off_middle.x, max(off_middle.y, off_middle.z)));
    float soft = max(radius * mix(0.12, 0.9, soft01), 0.35 * min(u_light_gap, 0.12));

    vec3 sum = vec3(0.0);
    float white = 0.0;
    bool on = u_params[6] >= 0.01;
    KEEP_LOOP for(int i = 0; i < count && on; ++i)
    {
        vec3 at = particle(i, 0).xyz;
        vec3 press = particle(i, 2).xyz;
        float hue = bbHue(float(i), t);
        vec3 off = q - at;
        float flat_ = length(press);
        if(flat_ > 0.01)
        {
            vec3 n = press / flat_;
            float along = dot(off, n);
            off = (off - n * along) / (1.0 + 0.6 * flat_) + n * along / (1.0 - flat_);
        }
        float dist = length(off);
        float body = smoothstep(radius + soft, radius - 0.6 * soft, dist);
        /* Its light on the walls and things near it. */
        float gap = max(dist - radius, 0.0) / (1.5 * radius + 0.04);
        float near = 0.30 * lit * wall / (1.0 + gap * gap * 1.6) * smoothstep(6.0, 1.5, gap);
        /* From the middle of the room you see it in front of the lights behind it. */
        float ahead = dot(at - eye, out_way);
        float seen_d = length(at - eye - out_way * ahead);
        float in_front = smoothstep(0.5 * radius, 2.0 * radius, ahead) * smoothstep(far_off + radius, far_off, ahead);
        float seen = 0.75 * smoothstep(radius + soft, 0.4 * radius, seen_d) * in_front * edge * lit;
        float v = max(body, seen);
        vfxAddLight(sum, max(v, near), vfxLoop01(hue + 0.10 * min(dist / radius, 2.0)));
        white = max(white, 0.55 * v * v * smoothstep(radius, 0.0, min(dist, seen_d + 0.3 * radius)));
    }
    int hits = mode == 2 ? kHits : 2;
    KEEP_LOOP for(int i = 0; i < count * kHits && on && impact > 0.01 && wall > 0.02; ++i)
    {
        if(i % kHits >= hits) continue;
        vec3 from = q - particle(kBalls + i, 0).xyz;
        vec2 age = particle(kBalls + i, 2).xy;
        float hue = bbHue(float(i / kHits), t);
        if(mode == 2)
        {
            /* Paint: ragged, and it runs down. */
            float n = vfxNoise3(vec3(q.x + q.z, age.y * 40.0, q.x - q.z) * mix(6.0, 13.0, fine));
            if(from.y < 0.0) from.y /= 1.0 + 1.4 * age.x * n * n;
            float dist = length(from);
            float rag = vfxNoise3(from / max(dist, 1e-3) * mix(1.6, 3.6, fine) + age.y * 50.0);
            float big = whole * mix(0.07, 0.21, impact) * mix(0.7, 1.2, age.y) * (0.55 + 0.9 * rag) * smoothstep(-0.02, 0.12, age.x);
            float paint = smoothstep(big + 0.5 * soft, big - soft, dist) * smoothstep(3.9, 1.6, age.x);
            vfxAddLight(sum, 0.85 * paint * wall, vfxLoop01(hue + 0.12 * rag));
            white = max(white, 0.4 * paint * wall * smoothstep(0.35, 0.0, age.x));
        }
        else
        {
            /* A ring of light runs out over the walls. */
            float dist = length(from);
            float fade = smoothstep(1.25, 0.10, age.x);
            float ring = (dist - whole * 0.62 * age.x * (1.0 - 0.25 * age.x)) / (soft + whole * mix(0.045, 0.022, fine));
            float v = 1.25 * impact * exp(-ring * ring) * fade * fade * smoothstep(0.0, 0.05, age.x);
            vfxAddLight(sum, v * wall, vfxLoop01(hue + 0.35 * age.x));
        }
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    KEEP_LOOP for(int i = 1; i < 6 && edge * lit > 0.01; ++i)
    {
        float in_by = float(i) / 7.0;
        vec3 seen = particlesAt(mix(p01, vec3(0.5), in_by));
        seen.x *= edge * (0.75 - 0.5 * in_by) * lit;
        if(seen.x > dots.x) dots = seen;
    }
    float big = 1.25 * sum.x;
    float own = 2.0 * dots.x;
    float glow = 4.0 * far.x;
    glow = 0.36 * glow / (0.8 + glow) * lit * mix(0.03, 1.0, wall);
    float wash = 0.05 * lit * wall;
    float light = big + own + glow + wash;
    float drift = vfxNoise3(q * 1.5 + vec3(0.0, 9.0, 0.12 * t));
    float tone = (big * vfxLightHue(sum) + own * dots.y + glow * far.y + wash * drift) / max(light, 1e-4);
    tone = 0.5 + (tone - 0.5) * 1.3 + 0.35 * (drift - 0.5);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(max(white, dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.8), 1.0);
}
