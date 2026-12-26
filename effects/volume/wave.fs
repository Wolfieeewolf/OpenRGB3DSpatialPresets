# Name
name: Wave
class: Wave
category: Volume
description: Waves of light all round you - simple sheets and rings, a sea you stand in, a big breaker that rolls through the room, and strands that swing like strings
resolution: 48
speed: 40
particles: 4096
instances: 4
global: speed brightness frequency size fps color surface bands thickness edge count@wave_style:6
pattern_label: Mode:
pattern_key: wave_style
pattern: Sinus (Mega-Cube) | A sheet of light that swings up and down through the room, like on an LED cube.
pattern: Radial (concentric) | Round waves that run out from the middle to your walls.
pattern: Linear (flat wave) | A plain wave that rolls one way.
pattern: Ocean drift (waves) | You stand in the sea. Waves roll by, with foam on top and light dancing below.
pattern: Gradient wave | Soft colours that roll through the whole room.
pattern: Big wave | A breaker rises, rolls over you and throws spray at your walls.
pattern: Light strands | Strands of light all round you that swing like strings.
combo: wave_layout 0 @wave_style:4 | Layout: | Which way it runs through the room
option: The way of the wave
option: Round your walls
option: Left to right
option: Floor to ceiling
option: Front to back
option: Round the middle
option: Corner to corner
option: From the middle out
slider: wave_amplitude 20 200 100 unit pct | Amplitude: | How high the waves are (in Gradient wave, how strong they are)
slider: wave_direction_deg 0 360 0 @wave_style:0,2,3,4,5 | Wave direction: | Which way the waves go
slider: foam 0 100 60 unit pct @wave_style:3,5 | Foam and spray: | How much white water there is
slider: aim 0 100 50 unit pct @wave_style:0,1,2,3,6 | Near your lights: | How much the waves go to the height of your lights (0 = the middle of the room)
slider: room_light 0 100 50 unit pct | Room light: | How strongly the waves light your walls and things
param: motion_clock
param: pattern
param: size_star
param: freq_n
param: gthickness
param: gcount 2 12
param: unit wave_amplitude
param: deg wave_direction_deg
param: unit foam
param: unit aim
param: unit room_light
param: combo wave_layout
colors: 3A2FC8 0B62E6 10AEEA 22E4C0 7CF7B4
finish: light

# Effect
/* Places are 0..1 of the box; heights and lengths are in true proportions (p01 * u_shape.xyz). */
const float kTurn = 6.2831853;

int wvMode() { return int(clamp(u_params[1], 0.0, 6.0) + 0.5); }
float wvTime() { return u_params[0] * mix(1.3, 2.6, clamp(u_params[3], 0.0, 1.0)); }
float wvSize() { return clamp(u_params[2], 0.35, 2.5); }
float wvAmp() { return clamp(u_params[6], 0.2, 2.0); }
float wvRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }
vec2 wvWay() { return vec2(cos(u_params[7]), sin(u_params[7])); }
float wvReach(vec2 way) { return 0.5 * (abs(way.x) * u_shape.x + abs(way.y) * u_shape.z); }

vec3 wvWalk(float t, float pull)
{
    if(u_light_count <= 0 || pull <= 0.0) return vec3(0.5);
    float s = t * 0.07 + 5.0;
    float j = floor(s);
    vec3 now = vfxLightPlace(vfxHash11(mod(j, 311.0) + 0.7));
    vec3 next = vfxLightPlace(vfxHash11(mod(j + 1.0, 311.0) + 0.7));
    return mix(vec3(0.5), mix(now, next, smoothstep(0.30, 1.0, s - j)), pull);
}

/* The breaker. Two take turns, so one rises while the other runs out. x = where its front is, y = how high. */
vec2 wvBreaker(int i, float t, float reach)
{
    float e = fract(t / 9.0 + 0.5 * float(i) + 0.15);
    float high = 0.62 * u_shape.y * clamp(sqrt(wvAmp()), 0.45, 1.35) * smoothstep(0.0, 0.35, e) * smoothstep(1.0, 0.80, e);
    return vec2(mix(-reach - 0.45, reach + 0.75, e), high);
}
float wvSwell(float along, float t, float reach, float long_)
{
    float high = 0.0;
    KEEP_LOOP for(int i = 0; i < 2; ++i)
    {
        vec2 wave = wvBreaker(i, t, reach);
        float behind = wave.x - along;
        high += wave.y * (behind < 0.0 ? exp(-pow(behind / (0.16 * long_), 2.0)) : exp(-behind / (0.60 * long_)));
    }
    return high;
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    if(wvMode() != 5) return;
    float n = float(i);
    if(wvRand(n, 0.0, 1.0) > clamp(u_params[8], 0.0, 1.0)) return;
    float t = wvTime();
    vec2 way = wvWay();
    float reach = wvReach(way);
    float life = mix(1.2, 2.6, wvRand(n, 0.0, 2.0));
    float clock = t / life + wvRand(n, 0.0, 3.0) + 5.0;
    float k = floor(clock);
    float u = clock - k;
    float then = t - u * life;
    vec2 wave = wvBreaker(i % 2, then, reach);
    float strong = smoothstep(0.25, 0.60, wave.y / (0.62 * u_shape.y));
    if(strong <= 0.0) return;
    /* Torn off the lip, thrown ahead, then it falls. */
    float side = (wvRand(n, k, 4.0) - 0.5) * length(u_shape.xz);
    vec3 fly = vec3(wvRand(n, k, 5.0), wvRand(n, k, 6.0), wvRand(n, k, 7.0));
    float ahead = wave.x + (0.30 + 0.85 * fly.x) * u - 0.05;
    vec3 at;
    at.xz = way * ahead + vec2(-way.y, way.x) * (side + 0.3 * (fly.z - 0.5) * u);
    at.y = 0.16 * u_shape.y + wave.y + (0.25 + 0.75 * fly.y) * u - 1.25 * u * u - 0.5 * u_shape.y;
    vec3 place = at / u_shape.xyz + 0.5;
    if(any(lessThan(place, vec3(-0.03))) || any(greaterThan(place, vec3(1.03)))) return;
    a = vec4(clamp(place, 0.0, 1.0), 0.014 + 0.016 * u);
    b = vec4(1.1 * strong * smoothstep(0.0, 0.06, u) * (1.0 - u), clamp(0.62 + 0.38 * fly.x, 0.0, 1.0), 0.55 * (1.0 - u), 0.0);
}

/* Light that dances on things under water. */
float wvCaustic(vec3 q, float t)
{
    float n1 = vfxNoise3(q * 3.1 + vec3(0.25 * t, 0.0, -0.20 * t));
    float n2 = vfxNoise3(q * 3.9 + vec3(-0.22 * t, 7.0, 0.26 * t));
    return pow(clamp(1.0 - 2.2 * abs(n1 - n2), 0.0, 1.0), 3.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = wvMode();
    float t = wvTime();
    float size = sqrt(wvSize());
    float freq = clamp(u_params[3], 0.0, 1.0);
    float thick = clamp(u_params[4], 0.0, 1.0);
    float amp = wvAmp();
    float foam = clamp(u_params[8], 0.0, 1.0);
    float aim = clamp(u_params[9], 0.0, 1.0);
    float lit = clamp(u_params[10], 0.0, 1.0);
    float tall = u_shape.y;
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.12, 1.0, wall);
    vec2 way = wvWay();
    float along = dot(q.xz, way);
    float turns = mix(0.45, 0.95, freq) / size; /* waves in one unit of length */
    float wide = max(tall * mix(0.05, 0.30, thick), 0.5 * min(u_light_gap, 0.12));
    float drift = vfxNoise3(q * 1.4 + vec3(0.0, 9.0, 0.14 * t));

    vec3 sum = vec3(0.0);
    float white = 0.0;
    if(mode < 3)
    {
        vec3 heart = (wvWalk(t, 0.55 * aim) - 0.5) * u_shape.xyz;
        float high = 0.40 * tall * tanh(0.75 * amp);
        float phase;
        if(mode == 0)
        {
            phase = turns * (0.9 * length(q.xz) + 0.8 * along) - 0.26 * t;
        }
        else if(mode == 1)
        {
            phase = 1.35 * turns * length(q.xz - heart.xz) - 0.28 * t;
        }
        else
        {
            phase = turns * along - 0.26 * t;
        }
        float swing = sin(kTurn * phase);
        float off = q.y - (0.8 * heart.y + high * swing);
        /* Crisp on top, a curtain of light that hangs down from it. */
        float sheet = exp(-pow(off / (off > 0.0 ? 0.6 * wide : wide), 2.0));
        float hang = off < 0.0 ? 0.42 * exp(off / (0.28 * tall)) : 0.0;
        float halo = 0.24 * lit * exp(-abs(off) / (0.34 * tall));
        float v = (max(sheet, hang) + halo) * there;
        vfxAddLight(sum, v, vfxLoop01(0.62 * phase + 0.26 * swing + 0.35 * p01.y + 0.04 * t + 0.30));
        white = 0.45 * sheet * sheet * smoothstep(0.2, 1.0, swing) * wall;
    }
    else if(mode == 3)
    {
        /* Four swells that cross at a slant, so it never looks the same twice. */
        vec2 cross_ = vec2(-way.y, way.x);
        float sea = 0.0;
        float steep = 0.0;
        KEEP_LOOP for(int i = 0; i < 4; ++i)
        {
            float n = float(i);
            vec2 to = normalize(way + cross_ * (n - 1.5) * 0.42);
            float s = sin(kTurn * (turns * (0.62 + 0.36 * n) * dot(q.xz, to) - (0.17 + 0.045 * n) * t + 0.27 * n));
            float crest = 1.0 - abs(s);
            sea += (crest * crest * 1.5 - 0.6) * (0.46 - 0.09 * n);
            steep += crest * crest * (0.40 - 0.08 * n);
        }
        float level = 0.55 * (wvWalk(t, 0.45 * aim).y - 0.5) * tall + 0.02 * tall;
        float off = q.y - (level + 0.34 * tall * tanh(0.8 * amp) * sea);
        float deep = max(-off, 0.0) / tall;
        float skin = exp(-pow(off / (off > 0.0 ? 0.5 * wide : 0.9 * wide), 2.0));
        float dance = wvCaustic(q, t);
        float under = smoothstep(0.04, -0.04, off) * (0.18 + 0.34 * exp(-4.0 * deep) + 0.60 * dance * exp(-1.6 * deep));
        /* The sea throws its light up at the ceiling. */
        float above = smoothstep(-0.04, 0.04, off) * lit * (0.05 + 0.24 * dance) * exp(-1.4 * max(off, 0.0) / tall);
        float top = foam * smoothstep(0.40, 0.95, steep + 0.4 * (vfxNoise3(q * 8.0 + vec3(0.4 * t, 0.0, 0.0)) - 0.5)) * skin;
        float v = (max(0.62 * skin, under) + above + 0.45 * top) * there;
        vfxAddLight(sum, v, clamp(0.88 - 1.55 * deep + 0.30 * (drift - 0.5) - 0.30 * above + 0.2 * top, 0.0, 1.0));
        white = 0.85 * top * top * wall;
    }
    else if(mode == 4)
    {
        int layout_id = int(clamp(u_params[11], 0.0, 7.0) + 0.5);
        vec3 to = layout_id == 0 ? vec3(0.75 * turns * along, 0.465 * turns * along, 97.0) : vfxRun(layout_id, p01, 0.75 * turns, 0.62);
        float sway = (layout_id == 3 ? 0.0 : 0.16 * p01.y) + 0.10 * (drift - 0.5) - 0.25 * t;
        float run = to.x + sway;
        float roll = pow(0.5 + 0.5 * cos(kTurn * run), mix(2.6, 0.8, thick));
        float low = clamp(0.42 / amp, 0.12, 0.70);
        float v = mix(low, 0.80, roll) * there;
        vfxAddLight(sum, v, vfxLoop01(to.y + 0.62 * sway + 0.10 * p01.y));
        white = 0.10 * roll * roll * wall;
    }
    else if(mode == 5)
    {
        float reach = wvReach(way);
        float long_ = size * mix(1.25, 0.8, freq);
        float rough = vfxNoise3(vec3(q.x, 0.0, q.z) * 3.2 + vec3(0.0, 0.5 * t, 0.0)) - 0.5;
        float swell = wvSwell(along + 0.22 * rough, t, reach, long_);
        float off = q.y + 0.5 * tall - (0.13 * tall + swell + 0.10 * tall * rough);
        float deep = max(-off, 0.0) / tall;
        float skin = exp(-pow(off / (off > 0.0 ? 0.45 * wide : 0.9 * wide), 2.0));
        float in_ = smoothstep(0.05, -0.05, off);
        float up = smoothstep(0.10, 0.45, swell / tall);
        /* Light shines through the wave: streaks that are drawn up its face. */
        float streak = vfxNoise3(vec3(dot(q.xz, vec2(-way.y, way.x)) * 6.0, q.y * 1.6 - 1.1 * t, along * 2.0));
        float body = in_ * (0.16 + (0.16 + 0.55 * up) * exp(-3.2 * deep) * (0.45 + 1.0 * streak));
        float top = foam * skin * (0.25 + 0.75 * up) * smoothstep(0.25, 0.70, vfxNoise3(q * 7.0 + vec3(0.0, -0.9 * t, 0.0)) + 0.35 * up);
        float glow = 0.20 * lit * up * (1.0 - in_) * exp(-max(off, 0.0) / (0.40 * tall));
        float v = (max(0.55 * skin, body) + 0.45 * top + glow) * there;
        vfxAddLight(sum, v, clamp(0.10 + 0.50 * up + 0.42 * exp(-5.0 * deep) * up + 0.30 * (streak - 0.5) + 0.25 * top, 0.0, 1.0));
        white = 0.85 * top * top * wall;
    }
    else
    {
        int many = int(clamp(u_params[5], 2.0, 12.0) + 0.5);
        float round_ = atan(q.z, q.x);
        KEEP_LOOP for(int i = 0; i < many; ++i)
        {
            float n = float(i);
            float r = wvRand(n, 0.0, 20.0);
            float home = (n + 0.5) / float(many);
            if(u_light_count > 0) home = mix(home, vfxLightPlace(fract(0.381966 * n + 0.13)).y, 0.8 * aim);
            home = mix(0.10, 0.90, home);
            /* Whole numbers of waves go round, so a string has no seam. It swings hard, dies down and is plucked again. */
            float knots = floor(2.0 + 2.0 * r + 4.0 * freq / size + 0.5);
            float pluck = 0.35 + 0.65 * pow(0.5 + 0.5 * sin(0.55 * t + kTurn * wvRand(n, 0.0, 21.0)), 1.5);
            float goes = mod(n, 2.0) < 0.5 ? 1.0 : -1.0;
            float swing = sin(knots * round_ + goes * 1.5 * t + 4.0 * r) * 0.70 + sin((knots + 1.0) * round_ - goes * 1.1 * t) * 0.30;
            float off = q.y - ((home - 0.5) + 0.24 * tanh(amp) * pluck * swing) * tall;
            float w = 0.55 * wide * size + 0.01;
            float line = exp(-pow(off / w, 2.0));
            float halo = 0.22 * exp(-abs(off) / (3.0 * w));
            float beat = 0.55 + 0.75 * pluck * (0.5 + 0.5 * sin(round_ * 2.0 - goes * 1.2 * t + 5.0 * r));
            float v = (0.70 * line * beat + 0.8 * halo) * there;
            vfxAddLight(sum, v, vfxLoop01(0.381966 * n * 1.3 + 0.35 * swing * pluck + 0.05 * t));
            white = max(white, 0.22 * line * line * beat * pluck * wall);
        }
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float big = 1.10 * sum.x;
    float own = 1.9 * dots.x;
    float glow = 4.0 * far.x;
    glow = 0.25 * glow / (0.8 + glow) * lit * mix(0.05, 1.0, wall);
    float wash = 0.08 * lit * wall * (0.3 + 1.2 * drift);
    float light = big + own + glow + wash;
    float tone = (big * vfxLightHue(sum) + own * dots.y + glow * far.y + wash * vfxLoop01(drift * 2.0 + 0.05 * t)) / max(light, 1e-4);
    tone = 0.5 + (tone - 0.5) * 1.25 + 0.20 * (drift - 0.5);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(max(white * min(big, 1.0), dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.80), 1.0);
}
