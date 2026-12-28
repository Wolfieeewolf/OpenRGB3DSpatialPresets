# Name
name: Audio Party
class: AudioParty
category: Audio
description: For disco nights and silly fun - chasing bulbs, a mirror ball, confetti on the beat, and jelly blobs that hop about
audio_preset: beat
global: audio speed brightness size fps color surface bands
resolution: 48
speed: 40
particles: 2048
instances: 4
pattern_label: Mode:
pattern_key: party
pattern: Chasing bulbs | Simple: fairground bulbs that take turns, one step for every beat.
pattern: Mirror ball | Dots of light wander round your walls, floor and ceiling.
pattern: Confetti | Every beat throws a handful of paper in the air.
pattern: Jelly blobs | Fat blobs hop on the beat, squash when they land, and wobble.
slider: how_many 1 8 5 @party:3 | How many: | How many blobs there are
slider: paper 10 100 70 unit pct @party:2 | Paper: | How much confetti a beat throws
slider: onset_trigger 5 95 25 unit pct @party:0,2,3 | Beat trigger: | How hard a beat must hit. Raise it to skip the quiet ones.
slider: aim 0 100 50 unit pct @party:2,3 | Near your lights: | How much it happens at your lights (0 = anywhere in the room)
slider: room_light 0 100 20 unit pct | Room light: | A soft glow behind it all that follows the music (0 = dark)
param: motion_clock
param: pattern
param: size_star
param: audio_fill
param: audio_tboost
param: audio_beat_run
param: audio_part kick
param: audio_part bass
param: audio_part snare
param: audio_part hats
param: audio_part vocals
param: audio_part melody
param: unit room_light
param: raw how_many
param: unit paper
param: unit aim
colors: FF3D6E FFB52E F7FF3D 35E08C 2EB8FF B34DFF
finish: light

# Effect
/* Everything is measured in true proportions (p01 * u_shape.xyz). */
const float kTurn = 6.2831853;

int auMode() { return int(clamp(u_params[1], 0.0, 3.0) + 0.5); }
float auSize() { return clamp(u_params[2], 0.35, 2.5); }
float auReach() { return 0.5 * length(u_shape.xyz); }
float auRand(float a, float b, float salt) { return vfxHash31(vec3(a, mod(b, 311.0), salt)); }
/* Kick, bass, snare, hats, vocals, melody. */
float auPart(int i) { return clamp(u_params[6 + i], 0.0, 1.0); }
/* The light belongs on walls and things, the air only gets a breath of it. */
float auThere(vec3 p01)
{
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    return mix(0.08, 1.0, max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01)));
}
/* Never thinner than the gap between two lights. */
float auWide(float wanted) { return max(wanted, 0.8 * min(u_light_gap, 0.2)); }
/* 0..1 along the longest way of the floor. */
float auLong(vec3 p01) { return u_shape.x >= u_shape.z ? p01.x : p01.z; }
/* After the 16 params above come the five newest beats, age and strength of each, then the number of each. */
float paAge(int i) { return u_params[16 + 2 * i]; }
float paHit(int i) { return 0.5 + 0.5 * clamp(u_params[17 + 2 * i], 0.0, 1.0); }
float paBeat(int i) { return floor(u_params[26 + i] + 0.5); }

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(auMode() != 2 || auRand(n, 0.0, 20.0) > clamp(u_params[14], 0.0, 1.0)) return;
    /* Every piece belongs to one of five beats in a row, so a new beat leaves the others falling. */
    int which = -1;
    KEEP_LOOP for(int k = 0; k < 5; ++k)
    {
        if(paAge(k) >= 0.0 && int(mod(paBeat(k), 5.0)) == i % 5 && which < 0) which = k;
    }
    if(which < 0) return;
    float age = paAge(which);
    float beat = paBeat(which);
    float life = mix(1.0, 2.4, auRand(n, beat, 25.0));
    if(age > life) return;
    float reach = auReach();
    vec3 r3 = vec3(auRand(n, beat, 21.0), auRand(n, beat, 22.0), auRand(n, beat, 23.0));
    /* Three handfuls a beat. */
    float hand = floor(3.0 * auRand(n, beat, 27.0));
    vec3 from = vec3(auRand(hand, beat, 1.0), 0.15 + 0.5 * auRand(hand, beat, 2.0), auRand(hand, beat, 3.0));
    if(u_light_count > 0) from = mix(from, vfxLightPlace(auRand(hand, beat, 4.0)), clamp(u_params[15], 0.0, 1.0));
    vec3 way = normalize(vec3(r3.x * 2.0 - 1.0, 0.5 + r3.y, r3.z * 2.0 - 1.0));
    float gone = 1.0 - exp(-3.2 * age);
    vec3 at = from * u_shape.xyz + way * 0.75 * reach * sqrt(auSize()) * gone * mix(0.4, 1.0, r3.y) * paHit(which);
    /* Paper falls slowly and swings. */
    at.y -= 0.34 * reach * max(age - 0.25, 0.0);
    at.xz += 0.07 * vec2(sin(5.0 * age + kTurn * r3.x), cos(4.3 * age + kTurn * r3.y)) * gone;
    float e = age / life;
    float turn = 0.65 + 0.35 * sin(kTurn * (1.1 * age + r3.z));
    a = vec4(at / u_shape.xyz, 0.026);
    b = vec4(2.4 * smoothstep(0.0, 0.07, age) * smoothstep(1.0, 0.6, e) * turn, auRand(n, beat, 28.0), 0.2 * turn, 0.0);
    c = vec4(at / u_shape.xyz, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = auMode();
    float t = u_params[0];
    float clock = u_params[4];
    float beats = u_params[5];
    float size = auSize();
    float reach = auReach();
    vec3 q = p01 * u_shape.xyz;
    float there = auThere(p01);
    vec3 sum = vec3(0.0);
    float white = 0.0;

    if(mode == 0)
    {
        float off;
        float along = vfxAlongWalls(p01, off) + 0.8 * q.y;
        float cell = max(0.20 * size, 2.0 * auWide(0.0));
        float at = along / cell;
        float id = floor(at);
        /* Three take turns: one comes up while the one before goes down. */
        float turn = mod(id - beats - 0.6 * clock, 3.0);
        float on = max(smoothstep(1.0, 0.1, turn), smoothstep(2.1, 3.0, turn));
        float bulb = 0.35 + 0.65 * exp(-pow((fract(at) - 0.5) / 0.30, 2.0));
        float v = bulb * (0.12 + on * (0.75 + 0.5 * auPart(0)));
        vfxAddLight(sum, 1.3 * v * there, vfxHash11(mod(id, 512.0) + 5.0));
        white = 0.35 * on * smoothstep(0.7, 1.0, bulb) * there;
    }
    else if(mode == 1)
    {
        /* Seen from the ball under the ceiling, every mirror throws one dot. */
        vec3 d = q - vec3(0.5, 0.92, 0.5) * u_shape.xyz;
        float far_ = length(d);
        float up = acos(clamp(d.y / max(far_, 1e-3), -1.0, 1.0));
        float rows = floor(11.0 / size + 0.5);
        float row = floor(up / 3.14159265 * rows);
        float mid = (row + 0.5) / rows * 3.14159265;
        float cols = max(3.0, floor(2.0 * rows * sin(mid) + 0.5));
        float turn = fract((atan(d.z, d.x) + 0.55 * clock + 0.06 * t + 0.4 * auRand(row, 0.0, 2.0)) / kTurn) * cols;
        float col = floor(turn);
        vec2 off = vec2((fract(turn) - 0.5) * kTurn / cols * sin(mid), up - mid) * far_;
        float w = auWide(0.055 * (0.6 + far_ / reach) * size);
        float r = auRand(row, col, 7.0);
        float dot_ = exp(-dot(off, off) / (w * w));
        float shine = 0.45 + 0.55 * smoothstep(-0.2, 0.9, sin(kTurn * (r + 0.23 * t * (0.5 + r))));
        float v = 1.8 * dot_ * shine * (0.5 + 0.6 * max(auPart(0), max(auPart(3), auPart(5))));
        vfxAddLight(sum, v * there, vfxLoop01(2.0 * r + 0.15 * beats));
        white = 0.6 * dot_ * shine * there;
        vfxAddLight(sum, 0.16 * auPart(1) * there, vfxLoop01(p01.y + 0.15 * beats));
    }
    else if(mode == 2)
    {
        vec3 dots = particlesAt(p01);
        vec3 far = particlesLight(p01);
        float spill = 14.0 * far.x;
        vfxAddLight(sum, 2.3 * dots.x, dots.y);
        vfxAddLight(sum, 0.75 * spill / (0.8 + spill) * there, far.y);
        white = dots.z * clamp(2.0 * dots.x, 0.0, 1.0);
    }
    else
    {
        float many = clamp(floor(u_params[13] + 0.5), 1.0, 8.0);
        float aim = clamp(u_params[15], 0.0, 1.0);
        KEEP_LOOP for(int i = 0; i < 8; ++i)
        {
            float who = float(i);
            if(who >= many) continue;
            /* Half of them hop on this beat, the others on the next. */
            float hop = beats * 0.5 + 0.5 * mod(who, 2.0);
            float n = floor(hop);
            float f = smoothstep(0.0, 1.0, clamp(2.0 * fract(hop), 0.0, 1.0));
            vec3 a = vec3(auRand(who, n, 1.0), 0.12, auRand(who, n, 2.0));
            vec3 b = vec3(auRand(who, n + 1.0, 1.0), 0.12, auRand(who, n + 1.0, 2.0));
            if(u_light_count > 0)
            {
                a = mix(a, vfxLightPlace(auRand(who, n, 3.0)), aim);
                b = mix(b, vfxLightPlace(auRand(who, n + 1.0, 3.0)), aim);
            }
            vec3 at = mix(a, b, f);
            float air = 4.0 * f * (1.0 - f);
            at.y += 0.30 * air;
            float w = auWide(0.26 * reach * size * mix(0.7, 1.1, auRand(who, 0.0, 6.0)));
            vec3 off = q - at * u_shape.xyz;
            /* Long in the air, flat on the ground, and never quite still. */
            float squash = 0.10 * sin(7.0 * t + 2.0 * who) + 0.35 * air - 0.18 * (1.0 - air) * auPart(0);
            off *= vec3(1.0 + 0.5 * squash, 1.0 - 0.6 * squash, 1.0 + 0.5 * squash);
            off += 0.10 * w * sin(vec3(5.0, 6.0, 5.5) * off.yzx / w + 3.0 * t + who);
            float far_ = length(off) / w;
            float skin = exp(-pow((far_ - 0.85) / 0.30, 2.0));
            float inside = smoothstep(1.15, 0.5, far_);
            float v = 1.25 * max(0.65 * inside, skin) + 0.12 * exp(-1.5 * far_);
            vfxAddLight(sum, v, (who + 0.5) / many);
            white = max(white, 0.55 * exp(-pow(length(off - vec3(-0.3, 0.4, -0.3) * w) / (0.28 * w), 2.0)));
        }
    }

    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 0.3 * t, 5.0));
    float wash = u_params[12] * (0.05 + 0.25 * auPart(1)) * (0.4 + drift) * there;
    float light = sum.x + wash;
    float tone = (sum.x * vfxLightHue(sum) + wash * drift) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(white, 0.0, 0.65), 1.0);
}
