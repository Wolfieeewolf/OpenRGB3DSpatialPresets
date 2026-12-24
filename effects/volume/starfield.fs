# Name
name: Space
class: Starfield
category: Volume
description: Stars, warp streaks, a black hole, tunnels and a plasma globe that fill the room
resolution: 48
instances: 40
global: speed brightness frequency size scale fps color surface position strip bands count@mode:0,1,2,3,6,7,8,9
pattern_label: Mode:
pattern_key: mode
pattern: Stars
pattern: Twinkle
pattern: Warp
pattern: Hyperdrive
pattern: Blackhole
pattern: Wormhole
pattern: Point Tunnel
pattern: Fibonacci Sphere
pattern: Crystal
pattern: Plasma Globe
slider: star_size 8 140 48 unit pct | Feature size: | Star / streak / wall thickness
slider: fill_amount 40 100 100 unit pct | Field of view: | Zoom of the virtual camera (100 = full room)
slider: drift_amount 0 100 22 unit pct | Sway: | Camera / field drift amount
slider: twinkle_speed 0 100 35 unit pct @mode:0,1,7,8,9 | Sparkle: | Twinkle / arc pulse rate
param: motion_clock
param: pattern
param: gcount 16 48
param: unit star_size
param: size_star
param: unit fill_amount
param: unit drift_amount
param: unit twinkle_speed
param: hue_scroll_s
param: freq_n
colors: 020617 1E3A8A 6366F1 C4B5FD FDE68A FFFBEB
finish: hex
# Source: Godot VFX Library starSky.gdshader (Brian Smith / steampunkdemon, MIT via haowg pack) - motion/colour only: near/far layers, soft disks, cooler far / hotter near. Clean-room; no code copied.
# Source: LED cube fly-through demos (ideas only) - sparse-room fill, streak warp.

# Effect
/* Stars, Twinkle, Warp, Hyperdrive, Point Tunnel, Fibonacci Sphere and Crystal are points; particleMain works them out
   once a frame. a = place, how bright   b = direction, colour   c = length, width, hotness, glint   d = reach squared
   Point Tunnel: a = ring middle x y, its z, how bright   b.x = its radius.  Plasma Globe: a = the axis of an arc. */
const int kStars = 0, kTwinkle = 1, kWarp = 2, kHyper = 3, kHole = 4, kWorm = 5, kTunnel = 6, kSphere = 7,
          kCrystal = 8, kGlobe = 9;
const float kTau = 6.2831853;

float sfRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }

struct Space
{
    int mode;
    float count;
    float thick;
    float size;
    float sway;
    float sparkle;
    float scroll;
    float clock;
    float span;
    float soft; /* half width of a point: never thinner than a grid cell */
};

Space readSpace()
{
    Space s;
    s.mode = int(clamp(u_params[1], 0.0, 9.0) + 0.5);
    s.count = floor(clamp(u_params[2], 12.0, 48.0) + 0.5);
    s.thick = max(u_params[3], 0.03);
    s.size = clamp(u_params[4], 0.35, 2.5);
    s.sway = clamp(u_params[6], 0.0, 1.0);
    s.sparkle = clamp(u_params[7], 0.0, 1.0);
    s.scroll = fract(u_params[8]);
    s.clock = u_params[0] * (0.90 + 0.45 * clamp(u_params[9], 0.0, 1.0));
    s.span = 0.96 * (0.72 + 0.48 * s.size);
    s.soft = max(0.098 + 0.28 * s.thick * s.size, max(3.7 / max(u_res, 8.0), 0.042));
    return s;
}

/* cos(n x angle - phase) for the direction u, without the angle itself: atan has a seam. */
float sfTurns(vec2 u, int n, float phase)
{
    vec2 p = u;
    for(int i = 1; i < n; ++i) p = vec2(p.x * u.x - p.y * u.y, p.x * u.y + p.y * u.x);
    return p.x * cos(phase) + p.y * sin(phase);
}

vec2 tunnelPath(float x, float sway)
{
    return vec2(0.2 * sin(kTau * x * 0.5) + 0.4 * sin(kTau * x * 0.2 + 0.3),
                0.3 * cos(kTau * x * 0.3) + 0.2 * cos(kTau * x * 0.1)) * (0.2 + 0.8 * sway);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    Space s = readSpace();
    float n = float(i) + 1.0;
    if(s.mode == kTunnel)
    {
        /* 24 rings that come closer; ring i is always the same distance behind ring i - 1. */
        if(i >= 24) return;
        float cam = s.clock * (0.55 + 0.55 * s.sway);
        float z01 = fract(n / 24.0 - cam * 0.25);
        float near = 0.8 * z01 + 0.4;
        a.xy = tunnelPath(cam, s.sway) - tunnelPath(cam + z01, s.sway);
        a.z = z01 * 2.0 - 1.0;
        a.w = (1.0 - 0.80 * z01) * (mod(n, 4.0) < 1.5 ? 1.0 : 0.60);
        a.w *= smoothstep(0.0, 0.08, z01) * (1.0 - smoothstep(0.90, 1.0, z01));
        b.x = 0.22 / (near * near) * (0.80 + 0.70 * s.size);
        b.w = vfxLoop01(1.0 - z01 + 2.0 * s.scroll);
        return;
    }
    if(s.mode == kGlobe)
    {
        if(n > clamp(s.count * 0.40, 5.0, 14.0) + 0.5) return;
        vec3 axis = vec3(sfRand(n, 1.0), sfRand(n, 2.0), sfRand(n, 3.0)) * 2.0 - 1.0;
        float spin = s.clock * (0.35 + 0.85 * s.sway);
        a.xyz = vfxRotY(vfxRotX(normalize(axis + 1e-3), spin * 0.7 + n * 0.4), spin * 1.1);
        a.w = 0.55 + 0.45 * sin(s.clock * (1.4 + 1.6 * s.sparkle) + n * 2.3);
        return;
    }
    if(n > s.count || s.mode == kHole || s.mode == kWorm) return;

    vec3 at;
    vec3 dir = vec3(0.0, 0.0, -1.0);
    float life = 1.0;
    float hue;
    float hot;
    float glint = 0.0;
    float along = s.soft;
    float soft = s.soft;
    if(s.mode == kStars || s.mode == kTwinkle)
    {
        /* Spread evenly over the view; each trip through the room starts somewhere new. */
        float t = s.clock * (s.mode == kStars ? 0.16 : 0.035) * mix(0.8, 1.2, sfRand(n, 21.0)) + sfRand(n, 22.0);
        float go = floor(t);
        float z01 = 1.0 - (t - go);
        float ring = sqrt(fract((n + go * 5.0) * 0.618034));
        float turn = (n + go * 5.0) * 2.39996323;
        at = vec3(cos(turn) * ring, sin(turn) * ring, z01 * 2.0 - 1.0) * s.span;
        at.xy += vec2(sin(s.clock * 0.32 + n), cos(s.clock * 0.26 + n * 1.3)) * s.sway * 0.04 * s.span;
        life = smoothstep(0.0, 0.14, z01) * (1.0 - smoothstep(0.84, 1.0, z01)) * mix(0.6, 1.0, sfRand(n, 23.0 + go));
        float beat = s.clock * (0.7 + 1.5 * s.sparkle + 0.8 * sfRand(n, 24.0)) + n * 2.4;
        float swell = 0.5 + 0.5 * sin(beat);
        if(s.mode == kTwinkle)
        {
            glint = swell * swell * swell;
            life *= 0.22 + 0.78 * glint;
            soft *= 0.85 + 0.35 * glint;
        }
        else
        {
            life *= 1.0 - 0.40 * s.sparkle * swell;
            soft *= mix(1.20, 0.80, z01);
        }
        along = soft;
        /* Far is cool, near is warm. */
        hue = mix(1.0, 0.0, z01) + 0.40 * (sfRand(n, 25.0 + go) - 0.5) + 2.0 * s.scroll;
        hot = max(glint, 0.55 * (1.0 - z01));
    }
    else if(s.mode == kWarp || s.mode == kHyper)
    {
        /* Streaks that open out from the middle as they come. */
        bool hyper = s.mode == kHyper;
        float t = s.clock * (hyper ? 0.46 : 0.26) * mix(0.8, 1.2, sfRand(n, 31.0)) + sfRand(n, 32.0);
        float go = floor(t);
        float close = t - go;
        close *= 0.35 + 0.65 * close;
        float turn = kTau * fract(n * 0.618034 + go * 0.381966);
        float aim = mix(0.16, 0.60, sfRand(n, 33.0 + go));
        float open = aim / (1.12 - close);
        at = vec3(cos(turn) * open, sin(turn) * open, 1.0 - 2.0 * close) * s.span;
        dir = vec3(cos(turn) * aim / ((1.12 - close) * (1.12 - close)), sin(turn) * aim / ((1.12 - close) * (1.12 - close)),
                   -2.0);
        float grow = (hyper ? 2.4 : 1.4) * (0.6 + 0.5 * s.size);
        along = soft * (1.2 + grow * close);
        soft *= mix(0.65, hyper ? 0.90 : 1.0, close);
        life = smoothstep(0.0, 0.18, close) * mix(0.45, 1.0, close) * (1.0 - smoothstep(0.90, 1.0, close));
        hue = 0.5 * close + 1.4 * sfRand(n, 34.0 + go) - 0.5 + 2.0 * s.scroll;
        hot = close * (hyper ? 0.85 : 0.50);
    }
    else
    {
        float y = 1.0 - (n - 0.5) / s.count * 2.0;
        float turn = n * 2.39996323;
        float r = sqrt(1.0 - y * y);
        at = vec3(cos(turn) * r, y, sin(turn) * r);
        float tumble = s.clock * (0.35 + 1.2 * s.sway);
        if(s.mode == kCrystal)
        {
            /* The same points pressed onto the eight faces. */
            at *= 1.05 / (abs(at.x) + abs(at.y) + abs(at.z));
            at = vfxRotZ(at, tumble * 0.38);
            hue = 0.5 + 0.55 * y;
        }
        else
        {
            hue = 0.5 + 0.5 * y;
        }
        at = vfxRotY(vfxRotX(at, tumble * 0.55), tumble * 0.72) * s.span;
        life = 1.0 - 0.35 * s.sparkle * (0.5 + 0.5 * sin(s.clock * (1.2 + 1.6 * s.sparkle) + n * 2.4));
        hue += 2.0 * s.scroll;
        hot = 0.5;
    }
    float reach = max(along * 2.6, soft * 3.0);
    a = vec4(at, life);
    b = vec4(normalize(dir), vfxLoop01(hue));
    c = vec4(along, soft, hot, glint);
    d = vec4(reach * reach, 0.0, 0.0, 0.0);
}

/* A cross of light in front of the viewer, for the peak of a twinkle. */
float sfGlint(vec3 dlt, float soft)
{
    vec3 thin = dlt * dlt / (soft * soft * 0.14);
    vec3 wide = dlt * dlt / (soft * soft * 6.5);
    return max(exp(-thin.x - wide.y - thin.z), exp(-wide.x - thin.y - thin.z));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    Space s = readSpace();
    float fov = 2.0 / clamp(u_params[5], 0.4, 1.0);
    vec3 led = (p01 - 0.5) * fov;
    float lean = 0.06 * s.sway * sin(s.clock * 0.25);
    led.xy = vec2(led.x - led.y * lean, led.y + led.x * lean);
    float radial = length(led.xy);
    vec2 way2 = led.xy / max(radial, 1e-4);
    float soft_floor = max(3.7 / max(u_res, 8.0), 0.042);

    float intensity = 0.0;
    float palette01 = 0.5;
    float hotness = 0.0;
    if(s.mode == kHole)
    {
        /* Black hole: a disc of glowing gas, brighter where it spins towards you, a thin ring of light and two jets. */
        float r = max(radial, 1e-4);
        float horizon = 0.16 * (0.85 + 0.55 * s.size);
        float rim = s.span * 1.02;
        float disc_w = max(0.85 * s.thick * s.size, max(0.070, soft_floor)) * 1.73;
        float clock = s.clock * (0.55 + 0.85 * s.sway);
        float disc = vfxSoftBand(led.z, disc_w) * smoothstep(horizon * 1.02, horizon * 1.45, r)
                     * (1.0 - smoothstep(rim * 0.70, rim, r));
        float wind = log(r + 0.02);
        float spiral = 0.5 + 0.5 * sfTurns(way2, 3, wind * 4.2 + clock * 2.4);
        float arms = 0.5 + 0.5 * sfTurns(way2, 2, wind * 2.1 + clock * 1.6);
        float beam = 1.0 + 0.35 * sfTurns(way2, 1, 1.0);
        float light_ring = vfxSoftBand(r - horizon * 1.28, max(0.045 + 0.05 * s.thick, soft_floor))
                           * vfxSoftBand(led.z, 0.45 * s.size);
        float jet_w = max(0.16 * sqrt(s.size), soft_floor) * (0.7 + 0.6 * abs(led.z));
        float jet = vfxSoftBand(r, jet_w) * smoothstep(0.10, 0.45, abs(led.z)) * (1.0 - smoothstep(0.75, 1.25, abs(led.z)))
                    * (0.55 + 0.20 * sin(abs(led.z) * 9.0 - clock * 3.0));
        float dark = (1.0 - smoothstep(horizon * 0.85, horizon * 1.05, r)) * (1.0 - smoothstep(0.10, 0.35, abs(led.z)));
        intensity = disc * beam * (0.25 + 0.50 * spiral * spiral + 0.35 * arms) + light_ring * 0.95;
        intensity = clamp(max(intensity * (1.0 - dark), jet), 0.0, 1.0);
        float heat = clamp(1.0 - (r - horizon) / max(rim - horizon, 0.2), 0.0, 1.0);
        /* The disc cools outwards; the jets run through the colours along their length. */
        float jet_part = smoothstep(0.10, 0.45, abs(led.z));
        palette01 = vfxLoop01(mix(1.15 * heat - 0.08, 1.2 * abs(led.z) - 0.2, jet_part) + 2.0 * s.scroll);
        hotness = clamp(heat * 0.6 * disc + light_ring * 0.45, 0.0, 1.0);
    }
    else if(s.mode == kWorm)
    {
        /* Wormhole: the wall of a tunnel, rings that rush past and a twisting helix. */
        float depth = clamp(led.z * 0.5 + 0.5, 0.0, 1.0);
        float tunnel_r = 0.58 * (0.75 + 0.55 * s.size);
        float wall_w = max(0.75 * s.thick * s.size, max(0.060, soft_floor));
        float wall = vfxSoftBand(radial - tunnel_r, wall_w);
        float clock = s.clock * (0.40 + 0.70 * s.sway);
        float rings = 0.5 + 0.5 * cos((depth * 3.5 + clock * 0.55) * kTau);
        float helix = 0.5 + 0.5 * sfTurns(way2, 3, clock * 3.4 - depth * (6.0 + s.sway * 5.0));
        float near = 1.0 - 0.60 * depth;
        float inside = (1.0 - smoothstep(0.0, tunnel_r * 0.95, radial)) * 0.22 * (0.35 + 0.65 * rings);
        intensity = clamp((wall * (0.25 + 0.40 * rings + 0.70 * helix * helix) + inside) * near * 1.35, 0.0, 1.0);
        palette01 = vfxLoop01(depth + 0.12 * sfTurns(way2, 1, clock) + 2.0 * s.scroll);
        hotness = (1.0 - depth) * 0.5 * wall * helix;
    }
    else if(s.mode == kGlobe)
    {
        /* Plasma Globe: a glass ball with arcs that wander over it from a hot core. */
        float dist = length(led);
        vec3 way = led / max(dist, 1e-3);
        float shell_w = max(s.soft * 0.9, 0.055);
        float shell = vfxSoftBand(dist - s.span, shell_w);
        float glass = vfxSoftBand(dist - s.span, s.span * 0.16) * 0.12;
        float core = vfxSoftBand(dist, 0.24 * sqrt(s.size)) * 0.9;
        float within = smoothstep(0.0, 0.15, dist) * (1.0 - smoothstep(s.span, s.span + shell_w * 1.6, dist));
        float arcs = 0.0;
        KEEP_LOOP for(int i = 0; i < 14; ++i)
        {
            vec4 axis = particle(i, 0);
            if(axis.w > 0.0)
            {
                /* Each arc runs out from the core along its axis, bent a little on the way. */
                float bend = 0.16 * sin(dist * 7.0 - s.clock * 2.2 + float(i) * 1.9);
                float off = length(way - normalize(axis.xyz + bend * axis.yzx));
                arcs = max(arcs, vfxCoreRim(off * max(dist, 0.25), s.soft * (0.75 + 0.6 * dist / s.span)) * axis.w);
            }
        }
        arcs *= within;
        intensity = clamp(glass + shell * (0.12 + 0.6 * arcs) + arcs * 0.95 + core, 0.0, 1.0);
        palette01 = vfxLoop01(1.0 - 0.80 * dist / s.span + 0.55 * way.y + 0.20 * arcs + 2.0 * s.scroll);
        hotness = clamp(arcs * 0.9 + core * 0.5, 0.0, 1.0);
    }
    else
    {
        vec3 light = vec3(0.0);
        float hot = 0.0;
        if(s.mode == kTunnel)
        {
            /* Rings of dots; every dot sits on its ring wherever the ring has turned to. */
            float dots = floor(max(s.count, 16.0) * 0.5);
            float turn = s.clock * 0.19 * (1.0 + s.sway);
            float deep = max(0.12 + 0.10 * s.size, s.soft * 1.3);
            KEEP_LOOP for(int i = 0; i < 24; ++i)
            {
                vec4 a = particle(i, 0);
                float z_off = led.z - a.z;
                if(a.w > 0.004 && abs(z_off) < deep * 2.5)
                {
                    vec4 b = particle(i, 1);
                    vec2 p = led.xy - a.xy;
                    float at = floor((atan(p.y, p.x + 1e-6) - turn) / kTau * dots + 0.5) / dots * kTau + turn;
                    float off = length(p - vec2(cos(at), sin(at)) * b.x);
                    float v = vfxCoreRim(off, s.soft) * vfxSoftBand(z_off, deep) * a.w;
                    vfxAddLight(light, v, b.w);
                    hot = max(hot, v * a.w);
                }
            }
        }
        else
        {
            int count = int(s.count);
            KEEP_LOOP for(int i = 0; i < count; ++i)
            {
                vec4 a = particle(i, 0);
                vec4 d = particle(i, 3);
                vec3 dlt = led - a.xyz;
                if(a.w > 0.004 && dot(dlt, dlt) < d.x)
                {
                    vec4 b = particle(i, 1);
                    vec4 c = particle(i, 2);
                    float v = vfxCoreRim(length(dlt), c.y);
                    if(c.x > c.y * 1.01) v = max(v * 0.9, vfxStreak(dlt, b.xyz, c.x, c.y));
                    if(c.w > 0.01) v = max(v, sfGlint(dlt, c.y) * c.w);
                    vfxAddLight(light, v * a.w, b.w);
                    hot = max(hot, v * a.w * c.z);
                }
            }
        }
        intensity = vfxSaturate(light.x);
        palette01 = vfxLightHue(light);
        hotness = hot;
    }
    out_color = vec4(clamp(intensity, 0.0, 1.0), palette01, clamp(hotness, 0.0, 1.0), 1.0);
}
