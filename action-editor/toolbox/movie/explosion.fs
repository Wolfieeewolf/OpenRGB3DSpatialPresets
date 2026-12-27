# A fireball that swells, tears and burns out, with sparks thrown past you
particles: 6144

/* p is the clip's progress: 0 the bang, 1 all dark again. The first kFire particles are burning gas, the rest sparks. */
const int kFire = 3072;

/* How far things have got: thrown out fast, then held by the air. */
float outTo(float p, float quick) { return 1.0 - exp(-quick * p); }

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    float p = clip_progress;
    float r = clipRand(n, 1.0);
    vec3 way = clipAnyWay(n, 2.0);
    if(i < kFire)
    {
        /* Lumps of gas roll out with the air and rise while they cool. */
        float born = 0.10 * clipRand(n, 3.0);
        float age = (p - born) / (1.0 - born);
        float life = mix(0.35, 0.95, clipRand(n, 4.0));
        float u = age / life;
        if(u <= 0.0 || u >= 1.0 || set_fire <= 0.0) return;
        float reach = 0.46 * pow(r, 0.4) * outTo(age, 9.0) * mix(0.6, 1.15, set_fire);
        vec3 at = way * reach;
        at += vfxCurl3(at * 3.0 + vec3(0.0, -1.4 * age, 0.7 * clip_length)) * 0.16 * outTo(age, 4.0);
        at.y += 0.30 * u * u;
        float radius = mix(0.030, 0.085, outTo(age, 6.0)) * mix(0.7, 1.2, clipRand(n, 5.0));
        float heat = pow(1.0 - u, 1.3) * mix(1.0, 0.75, r);
        a = vec4(0.5 + at / u_shape.xyz, radius);
        b = vec4(0.42 * set_fire * smoothstep(0.0, 0.06, u) * pow(1.0 - u, 1.5), heat, 0.8 * pow(heat, 4.0), 0.0);
        return;
    }
    /* Sparks: some go right for a light. They slow down and then fall. */
    if(clipRand(n, 6.0) > set_sparks) return;
    float u = p / mix(0.45, 1.0, clipRand(n, 7.0));
    if(u >= 1.0) return;
    vec3 to = way * mix(0.35, 1.1, sqrt(r));
    if(clipRand(n, 8.0) < 0.75 * set_aim)
    {
        to = (clipLight(clipRand(n, 9.0)) - 0.5) * u_shape.xyz + 0.05 * way;
        to *= mix(0.9, 1.25, r);
    }
    float quick = mix(3.0, 6.0, clipRand(n, 10.0));
    float drop = 0.42 * u * u;
    vec3 at = to * outTo(u, quick) - vec3(0.0, drop, 0.0);
    vec3 before = to * outTo(max(u - 0.05, 0.0), quick) - vec3(0.0, drop * 0.85, 0.0);
    a = vec4(0.5 + at / u_shape.xyz, 0.018);
    b = vec4(2.4 * smoothstep(0.0, 0.03, u) * pow(1.0 - u, 1.4), mix(0.95, 0.35, u), 0.7 * pow(1.0 - u, 3.0), 0.0);
    c = vec4(0.5 + before / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    float p = clip_progress;
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    float off = length(q);
    /* The gas has finer curls than its lumps. */
    vec3 roll = q * 6.0 - vec3(0.0, 5.0 * p, 0.0);
    vec3 bend = vec3(vfxNoise3(roll), vfxNoise3(roll + 19.7), vfxNoise3(roll + 41.3)) - 0.5;
    vec3 seen = clipSwarm(p01 + 0.07 * bend / u_shape.xyz, 0.12, set_room, 0.30);
    /* The flash lights everything at once and dies away; the front of the blast runs out through the room. */
    float near = clipNear(p01);
    float flash = smoothstep(0.0, 0.035, p) * exp(-8.0 * p) * set_room * mix(0.15, 1.0, near) * 2.4 / (0.7 + 2.0 * off * off);
    float front = (off - 1.5 * outTo(p, 3.6)) / clipThick(0.09);
    float blast = 0.85 * exp(-front * front) * exp(-4.5 * p) * mix(0.25, 1.0, near);
    /* Embers and smoke glow on for a while. */
    float smoke = 1.3 * set_room * near * smoothstep(0.08, 0.30, p) * pow(1.0 - p, 1.6) * smoothstep(0.35, 0.8, vfxFbm3(q * 2.2 - vec3(0.0, 1.6 * p, 0.0), 3.0));
    float light = seen.x + flash + blast + smoke;
    float place = (seen.x * seen.y + (flash + blast) * 0.85 + smoke * 0.18) / max(light, 1e-4);
    light *= smoothstep(1.0, 0.90, p);
    out_color = clipShow(light, place, max(seen.z, 0.8 * flash));
}
