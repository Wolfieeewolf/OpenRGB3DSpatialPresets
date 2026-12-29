# Name
name: Press Waves
class: PressWaves
category: Reactive
description: Every key and button you press sends light through your room - rings like a drop in water that bounce off the walls, blasts, or walls of light
global: presses speed brightness size fps color surface bands
resolution: 48
speed: 70
rainbow: true
pattern_label: Mode:
pattern_key: press_wave
pattern: Ripple | Rings run out from the key like a drop in water, and come back from the walls.
pattern: Blast | Every press is a blast that lights up the room and rolls out through it.
pattern: Light walls | Simple: walls of light run away from the key to both sides.
combo: wave_shape 0 @press_wave:0 | Shape:
option: Round
option: Square
option: Diamond
option: Hexagon
combo: wave_way 0 @press_wave:2 | They run:
option: Left and right
option: Front and back
option: Up and down
option: All ways
combo: press_colour 0 | Colours: | How the presses go through your colours
option: Change on the way | The light runs through your colours on its way out.
option: One each | Every press has a colour of its own.
option: By place | Every place in the room has its colour, the light brings it out.
slider: thick 0 100 35 unit pct | Band thickness: | How thick the bands of light are that run out
slider: reach 0 100 85 unit pct | Reach: | How far it goes. 0 is only the key, 25 the keys round it, 50 the device, 100 the whole room
slider: rings 1 5 3 @press_wave:0 | Rings: | How many rings one press makes
slider: bounce 0 100 50 unit pct @press_wave:0,2 | Bounce: | How much of the light comes back from the walls (0 = none)
slider: colour_run 0 100 50 unit pct @press_colour:0 | Colour change: | How far through your colours a wave runs on its way (0 = it keeps one colour)
slider: trail 0 100 0 unit pct @press_wave:0,2 | Light left behind: | How much light stays where a band has been (0 = a clean band)
slider: way_fade 0 100 45 unit pct | Fades on the way: | How much dimmer it gets further from the key
slider: key_lit 0 100 15 unit pct | Key stays lit: | How long the key glows after you let go, up to ten seconds
slider: room_light 0 100 0 unit pct | Room light: | The more you press, the more the whole room glows along (0 = dark)
param: pattern
param: size_star
param: combo wave_shape
param: combo wave_way
param: combo press_colour
param: unit reach
param: raw rings
param: unit bounce
param: unit way_fade
param: unit key_lit
param: unit room_light
param: unit thick
param: unit colour_run
param: unit trail
finish: light

# Effect
/* Places are 0..1 of the box, everything else is measured in true proportions (p01 * u_shape.xyz). */
int prPick(int param, float most) { return int(clamp(u_params[param], 0.0, most) + 0.5); }
vec3 prPlace(int i) { return u_presses[2 * i].xyz * u_shape.xyz; }
float prAge(int i) { return u_presses[2 * i].w; }
float prLetGo(int i) { return u_presses[2 * i + 1].x; }
float prGap(int i) { return max(u_presses[2 * i + 1].y, 0.004); }
float prNumber(int i) { return u_presses[2 * i + 1].w; }
float prRoom() { return max(length((u_light_count > 0 ? u_lights_high.xyz - u_lights_low.xyz : vec3(1.0)) * u_shape.xyz), 0.1); }
/* How far the light goes: 0 its own key, a quarter the keys round it, half its device, 1 the whole room. */
float prReach(int i, float far_)
{
    float near_ = 3.5 * prGap(i);
    float device = max(1.1 * u_presses[2 * i + 1].z, near_);
    if(far_ <= 0.25) return mix(1.2 * prGap(i), near_, far_ / 0.25);
    if(far_ <= 0.5) return mix(near_, device, (far_ - 0.25) / 0.25);
    return mix(device, max(prRoom(), device), (far_ - 0.5) / 0.5);
}
/* The place on the colours. run: 0..1 on its way out, change: how far through them that takes it. One press
   starts just beside the last, unless each has a colour of its own. */
float prHue(int how, float number, float run, float change, vec3 p01)
{
    if(how == 1) return vfxLoop01(0.763932 * mod(number, 21.0));
    if(how == 2) return vfxLoop01(dot(p01, vec3(0.95, 0.35, 0.45)));
    return vfxLoop01(number / 42.0 + change * run);
}
/* Where lights meet, the stronger one gives the colour: halfway between two colours lies a third one that
   nobody asked for. Begin with vec3(0.0); x = how bright, prTone = which colour. */
void prAdd(inout vec3 sum, float value, float hue)
{
    float v = clamp(value, 0.0, 1.0);
    float w = pow(v, 10.0) + 1e-20;
    sum = vec3(max(sum.x, v) + 0.25 * min(sum.x, v) * (1.0 - max(sum.x, v)), sum.y + w * hue, sum.z + w);
}
float prTone(vec3 sum) { return sum.y / max(sum.z, 1e-20); }
/* The light belongs on walls and things, the air only gets a breath of it. */
float prThere(vec3 p01)
{
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    return mix(0.08, 1.0, max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01)));
}
/* What is left of the key's own light. stays: 0..1, up to ten seconds. */
float prKept(int i, float stays)
{
    float left = 1.0 - prLetGo(i) / max(10.0 * stays * stays, 0.12);
    return left > 0.0 ? left * left : 0.0;
}
/* The more you type, the more the whole room glows along. */
float prGlow(vec3 p01, float much)
{
    vec3 q = p01 * u_shape.xyz;
    return 0.5 * much * u_press_info.y * (0.45 + 1.1 * vfxNoise3(q * 1.3 + vec3(0.0, 9.0, 0.5 * u_time)));
}

float pwAway(vec3 d, int shape)
{
    vec3 a = abs(d);
    if(shape == 1) return max(a.x, max(a.y, a.z));
    if(shape == 2) return a.x + a.y + a.z;
    if(shape == 3) return max(max(a.x, 0.5 * a.x + 0.8660254 * a.z), a.y);
    return length(d);
}
/* Rings behind one another. trail: the light where they have been. */
float pwRings(float away, float front, float wide, float apart, float rings, float trail)
{
    float off = front - away;
    float left = off > 0.0 ? 0.5 * trail * exp(-0.5 * off / apart) : 0.0;
    float nr = clamp(floor(off / apart + 0.5), 0.0, ceil(rings) - 1.0);
    off = (off - apart * nr) / wide;
    return max(pow(0.62, nr) * clamp(rings - nr, 0.0, 1.0) * exp(-1.2 * off * off), left) * smoothstep(0.0, wide, front);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = prPick(0, 2.0);
    float size = clamp(u_params[1], 0.35, 2.5);
    int shape = prPick(2, 3.0);
    int way = prPick(3, 3.0);
    int how = prPick(4, 2.0);
    float rings = clamp(floor(u_params[6] + 0.5), 1.0, 5.0);
    float bounce = clamp(u_params[7], 0.0, 1.0);
    float fade = clamp(u_params[8], 0.0, 1.0);
    float thick = clamp(u_params[11], 0.0, 1.0);
    float change = clamp(u_params[12], 0.0, 1.0);
    float trail = clamp(u_params[13], 0.0, 1.0);
    /* Typing fast: fewer rings from each press, so they stay clear of one another. */
    float busy = smoothstep(0.35, 0.9, u_press_info.y);
    rings = mix(rings, 1.0, busy);
    /* A wall that goes up crosses a flat desk all at once: with fast typing that would only blink. */
    float upright = 1.0 - 0.8 * busy;
    bounce *= mode == 2 ? 1.0 - 0.8 * busy : 1.0;
    float room = prRoom();
    vec3 q = p01 * u_shape.xyz;
    float there = prThere(p01);
    vec3 sum = vec3(0.0);
    float white = 0.0;

    KEEP_LOOP for(int i = 0; i < 32; ++i)
    {
        if(i >= u_press_count) break;
        vec3 from = prPlace(i);
        vec3 d = q - from;
        float gap = prGap(i);
        float number = prNumber(i);
        float reach = prReach(i, clamp(u_params[5], 0.0, 1.0));
        float age = prAge(i);
        float kept = prKept(i, clamp(u_params[9], 0.0, 1.0));
        float dist = length(d);

        float key = kept * exp(-pow(dist / (1.2 * gap * size), 2.0));
        if(key > 0.004) prAdd(sum, key, prHue(how, number, 0.0, change, p01));

        float life = 0.22 + 0.75 * reach / room;
        float gone = age / (mode == 1 ? 1.5 * life : life);
        if(gone >= 1.0) continue;
        float front = reach * gone;
        float wide = size * max(0.6 * gap + mix(0.012, 0.13, pow(thick, 1.5)) * reach, 0.02);
        float apart = max(size * 0.13 * reach, 2.8 * wide);
        float end = (mode == 2 && way == 3 ? 1.0 - 0.55 * busy : 1.0) * (1.0 - smoothstep(0.6, 1.0, gone)) * (mode == 1 ? 1.0 : smoothstep(0.0, mode == 2 ? 0.16 : 0.08, gone));
        float v = 0.0;
        float away = dist;
        float hot = 0.0;

        if(mode == 0)
        {
            away = pwAway(d, shape);
            v = pwRings(away, front, wide, apart, rings, trail);
            if(bounce > 0.0)
            {
                /* What comes back from a wall seems to come from behind it. */
                KEEP_LOOP for(int side = 0; side < 6; ++side)
                {
                    vec3 behind = from;
                    int axis = side / 2;
                    float wall = side % 2 == 0 ? 0.0 : 2.0;
                    if(axis == 0) behind.x = wall * u_shape.x - from.x;
                    else if(axis == 1) behind.y = wall * u_shape.y - from.y;
                    else behind.z = wall * u_shape.z - from.z;
                    float back = pwAway(q - behind, shape);
                    float echo = 0.8 * bounce * pwRings(back, front, wide, apart, rings, trail) * step(away, front);
                    if(echo > v) { v = echo; away = back; }
                }
            }
            hot = 0.25 * v * v * exp(-6.0 * gone);
        }
        else if(mode == 1)
        {
            /* Fast at first; the ball of fire in the middle lights everything round it and cools down. */
            front = reach * (1.0 - pow(1.0 - gone, 2.2));
            float rough = vfxNoise3(d * 5.0 / max(reach, 0.05) + vec3(number, -1.5 * age, 0.0)) - 0.5;
            float off = dist - front * (1.0 + 0.30 * rough);
            float skin = 1.5 * wide;
            float band = exp(-pow(off / (off > 0.0 ? 0.6 * skin : 1.6 * skin), 2.0));
            float rise = smoothstep(0.0, 0.05, gone);
            float cool = exp(-4.5 * gone) * rise;
            float ball = (0.10 + 0.22 * gone) * reach + gap;
            float fire = exp(-pow(dist * (1.0 + 0.8 * rough) / ball, 2.0)) * cool;
            float lamp = cool / (1.0 + pow(dist / (0.30 * reach + gap), 2.0));
            float smoke = off < 0.0 ? 0.28 * smoothstep(-0.25, 0.3, rough) * (1.0 - gone) : 0.0;
            v = max(max(band, smoke), max(1.2 * fire, 0.55 * lamp));
            hot = max(0.75 * fire, 0.3 * band * band * (1.0 - gone));
        }
        else
        {
            KEEP_LOOP for(int axis = 0; axis < 3; ++axis)
            {
                bool runs = way == 3 || (way == 0 && axis == 0) || (way == 1 && axis == 2) || (way == 2 && axis == 1);
                if(!runs) continue;
                float at = axis == 0 ? q.x : (axis == 1 ? q.y : q.z);
                float start = axis == 0 ? from.x : (axis == 1 ? from.y : from.z);
                float last = axis == 0 ? u_shape.x : (axis == 1 ? u_shape.y : u_shape.z);
                float here = pwRings(abs(at - start), front, wide, apart, 1.0, trail);
                float back = 0.8 * bounce * max(pwRings(at + start, front, wide, apart, 1.0, trail), pwRings(2.0 * last - at - start, front, wide, apart, 1.0, trail));
                here = max(here, back) * (axis == 1 ? upright : 1.0);
                if(here > v) { v = here; away = front; }
            }
        }
        float run = clamp(away / reach, 0.0, 1.0);
        v *= end * mix(1.0, pow(1.0 - 0.9 * run, 1.4), fade);
        if(v < 0.004) continue;
        float shown = max(there, exp(-pow(dist / (5.0 * gap), 2.0)));
        prAdd(sum, v * shown, prHue(how, number, run, change, p01));
        white = max(white, hot * end * shown);
    }

    prAdd(sum, prGlow(p01, clamp(u_params[10], 0.0, 1.0)) * there, prHue(how == 1 ? 0 : how, u_press_info.z, 0.0, 0.0, p01));
    out_color = vec4(1.0 - exp(-2.0 * sum.x), clamp(prTone(sum), 0.0, 1.0), clamp(white, 0.0, 0.75), 1.0);
}
