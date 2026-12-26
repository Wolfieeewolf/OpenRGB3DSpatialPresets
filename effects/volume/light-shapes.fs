# Name
name: Light Shapes
class: LightShapes
category: Volume
description: Shells and shapes of light - simple waves, bars and contour lines, a lantern that throws its pattern over your walls, and a shell that cracks open
resolution: 48
speed: 40
particles: 3072
global: speed brightness frequency size fps color surface bands thickness
pattern_label: Mode:
pattern_key: lightshapes_display_mode
pattern: Wave shell | Two sheets of light, above and below you, that open and close like a shell.
pattern: Round shell | A shell all round you that bulges out to your walls and draws back in.
pattern: Contour lines | Glowing lines like on a map that slide over your walls and things.
pattern: Bars | Simple bars that rise and fall along your walls.
pattern: Solid | The simplest one: plain light that rolls through the whole room.
pattern: Shell lantern | A lantern turns in the room and throws its pattern over your walls.
pattern: Cracking shell | Light breaks through the cracks of a shell until it bursts and its splinters fly past you.
combo: lightshapes_shape 0 @lightshapes_display_mode:0,1,2,3,4,5 | Shape: | The shape that the light follows
option: Sine (soft)
option: Ramp (rises, then drops)
option: Triangle (sharp tops)
option: Blocks (on and off)
option: Double bands
option: Comet (head and tail)
option: Twinkle (each part on its own)
option: Rough (like hills)
combo: lightshapes_layout 0 @lightshapes_display_mode:4 | Layout: | Which way it runs through the room
option: At a slant
option: Round your walls
option: Left to right
option: Floor to ceiling
option: Front to back
option: Round the middle
option: Corner to corner
option: From the middle out
slider: lightshapes_wave_amplitude 20 200 100 unit pct | Reach: | How far the shapes reach (in Contour lines, Solid and the lantern, how strong they are)
slider: lightshapes_direction 0 360 0 | Direction: | Turns the pattern round the room
slider: aim 0 100 50 unit pct | Near your lights: | How much it goes to where your lights are (0 = the middle of the room)
slider: room_light 0 100 50 unit pct | Room light: | How strongly it lights the rest of your walls and things
param: motion_clock
param: pattern
param: size_star
param: freq_n
param: gthickness
param: combo lightshapes_shape
param: unit lightshapes_wave_amplitude
param: deg lightshapes_direction
param: unit aim
param: unit room_light
param: combo lightshapes_layout
colors: 0FB5AE 2F7BFF A65BFF FF5FA8 FFB45E
finish: light

# Effect
/* Places are 0..1 of the box; lengths are in true proportions (p01 * u_shape.xyz). */
const float kTurn = 6.2831853;
const float kCycle = 8.0; /* how long a cracking shell takes, from whole to whole */
const float kBurst = 0.52;

int shMode() { return int(clamp(u_params[1], 0.0, 6.0) + 0.5); }
float shTime() { return u_params[0] * mix(1.3, 2.6, clamp(u_params[3], 0.0, 1.0)); }
float shAmp() { return clamp(u_params[6], 0.2, 2.0); }
float shRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }

vec3 shWalk(float t, float pull)
{
    if(u_light_count <= 0 || pull <= 0.0) return vec3(0.5);
    float s = t * 0.07 + 5.0;
    float j = floor(s);
    vec3 now = vfxLightPlace(vfxHash11(mod(j, 311.0) + 0.7));
    vec3 next = vfxLightPlace(vfxHash11(mod(j + 1.0, 311.0) + 0.7));
    return mix(vec3(0.5), mix(now, next, smoothstep(0.30, 1.0, s - j)), pull);
}

/* The chosen shape, 0..1. s counts in whole shapes; the row closes again after n of them. */
float shShape(float s, float n, float t)
{
    int kind = int(clamp(u_params[5], 0.0, 7.0) + 0.5);
    float u = fract(s);
    if(kind == 0) return 0.5 - 0.5 * cos(kTurn * u);
    if(kind == 1) return u < 0.88 ? u / 0.88 : smoothstep(1.0, 0.88, u);
    if(kind == 2) return pow(1.0 - abs(2.0 * u - 1.0), 1.3);
    if(kind == 3) return smoothstep(0.0, 0.10, u) * smoothstep(0.60, 0.50, u);
    if(kind == 4) return max(smoothstep(0.20, 0.06, abs(u - 0.25)), 0.75 * smoothstep(0.16, 0.05, abs(u - 0.68)));
    if(kind == 5) return smoothstep(0.0, 0.10, u) * exp(-3.4 * max(u - 0.10, 0.0)) * smoothstep(1.0, 0.85, u);
    if(kind == 6)
    {
        float c = s * 3.0;
        float i = floor(c);
        float f = c - i;
        float own = vfxHash21(vec2(mod(i, 3.0 * n), 5.0));
        float beat = 0.5 + 0.5 * sin(kTurn * ((0.10 + 0.08 * own) * t + own * 7.0));
        return beat * beat * smoothstep(0.0, 0.22, f) * smoothstep(1.0, 0.78, f);
    }
    float c = s * 3.0;
    float i = floor(c);
    float f = smoothstep(0.0, 1.0, c - i);
    float low = vfxHash21(vec2(mod(i, 3.0 * n), 9.0));
    float high = vfxHash21(vec2(mod(i + 1.0, 3.0 * n), 9.0));
    return smoothstep(0.10, 0.90, mix(low, high, f));
}

/* How far a place is out from the middle of the room: 1 on the walls, floor and ceiling. */
float shOut(vec3 q)
{
    vec3 v = abs(q) / (0.5 * u_shape.xyz);
    v *= v;
    return sqrt(sqrt(dot(v, v)));
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    if(shMode() != 6) return;
    float t = shTime();
    float n = float(i);
    float clock = t / kCycle + 5.3;
    float k = floor(clock);
    float since = (clock - k - kBurst) * kCycle;
    float r = shRand(n, 0.0, 1.0);
    float life = mix(1.6, 3.4, r);
    if(since <= 0.0 || since > life) return;
    float u = since / life;
    vec3 way = vec3(shRand(n, k, 2.0), shRand(n, k, 3.0), shRand(n, k, 4.0)) - 0.5;
    way = normalize(way + 1e-4);
    vec3 heart = shWalk(floor(clock) * kCycle, 0.45 * clamp(u_params[8], 0.0, 1.0));
    float far = mix(0.35, 1.25, shRand(n, k, 5.0)) * clamp(sqrt(shAmp()), 0.5, 1.4);
    vec3 place = heart + 0.5 * way * (0.35 + far * (1.0 - exp(-2.4 * u)));
    place.y -= 0.28 * u * u;
    if(any(lessThan(place, vec3(-0.02))) || any(greaterThan(place, vec3(1.02)))) return;
    a = vec4(clamp(place, 0.0, 1.0), max(0.016 + 0.012 * r, 0.30 * min(u_light_gap, 0.10)));
    b = vec4(1.4 * smoothstep(0.0, 0.10, u) * (1.0 - u), vfxLoop01(0.15 + 1.6 * r + 0.3 * u), 0.55 * (1.0 - u), 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = shMode();
    float t = shTime();
    float size = sqrt(clamp(u_params[2], 0.35, 2.5));
    float freq = clamp(u_params[3], 0.0, 1.0);
    float thick = clamp(u_params[4], 0.0, 1.0);
    float amp = shAmp();
    float strong = 1.05 * tanh(1.1 * amp);
    float dir = u_params[7];
    float aim = clamp(u_params[8], 0.0, 1.0);
    float lit = clamp(u_params[9], 0.0, 1.0);
    float tall = u_shape.y;
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 heart = (shWalk(t, 0.45 * aim) - 0.5) * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.12, 1.0, wall);
    float drift = vfxNoise3(q * 1.4 + vec3(0.0, 9.0, 0.14 * t));
    vec2 way = vec2(cos(dir), sin(dir));
    vec2 side = vec2(-way.y, way.x);
    float turns = mix(0.55, 1.6, freq) / size;                    /* shapes in one unit of length */
    float round_n = max(floor(mix(2.0, 5.5, freq) / size + 0.5), 1.0); /* shapes once round the room */
    float ang = (atan(q.z - 0.6 * heart.z, q.x - 0.6 * heart.x) - dir) / kTurn;
    float wide = max(tall * mix(0.06, 0.30, thick), 0.5 * min(u_light_gap, 0.12));

    /* Where on the shape this place is; the lantern and the wave shell ask for more than one. */
    float s = 0.0;
    float s2 = 0.0;
    float n = 97.0;
    float n2 = 97.0;
    float bar = 0.0;
    float bars = max(floor(mix(14.0, 34.0, freq) / size + 0.5), 4.0);
    float high = 0.0;
    float hue = 0.0;
    vec3 to = q - heart;
    float dist = length(to) + 1e-4;
    float round_ = (atan(to.z, to.x) - dir) / kTurn;
    float lift = asin(clamp(to.y / dist, -1.0, 1.0)) / 3.1415927; /* -0.5 .. 0.5 */
    if(mode == 0)
    {
        s = turns * dot(q.xz - heart.xz, way) + 0.16 * sin(2.6 * dot(q.xz, side) + 0.31 * t) - 0.17 * t;
        s2 = s + 0.03;
    }
    else if(mode == 1)
    {
        s = ang * round_n + 0.55 * q.y / tall * sin(0.21 * t) - 0.13 * t;
        n = round_n;
    }
    else if(mode == 2)
    {
        /* Hills that slowly change; a line joins all places of the same height. */
        vec3 hills = q * mix(1.1, 2.0, freq) / size;
        hills.xz += way * 0.10 * t;
        high = 0.62 * vfxNoise3(hills + vec3(0.0, 0.05 * t, 0.0)) + 0.24 * vfxNoise3(hills * 2.1 + vec3(7.0, 0.0, 0.08 * t));
        high += 0.30 * dot(q, normalize(vec3(way.x, 0.9, way.y))) + 0.10 * aim * exp(-dot(q - 2.2 * heart, q - 2.2 * heart) / 0.06);
        s = high * 5.0 / size - 0.16 * t;
    }
    else if(mode == 3)
    {
        bar = vfxAlongWalls(p01, dist) / (2.0 * (u_shape.x + u_shape.z)) * bars + dir / kTurn * bars;
        s = (mod(floor(bar), bars) + 0.5) / bars * round_n - 0.15 * t;
        n = round_n;
    }
    else if(mode == 4)
    {
        s = 0.85 * turns * dot(q.xz - heart.xz, way) + 0.45 * turns * q.y;
        hue = 0.55 * s;
        int layout_id = int(clamp(u_params[10], 0.0, 7.0) + 0.5);
        if(layout_id > 0)
        {
            vec3 run = vfxRun(layout_id, p01, 0.85 * turns, 0.55);
            s = run.x;
            hue = run.y;
            n = run.z;
        }
        s -= 0.16 * t;
        hue -= 0.088 * t;
    }
    else
    {
        /* Two shells with slits turn against each other; light only passes where both are open. */
        n = round_n;
        n2 = round_n + 2.0;
        s = round_ * n + 1.3 * lift + 0.13 * t;
        s2 = round_ * n2 - 1.9 * lift - 0.10 * t;
    }
    float shape = shShape(s, n, t);
    float shape2 = shShape(s2, n2, t);

    vec3 sum = vec3(0.0);
    float white = 0.0;
    if(mode == 0)
    {
        float open = shape;
        float slope = (shape2 - shape) * 33.0 * turns;
        float reach = 0.47 * tall * tanh(0.95 * amp);
        float lean = 1.0 / sqrt(1.0 + 0.7 * slope * slope * reach * reach);
        float gap = reach * (0.10 + 0.90 * open);
        float up = q.y - 0.55 * heart.y;
        float over = (up - gap) * lean;
        float under = (up + gap) * lean;
        float top = exp(-pow(over / wide, 2.0));
        float low = exp(-pow(under / wide, 2.0));
        float inside = smoothstep(gap, 0.6 * gap, abs(up)) * (0.10 + 0.22 * open);
        float halo = 0.22 * lit * exp(-min(abs(over), abs(under)) / (0.30 * tall));
        vfxAddLight(sum, (0.95 * top + 0.5 * halo) * there, vfxLoop01(0.50 * s + 0.55 * open + 0.10));
        vfxAddLight(sum, (0.95 * low + 0.5 * halo) * there, vfxLoop01(0.50 * s + 0.55 * open + 0.85));
        vfxAddLight(sum, inside * there, vfxLoop01(0.40 * s + 0.50));
        white = 0.30 * max(top * top, low * low) * open * wall;
    }
    else if(mode == 1)
    {
        float bulge = shape;
        float beat = 0.5 + 0.5 * sin(0.45 * t);
        float at = mix(1.0 - 0.60 * tanh(0.9 * amp), 1.02, bulge) - 0.10 * beat;
        float off = shOut(q) - at;
        float w = 0.16 + 0.24 * thick;
        float skin = exp(-pow(off / (off > 0.0 ? 0.8 * w : w), 2.0));
        /* What draws back leaves its light on the wall behind it. */
        float left = 0.52 * lit * exp(-max(off, 0.0) / 0.35) * (off > 0.0 ? 1.0 : 0.3);
        vfxAddLight(sum, (1.05 * skin + left) * there, vfxLoop01(ang * 2.0 + 0.45 * bulge + 0.55 * p01.y + 0.06 * t));
        white = 0.32 * skin * skin * bulge * wall;
    }
    else if(mode == 2)
    {
        float line = pow(shape, mix(2.4, 0.7, thick));
        vfxAddLight(sum, strong * (0.07 + 0.95 * line) * there, vfxLoop01(0.42 * floor(s) + 0.30 * (fract(s) - 0.5) + 1.2 * high));
        white = 0.26 * line * line * wall;
    }
    else if(mode == 3)
    {
        float i = floor(bar);
        float f = abs(bar - i - 0.5) * 2.0;
        i = mod(i, bars);
        float own = vfxHash21(vec2(i, 21.0));
        float k = shape;
        float sway = 0.5 + 0.5 * sin(kTurn * ((0.10 + 0.09 * own) * t + own * 5.0));
        /* Bars by your lights stretch as far as the lights are. */
        high = clamp((0.10 + 0.72 * k + 0.26 * sway) * tanh(1.25 * amp) * 1.12 + 0.35 * heart.y / tall, 0.06, 1.10);
        float up = p01.y;
        float gap_w = clamp(1.15 - 0.55 * thick, 0.5, 1.15);
        float body = smoothstep(1.0, 0.55, f * gap_w) * smoothstep(high + 0.03, high - 0.05, up);
        float tip = exp(-pow((up - high) / max(0.045, 0.6 * wide / tall), 2.0)) * smoothstep(1.0, 0.55, f * gap_w);
        float spill = 0.13 * lit * exp(-max(up - high, 0.0) / 0.35);
        vfxAddLight(sum, (body * (0.30 + 0.45 * up / max(high, 0.05)) + 0.65 * tip + spill) * there, vfxLoop01(0.85 * up + 0.55 * k + 0.9 * i / bars + 0.04 * t));
        white = 0.40 * tip * wall;
    }
    else if(mode == 4)
    {
        float k = shape;
        float low = clamp(0.20 / amp, 0.05, 0.60);
        vfxAddLight(sum, mix(low, 0.95, pow(k, mix(1.7, 0.7, thick))) * there, vfxLoop01(hue + 0.35 * p01.y));
        white = 0.10 * k * k * wall;
    }
    else if(mode == 5)
    {
        float pole = smoothstep(0.36, 0.47, abs(lift));
        float through = mix(shape * mix(0.30, 1.0, shape2), 0.35, pole);
        through = pow(through, mix(1.5, 0.6, thick));
        /* The lantern itself hangs in the air. */
        float body = exp(-pow(dist / (0.10 * size), 2.0));
        float beam = strong * (0.06 + 1.15 * through) / (0.60 + 0.60 * dist);
        vfxAddLight(sum, beam * mix(0.10, 1.0, wall), vfxLoop01(round_ * 2.0 + 0.7 * shape2 + 0.8 * lift + 0.07 * t));
        vfxAddLight(sum, 0.6 * body, vfxLoop01(0.1 * t));
        white = 0.30 * through * through * wall;
    }
    else
    {
        float clock = t / kCycle + 5.3;
        float k = floor(clock);
        float e = clock - k;
        vec3 from = (shWalk(k * kCycle, 0.45 * aim) - 0.5) * u_shape.xyz;
        /* Cracks: thin lines where two rough fields meet. New ones for every shell. */
        vec3 rough = q * mix(2.4, 4.6, freq) / size + vec3(17.0 * mod(k, 13.0), dir, 0.0);
        float n1 = vfxNoise3(rough);
        float n2 = vfxNoise3(rough * 1.25 + vec3(9.0, 3.0, 5.0));
        float crack = pow(clamp(1.0 - mix(4.2, 1.7, thick) * abs(n1 - n2), 0.0, 1.0), 2.0);
        /* They start in one spot and run on over the shell. */
        vec3 first = (vec3(shRand(k, 1.0, 71.0), shRand(k, 2.0, 72.0), shRand(k, 3.0, 73.0)) - 0.5) * u_shape.xyz;
        float grown = smoothstep(0.0, 0.25, 1.9 * smoothstep(0.02, kBurst, e) - length(q - first) + 0.10);
        float press = smoothstep(0.05, kBurst, e);
        float after = max(e - kBurst, 0.0) * kCycle;
        float gone = smoothstep(kBurst - 0.01, kBurst + 0.07, e);
        float throb = 0.80 + 0.20 * sin(2.2 * t);
        float seams = crack * grown * (0.35 + 0.85 * press * throb) * (1.0 - gone);
        float whole = (0.10 + 0.07 * drift) * mix(1.0 - gone, 1.0, smoothstep(0.86, 1.0, e));
        float front = length((q - from) / (0.5 * u_shape.xyz)) - 0.95 * after;
        float blast = gone * (exp(-pow(front / 0.42, 2.0)) * exp(-0.45 * after) + 0.55 * smoothstep(0.1, -0.5, front) * exp(-0.75 * after));
        vfxAddLight(sum, whole * there, vfxLoop01(0.10 + 0.9 * drift + 0.03 * t));
        vfxAddLight(sum, strong * 1.05 * seams * there, clamp(0.08 + 0.60 * press + 1.5 * (n1 - 0.45), 0.0, 1.0));
        vfxAddLight(sum, strong * blast * there, vfxLoop01(0.95 - 0.55 * after + 0.7 * (drift - 0.5)));
        white = max(0.40 * seams * press, 0.50 * blast * exp(-1.6 * after)) * wall;
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float big = 1.10 * sum.x;
    float own = 1.9 * dots.x;
    float glow = 4.0 * far.x;
    glow = 0.35 * glow / (0.8 + glow) * lit * mix(0.05, 1.0, wall);
    float wash = 0.12 * lit * wall * (0.3 + 1.2 * drift);
    float light = big + own + glow + wash;
    float tone = (big * vfxLightHue(sum) + own * dots.y + glow * far.y + wash * vfxLoop01(drift * 2.0 + 0.05 * t)) / max(light, 1e-4);
    tone = 0.5 + (tone - 0.5) * 1.25 + (mode == 6 ? 0.80 : 0.20) * (drift - (mode == 6 ? 0.56 : 0.5));
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(max(white * min(big, 1.0), dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.80), 1.0);
}
