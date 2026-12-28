# Name
name: Color Wheel
class: ColorWheel
category: Volume
description: All your colours turn round the room - a wheel, bands, rings, slices, a corkscrew or a ball of colour with you inside
resolution: 48
speed: 40
global: speed brightness frequency size@hue_geometry_mode:1,2,4 fps color surface bands plane@hue_geometry_mode:0,1,2,3,4
rainbow: true
combo: direction | Direction: | Which way the colours move
option: Clockwise
option: Counter-clockwise
option: Back and forth | Turns one way, slows down and turns back.
option: Floor to ceiling
option: Ceiling to floor
option: Left to right
option: Right to left
option: Front to back
option: Back to front
option: Outwards | From the middle to the walls.
option: Inwards | From the walls to the middle.
option: Corner to corner | From the bottom front left to the top back right.
combo: hue_geometry_mode | Shape:
option: Wheel | The colours lie round you and turn.
option: Bands | Straight bands of colour that cross the room and turn.
option: Rings | Rings of colour run out from the middle.
option: Slices | A pie of plain colours that turns.
option: Corkscrew | The wheel winds up through the room like a spiral staircase.
option: Ball | Colours all round you, above and below too, that tumble slowly.
slider: hue_repeats 1 12 1 | Repeats: | How many times the colours go round
slider: aim 0 100 50 unit pct | Near your lights: | How much the middle moves to the middle of your lights (0 = the middle of the room)
slider: room_light 0 100 65 unit pct | Room light: | How bright it is outside the beam that goes round (100 = the same everywhere)
param: motion_clock
param: combo direction
param: raw hue_repeats
param: plane
param: combo hue_geometry_mode
param: freq_n
param: size_star
param: unit aim
param: unit room_light
colors: FF006E FB5607 FFC300 8338EC 3A86FF
finish: atlas

# Effect
const float kTurn = 6.2831853;

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int dir = int(clamp(u_params[1], 0.0, 11.0) + 0.5);
    float t = u_params[0] * mix(0.16, 0.34, clamp(u_params[5], 0.0, 1.0));
    if(dir == 1) t = -t;
    else if(dir == 2) t = 0.8 * sin(1.1 * t);
    float many = floor(clamp(u_params[2], 1.0, 12.0) + 0.5);
    int plane = int(u_params[3] + 0.5);
    int shape = int(clamp(u_params[4], 0.0, 5.0) + 0.5);
    float size = clamp(u_params[6], 0.35, 2.5);
    vec3 middle = vec3(0.5);
    if(u_light_count > 0) middle = mix(middle, 0.5 * (u_lights_low.xyz + u_lights_high.xyz), clamp(u_params[7], 0.0, 1.0));
    vec3 q = (p01 - middle) * u_shape.xyz;
    vec2 on = q.xz;
    float up = q.y;
    if(plane == 1) { on = q.xy; up = q.z; }
    else if(plane == 2) { on = q.zy; up = q.x; }

    float around = atan(on.y, on.x + 1e-6) / kTurn;
    float hue = around * many - t;
    float beam = around - 1.7 * t;
    if(dir > 2)
    {
        /* The colours travel one way. The shape bends them, the same on both sides, so that it never turns them. */
        float run = q.y;
        if(dir == 4) run = -q.y;
        else if(dir == 5) run = q.x;
        else if(dir == 6) run = -q.x;
        else if(dir == 7) run = q.z;
        else if(dir == 8) run = -q.z;
        else if(dir == 9) run = length(q);
        else if(dir == 10) run = -length(q);
        else if(dir == 11) run = dot(q, normalize(vec3(1.0)));
        float side = 2.0 * abs(around);
        float wide = shape == 1 || shape == 2 || shape == 4 ? size : 1.0;
        float bend = side * 0.5;
        if(shape == 1) bend = 0.12 * length(on);
        else if(shape == 2) bend = dir == 9 || dir == 10 ? 0.0 : 0.6 * length(on);
        else if(shape == 4) bend = around;
        else if(shape == 5) bend = 0.35 * sin(3.0 * q.x) * sin(3.0 * q.y + 1.0) * sin(3.0 * q.z + 2.0);
        float per = many * 0.8 / wide;
        hue = run * per + bend * (shape == 1 || shape == 2 ? per : many) - 1.2 * t;
        beam = run * 0.8 / wide - 1.6 * t;
        if(shape == 3)
        {
            float s = hue * 6.0;
            float soft = clamp(0.6 * u_light_gap * per * 6.0, 0.10, 0.40);
            hue = (floor(s) + smoothstep(1.0 - soft, 1.0, fract(s))) / 6.0;
        }
    }
    else if(shape == 1)
    {
        float a = 0.35 * t * kTurn;
        float along = dot(on, vec2(cos(a), sin(a)));
        hue = along * many * 1.2 / size - t;
        beam = along * 0.8 - 1.4 * t;
    }
    else if(shape == 2)
    {
        float out_ = length(on);
        hue = out_ * many * 1.3 / size - 1.2 * t;
        beam = out_ * 0.9 - 1.7 * t;
    }
    else if(shape == 3)
    {
        float slices = max(many, 1.0) * 6.0;
        float s = (around - 0.6 * t) * slices;
        float in_ = fract(s);
        /* A soft edge, as wide as a light is from the next, so that no light jumps when a slice goes by. */
        float soft = clamp(0.6 * u_light_gap * slices / (kTurn * max(length(on), 0.1)), 0.10, 0.40);
        hue = (floor(s) + smoothstep(1.0 - soft, 1.0, in_)) / 6.0;
    }
    else if(shape == 4)
    {
        hue = around * many + up * 1.6 / size - 1.3 * t;
        beam = around + up * 1.6 / size - 1.9 * t;
    }
    else if(shape == 5)
    {
        vec3 way = vfxRotX(vfxRotY(normalize(q + vec3(1e-4)), 0.8 * t * kTurn), 0.37 * t * kTurn);
        hue = (0.5 * way.x + 0.35 * way.y * way.z + 0.25 * way.y) * many - 0.7 * t;
        beam = 0.5 * way.z - 0.9 * t;
    }
    /* A broad beam goes round with the colours, so that it moves even in one colour. */
    float shine = 0.5 + 0.5 * cos(kTurn * beam);
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float light = mix(0.30, 1.0, wall) * mix(shine * shine, 1.0, clamp(u_params[8], 0.0, 1.0));
    /* The place on the wheel as a direction, so that the start and the end meet. */
    out_color = vec4(cos(hue * kTurn) * 0.5 + 0.5, sin(hue * kTurn) * 0.5 + 0.5, max(light, 0.004), 1.0);
}
