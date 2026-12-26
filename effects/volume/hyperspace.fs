# Name
name: Hyperspace
class: Hyperspace
category: Volume
description: Stars drift past, stretch into lines and you jump: a tunnel of light rushes out of the point ahead and past you along every wall
resolution: 44
speed: 40
global: speed brightness frequency detail size fps color surface bands thickness
pattern_label: Mode:
pattern_key: mode
pattern: Jump to light speed
pattern: Hyperspace tunnel
pattern: Star flight
slider: jumps 0 100 50 unit pct @mode:0 | Jumps: | How often you jump (0 = long flights, 100 = one after the other)
slider: streaks 0 100 65 unit pct | Stars: | How many stars and streaks fly past
slider: tunnel 0 100 65 unit pct @mode:0,1 | Tunnel: | How strongly the walls of the tunnel glow (0 = streaks only)
slider: twist 0 100 35 unit pct @mode:0,1 | Twist: | How much the tunnel turns round you
slider: ahead 0 100 50 unit pct | Light ahead: | How bright the point is that you fly towards
slider: aim 0 100 50 unit pct | Near your lights: | How many stars fly right through your lights (0 = none on purpose)
slider: room_light 0 100 30 unit pct | Room light: | How strongly the flight lights your walls and things
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: gthickness
param: unit jumps
param: unit streaks
param: unit tunnel
param: unit twist
param: unit ahead
param: unit aim
param: unit room_light
colors: 0A1A8A 1F4DFF 3F8CFF 78BEFF BCE2FF
finish: light

# Effect
/* Everything flies out of one point in the front wall. A place is known by the way it lies from there (its lane)
   and how far off it is: along a lane, stars come out towards you. That fills a flat wall of lights, a keyboard
   and a whole room alike. Measured in true proportions. */
const float kTau = 6.2831853;

/* Smooth way from 0 to 1 and what it adds up to on the way. */
float hyRamp(float x) { x = clamp(x, 0.0, 1.0); return x * x * (3.0 - 2.0 * x); }
float hyRampSum(float x)
{
    float in01 = clamp(x, 0.0, 1.0);
    return in01 * in01 * in01 * (1.0 - 0.5 * in01) + max(x - 1.0, 0.0);
}

struct Flight
{
    float far;   /* how far we have flown */
    float warp;  /* 0 among the stars, 1 in hyperspace */
    float burst; /* the moment of the jump */
};

Flight hyFlight()
{
    const float kSlow = 0.16;
    const float kFast = 0.95;
    float t = u_params[0] * 3.0;
    int mode = int(u_params[1] + 0.5);
    if(mode == 1) return Flight(t * kFast, 1.0, 0.0);
    if(mode == 2) return Flight(t * kSlow * 2.5, 0.0, 0.0);
    float calm = mix(14.0, 2.5, clamp(u_params[5], 0.0, 1.0)); /* among the stars */
    const float kUp = 2.2;
    const float kIn = 9.0;
    const float kDown = 1.8;
    float cycle = calm + kUp + kIn + kDown;
    float at = t + calm * 0.6;
    float s = fract(at / cycle) * cycle;
    float up = (s - calm) / kUp;
    float down = (s - calm - kUp - kIn) / kDown;
    float fast = kUp * hyRampSum(up) - kDown * hyRampSum(down);
    float whole = kUp * 0.5 + kIn + kDown * 0.5;
    float far = t * kSlow + (kFast - kSlow) * (floor(at / cycle) * whole + fast);
    float since = s - calm - kUp * 0.75;
    float burst = smoothstep(0.0, 0.5, since) * exp(-max(since - 0.5, 0.0) * 1.5);
    return Flight(far, hyRamp(up) - hyRamp(down), burst);
}

/* Which lane a direction is in: a cube round the point ahead, each side cut into cells. xy = place in the cell
   (0..1), zw = the cell. */
vec4 hyLane(vec3 way, float cells)
{
    vec3 size = abs(way);
    float side = 0.0;
    vec2 uv;
    if(size.z >= size.x && size.z >= size.y) { uv = way.xy / size.z; side = way.z > 0.0 ? 1.0 : 2.0; }
    else if(size.x >= size.y) { uv = way.zy / size.x; side = way.x > 0.0 ? 3.0 : 4.0; }
    else { uv = way.xz / size.y; side = way.y > 0.0 ? 5.0 : 6.0; }
    vec2 at = (uv * 0.5 + 0.5) * cells;
    vec2 cell = min(floor(at), vec2(cells - 1.0));
    return vec4(at - cell, cell + side * 37.0);
}

/* One set of stars. x = light, y = place on the colours, z = how white hot. */
vec3 hyStars(vec3 way, float away, Flight f, float cells, float many, float wide, float salt)
{
    vec4 lane = hyLane(way, cells);
    float who = vfxHash21(lane.zw + salt);
    /* Along the lane: further out they pass quicker, as things do when they come close. */
    float along = 1.5 * log2(away + 0.10) - f.far * mix(0.75, 1.30, who) + 7.0 * who;
    float trip = floor(along);
    float seed = who * 91.0 + trip * 3.7 + salt;
    if(vfxHash11(seed) > many) return vec3(0.0);
    vec2 star = mix(vec2(0.32), vec2(0.68), vec2(vfxHash11(seed + 1.3), vfxHash11(seed + 2.9)));
    /* Wide enough to meet a light, and gone before the lane ends. */
    float side = length(lane.xy - star) / wide;
    vec2 edge = smoothstep(vec2(0.0), vec2(0.18), min(lane.xy, 1.0 - lane.xy));
    /* The head leads, the tail lies behind it towards the point ahead. */
    float behind = 0.93 - (along - trip);
    float tail = mix(0.24, 0.70, f.warp);
    float shape = behind < 0.0 ? smoothstep(-0.07, 0.0, behind)
                               : exp(-behind / tail * 1.6) * smoothstep(0.93, 0.70, behind);
    float light = shape * exp(-side * side) * edge.x * edge.y * mix(0.55, 1.0, vfxHash11(seed + 4.1));
    float hot = exp(-max(behind, 0.0) / tail * 5.0) * exp(-side * side * 2.0);
    return vec3(light, smoothstep(0.15, 0.85, vfxHash11(seed + 5.7)), hot);
}

/* The point ahead: the middle of the front wall, a little behind it. */
float hyReach() { return 0.5 * length(vec2(max(u_shape.x, 0.2), max(u_shape.y, 0.2))); }
vec3 hyFrom(vec3 p01) { return (p01 - vec3(0.5, 0.5, 0.0)) * u_shape.xyz / hyReach() + vec3(0.0, 0.0, 0.06); }

/* Stars that fly right through one of your lights, a new light on each trip.
   a = the way they fly, light   b = how far along they are, place on the colours */
const int kAimed = 28;
void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    float use = float(kAimed) * clamp(u_params[10], 0.0, 1.0) * mix(0.4, 1.0, clamp(u_params[6], 0.0, 1.0));
    if(i >= kAimed || n >= use || u_light_count <= 0 || u_params[6] <= 0.0) return;
    const float kTrip = 7.6; /* from the point ahead to behind you */
    float clock = hyFlight().far * mix(0.85, 1.25, vfxHash21(vec2(n, 3.0))) / kTrip + vfxHash21(vec2(n, 4.0));
    float trip = mod(floor(clock), 509.0);
    vec3 to = hyFrom(vfxLightPlace(vfxHash21(vec2(n, trip + 7.0))));
    a = vec4(to / max(length(to), 1e-4), min(1.0, use - n) * mix(0.7, 1.0, vfxHash21(vec2(n, trip + 9.0))));
    b = vec4(-5.4 + fract(clock) * kTrip, smoothstep(0.15, 0.85, vfxHash21(vec2(n, trip + 11.0))), 0.0, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    float size = clamp(u_params[2], 0.35, 2.5);
    float detail = clamp(u_params[3], 0.0, 1.0);
    float thick = clamp(u_params[4], 0.3, 3.0);
    float many = clamp(u_params[6], 0.0, 1.0);
    float walls = clamp(u_params[7], 0.0, 1.0);
    float twist = clamp(u_params[8], 0.0, 1.0);
    float ahead = clamp(u_params[9], 0.0, 1.0);
    Flight f = hyFlight();

    float reach = hyReach();
    vec3 from = hyFrom(p01);
    float away = length(from);
    vec3 way = from / max(away, 1e-4);

    /* Two sets of stars, the second finer and fainter. */
    vec3 light = vec3(0.0);
    float hot = 0.0;
    if(many > 0.0)
    {
        float cells = max(floor(mix(4.4, 9.0, detail) / sqrt(size) + 0.5), 2.0);
        /* How much of a lane the space between two lights takes up here. */
        float gap = 0.11 * u_light_gap * cells / (2.0 * max(away, 0.1) * reach);
        float wide = clamp(max(0.20 * thick * sqrt(size), gap), 0.08, 0.32);
        vec3 near = hyStars(way, away, f, cells, mix(0.15, 0.95, many), wide, 0.0);
        vec3 fine = hyStars(way, away, f, cells * 2.0 - 1.0, mix(0.10, 0.80, many), clamp(max(0.20 * thick * sqrt(size), 2.0 * gap), 0.08, 0.32), 53.0);
        vfxAddLight(light, near.x, near.y);
        vfxAddLight(light, 0.65 * fine.x, fine.y);
        hot = max(near.x * near.z, 0.5 * fine.x * fine.z);
        float here = 1.5 * log2(away + 0.10);
        float thin = clamp(max(0.050 * thick * sqrt(size), 0.35 * u_light_gap / (max(away, 0.1) * reach)), 0.03, 0.11);
        float tail = mix(0.45, 1.30, f.warp);
        KEEP_LOOP for(int i = 0; i < kAimed; ++i)
        {
            vec4 star = particle(i, 0);
            if(star.w <= 0.0) continue;
            float side = length(way - star.xyz) / thin;
            vec4 at = particle(i, 1);
            float behind = at.x - here;
            if(side > 2.5 || behind < -0.1 || behind > 4.0 * tail) continue;
            float glow_ = star.w * exp(-side * side) * (behind < 0.0 ? smoothstep(-0.1, 0.0, behind) : exp(-1.6 * behind / tail));
            vfxAddLight(light, glow_, at.y);
            hot = max(hot, 0.7 * glow_ * exp(-6.0 * max(behind, 0.0) / tail - side * side));
        }
    }
    float stars = light.x * mix(1.25, 1.0, f.warp);

    /* The tunnel: long torn bands of light that rush out along the walls and turn. */
    float glow = 0.0;
    float tone = 0.5;
    /* Among the stars the same bands are a faint nebula, so that space is never quite black. */
    float strong = mix(0.55 * many, walls, f.warp);
    if(strong > 0.0)
    {
        float deep = log2(away + 0.10);
        float turn = twist * (2.2 * deep + 0.5 * u_params[0] * 3.0);
        vec3 round_you = vfxRotZ(way, turn);
        vec3 at = round_you * mix(2.2, 4.6, detail) / sqrt(size) + vec3(0.0, 0.0, 1.1 * (deep * 1.5 - f.far));
        float cloud = vfxFbm3(at, 3.0);
        float bands = vfxNoise3(round_you * mix(5.0, 9.0, detail) / sqrt(size) + vec3(7.3, 1.9, 0.45 * (deep * 1.5 - f.far * 1.4)));
        cloud = smoothstep(0.30, 0.72, cloud);
        bands = smoothstep(0.30, 0.72, bands);
        glow = strong * (0.05 + 0.50 * cloud * cloud * (0.30 + 0.70 * bands));
        tone = mix(0.55, 1.0, f.warp) * (0.05 + 0.95 * cloud * smoothstep(0.0, 0.8, bands));
    }

    /* The light we fly towards, and the burst out of it at the jump. */
    float point = ahead * exp(-away * away / mix(0.012, 0.075, f.warp) / size) * mix(0.35, 1.0, f.warp);
    float burst = f.burst * mix(0.25, 1.0, ahead) * exp(-away * 0.9);

    /* What flies by lights the walls and your things. */
    vec3 to_wall = (0.5 - abs(p01 - 0.5)) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float passing = vfxNoise3(way * 1.6 + vec3(3.0, 5.0, 0.9 * (1.5 * log2(away + 0.10) - f.far)));
    float wash = clamp(u_params[11], 0.0, 1.0) * wall * mix(0.10, 0.34, f.warp) * smoothstep(0.15, 0.85, passing);
    tone = mix(tone, vfxLoop01(1.3 * passing + 0.3 * p01.x + 0.2 * p01.y), wash / max(wash + glow, 1e-4));

    float sum = 2.4 * stars + 1.35 * glow + 1.35 * wash + 1.2 * point + 0.4 * burst;
    float shown = pow(1.0 - exp(-sum), 0.80);
    float star_part = 2.4 * stars / max(sum, 1e-4);
    float core_part = (1.2 * point + 0.4 * burst) / max(sum, 1e-4);
    float place = mix(tone, vfxLightHue(light), star_part);
    /* Among the stars, the colours reach all the way to the last one. */
    place = mix(0.5 + (place - 0.5) * 1.7 + 0.9 * (vfxNoise3(way * 2.4 + vec3(1.0, 6.0, 0.05 * u_params[0])) - 0.24), place, f.warp);
    place = mix(place, 0.90, core_part);
    out_color = vec4(shown, clamp(place, 0.0, 1.0), clamp(0.8 * hot + 0.45 * core_part * shown, 0.0, 1.0), 1.0);
}
