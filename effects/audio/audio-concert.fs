# Name
name: Audio Concert
class: AudioConcert
category: Audio
description: For rock, metal and pop - coloured stage lights, spotlights that search the room, flame jets on the kick, and a crowd with its lights up
audio_preset: beat
global: audio speed brightness size fps color surface bands
resolution: 48
speed: 40
instances: 4
pattern_label: Mode:
pattern_key: concert
pattern: Stage wash | Simple: two colours share your room and swap sides with the beat, singing warms the middle.
pattern: Spotlights | Beams from the ceiling search the walls and the floor, brighter with the singing.
pattern: Flame jets | Fire shoots up from the floor with every kick.
pattern: Crowd | A sea of little lights sways slowly to the tune. Made for the slow songs.
slider: how_many 2 8 5 @concert:1,2 | How many: | How many spotlights or flame jets
slider: onset_trigger 5 95 25 unit pct @concert:0 | Beat trigger: | How hard a beat must hit. Raise it to skip the quiet ones.
slider: aim 0 100 50 unit pct @concert:2 | Near your lights: | How much it happens at your lights (0 = anywhere in the room)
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
param: unit aim
colors: FF3B1F FF8A1F FFD65C FF4FA0 6A5CFF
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

    float many = clamp(floor(u_params[13] + 0.5), 2.0, 8.0);
    if(mode == 0)
    {
        /* Which side: it glides over with the beat. */
        float side = 0.5 + 0.5 * cos(3.14159265 * beats);
        float x = auLong(p01);
        float cloud = vfxNoise3(q * 1.8 / size + vec3(0.0, 0.5 * t, 2.0));
        float split = smoothstep(-0.22, 0.22, x - 0.5 + 0.3 * (cloud - 0.5));
        float v = (0.40 + 0.85 * max(auPart(0), 0.85 * auPart(2))) * mix(0.7, 1.15, cloud);
        vfxAddLight(sum, v * mix(0.25, 1.0, mix(side, 1.0 - side, split)) * there, mix(0.05, 0.95, split));
        float mid = exp(-pow((x - 0.5) / 0.24, 2.0)) * (0.4 + 0.6 * p01.y);
        vfxAddLight(sum, 1.0 * auPart(4) * mid * there, 0.45);
        white = 0.35 * auPart(4) * mid * there;
    }
    else if(mode == 1)
    {
        KEEP_LOOP for(int i = 0; i < 8; ++i)
        {
            float who = float(i);
            if(who >= many) continue;
            float r = auRand(who, 1.0, 3.0);
            vec3 from = vec3((who + 0.5) / many, 1.05, mod(who, 2.0) < 0.5 ? 0.2 : 0.8) * u_shape.xyz;
            float a = kTurn * r + 0.9 * clock * (0.7 + 0.6 * r) + 0.35 * beats * (mod(who, 2.0) < 0.5 ? 1.0 : -1.0) * 0.5;
            vec3 to = vec3(0.5 + 0.55 * sin(a), 0.25 + 0.30 * sin(1.3 * a + r * 9.0), 0.5 + 0.55 * cos(0.8 * a + r * 5.0)) * u_shape.xyz;
            vec3 dir = normalize(to - from);
            vec3 d = q - from;
            float along = dot(d, dir);
            float off = length(d - dir * along);
            float w = auWide((0.07 + 0.17 * max(along, 0.0)) * size);
            float spot = smoothstep(1.25, 0.55, off / w) * step(0.0, along);
            float halo = 0.16 * exp(-1.6 * off / w) * step(0.0, along);
            float v = (spot + halo) * (0.50 + 0.45 * auPart(4) + 0.45 * auPart(0));
            vfxAddLight(sum, 1.3 * v * there, (who + 0.5) / many);
            white = max(white, 0.45 * spot * there * min(v, 1.0));
        }
    }
    else if(mode == 2)
    {
        float aim = clamp(u_params[14], 0.0, 1.0);
        KEEP_LOOP for(int i = 0; i < 8; ++i)
        {
            float who = float(i);
            if(who >= many) continue;
            float s = (who + 0.5) / many;
            /* In a row along your walls, or under one of your lights. */
            vec2 at = mod(who, 2.0) < 0.5 ? vec2(s, 0.04) : vec2(1.0 - s, 0.96);
            if(u_light_count > 0) at = mix(at, vfxLightPlace(s).xz, aim);
            float drive = mod(who, 2.0) < 0.5 ? auPart(0) : max(0.75 * auPart(0), auPart(2));
            float up = p01.y;
            float tall = 0.16 + 1.25 * drive * mix(0.8, 1.1, auRand(who, floor(beats), 5.0));
            float w = auWide(0.34 * size * mix(1.0, 0.6, clamp(up / max(tall, 0.05), 0.0, 1.0)));
            float lick = vfxFbm3(vec3(q.x * 3.0 + 7.0 * who, q.y * 2.2 - 5.0 * t - 2.0 * clock, q.z * 3.0), 3.0) - 0.5;
            vec2 off = (p01.xz - at) * u_shape.xz + 0.22 * lick * up;
            float body = exp(-dot(off, off) / (w * w)) * smoothstep(1.0, 0.45, (up + 0.35 * lick) / tall);
            float v = 2.6 * body * (0.35 + drive);
            vfxAddLight(sum, v * there, clamp(0.75 * up / max(tall, 0.1) * 0.8 + 0.25 * lick, 0.0, 0.62));
            white = max(white, 0.55 * smoothstep(0.55, 1.2, v) * smoothstep(0.6, 0.0, up / tall) * there);
            /* The fire lights the walls round it. */
            vfxAddLight(sum, 0.60 * drive * exp(-1.3 * length(off)) * exp(-1.0 * up) * there, 0.12);
        }
    }
    else
    {
        float cell = max(0.17 * size, 1.6 * auWide(0.0));
        /* All together, a wave through the crowd, on an arc like an arm. */
        float wave = sin(1.1 * t + 0.5 * sin(0.3 * t) + 1.2 * (q.x + q.z) / reach);
        vec3 p = q - vec3(0.10 * wave, -0.025 * wave * wave, 0.04 * wave) * (0.6 + 0.8 * auPart(5));
        vec3 id = floor(p / cell);
        float r = vfxHash31(id + 3.0);
        vec3 spot = (vec3(vfxHash31(id + 11.0), vfxHash31(id + 23.0), vfxHash31(id + 31.0)) - 0.5) * 0.45;
        float off = length(fract(p / cell) - 0.5 - spot);
        float more = 0.25 + 0.65 * max(auPart(4), auPart(5));
        float on = smoothstep(1.0 - more, 1.0 - more + 0.18, r);
        float dot_ = exp(-pow(off / 0.30, 2.0));
        float flick = 0.8 + 0.2 * sin(kTurn * r + 1.7 * t * (0.5 + r));
        vfxAddLight(sum, 1.7 * dot_ * on * flick * there * mix(1.0, 0.6, p01.y), vfxHash31(id + 41.0));
        white = 0.5 * dot_ * on * there;
    }

    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 0.3 * t, 5.0));
    float wash = u_params[12] * (0.05 + 0.25 * max(auPart(4), auPart(5))) * (0.4 + drift) * there;
    float light = sum.x + wash;
    float tone = (sum.x * vfxLightHue(sum) + wash * drift) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(white, 0.0, 0.65), 1.0);
}
