# Name
name: Spiral
class: Spiral
category: Volume
description: Light that winds round and round you - ribbons up the walls, a pinwheel, a tunnel that pulls you in, a tornado, a strand of DNA, and simple spinning blades, rings and rays
resolution: 48
speed: 40
particles: 8192
global: speed brightness frequency detail size fps color surface path@pattern_type:4 bands
pattern_label: Mode:
pattern_key: pattern_type
pattern: Smooth Spiral | Ribbons of light that wind up along your walls, with you inside.
pattern: Pinwheel | Big blades of light that turn round you. Coil bends them.
pattern: Hypnotic | A tunnel of spirals that turns and pulls you in.
pattern: Tornado / Twister | A twister that sways through the room and throws dust and sparks at the walls.
pattern: DNA Helix | Two strands that turn round each other, with coloured rungs between them.
pattern: Saw Blade | A big blade with bright teeth that turns round you.
pattern: Swirl Circles | Simple rings that run out from the middle. Coil twists them into swirls.
pattern: Simple Spin | Clean rays of colour that turn. Coil bends them.
combo: spiral_way 0 | Direction: | Which way it turns and runs
option: As made
option: The other way | Turns the other way round.
option: Back and forth | Turns one way, slows down and turns back.
option: Backwards | Winds down where it wound up, and pushes out where it pulled in.
combo: dna_helix_shape 0 @pattern_type:4 | Look:
option: Classic helix
option: Thick rope
option: Twisted ribbons
option: Ladder (strong rungs)
slider: num_arms 1 8 3 @pattern_type:0,1,2,3,5,6,7 | Arms: | How many arms wind round
slider: coil_amount 0 100 40 unit pct @pattern_type:0,1,2,3,5,6,7 | Coil: | How tightly they wind (0 = hardly at all)
slider: gap_size 0 100 40 unit pct @pattern_type:0,1,2,5,6,7 | Gap: | How dark it is between the arms
slider: dna_helix_radius_pct 15 100 60 unit pct @pattern_type:4 | Width: | How far the strands are apart (100 = along your walls)
slider: dna_helix_twists 50 800 150 unit @pattern_type:4 | Twists: | How often the strands turn round each other
slider: dna_helix_thickness_pct 6 100 35 unit pct @pattern_type:4 | Strand thickness: | How thick the strands and rungs are
slider: dna_helix_rung_pct 0 100 60 unit pct @pattern_type:4 | Rungs: | How bright the rungs between the strands are (0 = none)
slider: dust 0 100 45 unit pct @pattern_type:0,3,4 | Sparks: | How many sparks fly off
slider: aim 0 100 40 unit pct | Near your lights: | How much it goes to your lights (0 = stays in the middle of the room)
slider: room_light 0 100 50 unit pct | Room light: | How strongly it lights your walls and things
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: freq_n
param: path_axis
param: combo dna_helix_shape
param: raw num_arms
param: unit coil_amount
param: unit gap_size
param: unit dna_helix_radius_pct
param: unit dna_helix_twists
param: unit dna_helix_thickness_pct
param: unit dna_helix_rung_pct
param: unit dust
param: unit aim
param: unit room_light
param: combo spiral_way
colors: 4B1FA8 2E6BFF 2EC4FF F05AC8 F5A84A
finish: light

# Effect
const float kTurn = 6.2831853;

int spMode() { return int(clamp(u_params[1], 0.0, 7.0) + 0.5); }
int spWay() { return int(clamp(u_params[17], 0.0, 3.0) + 0.5); }
float spTime()
{
    float t = u_params[0] * mix(1.3, 2.6, clamp(u_params[4], 0.0, 1.0));
    return spWay() == 2 ? 5.0 * sin(t / 5.0) : (spWay() == 3 ? -t : t);
}
/* The other way: the whole look in a mirror. In and out are the same step. */
vec3 spMirror(vec3 p) { return spWay() == 1 ? vec3(1.0 - p.x, p.yz) : p; }
vec3 spLight(float r) { return spMirror(vfxLightPlace(r)); }
float spSize() { return clamp(u_params[2], 0.35, 2.5); }
float spArms() { return floor(clamp(u_params[7], 1.0, 8.0) + 0.5); }
float spRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }
vec3 spAlong(float along, vec2 side, int ax)
{
    return ax == 0 ? vec3(along, side) : (ax == 1 ? vec3(side.x, along, side.y) : vec3(side, along));
}

/* The middle of it all goes slowly from one light to the next. */
vec3 spWalk(float t, float pull)
{
    vec3 middle = vec3(0.5);
    if(u_light_count <= 0 || pull <= 0.0) return middle;
    float s = t * 0.10 + 5.0;
    float j = floor(s);
    vec3 now = spLight(vfxHash11(mod(j, 311.0) + 0.7));
    vec3 next = spLight(vfxHash11(mod(j + 1.0, 311.0) + 0.7));
    return mix(middle, mix(now, next, smoothstep(0.30, 1.0, s - j)), pull);
}

void spParticle(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int mode = spMode();
    if(mode == 1 || mode == 2 || mode > 4) return;
    const float kAll = 8192.0;
    const float kDust = 2048.0; /* the last ones are the sparks */
    float t = spTime();
    float n = float(i);
    float size = sqrt(spSize());
    float detail = clamp(u_params[3], 0.0, 1.0);
    float coil = clamp(u_params[8], 0.0, 1.0);
    float aim = clamp(u_params[15], 0.0, 1.0);
    bool spark = n >= kAll - kDust;
    if(spark && n - (kAll - kDust) > kDust * clamp(u_params[14], 0.0, 1.0)) return;
    float body = kAll - kDust;
    float r = spRand(n, 40.0);
    vec3 way = vec3(spRand(n, 41.0), spRand(n, 42.0), spRand(n, 43.0)) * 2.0 - 1.0;
    vec3 shape = u_shape.xyz;

    if(mode == 0)
    {
        float arms = spArms();
        float arm = mod(n, arms);
        float u = spark ? fract(r + 0.05 * t) : (floor(n / arms) + 0.5) / (body / arms);
        float turns = mix(0.15, 2.2, coil);
        vec3 at;
        float hue;
        if(!spark && u_light_count > 0 && spRand(n, 44.0) < 0.7 * aim)
        {
            /* Small coils that wind round your lights. */
            const float kCoils = 6.0;
            float which = floor(spRand(n, 45.0) * kCoils);
            float clock = t * mix(0.10, 0.16, spRand(which, 46.0)) + spRand(which, 47.0);
            float s = fract(clock);
            vec3 light = spLight(spRand(which + 11.0 * mod(floor(clock), 311.0), 48.0));
            float turn = kTurn * (2.0 * u + arm / arms) - 1.25 * t;
            at = light + vec3(cos(turn), 0.0, sin(turn)) * 0.13 * size / shape;
            at.y += (u - 0.5) * 0.65 / shape.y;
            at += way * 0.012 / shape;
            float alive = smoothstep(0.0, 0.2, s) * smoothstep(1.0, 0.8, s) * smoothstep(0.0, 0.15, u) * smoothstep(1.0, 0.85, u);
            a = vec4(clamp(at, 0.0, 1.0), 0.026 * size);
            b = vec4(0.55 * alive, vfxLoop01(0.17 * which + 0.5 * u + 0.05 * t), 0.15, 0.0);
            return;
        }
        float turn = kTurn * (arm / arms + turns * u) - kTurn * 0.48 * t / arms;
        vec2 round_you = vec2(cos(turn), sin(turn));
        vec2 square = round_you / max(abs(round_you.x), abs(round_you.y));
        at = vec3(0.5 + 0.475 * mix(round_you, square, 0.85), u).xzy;
        /* Waves of light run up the ribbons. */
        float wave = 0.5 + 0.5 * cos(kTurn * (1.6 * u - 0.42 * t + 0.31 * arm));
        float dim = mix(0.75, 0.02, clamp(u_params[9], 0.0, 1.0)); /* Gap: how dark between the waves */
        hue = arm / arms + 0.75 * u + 0.06 * t;
        if(spark)
        {
            float life = fract(r * 7.0 + 0.37 * t);
            at.xz = mix(at.xz, vec2(0.5), 0.45 * life * spRand(n, 49.0));
            at += (way * 0.10 * life + vec3(0.0, 0.10 * life, 0.0)) / shape;
            a = vec4(clamp(at, 0.0, 1.0), 0.016);
            b = vec4(1.6 * smoothstep(0.0, 0.1, life) * pow(1.0 - life, 1.5), vfxLoop01(hue + 0.2), 0.45 * (1.0 - life), 0.0);
            return;
        }
        float off = way.x * abs(way.x);
        at.y += off * 0.085 * size / shape.y;
        at += way * 0.008 / shape;
        a = vec4(clamp(at, 0.0, 1.0), mix(0.034, 0.026, detail) * size);
        float edge = smoothstep(0.0, 0.06, u) * smoothstep(1.0, 0.94, u);
        b = vec4(0.42 * edge * (dim + 1.1 * wave * wave), vfxLoop01(hue + 0.10 * off), 0.55 * wave * wave * (1.0 - abs(off)), 0.0);
        return;
    }
    if(mode == 3)
    {
        float arms = spArms();
        vec3 foot = spWalk(t, 0.55 * aim);
        float life = mix(1.6, 3.0, r);
        float clock = t / life + spRand(n, 50.0);
        float u = fract(clock);
        float key = n + 613.0 * mod(floor(clock), 97.0);
        float up = spark ? 0.05 + 0.75 * spRand(key, 51.0) : pow(u, 0.9);
        /* It bends like a rope: the top follows the foot later. */
        vec3 there = spWalk(t - 1.1 * up, 0.55 * aim);
        float then = 0.45 * t - 1.3 * up;
        vec2 sway = (vec2(vfxNoise3(vec3(then, 2.0, 7.0)), vfxNoise3(vec3(then, 11.0, 3.0))) - 0.5) * (0.30 + 0.30 * up);
        float mouth = mix(0.030, 0.42, up * up) * mix(0.8, 1.15, clamp(size - 0.5, 0.0, 1.0));
        float loose = spRand(key, 52.0);
        float turn = kTurn * (floor(spRand(key, 53.0) * arms) / arms + 0.16 * (loose - 0.5)) + mix(1.0, 13.0, coil) * (1.0 - 0.5 * up) * up - 1.6 * t;
        vec2 round_it = vec2(cos(turn), sin(turn));
        vec2 at_xz = there.xz + sway * (1.0 - 0.5 * up) + round_it * mouth * mix(0.80, 1.08, loose);
        vec3 at = vec3(at_xz, 0.02 + 0.98 * up).xzy;
        vec3 fly = vec3(round_it.y, 0.0, -round_it.x) * mouth * 1.6 * shape + vec3(0.0, shape.y / life, 0.0);
        if(spark)
        {
            /* Thrown out of the wind, round and out to the walls. */
            float out_to = turn - 2.2 * u;
            vec2 thrown = vec2(cos(out_to), sin(out_to));
            at.xz = there.xz + sway * (1.0 - 0.5 * up) + thrown * mix(mouth, 0.62, sqrt(u));
            at.y = clamp(0.02 + up + 0.18 * u, 0.0, 1.0);
            if(spRand(key, 56.0) > 0.40) return;
            a = vec4(clamp(at, 0.0, 1.0), 0.013);
            b = vec4(1.5 * smoothstep(0.0, 0.1, u) * (1.0 - u), clamp(0.70 + 0.3 * spRand(key, 54.0), 0.0, 1.0), 0.45 * (1.0 - u), 0.0);
            c = vec4(clamp(at - vec3(thrown.y, 0.0, -thrown.x) * 0.05, 0.0, 1.0), 1.0);
            return;
        }
        a = vec4(clamp(at, 0.0, 1.0), mix(0.024, 0.044, up) * size * mix(1.1, 0.9, detail));
        float fades = smoothstep(0.0, 0.05, u) * smoothstep(1.0, 0.85, u);
        b = vec4(mix(0.30, 0.70, up) * fades * mix(0.6, 1.3, spRand(key, 55.0)), clamp(0.92 - 0.95 * up + 0.35 * (loose - 0.5), 0.0, 1.0), 0.35 * (1.0 - up) * (1.0 - up), 0.0);
        c = vec4(clamp(at - fly * 0.045 / shape, 0.0, 1.0), 1.0);
        return;
    }

    /* DNA. */
    int look = int(clamp(u_params[6], 0.0, 3.0) + 0.5);
    int ax = int(clamp(u_params[5], 0.0, 2.0) + 0.5);
    float twists = clamp(u_params[11], 0.5, 8.0);
    float thick = clamp(u_params[12], 0.06, 1.0);
    float rungs = clamp(u_params[13], 0.0, 1.0);
    float wide = 0.48 * clamp(u_params[10], 0.15, 1.0);
    float half_body = body * 0.62;
    vec3 heart = spWalk(t, 0.45 * aim);
    vec2 mid = ax == 0 ? heart.yz : (ax == 1 ? heart.xz : heart.xy);
    float spin = 0.85 * t;
    float fat = 0.014 + 0.040 * thick;
    if(n < half_body || spark)
    {
        float strand = mod(n, 2.0);
        float u = spark ? fract(r + 0.02 * t) : floor(n * 0.5) / (half_body * 0.5);
        float turn = kTurn * twists * u + spin + 3.14159265 * strand;
        if(look == 2) turn += 0.75 * way.x;
        float out_to = wide * (1.0 + (look == 1 ? 0.16 : 0.03) * way.y);
        vec3 at = spAlong(u, mid + vec2(cos(turn), sin(turn)) * out_to, ax);
        at += way * (look == 1 ? 0.035 : 0.010) * thick / shape;
        float hue = strand * 0.52 + 0.30 * u + 0.05 * t;
        if(spark)
        {
            float life = fract(r * 9.0 + 0.30 * t);
            at += (way * 0.22 * life) / shape;
            a = vec4(clamp(at, 0.0, 1.0), 0.015);
            b = vec4(1.3 * smoothstep(0.0, 0.15, life) * (1.0 - life), vfxLoop01(hue + 0.15), 0.5 * (1.0 - life), 0.0);
            return;
        }
        /* Beads of light run along the strands, one way on each. */
        float wave = 0.5 + 0.5 * cos(kTurn * (floor(mix(1.0, 5.0, detail) + 0.5) * u + (strand < 0.5 ? -0.30 : 0.30) * t));
        a = vec4(clamp(at, 0.0, 1.0), fat * size * (look == 1 ? 1.35 : 1.0));
        b = vec4((look == 1 ? 0.30 : 0.42) * (0.45 + 0.75 * wave * wave), vfxLoop01(hue), 0.55 * wave * wave * wave, 0.0);
        return;
    }
    if(rungs <= 0.0) return;
    float count = clamp(floor(twists * 7.0 + 0.5), 7.0, 36.0);
    float m = n - half_body;
    float rung = mod(m, count);
    float u = (rung + 0.5) / count;
    float across = (floor(m / count) + 0.5) / ((body - half_body) / count) * 2.0 - 1.0;
    float turn = kTurn * twists * u + spin;
    vec3 at = spAlong(u, mid + vec2(cos(turn), sin(turn)) * wide * across, ax) + way * 0.006 / shape;
    /* Four kinds of base, always in pairs. */
    float pair = floor(4.0 * spRand(rung, 60.0));
    float base = across > 0.0 ? pair : mod(pair + 2.0, 4.0);
    a = vec4(clamp(at, 0.0, 1.0), fat * 0.80 * size);
    b = vec4((look == 3 ? 1.7 : 0.95) * rungs * smoothstep(0.02, 0.10, abs(across)) * sqrt(30.0 / max(count, 6.0)) * 0.7, 0.06 + 0.29 * base, 0.10, 0.0);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    spParticle(i, a, b, c, d);
    a.xyz = spMirror(a.xyz);
    c.xyz = spMirror(c.xyz);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = spMode();
    float t = spTime();
    float size = spSize();
    float detail = clamp(u_params[3], 0.0, 1.0);
    float arms = spArms();
    float coil = clamp(u_params[8], 0.0, 1.0);
    float gap = clamp(u_params[9], 0.0, 1.0);
    float aim = clamp(u_params[15], 0.0, 1.0);
    float lit = clamp(u_params[16], 0.0, 1.0);
    vec3 p = spMirror(p01);
    vec3 q = (p - 0.5) * u_shape.xyz;
    vec3 off = abs(p01 - 0.5);
    vec3 to_wall = (0.5 - off) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));

    float v = 0.0;
    float hot = 0.0;
    float place = 0.5;
    if(mode == 1)
    {
        vec3 heart = (spWalk(t, 0.75 * aim) - 0.5) * u_shape.xyz;
        vec2 flat_ = q.xz - heart.xz;
        float out_ = length(flat_);
        float bend = coil * (4.2 * (p.y - 0.5) + 2.2 * out_ / sqrt(size));
        float round_ = atan(flat_.y, flat_.x) / kTurn * arms + bend / kTurn * min(arms, 3.0) + 0.17 * t;
        float blade = floor(round_);
        float s = round_ - blade; /* 1 = the edge that leads */
        float tail = mix(2.0, 7.0, gap) / sqrt(size);
        float body = exp(-tail * (1.0 - s)) * smoothstep(1.0, 0.93, s);
        float line = exp(-pow((s - 0.90) / 0.05, 2.0));
        /* Streaks in the blades, as if they cut through smoke. */
        float streak = vfxNoise3(vec3(out_ * mix(5.0, 14.0, detail), q.y * mix(3.0, 9.0, detail) + 0.8 * bend, 3.0 * blade + 1.5 * s));
        v = (body * (0.45 + 0.9 * streak) + 0.55 * line) * smoothstep(0.0, 0.14, out_) * mix(0.14, 1.0, wall);
        hot = line * (0.4 + 0.6 * streak);
        place = mod(blade, arms) / arms + 0.35 * (1.0 - s) + 0.35 * out_ + 0.25 * p.y + 0.05 * t;
    }
    else if(mode == 2)
    {
        /* Spirals round the point ahead. They come out of it and run past you along the walls. */
        vec3 ahead = vec3(0.5, 0.5, 0.0);
        if(u_light_count > 0) ahead.xy = mix(ahead.xy, spWalk(t, 1.0).xy, 0.6 * aim);
        float reach = 0.5 * length(u_shape.xy);
        vec3 from = (p - ahead) * u_shape.xyz / max(reach, 0.1);
        float away = length(from.xy) + 0.65 * from.z + 0.05;
        float deep = log2(away);
        float turn = atan(from.y, from.x) / kTurn;
        float wind = mix(0.2, 3.0, coil) / sqrt(size);
        float one = turn * arms + deep * wind * 1.6 - 0.20 * t;
        float two = -turn * max(arms - 1.0, 1.0) + deep * wind * 2.4 - 0.13 * t;
        one += mix(0.05, 0.30, detail) * (vfxNoise3(vec3(from.xy * 2.5, deep * 2.0 - 0.5 * t)) - 0.5);
        float sharp = mix(1.0, 9.0, gap);
        float w1 = pow(0.5 + 0.5 * cos(kTurn * one), sharp);
        float w2 = pow(0.5 + 0.5 * cos(kTurn * two), sharp + 0.5);
        v = 0.95 * w1 + 0.16 * w2 + 0.40 * w1 * w2;
        hot = pow(w1 * w2, 2.0);
        v *= smoothstep(0.05, 0.16, away) * mix(0.10, 1.0, wall);
        place = 0.30 * deep + 0.40 * w2 + 0.45 * (0.5 + 0.5 * sin(kTurn * (one * 0.5))) + 0.06 * t;
    }
    else if(mode > 4)
    {
        vec3 heart = (spWalk(t, 0.60 * aim) - 0.5) * u_shape.xyz;
        vec2 flat_ = q.xz - heart.xz;
        float out_ = length(flat_);
        float turn = atan(flat_.y, flat_.x) / kTurn;
        float there = mix(0.14, 1.0, wall) * smoothstep(0.0, 0.12, out_);
        if(mode == 5)
        {
            float round_ = turn * arms + coil * (0.9 * out_ / sqrt(size) + 0.6 * (p.y - 0.5)) + 0.18 * t;
            float blade = floor(round_);
            float s = round_ - blade;
            /* Teeth all the way up the edge that cuts. */
            float teeth = mix(4.0, 11.0, detail) / sqrt(size);
            float tooth = abs(fract((out_ + 0.8 * p.y * u_shape.y) * teeth * 0.5) * 2.0 - 1.0);
            float edge = mix(0.90, 0.34, gap) - 0.16 * tooth;
            float soft = 0.05;
            float steel = smoothstep(edge + soft, edge - soft, s) * smoothstep(0.0, 0.08, s);
            float cut = exp(-pow((s - edge) / 0.055, 2.0));
            v = (steel * (0.22 + 0.42 * s / max(edge, 0.1)) + 0.75 * cut) * there;
            hot = 0.8 * cut * (1.0 - tooth);
            place = mod(blade, arms) / arms + 0.30 * s + 0.35 * out_ + 0.05 * t - 0.12;
        }
        else if(mode == 6)
        {
            float rings = mix(1.4, 4.0, detail) / sqrt(size);
            float wind = floor(coil * arms + 0.5);
            float run = out_ / (0.5 * length(u_shape.xz)) * rings - 0.24 * t + turn * wind
                      + 0.30 * coil * sin(kTurn * turn * arms + 0.5 * t + 2.0 * p.y);
            float ring = pow(0.5 + 0.5 * cos(kTurn * run), mix(0.8, 6.0, gap));
            v = 0.95 * ring * mix(0.14, 1.0, wall);
            hot = 0.5 * pow(ring, 4.0);
            place = 0.381966 * run + 0.45 * p.y + 0.05 * t + 0.10;
        }
        else
        {
            float round_ = turn * arms + coil * (0.8 * out_ + 0.5 * (p.y - 0.5)) + 0.17 * t;
            float ray = floor(round_);
            float x = abs(round_ - ray - 0.5) / clamp(mix(0.46, 0.13, gap) * sqrt(size), 0.08, 0.48);
            v = 0.90 * exp(-pow(x, mix(1.6, 5.0, detail))) * there;
            hot = 0.4 * exp(-6.0 * x * x);
            place = 0.02 + 0.62 * mod(ray, arms) / arms + 0.06 * t;
        }
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float edge = wall * smoothstep(0.38, 0.48, max(off.x, max(off.y, off.z)));
    if((mode == 3 || mode == 4) && edge > 0.01)
    {
        /* What turns in the middle of the room shows on the lights behind it. */
        vec3 heart = vec3(0.5, mix(p01.y, 0.5, 0.35), 0.5);
        KEEP_LOOP for(int i = 1; i < 8; ++i)
        {
            float in_by = float(i) / 8.0;
            vec3 seen = particlesAt(mix(p01, heart, in_by));
            seen.x *= edge * (0.85 - 0.55 * in_by) * (0.25 + 0.75 * lit);
            seen.z *= 0.5;
            if(seen.x > dots.x) dots = seen;
        }
    }
    float own = 1.9 * dots.x;
    float glow = 4.0 * far.x;
    glow = 0.40 * glow / (0.9 + glow) * lit * mix(0.04, 1.0, wall);
    float wash = (mode == 1 || mode == 2 ? 0.16 : mode > 4 ? 0.12 : 0.05) * lit * wall * (0.4 + 1.1 * vfxNoise3(q * 1.7 + vec3(0.0, 0.2 * t, 5.0)));
    float light = v + own + glow + wash;
    float tone = ((v + wash) * vfxLoop01(place) + own * dots.y + glow * far.y) / max(light, 1e-4);
    /* Lights that mix end up in the middle of the colours; this keeps both ends in play. */
    float lean = vfxNoise3(q * 1.6 + vec3(0.0, 9.0, t * 0.12));
    tone = 0.48 + (tone - 0.5) * 1.55 + 0.70 * (lean - 0.50) * (mode == 1 || mode == 2 || mode > 4 ? 0.5 : 1.0) - (mode == 0 ? 0.14 : mode == 1 ? 0.20 : mode == 5 ? 0.12 : mode == 6 ? -0.10 : 0.0);
    float white = max(0.6 * hot * clamp(v, 0.0, 1.0), dots.z * clamp(own, 0.0, 1.0));
    out_color = vec4(1.0 - exp(-1.7 * light), clamp(tone, 0.0, 1.0), clamp(0.8 * white, 0.0, 0.8), 1.0);
}
