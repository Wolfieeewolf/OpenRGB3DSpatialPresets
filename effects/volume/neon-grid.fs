# Name
name: Neon Grid
class: NeonGrid
category: Volume
description: Lasers, boxes and neon lines - scanners that sweep your walls, a hologram with you inside, a cube that turns round you, falling blocks and lights that race along a grid
resolution: 48
speed: 40
global: speed brightness frequency size fps color surface bands thickness count@mode:0,2,4,5,6
pattern_label: Mode:
pattern_key: mode
pattern: Scanner Laser | Thin sheets of laser light sweep the room and draw lines over your walls and things.
pattern: Hologram Box | A box of light turns round you, and pulses race along its edges.
pattern: Moving Boxes | Glowing boxes slide along your walls and past your lights.
pattern: Puzzle Cube | Your room is the cube. Its layers turn round you until it is mixed up, and then back.
pattern: Laser Grid | A net of thin lines over the whole room. Waves run through it and bend it.
pattern: Falling Blocks | Blocks drop down your walls and stack up. Full rows light up and clear.
pattern: Light Runners | Lights race along a grid, turn at its corners and leave a glowing trail.
slider: trail 0 100 50 unit pct @mode:0,6 | Trail: | How long the light stays behind a laser or a runner (0 = hardly at all)
slider: sway 0 100 50 unit pct @mode:0,1,2,4 | Sway: | How much it tilts, tumbles and bends (0 = straight)
slider: glow 0 100 50 unit pct | Glow: | How much the parts between the lines glow (0 = lines and edges only)
slider: aim 0 100 50 unit pct | Near your lights: | How closely it fits round your lights (0 = the whole room)
slider: room_light 0 100 50 unit pct | Room light: | How strongly it lights the rest of your walls and things
param: motion_clock
param: pattern
param: size_star
param: freq_n
param: gthickness
param: gcount 2 12
param: unit trail
param: unit sway
param: unit glow
param: unit aim
param: unit room_light
colors: 00E5FF 1E6BFF B026FF FF2D95 FF8A1E
finish: light

# Effect
/* p01 = place in the room, at = place in the box that is drawn in round the lights, both 0..1;
   q = true proportions, middle = 0. */
const float kTurn = 6.2831853;

float ngRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }
vec2 ngSpin(vec2 v, float a) { return vec2(cos(a) * v.x - sin(a) * v.y, sin(a) * v.x + cos(a) * v.y); }
float ngLine(float off, float wide) { return exp(-pow(off / wide, 2.0)); }

/* From one light to the next, each walker on its own way. */
vec3 ngWalk(float who, float t, vec3 else_, float pull)
{
    if(u_light_count <= 0) return else_;
    float s = t * 0.13 + 7.0 + who * 0.37;
    float j = floor(s);
    vec3 now = vfxLightPlace(ngRand(who, j, 1.0));
    vec3 next = vfxLightPlace(ngRand(who, j + 1.0, 1.0));
    return mix(else_, mix(now, next, smoothstep(0.0, 1.0, s - j)), pull);
}

/* Puzzle cube: turn number n of a round. x = axis, y = layer -1..1, z = which way. */
vec3 ngMove(float n, float round_)
{
    float axis = mod(floor(ngRand(n, round_, 11.0) * 2.0) + 1.0 + mod(n, 3.0), 3.0);
    return vec3(axis, floor(ngRand(n, round_, 12.0) * 2.999) - 1.0, ngRand(n, round_, 13.0) < 0.5 ? -1.0 : 1.0);
}
vec3 ngTwist(vec3 c, vec3 move, float part, out float on)
{
    float along = move.x < 0.5 ? c.x : (move.x < 1.5 ? c.y : c.z);
    on = abs(clamp(floor((along + 1.0) * 1.5) - 1.0, -1.0, 1.0) - move.y) < 0.5 ? 1.0 : 0.0;
    if(on < 0.5) return c;
    float a = -0.25 * kTurn * move.z * part;
    if(move.x < 0.5) c.yz = ngSpin(c.yz, a);
    else if(move.x < 1.5) c.zx = ngSpin(c.zx, a);
    else c.xy = ngSpin(c.xy, a);
    return c;
}

/* Light runner: the corners of its way, in cells of the grid. */
vec2 ngCorner(float who, float n, vec2 cells)
{
    float way = mod(who, 2.0) < 0.5 ? 1.0 : -1.0;
    return vec2(floor(ngRand(who, 0.0, 21.0) * cells.x) + way * (2.0 * n + floor(ngRand(who, n, 22.0) * 2.0)),
                floor(ngRand(who, n, 23.0) * (cells.y + 0.999)));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = int(clamp(u_params[1], 0.0, 6.0) + 0.5);
    float freq = clamp(u_params[3], 0.0, 1.0);
    float t = u_params[0] * mix(1.3, 2.6, freq);
    float size = sqrt(clamp(u_params[2], 0.35, 2.5));
    float thick = clamp(u_params[4], 0.0, 1.0);
    float many = floor(clamp(u_params[5], 2.0, 12.0) + 0.5);
    float trail = clamp(u_params[6], 0.0, 1.0);
    float sway = clamp(u_params[7], 0.0, 1.0);
    float fill = clamp(u_params[8], 0.0, 1.0);
    float aim = clamp(u_params[9], 0.0, 1.0);
    float lit = clamp(u_params[10], 0.0, 1.0);

    vec3 low = vec3(0.0);
    vec3 high = vec3(1.0);
    if(u_light_count > 0)
    {
        vec3 middle = 0.5 * (u_lights_low.xyz + u_lights_high.xyz);
        vec3 half_ = max(0.5 * (u_lights_high.xyz - u_lights_low.xyz) + 0.02, vec3(0.16));
        low = mix(low, clamp(middle - half_, 0.0, 1.0), aim);
        high = mix(high, clamp(middle + half_, 0.0, 1.0), aim);
    }
    vec3 box = max(high - low, vec3(0.05));
    vec3 at = clamp((p01 - low) / box, 0.0, 1.0);
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.12, 1.0, wall);
    float drift = vfxNoise3(q * 1.4 + vec3(0.0, 9.0, 0.14 * t));
    /* Never thinner than the space between two lights, or lines would fall through it. */
    float wide = max(mix(0.022, 0.12, thick) * size, 0.55 * min(u_light_gap, 0.12));

    vec3 sum = vec3(0.0);
    float white = 0.0;
    if(mode == 0)
    {
        float lasers = min(many, 8.0);
        KEEP_LOOP for(int i = 0; i < int(lasers); ++i)
        {
            float n = float(i);
            float side = mod(n, 3.0);
            vec3 way = side < 0.5 ? vec3(1.0, 0.0, 0.0) : (side < 1.5 ? vec3(0.0, 1.0, 0.0) : vec3(0.0, 0.0, 1.0));
            vec3 lean = vec3(sin(0.31 * t + 2.1 * n), sin(0.27 * t + 4.0 * n + 1.0), sin(0.35 * t + 1.3 * n + 2.0));
            way = normalize(way + 0.75 * sway * lean);
            /* The middle of the sweep goes to your lights, so the sheet comes by them on every pass. */
            float mid = dot((ngWalk(n, t, vec3(0.5), 0.7 * aim) - 0.5) * u_shape.xyz, way);
            float reach = 0.5 * dot(abs(way), u_shape.xyz);
            float s = 0.48 * t * (0.80 + 0.13 * n) + 2.4 * n;
            float off = dot(q, way) - clamp(mid + 0.95 * reach * sin(s), -reach, reach);
            float goes = cos(s);
            float line = ngLine(off, wide);
            float behind = -off * sign(goes);
            float tail = behind > 0.0 ? 0.42 * abs(goes) * exp(-behind / (0.02 + 0.26 * trail)) * smoothstep(0.0, wide, behind) : 0.0;
            float halo = 0.12 * fill * exp(-abs(off) / 0.12);
            float v = (1.05 * line + tail + halo) * there;
            vfxAddLight(sum, v, vfxLoop01(0.381966 * n * 1.7 + 0.45 * behind + 0.05 * t));
            white = max(white, 0.42 * line * line * wall);
        }
    }
    else if(mode == 1)
    {
        /* The box is seen from its middle, so its edges always fall on something, wherever your lights are. */
        vec3 c = (at - 0.5) * 2.0;
        c.xz = ngSpin(c.xz, 0.26 * t);
        c.yz = ngSpin(c.yz, sway * (0.55 * sin(0.23 * t) + 0.10 * t));
        vec3 a = abs(c);
        float big = max(a.x, max(a.y, a.z)) + 1e-4;
        vec3 f = c / big;
        a = abs(f);
        float first = a.x > a.y ? (a.x > a.z ? 0.0 : 2.0) : (a.y > a.z ? 1.0 : 2.0);
        vec2 on = first < 0.5 ? f.yz : (first < 1.5 ? f.zx : f.xy);
        float w = 2.1 * wide / clamp(1.6 * big, 0.25, 1.0);
        vec2 rim = vec2(ngLine(1.0 - abs(on.x), w), ngLine(1.0 - abs(on.y), w));
        vec2 run = vec2(0.5 + 0.5 * sin(kTurn * (0.9 * on.y - 0.42 * t)), 0.5 + 0.5 * sin(kTurn * (0.9 * on.x + 0.36 * t)));
        float edge = max(rim.x * (0.42 + 0.75 * run.x * run.x), rim.y * (0.42 + 0.75 * run.y * run.y));
        float knot = rim.x * rim.y;
        /* A fine raster on its faces, and a scan line that reads them. */
        vec2 fine = abs(fract(on * 2.0 / size) - 0.5);
        float raster = max(ngLine(0.5 - max(fine.x, fine.y), 1.2 * w), 0.0);
        float scan = ngLine(f.y * big - 1.05 * sin(0.55 * t), 0.13);
        float side = first / 3.0 + (first < 0.5 ? step(0.0, f.x) : (first < 1.5 ? step(0.0, f.y) : step(0.0, f.z))) / 6.0;
        float hue = side * 2.0 + 0.16 * (on.x + on.y) + 0.05 * t;
        vfxAddLight(sum, (0.10 + 0.24 * raster) * fill * 1.4 * there, vfxLoop01(hue + 0.35));
        vfxAddLight(sum, (1.05 * edge + 0.35 * knot) * there, vfxLoop01(hue));
        vfxAddLight(sum, 0.55 * scan * there, vfxLoop01(0.8 + 0.07 * t));
        white = max(0.55 * knot, 0.35 * edge * edge) * wall;
    }
    else if(mode == 2)
    {
        KEEP_LOOP for(int i = 0; i < int(many); ++i)
        {
            float n = float(i);
            float own = ngRand(n, 0.0, 31.0);
            float s = 0.34 * t * (0.7 + 0.6 * own) * (mod(n, 2.0) < 0.5 ? 1.0 : -1.0);
            float a = s + kTurn * n / many;
            /* Out to the wall in that direction: it slides along it and round the corners. */
            vec2 out_ = vec2(cos(a), sin(a));
            out_ /= max(abs(out_.x), abs(out_.y));
            vec3 home = vec3(0.5 + 0.46 * out_.x, 0.5 + 0.40 * sin(1.3 * s + 5.0 * own), 0.5 + 0.46 * out_.y);
            home = ngWalk(n, t, home, mod(n, 2.0) < 0.5 ? 0.9 * aim : 0.0);
            vec3 d = q - (home - 0.5) * u_shape.xyz;
            d.xz = ngSpin(d.xz, sway * 1.4 * sin(0.31 * t + 3.0 * n));
            d.xy = ngSpin(d.xy, sway * 0.9 * sin(0.27 * t + 5.0 * n));
            float half_ = size * mix(0.15, 0.25, own);
            vec3 e = abs(d) - half_;
            float off = length(max(e, 0.0)) + min(max(e.x, max(e.y, e.z)), 0.0);
            float rim = ngLine(off, 1.1 * wide);
            float body = smoothstep(0.02, -0.04, off) * (0.30 + 0.55 * fill);
            float halo = 0.30 * exp(-max(off, 0.0) / (0.07 + 0.10 * lit));
            float v = (max(rim, body) + halo) * there;
            vfxAddLight(sum, v, vfxLoop01(0.381966 * n * 1.7 + 0.25 * d.y / half_ * 0.5 + 0.05 * t));
            white = max(white, 0.38 * rim * rim * wall);
        }
    }
    else if(mode == 3)
    {
        const float kMoves = 9.0;
        float clock = 0.52 * t;
        float round_ = floor(clock / (2.0 * kMoves));
        float k = clock - round_ * 2.0 * kMoves;
        float step_ = floor(k);
        float part = smoothstep(0.0, 1.0, k - step_);
        bool back = step_ >= kMoves;
        float n = back ? 2.0 * kMoves - 1.0 - step_ : step_;
        if(back) part = 1.0 - part;
        vec3 c = (at - 0.5) * 1.998;
        float on;
        float moving = 0.0;
        /* Undo the turns, the last one first; then every sticker is back on its own side. */
        KEEP_LOOP for(int i = 0; i < int(kMoves); ++i)
        {
            float m = n - float(i);
            if(m < -0.5) break;
            c = ngTwist(c, ngMove(m, round_), i == 0 ? part : 1.0, on);
            if(i == 0) moving = on;
        }
        vec3 a = abs(c);
        float first = a.x > a.y ? (a.x > a.z ? 0.0 : 2.0) : (a.y > a.z ? 1.0 : 2.0);
        vec2 place = first < 0.5 ? c.yz : (first < 1.5 ? c.zx : c.xy);
        float back_side = (first < 0.5 ? c.x : (first < 1.5 ? c.y : c.z)) < 0.0 ? 1.0 : 0.0;
        place /= max(max(a.x, max(a.y, a.z)), 0.25);
        vec2 cell = clamp((place + 1.0) * 1.5, 0.0, 2.999);
        vec2 in_ = abs(fract(cell) - 0.5);
        /* Only between the stickers: the corners of the room stay lit, strips like to be there. */
        vec2 cut = abs(abs(place) - 1.0 / 3.0) * 1.5;
        float seam = min(cut.x, cut.y);
        float w = clamp(2.4 * wide, 0.10, 0.26);
        float sticker = smoothstep(0.25 * w, 1.3 * w, seam);
        float turn_ = moving * sin(3.14159265 * clamp(part, 0.0, 1.0));
        float shine = 0.75 + 0.35 * sin(1.1 * t + 2.0 * floor(cell.x) + 3.1 * floor(cell.y) + first);
        float v = sticker * (0.42 + 0.22 * shine + 0.40 * turn_) + 0.10 * fill;
        float hue = (first * 2.0 + back_side) / 5.0;
        vfxAddLight(sum, v * there, clamp(hue + 0.14 * (in_.x + in_.y - 0.5) + 0.12 * (drift - 0.5), 0.0, 1.0));
        white = 0.22 * sticker * turn_ * wall;
    }
    else if(mode == 4)
    {
        vec3 s = u_shape.xyz * box;
        vec3 l = (at - 0.5) * s;
        vec3 from = (ngWalk(0.0, 0.7 * t, vec3(0.5 + 0.35 * sin(0.21 * t), 0.35, 0.5 + 0.35 * cos(0.17 * t)), 0.6 * aim) - 0.5) * u_shape.xyz;
        vec3 to = q - from;
        float dist = length(to) + 1e-3;
        /* Two waves on their way out, one behind the other. */
        float wave = 0.0;
        KEEP_LOOP for(int i = 0; i < 2; ++i)
        {
            float u = fract(0.17 * t + 0.5 * float(i));
            wave += ngLine(dist - 1.7 * u, 0.16 + 0.10 * u) * smoothstep(0.0, 0.10, u) * smoothstep(1.0, 0.70, u);
        }
        vec3 bend = to / dist * wave * 0.10 * sway;
        bend += 0.09 * sway * vec3(sin(2.6 * l.y + 0.50 * t), sin(2.9 * l.z + 0.43 * t), sin(2.4 * l.x - 0.47 * t));
        float cell = max(s.x, max(s.y, s.z)) / (many * 0.42 + 0.8);
        vec3 g = (l + bend) / cell + vec3(0.5, 0.5, 0.5 + 0.10 * t);
        vec3 off = (0.5 - abs(fract(g) - 0.5)) * cell;
        /* A wall shows the lines that cross it, not the one that lies flat on it. */
        vec3 flat_ = 1.0 - 0.96 * exp(-to_wall * 9.0);
        vec3 line = vec3(ngLine(off.x, wide), ngLine(off.y, wide), ngLine(off.z, wide)) * flat_;
        float net = max(line.x, max(line.y, line.z));
        float knot = max(line.x * line.y, max(line.y * line.z, line.z * line.x));
        float v = net * (0.42 + 1.0 * wave) + 0.45 * knot + fill * (0.06 + 0.42 * wave);
        vfxAddLight(sum, v * there, vfxLoop01(0.75 * dist - 0.16 * t + 0.35 * wave));
        white = max(0.45 * knot * (0.4 + 0.6 * wave), 0.35 * net * wave) * wall;
    }
    else if(mode == 5)
    {
        const float kWait = 4.6; /* a row is full this long after its first block */
        float off;
        float round_ = 2.0 * (u_shape.x + u_shape.z);
        float columns = max(floor(many * 2.6 / size + 0.5), 6.0);
        float s = vfxAlongWalls(at, off) / round_ * columns;
        float c = floor(s);
        float across = fract(s);
        c = mod(c, columns);
        float rows = clamp(floor(8.0 / size + 0.5), 4.0, 14.0);
        float y = at.y * rows;
        float clock = 0.40 * t + 40.0;
        float gone = floor(clock - kWait);
        float f = clock - kWait - gone;
        float sink = smoothstep(0.55, 1.0, f);          /* the lowest row has cleared, the rest comes down */
        float hold = ngRand(c, 0.0, 41.0) * 3.4;
        float soft = clamp(0.9 * wide * columns / round_ + 0.05, 0.06, 0.24);
        float sides = smoothstep(0.0, soft, across) * smoothstep(1.0, 1.0 - soft, across);
        KEEP_LOOP for(int i = 0; i < 9; ++i)
        {
            float k = gone + float(i);
            float lands = k + hold + 0.95 * ngRand(c, k, 42.0);
            float early = lands - clock;
            float base = float(i) - sink + max(early, 0.0) * 1.5 * rows;
            float up = y - base;
            float height = i == 0 ? 1.0 - sink : 1.0;
            if(up < -0.3 || up > height + 2.5) continue;
            float body = sides * smoothstep(0.0, 1.2 * soft, up) * smoothstep(height, height - 1.2 * soft, up);
            float core = ngLine(across - 0.5, 0.30) * ngLine(up - 0.5 * height, 0.32);
            float full = i == 0 ? smoothstep(0.0, 0.40, f) * (1.0 - sink) : 0.0;
            float hit = early < 0.0 ? exp(early * 3.5) : 0.0;
            float falls = early > 0.0 ? 1.0 : 0.0;
            /* A streak of light above a block that is still falling. */
            float streak = falls * sides * 0.35 * smoothstep(0.8, 1.0, up) * exp(-max(up - 1.0, 0.0) * 1.3);
            float v = body * (0.48 + 0.34 * fill * (1.0 - core) + 0.30 * falls + 0.30 * hit + 0.28 * full) + streak;
            vfxAddLight(sum, v * there, vfxLoop01(2.0 * ngRand(floor(c * 0.5), k, 43.0) + 0.10 * up));
            white = max(white, body * (0.30 * full + 0.25 * hit * core) * wall);
        }
        vfxAddLight(sum, 0.05 * fill * there, vfxLoop01(0.4 * at.y + 0.05 * t));
    }
    else
    {
        float off;
        float round_ = 2.0 * (u_shape.x + u_shape.z);
        vec2 cells = vec2(floor(16.0 / size + 0.5), max(floor(4.0 / size + 0.5), 2.0));
        vec2 unit_ = vec2(round_ / cells.x, u_shape.y * box.y / cells.y);
        vec2 g = vec2(vfxAlongWalls(at, off) / round_ * cells.x, at.y * cells.y);
        vec2 to = abs(fract(g + 0.5) - 0.5) * unit_;
        float net = max(ngLine(to.x, wide), ngLine(to.y, wide));
        vfxAddLight(sum, (0.16 * net + 0.05) * fill * 1.6 * there, vfxLoop01(0.5 * at.y + 0.3 * drift + 0.04 * t));
        float keep = 0.12 + 1.8 * trail;
        KEEP_LOOP for(int i = 0; i < int(many); ++i)
        {
            float who = float(i);
            float now = t * (0.58 + 0.26 * ngRand(who, 0.0, 24.0)) + 9.0 * ngRand(who, 0.0, 25.0) + 6.0;
            float n0 = floor(now);
            float v = 0.0;
            float head = 0.0;
            KEEP_LOOP for(int j = 0; j < 4; ++j)
            {
                /* One step: along to the next corner, then up or down. */
                float n = n0 - float(j);
                vec2 a = ngCorner(who, n, cells);
                vec2 b = ngCorner(who, n + 1.0, cells);
                float x_long = abs(b.x - a.x) * unit_.x;
                float y_long = abs(b.y - a.y) * unit_.y;
                float whole = max(x_long + y_long, 1e-3);
                float x = mod(g.x - a.x + 0.5 * cells.x, cells.x) - 0.5 * cells.x;
                float px = clamp(x / (b.x - a.x), 0.0, 1.0);
                float dx = length(vec2((x - px * (b.x - a.x)) * unit_.x, (g.y - a.y) * unit_.y));
                float rx = mod(g.x - b.x + 0.5 * cells.x, cells.x) - 0.5 * cells.x;
                float py = y_long > 0.0 ? clamp((g.y - a.y) / (b.y - a.y), 0.0, 1.0) : 0.0;
                float dy = y_long > 0.0 ? length(vec2(rx * unit_.x, (g.y - mix(a.y, b.y, py)) * unit_.y)) : 9.0;
                float age_x = now - n - px * x_long / whole;
                float age_y = now - n - (x_long + py * y_long) / whole;
                float w = 1.25 * wide;
                float lx = ngLine(dx, w) * smoothstep(-0.05, 0.03, age_x) * exp(-max(age_x, 0.0) / keep);
                float ly = ngLine(dy, w) * smoothstep(-0.05, 0.03, age_y) * exp(-max(age_y, 0.0) / keep);
                v = max(v, max(lx, ly));
            }
            head = smoothstep(0.75, 1.0, v);
            vfxAddLight(sum, 1.35 * v * there, vfxLoop01(0.381966 * who * 1.7 + 0.5 * (1.0 - v) + 0.04 * t));
            white = max(white, 0.55 * head * wall);
        }
    }

    float big = 1.10 * sum.x;
    float wash = 0.13 * lit * wall * (0.3 + 1.2 * drift);
    float light = big + wash;
    float tone = (big * vfxLightHue(sum) + wash * vfxLoop01(drift * 2.0 + 0.05 * t)) / max(light, 1e-4);
    tone = 0.5 + (tone - 0.5) * 1.15 + 0.15 * (drift - 0.5);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(white * min(big, 1.0), 0.0, 0.80), 1.0);
}
