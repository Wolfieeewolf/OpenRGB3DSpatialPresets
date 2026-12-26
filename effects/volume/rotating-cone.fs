# Name
name: Rotating Cone Spotlights
class: RotatingConeSpotlights
category: Volume
description: A stage light show in your room - moving heads that dance together, lasers, a curtain of beams and a mirror ball
resolution: 48
instances: 8
speed: 40
global: speed brightness frequency size fps color surface bands count@show_mode:0,1,2
pattern_label: Show:
pattern_key: show_mode
pattern: Moving heads | Spotlights that sweep, cross and circle together, and change their dance every few seconds.
pattern: Lasers | Thin beams that open like a fan and close into a tunnel.
pattern: Light curtain | Beams that stand along your walls, with waves of light running round them.
pattern: Mirror ball | Hundreds of spots of light that drift over your walls.
combo: cone_spot_surface 0 @show_mode:0 | Lamps hang:
option: Ceiling
option: Floor
option: Ceiling and floor
option: In a row in front
slider: cone_spot_scale 5 500 100 | Beam width: | How wide the beams and spots are
slider: aim 0 100 50 unit pct @show_mode:0,1,2 | Near your lights: | How many beams go for your lights (0 = none on purpose)
slider: cone_spot_wander 15 200 100 @show_mode:0,1,2 | Swing: | How far the beams swing
slider: haze 0 100 45 unit pct | Haze: | How much of the beams you see in the air (0 = only where they hit)
slider: room_light 0 100 55 unit pct | Room light: | How strongly the show lights the rest of your walls and things
param: motion_clock
param: gcount 3 16
param: size_star
param: freq_n
param: pattern
param: combo cone_spot_surface
param: unit cone_spot_scale
param: unit aim
param: unit cone_spot_wander
param: unit haze
param: unit room_light
colors: 2E1AFF 00B7FF FF2BD6 FF7A1A FFE08A
finish: light

# Effect
/* particleMain works out each lamp once a frame. Places are q = (p01 - 0.5) * u_shape.xyz.
   a = lamp, how wide it starts   b = the way it shines, how much wider per length   c = power, colour */
const float kTurn = 6.2831853;

int scShow() { return int(clamp(u_params[4], 0.0, 3.0) + 0.5); }
float scTime() { return u_params[0] * mix(1.3, 2.6, clamp(u_params[3], 0.0, 1.0)); }
int scCount() { return int(clamp(u_params[1], 3.0, 16.0) + 0.5) * (scShow() == 0 ? 1 : 2); }
float scWide() { return clamp(u_params[6], 0.05, 5.0); }
float scRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }

/* A light of the user's, and then the next one, without a jump. */
vec3 scLight(float lamp, float t)
{
    float s = t * 0.30 + 0.37 * lamp;
    float j = floor(s);
    vec3 now = vfxLightPlace(scRand(j + 31.0 * lamp, 5.0));
    vec3 next = vfxLightPlace(scRand(j + 1.0 + 31.0 * lamp, 5.0));
    return mix(now, next, smoothstep(0.35, 1.0, s - j));
}

/* What the heads do in one part of the show: a place in the room (0..1) that lamp i shines at. */
vec3 scFigure(int figure, float turn01, float t, float swing)
{
    float turn = turn01 * kTurn;
    vec2 out_ = vec2(cos(turn), sin(turn));
    if(figure == 0) /* the fan opens and closes */
        return vec3(0.5 + out_ * (0.15 + 0.45 * swing * (0.5 - 0.5 * cos(t * 1.3))), 0.0).xzy;
    if(figure == 1) /* a wave runs round */
        return vec3(0.5 + out_.x * 0.5, 0.5 - 0.55 * swing * sin(t * 1.6 - turn), 0.5 + out_.y * 0.5);
    if(figure == 2) /* all on one spot that wanders */
        return vec3(0.5 + 0.5 * sin(t * 0.7), 0.45 + 0.35 * sin(t * 0.9 + 1.0), 0.5 + 0.5 * cos(t * 0.53)) + 0.06 * vec3(out_.x, 0.0, out_.y);
    if(figure == 3) /* every lamp draws circles */
        return vec3(0.5 - out_.x * 0.25 + 0.38 * swing * cos(t * 1.4 + turn), 0.15, 0.5 - out_.y * 0.25 + 0.38 * swing * sin(t * 1.4 + turn));
    /* the beams cross in the middle and turn */
    float spin = turn + 3.14159265 + 0.9 * swing * sin(t * 0.8);
    return vec3(0.5 + 0.5 * cos(spin), 0.35, 0.5 + 0.5 * sin(spin));
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int show = scShow();
    int count = scCount();
    if(show == 3 || i >= count) return;
    float t = scTime();
    float n = float(i);
    float all = float(count);
    float turn01 = (n + 0.5) / all;
    float turn = turn01 * kTurn;
    float swing = clamp(u_params[8], 0.15, 2.0);
    float wide = scWide() * sqrt(clamp(u_params[2], 0.35, 2.5));
    vec2 ring = vec2(cos(turn), sin(turn));
    float shade = n / max(all - 1.0, 1.0) + 0.06 * t;

    if(show == 0)
    {
        int hang = int(clamp(u_params[5], 0.0, 3.0) + 0.5);
        bool below = hang == 1 || (hang == 2 && (i & 1) == 1);
        vec3 lamp = hang == 3 ? vec3(0.06 + 0.88 * turn01, 0.95, 0.05) : vec3(0.5 + ring.x * 0.33, below ? 0.03 : 0.97, 0.5 + ring.y * 0.33);
        /* One figure melts into the next. */
        float part = t / 9.0;
        float melt = smoothstep(0.78, 1.0, fract(part));
        int now = int(mod(floor(part), 5.0));
        vec3 at = mix(scFigure(now, turn01, t, swing), scFigure((now + 1) % 5, turn01, t, swing), melt);
        if(below) at.y = 1.0 - at.y;
        if(hang == 3) at = vec3(at.x, at.y, 0.35 + 0.65 * at.z);
        if(u_light_count > 0)
        {
            float pull = clamp(u_params[7], 0.0, 1.0);
            pull *= mix(smoothstep(0.0, 0.6, sin(t * 0.35 + 2.4 * n) + 2.0 * pull - 1.0), 1.0, pull * pull);
            at = mix(at, scLight(n, t), 0.95 * pull);
        }
        vec3 from = (lamp - 0.5) * u_shape.xyz;
        vec3 way = (at - 0.5) * u_shape.xyz - from;
        a = vec4(from, 0.030 * wide);
        b = vec4(way / max(length(way), 0.05), 0.170 * wide);
        c = vec4(1.0, shade, 0.0, 0.0);
        return;
    }
    if(show == 1)
    {
        /* Two lasers: one low in front, one high at the back. */
        bool back = (i & 1) == 1;
        float side = floor(n * 0.5);
        float half_ = max(ceil(all * 0.5) - 1.0, 1.0);
        float k = side / half_ * 2.0 - 1.0;
        vec3 from = (vec3(0.5, back ? 0.95 : 0.10, back ? 0.97 : 0.03) - 0.5) * u_shape.xyz;
        vec3 ahead = normalize(vec3(0.25 * sin(t * 0.5), back ? -0.45 : 0.35, back ? -1.0 : 1.0));
        vec3 right = normalize(cross(vec3(0.0, 1.0, 0.0), ahead));
        vec3 up = cross(ahead, right);
        float roll = 0.55 * swing * sin(t * 0.45 + (back ? 1.5 : 0.0));
        float open = 0.95 * swing * (0.55 + 0.45 * sin(t * 0.8));
        vec2 fan = k * open * vec2(cos(roll), sin(roll));
        float round_ = side / (half_ + 1.0) * kTurn + t * 0.6 * (back ? -1.0 : 1.0);
        vec2 tunnel = (0.50 + 0.22 * swing * sin(t * 0.6)) * vec2(cos(round_), sin(round_));
        vec2 off = mix(fan, tunnel, smoothstep(-0.25, 0.25, sin(t * 0.22)));
        vec3 way = normalize(ahead + right * off.x + up * off.y);
        if(u_light_count > 0 && scRand(n, 61.0) < clamp(u_params[7], 0.0, 1.0)) way = normalize((scLight(n, t) - 0.5) * u_shape.xyz - from + 1e-3);
        a = vec4(from, 0.018 * wide);
        b = vec4(way, 0.028 * wide);
        c = vec4(1.0, (back ? 0.55 : 0.0) + 0.45 * side / (half_ + 1.0) + 0.06 * t, 1.0, 0.0);
        return;
    }
    /* Beams that stand along the walls. */
    ring = ring / max(abs(ring.x), abs(ring.y));
    vec3 from = vec3(ring.x * 0.46, -0.5, ring.y * 0.46) * u_shape.xyz;
    if(u_light_count > 0 && scRand(n, 62.0) < clamp(u_params[7], 0.0, 1.0)) from.xz = (scLight(n, 0.6 * t).xz - 0.5) * u_shape.xz;
    vec3 lean = vec3(-ring.y, 0.0, ring.x) * 0.32 * swing * sin(t * 0.7 + 2.0 * turn);
    a = vec4(from, 0.055 * wide);
    b = vec4(normalize(vec3(0.0, 1.0, 0.0) + lean), 0.030 * wide);
    float wave = 0.5 + 0.5 * cos(2.0 * turn - t * 1.5);
    c = vec4(0.16 + 0.84 * wave * wave, turn01 * 2.0 + 0.08 * t, 0.0, 0.0);
}

/* Spots of a mirror ball: x = light, y = colour, z = how white hot. The spots sit in rows round the ball. */
vec3 scBall(vec3 way, float t, float wide)
{
    float rows = 10.0;
    float high = acos(clamp(way.y, -1.0, 1.0)) / 3.14159265 * rows;
    float row = min(floor(high), rows - 1.0);
    float ring = sin((row + 0.5) / rows * 3.14159265);
    float cells = max(floor(2.0 * rows * ring + 0.5), 3.0);
    float spin = t * 0.050 * (0.85 + 0.30 * scRand(row, 51.0));
    float round_ = fract(atan(way.z, way.x) / kTurn + spin) * cells;
    float cell = floor(round_);
    vec2 off = vec2((round_ - cell - 0.5) * kTurn / cells * ring, (high - row - 0.5) * 3.14159265 / rows);
    float key = cell + 40.0 * row;
    off += 0.10 * (vec2(scRand(key, 52.0), scRand(key, 53.0)) - 0.5);
    float size = 0.088 * sqrt(wide) * mix(0.75, 1.15, scRand(key, 54.0));
    float d = length(off) / size;
    float spot = exp(-d * d * d) * mix(0.45, 1.0, scRand(key, 55.0));
    /* Each lamp that shines at the ball colours its own part of the room, some spots keep the colour of another. */
    float tone = 0.5 + 0.5 * sin(1.5 * atan(way.z, way.x) + 0.10 * t) + 0.8 * (scRand(key, 56.0) - 0.5);
    return vec3(spot, clamp(tone, 0.0, 1.0), exp(-5.0 * d * d) * scRand(key, 57.0));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int show = scShow();
    float t = scTime();
    float haze = clamp(u_params[9], 0.0, 1.0);
    float lit = clamp(u_params[10], 0.0, 1.0);
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 to_wall = (0.5 - abs(p01 - 0.5)) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    /* Smoke that drifts through the beams. */
    float smoke = 0.45 + 1.1 * vfxNoise3(q * 5.0 + vec3(t * 0.12, -t * 0.20, t * 0.07));
    float air = haze * smoke * (show == 1 ? 1.0 : 0.55);

    float light = 0.0;
    float tones = 0.0;
    float weight = 1e-5;
    float hot = 0.0;
    if(show == 3)
    {
        vec3 from = vec3(0.0, 0.30 * u_shape.y, 0.0);
        vec3 way = q - from;
        float far = length(way);
        vec3 spot = scBall(way / max(far, 1e-3), t, scWide() * clamp(u_params[2], 0.35, 2.5));
        light = spot.x * mix(0.16 * air, 1.7, wall) * smoothstep(0.02, 0.12, far);
        /* The ball itself. */
        float ball = exp(-pow(far / 0.07, 4.0));
        light += ball * haze;
        hot = max(0.8 * spot.z * wall, ball * haze);
        weight += light * light;
        tones = light * light * spot.y;
    }
    else
    {
        int count = scCount();
        float gap = 0.40 * min(u_light_gap, 0.12);
        KEEP_LOOP for(int i = 0; i < count; ++i)
        {
            vec4 lamp = particle(i, 0);
            vec4 way = particle(i, 1);
            vec4 look = particle(i, 2);
            vec3 to = q - lamp.xyz;
            float run = dot(to, way.xyz);
            float cone = max(lamp.w + way.w * max(run, 0.0), gap);
            float x = length(to - way.xyz * run) / cone;
            if(run < -0.05 || x > 3.5) continue;
            float core = exp(-3.0 * x * x);
            /* A round spot with a clean edge, and a little spill round it. */
            float beam = (look.z > 0.5 ? exp(-1.2 * x * x) : 0.80 * smoothstep(1.25, 0.75, x) + 0.35 * exp(-1.1 * x * x)) * smoothstep(-0.02, 0.05, run);
            beam *= look.x * mix(air * (0.65 + 0.35 * core), show == 1 ? 2.0 : 1.5, wall);
            light += beam;
            tones += beam * beam * vfxLoop01(look.y + 0.10 * run);
            weight += beam * beam;
            hot = max(hot, core * core * beam);
            if(show != 1) hot = max(hot, 0.7 * exp(-pow(length(to) / 0.05, 2.0)) * look.x);
        }
    }
    float tone = tones / weight;
    /* The show throws its colours on everything that is not in a beam. */
    float wash = 0.5 + 0.5 * sin(1.7 * q.x + 1.3 * q.z + 0.8 * q.y + 0.25 * t);
    float rest = 0.17 * lit * wall * (0.55 + 0.9 * vfxNoise3(q * 1.8 + t * 0.25));
    float mine = clamp(light * 4.0, 0.0, 1.0);
    tone = mix(wash, tone, mine);
    light += rest * (1.0 - clamp(light, 0.0, 1.0));
    out_color = vec4(1.0 - exp(-1.8 * light), clamp(tone, 0.0, 1.0), clamp(0.55 * hot, 0.0, 0.75), 1.0);
}
