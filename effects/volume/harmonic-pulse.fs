# Name
name: Harmonic Pulse
class: HarmonicPulse
category: Volume
description: Light that beats and swings in harmony - simple colour pulses, a heartbeat that runs through veins of light, sand on a singing plate, and lights that swing apart and back together
resolution: 48
speed: 40
particles: 3072
instances: 16
global: speed brightness frequency detail size fps color surface bands count@harmonic_color_mode:6
pattern_label: Mode:
pattern_key: harmonic_color_mode
pattern: One color (brightness pulse) | The room breathes in one colour at a time, in soft waves.
pattern: Two colors (snap A↔B) | Two colours with a clean line between them, that trade places on the beat.
pattern: Two colors (soft A↔B) | Two colours that melt into each other and back.
pattern: Multi color (chase) | Pulses in all your colours that chase each other through the room.
pattern: Heartbeat | A heart beats in the middle, and every beat runs out through veins of light on your walls.
pattern: Resonance | Patterns like sand on a singing plate. They shake loose and settle into a new shape.
pattern: Pendulums | Lights all round you that swing, each at its own pace. They drift apart and come back together.
combo: harmonic_layout 0 @harmonic_color_mode:3 | Layout: | Which way it runs through the room
option: At a slant
option: Round your walls
option: Left to right
option: Floor to ceiling
option: Front to back
option: Round the middle
option: Corner to corner
option: From the middle out
slider: harmonic_spatial_amount 0 100 85 unit pct @harmonic_color_mode:0,1,2,3 | Spatial waves: | How much the pulse differs from place to place (0 = the whole room together)
slider: harmonic_flow_amount 40 250 115 unit pct | Pulse energy: | How strong the beat is
slider: harmonic_pulse_contrast 35 200 85 unit pct | Pulse contrast: | How dark it gets between the pulses
slider: harmonic_zoom_wobble 0 300 55 unit @harmonic_color_mode:0,1,2,3 | Zoom wobble: | How much the waves grow and shrink
slider: sand 0 100 60 unit pct @harmonic_color_mode:5 | Sand: | How many bright grains lie on the lines
slider: aim 0 100 50 unit pct @harmonic_color_mode:4,6 | Near your lights: | How much it goes to where your lights are (0 = the middle of the room)
slider: room_light 0 100 50 unit pct @harmonic_color_mode:4,5,6 | Room light: | How strongly it lights the rest of your walls and things
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: freq_n
param: gcount 4 32
param: unit harmonic_spatial_amount
param: unit harmonic_flow_amount
param: unit harmonic_pulse_contrast
param: unit harmonic_zoom_wobble
param: unit sand
param: unit aim
param: unit room_light
param: combo harmonic_layout
colors: 7A1FD6 D4207A FF3B4E FF7A2E FFC04A
finish: light

# Effect
/* Places are 0..1 of the box, lengths are in true proportions (p01 * u_shape.xyz). */
const float kTurn = 6.2831853;

int hpMode() { return int(clamp(u_params[1], 0.0, 6.0) + 0.5); }
float hpTime() { return u_params[0] * mix(1.3, 2.6, clamp(u_params[4], 0.0, 1.0)); }
float hpSize() { return sqrt(clamp(u_params[2], 0.35, 2.5)); }
float hpRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }

vec3 hpWalk(float t, float pull)
{
    if(u_light_count <= 0 || pull <= 0.0) return vec3(0.5);
    float s = t * 0.06 + 5.0;
    float j = floor(s);
    vec3 now = vfxLightPlace(vfxHash11(mod(j, 311.0) + 0.7));
    vec3 next = vfxLightPlace(vfxHash11(mod(j + 1.0, 311.0) + 0.7));
    return mix(vec3(0.5), mix(now, next, smoothstep(0.30, 1.0, s - j)), pull);
}

/* One figure of the singing plate: still where it is 0. */
float hpFigure(vec3 p, float k)
{
    float fine = floor(1.0 + 1.6 * clamp(u_params[3], 0.0, 1.0) / hpSize() + 0.5);
    vec3 n = fine + floor(vec3(hpRand(1.0, k, 1.0), hpRand(2.0, k, 1.0), hpRand(3.0, k, 1.0)) * 2.99);
    if(n.x == n.y) n.y += 1.0;
    if(n.z == n.y) n.z += 1.0;
    p += 0.035 * vec3(sin(0.50 * hpTime()), sin(0.41 * hpTime() + 2.0), sin(0.45 * hpTime() + 4.0)); /* it never stands quite still */
    vec3 a = cos(3.14159265 * n * p);
    vec3 b = cos(3.14159265 * n.yzx * p);
    return a.x * a.y + a.y * a.z + a.z * a.x - b.x * b.y - b.y * b.z - b.z * b.x;
}
/* x = which figure, y = how far the next one has come. */
vec2 hpSong(float t)
{
    float s = t * 0.22 + 20.5;
    return vec2(floor(s), smoothstep(0.10, 0.95, fract(s)));
}
float hpPlate(vec3 p, vec2 song)
{
    return mix(hpFigure(p, song.x), hpFigure(p, song.x + 1.0), song.y);
}

/* Lub-dub, 0..1. */
float hpThump(float t)
{
    float e = fract(t / 3.5);
    float lub = smoothstep(0.0, 0.07, e) * exp(-4.5 * max(e - 0.07, 0.0));
    float dub = smoothstep(0.27, 0.34, e) * exp(-6.0 * max(e - 0.34, 0.0));
    return max(lub, 0.62 * dub);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    if(hpMode() != 5) return;
    float n = float(i);
    if(hpRand(n, 0.0, 10.0) > clamp(u_params[10], 0.0, 1.0)) return;
    float t = hpTime();
    vec2 song = hpSong(t);
    /* On one of the walls, then it slides to where the plate is still. */
    vec3 at = vec3(hpRand(n, 0.0, 11.0), hpRand(n, 0.0, 12.0), hpRand(n, 0.0, 13.0));
    int face = int(floor(6.0 * hpRand(n, 0.0, 14.0)));
    int axis = face / 2;
    vec3 free = vec3(axis == 0 ? 0.0 : 1.0, axis == 1 ? 0.0 : 1.0, axis == 2 ? 0.0 : 1.0);
    at = mix(vec3(face % 2 == 0 ? 0.01 : 0.99), at, free);
    const float kStep = 0.01;
    KEEP_LOOP for(int j = 0; j < 4; ++j)
    {
        float here = hpPlate(at, song);
        vec3 slope = vec3(hpPlate(at + vec3(kStep, 0.0, 0.0), song), hpPlate(at + vec3(0.0, kStep, 0.0), song), hpPlate(at + vec3(0.0, 0.0, kStep), song)) - here;
        slope = slope / kStep * free;
        vec3 go = here * slope / (dot(slope, slope) + 2.0);
        at = clamp(at - clamp(go, vec3(-0.06), vec3(0.06)), 0.01, 0.99);
    }
    /* It hops while the plate changes its tune. */
    float shake = 4.0 * song.y * (1.0 - song.y);
    at += shake * 0.05 * free * (vec3(vfxNoise3(vec3(n * 1.7, 3.0 * t, 1.0)), vfxNoise3(vec3(n * 1.7, 3.0 * t, 5.0)), vfxNoise3(vec3(n * 1.7, 3.0 * t, 9.0))) - 0.5);
    a = vec4(clamp(at, 0.0, 1.0), 0.016);
    b = vec4(0.75, vfxLoop01(0.55 + 0.9 * dot(at, vec3(0.5, 0.8, 0.6)) + 0.05 * t), 0.35, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = hpMode();
    float t = hpTime();
    float size = hpSize();
    float detail = clamp(u_params[3], 0.0, 1.0);
    float freq = clamp(u_params[4], 0.0, 1.0);
    float spread = clamp(u_params[6], 0.0, 1.0);
    float energy = clamp(u_params[7], 0.4, 2.5);
    float contrast = clamp(u_params[8], 0.35, 2.0);
    float aim = clamp(u_params[11], 0.0, 1.0);
    float lit = clamp(u_params[12], 0.0, 1.0);
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.14, 1.0, wall);
    float drift = vfxNoise3(q * 1.4 + vec3(0.0, 9.0, 0.14 * t));
    float gap = 0.5 * min(u_light_gap, 0.12);

    vec3 sum = vec3(0.0);
    float white = 0.0;
    float wash = 0.0;
    if(mode < 4)
    {
        float wobble = clamp(u_params[9], 0.0, 3.0);
        float zoom = kTurn * mix(0.30, 0.75, detail) / size * (1.0 + 0.16 * wobble * sin(0.45 * t));
        float field = 0.45 * sin(zoom * q.x + 0.90 * t) + 0.30 * cos(1.3 * zoom * q.y + 0.66 * t) + 0.25 * sin(0.8 * zoom * q.z - 0.52 * t);
        float beat = 0.5 + 0.5 * (0.65 * sin(1.30 * t) + 0.35 * sin(2.10 * t + 1.2));
        beat = mix(0.55, beat, clamp(0.75 * energy, 0.0, 1.0));
        float power = 0.55 + 0.30 * energy;
        if(mode == 0)
        {
            float wave = mix(beat, (0.5 + 0.62 * field) * mix(0.45, 1.0, beat), spread);
            float v = power * pow(clamp(wave, 0.0, 1.0), 1.6 * contrast) * there;
            vfxAddLight(sum, v, vfxLoop01(0.12 * t + 0.14 * field + 0.30));
            white = 0.15 * v * v;
        }
        else if(mode < 3)
        {
            float swap = sin(1.0 * t);
            swap = mode == 1 ? tanh(3.5 * swap) : swap;
            float lean = 1.7 * spread * field * (mode == 1 ? 1.0 : 0.8) + mix(0.95, 0.20, spread) * swap;
            float soft = mode == 1 ? 0.10 + gap : 0.75;
            float side = smoothstep(-soft, soft, lean);
            float edge = exp(-pow(lean / (soft + 0.08), 2.0));
            float v = power * mix(0.35, 1.0, pow(beat, contrast)) * (mode == 1 ? 1.0 - 0.45 * clamp(contrast, 0.0, 1.0) * edge : 1.0) * 0.62 * there;
            /* Two colours at a time, and the pair walks slowly through all of them. A clean swap goes past
               the ones between, a soft one glides through them. */
            float first = 0.45 * vfxLoop01(0.16 * t + 0.1);
            vfxAddLight(sum, v, first + 0.55 * (mode == 1 ? smoothstep(0.42, 0.58, side) : side));
            white = 0.06 * v;
        }
        else
        {
            float along = (q.x + 0.71 * q.y + 0.43 * q.z) * mix(0.35, 0.95, detail) / size * (1.0 + 0.10 * wobble * sin(0.45 * t));
            int layout_id = int(clamp(u_params[13], 0.0, 7.0) + 0.5);
            vec3 to = vec3(along * spread, 0.62 * along * spread, 97.0);
            if(layout_id > 0) to = vfxRun(layout_id, p01, mix(0.35, 0.95, detail) / size * spread, 0.62);
            float sway = 0.16 * field * spread - 0.30 * t;
            float run = to.x + sway;
            float pulse = pow(0.5 + 0.5 * cos(kTurn * run), 1.6 * contrast);
            float v = power * mix(0.7, 1.0, beat) * pulse * there;
            vfxAddLight(sum, v, vfxLoop01(to.y + 0.62 * sway + 0.45 * p01.y + 0.2));
            white = 0.25 * pulse * pulse * v;
        }
    }
    else if(mode == 4)
    {
        vec3 heart = (hpWalk(t, 0.45 * aim) - 0.5) * u_shape.xyz;
        vec3 l = q - heart;
        float far_ = length(l);
        float now = hpThump(t);
        /* The beat takes time to get to your walls. */
        float surge = hpThump(t - 0.75 * far_);
        surge = pow(surge, 0.6 + 0.6 * contrast);
        vec3 on = q * mix(1.5, 3.0, detail) / size;
        on += 0.5 * (vec3(vfxNoise3(on * 0.9 + 3.0), vfxNoise3(on * 0.9 + 17.0), vfxNoise3(on * 0.9 + 31.0)) - 0.5);
        float big = 1.0 - abs(2.0 * vfxNoise3(on) - 1.0);
        float small = 1.0 - abs(2.0 * vfxNoise3(on * 2.1 + 40.0) - 1.0);
        float vein = max(pow(big, 9.0), 0.55 * pow(small, 11.0) * smoothstep(0.5, 0.9, big));
        float muscle = exp(-pow(far_ / (0.26 * size * (0.85 + 0.35 * now * energy)), 2.0));
        float v = vein * (0.14 / contrast + 0.95 * energy * surge) * there;
        v += 0.30 * energy * lit * surge * (0.5 + 0.8 * drift) * there;
        v += muscle * (0.35 + 0.75 * now);
        vfxAddLight(sum, v, clamp(0.06 + 0.72 * surge + 0.25 * vein * surge + 0.60 * (drift - 0.5) + 0.12 * sin(0.3 * t + 2.0 * p01.y), 0.0, 1.0));
        white = 0.45 * vein * surge * surge * wall + 0.3 * muscle * now;
        wash = 0.05;
    }
    else if(mode == 5)
    {
        vec2 song = hpSong(t);
        float plate = hpPlate(p01, song);
        float shake = 4.0 * song.y * (1.0 - song.y);
        float w = mix(0.50, 0.24, detail) * size * (1.0 + 0.5 * shake) + 1.5 * gap;
        float line = exp(-pow(plate / w, 2.0));
        /* Between the lines the plate hums. */
        float hum = smoothstep(0.3, 1.8, abs(plate)) * (0.5 + 0.5 * sin(1.7 * t * (plate > 0.0 ? 1.0 : 0.8) + (plate > 0.0 ? 0.0 : 3.14)));
        float v = (line * (0.36 + 0.20 * energy) + 0.42 * energy / (0.4 + contrast) * lit * hum) * there;
        float place = plate > 0.0 ? 0.10 : 0.42;
        place = mix(place + 0.12 * (drift - 0.5), vfxLoop01(0.55 + 0.9 * dot(p01, vec3(0.5, 0.8, 0.6)) + 0.05 * t), smoothstep(0.15, 0.6, line));
        vfxAddLight(sum, v, place);
        white = 0.16 * line * line * line * wall * (1.0 - 0.6 * shake);
    }
    else
    {
        float many = floor(clamp(u_params[5], 4.0, 32.0) * 0.5 + 0.5) * 2.0;
        float out_ = length(q.xz);
        float round_ = atan(q.x, -q.z) / kTurn * many; /* 0 = the wall in front of you */
        float mid = floor(round_ + 0.5);
        KEEP_LOOP for(int i = -1; i < 2; ++i)
        {
            float id = mid + float(i);
            float n = abs(id);
            n = min(n, many - n); /* left and right swing as one */
            float seat = 0.5;
            if(u_light_count > 0) seat = mix(0.5, clamp(vfxLightPlace(fract(0.381966 * n + 0.21)).y, 0.25, 0.75), aim);
            float swing = sin((1.05 + 0.085 * n) * t);
            float speed_ = cos((1.05 + 0.085 * n) * t);
            float high = (seat - 0.5 + 0.17 * (0.6 + 0.8 * min(energy, 1.6)) * swing) * u_shape.y;
            vec2 off = vec2((round_ - id) / many * kTurn * out_, q.y - high);
            float r = 0.115 * size + gap;
            float ball = exp(-dot(off, off) / (r * r));
            /* It leaves a glow where it came from. */
            float back = off.y * -sign(speed_);
            float tail = back > 0.0 ? 0.40 * abs(speed_) * exp(-back / (0.30 * size)) * exp(-off.x * off.x / (0.6 * r * r)) : 0.0;
            float cord = 0.07 / contrast * exp(-off.x * off.x / (0.35 * r * r));
            float v = (max(0.80 * ball, tail) + cord + 0.12 * lit * exp(-dot(off, off) / (6.0 * r * r))) * smoothstep(0.05, 0.45, out_) * there;
            vfxAddLight(sum, v, vfxLoop01(0.31 * n + 0.22 * swing + 0.05 * t + 0.1 * detail));
            white = max(white, 0.28 * ball * ball * ball * wall);
        }
        wash = 0.05;
    }

    vec3 dots = particlesAt(p01);
    float own = 1.7 * dots.x;
    wash += (mode < 4 ? 0.03 : 0.06 * lit) * wall * (0.3 + 1.2 * drift);
    if(mode < 4) wash = 0.0;
    float light = 1.10 * sum.x + own + wash * wall;
    float tone = (1.10 * sum.x * vfxLightHue(sum) + own * dots.y + wash * wall * vfxLoop01(drift * 2.0 + 0.05 * t)) / max(light, 1e-4);
    if(mode > 2) tone = 0.5 + (tone - 0.5) * 1.25 + 0.20 * (drift - 0.5);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(max(white * min(sum.x, 1.0), dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.75), 1.0);
}
