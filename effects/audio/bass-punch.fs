# Name
name: Bass Punch
class: BassPunch
category: Audio
description: Every kick hits your room - light that jumps up the walls, blasts with sparks, walls of air that roll past you, and a floor that cracks open
audio_preset: low_punch
global: audio speed brightness detail size fps color surface bands
resolution: 48
speed: 40
particles: 2560
instances: 5
pattern_label: Mode:
pattern_key: punch
pattern: Thump | Simple: light jumps up your walls with every kick and sinks back.
pattern: Shockwave | Every kick is a blast that rolls out through the room and throws sparks.
pattern: Air push | The kick pushes a wall of air through the room, right past you.
pattern: Ground crack | The floor and walls crack open, glow from inside and spit embers.
combo: punch_from 0 | Comes from: | Where the kick hits from
option: As made | Thump, Shockwave and Ground crack from the floor, Air push from the front.
option: Floor
option: Ceiling
option: Left
option: Right
option: Front
option: Back
option: Takes turns | Every kick from another side.
combo: punch_colour 0 | Kick colour: | How the kicks go through your colours
option: Blend | Every kick starts at another colour and runs on through the rest.
option: One each | Every kick has a colour of its own.
option: Always the same | All kicks run through the same colours.
slider: onset_trigger 5 95 34 unit pct | Beat trigger: | How hard a kick must hit. Raise it to skip the quiet ones.
slider: sparks 0 100 60 unit pct @punch:1,2,3 | Sparks: | How many sparks a kick throws
slider: aim 0 100 50 unit pct @punch:1,3 | Near your lights: | How much the kicks land at your lights (0 = in the middle of that side)
slider: room_light 0 100 50 unit pct | Room light: | A soft glow that follows the bass between the kicks (0 = dark)
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: audio_sharpness
param: audio_pulse_speed
param: audio_pulse_decay
param: combo punch_from
param: combo punch_colour
param: unit sparks
param: unit aim
param: unit room_light
param: audio_bass
colors: FF2E4D FF8A2E FFD84A 35E0C8 3A7BFF
finish: light

# Effect
/* Places are 0..1 of the box, everything else is measured in true proportions (p01 * u_shape.xyz).
   After the 13 params above come the five newest kicks: age and strength of each, then the number of each. */
const float kTurn = 6.2831853;

int bpMode() { return int(clamp(u_params[1], 0.0, 3.0) + 0.5); }
float bpSize() { return clamp(u_params[2], 0.35, 2.5); }
float bpReach() { return 0.5 * length(u_shape.xyz); }
float bpAge(int i) { return u_params[13 + 2 * i]; }
float bpHit(int i) { return 0.45 + 0.55 * clamp(u_params[14 + 2 * i], 0.0, 1.0); }
float bpBeat(int i) { return floor(u_params[23 + i] + 0.5); }
float bpRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }

/* How far a kick has come, 0..1: fast at first, then it runs out of breath. */
float bpGone(float age) { return 1.0 - exp(-(0.9 + 8.0 * u_params[5]) * max(age, 0.0)); }
/* It hits within three or four frames, not in one, and dies away. */
float bpFade(float age, float slower) { return smoothstep(-0.02, 0.10, age) * exp(-1.4 * u_params[6] * slower * max(age, 0.0)); }

/* Which side a kick comes from. x = axis, y = 1 at its far end. */
ivec2 bpSide(float beat)
{
    int pick = int(clamp(u_params[7], 0.0, 7.0) + 0.5);
    if(pick == 0) return bpMode() == 2 ? ivec2(2, 0) : ivec2(1, 0);
    if(pick == 7)
    {
        int turn = int(mod(beat, 6.0));
        if(turn == 0) return ivec2(0, 0);
        if(turn == 1) return ivec2(0, 1);
        if(turn == 2) return ivec2(2, 0);
        if(turn == 3) return ivec2(2, 1);
        return ivec2(1, turn - 4);
    }
    if(pick == 1) return ivec2(1, 0);
    if(pick == 2) return ivec2(1, 1);
    if(pick == 3) return ivec2(0, 0);
    if(pick == 4) return ivec2(0, 1);
    return ivec2(2, pick - 5);
}
/* On that side, in its middle or by one of the lights. */
vec3 bpSpot(float beat)
{
    ivec2 side = bpSide(beat);
    vec3 spot = 0.5 + (vec3(bpRand(beat, 0.0, 1.0), bpRand(beat, 0.0, 2.0), bpRand(beat, 0.0, 3.0)) - 0.5) * 0.30;
    if(u_light_count > 0) spot = mix(spot, vfxLightPlace(bpRand(beat, 0.0, 4.0)), clamp(u_params[10], 0.0, 1.0));
    float edge = side.y == 1 ? 0.97 : 0.03;
    if(side.x == 0) spot.x = edge;
    else if(side.x == 1) spot.y = edge;
    else spot.z = edge;
    return spot;
}
vec3 bpInto(ivec2 side)
{
    float way = side.y == 1 ? -1.0 : 1.0;
    return side.x == 0 ? vec3(way, 0.0, 0.0) : (side.x == 1 ? vec3(0.0, way, 0.0) : vec3(0.0, 0.0, way));
}

/* Where in the colours: run is how far along the kick this is. */
float bpHue(float beat, float run)
{
    int how = int(clamp(u_params[8], 0.0, 2.0) + 0.5);
    float own = 0.381966 * mod(beat, 21.0);
    if(how == 1) return vfxLoop01(2.0 * own + 0.06 * run);
    if(how == 2) return vfxLoop01(0.02 + 0.95 * run);
    return vfxLoop01(2.0 * own + 0.85 * run);
}

/* Glowing cracks: thin lines between lumps of stone, and finer ones between those. */
float bpCracks(vec3 q, float fine, float wide)
{
    float big = abs(vfxNoise3(q * 2.6) - 0.5);
    float small_ = abs(vfxNoise3(q * 6.0 + 7.0) - 0.5);
    float v = exp(-pow(big / (0.040 * wide), 1.5));
    return max(v, fine * 0.75 * exp(-pow(small_ / (0.035 * wide), 1.5)) * smoothstep(0.22, 0.05, big));
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = bpMode();
    float n = float(i);
    if(mode == 0 || bpRand(n, 0.0, 20.0) > clamp(u_params[9], 0.0, 1.0)) return;
    /* Every spark belongs to one of five kicks in a row, so a new kick leaves the others flying. */
    int which = -1;
    KEEP_LOOP for(int k = 0; k < 5; ++k)
    {
        if(bpAge(k) >= 0.0 && int(mod(bpBeat(k), 5.0)) == i % 5 && which < 0) which = k;
    }
    if(which < 0) return;
    float age = bpAge(which);
    float beat = bpBeat(which);
    float hit = bpHit(which);
    float life = mix(0.5, 1.5, bpRand(n, beat, 25.0));
    if(age > life || bpRand(n, beat, 26.0) > hit) return;
    float reach = bpReach();
    float gone = bpGone(age);
    float e = age / life;
    ivec2 side = bpSide(beat);
    vec3 into = bpInto(side);
    vec3 r3 = vec3(bpRand(n, beat, 21.0), bpRand(n, beat, 22.0), bpRand(n, beat, 23.0));
    float slow = mix(0.35, 1.0, bpRand(n, beat, 24.0));
    vec3 at;
    vec3 way;
    if(mode == 1)
    {
        way = normalize(r3 * 2.0 - 1.0 + 0.9 * into + 1e-3);
        at = bpSpot(beat) * u_shape.xyz + way * 1.5 * reach * sqrt(bpSize()) * gone * slow;
        at.y -= 0.5 * age * age;
    }
    else if(mode == 2)
    {
        /* Dust that the air takes along. */
        way = into;
        vec3 from = r3 * (1.0 - abs(into)) + (side.y == 1 ? abs(into) : vec3(0.0));
        at = from * u_shape.xyz + into * dot(abs(into), u_shape.xyz) * 1.15 * sqrt(bpSize()) * gone * mix(0.6, 1.0, slow);
        at += 0.10 * vfxCurl3(at * 2.0 + vec3(0.0, beat, age)) * gone;
    }
    else
    {
        /* Embers out of the cracks. */
        vec3 spread = (r3 - 0.5) * (1.0 - abs(into)) * 1.6 * reach * (0.25 + gone);
        way = normalize(into + 0.6 * (r3 - 0.5));
        at = bpSpot(beat) * u_shape.xyz + spread + way * 0.95 * reach * hit * slow * gone;
        at += 0.12 * e * vfxCurl3(at * 2.5 + vec3(0.0, 0.4 * age, beat));
    }
    float fade = smoothstep(0.0, 0.05, age) * smoothstep(1.0, 0.35, e);
    a = vec4(at / u_shape.xyz, 0.014);
    b = vec4(1.6 * fade * hit, bpHue(beat, 0.7 * e + 0.25 * r3.x), 0.55 * (1.0 - e), 0.0);
    c = vec4((at - way * 0.08 * (1.0 - e)) / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = bpMode();
    float t = u_params[0];
    float size = sqrt(bpSize());
    float fine = clamp(u_params[3], 0.0, 1.0);
    float lit = clamp(u_params[11], 0.0, 1.0);
    float bass = clamp(u_params[12], 0.0, 1.0);
    float reach = bpReach();
    vec3 q = p01 * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    /* The light belongs on walls and things, the air only gets a breath of it. */
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.08, 1.0, wall);
    float wide = max(reach * 0.16 / pow(clamp(u_params[4], 0.2, 5.0), 0.7), 0.5 * min(u_light_gap, 0.12));
    float cracks = mode == 3 ? bpCracks(q, fine, clamp(1.3 * wide / (0.16 * reach), 0.6, 3.0)) : 0.0;
    float rough = vfxNoise3(q / reach * mix(2.0, 5.5, fine) + vec3(0.0, 0.7 * t, 3.0)) - 0.5;

    vec3 sum = vec3(0.0);
    float white = 0.0;
    float stay = 1.0;
    KEEP_LOOP for(int i = 0; i < 5; ++i)
    {
        float age = bpAge(i);
        if(age < 0.0) continue;
        float hit = bpHit(i);
        float beat = bpBeat(i);
        ivec2 side = bpSide(beat);
        vec3 axis = abs(bpInto(side));
        float across = dot(axis, u_shape.xyz);
        float deep = dot(axis, q);
        if(side.y == 1) deep = across - deep;
        float gone = bpGone(age);
        float v = 0.0;
        float run = 0.0;
        float hot = 0.0;
        if(mode == 0)
        {
            /* Up with the kick, back down like a ball. */
            float up = smoothstep(-0.03, 0.12, age) * exp(-1.5 * u_params[6] * (0.5 + 2.0 * u_params[5]) * age);
            float top = across * (0.18 + 0.92 * hit * up) * size;
            float off = deep - top - 0.18 * across * rough * up;
            float body = smoothstep(0.9 * wide, -0.9 * wide, off);
            float crest = exp(-pow(off / (0.8 * wide), 2.0));
            v = (0.55 * body + 0.65 * crest) * bpFade(age, 0.75) * hit;
            run = clamp(deep / across, 0.0, 1.0);
            hot = 0.45 * crest * crest;
        }
        else if(mode == 1)
        {
            float far_ = length(q - bpSpot(beat) * u_shape.xyz);
            float front = 2.1 * reach * size * gone;
            float off = far_ - front + 0.20 * reach * rough * gone;
            float band = exp(-pow(off / (off > 0.0 ? 0.6 * wide : 1.2 * wide), 2.0));
            float smoke = off < 0.0 ? 0.42 * exp(off / (0.45 * reach)) * (0.5 + 1.4 * smoothstep(-0.2, 0.25, rough)) : 0.0;
            float core = exp(-pow(far_ / (0.30 * reach * size), 2.0)) * exp(-5.0 * age);
            v = (max(1.15 * band, smoke) + 0.9 * core) * bpFade(age, 0.8) * hit;
            run = 0.9 * far_ / (2.1 * reach);
            hot = max(0.40 * band * band, 0.6 * core);
        }
        else if(mode == 2)
        {
            /* The middle is ahead of the sides, and thinner walls of air follow the first. */
            vec3 l = (p01 - 0.5) * u_shape.xyz * (1.0 - axis);
            float bend = 0.45 * dot(l, l) / reach;
            float off = deep + bend + 0.10 * reach * rough - 1.45 * across * size * gone;
            float first = exp(-pow(off / (off > 0.0 ? 0.6 * wide : 1.3 * wide), 2.0));
            float back1 = 0.55 * exp(-pow((off + 3.6 * wide) / (0.9 * wide), 2.0));
            float back2 = 0.30 * exp(-pow((off + 6.6 * wide) / (0.9 * wide), 2.0));
            float trail = off < 0.0 ? 0.16 * exp(off / (0.4 * across)) : 0.0;
            v = max(first, max(max(back1, back2), trail)) * 1.15 * bpFade(age, 0.6) * hit;
            run = 0.85 * deep / across;
            hot = 0.40 * first * first;
        }
        else
        {
            float far_ = length(q - bpSpot(beat) * u_shape.xyz);
            float front = 2.0 * reach * size * gone;
            float open = smoothstep(front, front - 2.0 * wide - 0.05, far_);
            /* Deepest where it hit; the glow under the stone breathes slowly. */
            float near_ = exp(-far_ / (1.1 * reach * size));
            float glow = 0.75 + 0.5 * vfxNoise3(q * 2.0 + vec3(0.0, -0.9 * t, beat));
            float under = 0.24 * exp(-pow(far_ / (0.75 * reach * size), 2.0));
            v = (2.8 * cracks * mix(0.45, 1.0, near_) * glow + under) * open * bpFade(age, 0.55) * hit;
            run = 0.8 * far_ / (2.0 * reach);
            hot = 0.55 * cracks * near_ * exp(-1.6 * age);
        }
        v *= stay;
        vfxAddLight(sum, v * there, bpHue(beat, run));
        white = max(white, hot * min(v, 1.0) * wall);
        /* A new kick pushes the ones before it away, so each one reads on its own. */
        stay *= 1.0 - 0.75 * smoothstep(0.0, 0.30, age);
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float big = 1.1 * sum.x;
    float own = 2.0 * dots.x;
    float spill = 5.0 * far.x;
    spill = 0.22 * spill / (0.8 + spill) * there;
    /* Between the kicks: a low glow that follows the bass, more of it near the side they come from. */
    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 9.0, 0.4 * t));
    float wash = lit * wall * (0.04 + 0.22 * bass) * (0.35 + 1.1 * drift);
    float light = big + own + spill + wash;
    float beat = bpAge(0) >= 0.0 ? bpBeat(0) : 0.0;
    float tone = (big * vfxLightHue(sum) + own * dots.y + spill * far.y + wash * bpHue(beat, 0.8 * drift)) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0),
                     clamp(max(white, dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.75), 1.0);
}
