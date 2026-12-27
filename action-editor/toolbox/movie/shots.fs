# Bolts and bullets that fly past you

/* Every shot has its own clock. a = head, light   b = tail, place on the colours   c = how hot, light it throws */
const int kShots = 28;

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    float use = mix(1.0, float(kShots), set_many * set_many);
    if(i >= kShots || n >= use) return;
    float life = mix(1.5, 0.75, set_many) * (n < 2.5 ? 1.15 : mix(0.8, 1.2, clipRand(n, 1.0)));
    float clock = u_time / life - (n < 2.5 ? n / 3.0 : 0.618034 * n);
    if(clock < 0.0 && n > 0.0) clock += 64.0;
    float key = n * 17.0 + 3.0 * mod(floor(clock), 97.0);
    float s = fract(clock) * life;
    vec3 shape = u_shape.xyz;
    float long_way = abs(clip_way.x) * shape.x + abs(clip_way.y) * shape.y + abs(clip_way.z) * shape.z;
    /* Through a light, or just past you. Two or three a second at the lights are enough: on a lone keyboard more would flicker. */
    vec3 through = clip_low + (clip_high - clip_low) * clipRand3(key, 2.0);
    if(clipRand(key, 4.0) < (n < 2.5 ? 1.2 : 0.2) * set_aim) through = clipLight(clipRand(key, 5.0));
    vec3 way = normalize(clip_way + set_spread * 0.9 * clipAnyWay(key, 6.0));
    float pace = mix(2.2, 5.0, set_pace);
    float len = mix(0.10, 0.75, set_long);
    vec3 at = through * shape;
    float start = -dot(at - 0.5 * shape, way) - 0.75 * long_way;
    float gone = start + pace * s;
    float fade = smoothstep(0.0, 0.05, s) * smoothstep(1.7 * long_way + len, 1.5 * long_way, pace * s);
    if(fade <= 0.0) return;
    a = vec4(at + way * gone, fade);
    b = vec4(at + way * (gone - min(len, pace * s)), mix(0.15, 0.85, clipRand(key, 8.0)));
    /* Where it hits the far wall it flashes for a moment. */
    c = vec4(0.8, 1.0, 0.0, 0.0);
}

/* The gun itself: a soft burst for every shot, never so quick that the room flickers. */
float gunFire(float t)
{
    float rate = mix(1.0, 2.6, set_many);
    float beat = t * rate;
    float s = fract(beat) / rate;
    float last = s + 1.0 / rate;
    float strong = mix(0.6, 1.0, vfxHash11(floor(beat)));
    float was = mix(0.6, 1.0, vfxHash11(floor(beat) - 1.0));
    return smoothstep(0.0, 0.05, s) * strong * exp(-5.0 * s) + step(1.0, beat) * was * exp(-5.0 * last);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float thick = clipThick(0.06);
    float near = clipNear(p01);
    vec3 sum = vec3(0.0);
    float hot = 0.0;
    float room = 0.0;
    KEEP_LOOP for(int i = 0; i < kShots; ++i)
    {
        vec4 head = particle(i, 0);
        if(head.w <= 0.0) continue;
        vec4 tail = particle(i, 1);
        vec2 off = clipLine(q, tail.xyz, head.xyz);
        float x = off.x / thick;
        float body = head.w * mix(0.35, 1.0, off.y);
        vfxAddLight(sum, body * exp(-0.5 * x * x), tail.w);
        hot = max(hot, body * exp(-1.6 * x * x) * off.y);
        room += body * 0.075 / (0.14 + off.x * off.x) * smoothstep(0.0, 0.6, head.w);
    }
    room = room / (1.0 + 1.4 * room);
    float light = 2.6 * sum.x + 0.8 * set_room * room * mix(0.05, 1.0, near);
    float place = vfxLightHue(sum);
    if(set_muzzle > 0.0)
    {
        vec3 from = q - 0.5 * u_shape.xyz;
        float gun = set_muzzle * gunFire(u_time);
        float glow = gun * (1.6 * exp(-dot(from, from) * 22.0) + 0.8 * set_room * mix(0.1, 1.0, near) / (1.0 + 5.0 * dot(from, from)));
        place = mix(place, 0.6 + 0.4 * exp(-4.0 * length(from)), glow / max(glow + light, 1e-4));
        hot = max(hot, 0.6 * gun * exp(-dot(from, from) * 40.0));
        light += glow;
    }
    out_color = clipShow(light, place, 0.75 * hot);
}
