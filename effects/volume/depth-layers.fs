# Name
name: Depth Layers
class: DepthLayers
category: Volume
description: Layers of colour that show how deep your room is - steps of colour, shells, sheets of light, picture frames that fly past you and banks of fog
resolution: 48
speed: 40
global: speed brightness frequency detail size fps color surface bands thickness@mode:2,3 count
pattern_label: Mode:
pattern_key: mode
pattern: Color steps | The room in steps of colour, one behind the other, that move along.
pattern: From the middle | Shells of colour that grow out from the middle, past you and into your walls.
pattern: Sheets of light | Thin walls of light go through the room one after the other and light what they pass.
pattern: Picture frames | Frames of light fly out of the front wall and past you, like a hall of mirrors.
pattern: Banks of fog | Coloured fog at different depths. The near banks drift faster than the far ones.
combo: way 0 @mode:0,2,4 | Direction: | Which way the layers go
option: Front to back
option: Back to front
option: Left to right
option: Right to left
option: Floor to ceiling
option: Ceiling to floor
slider: trail 0 100 50 unit pct | Fade: | How softly each layer fades out behind itself
slider: aim 0 100 50 unit pct | Near your lights: | How closely the layers fit round your lights (0 = the whole room)
slider: room_light 0 100 50 unit pct | Room light: | How strongly it lights your walls and things between the layers
param: motion_clock
param: pattern
param: size_star
param: freq_n
param: ndetail
param: gthickness
param: gcount 2 12
param: combo way
param: unit trail
param: unit aim
param: unit room_light
colors: 2B1BD6 008CFF 00E0A4 FFB300 FF3D7F
finish: light

# Effect
/* A layer has a number; its colour comes from that number, so neighbours differ and it keeps its colour on its way. */
float dlHue(float n) { return vfxLoop01(0.381966 * 2.0 * n); }

/* Layers along s (one per whole number), each lit at its front and fading behind it. x = light, y = colour. */
vec2 dlSteps(float s, float soft, float fade)
{
    float n = floor(s);
    float f = s - n;
    /* In a step the light falls from its front edge; the edge itself is soft. */
    float edge = smoothstep(1.0 - soft, 1.0, f);
    float here = mix(1.0, mix(0.22, 1.0, f), fade);
    float next = mix(1.0, 0.22, fade);
    return vec2(mix(here, next, edge), mix(dlHue(n), dlHue(n + 1.0), edge));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = int(clamp(u_params[1], 0.0, 4.0) + 0.5);
    float t = u_params[0] * mix(1.2, 2.4, clamp(u_params[3], 0.0, 1.0));
    float size = clamp(u_params[2], 0.35, 2.5);
    float detail = clamp(u_params[4], 0.0, 1.0);
    float thick = clamp(u_params[5], 0.0, 1.0);
    float many = clamp(u_params[6], 2.0, 12.0);
    int way_ = int(u_params[7] + 0.5);
    int axis = way_ < 2 ? 2 : (way_ < 4 ? 0 : 1);
    float turned = (way_ == 1 || way_ == 3 || way_ == 5) ? -1.0 : 1.0;
    float fade = clamp(u_params[8], 0.0, 1.0);
    float aim = clamp(u_params[9], 0.0, 1.0);
    float lit = clamp(u_params[10], 0.0, 1.0);

    vec3 low = vec3(0.0);
    vec3 high = vec3(1.0);
    if(u_light_count > 0)
    {
        vec3 middle = 0.5 * (u_lights_low.xyz + u_lights_high.xyz);
        vec3 half_ = max(0.5 * (u_lights_high.xyz - u_lights_low.xyz) + 0.02, vec3(0.16));
        low = mix(low, clamp(middle - half_, 0.0, 1.0), aim);
        high = mix(high, clamp(middle + half_, 0.0, 1.0), aim);
    }
    vec3 box = max(high - low, vec3(0.05));
    vec3 l = (p01 - 0.5 * (low + high)) * u_shape.xyz; /* true lengths from the middle of the layers */
    vec3 s = box * u_shape.xyz;
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float there = mix(0.12, 1.0, wall);
    float gap = min(u_light_gap, 0.12);
    float drift = vfxNoise3(q * 1.4 + vec3(0.0, 9.0, 0.14 * t));

    float along = turned * (axis == 0 ? l.x : (axis == 1 ? l.y : l.z));
    float long_ = axis == 0 ? s.x : (axis == 1 ? s.y : s.z);
    vec3 sum = vec3(0.0);
    float white = 0.0;
    if(mode <= 1)
    {
        float span = mode == 0 ? long_ : 0.5 * length(s);
        float at = mode == 0 ? along + 0.5 * long_ : length(l);
        float layers = max(0.75 * many / size, 1.5);
        float soft = clamp(max(mix(0.55, 0.16, detail), 1.2 * gap * layers / span), 0.0, 0.8);
        vec2 step_ = dlSteps(-(at / span * layers - 0.75 * t) + 40.0, soft, fade);
        /* Now and then one layer after the other lights up. */
        float crest = pow(0.5 + 0.5 * cos(6.2831853 * (0.8 * at / span - 0.34 * t)), 4.0);
        vfxAddLight(sum, step_.x * (0.62 + 0.75 * crest) * there, step_.y);
        white = 0.22 * crest * step_.x * wall;
    }
    else if(mode == 2)
    {
        float wide = max(mix(0.025, 0.13, thick) * sqrt(size), 0.55 * gap);
        float layers = max(0.32 * many, 1.0);
        float at = (along + 0.5 * long_) / long_ * layers - 0.30 * t;
        KEEP_LOOP for(int i = -1; i < 2; ++i)
        {
            /* The sheet in front of here, the last one and the one before: each has a tail behind it. */
            float n = floor(at) + float(i) + 1.0;
            float behind = (n - at) / layers * long_;
            float line = exp(-pow(behind / wide, 2.0));
            float tail = behind > 0.0 ? 0.6 * exp(-behind / (0.03 + 0.35 * fade)) * smoothstep(0.0, wide, behind) : 0.0;
            vfxAddLight(sum, (1.1 * line + tail) * there, dlHue(n));
            white = max(white, 0.40 * line * line * wall);
        }
    }
    else if(mode == 3)
    {
        /* Measured from the middle of the front of the box: a frame is where the larger side is the same. */
        vec3 from = vec3(l.xy, l.z + 0.5 * s.z);
        vec2 side = abs(from.xy) / (0.5 * s.xy);
        float open = max(side.x, side.y);
        float deep = from.z / max(max(s.x, s.y), 0.1);
        float at = open * 0.8 + 1.3 * deep;
        float layers = max(0.42 * many / sqrt(size), 1.0);
        float s_ = at * layers - 0.42 * t;
        float n = ceil(s_);
        float wide = clamp(max(mix(0.10, 0.34, thick), 1.3 * gap * layers / max(min(s.x, s.y), 0.15)), 0.08, 0.40);
        KEEP_LOOP for(int i = 0; i < 2; ++i)
        {
            float behind = n - float(i) - s_;
            float line = exp(-pow(behind / wide, 2.0));
            float tail = behind > 0.0 ? 0.6 * exp(-behind / (0.05 + 0.7 * fade)) * smoothstep(0.0, wide, behind) : 0.0;
            vfxAddLight(sum, (1.05 * line + tail) * there, dlHue(n - float(i)));
            white = max(white, 0.38 * line * line * wall);
        }
    }
    else
    {
        /* Each bank hangs at its own depth. Near ones are quick, far ones slow: that is what makes it deep. */
        KEEP_LOOP for(int i = 0; i < 6; ++i)
        {
            float n = float(i);
            float place = (n + 0.5) / 6.0;
            float off = (along + 0.5 * long_) / long_ - place + 0.10 * sin(0.21 * t + 2.1 * n);
            float thin = mix(0.12, 0.26, fade);
            float here = exp(-off * off / (thin * thin));
            vec3 way = axis == 0 ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0);
            vec3 at = q * mix(2.2, 4.2, detail) / size + way * t * mix(0.16, 0.62, place) + vec3(0.0, 0.06 * t, 9.0 * n);
            float cloud = smoothstep(0.34, 0.72, vfxFbm3(at, 3.0));
            float use = clamp(0.5 * many - n * 0.5 + 0.5, 0.0, 1.0);
            vfxAddLight(sum, 1.0 * here * cloud * use * there, dlHue(n));
            white = max(white, 0.18 * here * cloud * cloud * wall);
        }
    }

    float big = 1.05 * sum.x;
    float wash = 0.14 * lit * wall * (0.3 + 1.2 * drift);
    float light = big + wash;
    float tone = (big * vfxLightHue(sum) + wash * vfxLoop01(drift * 2.0 + 0.05 * t)) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(white, 0.0, 0.8), 1.0);
}
