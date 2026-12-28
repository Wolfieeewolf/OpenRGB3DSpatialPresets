# Name
name: Note Sparkle
class: NoteSparkle
category: Audio
description: Every note of the tune lights up in your room - soft twinkles, fireflies, notes that rise like lanterns, or a halo that turns round you
audio_preset: notes
global: audio speed brightness detail size fps color surface bands
resolution: 48
speed: 40
particles: 2048
instances: 5
pattern_label: Mode:
pattern_key: sparkle
pattern: Twinkles | Simple: every note lights a few soft spots at your lights.
pattern: Fireflies | Every note lets go a swarm that drifts off and burns out.
pattern: Rising notes | Notes float up from the floor, low ones on the left, high ones on the right.
pattern: Halo | Notes circle round you, each with a tail.
pattern: Chord | The notes that sound share your lights out between them, the loudest gets the most. Good on one strip.
combo: note_colour 0 @sparkle:0,1,2,3 | Note colour: | What picks the colour of a note
option: By pitch | The same note always has the same colour.
option: One each | Every note takes the next colour.
option: Blend | Every note runs on through your colours.
slider: onset_trigger 5 95 22 unit pct @sparkle:0,1,2,3 | Note trigger: | How loud a note must be. Raise it to skip the quiet ones.
slider: sparks 0 100 60 unit pct @sparkle:1,2,3 | Sparks: | How many sparks a note has
slider: swirl 0 100 45 unit pct @sparkle:1,2,3 | Swirl: | How much the sparks wander about
slider: aim 0 100 70 unit pct @sparkle:0,1 | Near your lights: | How much the notes play at your lights (0 = anywhere in the room)
slider: room_light 0 100 40 unit pct | Room light: | A soft glow that follows the tune (0 = dark)
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: audio_pulse_speed
param: combo note_colour
param: unit sparks
param: unit swirl
param: unit aim
param: unit room_light
param: audio_mid_val
param: audio_note 0
param: audio_note 1
param: audio_note 2
param: audio_note 3
param: audio_note 4
param: audio_note 5
param: audio_note 6
param: audio_note 7
param: audio_note 8
param: audio_note 9
param: audio_note 10
param: audio_note 11
colors: 4FA3FF 7CF5D0 FFE27A FF8FB1 B07CFF
finish: light

# Effect
/* Places are 0..1 of the box, everything else is measured in true proportions (p01 * u_shape.xyz).
   After the 23 params above come the five newest notes: age and strength of each, the number of each,
   then the pitch of each, 0..1 round the scale. */
const float kTurn = 6.2831853;

int nsMode() { return int(clamp(u_params[1], 0.0, 4.0) + 0.5); }
float nsSize() { return clamp(u_params[2], 0.35, 2.5); }
float nsReach() { return 0.5 * length(u_shape.xyz); }
float nsAge(int i) { return u_params[23 + 2 * i]; }
float nsHit(int i) { return 0.5 + 0.5 * clamp(u_params[24 + 2 * i], 0.0, 1.0); }
float nsNumber(int i) { return floor(u_params[33 + i] + 0.5); }
float nsPitch(int i) { return clamp(u_params[38 + i], 0.0, 1.0); }
float nsRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }
float nsPace() { return 0.5 + 4.5 * u_params[4]; }

/* There are only five notes at a time: the oldest makes room gently when a new one comes. */
float nsStay(int i) { return 1.0 - smoothstep(2.6, 4.0, float(i) - 1.0 + smoothstep(0.0, 0.18, nsAge(0))); }

vec3 nsSpot(float note, float k)
{
    vec3 spot = 0.08 + 0.84 * vec3(nsRand(k, note, 1.0), nsRand(k, note, 2.0), nsRand(k, note, 3.0));
    if(u_light_count > 0) spot = mix(spot, vfxLightPlace(nsRand(k, note, 4.0)), clamp(u_params[8], 0.0, 1.0));
    return spot;
}

/* Where in the colours: run is how far through its life the note is. */
float nsHue(int i, float run)
{
    int how = int(clamp(u_params[5], 0.0, 2.0) + 0.5);
    float own = 0.381966 * mod(nsNumber(i), 21.0);
    if(how == 0) return vfxLoop01(nsPitch(i) * 2.0 + 0.04 * run);
    if(how == 1) return vfxLoop01(2.0 * own + 0.04 * run);
    return vfxLoop01(2.0 * own + 0.9 * run);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = nsMode();
    float n = float(i);
    if(mode == 0 || mode == 4 || nsRand(n, 0.0, 20.0) > clamp(u_params[6], 0.0, 1.0)) return;
    /* Every spark belongs to one of five notes in a row, so a new note leaves the others flying. */
    int which = -1;
    KEEP_LOOP for(int k = 0; k < 5; ++k)
    {
        if(nsAge(k) >= 0.0 && int(mod(nsNumber(k), 5.0)) == i % 5 && which < 0) which = k;
    }
    if(which < 0) return;
    float age = nsAge(which);
    float note = nsNumber(which);
    float hit = nsHit(which);
    float life = mix(0.7, 2.2, nsRand(n, note, 25.0));
    if(age > life || nsRand(n, note, 26.0) > hit) return;
    float reach = nsReach();
    float e = age / life;
    float go = age * nsPace();
    float swirl = clamp(u_params[7], 0.0, 1.0);
    vec3 r3 = vec3(nsRand(n, note, 21.0), nsRand(n, note, 22.0), nsRand(n, note, 23.0));
    vec3 way = normalize(r3 * 2.0 - 1.0 + 1e-3);
    float wide = sqrt(nsSize());
    vec3 at;
    vec3 tail;
    if(mode == 1)
    {
        vec3 from = nsSpot(note, floor(4.0 * nsRand(n, note, 27.0))) * u_shape.xyz;
        at = from + way * 0.45 * reach * wide * (1.0 - exp(-1.6 * go)) * r3.z;
        at += 0.35 * swirl * (1.0 - exp(-go)) * vfxCurl3(at * 2.2 + vec3(0.0, 0.5 * go, note));
        tail = way * 0.04;
    }
    else if(mode == 2)
    {
        vec3 from = vec3(mix(0.06, 0.94, nsPitch(which)), 0.0, r3.y);
        from.x += 0.10 * wide * (r3.x - 0.5);
        at = from * u_shape.xyz;
        at.y += u_shape.y * 0.75 * go * mix(0.5, 1.1, r3.z);
        at.xz += 0.16 * swirl * vec2(sin(3.0 * go + kTurn * r3.x), cos(2.6 * go + kTurn * r3.y)) * smoothstep(0.0, 0.5, go);
        tail = vec3(0.0, 0.10, 0.0);
    }
    else
    {
        /* Out on a slanted circle; the rest of the swarm trails behind the first. */
        float lag_ = 0.9 * r3.x * r3.x;
        float turn = kTurn * nsRand(note, 0.0, 30.0) + (mod(note, 2.0) < 0.5 ? 1.0 : -1.0) * (1.8 * go - lag_);
        float tilt = 0.9 * (nsRand(note, 0.0, 31.0) - 0.5);
        vec3 round_ = vec3(cos(turn), sin(turn) * tilt, sin(turn));
        at = (0.5 + round_ * vec3(0.46, 0.46, 0.46) * min(wide, 1.05)) * u_shape.xyz;
        at.y += u_shape.y * 0.5 * (nsPitch(which) - 0.5);
        at += 0.10 * (0.25 + swirl) * way * (0.4 + lag_);
        tail = vec3(-sin(turn), 0.0, cos(turn)) * 0.06;
    }
    float fade = smoothstep(0.0, 0.08, age) * smoothstep(1.0, 0.4, e) * nsStay(which);
    /* Fireflies glow up and down slowly, each at its own pace. */
    fade *= mode == 1 ? 0.65 + 0.35 * sin(kTurn * (0.7 * go + r3.x)) : 1.0;
    a = vec4(at / u_shape.xyz, 0.015);
    b = vec4(1.6 * fade * hit, nsHue(which, e), 0.45 * (1.0 - e), 0.0);
    c = vec4((at - tail) / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = nsMode();
    float t = u_params[0];
    float size = sqrt(nsSize());
    float fine = clamp(u_params[3], 0.0, 1.0);
    float lit = clamp(u_params[9], 0.0, 1.0);
    float tune = clamp(u_params[10], 0.0, 1.0);
    float reach = nsReach();
    vec3 q = p01 * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    /* The light belongs on walls and things, the air only gets a breath of it. */
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.08, 1.0, wall);

    if(mode == 4)
    {
        /* The notes lie side by side along the longest way, each as wide as it is loud, and drift on slowly. */
        float all_ = 1e-3;
        float most = 0.0;
        KEEP_LOOP for(int i = 0; i < 12; ++i)
        {
            float a = clamp(u_params[11 + i], 0.0, 1.0);
            all_ += a;
            most = max(most, a);
        }
        float along = u_shape.x >= max(u_shape.y, u_shape.z) ? p01.x : (u_shape.y >= u_shape.z ? p01.y : p01.z);
        float at = fract(0.85 * along / size + 0.05 * t) * all_;
        float soft = 0.035 * all_;
        vec3 mix_ = vec3(0.0);
        float edge = 0.0;
        KEEP_LOOP for(int i = 0; i < 12; ++i)
        {
            float a = clamp(u_params[11 + i], 0.0, 1.0);
            float wide = a;
            float mine = smoothstep(edge - soft, edge + soft, at) * smoothstep(edge + wide + soft, edge + wide - soft, at) * smoothstep(0.0, 0.10, a);
            vfxAddLight(mix_, mine * (0.40 + 0.6 * a), vfxLoop01(float(i) / 6.0));
            edge += wide;
        }
        float glow = mix(0.75, 1.15, vfxNoise3(q * 2.5 + vec3(0.0, 0.6 * t, 1.0)));
        float base_ = lit * 0.12;
        out_color = vec4(1.0 - exp(-1.7 * (mix_.x * smoothstep(0.0, 0.25, most) * glow + base_)),
                         mix(0.5, clamp(vfxLightHue(mix_), 0.0, 1.0), smoothstep(0.0, 0.05, mix_.x)), 0.10 * mix_.x * glow * most, 1.0);
        return;
    }

    vec3 sum = vec3(0.0);
    float white = 0.0;
    KEEP_LOOP for(int i = 0; i < 5; ++i)
    {
        float age = nsAge(i);
        if(age < 0.0) continue;
        float note = nsNumber(i);
        float die = smoothstep(0.0, 0.20, age) * exp(-0.55 * nsPace() * age) * nsHit(i) * nsStay(i);
        float v = 0.0;
        if(mode == 0)
        {
            /* More and smaller spots with Detail. */
            float spots = 3.0 + floor(4.0 * fine + 0.5);
            float wide = max(reach * mix(0.26, 0.13, fine) * size, 0.7 * min(u_light_gap, 0.2));
            KEEP_LOOP for(int k = 0; k < 7; ++k)
            {
                if(float(k) >= spots) continue;
                float off = length(q - nsSpot(note, float(k)) * u_shape.xyz) / wide;
                v = max(v, exp(-off * off) + 0.25 * exp(-1.2 * off));
            }
            v *= 1.5;
            white = max(white, 0.45 * clamp(v - 0.8, 0.0, 1.0) * die * wall);
        }
        else if(mode == 1)
        {
            KEEP_LOOP for(int k = 0; k < 4; ++k)
            {
                float off = length(q - nsSpot(note, float(k)) * u_shape.xyz) / (0.16 * reach * size);
                v = max(v, 0.7 * exp(-off * off));
            }
        }
        else if(mode == 2)
        {
            /* The key that was struck: a glow on the floor, and up the wall behind the sparks. */
            float x = (p01.x - mix(0.06, 0.94, nsPitch(i))) * u_shape.x / (0.13 * reach * size + 0.4 * min(u_light_gap, 0.12));
            float up = p01.y - 0.55 * age * nsPace();
            v = exp(-x * x) * (0.9 * exp(-5.0 * p01.y) + 0.7 * exp(-pow(up / 0.16, 2.0)));
        }
        else
        {
            float side = p01.y - 0.5 - 0.5 * (nsPitch(i) - 0.5);
            /* The light of the swarm on the wall behind it, going round with it. */
            float turn = kTurn * nsRand(note, 0.0, 30.0) + (mod(note, 2.0) < 0.5 ? 1.0 : -1.0) * (1.8 * age * nsPace() - 0.2);
            float ahead = dot(normalize(p01.xz - 0.5 + 1e-4), vec2(cos(turn), sin(turn)));
            v = 1.4 * exp(-pow(side / (0.22 * size), 2.0)) * exp(-3.0 * (1.0 - ahead));
        }
        vfxAddLight(sum, v * die * there, nsHue(i, 0.5 * age));
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float big = 1.1 * sum.x;
    float own = 2.2 * dots.x;
    float spill = 6.0 * far.x;
    spill = 0.35 * spill / (0.8 + spill) * there;
    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 9.0, 0.4 * t));
    float wash = lit * wall * (0.04 + 0.20 * tune) * (0.35 + 1.1 * drift);
    float light = big + own + spill + wash;
    float base = nsAge(0) >= 0.0 ? nsHue(0, 0.0) : 0.5;
    float tone = (big * vfxLightHue(sum) + own * dots.y + spill * far.y + wash * vfxLoop01(base + 0.5 * drift)) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0),
                     clamp(max(white, dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.7), 1.0);
}
