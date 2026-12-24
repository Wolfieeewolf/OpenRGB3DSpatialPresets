# Name
name: Particle Field
class: ParticleField
category: Volume
description: Soft particles for sparse LED rooms - fireflies, snow, embers, rain that splashes, a turning disc and fireworks
resolution: 48
instances: 32
global: speed brightness frequency detail size scale fps color surface position strip bands count
pattern_label: Mode:
pattern_key: pf_mode
pattern: Float / Fuzzy
pattern: Snow
pattern: Embers
pattern: Sparkle
pattern: Attract
pattern: Rain
pattern: Fireworks
slider: pf_size 0 140 78 unit pct | Particle size: | Core size of each particle (0 = off)
slider: pf_thickness 0 140 110 unit pct | Softness: | Halo / streak width (0 = sharpest)
slider: pf_motion 10 250 75 unit | Motion: | Drift / fall / orbit speed scale
slider: pf_noise 0 150 35 unit pct @pf_mode:0,1,2,4,5 | Noise: | Path wobble and scatter (0 = off)
slider: pf_fill 0 160 100 unit pct | Fill: | How far particles spread (0 = clustered centre)
slider: twinkle 0 100 35 unit pct @pf_mode:0,1,3,4,5,6 | Twinkle: | Sparkle / flicker amount (0 = off)
slider: glow 0 100 45 unit pct | Glow: | Extra soft halo around particles (0 = off)
slider: stretch 0 100 50 unit pct @pf_mode:0,2,4,5,6 | Stretch: | Streak / rain / ember length (0 = round)
param: motion_clock
param: pattern
param: gcount 8 48
param: psize
param: pthick
param: unit pf_motion
param: unit pf_noise
param: unit pf_fill
param: hue_scroll_s
param: freq_n
param: unit twinkle
param: unit glow
param: unit stretch
param: unit pf_size
param: ndetail
colors: 0B1026 1E3A8A 6366F1 A78BFA FDE68A FFF7ED
finish: hex

# Effect
/* particleMain works out each particle once a frame.
   a = place, how bright   b = direction, colour   c = shape, length, width, turn   d = reach squared, wraps round */
const int kMote = 0, kFlake = 1, kStreak = 2, kStar = 3, kDrop = 4, kSplash = 5;

float pfRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }

/* Soft gust that carries neighbours along together. */
vec3 pfWind(vec3 p, float clock)
{
    return vec3(sin(p.y * 4.2 + p.z * 1.7 + clock * 0.71) + 0.5 * sin(p.z * 7.1 - clock * 0.42),
                sin(p.z * 3.8 + p.x * 1.3 + clock * 0.58) + 0.5 * sin(p.x * 6.6 + clock * 0.37),
                sin(p.x * 4.0 + p.y * 1.9 + clock * 0.64) + 0.5 * sin(p.y * 6.8 - clock * 0.40)) * 0.67;
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = int(u_params[1] + 0.5);
    float count = floor(clamp(u_params[2], 8.0, 48.0) + 0.5);
    float size01 = clamp(u_params[3], 0.0, 0.30);
    if(float(i) >= count || size01 < 0.008 || u_params[13] < 0.01) return;

    float softness = clamp(u_params[4], 0.0, 0.22) / 0.13;
    float motion = clamp(u_params[5], 0.05, 2.5);
    float noise_amt = clamp(u_params[6], 0.0, 1.5);
    float span = mix(0.12, 0.94, clamp(u_params[7], 0.0, 1.0));
    float scroll = 2.0 * fract(u_params[8]);
    float clock = u_params[0] * (0.70 + 0.70 * clamp(u_params[9], 0.0, 1.0));
    float twinkle = clamp(u_params[10], 0.0, 1.0);
    float glow = clamp(u_params[11], 0.0, 1.0);
    float stretch = clamp(u_params[12], 0.0, 1.0);

    float n = float(i) + 1.0;
    float soft = (0.20 * size01 + 0.045 * softness * mix(1.10, 0.78, clamp(u_params[14], 0.05, 1.0)))
               * mix(0.75, 1.25, pfRand(n, 4.0));
    soft = max(soft, 0.022);
    float floor_soft = max(0.018, 2.0 / max(u_res, 8.0));

    /* An even spread over the floor plan. */
    float ring = sqrt((n - 0.5) / count);
    float turn = n * 2.39996323;
    vec3 home = vec3(0.5 + cos(turn) * ring * span * 0.5, 0.08 + 0.84 * pfRand(n, 2.0),
                     0.5 + sin(turn) * ring * span * 0.5);
    vec3 at = home;
    vec3 dir = vec3(0.0, 1.0, 0.0);
    float life = 1.0;
    float hue = pfRand(n, 20.0) + scroll;
    float wrap = 0.0;
    float spin = clock * (0.3 + 0.5 * pfRand(n, 40.0)) + n;
    int shape = kMote;

    if(mode == 0)
    {
        /* Float: fireflies on a slow breeze. */
        vec3 wind = pfWind(home, clock * (0.55 + 0.45 * motion) + n * 0.4);
        at = home + wind * (0.11 * noise_amt + 0.06 * motion);
        soft *= 1.45;
        dir = wind + vec3(0.05, 0.35, 0.02);
        shape = kStreak;
        stretch *= 0.6;
        life = 0.62 + 0.38 * sin(clock * (0.5 + 0.5 * pfRand(n, 21.0)) + n * 1.7);
        wrap = 1.0;
    }
    else if(mode == 1 || mode == 5)
    {
        /* Snow and rain: each fall starts somewhere new. */
        bool rain = mode == 5;
        float seconds = rain ? 0.9 + 0.7 * pfRand(n, 5.0) : 4.6 + 3.8 * pfRand(n, 5.0);
        float t = clock * motion / seconds + pfRand(n, 6.0);
        float go = floor(t);
        float ph = t - go;
        at.x = 0.5 + (pfRand(n, 7.0 + go) - 0.5) * span * 1.05;
        at.z = 0.5 + (pfRand(n, 107.0 + go) - 0.5) * span * 1.05;
        if(rain)
        {
            float slant = 0.10 * sin(clock * 0.13) * (0.4 + noise_amt);
            float fall = ph / 0.80;
            at.y = 1.04 - fall * 1.02;
            at.x += slant * fall;
            dir = vec3(slant, -1.0, 0.0);
            life = smoothstep(0.0, 0.10, fall);
            soft *= 0.85;
            shape = kDrop;
            stretch = mix(0.40, 1.0, stretch);
            hue = pfRand(n, 8.0 + go) + scroll;
            if(fall > 1.0)
            {
                /* It lands: a ring runs out over the floor. */
                float out01 = (fall - 1.0) / 0.25;
                at = vec3(at.x - slant * (fall - 1.0), 0.03, at.z);
                shape = kSplash;
                stretch = 0.05 + 0.16 * sqrt(out01);
                life = 0.75 * smoothstep(0.0, 0.25, out01) * (1.0 - smoothstep(0.25, 1.0, out01));
            }
        }
        else
        {
            vec3 wind = pfWind(vec3(at.x, 0.4 * ph, at.z), clock);
            at.y = 1.04 - ph * 1.08;
            at.x += 0.10 * wind.x * (0.3 + noise_amt) + 0.035 * motion * sin(clock * 1.1 + n * 2.3);
            at.z += 0.10 * wind.z * (0.3 + noise_amt) + 0.035 * motion * cos(clock * 0.9 + n * 1.7);
            life = smoothstep(0.0, 0.10, ph) * (1.0 - smoothstep(0.90, 1.0, ph));
            soft *= 1.15;
            shape = kFlake;
            hue = pfRand(n, 41.0 + go) + scroll;
        }
    }
    else if(mode == 2)
    {
        /* Embers: they rush off the floor, slow down, curl, and cool on the way. */
        float t = clock * motion / (3.4 + 3.0 * pfRand(n, 8.0)) + pfRand(n, 9.0);
        float go = floor(t);
        float ph = t - go;
        float up = 1.0 - (1.0 - ph) * (1.0 - ph) * 0.75 - 0.25 * (1.0 - ph);
        float r = sqrt(pfRand(n, 10.0 + go)) * 0.5 * span;
        float q = 6.2831853 * pfRand(n, 110.0 + go);
        at = vec3(0.5 + cos(q) * r, up * (0.65 + 0.40 * pfRand(n, 210.0 + go)), 0.5 + sin(q) * r);
        vec3 wind = pfWind(at, clock * 0.8);
        at.xz += wind.xz * ph * (0.05 * motion + 0.10 * noise_amt);
        dir = vec3(wind.x * 0.35, 1.0 - 0.6 * ph, wind.z * 0.35);
        life = smoothstep(0.0, 0.08, ph) * pow(1.0 - ph, 0.8);
        life *= 0.86 + 0.14 * sin(clock * 2.6 + n * 3.1);
        soft *= mix(1.15, 0.70, ph);
        hue = 1.0 - 1.25 * ph + 0.35 * (pfRand(n, 42.0 + go) - 0.5) + scroll;
        shape = kStreak;
        stretch = mix(0.35, 1.0, stretch) * (1.0 - 0.6 * ph);
    }
    else if(mode == 3)
    {
        /* Sparkle: a glint opens, fades, and the next one is somewhere else. */
        float t = clock * motion / (2.6 + 2.6 * pfRand(n, 12.0)) + pfRand(n, 13.0);
        float go = floor(t);
        float ph = t - go;
        at = vec3(0.5) + (vec3(pfRand(n, 14.0 + go), pfRand(n, 114.0 + go), pfRand(n, 214.0 + go)) - 0.5)
                             * vec3(span, 0.92, span);
        life = smoothstep(0.0, 0.16, ph) * (1.0 - smoothstep(0.16, 0.75, ph));
        life *= life * (0.55 + 0.45 * pfRand(n, 314.0 + go));
        soft *= 0.95 + 0.35 * life;
        shape = kStar;
        spin = n * 1.7 + ph * 0.8;
        hue = pfRand(n, 414.0 + go) + scroll;
    }
    else if(mode == 4)
    {
        /* Attract: a tilted disc, faster near the middle, breathing in and out. */
        float breathe = 0.5 + 0.5 * sin(clock * 0.45 * motion + ring * 3.0);
        float r = (0.06 + 0.44 * ring * mix(0.55, 1.0, breathe)) * mix(0.35, 1.0, span);
        float q = turn + clock * motion * mix(1.5, 0.45, ring);
        float tilt = 0.55 * sin(clock * 0.17) + 0.35;
        vec3 flat_at = vec3(cos(q), 0.0, sin(q)) * r;
        flat_at.y = (pfRand(n, 16.0) - 0.5) * 0.35 * noise_amt * r;
        at = vec3(0.5) + vfxRotX(flat_at, tilt);
        dir = vfxRotX(vec3(-sin(q), 0.0, cos(q)), tilt);
        soft *= mix(1.15, 0.85, ring);
        shape = kStreak;
        stretch = mix(0.25, 0.95, stretch);
        hue = 1.0 - 1.15 * ring + scroll;
    }
    else
    {
        /* Fireworks: a rocket climbs, opens into a shell of sparks, and they sink and go out. */
        float shell = floor((n - 1.0) / 8.0);
        float spark = mod(n - 1.0, 8.0);
        float t = clock * motion / (3.6 + 1.2 * pfRand(shell, 30.0)) + shell * 0.381966 + pfRand(shell, 31.0) * 0.1;
        float go = floor(t);
        float ph = t - go;
        float key = shell * 57.0 + go;
        vec3 open_at = vec3(0.5 + (pfRand(key, 32.0) - 0.5) * span * 0.75, 0.58 + 0.24 * pfRand(key, 33.0),
                            0.5 + (pfRand(key, 34.0) - 0.5) * span * 0.75);
        float shell_hue = pfRand(key, 38.0);
        const float kOpen = 0.24;
        shape = kStreak;
        if(ph < kOpen)
        {
            float climb = ph / kOpen;
            if(spark > 0.5) return;
            at = vec3(open_at.x, mix(0.0, open_at.y, 1.0 - (1.0 - climb) * (1.0 - climb)), open_at.z);
            life = 0.55 * smoothstep(0.0, 0.15, climb) * (1.0 - smoothstep(0.80, 1.0, climb));
            soft *= 0.75;
            hue = 1.0 + scroll;
        }
        else
        {
            float s = (ph - kOpen) / (1.0 - kOpen);
            /* Even over a ball, turned differently every time. */
            float y = 1.0 - (spark + 0.5) / 4.0;
            float q = spark * 2.39996323 + 6.2831853 * pfRand(key, 35.0);
            vec3 way = vec3(cos(q) * sqrt(1.0 - y * y), y, sin(q) * sqrt(1.0 - y * y));
            float reach = (0.20 + 0.16 * span) * mix(0.8, 1.15, pfRand(n, 36.0 + go)) * (0.8 + 0.2 * motion);
            at = open_at + way * reach * (1.0 - exp(-3.2 * s)) - vec3(0.0, 0.30 * s * s, 0.0);
            dir = way * exp(-3.2 * s) * 3.2 * reach - vec3(0.0, 0.60 * s, 0.0);
            life = smoothstep(0.0, 0.07, s) * (1.0 - smoothstep(0.30, 1.0, s));
            life *= 1.0 - twinkle * 0.35 * s * (0.5 + 0.5 * sin(clock * 3.0 + n * 2.4));
            soft *= mix(1.35, 0.85, s);
            stretch = mix(0.45, 1.0, stretch) * (1.0 - 0.5 * s);
            hue = mix(1.0, shell_hue + 0.70 * pfRand(n, 39.0 + go) + 0.30 * s, smoothstep(0.0, 0.25, s)) + scroll;
        }
    }
    if(twinkle > 0.01 && mode != 2 && mode != 6)
    {
        /* Never faster than about one swing a second. */
        life *= 1.0 - twinkle * 0.45 * (0.5 + 0.5 * sin(clock * (1.6 + 2.0 * pfRand(n, 50.0)) + n * 4.0));
    }

    soft = max(soft, floor_soft);
    float along = soft;
    float side = soft;
    if(shape == kStreak)
    {
        along = soft * mix(1.3, 3.4, stretch);
        side = soft * 0.80;
    }
    else if(shape == kDrop) along = soft * mix(1.2, 3.6, stretch);
    else if(shape == kSplash) along = stretch;
    float reach = shape == kSplash ? along + soft * 2.6 : max(along * (shape == kDrop ? 1.2 : 2.6), soft * 3.2);
    reach += soft * 1.4 * glow;

    a = vec4(at, vfxSaturate(life));
    b = vec4(normalize(dir + vec3(0.0, 1e-4, 0.0)), vfxLoop01(hue));
    c = vec4(float(shape), along, side, spin);
    d = vec4(reach * reach, wrap, 0.0, 0.0);
}

float pfShape(int shape, vec3 dlt, vec3 dir, float along, float side, float spin)
{
    float dist = length(dlt);
    if(shape == kStreak)
    {
        return max(vfxStreak(dlt, dir, along, side), 0.85 * vfxCoreRim(dist, side * 1.15));
    }
    if(shape == kDrop)
    {
        float sd = vfxSdCapsule(dlt, dir * along * -0.85, dir * along * 0.15, side * 0.30);
        float tail = 1.0 - 0.75 * vfxSaturate(dot(dlt, -dir) / along);
        return vfxCoreRim(max(sd, 0.0), side * 0.75) * tail;
    }
    if(shape == kSplash)
    {
        return vfxSoftBand(length(dlt.xz) - along, side * 0.80) * vfxSoftBand(dlt.y, side * 1.1);
    }
    if(shape == kMote) return vfxCoreRim(dist, side);

    /* Six soft arms for a flake, four thin ones for a star, turning round the upright axis. */
    float q = atan(dlt.z, dlt.x + 1e-5) + spin;
    bool flake = shape == kFlake;
    float arm = 0.5 + 0.5 * cos(q * (flake ? 6.0 : 4.0));
    float wide = side * (flake ? mix(0.80, 1.25, arm) : mix(0.55, 1.70, arm * arm * arm));
    float flat_d = length(dlt.xz) / wide;
    float up = abs(dlt.y) / (side * (flake ? 0.90 : 1.10));
    return vfxCoreRim(sqrt(flat_d * flat_d + up * up), 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    float glow = clamp(u_params[11], 0.0, 1.0);
    int count = int(clamp(u_params[2], 8.0, 48.0) + 0.5);
    vec3 light = vec3(0.0);
    KEEP_LOOP for(int i = 0; i < count; ++i)
    {
        vec4 a = particle(i, 0);
        vec4 d = particle(i, 3);
        vec3 dlt = p01 - a.xyz;
        dlt -= floor(dlt + 0.5) * d.y;
        if(a.w > 0.004 && dot(dlt, dlt) < d.x)
        {
            vec4 b = particle(i, 1);
            vec4 c = particle(i, 2);
            float v = pfShape(int(c.x + 0.5), dlt, b.xyz, c.y, c.z, c.w);
            if(c.x < 4.5) v += 0.30 * glow * vfxSoftBand(length(dlt), c.z * 2.2);
            vfxAddLight(light, v * a.w, b.w);
        }
    }
    float v = vfxSaturate(light.x);
    out_color = vec4(v, vfxLightHue(light), 0.92 * pow(v, 1.35), 1.0);
}
