# Name
name: Traveling Light
class: TravelingLight
category: Volume
description: Light on the move all round you - comets, racing light trails, a snake of light, searchlights, a scanner, a lighthouse, waves and wipes, a marquee and sliding panes of colour
resolution: 48
speed: 40
particles: 6144
global: speed brightness frequency size fps color surface path@mode:0,1,4,8,9 plane@mode:6 bands
pattern_label: Style:
pattern_key: mode
pattern: Comet | One big comet that swoops round you and past your lights, with a tail of sparks.
pattern: Chase (multi) | Four comets that hunt each other round the room.
pattern: Light trails | Like a road at night: streaks of light that race past you on all sides.
pattern: ZigZag (snake) | Snakes of light that run through the room and turn sharp corners.
pattern: KITT Scanner | An eye that sweeps there and back and drags its glow behind it.
pattern: Crossing Beams | Three searchlights that sweep over your walls and cross.
pattern: Rotating Beam | A lighthouse in the middle of the room.
pattern: Wave Fronts | Waves of light that roll out one after another, or a clean wipe from one colour to the next.
pattern: Marquee (band) | Simple bands of light that march round after each other.
pattern: Moving Panes | Simple panes of colour that slide past each other.
slider: aim 0 100 60 unit pct @mode:0,1,2,3,5 | Near your lights: | How closely it goes past your lights (0 = anywhere in the room)
slider: tail 0 100 50 unit pct @mode:0,1,2,3,4,6 | Tail: | How long the tail behind each light is
slider: sparks 0 100 60 unit pct @mode:0,1,4 | Sparks: | How many sparks it leaves behind
slider: glow 0 100 55 unit pct @mode:5,6 | Beam in the air: | How much of the beam you see on its way to the wall
combo: travel_way 0 @mode:0,1,3,5,6,7,8,9 | Direction: | Which way the light goes
option: As made
option: The other way
option: Back and forth | One way, and then back again.
combo: race 0 @mode:2 | Direction:
option: Past you
option: Side to side
option: Up and down
combo: front_shape 0 @mode:7 | Front shape:
option: Circles
option: Squares
option: Lines
option: Diagonal
option: Wipe across
option: Wipe up and down
option: Round your walls
option: Floor to ceiling
option: Front to back
option: Corner to corner
slider: front_thickness 8 100 38 @mode:7 | Front thickness:
slider: num_divisions 2 16 5 @mode:8,9 | How many: | How many bands or panes there are
slider: room_light 0 100 55 unit pct @mode:0,1,2,3,4,5,6,7,8 | Room light: | How strongly it lights the rest of your walls and things
param: pattern
param: motion_clock
param: size_star
param: freq_n
param: path_axis
param: plane
param: unit aim
param: unit tail
param: unit sparks
param: unit glow
param: combo front_shape
param: cent front_thickness
param: unit room_light
param: combo race
param: raw num_divisions
param: combo travel_way
colors: 1D4ED8 38BDF8 FDE68A FB923C E11D48
finish: light

# Effect
const float kTurn = 6.2831853;

int tlMode() { return int(clamp(u_params[0], 0.0, 9.0) + 0.5); }
int tlAxis() { return int(clamp(u_params[4], 0.0, 2.0) + 0.5); }
float tlTime() { return u_params[1] * mix(1.3, 2.6, clamp(u_params[3], 0.0, 1.0)); }
int tlWayGo() { return int(clamp(u_params[15], 0.0, 2.0) + 0.5); }
/* How far something has come: on and on, the other way, or there and back over `far` each side. */
float tlRun(float s, float far)
{
    int go = tlWayGo();
    return go == 0 ? s : (go == 1 ? -s : far * sin(s / far));
}
float tlSize() { return clamp(u_params[2], 0.35, 2.5); }
float tlTail() { return clamp(u_params[7], 0.0, 1.0); }
float tlRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }
float tlAlong(vec3 p, int ax) { return ax == 0 ? p.x : (ax == 1 ? p.y : p.z); }
vec3 tlPlace(float along, vec2 side, int ax)
{
    return ax == 0 ? vec3(along, side) : (ax == 1 ? vec3(side.x, along, side.y) : vec3(side, along));
}

/* Places the comets fly through: a loop round the room, drawn to the lights that are near it. */
vec3 tlWay(float j)
{
    float turn = j * 1.35;
    float lift = 0.5 + 0.38 * sin(j * 2.2 + 0.7);
    vec2 loop_ = 0.5 + 0.41 * vec2(cos(turn), sin(turn));
    int ax = tlAxis();
    vec3 at = ax == 0 ? vec3(loop_.x, lift, loop_.y) : (ax == 1 ? vec3(loop_, lift) : vec3(lift, loop_));
    if(u_light_count <= 0) return at;
    vec3 best = at;
    float least = 9.0;
    KEEP_LOOP for(int i = 0; i < 4; ++i)
    {
        vec3 light = vfxLightPlace(tlRand(j, 3.0 + float(i)));
        float far = length((light - at) * u_shape.xyz);
        if(far < least) { least = far; best = light; }
    }
    return mix(at, best, clamp(u_params[6], 0.0, 1.0) * 0.92);
}
vec3 tlPath(float s)
{
    float j = floor(s);
    float f = s - j;
    vec3 a = tlWay(j - 1.0);
    vec3 b = tlWay(j);
    vec3 c = tlWay(j + 1.0);
    vec3 d = tlWay(j + 2.0);
    vec3 at = b + 0.5 * f * (c - a + f * (2.0 * a - 5.0 * b + 4.0 * c - d + f * (3.0 * (b - c) + d - a)));
    return clamp(at, 0.01, 0.99);
}

/* Corners the snake turns at: only one of x, y and z changes from one to the next. */
vec3 tlCorner(float j, float salt)
{
    vec3 turn = floor((vec3(j) + vec3(2.0, 1.0, 0.0)) / 3.0);
    vec3 at;
    for(int k = 0; k < 3; ++k)
    {
        float m = turn[k] + salt;
        float r = tlRand(m, 11.0 + float(k));
        /* Along the walls, so that it runs over them. */
        at[k] = r < 0.5 ? 0.04 + 0.44 * r : 0.96 - 0.44 * (r - 0.5);
        if(u_light_count > 0 && tlRand(m, 10.0) < clamp(u_params[6], 0.0, 1.0)) at[k] = clamp(vfxLightPlace(tlRand(m, 9.0))[k], 0.01, 0.99);
    }
    return at;
}

/* Light of particle a..b on its way through the room. */
void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = tlMode();
    if(mode > 4) return;
    float t = tlTime();
    float many = clamp(u_params[8], 0.0, 1.0);
    float size = sqrt(tlSize());
    float n = float(i);
    float r = tlRand(n, 40.0);
    vec3 way = vec3(tlRand(n, 41.0), tlRand(n, 42.0), tlRand(n, 43.0)) * 2.0 - 1.0;

    if(mode < 2)
    {
        float comets = mode == 0 ? 1.0 : 4.0;
        float which = mod(n, comets);
        float order = floor(n / comets) / (6144.0 / comets);
        /* The first ones are the glowing tail itself, the rest are sparks that fall off it. */
        bool spark = order > 0.4;
        if(spark && order > 0.4 + 0.6 * many) return;
        float tail = (mode == 0 ? 2.8 : 1.15) * mix(0.35, 1.5, tlTail());
        float s = t * (mode == 0 ? 1.35 : 0.95) - which * 1.25 + 200.0;
        float u = spark ? fract(r + s / tail) : r * r;
        vec3 at = tlPath(tlRun(s - u * tail, 6.0)) * u_shape.xyz;
        at += way * (spark ? 0.03 + 0.22 * u : 0.010 + 0.040 * u) * size;
        if(spark) at.y -= 0.12 * u * u;
        a = vec4(clamp(at / u_shape.xyz, 0.0, 1.0), (spark ? 0.015 : mix(0.060, 0.020, sqrt(u))) * size);
        float fade = (1.0 - u) * (1.0 - u);
        float shade = 0.27 * which + 0.95 * u + 0.10 * way.x + 0.12 * t;
        b = vec4((spark ? 0.8 : 0.42) * fade * (mode == 0 ? 1.0 : 1.4), vfxLoop01(shade), spark ? 0.30 : 0.75 * pow(1.0 - u, 9.0), 0.0);
        return;
    }
    if(mode == 2)
    {
        if(n >= 960.0) return;
        /* Lanes run along the walls, the floor and the ceiling. Left goes one way, right the other. Each
           streak is a chain of pieces that get weaker toward its end. */
        const float lanes = 40.0;
        const float pieces = 12.0;
        int ax = u_params[13] < 0.5 ? 2 : (u_params[13] < 1.5 ? 0 : 1);
        float lane = mod(n, lanes);
        float piece = mod(floor(n / lanes), pieces);
        float beat = 0.36 * mix(0.70, 1.30, tlRand(lane, 21.0));
        float clock = t * beat + 0.5 * floor(n / (lanes * pieces)) + tlRand(lane, 22.0);
        float key = lane + 47.0 * mod(floor(clock), 83.0);
        float turn = kTurn * (lane + 0.8 * tlRand(key, 23.0)) / lanes;
        vec2 side = vec2(cos(turn), sin(turn));
        side = 0.5 + 0.47 * side / max(abs(side.x), abs(side.y));
        if(u_light_count > 0 && tlRand(key, 24.0) < 0.8 * clamp(u_params[6], 0.0, 1.0))
        {
            vec3 light = vfxLightPlace(tlRand(key, 25.0));
            side = ax == 0 ? light.yz : (ax == 1 ? light.xz : light.xy);
        }
        float goes = (ax == 0 ? side.y : side.x) < 0.5 ? 1.0 : -1.0;
        float whole = mix(0.12, 0.95, tlTail()) * mix(0.7, 1.2, tlRand(key, 27.0));
        float head = fract(clock) * (1.05 + whole) - piece / pieces * whole;
        float back = head - whole / pieces;
        float head01 = clamp(head, 0.0, 1.0);
        float back01 = clamp(back, 0.0, 1.0);
        if(head01 - back01 < 0.002) return;
        float fade = 1.0 - piece / pieces;
        a = vec4(tlPlace(goes > 0.0 ? head01 : 1.0 - head01, side, ax), mix(0.022, 0.036, fade) * size);
        c = vec4(tlPlace(goes > 0.0 ? back01 : 1.0 - back01, side, ax), 1.0);
        float shade = (goes > 0.0 ? 0.04 : 0.98) + goes * (0.45 * tlRand(key, 26.0) + 0.25 * (1.0 - fade)) + 0.04 * t;
        b = vec4(1.9 * pow(fade, 1.6), vfxLoop01(shade), piece < 1.0 ? 0.7 : 0.15 * fade, 0.0);
        return;
    }
    if(mode == 3)
    {
        float which = mod(n, 3.0);
        float tail = mix(1.0, 5.0, tlTail());
        float u = floor(n / 3.0) / 2048.0;
        float s = tlRun(t * 1.75 + 300.0 + which * 0.37 - u * tail, 9.0);
        float j = floor(s);
        float f = s - j;
        vec3 at = mix(tlCorner(j, 50.0 * which), tlCorner(j + 1.0, 50.0 * which), f) * u_shape.xyz + way * 0.016 * size;
        a = vec4(clamp(at / u_shape.xyz, 0.0, 1.0), mix(0.034, 0.018, u) * size);
        b = vec4(0.60 * pow(1.0 - u, 1.3), vfxLoop01(0.34 * which + 0.75 * u + 0.08 * t), 0.75 * pow(1.0 - u, 24.0), 0.0);
        return;
    }
    /* Sparks that hang in the air where the scanner went by. */
    if(n > 2600.0 * many) return;
    int ax = tlAxis();
    const float life = 1.3;
    float clock = r + t / life;
    float u = fract(clock);
    float key = n + 31.0 * mod(floor(clock), 89.0);
    float head = 0.5 - 0.5 * cos((t - u * life) * 0.22 * kTurn);
    vec3 at = tlPlace(head, vec2(tlRand(key, 45.0), tlRand(key, 46.0)), ax) + way * 0.06 * u;
    at.y -= 0.05 * u * u;
    a = vec4(clamp(at, 0.0, 1.0), 0.018 * size);
    b = vec4(1.4 * (1.0 - u) * (1.0 - u) * smoothstep(0.0, 0.05, u), vfxLoop01(0.8 * (at.x + at.y + at.z) + 0.10 * t + 0.4 * u), 0.5 * (1.0 - u), 0.0);
}

/* A glow with a thin hot line in it. */
float tlBeam(float d, float wide, out float hot)
{
    float x = d / max(wide, 0.02);
    hot = exp(-6.0 * x * x);
    return 0.62 * exp(-1.4 * x * x) + 0.38 * hot + 0.10 * exp(-0.9 * abs(x));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = tlMode();
    int ax = tlAxis();
    float size = tlSize();
    float air = clamp(u_params[9], 0.0, 1.0);
    float lit = clamp(u_params[12], 0.0, 1.0);
    float t = tlTime();
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 off = abs(p01 - 0.5);
    vec3 to_wall = (0.5 - off) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));

    float v = 0.0;
    float hot = 0.0;
    float place = 0.5;
    float rest = 0.0;   /* light it throws on everything else */
    if(mode == 4)
    {
        float along = tlAlong(p01, ax);
        float beat = t * 0.22 * kTurn;
        float head = 0.5 - 0.5 * cos(beat);
        float goes = sin(beat);
        float wide = 0.10 * size;
        v = tlBeam(head - along, wide, hot);
        /* The glow it drags behind. It shrinks at the ends, where the eye turns round. */
        float behind = (head - along) * sign(goes);
        float drag = 0.65 * abs(goes) * smoothstep(0.0, 0.03, behind) * exp(-behind / mix(0.04, 0.42, tlTail()));
        v = max(v, drag);
        v *= 0.75 + 0.5 * vfxNoise3(q * 5.0 + t * 0.6);
        place = 0.8 * (p01.x + p01.y + p01.z - along) + 0.10 * t + 0.7 * abs(behind);
        rest = 0.08;
    }
    else if(mode == 5)
    {
        float wide = 0.105 * size;
        vec3 sum = vec3(0.0);
        KEEP_LOOP for(int i = 0; i < 3; ++i)
        {
            float n = float(i);
            /* A lamp on the floor in the middle, that throws its light at a place that wanders over your walls. */
            float turn = kTurn * n / 3.0 + 0.4;
            vec3 from = vec3(0.16 * cos(turn), -0.46 * u_shape.y, 0.16 * sin(turn));
            vec3 aim = (tlPath(tlRun(t * 0.46, 3.0) + 100.0 + 1.551 * n) - 0.5) * u_shape.xyz;
            vec3 way = normalize(aim - from + vec3(0.0, 0.02, 0.0));
            vec3 to = q - from;
            float run = dot(to, way);
            float cone = (0.3 + 1.1 * max(run, 0.0)) * wide;
            float h;
            float beam = tlBeam(length(to - way * run), cone, h) * smoothstep(-0.02, 0.12, run);
            beam *= mix(0.55 * air * (0.6 + 0.8 * vfxNoise3(q * 6.0 - way * t * 0.5)), 1.9, wall);
            hot = max(hot, h * beam);
            vfxAddLight(sum, beam, vfxLoop01(0.50 * n - 0.05 + 0.18 * run + 0.04 * t));
        }
        v = sum.x;
        place = mix(0.3 + 0.5 * p01.x + 0.3 * p01.y + 0.05 * t, vfxLightHue(sum), clamp(sum.x * 6.0, 0.0, 1.0));
        rest = 0.17;
    }
    else if(mode == 6)
    {
        int plane = int(clamp(u_params[5], 0.0, 2.0) + 0.5);
        vec2 flat_ = plane == 0 ? q.xz : (plane == 1 ? q.yx : q.yz);
        float depth = plane == 0 ? q.y : (plane == 1 ? q.z : q.x);
        float out_ = length(flat_);
        float behind = fract(tlRun(t * 0.20, 0.5) - atan(flat_.y, flat_.x) / kTurn + 0.5) - 0.5;
        /* The glow is on the side it comes from, and shrinks where the beam turns back. */
        float goes = tlWayGo() == 0 ? 1.0 : (tlWayGo() == 1 ? -1.0 : cos(t * 0.40));
        behind *= goes < 0.0 ? -1.0 : 1.0;
        v = tlBeam(behind, 0.045 * size, hot);
        v = max(v, 0.60 * abs(goes) * smoothstep(0.0, 0.01, behind) * exp(-behind / mix(0.03, 0.26, tlTail())));
        v *= (0.75 + 0.5 * vfxNoise3(q * 6.0 + t * 0.4)) * smoothstep(0.0, 0.10, out_) * mix(0.25 + 0.75 * air, 1.0, wall);
        place = 0.9 * out_ + 0.6 * depth + 0.10 * t + 0.9 * max(behind, 0.0) * abs(goes);
        rest = 0.08;
    }
    else if(mode == 7)
    {
        int shape = int(clamp(u_params[10], 0.0, 9.0) + 0.5);
        /* Round waves are domes that spread over the floor, up the walls and over the ceiling. */
        float pos = shape == 0 ? length(vec3(q.x, 0.8 * (q.y + 0.5 * u_shape.y), q.z)) / (0.65 * length(u_shape.xyz))
                  : (shape == 1 ? max(abs(q.x), abs(q.z)) / (0.5 * max(u_shape.x, u_shape.z)) * 0.8 + 0.2 * p01.y
                  : (shape == 2 ? p01.x : 0.5 * (p01.x + p01.z)));
        pos += 0.05 * (vfxNoise3(q * 3.0 + t * 0.3) - 0.5);
        pos /= sqrt(size);
        float hue;
        float crests = floor(1.5 + 2.0 * clamp(u_params[3], 0.0, 1.0));
        if(shape > 5)
        {
            int layout_id = shape == 6 ? 1 : (shape == 7 ? 3 : (shape == 8 ? 4 : 6));
            vec3 run = vfxRun(layout_id, p01, crests * (shape == 7 ? 1.0 : 0.6) / sqrt(size), 0.8);
            pos = run.x / crests;
            hue = run.y;
        }
        else hue = 0.8 * pos;
        float wave = fract(tlWayGo() == 1 ? t * 0.42 + pos * crests : tlRun(t * 0.42, 1.6) - pos * crests);
        /* A steep face and a long back, like a wave in the sea. */
        float wide = mix(0.10, 0.75, clamp(u_params[11], 0.0, 1.0)) * sqrt(size);
        float face = smoothstep(0.0, 0.10, wave);
        hot = face * exp(-pow((wave - 0.08) / 0.07, 2.0));
        v = max(0.9 * face * exp(-3.0 * max(wave - 0.10, 0.0) / wide) * smoothstep(1.0, 0.85, wave), hot);
        place = hue + 0.4 * p01.y + 0.10 * t + 0.6 * wave;
        rest = 0.08;
        if(shape == 4 || shape == 5)
        {
            /* One colour rolls over the last one, then the next one rolls back. */
            float clock = 0.16 * t + 100.0;
            float turn_ = floor(clock);
            float at = shape == 4 ? p01.x : p01.y;
            if((mod(turn_, 2.0) > 0.5) != (tlWayGo() == 1)) at = 1.0 - at;
            float soft = 0.03 + 0.22 * clamp(u_params[11], 0.0, 1.0) * sqrt(size);
            float ahead = mix(-1.5 * soft, 1.0 + 1.5 * soft, smoothstep(0.0, 1.0, clock - turn_)) - at;
            float done = smoothstep(-soft, soft, ahead);
            float line = exp(-pow(ahead / soft, 2.0));
            v = 0.42 + 0.50 * line;
            hot = 0.45 * line * line;
            place = 0.381966 * (mod(turn_, 144.0) + done);
        }
    }
    else if(mode == 8)
    {
        float many = clamp(u_params[14], 2.0, 16.0);
        float run = tlAlong(p01, ax) * many - tlRun(0.40 * t, 1.6);
        float band = floor(run);
        float x = abs(run - band - 0.5);
        float half_ = clamp(0.27 * sqrt(size), 0.12, 0.40);
        float soft = 0.05 + 0.5 * min(u_light_gap, 0.12) * many;
        v = 0.85 * smoothstep(half_ + soft, half_ - soft, x);
        hot = 0.5 * exp(-pow(x / (0.45 * half_), 2.0));
        place = 0.381966 * mod(band, 144.0) + 0.08 * p01.y;
        rest = 0.10;
    }
    else if(mode == 9)
    {
        float many = floor(clamp(u_params[14], 2.0, 16.0) + 0.5);
        float run = tlAlong(p01, ax) * many;
        float pane = clamp(floor(run), 0.0, many - 1.0);
        float goes = mod(pane, 2.0) < 0.5 ? 1.0 : -1.0;
        vec3 side = tlPlace(0.0, vec2(1.0, ax == 1 ? 1.0 : 0.6), ax);
        float across = dot(p01 - 0.5, side) / sqrt(size);
        float slide = across * 0.8 + goes * tlRun(0.24 * t, 0.7) + 0.29 * pane;
        float rim = min(run - pane, pane + 1.0 - run);
        float soft = 0.06 + 0.5 * min(u_light_gap, 0.12) * many;
        /* Each pane is lit like glass: brighter at one end, a thin dark seam to the next. */
        float roll = 0.5 + 0.5 * cos(kTurn * slide);
        v = (0.30 + 0.50 * roll) * mix(0.35, 1.0, smoothstep(0.0, soft, rim));
        hot = 0.25 * pow(roll, 8.0);
        place = slide;
    }
    float tone = vfxLoop01(place);
    float spill = rest * lit * wall * (1.0 - clamp(v, 0.0, 1.0));

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float edge = wall * smoothstep(0.38, 0.48, max(off.x, max(off.y, off.z)));
    if(mode < 4 && edge > 0.01)
    {
        /* What flies through the middle of the room shows on the lights behind it. */
        KEEP_LOOP for(int i = 1; i < 6; ++i)
        {
            vec3 seen = particlesAt(mix(p01, vec3(0.5), float(i) * 0.10));
            seen.x *= edge * (0.75 - 0.12 * float(i)) * (0.2 + 0.8 * lit);
            seen.z *= 0.4;
            if(seen.x > dots.x) dots = seen;
        }
    }
    float own = 1.9 * dots.x;
    float glow = 4.0 * far.x;
    glow = (mode == 0 || mode == 3 ? 0.56 : 0.34) * glow / (0.9 + glow) * lit * mix(0.04, 1.0, wall);
    float light = v + spill + own + glow;
    tone = ((v + spill) * tone + own * dots.y + glow * far.y) / max(light, 1e-4);
    /* Lights that mix end up in the middle of the colours; this keeps both ends in play. */
    float lean = vfxNoise3(q * 1.6 + vec3(0.0, 9.0, t * 0.12));
    tone = 0.46 + (tone - 0.5) * 1.55 + 0.70 * (lean - 0.52) * (mode < 4 ? 1.0 : 0.5);
    float white = max(0.75 * hot * clamp(v, 0.0, 1.0), dots.z * clamp(own, 0.0, 1.0));
    out_color = vec4(1.0 - exp(-1.7 * light), clamp(tone, 0.0, 1.0), clamp(0.7 * white, 0.0, 0.8), 1.0);
}
