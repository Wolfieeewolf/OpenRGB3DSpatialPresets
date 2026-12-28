# Name
name: Audio Club
class: AudioClub
category: Audio
description: For dance, techno and EDM - a dance floor, sweeping lasers, a tunnel of light, and a build-up that opens at the drop
audio_preset: beat
global: audio speed brightness size fps color surface bands
resolution: 48
speed: 40
instances: 4
pattern_label: Mode:
pattern_key: club
pattern: Dance floor | Simple: big squares of colour that change with every beat.
pattern: Lasers | Fans of beams sweep across your walls from the ceiling and swing on with the beat.
pattern: Tunnel | Rings of light fly past you, and every beat pushes them on.
pattern: Build and drop | Winds up while the bass is away, and bursts open when it comes back.
slider: beams 2 12 6 @club:1 | Beams: | How many beams each fan has
slider: onset_trigger 5 95 25 unit pct @club:0,1,2 | Beat trigger: | How hard a beat must hit. Raise it to skip the quiet ones.
slider: room_light 0 100 25 unit pct | Room light: | A soft glow behind it all that follows the music (0 = dark)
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
param: raw beams
param: audio_build
param: audio_drop
colors: FF2E93 7A3CFF 2E8BFF 19E6D2 B6FF3C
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
        vec3 tile = q / auWide(0.36 * size);
        vec3 id = floor(tile);
        vec3 in_ = abs(fract(tile) - 0.5);
        float n = floor(beats);
        float go = smoothstep(0.0, 1.0, fract(beats));
        float a = vfxHash31(id + vec3(0.0, 17.0 * mod(n, 97.0), 0.0));
        float b = vfxHash31(id + vec3(0.0, 17.0 * mod(n + 1.0, 97.0), 0.0));
        float on = mix(smoothstep(0.30, 0.60, a), smoothstep(0.30, 0.60, b), go);
        float edge = smoothstep(0.52, 0.40, max(in_.x, max(in_.y, in_.z)));
        float v = on * mix(0.55, 1.0, edge) * (0.55 + 0.75 * auPart(0));
        vfxAddLight(sum, 1.3 * v * there, mix(a, b, go));
        white = 0.25 * on * edge * auPart(0);
    }
    else if(mode == 1)
    {
        float n = clamp(u_params[13], 2.0, 12.0);
        KEEP_LOOP for(int i = 0; i < 3; ++i)
        {
            float who = float(i);
            vec3 from = i == 0 ? vec3(0.15, 1.02, 0.02) : (i == 1 ? vec3(0.85, 1.02, 0.02) : vec3(0.5, 1.02, 0.98));
            vec3 d = q - from * u_shape.xyz;
            float far_ = length(d);
            /* The fan leans over and back, and opens and closes. */
            float lean = 0.7 * sin(0.9 * clock * kTurn * 0.25 + 2.1 * who) + 0.35 * sin(1.1 * beats + who);
            float ang = atan(d.x, length(d.yz)) - lean;
            float open = 0.24 + 0.08 * sin(0.8 * t + who);
            float at = ang / open;
            float k = clamp(floor(at + 0.5), -0.5 * n, 0.5 * n);
            float off = abs(at - k) * open * far_;
            float w = auWide(0.045 * reach * size);
            float beam = exp(-pow(off / w, 2.0)) + 0.18 * exp(-off / (2.5 * w));
            float v = beam * (0.45 + 0.8 * max(auPart(0), 0.8 * auPart(2)));
            vfxAddLight(sum, 1.4 * v * there, vfxLoop01(0.35 * who + 0.13 * k + 0.1 * beats));
            white = max(white, 0.55 * exp(-pow(off / (0.5 * w), 2.0)) * there * min(v, 1.0));
        }
    }
    else if(mode == 2)
    {
        bool side = u_shape.x > 1.6 * u_shape.z;
        float deep = side ? q.x : q.z;
        vec2 round_ = side ? (p01.yz - 0.5) : (p01.xy - 0.5);
        float gap = max(0.62 * size, 5.0 * auWide(0.0));
        float at = deep / gap + 0.25 * length(round_) - 1.2 * clock - 0.6 * beats;
        float id = floor(at);
        float in_ = fract(at);
        float ring = smoothstep(0.0, 0.12, in_) * exp(-3.2 * in_);
        /* Every ring has a turning gap or two, so it reads as a tunnel. */
        float turn = atan(round_.y, round_.x) + 0.8 * id + 1.2 * clock;
        float cut = mix(0.35, 1.0, smoothstep(-0.55, 0.1, sin(2.0 * turn)));
        float v = 1.9 * ring * cut * (0.55 + 0.75 * auPart(0));
        vfxAddLight(sum, v * there, vfxLoop01(0.27 * mod(id, 200.0) + 0.1 * in_));
        white = 0.35 * smoothstep(0.0, 0.12, in_) * exp(-9.0 * in_) * there;
    }
    else
    {
        float build = clamp(u_params[14], 0.0, 1.0);
        float drop_ = clamp(u_params[15], 0.0, 1.0);
        vec3 mid = q - 0.5 * u_shape.xyz;
        float far_ = length(mid) / reach;
        /* Winding up: the light climbs from the floor in bands that get closer and quicker. */
        float climb = smoothstep(0.12, -0.12, p01.y - 1.1 * build);
        float bands_ = 0.5 + 0.5 * sin(p01.y * mix(7.0, 20.0, build) - clock * 18.0);
        float up = climb * (0.35 + 0.9 * build * bands_) * smoothstep(0.02, 0.2, build);
        vfxAddLight(sum, up * there, vfxLoop01(0.15 + 0.7 * p01.y));
        /* The drop: a wave from the middle, and the whole room open behind it. */
        float front = 1.5 * (1.0 - drop_) + 0.35;
        float wave = exp(-pow((far_ - front) / 0.22, 2.0));
        float open = smoothstep(front + 0.1, front - 0.3, far_);
        float cloud = vfxNoise3(q * 2.0 / size + vec3(0.0, 1.5 * clock, t * 0.3));
        vfxAddLight(sum, 1.8 * smoothstep(0.0, 0.5, drop_) * max(wave, open * (0.4 + 0.8 * cloud)) * there, vfxLoop01(1.3 * cloud + 0.4 * far_));
        white = 0.6 * wave * smoothstep(0.3, 0.9, drop_) * there;
        /* While the bass plays: the room beats along. */
        float body = (1.0 - build) * (0.18 + 0.95 * auPart(0)) * smoothstep(0.25, 0.75, cloud + 0.25 * auPart(1));
        vfxAddLight(sum, body * there, vfxLoop01(0.9 * cloud + 0.25 * beats));
    }

    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 0.3 * t, 5.0));
    float wash = u_params[12] * (0.05 + 0.25 * auPart(1)) * (0.4 + drift) * there;
    float light = sum.x + wash;
    float tone = (sum.x * vfxLightHue(sum) + wash * drift) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(white, 0.0, 0.65), 1.0);
}
