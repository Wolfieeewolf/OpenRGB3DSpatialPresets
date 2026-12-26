# Name
name: Breathing Sphere
class: BreathingSphere
category: Volume
description: Light that breathes - an orb that draws motes of light in and breathes a wave out over your walls, the whole room breathing with you in it, or small orbs at your lights
resolution: 48
speed: 40
particles: 4096
instances: 12
global: speed brightness frequency detail size fps color surface bands count@breath_mode:2
pattern_label: Mode:
pattern_key: breath_mode
pattern: Living orb | An orb in the room breathes in light and breathes a slow wave out over your walls.
pattern: Around you | The whole room fills with light and empties again, with you inside.
pattern: Breathing lights | Small orbs at your lights, each breathing in its own time.
combo: breathing_shape 0 | Shape:
option: Sphere | Round ball.
option: Square | A cube.
option: Rectangle | A box as wide and deep as your room.
option: Triangle | Three flat sides.
option: Pentagon | Five flat sides.
combo: breathing_edge 0 | Edge:
option: Soft | Glows softly into the air.
option: Crisp | A clear outline.
slider: breath_pulse_pct 0 100 60 unit pct | Breath pulse: | How deep each breath is (0 = it holds its breath)
slider: center_hole_pct 0 100 30 unit pct | Center hole: | How empty the inside is (0 = filled with light)
slider: swirl 0 100 50 unit pct | Swirl: | How strongly light swirls over it and over your walls (0 = calm and even)
slider: motes 0 100 50 unit pct | Motes: | How many motes of light drift in and out with the breath
slider: aim 0 100 50 unit pct | Near your lights: | How much it goes to your lights (0 = stays in the middle, or anywhere in the room)
slider: room_light 0 100 55 unit pct | Room light: | How strongly it lights your walls and things
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: freq_n
param: gcount 2 24
param: combo breathing_shape
param: combo breathing_edge
param: unit breath_pulse_pct
param: unit center_hole_pct
param: unit swirl
param: unit motes
param: unit aim
param: unit room_light
colors: 1238A8 12A8E8 38E0B8 8F6BFF FF7FC0
finish: light

# Effect
/* Places are 0..1 of the box, everything else is measured in true proportions (p01 * u_shape.xyz).
   particleMain: the first 24 are the orbs (a = middle, c = breath, radius, seed), the others the motes. */
const int kOrbs = 24;

int bsMode() { return int(clamp(u_params[1], 0.0, 2.0) + 0.5); }
float bsTime() { return u_params[0] * mix(1.3, 2.6, clamp(u_params[4], 0.0, 1.0)); }
int bsCount() { return bsMode() == 2 ? int(clamp(u_params[5], 2.0, 24.0) + 0.5) : 1; }
float bsWhole() { return max(u_shape.x, max(u_shape.y, u_shape.z)); }
float bsRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }

/* One breath: in, held for a moment, slowly out, a rest. */
float bsBreath(float clock)
{
    float u = fract(clock);
    return smoothstep(0.0, 0.40, u) * smoothstep(0.96, 0.46, u);
}
float bsClock(float i, float t) { return t / (bsMode() == 2 ? mix(3.8, 6.4, bsRand(i, 1.0)) : 4.8) + 5.0 + bsRand(i, 2.0) * (bsMode() == 2 ? 1.0 : 0.0); }

vec3 bsWalk(float t, float pull)
{
    if(u_light_count <= 0 || pull <= 0.0) return vec3(0.5);
    float s = t * 0.07 + 5.0;
    float j = floor(s);
    vec3 now = vfxLightPlace(vfxHash11(mod(j, 311.0) + 0.7));
    vec3 next = vfxLightPlace(vfxHash11(mod(j + 1.0, 311.0) + 0.7));
    return mix(vec3(0.5), mix(now, next, smoothstep(0.30, 1.0, s - j)), pull);
}

float bsSides(vec2 p, float n)
{
    float an = 6.2831853 / n;
    float a = atan(p.y, p.x);
    return cos(floor(0.5 + a / an) * an - a) * length(p) / cos(3.14159265 / n);
}
/* How far out a place is, in the shape's own way: the outline is where this equals the radius. */
float bsFar(vec3 l, int shape)
{
    if(shape == 1) return 1.20 * max(max(abs(l.x), abs(l.y)), abs(l.z));
    if(shape == 2)
    {
        vec3 form = clamp(u_shape.xyz / bsWhole(), 0.35, 1.0);
        return 1.10 * max(max(abs(l.x) / form.x, abs(l.y) / form.y), abs(l.z) / form.z);
    }
    if(shape == 3 || shape == 4) return max((shape == 3 ? 0.72 : 1.0) * bsSides(l.xz, shape == 3 ? 3.0 : 5.0), abs(l.y));
    return length(l);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = bsMode();
    int count = bsCount();
    float t = bsTime();
    float deep = clamp(u_params[8], 0.0, 1.0);
    float aim = clamp(u_params[12], 0.0, 1.0);
    float size = sqrt(clamp(u_params[2], 0.35, 2.5));
    int orb = i < kOrbs ? i : (i - kOrbs) % count;
    if(orb >= count) return;

    float n = float(orb);
    float clock = bsClock(n, t);
    float breath = mix(0.65, bsBreath(clock), deep);
    float key = n + 61.0 * mod(floor(clock), 97.0);
    vec3 middle = bsWalk(t, 0.55 * aim);
    float radius = bsWhole() * 0.21 * size * mix(0.55, 1.10, breath);
    if(mode == 1)
    {
        middle = vec3(0.5);
        radius = 0.62 * length(u_shape.xyz) * size * mix(0.10, 1.0, breath);
    }
    if(mode == 2)
    {
        /* A new place for every breath: it moves while it is dark. */
        if(deep < 0.02) key = n;
        middle = 0.10 + 0.80 * vec3(bsRand(key, 3.0), bsRand(key, 4.0), bsRand(key, 5.0));
        if(u_light_count > 0 && bsRand(key, 6.0) < aim * 1.3) middle = vfxLightPlace(bsRand(key, 7.0));
        radius = bsWhole() * 0.125 * size * mix(0.7, 1.2, bsRand(key, 8.0)) * mix(0.35, 1.0, breath);
    }
    if(i < kOrbs)
    {
        a = vec4(middle * u_shape.xyz, 0.0);
        c = vec4(breath, radius, bsRand(key, 9.0), 0.0);
        d = vec4(fract(clock), 0.0, 0.0, 0.0);
        return;
    }

    /* Motes: the breath draws them in and lets them go again. */
    float m = float(i);
    if(bsRand(m, 20.0) > clamp(u_params[11], 0.0, 1.0)) return;
    float up = 1.0 - 2.0 * bsRand(m, 21.0);
    float turn = 6.2831853 * bsRand(m, 22.0) + (0.10 + 0.22 * bsRand(m, 23.0)) * t + 1.6 * breath;
    vec3 way = vec3(cos(turn) * sqrt(max(1.0 - up * up, 0.0)), up, sin(turn) * sqrt(max(1.0 - up * up, 0.0)));
    float late = mix(0.65, bsBreath(clock - 0.10 * bsRand(m, 24.0)), deep);
    float reach = bsWhole() * (mode == 2 ? 0.20 : 0.62) * mix(0.25, 1.0, bsRand(m, 25.0));
    vec3 at = middle * u_shape.xyz;
    if(mode == 1) at += way * u_shape.xyz * 0.5 * mix(0.35, 1.0, bsRand(m, 25.0)) * mix(0.45, 1.10, breath);
    else at += way * (0.95 * radius + reach * (1.0 - 0.90 * late));
    at += 0.05 * vfxCurl3(at * 2.2 + vec3(0.0, 0.15 * t, 0.0));
    float twinkle = 0.55 + 0.45 * sin(t * mix(0.8, 1.8, bsRand(m, 26.0)) + m);
    a = vec4(at / u_shape.xyz, 0.013 * size);
    b = vec4(1.1 * twinkle * mix(0.35, 1.0, late), vfxLoop01(0.25 + 0.5 * bsRand(m, 27.0) + 0.06 * t + 0.3 * n), 0.45, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = bsMode();
    int count = bsCount();
    float t = bsTime();
    float fine = clamp(u_params[3], 0.0, 1.0);
    int shape = int(clamp(u_params[6], 0.0, 4.0) + 0.5);
    bool crisp = u_params[7] > 0.5;
    float hole = clamp(u_params[9], 0.0, 1.0);
    float swirl = clamp(u_params[10], 0.0, 1.0);
    float lit = clamp(u_params[13], 0.0, 1.0);
    vec3 q = p01 * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float least = 0.45 * min(u_light_gap, 0.12);

    vec3 sum = vec3(0.0);
    float white = 0.0;
    KEEP_LOOP for(int i = 0; i < count; ++i)
    {
        vec3 l = q - particle(i, 0).xyz;
        vec3 now = particle(i, 2).xyz;
        float u = particle(i, 3).x;
        float breath = now.x;
        float radius = max(now.y, 0.01);
        float dist = length(l);
        float far_ = bsFar(l, shape);
        if(mode == 2 && far_ > radius * 5.0) continue;
        vec3 way = l / max(dist, 1e-3);

        /* Currents that swirl over the skin; the walls catch the same pattern, as from a lamp. */
        vec3 on = vfxRotY(way, 0.22 * t + 0.8 * way.y) * mix(1.3, 2.8, fine);
        on += 1.5 * (vec3(vfxNoise3(on + vec3(0.0, 0.0, 0.25 * t)), vfxNoise3(on + 9.0), vfxNoise3(on + vec3(21.0, 0.2 * t, 0.0))) - 0.5);
        float flow = smoothstep(0.22, 0.78, vfxNoise3(on * 1.6 + vec3(now.z * 30.0, -0.40 * t, 0.0)));
        float vein = 1.0 - abs(2.0 * vfxNoise3(on * 1.9 + vec3(4.0, now.z * 20.0, 0.24 * t)) - 1.0);
        float current = mix(0.60, 0.06 + 0.70 * flow * flow + 0.95 * pow(vein, 5.0), min(1.6 * swirl, 1.0));

        float soft = max(radius * (crisp ? 0.07 : 0.24), least);
        float skin = far_ - radius;
        float edge = exp(-pow(skin / (skin > 0.0 ? soft * 1.3 : soft), 2.0));
        float inside = smoothstep(0.5 * soft, -soft, skin);
        float filled = inside * mix(1.0, smoothstep(0.35, 1.0, far_ / radius), smoothstep(0.0, 0.5, hole)) * (1.0 - 0.75 * hole);
        float v;
        float tone;
        if(mode == 1)
        {
            /* You are in it: light runs out to the walls and back. */
            float there = mix(0.10, 1.0, wall);
            v = (0.70 * edge * (0.25 + 0.9 * current) + 0.80 * filled * current * (0.30 + 0.70 * breath)) * there;
            tone = 0.35 * far_ / (0.55 * length(u_shape.xyz)) + 0.75 * flow + 0.45 * vfxNoise3(way * 1.3 + vec3(0.12 * t, 3.0, 0.0)) + 0.30 * breath + 0.05 * t;
        }
        else
        {
            float alive = mode == 2 ? smoothstep(0.02, 0.35, breath) : mix(0.45, 1.0, breath);
            v = (0.80 * edge * (0.40 + 0.9 * current) + 0.90 * filled * current) * alive;
            white = max(white, 0.55 * edge * pow(vein, 6.0) * swirl * alive);
            /* What it gives to the walls round it. */
            float gap = max(far_ - radius, 0.0) / (mode == 2 ? 0.9 * radius + 0.03 : 0.40 * bsWhole());
            float near = lit * wall * (mode == 2 ? 0.60 : 1.15) * alive * alive * current / (1.0 + gap * gap * 1.5);
            /* Breathing out sends a wide, slow wave over the walls. */
            float out_ = (u - 0.48) / 0.50;
            if(out_ > 0.0 && mode == 0)
            {
                float ring = (far_ - radius - 0.85 * bsWhole() * out_) / (0.13 * bsWhole());
                near += 0.95 * clamp(u_params[8], 0.0, 1.0) * lit * wall * exp(-ring * ring) * smoothstep(0.0, 0.12, out_) * smoothstep(1.0, 0.45, out_) * (0.5 + 0.7 * current);
            }
            v = max(v, near);
            tone = now.z * 2.0 + 0.65 * flow + (mode == 2 ? 0.17 : 0.24) * min(far_ / radius, 3.0) + 0.04 * t;
        }
        vfxAddLight(sum, v, vfxLoop01(tone));
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float big = 1.05 * sum.x;
    float own = 1.9 * dots.x;
    float glow = 5.0 * far.x;
    glow = 0.20 * glow / (0.8 + glow) * lit * mix(0.05, 1.0, wall);
    float wash = 0.045 * lit * wall;
    float light = big + own + glow + wash;
    float drift = vfxNoise3(q * 1.4 + vec3(0.0, 9.0, 0.10 * t));
    float tone = (big * vfxLightHue(sum) + own * dots.y + glow * far.y + wash * drift) / max(light, 1e-4);
    tone = 0.5 + (tone - 0.5) * 1.35 + 0.40 * (drift - 0.5);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(max(white * min(big, 1.0), dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.7), 1.0);
}
