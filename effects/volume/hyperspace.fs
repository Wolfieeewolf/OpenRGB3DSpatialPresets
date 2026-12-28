# Name
name: Hyperspace
class: Hyperspace
category: Volume
description: A trip through space - jump to light speed, fall towards a black hole, ride through a wormhole or lie under the stars
resolution: 44
speed: 40
global: speed brightness frequency detail size fps color surface bands thickness
pattern_label: Mode:
pattern_key: mode
pattern: Jump to light speed | Stars drift past, stretch into lines and you jump.
pattern: Hyperspace tunnel | A tunnel of light rushes out of the point ahead and past you along every wall.
pattern: Star flight | A calm flight between the stars.
pattern: Black hole | Glowing gas swirls round your room and falls into the dark hole in front of you.
pattern: Wormhole | A tube of rings and twisted strands that bends as you race through it.
pattern: Starry night | Stars twinkle all round you, the Milky Way hangs above and now and then a star falls.
combo: heading 0 @mode:0,1,2,3,4 | Fly towards: | Where the point is that you fly to
option: Front wall
option: Back wall
option: Left wall
option: Right wall
option: Ceiling
option: Floor
combo: flight 0 @mode:0,1,2,3,4 | Flight:
option: Forwards
option: Backwards | You fly away from it, and everything runs the other way.
slider: jumps 0 100 50 unit pct @mode:0 | Jumps: | How often you jump (0 = long flights, 100 = one after the other)
slider: streaks 0 100 65 unit pct | Stars: | How many stars and streaks fly past
slider: tunnel 0 100 65 unit pct @mode:0,1,3,4,5 | Tunnel and gas: | How strongly the tunnel, the gas or the Milky Way glows (0 = only stars)
slider: twist 0 100 35 unit pct @mode:0,1,3,4 | Twist: | How much it turns round you and bends
slider: ahead 0 100 50 unit pct @mode:0,1,2,3,4 | Light ahead: | How bright the point is that you fly towards (with a black hole, the ring round it)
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
param: combo heading
param: combo flight
colors: 0A1A8A 1F4DFF 3F8CFF 78BEFF BCE2FF
finish: light

# Effect
/* Everything flies out of one point in the wall ahead. A place is known by the way it lies from there (its lane)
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
    float way;   /* 1 = things come out towards you, -1 = they fall in */
};

Flight hyForwards()
{
    const float kSlow = 0.16;
    const float kFast = 0.95;
    float t = u_params[0] * 3.0;
    int mode = int(u_params[1] + 0.5);
    if(mode == 1) return Flight(t * kFast, 1.0, 0.0, 1.0);
    if(mode == 2) return Flight(t * kSlow * 2.5, 0.0, 0.0, 1.0);
    if(mode == 3) return Flight(-t * 0.42, 0.55, 0.0, -1.0);
    if(mode == 4) return Flight(t * 0.70, 1.0, 0.0, 1.0);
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
    return Flight(far, hyRamp(up) - hyRamp(down), burst, 1.0);
}

Flight hyFlight()
{
    Flight f = hyForwards();
    if(u_params[13] > 0.5)
    {
        f.far = -f.far;
        f.way = -f.way;
    }
    return f;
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
    float behind = f.way > 0.0 ? 0.93 - (along - trip) : along - trip - 0.07;
    float tail = mix(0.24, 0.70, f.warp);
    float shape = behind < 0.0 ? smoothstep(-0.07, 0.0, behind)
                               : exp(-behind / tail * 1.6) * smoothstep(0.93, 0.70, behind);
    float light = shape * exp(-side * side) * edge.x * edge.y * mix(0.55, 1.0, vfxHash11(seed + 4.1));
    float hot = exp(-max(behind, 0.0) / tail * 5.0) * exp(-side * side * 2.0);
    return vec3(light, smoothstep(0.15, 0.85, vfxHash11(seed + 5.7)), hot);
}

/* The room as you see it when you look to the wall ahead: that wall is at z = 0, and x goes to your right. */
int hyHeading() { return int(clamp(u_params[12], 0.0, 5.0) + 0.5); }
vec3 hyTurned(vec3 p)
{
    int to = hyHeading();
    if(to == 1) return vec3(1.0 - p.x, p.y, 1.0 - p.z);
    if(to == 2) return vec3(1.0 - p.z, p.y, p.x);
    if(to == 3) return vec3(p.z, p.y, 1.0 - p.x);
    if(to == 4) return vec3(p.x, p.z, 1.0 - p.y);
    if(to == 5) return vec3(p.x, 1.0 - p.z, p.y);
    return p;
}
vec3 hyShape()
{
    int to = hyHeading();
    return to < 2 ? u_shape.xyz : (to < 4 ? u_shape.zyx : u_shape.xzy);
}

/* The point ahead: the middle of that wall, a little behind it. */
float hyReach() { return 0.5 * length(max(hyShape().xy, vec2(0.2))); }
vec3 hyFrom(vec3 p01) { return (hyTurned(p01) - vec3(0.5, 0.5, 0.0)) * hyShape() / hyReach() + vec3(0.0, 0.0, 0.06); }

/* Stars that fly right through one of your lights, a new light on each trip.
   a = the way they fly, light   b = how far along they are, place on the colours */
const int kAimed = 28;
void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(int(u_params[1] + 0.5) == 5)
    {
        /* Falling stars: from high up across one of your lights.  a = head, light   b = tail, place on the colours */
        if(i >= 3) return;
        float clock = u_params[0] * 0.42 * mix(0.7, 1.1, vfxHash21(vec2(n, 1.0))) + 0.37 * n + 0.45;
        float trip = mod(floor(clock), 509.0);
        float go = fract(clock) * 2.6;
        if(go > 1.3 || u_params[6] <= 0.0) return;
        vec3 over = vec3(vfxHash21(vec2(n, trip + 2.0)), vfxHash21(vec2(n, trip + 3.0)), 0.06);
        if(u_light_count > 0) over = mix(over, vfxLightPlace(vfxHash21(vec2(n, trip + 5.0))), step(0.01, u_params[10]));
        vec3 dir = normalize(vec3(vfxHash21(vec2(n, trip + 6.0)) - 0.5, -0.32, 0.7 * (vfxHash21(vec2(n, trip + 8.0)) - 0.5)) + vec3(0.02));
        vec3 at = over * u_shape.xyz;
        a = vec4(at + dir * (go - 0.55) * 1.5, smoothstep(0.0, 0.18, go) * smoothstep(1.3, 0.9, go));
        b = vec4(at + dir * (max(go - 0.42, 0.0) - 0.55) * 1.5, vfxHash21(vec2(n, trip + 9.0)));
        return;
    }
    float use = float(kAimed) * clamp(u_params[10], 0.0, 1.0) * mix(0.4, 1.0, clamp(u_params[6], 0.0, 1.0));
    if(i >= kAimed || n >= use || u_light_count <= 0 || u_params[6] <= 0.0) return;
    const float kTrip = 7.6; /* from the point ahead to behind you */
    float clock = hyFlight().far * mix(0.85, 1.25, vfxHash21(vec2(n, 3.0))) / kTrip + vfxHash21(vec2(n, 4.0));
    float trip = mod(floor(clock), 509.0);
    vec3 to = hyFrom(vfxLightPlace(vfxHash21(vec2(n, trip + 7.0))));
    a = vec4(to / max(length(to), 1e-4), min(1.0, use - n) * mix(0.7, 1.0, vfxHash21(vec2(n, trip + 9.0))));
    b = vec4(-5.4 + fract(clock) * kTrip, smoothstep(0.15, 0.85, vfxHash21(vec2(n, trip + 11.0))), 0.0, 0.0);
}

/* cos(n x angle - phase) for the direction u, without the angle itself: that has a seam. */
float hyTurns(vec2 u, int n, float phase)
{
    vec2 p = u;
    for(int i = 1; i < n; ++i) p = vec2(p.x * u.x - p.y * u.y, p.x * u.y + p.y * u.x);
    return p.x * cos(phase) + p.y * sin(phase);
}

/* One set of stars that hang still and twinkle. x = light, y = place on the colours, z = how white hot. */
vec3 hyTwinkle(vec3 q, float cell, float many, float t, float salt)
{
    vec3 at = q / cell + salt;
    vec3 own = floor(at);
    float who = vfxHash31(own);
    if(vfxHash31(own + 41.0) > many) return vec3(0.0);
    vec3 off = at - own - 0.5 - 0.22 * (vec3(vfxHash31(own + 3.0), vfxHash31(own + 5.0), vfxHash31(own + 7.0)) - 0.5);
    float swell = 0.5 + 0.5 * sin(t * mix(0.7, 1.9, who) + 40.0 * who);
    float near = exp(-dot(off, off) * 9.0) * smoothstep(0.5, 0.38, max(abs(off.x), max(abs(off.y), abs(off.z))));
    float light = near * mix(0.16, 1.0, swell * swell) * mix(0.55, 1.0, vfxHash31(own + 9.0));
    return vec3(light, vfxHash31(own + 11.0), near * swell * swell);
}

void hyNight(out vec4 out_color, vec3 p01, float size, float detail, float many, float glow)
{
    float t = u_params[0] * 2.2;
    float lit = clamp(u_params[11], 0.0, 1.0);
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 to_wall = (0.5 - abs(p01 - 0.5)) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.10, 1.0, wall);
    float cell = max(mix(0.20, 0.10, detail) * sqrt(size), 1.5 * min(u_light_gap, 0.12));
    vec3 light = vec3(0.0);
    vec3 big = hyTwinkle(q, cell, mix(0.15, 0.95, many), t, 20.0);
    vec3 small = hyTwinkle(q, 0.62 * cell, mix(0.05, 0.65, many), 1.3 * t, 60.5);
    vfxAddLight(light, 2.3 * big.x * step(0.001, many) * there, big.y);
    vfxAddLight(light, 1.3 * small.x * step(0.001, many) * there, small.y);
    float hot = 0.75 * big.z * wall;
    /* The Milky Way: a torn band that leans across the room and drifts. */
    float across = dot(q, normalize(vec3(0.55, 0.62, -0.55))) - 0.10 + 0.06 * sin(0.11 * t);
    float cloud = vfxFbm3(q * mix(2.6, 5.0, detail) / size + vec3(0.09 * t, 3.0, -0.07 * t), 3.0);
    float band = exp(-across * across / 0.075) * smoothstep(0.28, 0.72, cloud);
    vfxAddLight(light, 1.35 * glow * band * there, clamp(0.15 + 1.5 * (cloud - 0.35), 0.0, 1.0));
    KEEP_LOOP for(int i = 0; i < 3; ++i)
    {
        vec4 head = particle(i, 0);
        if(head.w <= 0.0) continue;
        vec4 tail = particle(i, 1);
        vec3 pa = p01 * u_shape.xyz - tail.xyz;
        vec3 ba = head.xyz - tail.xyz;
        float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-5), 0.0, 1.0);
        float off = length(pa - ba * h) / max(0.050 * sqrt(size), 0.8 * min(u_light_gap, 0.12));
        float v = head.w * exp(-off * off) * h * h;
        vfxAddLight(light, 1.8 * v * there, tail.w);
        hot = max(hot, 0.8 * v * wall);
    }
    float sky = vfxNoise3(q * 1.3 + vec3(0.0, 5.0, 0.10 * t));
    float wash = 0.34 * lit * wall * (0.35 + 1.2 * sky);
    float sum = 1.35 * light.x + wash;
    float place = (1.35 * light.x * vfxLightHue(light) + wash * clamp(1.4 * sky - 0.2, 0.0, 1.0)) / max(sum, 1e-4);
    out_color = vec4(1.0 - exp(-1.5 * sum), clamp(0.5 + 1.25 * (place - 0.5), 0.0, 1.0), clamp(hot, 0.0, 0.9), 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = int(u_params[1] + 0.5);
    float size = clamp(u_params[2], 0.35, 2.5);
    float detail = clamp(u_params[3], 0.0, 1.0);
    float thick = clamp(u_params[4], 0.3, 3.0);
    float many = clamp(u_params[6], 0.0, 1.0);
    float walls = clamp(u_params[7], 0.0, 1.0);
    float twist = clamp(u_params[8], 0.0, 1.0);
    float ahead = clamp(u_params[9], 0.0, 1.0);
    if(mode == 5)
    {
        hyNight(out_color, p01, size, detail, many, walls);
        return;
    }
    Flight f = hyFlight();

    float reach = hyReach();
    vec3 from = hyFrom(p01);
    if(mode == 4)
    {
        /* The tube bends: the further off, the more it lies to one side. */
        float bend = (0.10 + 0.40 * twist) * from.z / (0.6 + from.z);
        float ride = 0.55 * u_params[0];
        from.xy += bend * vec2(sin(ride + 1.3 * from.z), cos(0.8 * ride + 1.1 * from.z));
    }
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
            float behind = (at.x - here) * f.way;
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
    float dark = 0.0;
    if(mode == 3)
    {
        /* Gas that turns faster the nearer it is, and winds into the hole in two arms. */
        float deep = log2(away + 0.10);
        float hole = 0.24 * sqrt(size);
        float spin = u_params[0] * mix(0.5, 1.6, twist);
        vec3 round_you = vfxRotZ(way, -2.0 * deep - spin);
        vec3 at = round_you * mix(2.0, 4.2, detail) / sqrt(size) + vec3(0.0, 0.0, 1.6 * deep - f.far * 1.3);
        float cloud = smoothstep(0.30, 0.74, vfxFbm3(at, 3.0));
        vec2 u = way.xy / max(length(way.xy), 1e-3);
        float arm = 0.5 + 0.5 * hyTurns(u, 2, -3.4 * deep - 1.5 * spin);
        float near = 1.0 / (0.55 + 0.75 * away);
        /* A surge of light that falls in every few seconds. */
        float surge = pow(0.5 + 0.5 * cos(3.0 * deep + 1.5 * u_params[0]), 6.0);
        dark = smoothstep(hole * 1.15, hole * 0.70, away);
        glow = walls * near * (0.10 + 0.70 * cloud * (0.30 + 0.70 * arm) + 0.40 * arm * arm + 0.40 * surge * (0.3 + 0.7 * cloud));
        glow *= 1.0 + 0.30 * u.x;
        float ring = (away - 1.30 * hole) / max(0.10 * thick * sqrt(size), 0.6 * u_light_gap / reach);
        glow = (glow + 1.5 * ahead * exp(-ring * ring)) * (1.0 - dark);
        tone = clamp(0.10 + 0.55 * cloud + 0.45 * arm - 0.12 * away + 0.35 * exp(-ring * ring), 0.0, 1.0);
        hot = max(hot * (1.0 - dark), 0.55 * ahead * exp(-ring * ring));
        stars *= 1.0 - dark;
    }
    else if(mode == 4)
    {
        /* Rings that race past, and three strands that wind along the tube. */
        float deep = log2(away + 0.10);
        float s = 1.9 * deep - 1.15 * f.far;
        float ring = pow(0.5 + 0.5 * cos(6.2831853 * s), mix(2.0, 5.0, detail));
        vec2 u = way.xy / max(length(way.xy), 1e-3);
        float strand = pow(0.5 + 0.5 * hyTurns(u, 3, (3.0 + 5.0 * twist) * deep - 1.2 * u_params[0]), 3.0);
        float cloud = vfxNoise3(way * 3.0 / sqrt(size) + vec3(0.0, 4.0, 0.7 * (1.5 * deep - f.far)));
        glow = walls * (0.08 + 0.62 * ring * (0.35 + 0.65 * cloud) + 0.70 * strand + 0.55 * ring * strand);
        tone = mix(vfxLoop01(0.5 * floor(s + 0.5) * 0.764 + 0.2 * cloud), vfxLoop01(0.35 * s + 0.6), strand);
        hot = max(hot, 0.5 * walls * ring * strand);
    }
    else if(strong > 0.0)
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
    float point = (mode == 3 ? 0.0 : ahead) * exp(-away * away / mix(0.012, 0.075, f.warp) / size) * mix(0.35, 1.0, f.warp);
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
    shown *= 1.0 - 0.9 * dark;
    out_color = vec4(shown, clamp(place, 0.0, 1.0), clamp(0.8 * hot + 0.45 * core_part * shown, 0.0, 1.0), 1.0);
}
