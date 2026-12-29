# Name
name: Press Pulse
class: PressPulse
category: Reactive
description: One clean pulse from every key and button you press - a ring, a filled wave, a shock or a tap, in many shapes, through the room or along the desk
global: presses speed brightness size fps color surface bands
resolution: 48
speed: 80
rainbow: true
pattern_label: Mode:
pattern_key: press_pulse
pattern: Ring | One clean ring runs out from the key.
pattern: Filled | The light fills up from the key to the edge of the wave.
pattern: Shock | A short hard kick that dies down on its way.
pattern: Tap | The simplest: the light jumps up around the key and is gone.
combo: pulse_way 0 | They run:
option: All around
option: Flat along the desk
option: Upright, facing you
option: Upright, front to back
option: Walls left and right
option: Walls up and down
option: Walls front and back
option: Walls all ways
combo: pulse_shape 0 @pulse_way:0,1,2,3 | Shape:
option: Round
option: Box
option: Diamond
option: Column
option: Triangle
option: Square
option: Pentagon
option: Hexagon
combo: press_colour 0 | Colours: | How the presses go through your colours
option: Change on the way | The light runs through your colours on its way out.
option: One each | Every press has a colour of its own.
option: By place | Every place in the room has its colour, the light brings it out.
slider: thick 0 100 35 unit pct | Band thickness: | How thick the bands of light are that run out
slider: reach 0 100 55 unit pct | Reach: | How far it goes. 0 is only the key, 25 the keys round it, 50 the device, 100 the whole room
slider: rings 1 5 1 @press_pulse:0 | Rings: | How many rings one press makes
slider: speed_up 0 100 45 unit pct @press_pulse:0,1,2 | Speeds up: | Slow at the key, then faster and faster (0 = the same all the way)
slider: colour_run 0 100 50 unit pct @press_colour:0 | Colour change: | How far through your colours a wave runs on its way (0 = it keeps one colour)
slider: way_fade 0 100 0 unit pct @press_pulse:0,1,2 | Fades on the way: | How much dimmer it gets further from the key
slider: key_lit 0 100 0 unit pct | Key stays lit: | How long the key glows after you let go, up to ten seconds
slider: room_light 0 100 0 unit pct | Room light: | The more you press, the more the whole room glows along (0 = dark)
param: pattern
param: size_star
param: combo pulse_way
param: combo pulse_shape
param: combo press_colour
param: unit thick
param: unit reach
param: raw rings
param: unit speed_up
param: unit colour_run
param: unit way_fade
param: unit key_lit
param: unit room_light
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

/* How far out: a prism with that many sides. */
float ppPrism(vec2 d, float sides)
{
    float part = 6.2831853 / sides;
    float turn = mod(atan(d.y, d.x + (d.x == 0.0 ? 1e-6 : 0.0)) + 3.14159265, part) - 0.5 * part;
    return length(d) * cos(turn);
}
float ppAway(vec3 d, int way, int shape)
{
    vec3 a = abs(d);
    if(way == 4) return a.x;
    if(way == 5) return a.y;
    if(way == 6) return a.z;
    bool flat_ = way > 0;
    vec2 uv = way == 2 ? d.xy : (way == 3 ? d.zy : d.xz);
    float up = flat_ ? 0.0 : d.y;
    if(shape == 1 || (flat_ && shape == 5)) return max(max(abs(uv.x), abs(uv.y)), abs(up));
    if(shape == 2) return (abs(uv.x) + abs(uv.y) + abs(up)) * (flat_ ? 0.7071068 : 0.5773503);
    if(shape == 3) return length(uv);
    if(shape >= 4) return length(vec2(ppPrism(uv, float(shape - 1)), up));
    return length(vec3(uv, up));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = prPick(0, 3.0);
    float size = clamp(u_params[1], 0.35, 2.5);
    int way = prPick(2, 7.0);
    int shape = prPick(3, 7.0);
    int how = prPick(4, 2.0);
    float thick = clamp(u_params[5], 0.0, 1.0);
    float rings = mode == 0 ? clamp(floor(u_params[7] + 0.5), 1.0, 5.0) : 1.0;
    float power = 1.0 + 2.0 * clamp(u_params[8], 0.0, 1.0);
    float change = clamp(u_params[9], 0.0, 1.0);
    float fade = clamp(u_params[10], 0.0, 1.0);
    /* Typing fast: what lights a lot at once gets softer (a wall that goes up crosses a flat desk in one go), and
       taps last longer and melt together. */
    float busy = smoothstep(0.35, 0.9, u_press_info.y);
    float soft = way == 7 || mode == 3 ? 1.0 - 0.55 * busy : 1.0;
    float room = prRoom();
    vec3 q = p01 * u_shape.xyz;
    float there = prThere(p01);
    vec3 sum = vec3(0.0);
    float white = 0.0;

    KEEP_LOOP for(int i = 0; i < 32; ++i)
    {
        if(i >= u_press_count) break;
        vec3 d = q - prPlace(i);
        float gap = prGap(i);
        float number = prNumber(i);
        float reach = prReach(i, clamp(u_params[6], 0.0, 1.0));
        float dist = length(d);
        float shown = max(there, exp(-pow(dist / (5.0 * gap), 2.0)));

        float key = prKept(i, clamp(u_params[11], 0.0, 1.0)) * exp(-pow(dist / (1.2 * gap * size), 2.0));
        if(key > 0.004) prAdd(sum, key, prHue(how, number, 0.0, change, p01));

        float life = (0.30 + 0.70 * reach / room) * (mode == 2 ? 0.7 : 1.0);
        if(mode == 3) life = 0.4 + 0.6 * busy;
        float gone = prAge(i) / life;
        if(gone >= 1.0) continue;
        float wide = size * max(0.6 * gap + mix(0.012, 0.13, pow(thick, 1.5)) * reach, 0.02);
        float front = reach * pow(gone, power);
        float begin = smoothstep(0.0, 0.06, gone);
        float v = 0.0;
        float away = 0.0;
        /* Walls all ways are three pulses at once, the strongest one shows. */
        KEEP_LOOP for(int wall = 0; wall < 3; ++wall)
        {
            if(wall > 0 && way != 7) break;
            float out_ = ppAway(d, way == 7 ? 4 + wall : way, shape);
            float off = front - out_;
            float x = off / wide;
            float here = 0.0;
            if(mode == 0)
            {
                float apart = max(size * 0.13 * reach, 2.8 * wide);
                float nr = clamp(floor(off / apart + 0.5), 0.0, rings - 1.0);
                x = (off - apart * nr) / wide;
                here = pow(0.62, nr) * exp(-1.2 * x * x) * (1.0 - smoothstep(0.72, 1.0, gone));
            }
            else if(mode == 1)
            {
                float inner = 0.42 + 0.58 * clamp(out_ / max(front, 1e-4), 0.0, 1.0);
                here = max(exp(-1.2 * x * x), off > 0.0 ? inner * exp(-1.6 * off / reach) : 0.0) * (1.0 - smoothstep(0.52, 1.0, gone));
            }
            else if(mode == 2)
            {
                here = exp(-0.8 * x * x) * (1.0 - gone) * (1.0 - gone);
                here = max(here, exp(-pow(out_ / (2.0 * wide), 2.0)) * exp(-9.0 * gone));
            }
            else
            {
                /* All of it at once, as wide as it reaches. */
                here = exp(-pow(out_ / (0.3 * reach + wide), 2.0)) * (1.0 - gone) * (1.0 - gone);
            }
            if(way == 5 || (way == 7 && wall == 1)) here *= 1.0 - 0.8 * busy;
            if(here > v) { v = here; away = out_; }
        }
        /* Flat: a thin sheet at the height of the key. */
        if(way >= 1 && way <= 3)
        {
            float beside = way == 1 ? d.y : (way == 2 ? d.z : d.x);
            v *= exp(-pow(beside / max(2.5 * wide, 0.05), 2.0));
        }
        float run = clamp(away / reach, 0.0, 1.0);
        v *= soft * begin * (mode == 3 ? 1.0 : 1.0 - fade * run * run);
        if(v < 0.004) continue;
        prAdd(sum, v * shown, prHue(how, number, run, change, p01));
        white = max(white, (mode == 2 ? 0.45 : 0.10) * v * v * (1.0 - gone) * shown);
    }

    prAdd(sum, prGlow(p01, clamp(u_params[12], 0.0, 1.0)) * there, prHue(how == 1 ? 0 : how, u_press_info.z, 0.0, 0.0, p01));
    out_color = vec4(1.0 - exp(-2.0 * sum.x), clamp(prTone(sum), 0.0, 1.0), clamp(white, 0.0, 0.75), 1.0);
}
