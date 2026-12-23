name: Jewel Scatter
class: shader_field_jewel_scatter
category: Shader Field
description: Cut gems that light up one after another in their own colours
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #40E0FF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: amount
slider: wash 0 100 60 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)
slider: amount 0 100 55 pct | Amount | Jewel amount

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float amount = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density);
    vec2 p = (uv - 0.5) * 3.2 * zoom * mix(0.5, 2.0, density) * (0.8 + detail);
    p += u_time * vec2(0.07, -0.05);
    vec2 cell = floor(p);
    vec3 lights = vec3(0.0);
    float tip = 0.0;
    for(int j = -1; j <= 1; j++)
    for(int i = -1; i <= 1; i++)
    {
        vec2 id = cell + vec2(float(i), float(j));
        float h = vfxHash21(id);
        /* Each time it lights up a gem has a new place, colour and turn. */
        float clock = u_time * (0.22 + 0.20 * h) + 9.0 * h;
        vec2 again = id + 37.0 * floor(clock);
        float pick = vfxHash21(again + 3.0);
        float shown = sin(3.14159265 * fract(clock)) * smoothstep(1.0, 1.1, pick + 1.35 * amount);
        vec2 at = id + 0.25 + 0.5 * vec2(vfxHash21(again + 11.0), vfxHash21(again + 23.0));
        vec2 d = p - at;
        float ang = 6.2831853 * pick + 0.4 * u_time;
        d = vec2(cos(ang) * d.x + sin(ang) * d.y, cos(ang) * d.y - sin(ang) * d.x);
        /* Four flat sides, with a soft glow round them. */
        float side = max(abs(d.x), abs(d.y));
        float gem = 1.0 - smoothstep(0.20, 0.42, side);
        float glow = exp(-dot(d, d) * mix(4.0, 7.0, contrast)) * (0.25 + 0.65 * wash);
        vfxAddLight(lights, shown * max(gem, glow), pick);
        tip = max(tip, shown * gem * (0.5 + 0.5 * d.x / 0.34));
    }
    vec3 rgb = vfxHsv2rgb(vec3(hue + vfxLightHue(lights), 0.9, 1.0));
    out_color = vec4(mix(rgb, vec3(1.0), 0.55 * clamp(tip, 0.0, 1.0)) * lights.x * on, 1.0);
}
