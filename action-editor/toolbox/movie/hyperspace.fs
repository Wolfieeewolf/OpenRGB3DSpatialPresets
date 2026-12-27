# Stars stretch into lines and you fly through a tunnel of light

/* Everything comes out of a point in the middle of the front wall. A place is known by its direction from there and
   how far off it is; along a direction, stars come out towards you. */
vec3 hyperFrom(vec3 p01)
{
    vec3 ahead = vec3(0.5 * (clip_low.xy + clip_high.xy), clip_low.z);
    return (p01 - ahead) * u_shape.xyz * 1.6 + vec3(0.0, 0.0, 0.08);
}

/* Slow, then the jump, then fast; at the end you drop out of it again. x = how far, y = 0 stars .. 1 hyperspace,
   z = the burst of light at the jump. */
vec3 hyperFlight()
{
    /* Only the flight: it can go round without a jump. */
    float t = set_before + set_after > 0.0 ? clip_seconds : u_time;
    float whole = max(clip_length, 0.1);
    float from = set_before * 0.6 * whole;
    float to = whole * (1.0 - 0.4 * set_after);
    float ramp = min(1.4, 0.3 * whole);
    float up = set_before > 0.0 ? smoothstep(from, from + ramp, t) : 1.0;
    float down = set_after > 0.0 ? smoothstep(to, to + 0.8 * ramp, t) : 0.0;
    float fast = up * (1.0 - down);
    float run = set_before > 0.0 ? max(t - from - 0.5 * ramp, 0.0) + 0.12 * exp(-pow((t - from - 0.5 * ramp) / (0.4 * ramp), 2.0)) : u_time;
    run = set_after > 0.0 ? min(run, to - (set_before > 0.0 ? from + 0.5 * ramp : 0.0) + 0.4 * ramp) : run;
    float since = t - from - 0.6 * ramp;
    float burst = set_before > 0.0 ? smoothstep(0.0, 0.25, since) * exp(-2.2 * max(since - 0.25, 0.0)) : 0.0;
    float out_burst = set_after > 0.0 ? 0.6 * smoothstep(to - 0.05, to + 0.25, t) * exp(-2.2 * max(t - to - 0.25, 0.0)) : 0.0;
    return vec3(0.16 * u_time + run * mix(0.6, 1.5, set_pace), fast, burst + out_burst);
}

/* One set of stars. x = light, y = place on the colours, z = how white hot. */
vec3 hyperStars(vec3 way, float deep, vec3 flight, float cells, float many, float wide, float salt)
{
    /* A cube round the point ahead, each side cut into cells: one lane for each. */
    vec3 size = abs(way);
    vec2 uv = way.xy / size.z;
    float side = 1.0;
    if(size.x > size.z && size.x >= size.y) { uv = way.zy / size.x; side = way.x > 0.0 ? 2.0 : 3.0; }
    else if(size.y > size.z) { uv = way.xz / size.y; side = way.y > 0.0 ? 4.0 : 5.0; }
    vec2 at = (uv * 0.5 + 0.5) * cells;
    vec2 cell = min(floor(at), vec2(cells - 1.0));
    float who = vfxHash21(cell + side * 37.0 + salt);
    float along = 1.5 * deep - flight.x * mix(0.75, 1.3, who) + 7.0 * who;
    float trip = floor(along);
    float key = who * 91.0 + mod(trip, 509.0) * 3.7 + salt;
    if(vfxHash11(key) > many) return vec3(0.0);
    vec2 star = mix(vec2(0.32), vec2(0.68), vec2(vfxHash11(key + 1.3), vfxHash11(key + 2.9)));
    vec2 in_cell = at - cell;
    vec2 edge = smoothstep(vec2(0.0), vec2(0.18), min(in_cell, 1.0 - in_cell));
    float off = length(in_cell - star) / wide;
    float behind = 0.93 - (along - trip);
    float tail = mix(0.10, 0.75, flight.y);
    float shape = behind < 0.0 ? smoothstep(-0.07, 0.0, behind) : exp(-1.6 * behind / tail) * smoothstep(0.93, 0.70, behind);
    float light = shape * exp(-off * off) * edge.x * edge.y * mix(0.55, 1.0, vfxHash11(key + 4.1));
    return vec3(light, vfxHash11(key + 5.7), exp(-5.0 * max(behind, 0.0) / tail - 2.0 * off * off));
}

/* Stars that run right through a light. a = their direction, light   b = how far along, place on the colours */
const int kAimed = 28;
void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(i >= kAimed || n >= float(kAimed) * set_aim) return;
    const float kTrip = 7.6;
    float clock = hyperFlight().x * mix(0.85, 1.25, clipRand(n, 3.0)) / kTrip + clipRand(n, 4.0);
    float trip = mod(floor(clock), 509.0);
    vec3 to = hyperFrom(clipLight(clipRand(n, trip + 7.0)));
    a = vec4(normalize(to), mix(0.7, 1.0, clipRand(n, trip + 9.0)));
    b = vec4(-5.4 + fract(clock) * kTrip, clipRand(n, trip + 11.0), 0.0, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 flight = hyperFlight();
    vec3 from = hyperFrom(p01);
    float away = length(from);
    vec3 way = from / max(away, 1e-4);
    float deep = log2(away + 0.10);
    float gap = 0.11 * u_light_gap * 6.0 / (2.0 * max(away, 0.1));
    vec3 near = hyperStars(way, deep, flight, 6.0, 0.80, clamp(gap, 0.16, 0.32), 0.0);
    vec3 fine = hyperStars(way, deep, flight, 11.0, 0.55, clamp(2.0 * gap, 0.16, 0.32), 53.0);
    vec3 sum = vec3(0.0);
    vfxAddLight(sum, near.x, near.y);
    vfxAddLight(sum, 0.65 * fine.x, fine.y);
    float hot = max(near.x * near.z, 0.5 * fine.x * fine.z);
    float here = 1.5 * deep;
    float thin = clamp(0.40 * u_light_gap / max(away, 0.1), 0.04, 0.11);
    float tail = mix(0.25, 1.4, flight.y);
    KEEP_LOOP for(int i = 0; i < kAimed; ++i)
    {
        vec4 star = particle(i, 0);
        if(star.w <= 0.0) continue;
        vec4 at = particle(i, 1);
        float side = length(way - star.xyz) / thin;
        float behind = at.x - here;
        if(side > 2.5 || behind < -0.1 || behind > 4.0 * tail) continue;
        float v = star.w * exp(-side * side) * (behind < 0.0 ? smoothstep(-0.1, 0.0, behind) : exp(-1.6 * behind / tail));
        vfxAddLight(sum, v, at.y);
        hot = max(hot, 0.7 * v * exp(-6.0 * max(behind, 0.0) / tail));
    }
    /* The tunnel: torn bands of light that rush out along the walls and turn. */
    float run = 1.65 * deep - 1.2 * flight.x;
    vec3 turned = vfxRotZ(way, 1.3 * deep + 0.7 * u_time);
    float cloud = smoothstep(0.28, 0.72, vfxFbm3(turned * 3.0 + vec3(0.0, 0.0, run), 3.0));
    float bands = smoothstep(0.30, 0.72, vfxNoise3(turned * 6.5 + vec3(7.3, 1.9, 0.6 * run)));
    float tunnel = set_tunnel * flight.y * (0.10 + 1.15 * cloud * (0.25 + 0.75 * bands)) * mix(0.35, 1.0, clipNear(p01));
    float space = 0.06 * (1.0 - flight.y) * cloud * clipNear(p01);
    float point = exp(-away * away / mix(0.01, 0.10, flight.y)) * flight.y;
    float burst = 1.1 * flight.z * exp(-0.8 * away);
    float stars = 2.6 * sum.x;
    float light = stars + tunnel + space + point + burst;
    float place = (stars * vfxLightHue(sum) + (tunnel + space) * (0.10 + 0.75 * cloud * bands) + 0.9 * (point + burst)) / max(light, 1e-4);
    out_color = clipShow(light, place, max(0.8 * hot, 0.5 * (point + burst) / (1.0 + point + burst)));
}
