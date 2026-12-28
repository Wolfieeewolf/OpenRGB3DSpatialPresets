# Name
name: Patterns
class: Patterns
category: Volume
description: Pick a pattern and it plays over your walls at full size - comets, whirlpools, fire, falling signs and many more, each in its own colours or yours
resolution: 48
speed: 40
global: speed brightness frequency size fps color surface bands thickness
pattern_source: kernels
pattern_label: Pattern:
pattern_key: patterns_kernel
pattern_index: 11
combo: patterns_layout 0 | Layout: | Which way the pattern runs through the room
option: Round your walls
option: Left to right
option: Floor to ceiling
option: Front to back
option: Across, at an angle
option: Round the middle
option: Corner to corner
option: From the middle out
option: The whole room at once
combo: patterns_way 0 | Runs: | Which end it starts from
option: Forwards
option: Backwards | From the other end.
option: Back and forth
slider: patterns_repeats 1 16 4 | How many: | How many times the pattern fits along its way
slider: patterns_direction 0 360 0 | Angle: | Turns the pattern round the room
slider: aim 0 100 50 unit pct | Near your lights: | How closely the pattern fits round your lights (0 = the whole room)
slider: room_light 0 100 50 unit pct | Room light: | How strongly it lights the rest of your walls and things
param: motion_clock
param: size_star
param: freq_n
param: gthickness
param: combo patterns_layout
param: raw patterns_repeats
param: raw patterns_direction
param: unit aim
param: unit room_light
param: combo patterns_way
colors: 3A128C 4B3CFF 2E9BFF 8CE8FF F4FDFF
finish: light

# Effect
/* The plugin puts the chosen pattern in front as kernelAt, see patterns/README.md. */
int ptLayout()
{
    int chosen = int(clamp(u_params[4], 0.0, 8.0) + 0.5);
    return chosen == 0 ? 9 : chosen - 1;
}

/* The other way round: the same pattern in a mirror that lies across its way. */
vec3 ptMirror(vec3 p, int layout_id)
{
    if(layout_id == 1) return vec3(p.x, 1.0 - p.y, p.z);
    if(layout_id == 2) return vec3(p.xy, 1.0 - p.z);
    if(layout_id == 3) return vec3(1.0 - p.x, p.y, 1.0 - p.z);
    if(layout_id == 5) return 1.0 - p;
    if(layout_id == 6)
    {
        vec3 l = p * 2.0 - 1.0;
        return 0.5 + 0.5 * mix(vec3(-1.0), vec3(1.0), step(0.0, l)) * (1.0 - abs(l));
    }
    return vec3(1.0 - p.x, p.yz);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    float t = u_params[0] * mix(1.3, 2.6, clamp(u_params[2], 0.0, 1.0));
    float thick = clamp(u_params[3], 0.0, 1.0);
    float aim = clamp(u_params[7], 0.0, 1.0);
    float lit = clamp(u_params[8], 0.0, 1.0);

    /* The box the pattern lies in: the whole room, or drawn in round the lights. */
    vec3 low = vec3(0.0);
    vec3 high = vec3(1.0);
    if(u_light_count > 0)
    {
        vec3 middle = 0.5 * (u_lights_low.xyz + u_lights_high.xyz);
        vec3 half_ = max(0.5 * (u_lights_high.xyz - u_lights_low.xyz) + 0.02, vec3(0.16));
        low = mix(low, clamp(middle - half_, 0.0, 1.0), aim);
        high = mix(high, clamp(middle + half_, 0.0, 1.0), aim);
    }
    vec3 at = clamp((p01 - low) / max(high - low, vec3(0.05)), 0.0, 1.0);

    int way = int(clamp(u_params[9], 0.0, 2.0) + 0.5);
    if(way == 2) t = 5.0 * sin(t / 5.0);
    else if(way == 1 && ptLayout() == 7) t = -t;
    else if(way == 1) at = ptMirror(at, ptLayout());
    float tone;
    float repeats = u_params[5] / sqrt(clamp(u_params[1], 0.35, 2.5));
    float value = kernelAt(at, ptLayout(), u_params[6], repeats, t, tone);

    /* Light belongs on walls and things; the air only glows a little. */
    vec3 away = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(away.x, min(away.y, away.z))), vfxLightsNear(p01));
    float strong = pow(value, mix(2.1, 0.75, thick)) * mix(0.12, 1.0, wall);
    float drift = vfxNoise3((p01 - 0.5) * u_shape.xyz * 1.4 + vec3(0.0, 0.11 * t, 5.0));
    float wash = 0.20 * lit * wall * (0.3 + 1.2 * drift);
    /* The colours wander a little from place to place, so all of them get bright parts. */
    tone = clamp(0.42 + (tone - 0.5) * 1.35 + 1.7 * (drift - 0.5), 0.0, 1.0);
    float light = 1.45 * strong + wash;
    float place = (1.45 * strong * tone + wash * 0.80 * vfxLoop01(2.0 * drift + 0.05 * t)) / max(light, 1e-4);
    float white = 0.30 * smoothstep(0.80, 1.0, value) * wall;
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(place, 0.0, 1.0), white, 1.0);
}
