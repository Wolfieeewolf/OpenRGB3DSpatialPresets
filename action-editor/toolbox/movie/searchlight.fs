# A beam from above that hunts through the room

/* Where the beam meets the floor: from one light to the next, or anywhere. */
vec3 huntAt(float t)
{
    float s = t * mix(0.18, 0.55, set_pace);
    float leg = floor(s);
    vec3 spots[2];
    for(int i = 0; i < 2; ++i)
    {
        float key = mod(leg + float(i), 509.0);
        vec3 any = mix(clip_low, clip_high, vec3(clipRand(key, 1.0), 0.0, clipRand(key, 2.0)));
        spots[i] = clipRand(key, 3.0) < set_aim ? clipLight(clipRand(key, 4.0)) : any;
    }
    return mix(spots[0], spots[1], smoothstep(0.25, 1.0, s - leg));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    vec3 lamp = vec3(0.5, 0.0, 0.5) * u_shape.xyz;
    lamp.y = (clip_high.y + 0.05) * u_shape.y;
    lamp.xz += 0.30 * vec2(sin(0.23 * u_time), cos(0.31 * u_time)) * u_shape.xz;
    vec3 way = normalize(huntAt(u_time) * u_shape.xyz - lamp + vec3(0.0, 1e-3, 0.0));
    vec3 from = q - lamp;
    float along = dot(from, way);
    float off = length(from - way * along);
    float wide = clipThick(0.03 + mix(0.08, 0.30, set_wide) * max(along, 0.0));
    float x = off / wide;
    float spot = along > 0.0 ? smoothstep(1.25, 0.75, x) : 0.0;
    float near = clipNear(p01);
    /* Dust and smoke show the beam in the air. */
    float dust = 0.35 + 0.65 * vfxFbm3(q * 4.0 + vec3(0.1, 0.2, 0.0) * u_time, 3.0);
    float beam = (along > 0.0 ? exp(-1.6 * x * x) : 0.0) * dust * 0.55 * set_dust;
    /* What it lands on lights the rest a little. */
    float to = length(q - huntAt(u_time) * u_shape.xyz);
    float bounce = set_room * near * 0.16 / (0.25 + to * to);
    float light = spot * near * 2.6 + beam + bounce;
    out_color = clipShow(light, clamp(0.25 + 0.75 * spot * near + 0.3 * beam, 0.0, 1.0), 0.45 * spot * near);
}
