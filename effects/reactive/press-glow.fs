# Name
name: Press Glow
class: PressGlow
category: Reactive
description: The keys and buttons you press light up and stay a while - a glow, ink that spreads and mixes, or sparks that fly out into the room
global: presses speed@press_look:1,2 brightness size fps color surface bands
resolution: 48
speed: 60
rainbow: true
particles: 2048
pattern_label: Mode:
pattern_key: press_look
pattern: Glow | Simple: what you press lights up, for as long as you hold it, and fades.
pattern: Ink | Every press is a drop of ink that spreads, and pushes away the ones before.
pattern: Sparks | Sparks fly up from the key, fall and bounce on the floor.
combo: press_colour 1 | Colours: | How the presses go through your colours
option: Change on the way | The light runs through your colours on its way out.
option: One each | Every press has a colour of its own.
option: By place | Every place in the room has its colour, the light brings it out.
slider: reach 0 100 75 unit pct @press_look:1,2 | Reach: | How far it goes. 0 is only the key, 25 the keys round it, 50 the device, 100 the whole room
slider: colour_run 0 100 50 unit pct @press_colour:0 | Colour change: | How far through your colours the light runs on its way (0 = it keeps one colour)
slider: sparks 4 64 40 @press_look:2 | Sparks: | How many sparks fly from one press
slider: key_lit 0 100 25 unit pct | Key stays lit: | How long the key glows after you let go, up to ten seconds
slider: room_light 0 100 0 unit pct | Room light: | The more you press, the more the whole room glows along (0 = dark)
param: pattern
param: size_star
param: combo press_colour
param: unit reach
param: raw sparks
param: unit key_lit
param: unit room_light
param: unit colour_run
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

/* 64 for each press. Half of them skim along the desk, the others fly up. */
void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = vec4(0.0);
    b = vec4(0.0);
    c = vec4(0.0);
    d = vec4(0.0);
    int press = i / 64;
    int nr = i % 64;
    if(prPick(0, 2.0) != 2 || press >= u_press_count || float(nr) >= u_params[4]) return;
    float number = prNumber(press);
    vec3 r = vec3(vfxHash21(vec2(float(nr), number)), vfxHash21(vec2(float(nr) + 70.0, number)), vfxHash21(vec2(float(nr) + 140.0, number)));
    float reach = prReach(press, clamp(u_params[3], 0.0, 1.0));
    float life = (0.45 + 0.95 * reach / prRoom()) * (0.55 + 0.45 * r.z);
    float e = prAge(press) / life;
    if(e >= 1.0) return;
    bool skims = nr % 2 == 0;
    float turn = 6.2831853 * r.x;
    float up = skims ? 0.02 : 0.35 + 0.65 * r.y;
    vec3 way = vec3(cos(turn) * sqrt(1.0 - up * up), up, sin(turn) * sqrt(1.0 - up * up)) * reach * (0.35 + 0.65 * r.z);
    float then_ = max(e - 0.07, 0.0);
    vec3 from = prPlace(press);
    vec3 at = from + way * (1.0 - exp(-2.6 * e)) * 1.08;
    vec3 was = from + way * (1.0 - exp(-2.6 * then_)) * 1.08;
    if(!skims)
    {
        at.y = abs(at.y - 0.9 * reach * e * e);
        was.y = abs(was.y - 0.9 * reach * then_ * then_);
    }
    float size = clamp(u_params[1], 0.35, 2.5);
    a = vec4(at / u_shape.xyz, max(0.6 * prGap(press), 0.024) * size);
    float shine = smoothstep(0.0, 0.03, e) * (1.0 - e);
    b = vec4(2.4 * shine, prHue(prPick(2, 2.0), number, e, clamp(u_params[7], 0.0, 1.0), at / u_shape.xyz), 0.6 * (1.0 - e) * (1.0 - e), 0.0);
    c = vec4(was / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = prPick(0, 2.0);
    float size = clamp(u_params[1], 0.35, 2.5);
    int how = prPick(2, 2.0);
    vec3 q = p01 * u_shape.xyz;
    float there = prThere(p01);
    float room = prRoom();
    vec3 sum = vec3(0.0);
    float white = 0.0;
    float change = clamp(u_params[7], 0.0, 1.0);
    /* Ink: newest first, so each covers what lies under it. */
    float clear = 1.0;

    KEEP_LOOP for(int i = 0; i < 32; ++i)
    {
        if(i >= u_press_count) break;
        vec3 d = q - prPlace(i);
        float dist = length(d);
        float gap = prGap(i);
        float number = prNumber(i);
        float kept = prKept(i, clamp(u_params[5], 0.0, 1.0));
        if(kept > 0.0)
        {
            float key = exp(-pow(dist / ((mode == 0 ? 1.7 : 1.1) * gap * size), 2.0));
            /* A lamp in the key: what is close to it gets some of its light. */
            float lamp = mode == 0 ? 0.30 / pow(1.0 + pow(dist / (5.0 * gap * size), 2.0), 2.0) : 0.0;
            float v = kept * max(key, lamp);
            if(v > 0.004) prAdd(sum, v, prHue(how, number, 0.5 * clamp(dist / (10.0 * gap), 0.0, 1.0), change, p01));
            white = max(white, 0.30 * kept * kept * key * key);
        }
        if(mode != 1) continue;

        float reach = prReach(i, clamp(u_params[3], 0.0, 1.0));
        float e = prAge(i) / (0.8 + 0.7 * reach / room);
        if(e >= 1.0) continue;
        float far_ = reach * size * (1.0 - exp(-4.0 * e)) + gap;
        vec3 n = d * 3.2 / max(reach * size, 0.03);
        float rough = vfxNoise3(n + vec3(number, 0.6 * e, 0.0)) - 0.5 + 0.5 * (vfxNoise3(2.3 * n + vec3(7.0, number, 1.2 * e)) - 0.5);
        float m = dist * (1.0 + 0.9 * rough) / far_;
        float drop = smoothstep(1.0, 0.65, m) * smoothstep(0.0, 0.03, e) * (1.0 - smoothstep(0.35, 1.0, e));
        if(drop < 0.004) continue;
        /* Thickest at its edge, like a drop that dries. */
        float thick = 0.55 + 0.45 * smoothstep(0.35, 0.85, m);
        prAdd(sum, clear * drop * thick * there, prHue(how, number, clamp(dist / far_, 0.0, 1.0), change, p01));
        clear *= 1.0 - drop;
    }

    vec3 dots = mode == 2 ? particlesAt(p01) : vec3(0.0);
    vec3 far = mode == 2 ? particlesLight(p01) : vec3(0.0);
    float own = 2.0 * dots.x;
    float spill = 5.0 * far.x;
    spill = 0.55 * spill / (0.8 + spill) * there;
    prAdd(sum, spill, far.y);
    prAdd(sum, own, dots.y);
    prAdd(sum, prGlow(p01, clamp(u_params[6], 0.0, 1.0)) * there * clear, prHue(how == 1 ? 0 : how, u_press_info.z, 0.0, 0.0, p01));
    out_color = vec4(1.0 - exp(-2.0 * sum.x), clamp(prTone(sum), 0.0, 1.0),
                     clamp(max(white, dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.75), 1.0);
}
