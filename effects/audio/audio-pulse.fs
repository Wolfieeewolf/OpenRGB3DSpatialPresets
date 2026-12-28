# Name
name: Audio Pulse
class: AudioPulse
category: Audio
description: Every beat sends a wave of light through your room - a clean ring, ripples at your lights, a wall that splits both ways, or a star of beams
audio_preset: beat
global: audio speed brightness detail@pulse:1,3 size fps color surface bands
resolution: 48
speed: 40
particles: 2048
instances: 5
pattern_label: Mode:
pattern_key: pulse
pattern: Ring | Simple: one clean ring runs out from the Spatial anchor with every beat.
pattern: Ripples | Every beat drops into the room like a stone into water, now here, now there.
pattern: Both ways | A wall of light splits in the middle and runs to both ends of the room.
pattern: Starburst | Beams shoot out from the Spatial anchor in every direction.
combo: runs 0 @pulse:2 | Runs: | Which way the two walls go
option: Left and right
option: Up and down
option: Front and back
option: Takes turns | Another way with every beat.
combo: pulse_colour 0 | Beat colour: | How the beats go through your colours
option: Blend | Every beat starts at another colour and runs on through the rest.
option: One each | Every beat has a colour of its own.
option: Always the same | All beats run through the same colours.
slider: onset_trigger 5 95 32 unit pct | Beat trigger: | How hard a beat must hit. Raise it to skip the quiet ones.
slider: sparks 0 100 50 unit pct @pulse:1,2,3 | Sparks: | How many sparks ride on a beat
slider: aim 0 100 60 unit pct @pulse:1 | Near your lights: | How much the ripples start at your lights (0 = anywhere in the room)
slider: room_light 0 100 40 unit pct | Room light: | A soft glow that follows the bass between the beats (0 = dark)
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: audio_sharpness
param: audio_pulse_speed
param: audio_pulse_decay
param: combo runs
param: combo pulse_colour
param: unit sparks
param: unit aim
param: unit room_light
param: audio_bass
colors: 3A7BFF 35E0C8 B45CFF FF3D9A FF9A3C
finish: light

# Effect
/* Places are 0..1 of the box, everything else is measured in true proportions (p01 * u_shape.xyz).
   After the 13 params above come the five newest beats: age and strength of each, then the number of each. */
int apMode() { return int(clamp(u_params[1], 0.0, 3.0) + 0.5); }
float apSize() { return clamp(u_params[2], 0.35, 2.5); }
float apReach() { return 0.5 * length(u_shape.xyz); }
float apAge(int i) { return u_params[13 + 2 * i]; }
float apHit(int i) { return 0.5 + 0.5 * clamp(u_params[14 + 2 * i], 0.0, 1.0); }
float apBeat(int i) { return floor(u_params[23 + i] + 0.5); }
float apRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }

/* How far a beat has come, 0..1: quick at first, and it never quite stops. */
float apGone(float age) { return 1.0 - exp(-(0.7 + 7.0 * u_params[5]) * max(age, 0.0)); }
/* Bright within three or four frames, not in one, then it dies away. */
float apFade(float age) { return smoothstep(-0.02, 0.10, age) * exp(-1.0 * u_params[6] * max(age, 0.0)); }

vec3 apSpot(float beat)
{
    vec3 spot = 0.12 + 0.76 * vec3(apRand(beat, 0.0, 1.0), apRand(beat, 0.0, 2.0), apRand(beat, 0.0, 3.0));
    if(u_light_count > 0) spot = mix(spot, vfxLightPlace(apRand(beat, 0.0, 4.0)), clamp(u_params[10], 0.0, 1.0));
    return spot;
}
vec3 apAxis(float beat)
{
    int way = int(clamp(u_params[7], 0.0, 3.0) + 0.5);
    if(way == 3) way = int(mod(beat, 3.0));
    return way == 0 ? vec3(1.0, 0.0, 0.0) : (way == 1 ? vec3(0.0, 1.0, 0.0) : vec3(0.0, 0.0, 1.0));
}

/* Where in the colours: run is how far along the beat this is. */
float apHue(float beat, float run)
{
    int how = int(clamp(u_params[8], 0.0, 2.0) + 0.5);
    float own = 0.381966 * mod(beat, 21.0);
    if(how == 1) return vfxLoop01(2.0 * own + 0.06 * run);
    if(how == 2) return vfxLoop01(0.02 + 0.95 * run);
    return vfxLoop01(2.0 * own + 0.85 * run);
}

/* A wave with a sharp front and a softer back. */
float apBand(float off, float wide)
{
    return exp(-pow(off / (off > 0.0 ? 0.6 * wide : 1.3 * wide), 2.0));
}

/* The beams of the star, 0..1 across this direction. */
float apBeams(vec3 dir, float beat, float fine)
{
    float n = vfxNoise3(dir * mix(2.2, 4.5, fine) + vec3(5.0 * apRand(beat, 0.0, 9.0), 3.0, beat * 0.37));
    return smoothstep(0.50, 0.72, n);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = apMode();
    float n = float(i);
    if(mode == 0 || apRand(n, 0.0, 20.0) > clamp(u_params[9], 0.0, 1.0)) return;
    /* Every spark belongs to one of five beats in a row, so a new beat leaves the others flying. */
    int which = -1;
    KEEP_LOOP for(int k = 0; k < 5; ++k)
    {
        if(apAge(k) >= 0.0 && int(mod(apBeat(k), 5.0)) == i % 5 && which < 0) which = k;
    }
    if(which < 0) return;
    float age = apAge(which);
    float beat = apBeat(which);
    float hit = apHit(which);
    float life = mix(0.5, 1.4, apRand(n, beat, 25.0));
    if(age > life || apRand(n, beat, 26.0) > hit) return;
    float reach = apReach();
    float gone = apGone(age);
    float e = age / life;
    vec3 r3 = vec3(apRand(n, beat, 21.0), apRand(n, beat, 22.0), apRand(n, beat, 23.0));
    float slow = mix(0.75, 1.0, apRand(n, beat, 24.0));
    vec3 way = normalize(r3 * 2.0 - 1.0 + 1e-3);
    vec3 at;
    if(mode == 1)
    {
        /* Drops that jump up where it fell in. */
        way = normalize(vec3(way.x, 0.6 + abs(way.y), way.z));
        at = apSpot(beat) * u_shape.xyz + way * 0.7 * reach * slow * gone;
        at.y -= 0.8 * age * age;
    }
    else if(mode == 2)
    {
        vec3 axis = apAxis(beat);
        float half_ = 0.5 * dot(axis, u_shape.xyz);
        float to = r3.x > 0.5 ? 1.0 : -1.0;
        way = axis * to;
        vec3 from = mix(r3.yzx, vec3(0.5), axis);
        at = from * u_shape.xyz + way * 1.2 * half_ * sqrt(apSize()) * gone * slow;
        at += 0.06 * vfxCurl3(at * 2.0 + vec3(0.0, beat, age)) * gone;
    }
    else
    {
        at = 0.5 * u_shape.xyz + way * 1.6 * reach * sqrt(apSize()) * gone * slow;
    }
    float fade = smoothstep(0.0, 0.05, age) * smoothstep(1.0, 0.35, e);
    a = vec4(at / u_shape.xyz, 0.013);
    b = vec4(1.5 * fade * hit, apHue(beat, 0.8 * gone), 0.5 * (1.0 - e), 0.0);
    c = vec4((at - way * 0.09 * (1.0 - e)) / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = apMode();
    float t = u_params[0];
    float size = sqrt(apSize());
    float fine = clamp(u_params[3], 0.0, 1.0);
    float lit = clamp(u_params[11], 0.0, 1.0);
    float bass = clamp(u_params[12], 0.0, 1.0);
    float reach = apReach();
    vec3 q = p01 * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    /* The light belongs on walls and things, the air only gets a breath of it. */
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.08, 1.0, wall);
    float wide = max(reach * 0.15 / pow(clamp(u_params[4], 0.2, 5.0), 0.7), 0.5 * min(u_light_gap, 0.12));
    float rough = vfxNoise3(q / reach * mix(1.5, 5.0, fine) + vec3(0.0, 0.7 * t, 3.0)) - 0.5;
    vec3 mid = q - 0.5 * u_shape.xyz;
    float far_mid = length(mid);

    vec3 sum = vec3(0.0);
    float white = 0.0;
    float stay = 1.0;
    KEEP_LOOP for(int i = 0; i < 5; ++i)
    {
        float age = apAge(i);
        if(age < 0.0) continue;
        float beat = apBeat(i);
        float gone = apGone(age);
        float v = 0.0;
        float run = 0.0;
        float hot = 0.0;
        if(mode == 0)
        {
            float off = far_mid - 1.35 * reach * size * gone;
            float band = apBand(off, wide);
            float trail = off < 0.0 ? 0.22 * exp(off / (0.35 * reach)) : 0.0;
            v = max(band, trail);
            run = far_mid / (1.2 * reach);
            hot = 0.30 * band * band;
        }
        else if(mode == 1)
        {
            /* Rings behind rings, each weaker than the one before. */
            float far_ = length(q - apSpot(beat) * u_shape.xyz);
            float front = 1.9 * reach * size * gone;
            float gap = wide * mix(4.2, 2.8, fine);
            float ring1 = apBand(far_ - front, 1.1 * wide);
            float ring2 = 0.50 * apBand(far_ - front + gap, wide) * smoothstep(gap, 2.0 * gap, front);
            float ring3 = 0.25 * apBand(far_ - front + 2.0 * gap, wide) * smoothstep(2.0 * gap, 3.0 * gap, front);
            float drop_ = exp(-pow(far_ / (0.22 * reach * size), 2.0)) * smoothstep(0.0, 0.18, age) * exp(-2.5 * age);
            v = (max(ring1, max(ring2, ring3)) + 0.8 * drop_) * mix(1.0, exp(-0.9 * far_ / reach), 0.6);
            v *= 1.25;
            run = 0.7 * far_ / reach;
            hot = max(0.35 * ring1 * ring1, 0.5 * drop_);
        }
        else if(mode == 2)
        {
            vec3 axis = apAxis(beat);
            float half_ = 0.5 * dot(axis, u_shape.xyz);
            float deep = abs(dot(axis, mid));
            float off = deep + 0.12 * reach * rough - 1.25 * half_ * size * gone;
            float narrow = min(wide, 0.45 * half_);
            float band = apBand(off, narrow);
            float trail = off < 0.0 ? 0.30 * exp(off / (0.5 * half_)) : 0.0;
            v = max(band, trail);
            run = 0.8 * deep / half_;
            hot = 0.35 * band * band;
        }
        else
        {
            vec3 dir = mid / max(far_mid, 1e-3);
            float beams = apBeams(dir, beat, fine);
            float tip = 1.6 * reach * size * gone;
            float inside = smoothstep(tip + 0.5 * wide, tip - 0.5 * wide, far_mid);
            float head = apBand(far_mid - tip, 1.3 * wide);
            float core = exp(-pow(far_mid / (0.25 * reach * size), 2.0));
            v = beams * max(0.65 * inside * exp(-1.2 * max(tip - far_mid, 0.0) / reach), 1.15 * head) + core * exp(-3.0 * age);
            run = 0.9 * far_mid / reach;
            hot = 0.40 * beams * head * head;
        }
        v *= 1.15 * apFade(age) * apHit(i) * stay;
        vfxAddLight(sum, v * there, apHue(beat, run));
        white = max(white, hot * min(v, 1.0) * wall);
        /* A new beat pushes the ones before it away, so each one reads on its own. */
        stay *= 1.0 - 0.6 * smoothstep(0.0, 0.30, age);
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float big = 1.1 * sum.x;
    float own = 2.0 * dots.x;
    float spill = 5.0 * far.x;
    spill = 0.22 * spill / (0.8 + spill) * there;
    /* Between the beats: a low glow that follows the bass. */
    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 9.0, 0.4 * t));
    float wash = lit * wall * (0.04 + 0.22 * bass) * (0.35 + 1.1 * drift);
    float light = big + own + spill + wash;
    float beat = apAge(0) >= 0.0 ? apBeat(0) : 0.0;
    float tone = (big * vfxLightHue(sum) + own * dots.y + spill * far.y + wash * apHue(beat, 0.8 * drift)) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0),
                     clamp(max(white, dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.7), 1.0);
}
