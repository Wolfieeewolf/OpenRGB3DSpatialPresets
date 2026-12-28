# Name
name: Pulse Ring
class: PulseRing
category: Volume
description: Rings of light that run out through your room - classic pulses and a radial rainbow, shockwaves with sparks, drops that ripple on your lights, and big rings that turn round you
resolution: 48
speed: 40
particles: 3072
instances: 11
global: speed brightness frequency detail size fps color surface bands thickness count@ring_style:3
pattern_label: Mode:
pattern_key: ring_style
pattern: Pulse | Rings run out from the middle to your walls, one after the other.
pattern: Radial Rainbow | All colours round the middle, turning, with soft waves running out.
pattern: Shockwave | A blast swells and its front rolls out over the room, with sparks riding on it.
pattern: Ripples | Drops land on your lights and walls, and their rings cross each other.
pattern: Gyroscope | Big rings that turn all the way round you, with a light racing along each.
combo: ring_way 0 @ring_style:0,1 | Direction: | Which way the rings run
option: Outwards | From the middle to the walls.
option: Inwards | From the walls to the middle.
option: Back and forth | Out, and back in again.
option: Floor to ceiling
option: Ceiling to floor
option: Left to right
option: Right to left
option: Front to back
option: Back to front
combo: ring_play 0 @ring_style:2,3,4 | Direction: | Which way it plays
option: As made
option: Backwards | Blasts and ripples run back together, hoops turn the other way.
option: Back and forth
combo: pulse_shape 1 @ring_style:0,1,2 | Pulse shape:
option: Circle | Round, the same at every height.
option: Sphere | Round in every direction.
option: Hexagon
option: Triangle
option: Square
slider: hole_size 0 75 8 unit pct @ring_style:0,1,2,4 | Hole size: | How much stays dark in the middle
slider: pulse_amplitude 20 200 100 unit pct | Pulse amplitude: | How bright the rings are
slider: direction_deg 0 360 0 | Phase: | Turns the rainbow, or shifts the rings in time
slider: sparks 0 100 60 unit pct @ring_style:2 | Sparks: | How many sparks the shockwave carries
slider: aim 0 100 50 unit pct | Near your lights: | How much the rings start at your lights (0 = in the middle, or anywhere on the walls)
slider: room_light 0 100 50 unit pct | Room light: | How strongly the rings light your walls and things
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: freq_n
param: gthickness
param: gcount 2 24
param: combo pulse_shape
param: unit hole_size
param: unit pulse_amplitude
param: turn direction_deg
param: unit sparks
param: unit aim
param: unit room_light
param: combo ring_way
param: combo ring_play
colors: FF3D6E FF8A2E FFD84A 35E0C8 3A7BFF
finish: light

# Effect
/* Places are 0..1 of the box, everything else is measured in true proportions (p01 * u_shape.xyz). */
const float kTurn = 6.2831853;

int prMode() { return int(clamp(u_params[1], 0.0, 4.0) + 0.5); }
int prWay() { return int(clamp(u_params[14], 0.0, 8.0) + 0.5); }
float prTime()
{
    float t = u_params[0] * mix(1.3, 2.6, clamp(u_params[4], 0.0, 1.0));
    int play = int(clamp(u_params[15], 0.0, 2.0) + 0.5);
    if(prMode() < 2) play = prWay() == 2 ? 2 : 0;
    if(play == 1) t = -t;
    else if(play == 2) t = 5.0 * sin(t / 5.0);
    return t + 20.0 * u_params[10];
}
float prSize() { return clamp(u_params[2], 0.35, 2.5); }
float prRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }
float prReach() { return 0.5 * length(u_shape.xyz); }

vec3 prWalk(float t, float pull)
{
    if(u_light_count <= 0 || pull <= 0.0) return vec3(0.5);
    float s = t * 0.08 + 5.0;
    float j = floor(s);
    vec3 now = vfxLightPlace(vfxHash11(mod(j, 311.0) + 0.7));
    vec3 next = vfxLightPlace(vfxHash11(mod(j + 1.0, 311.0) + 0.7));
    return mix(vec3(0.5), mix(now, next, smoothstep(0.30, 1.0, s - j)), pull);
}

float prSides(vec2 p, float n)
{
    float an = kTurn / n;
    float a = atan(p.y, p.x);
    return cos(floor(0.5 + a / an) * an - a) * length(p);
}
/* How far out a place is, in the shape's own way: a ring is where this equals its radius. */
float prFar(vec3 l, int shape)
{
    if(shape == 1) return length(l);
    if(shape == 2) return 1.07 * prSides(l.xz, 6.0);
    if(shape == 3) return 1.45 * prSides(l.xz, 3.0);
    if(shape == 4) return 1.12 * max(abs(l.x), abs(l.z));
    return length(l.xz);
}

/* Two blasts take turns. x = how far it is (0..1), y = which one. */
vec2 prBlast(int i, float t)
{
    float clock = t / 7.0 + 5.0 + 0.5 * float(i);
    return vec2(fract(clock), 2.0 * floor(clock) + float(i));
}
vec3 prBlastPlace(float which)
{
    float aim = clamp(u_params[12], 0.0, 1.0);
    vec3 spot = 0.5 + (vec3(prRand(which, 0.0, 1.0), prRand(which, 0.0, 2.0), prRand(which, 0.0, 3.0)) - 0.5) * 0.35;
    if(u_light_count > 0) spot = mix(spot, vfxLightPlace(prRand(which, 0.0, 4.0)), aim);
    return spot;
}
float prFront(float e) { return 1.9 * prReach() * sqrt(prSize()) * (1.0 - pow(1.0 - clamp((e - 0.10) / 0.90, 0.0, 1.0), 1.7)); }

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    if(prMode() != 2) return;
    float n = float(i);
    if(prRand(n, 0.0, 20.0) > clamp(u_params[11], 0.0, 1.0)) return;
    float t = prTime();
    vec2 blast = prBlast(i % 2, t);
    float e = blast.x;
    if(e < 0.10) return;
    float front = prFront(e);
    vec3 way = vec3(prRand(n, blast.y, 21.0), prRand(n, blast.y, 22.0), prRand(n, blast.y, 23.0)) * 2.0 - 1.0;
    way = normalize(way + 1e-3);
    /* They ride on the front, then fall behind it. */
    float slow = mix(0.60, 1.02, sqrt(prRand(n, blast.y, 24.0)));
    vec3 at = prBlastPlace(blast.y) * u_shape.xyz + way * front * slow;
    at += 0.10 * e * vfxCurl3(at * 2.5 + vec3(0.0, 0.3 * t, blast.y));
    at.y -= 0.35 * (1.0 - slow) * e * e;
    float life = mix(0.45, 0.95, prRand(n, blast.y, 25.0));
    float fade = smoothstep(0.10, 0.16, e) * smoothstep(life, 0.35 * life, e);
    a = vec4(at / u_shape.xyz, 0.014);
    b = vec4(1.6 * fade, vfxLoop01(0.35 * blast.y + 0.9 * e + 0.25 * prRand(n, 1.0, 26.0)), 0.55 * (1.0 - e), 0.0);
    c = vec4((at - way * 0.06 * (1.0 - e)) / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = prMode();
    float t = prTime();
    float size = prSize();
    float fine = clamp(u_params[3], 0.0, 1.0);
    float thick = clamp(u_params[5], 0.0, 1.0);
    int shape = int(clamp(u_params[7], 0.0, 4.0) + 0.5);
    float hole = clamp(u_params[8], 0.0, 0.75);
    float amp = clamp(u_params[9], 0.2, 2.0);
    float aim = clamp(u_params[12], 0.0, 1.0);
    float lit = clamp(u_params[13], 0.0, 1.0);
    float reach = prReach();
    vec3 q = p01 * u_shape.xyz;
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float wide = max(reach * mix(0.035, 0.22, thick) * mix(1.25, 0.8, fine), 0.5 * min(u_light_gap, 0.12));

    vec3 sum = vec3(0.0);
    float white = 0.0;
    if(mode == 0 || mode == 1)
    {
        vec3 l = q - prWalk(t, 0.45 * aim) * u_shape.xyz;
        float far_ = prFar(l, shape);
        float full = reach * (shape == 1 ? 1.12 : 0.95) * sqrt(size);
        int go = prWay();
        if(go > 2)
        {
            /* From one side to the other. The shape bends the rings a little. */
            int ax = go < 5 ? 1 : (go < 7 ? 0 : 2);
            float along = go % 2 == 1 ? p01[ax] : 1.0 - p01[ax];
            far_ = along * u_shape[ax] + 0.22 * far_;
            full = (u_shape[ax] + 0.22 * full) * sqrt(size);
        }
        float dark = hole * reach * 0.85;
        float open = smoothstep(dark - 0.5 * wide, dark + 0.5 * wide, far_ + (hole < 0.01 ? wide : 0.0));
        float there = open * mix(0.10, 1.0, wall);
        if(mode == 0)
        {
            /* Crisp in front, a glow that dies away behind. */
            KEEP_LOOP for(int i = 0; i < 3; ++i)
            {
                float clock = 0.13 * t + 5.0 + float(i) / 3.0;
                float e = fract(clock);
                float which = 3.0 * floor(clock) + float(i);
                float off = far_ - (dark + (go == 1 ? 1.0 - e : e) * (full - dark) * 1.15);
                if(go == 1) off = -off;
                float band = exp(-pow(off / (off > 0.0 ? 0.55 * wide : wide), 2.0));
                float tail = off < 0.0 ? 0.30 * exp(off / (0.24 * reach)) : 0.0;
                float ease = smoothstep(0.0, 0.10, e) * smoothstep(1.0, 0.82, e);
                float v = max(band, tail) * ease * there;
                vfxAddLight(sum, v, vfxLoop01(0.381966 * mod(which, 21.0) + 0.55 * e - 0.25 * off / reach));
                white = max(white, 0.22 * band * band * ease * there);
            }
        }
        else
        {
            float round_ = atan(l.z, l.x) / kTurn + 0.05 * t + u_params[10];
            float wave = 0.5 + 0.5 * cos(kTurn * (far_ / (mix(0.78, 0.36, fine) * full) + (go == 1 ? 0.17 : -0.17) * t));
            float v = (0.12 + 0.58 * pow(wave, mix(4.0, 1.2, thick))) * there;
            vfxAddLight(sum, v, vfxLoop01(2.0 * round_ + 0.25 * far_ / full));
            white = 0.10 * pow(wave, 6.0) * there;
        }
    }
    else if(mode == 2)
    {
        KEEP_LOOP for(int i = 0; i < 2; ++i)
        {
            vec2 blast = prBlast(i, t);
            float e = blast.x;
            vec3 l = q - prBlastPlace(blast.y) * u_shape.xyz;
            float far_ = prFar(l, shape);
            float hue = 0.35 * blast.y;
            /* It gathers, then lets go. */
            float core = exp(-pow(length(l) / (0.16 * reach * mix(1.5, 0.7, smoothstep(0.0, 0.10, e)) + 0.05), 2.0));
            float charge = smoothstep(0.0, 0.10, e) * smoothstep(0.34, 0.12, e);
            float v = core * charge;
            if(e > 0.10)
            {
                float front = prFront(e);
                float rough = vfxNoise3(l / reach * mix(2.5, 6.0, fine) + vec3(blast.y, 0.0, -0.8 * e)) - 0.5;
                float off = far_ - front + 0.16 * reach * rough * smoothstep(0.0, 0.5 * reach, front);
                float fade = smoothstep(0.10, 0.17, e) * smoothstep(1.0, 0.35, e);
                float band = exp(-pow(off / (off > 0.0 ? 0.5 * wide : 1.1 * wide), 2.0));
                float smoke = off < 0.0 ? 0.45 * exp(off / (0.42 * reach)) * (0.35 + 1.1 * smoothstep(0.3, 0.7, rough + 0.5)) : 0.0;
                float inner = hole < 0.01 ? 1.0 : smoothstep(hole * front - 0.5 * wide, hole * front + 0.5 * wide, far_);
                v = max(v, max(1.15 * band, smoke) * fade * inner * mix(0.12, 1.0, wall));
                hue += 0.9 * e - 0.30 * off / reach + 0.3 * rough;
                white = max(white, 0.35 * band * band * fade * wall);
            }
            white = max(white, 0.6 * core * charge);
            vfxAddLight(sum, v, vfxLoop01(hue));
        }
    }
    else if(mode == 3)
    {
        int drops = int(clamp(u_params[6], 2.0, 24.0) + 0.5);
        KEEP_LOOP for(int i = 0; i < drops; ++i)
        {
            float n = float(i);
            float clock = t / mix(4.0, 6.5, prRand(n, 0.0, 30.0)) + 5.0 + prRand(n, 0.0, 31.0);
            float k = floor(clock);
            float e = clock - k;
            vec3 spot = vec3(prRand(n, k, 32.0), prRand(n, k, 33.0), prRand(n, k, 34.0));
            float face = floor(6.0 * prRand(n, k, 35.0));
            float side = mod(face, 2.0);
            if(face < 2.0) spot.y = side;
            else if(face < 4.0) spot.x = side;
            else spot.z = side;
            if(u_light_count > 0 && prRand(n, k, 36.0) < aim * 1.2) spot = vfxLightPlace(prRand(n, k, 37.0));
            float far_ = length(q - spot * u_shape.xyz);
            float front = 1.05 * reach * sqrt(size) * e;
            float off = front - far_;
            /* A few rings behind each other, like on water. */
            float train = exp(-pow((off - 1.6 * wide) / (2.0 * wide), 2.0)) * pow(0.5 + 0.5 * cos(off / wide * 2.6), 1.5);
            float splash = exp(-pow(far_ / (1.3 * wide + 0.03), 2.0)) * smoothstep(0.0, 0.05, e) * smoothstep(0.22, 0.05, e);
            float fade = smoothstep(0.0, 0.05, e) * pow(1.0 - e, 1.3);
            float v = max(1.9 * train * fade, 1.2 * splash) * wall;
            vfxAddLight(sum, v, vfxLoop01(0.381966 * n + 0.5 * e + 0.1 * k));
            white = max(white, 0.6 * max(splash, train * fade * fade) * wall);
        }
    }
    else
    {
        /* Each ring is a hoop as big as the room; where it crosses your walls you see it go by. */
        vec3 l = (p01 - mix(vec3(0.5), prWalk(t, 1.0), 0.25 * aim)) * 2.0;
        float out_ = max(abs(l.x), max(abs(l.y), abs(l.z)));
        vec3 way = l / max(length(l), 1e-3);
        float there = smoothstep(hole, hole + 0.35, out_) * mix(0.10, 1.0, wall);
        KEEP_LOOP for(int i = 0; i < 3; ++i)
        {
            float n = float(i);
            vec3 pole = vfxRotY(vfxRotX(vec3(0.0, 1.0, 0.0), 0.8 + 1.1 * n + (0.42 - 0.10 * n) * t), 2.1 * n + (0.17 + 0.07 * n) * t);
            vec3 flat_ = normalize(cross(pole, vec3(0.31, 0.24, 0.92)));
            float tilt = asin(clamp(dot(way, pole), -1.0, 1.0));
            float w = max(mix(0.05, 0.34, thick) * sqrt(size), 0.5 * min(u_light_gap, 0.12) / max(0.6 * reach, 0.1));
            float band = exp(-pow(tilt / w, 2.0));
            float glow = 0.22 * exp(-abs(tilt) / (2.6 * w));
            float round_ = atan(dot(way, cross(pole, flat_)), dot(way, flat_)) / kTurn;
            float run = fract(round_ * (i == 1 ? -1.0 : 1.0) - (0.16 + 0.05 * n) * t);
            float racer = exp(-5.0 * run) * smoothstep(1.0, 0.93, run) + smoothstep(0.93, 1.0, run);
            float grain = 0.75 + 0.5 * fine * (vfxNoise3(way * 7.0 + vec3(n * 9.0, 0.5 * t, 0.0)) - 0.5);
            float v = (band * (0.42 + 0.85 * racer) * grain + glow) * there;
            vfxAddLight(sum, v, vfxLoop01(0.62 * n + 0.5 * run + 0.05 * t));
            white = max(white, 0.7 * band * racer * racer * there);
        }
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float big = 1.15 * amp * sum.x;
    float own = 2.0 * dots.x;
    float glow = 5.0 * far.x;
    glow = 0.25 * glow / (0.8 + glow) * lit * mix(0.05, 1.0, wall);
    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 9.0, 0.12 * t));
    float wash = 0.09 * lit * wall * (0.3 + 1.2 * drift);
    float light = big + own + glow + wash;
    float tone = (big * vfxLightHue(sum) + own * dots.y + glow * far.y + wash * vfxLoop01(drift * 2.0 + 0.05 * t)) / max(light, 1e-4);
    tone = 0.5 + (tone - 0.5) * 1.25 + 0.20 * (drift - 0.5);
    out_color = vec4(1.0 - exp(-1.6 * light), clamp(tone, 0.0, 1.0), clamp(max(white * min(big, 1.0), dots.z * clamp(own, 0.0, 1.0)), 0.0, 0.75), 1.0);
}
