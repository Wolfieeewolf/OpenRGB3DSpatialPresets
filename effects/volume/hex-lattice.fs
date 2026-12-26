# Name
name: Hex Lattice
class: HexLattice
category: Volume
description: Honeycombs of light all round you - on your walls, through the whole room, as a shield that takes hits, or as a tunnel you fly through
resolution: 48
speed: 40
particles: 3072
instances: 8
global: speed brightness frequency size fps color surface thickness count@hexlattice_flow_mode:3,4
pattern_label: Mode:
pattern_key: hexlattice_flow_mode
pattern: Honeycomb | Glowing lines round your room, and cells that fill with light one after another.
pattern: Hex panels | Simple panels of colour on your walls that change one by one.
pattern: Crystal cells | The whole room is a crystal. Light goes from cell to cell, past you and round you.
pattern: Energy shield | A shield round your room. Hits light it up, and the cells pass the shock on.
pattern: Light runners | Lights race along the lines of the honeycomb and turn at the corners.
pattern: Hex tunnel | You fly through a tunnel of cells, and rings of light rush past.
slider: hexlattice_breathing_amount 0 200 60 unit pct | Breathing amount: | How much the cells grow and shrink
slider: hexlattice_pulse_amount 0 200 100 unit pct | Pulse amount: | How brightly the cells light up
slider: hexlattice_turbulence_amount 0 200 25 unit pct | Turbulence amount: | How much the honeycomb bends and sways
slider: aim 0 100 50 unit pct | Near your lights: | How much of it happens where your lights are (0 = evenly round the room)
slider: room_light 0 100 50 unit pct | Room light: | How strongly it lights the rest of your walls and things
param: motion_clock
param: pattern
param: size_star
param: freq_n
param: gthickness
param: gcount 2 12
param: unit hexlattice_breathing_amount
param: unit hexlattice_pulse_amount
param: unit hexlattice_turbulence_amount
param: unit aim
param: unit room_light
colors: 3B2BFF 1597FF 35E8FF 9A5BFF FF4FC8
finish: light

# Effect
/* Places are 0..1 of the box; lengths are in true proportions (p01 * u_shape.xyz). */
const float kTurn = 6.2831853;
const float kRowUp = 0.8660254; /* from one row of cells to the next, for cells that are 1 wide */
const int kSteps = 16;        /* corners a runner passes before it starts somewhere else */
const int kSparks = 3072;

int hxMode() { return int(clamp(u_params[1], 0.0, 5.0) + 0.5); }
float hxTime() { return u_params[0] * mix(1.3, 2.6, clamp(u_params[3], 0.0, 1.0)); }
int hxMany() { return int(clamp(u_params[5], 2.0, 12.0) + 0.5); }
float hxRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }
float hxRound() { return 2.0 * (u_shape.x + u_shape.z); }
/* Whole cells go round the room, so the honeycomb has no seam. */
float hxAround()
{
    float wide = 0.34 * sqrt(clamp(u_params[2], 0.35, 2.5)) * mix(1.35, 0.70, clamp(u_params[3], 0.0, 1.0));
    return max(floor(hxRound() / wide + 0.5), 4.0);
}

vec3 hxWalk(float t, float pull)
{
    if(u_light_count <= 0 || pull <= 0.0) return vec3(0.5);
    float s = t * 0.07 + 5.0;
    float j = floor(s);
    vec3 now = vfxLightPlace(vfxHash11(mod(j, 311.0) + 0.7));
    vec3 next = vfxLightPlace(vfxHash11(mod(j + 1.0, 311.0) + 0.7));
    return mix(vec3(0.5), mix(now, next, smoothstep(0.30, 1.0, s - j)), pull);
}

/* From a length along the four walls to a place that far in front of them. */
vec3 hxOnWall(float along, float high, float off)
{
    float x = u_shape.x;
    float z = u_shape.z;
    float s = mod(along, hxRound());
    vec2 at;
    if(s < x) at = vec2(s, off);
    else if(s < x + z) at = vec2(x - off, s - x);
    else if(s < 2.0 * x + z) at = vec2(2.0 * x + z - s, z - off);
    else at = vec2(off, 2.0 * (x + z) - s);
    vec3 place = vec3(at.x / x, high / u_shape.y + 0.5, at.y / z);
    return clamp(place, vec3(0.025), vec3(0.975));
}

/* The honeycomb on the surface nearest to a place: x, y = where on it, z = which one (0 walls, 1 floor, 2 ceiling).
   side = the way x goes there, up = the way y goes. */
vec3 hxSurface(vec3 p01, out vec3 side, out vec3 up)
{
    vec3 s = u_shape.xyz;
    vec3 at = p01 * s;
    vec3 low = at;
    vec3 high = s - at;
    float walls = min(min(low.x, high.x), min(low.z, high.z));
    if(min(low.y, high.y) < walls)
    {
        side = vec3(1.0, 0.0, 0.0);
        up = vec3(0.0, 0.0, 1.0);
        return vec3(at.x - 0.5 * s.x, at.z - 0.5 * s.z, low.y < high.y ? 1.0 : 2.0);
    }
    up = vec3(0.0, 1.0, 0.0);
    float along;
    float far;
    float start;
    if(walls == low.z)       { along = at.x;  far = s.x; start = 0.0;             side = vec3(1.0, 0.0, 0.0); }
    else if(walls == high.x) { along = at.z;  far = s.z; start = s.x;             side = vec3(0.0, 0.0, 1.0); }
    else if(walls == high.z) { along = high.x; far = s.x; start = s.x + s.z;       side = vec3(-1.0, 0.0, 0.0); }
    else                     { along = high.z; far = s.z; start = 2.0 * s.x + s.z; side = vec3(0.0, 0.0, -1.0); }
    /* So the cells also join up in the air of the corners. */
    return vec3(start + along - walls * (1.0 - 2.0 * along / far), at.y - 0.5 * s.y, 0.0);
}

/* The cell at uv (cells are 1 wide). gv = from its middle, id = its middle; gives 0 in the middle, 0.5 at the rim. */
float hxCell(vec2 uv, out vec2 gv, out vec2 id)
{
    vec2 r = vec2(1.0, 2.0 * kRowUp);
    vec2 a = mod(uv, r) - 0.5 * r;
    vec2 b = mod(uv - 0.5 * r, r) - 0.5 * r;
    gv = dot(a, a) < dot(b, b) ? a : b;
    id = uv - gv;
    return max(dot(abs(gv), vec2(0.5, kRowUp)), abs(gv.x));
}
/* Two whole numbers that name the cell; around = cells that go round, 0 when it does not close. */
vec2 hxName(vec2 id, float around)
{
    float across = floor(2.0 * id.x + 0.5);
    if(around > 0.0) across = mod(across, 2.0 * around);
    return vec2(across, mod(floor(id.y / kRowUp + 0.5), 312.0));
}

/* Hit i on the shield: its place, and how far it is (0..1) in w. */
vec4 hxHit(int i, float t, out float k)
{
    float n = float(i);
    float clock = t / mix(3.2, 5.0, hxRand(n, 0.0, 31.0)) + hxRand(n, 0.0, 32.0) + 5.0;
    k = floor(clock);
    vec3 at = hxOnWall(hxRand(n, k, 33.0) * hxRound(), (hxRand(n, k, 34.0) - 0.5) * 0.9 * u_shape.y, 0.0);
    if(u_light_count > 0 && hxRand(n, k, 35.0) < 1.2 * clamp(u_params[9], 0.0, 1.0)) at = vfxLightPlace(hxRand(n, k, 36.0));
    return vec4(at, clock - k);
}

/* A runner on the lines at a given moment: along the wall, height, how bright, and how far in front of the wall. */
vec4 hxRunner(float n, float then, out float k)
{
    float wide = hxRound() / hxAround();
    float clock = then / 8.0 + hxRand(n, 0.0, 41.0) + 5.0;
    k = floor(clock);
    float run = (clock - k) * float(kSteps);
    float goes = mod(n, 2.0) < 0.5 ? 1.0 : -1.0;
    float rows = floor(0.45 * u_shape.y / (wide * kRowUp));
    float goal = (hxRand(n, k, 42.0) - 0.5) * 0.85 * u_shape.y / wide;
    float start = hxRand(n, k, 43.0) * hxAround();
    float off = 0.0;
    if(u_light_count > 0 && hxRand(n, k, 44.0) < 1.2 * clamp(u_params[9], 0.0, 1.0))
    {
        vec3 side;
        vec3 up;
        vec3 there = vfxLightPlace(hxRand(n, k, 45.0));
        vec3 on = hxSurface(there, side, up);
        if(on.z < 0.5) start = on.x / wide - goes * 3.0;
        vec3 room = min(there, 1.0 - there) * u_shape.xyz;
        off = min(room.x, room.z);
        goal = clamp((there.y - 0.5) * u_shape.y, -0.44 * u_shape.y, 0.44 * u_shape.y) / wide;
    }
    float row = clamp(floor(goal / kRowUp + (hxRand(n, k, 46.0) - 0.5) * 4.0 + 0.5), -rows, rows);
    /* Start at the top corner of a cell, where a line goes up and two go down. */
    vec2 at = vec2(floor(start) + 0.5 * mod(abs(row), 2.0), row * kRowUp + 0.57735);
    bool top = true;
    bool straight = false;
    KEEP_LOOP for(int j = 0; j < kSteps; ++j)
    {
        float left = run - float(j);
        if(left <= 0.0) break;
        bool turn = !straight && hxRand(n + 17.0 * float(j), k, 47.0) < 0.72 && (top ? at.y < goal : at.y > goal);
        vec2 way = turn ? vec2(0.0, top ? 0.57735 : -0.57735) : vec2(0.5 * goes, top ? -0.288675 : 0.288675);
        at += way * min(left, 1.0);
        top = !top;
        straight = turn;
    }
    float s = clock - k;
    return vec4(at * wide, smoothstep(0.0, 0.08, s) * smoothstep(1.0, 0.86, s), off);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = hxMode();
    if(mode != 3 && mode != 4) return;
    float t = hxTime();
    int many = hxMany();
    float n = float(i % many);
    float r = hxRand(float(i), 0.0, 50.0);
    float k;
    if(mode == 4)
    {
        /* Each runner is a head and a tail of sparks that sit where it was a moment ago. */
        float back = float(i / many) / float(kSparks / many);
        float lag = 2.2 * back;
        vec4 run = hxRunner(n, t - lag, k);
        float k_now;
        hxRunner(n, t, k_now);
        if(k_now != k || run.z <= 0.0 || abs(run.y) > 0.5 * u_shape.y) return;
        a = vec4(hxOnWall(run.x, run.y, run.w), max(mix(0.036, 0.020, back), 0.45 * min(u_light_gap, 0.12)));
        b = vec4(run.z * 0.60 * pow(1.0 - back, 1.3), vfxLoop01(0.381966 * n * 1.7 + 0.55 * back + 0.05 * t), 0.7 * exp(-14.0 * back), 0.0);
        return;
    }
    vec4 hit = hxHit(i % many, t, k);
    float age = hit.w * 4.5;
    float life = mix(0.7, 1.8, r);
    if(i > 1400 || age > life) return;
    float u = age / life;
    vec3 way = normalize(vec3(hxRand(float(i), k, 51.0), hxRand(float(i), k, 52.0), hxRand(float(i), k, 53.0)) - 0.5);
    vec3 fly = way * (0.10 + 0.30 * r) * (1.0 - exp(-2.2 * u)) - vec3(0.0, 0.16 * u * u, 0.0);
    vec3 place = hit.xyz + fly / u_shape.xyz;
    if(any(lessThan(place, vec3(-0.02))) || any(greaterThan(place, vec3(1.02)))) return;
    a = vec4(clamp(place, 0.0, 1.0), 0.018);
    b = vec4(1.1 * smoothstep(0.0, 0.10, u) * (1.0 - u), clamp(0.55 + 0.45 * r, 0.0, 1.0), 0.6 * (1.0 - u), 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = hxMode();
    float t = hxTime();
    float freq = clamp(u_params[3], 0.0, 1.0);
    float thick = clamp(u_params[4], 0.0, 1.0);
    float breath = clamp(u_params[6], 0.0, 2.0);
    float pulse = clamp(u_params[7], 0.0, 2.0);
    float bend = clamp(u_params[8], 0.0, 2.0);
    float aim = clamp(u_params[9], 0.0, 1.0);
    float lit = clamp(u_params[10], 0.0, 1.0);
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.12, 1.0, wall);
    float drift = vfxNoise3(q * 1.4 + vec3(0.0, 9.0, 0.14 * t));
    vec3 sway = vec3(vfxNoise3(q * 2.3 + vec3(0.13 * t, 0.0, 3.0)), vfxNoise3(q * 2.3 + vec3(5.0, 0.13 * t, 0.0)), 0.5) - 0.5;
    /* A bright place that walks from light to light and wakes the cells it passes. */
    vec3 spot = (hxWalk(t, 1.0) - 0.5) * u_shape.xyz;

    float wide = hxRound() / hxAround();
    vec2 gv;
    vec2 id;
    vec2 name;
    float rim;   /* how far to the rim of the cell, in true lengths */
    float inner; /* 0 in the middle of the cell, 1 at its rim */
    vec3 middle; /* the middle of the cell in the room */
    float part = 0.0;
    if(mode == 2)
    {
        /* Cells with fourteen sides that fill the room without a gap; cut by a wall they are six-sided or nearly. */
        float w = 1.25 * wide;
        vec3 g = vfxRotX(vfxRotY(q, 0.60), 0.62) / w + 0.10 * bend * sway + vec3(0.03, 0.05, 0.02) * t + 40.0;
        vec3 one = g - floor(g + 0.5);
        vec3 two = g - floor(g) - 0.5;
        bool first = dot(one, one) < dot(two, two);
        vec3 near = first ? one : two;
        vec3 other = first ? two : one;
        float face = min((dot(other, other) - dot(near, near)) / 1.7320508, 0.5 - max(abs(near.x), max(abs(near.y), abs(near.z))));
        vec3 whole = floor(2.0 * (g - near) + 0.5);
        rim = max(face, 0.0) * w;
        inner = clamp(1.0 - face / 0.43, 0.0, 1.0);
        middle = q - vfxRotY(vfxRotX(near, -0.62), -0.60) * w;
        name = vec2(mod(whole.x + 7.0 * whole.z, 311.0), mod(whole.y, 311.0));
        part = 5.0;
    }
    else if(mode == 5)
    {
        vec3 heart = (hxWalk(t, 0.40 * aim) - 0.5) * u_shape.xyz;
        vec2 out_ = q.xy - heart.xy;
        float cells = max(floor(0.62 * hxAround() + 0.5), 5.0);
        float round_ = atan(out_.y, out_.x) / kTurn;
        vec2 uv = vec2(round_ * cells + 0.25 * bend * sway.x + 0.35 * q.z * bend, (q.z + 0.3 * length(out_)) / wide - 0.62 * t);
        float hd = hxCell(uv, gv, id);
        rim = (0.5 - hd) * wide;
        inner = 2.0 * hd;
        middle = q;
        name = hxName(id, cells);
    }
    else
    {
        vec3 side;
        vec3 up;
        vec3 on = hxSurface(p01, side, up);
        vec2 uv = on.xy / wide + 0.55 * bend * sway.xy;
        float hd = hxCell(uv, gv, id);
        rim = (0.5 - hd) * wide;
        inner = 2.0 * hd;
        middle = q - (side * gv.x + up * gv.y) * wide;
        part = on.z;
        name = hxName(id, on.z < 0.5 ? hxAround() : 0.0);
    }
    float own_ = vfxHash31(vec3(name, 60.0 + part));
    float own2 = vfxHash31(vec3(name, 70.0 + part));
    /* Lines are never thinner than your lights can show. */
    float line_w = max(wide * mix(0.05, 0.20, thick), 0.40 * min(u_light_gap, 0.10));
    float line = exp(-pow(rim / line_w, 2.0));
    /* A cell grows and shrinks inside its lines. */
    float grown = 1.0 + 0.40 * breath * (sin(0.55 * t + kTurn * own2) * 0.5 - 0.35);
    float body = smoothstep(1.02, 0.55, inner / max(grown, 0.15));
    float beat = pow(0.5 + 0.5 * sin(kTurn * ((0.09 + 0.07 * own2) * t + own_)), 3.0);
    float near_spot = u_light_count > 0 ? aim * exp(-dot(middle - spot, middle - spot) / 0.050) : 0.0;
    float hue = vfxLoop01(0.50 * own_ + 0.55 * middle.y + 0.45 * (middle.x + middle.z) + 0.045 * t + 0.6);

    vec3 sum = vec3(0.0);
    float white = 0.0;
    if(mode == 0)
    {
        float on = pulse * (0.95 * beat + 0.65 * near_spot);
        vfxAddLight(sum, 1.15 * body * on * there, hue);
        vfxAddLight(sum, line * (0.24 + 0.30 * min(on, 1.0)) * there, vfxLoop01(hue + 0.45));
        white = 0.22 * body * on * wall;
    }
    else if(mode == 1)
    {
        /* A panel keeps its colour, then slides to the next one. */
        float clock = 0.16 * t + own_ * 7.0;
        float k = floor(clock);
        float to = smoothstep(0.55, 1.0, clock - k);
        float tone = mix(hxRand(name.x + 1000.0 * name.y, k, 61.0 + part), hxRand(name.x + 1000.0 * name.y, k + 1.0, 61.0 + part), to);
        float seam = smoothstep(0.0, 1.0, rim / (0.9 * line_w));
        float glow = 0.30 + pulse * (0.30 * sin(kTurn * (0.11 * t + own2)) * 0.5 + 0.22 + 0.40 * near_spot);
        vfxAddLight(sum, glow * mix(0.18, 1.0, seam) * mix(1.0, body, 0.35 * min(breath, 1.0)) * there, tone);
    }
    else if(mode == 2)
    {
        /* A shell of light that grows from the middle and goes from cell to cell. */
        float ring = 0.5 + 0.5 * cos(kTurn * (length(middle - 0.5 * spot) * mix(0.9, 1.5, freq) - 0.17 * t + 0.10 * own_));
        float on = pulse * (0.80 * pow(ring, 4.0) + 0.40 * beat + 0.45 * near_spot);
        vfxAddLight(sum, (0.10 + on) * body * there, hue);
        vfxAddLight(sum, line * (0.20 + 0.55 * min(on, 1.0)) * there, vfxLoop01(hue + 0.35));
        white = 0.45 * line * min(on, 1.0) * wall;
    }
    else if(mode == 3)
    {
        float shock = 0.0;
        float heat = 0.0;
        int many = hxMany();
        KEEP_LOOP for(int i = 0; i < many; ++i)
        {
            float k;
            vec4 hit = hxHit(i, t, k);
            float d = length(middle - (hit.xyz - 0.5) * u_shape.xyz);
            float e = hit.w;
            float fade = smoothstep(0.0, 0.09, e) * smoothstep(1.0, 0.45, e);
            float ring = exp(-pow((d - 0.80 * e) / 0.12, 2.0)) * (1.0 - 0.65 * e);
            float core = exp(-d * d / 0.030) * exp(-2.2 * e);
            shock += fade * (1.10 * ring + 1.60 * core);
            heat = max(heat, fade * core);
        }
        shock *= pulse;
        float idle = 0.12 + 0.10 * beat;
        vfxAddLight(sum, (1.05 * shock * mix(0.45, 1.0, body) + 0.25 * idle * body) * there, clamp(0.30 + 0.62 * min(shock, 1.0) + 0.30 * (own_ - 0.5), 0.0, 1.0));
        vfxAddLight(sum, line * (0.15 + 0.80 * min(shock, 1.0)) * there, clamp(0.10 + 0.45 * min(shock, 1.0) + 0.5 * (drift - 0.35), 0.0, 1.0));
        white = 0.48 * min(heat * pulse, 1.0) * wall;
    }
    else if(mode == 4)
    {
        float on = pulse * (0.10 * beat + 0.08 * near_spot);
        vfxAddLight(sum, 0.8 * body * on * there, hue);
        vfxAddLight(sum, 0.11 * line * there, vfxLoop01(hue + 0.2));
    }
    else
    {
        float rush = pow(0.5 + 0.5 * cos(kTurn * (0.17 * (id.y / kRowUp + 0.62 * t / kRowUp) - 0.24 * t)), 3.0);
        float on = pulse * (0.85 * rush * (0.45 + 0.75 * own2) + 0.40 * beat);
        vfxAddLight(sum, on * body * there, hue);
        vfxAddLight(sum, line * (0.24 + 0.55 * rush) * there, vfxLoop01(0.8 * q.z + 0.12 * t + 0.2));
        white = 0.40 * line * rush * wall;
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float big = 1.10 * sum.x;
    float own = 1.9 * dots.x;
    float glow = 4.0 * far.x;
    glow = 0.40 * glow / (0.8 + glow) * lit * mix(0.05, 1.0, wall);
    float wash = 0.12 * lit * wall * (0.3 + 1.2 * drift);
    float light = big + own + glow + wash;
    float tone = (big * vfxLightHue(sum) + own * dots.y + glow * far.y + wash * vfxLoop01(drift * 2.0 + 0.05 * t)) / max(light, 1e-4);
    tone = 0.5 + (tone - 0.5) * (mode == 4 ? 1.7 : 1.25) + (mode == 4 ? 0.9 : 0.20) * (drift - 0.5);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(max(white * min(big, 1.0), dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.80), 1.0);
}
