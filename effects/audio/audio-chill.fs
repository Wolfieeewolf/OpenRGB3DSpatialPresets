# Name
name: Audio Chill
class: AudioChill
category: Audio
description: For gaming, lofi and background light - slow colours that breathe with the sound and never pull your eyes away
audio_preset: chill
global: audio speed brightness size fps color surface bands
resolution: 48
speed: 30
instances: 4
pattern_label: Mode:
pattern_key: chill
pattern: Drift | Simple: soft clouds of colour that wander through your room.
pattern: Aurora | Curtains of light hang from the ceiling and wave with the tune.
pattern: Lanterns | A few warm lights float up slowly, brighter when the music swells.
pattern: Game mood | Calm until something happens - big booms swell up from the floor, small sounds glint. For any game.
slider: react 0 100 45 unit pct | Reaction: | How much the sound changes the light (0 = it only drifts)
slider: room_light 0 100 35 unit pct | Room light: | A soft glow behind it all that follows the music (0 = dark)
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
param: unit react
colors: 2B4BFF 7A4DFF C94DFF FF6FA3 FFB36B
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
    float size = auSize();
    float reach = auReach();
    vec3 q = p01 * u_shape.xyz;
    float there = auThere(p01);
    vec3 sum = vec3(0.0);
    float white = 0.0;

    float react = clamp(u_params[13], 0.0, 1.0);
    float loud = clamp(u_params[3], 0.0, 1.0);
    float swell = mix(0.8, 0.45 + 1.0 * loud, react);
    if(mode == 0)
    {
        vec3 f = q * 1.1 / size;
        float bend = vfxNoise3(f + vec3(0.0, 0.10 * t, 0.06 * t));
        float cloud = vfxNoise3(f * 1.2 + 1.6 * bend + vec3(0.12 * t, 0.0, 9.0 + 0.3 * clock * react));
        float v = swell * mix(0.35, 1.15, smoothstep(0.25, 0.75, cloud));
        vfxAddLight(sum, v * there, vfxLoop01(1.7 * bend + 0.03 * t));
    }
    else if(mode == 1)
    {
        float off;
        float along = vfxAlongWalls(p01, off);
        KEEP_LOOP for(int i = 0; i < 2; ++i)
        {
            float who = float(i);
            float fold = along * (1.5 + 0.7 * who) / size + 1.6 * vfxNoise3(vec3(along * 0.9 / size, 0.18 * t, 3.0 + who)) + 0.12 * t * (1.0 - 2.0 * who);
            float rays = 0.45 + 0.55 * pow(0.5 + 0.5 * sin(3.0 * fold + 1.5 * sin(1.7 * fold)), 2.0);
            /* The hem goes up and down; the light fades out above it. */
            float hem = 0.42 + 0.16 * sin(1.1 * fold + who * 2.0) - 0.22 * react * auPart(5);
            float up = p01.y - hem;
            float sheet = smoothstep(-0.10, 0.06, up) * exp(-1.6 * max(up, 0.0));
            float v = 1.35 * rays * sheet * swell;
            vfxAddLight(sum, v * there, vfxLoop01(0.15 + 0.35 * who + 0.9 * clamp(up, 0.0, 1.0) + 0.1 * sin(0.5 * fold)));
        }
        white = 0.12 * sum.x;
    }
    else if(mode == 2)
    {
        KEEP_LOOP for(int i = 0; i < 9; ++i)
        {
            float who = float(i);
            float r = auRand(who, 0.0, 3.0);
            float way = 0.045 * t * (0.7 + 0.6 * r) + who / 9.0;
            float n = floor(way);
            float up = fract(way);
            vec3 at = vec3(auRand(who, n, 1.0), 1.2 * up - 0.1, auRand(who, n, 2.0));
            if(u_light_count > 0) at.xz = mix(at.xz, vfxLightPlace(auRand(who, n, 4.0)).xz, 0.7);
            at.xz += 0.05 * vec2(sin(0.6 * t + 9.0 * r), cos(0.5 * t + 7.0 * r));
            float w = auWide(0.23 * reach * size * mix(0.8, 1.2, r));
            float far_ = length(q - at * u_shape.xyz) / w;
            float flick = 0.88 + 0.12 * sin(2.1 * t + 11.0 * r);
            float v = (1.5 * exp(-far_ * far_) + 0.45 * exp(-0.9 * far_)) * flick * swell * smoothstep(0.0, 0.12, up) * smoothstep(1.0, 0.88, up);
            vfxAddLight(sum, v, 0.55 + 0.45 * r);
            white = max(white, 0.35 * exp(-2.5 * far_ * far_) * min(v, 1.0));
        }
    }
    else
    {
        float boom = react * max(auPart(0), auPart(1));
        float cloud = vfxNoise3(q * 1.4 / size + vec3(0.0, 0.10 * t, 0.07 * t));
        /* Calm: the cool end of your colours, low and slow. */
        vfxAddLight(sum, 0.42 * mix(0.5, 1.2, cloud) * there, 0.05 + 0.30 * cloud);
        /* A boom: the warm end swells up from the floor. */
        float top = 1.35 * boom;
        float rise = smoothstep(0.25, -0.25, p01.y - top + 0.25 * (cloud - 0.5)) * smoothstep(0.05, 0.4, boom);
        vfxAddLight(sum, 1.4 * rise * boom * there, 0.70 + 0.28 * cloud);
        /* Small sounds glint here and there. */
        vec3 id = floor(q / max(0.12 * size, auWide(0.0)));
        float r = vfxHash31(id + 5.0);
        float glint = smoothstep(0.90, 1.0, 0.5 + 0.5 * sin(kTurn * r + (0.4 + r) * t)) * react * max(auPart(3), auPart(2));
        vfxAddLight(sum, 0.7 * glint * there, 0.5);
        white = 0.35 * glint * there;
    }

    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 0.3 * t, 5.0));
    float wash = u_params[12] * (0.05 + 0.25 * loud) * (0.4 + drift) * there;
    float light = sum.x + wash;
    float tone = (sum.x * vfxLightHue(sum) + wash * drift) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(white, 0.0, 0.65), 1.0);
}
