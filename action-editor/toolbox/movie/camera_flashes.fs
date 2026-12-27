# Cameras that go off all round you, now here, now there

const int kCameras = 40;

/* a = where it stands, light   b = its place on the colours */
void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(n >= mix(3.0, float(kCameras), set_many * set_many)) return;
    /* Each waits for a while of its own, then moves on to another place. */
    float wait = mix(1.6, 3.4, clipRand(n, 1.0));
    float clock = u_time / wait + clipRand(n, 2.0);
    float key = n * 17.0 + mod(floor(clock), 97.0);
    float s = fract(clock) * wait;
    vec3 at = mix(clip_low, clip_high, clipRand3(key, 3.0));
    if(clipRand(key, 4.0) < set_aim) at = clipLight(clipRand(key, 5.0));
    float light = smoothstep(0.0, 0.07, s) * exp(-4.5 * max(s - 0.07, 0.0)) * smoothstep(1.5, 1.0, s);
    a = vec4(at * u_shape.xyz, light);
    b = vec4(clipRand(key, 6.0), 0.0, 0.0, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float near = clipNear(p01);
    float thick = clipThick(0.06);
    vec3 sum = vec3(0.0);
    float hot = 0.0;
    KEEP_LOOP for(int i = 0; i < kCameras; ++i)
    {
        vec4 a = particle(i, 0);
        if(a.w <= 0.001) continue;
        vec3 off = q - a.xyz;
        float far = dot(off, off);
        float lamp = a.w * exp(-far / (thick * thick));
        float cast_on = a.w * set_room * near * 0.02 / (0.03 + far);
        vfxAddLight(sum, 4.5 * lamp + cast_on, particle(i, 1).x);
        hot = max(hot, lamp);
    }
    /* The crowd in the dark between them. */
    float crowd = 0.06 * set_room * near * vfxNoise3(q * 5.0 + vec3(0.0, 0.0, 0.4 * u_time));
    out_color = clipShow(sum.x + crowd, vfxLightHue(sum), 0.8 * hot);
}
