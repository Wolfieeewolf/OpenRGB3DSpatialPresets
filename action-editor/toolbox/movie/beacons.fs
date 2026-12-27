# Turning lights of police cars and alarms that sweep over the walls

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 middle = 0.5 * (clip_low + clip_high);
    vec3 room = clip_high - clip_low;
    float near = clipNear(p01);
    float sum = 0.0;
    float place = 0.0;
    float hot = 0.0;
    float turn = 6.2831853 * mix(0.35, 1.0, set_pace) * u_time;
    for(int i = 0; i < 2; ++i)
    {
        /* Two of them, apart from each other, turning against one another. */
        float side = i == 0 ? -1.0 : 1.0;
        vec3 at = vec3(middle.x + side * 0.42 * set_apart * room.x, clip_low.y + 0.55 * room.y, middle.z);
        vec3 from = (p01 - at) * u_shape.xyz;
        float far = max(length(from.xz), 1e-3);
        vec2 way = from.xz / far;
        float a = side * turn + (i == 0 ? 0.0 : 1.9);
        float facing = dot(way, vec2(cos(a), sin(a)));
        /* A mirror behind the lamp makes a narrow beam, and a weak one the other way. */
        float tight = mix(26.0, 5.0, set_wide);
        float beam = exp(-tight * (1.0 - facing)) + 0.25 * exp(-tight * (1.0 + facing));
        float light = beam * mix(0.10, 1.0, near) * 1.9 / (0.55 + 0.6 * far) * smoothstep(0.0, 0.10, far) + 0.8 * exp(-dot(from, from) * 60.0);
        light += 0.10 * set_room * near;
        sum += light;
        place += light * (i == 0 ? 0.0 : 1.0);
        hot = max(hot, 0.45 * exp(-3.0 * tight * (1.0 - facing)) * near);
    }
    out_color = clipShow(sum, place / max(sum, 1e-4), hot);
}
