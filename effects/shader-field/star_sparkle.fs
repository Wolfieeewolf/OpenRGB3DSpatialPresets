name: Star Sparkle
class: shader_field_star_sparkle
category: Shader Field
description: Twinkling stars with a cross of light, in new places each time
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #D9E6FF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: count
slider: wash 0 100 60 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)
slider: count 0 100 50 pct | Count | Twinkle density

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float count = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density);
    vec2 p = (uv - 0.5) * zoom * mix(2.0, 6.0, density) * (0.8 + detail);
    vec2 cell = floor(p);
    vec3 lights = vec3(0.0);
    for(int j = -1; j <= 1; j++)
    for(int i = -1; i <= 1; i++)
    {
        vec2 id = cell + vec2(float(i), float(j));
        float h = vfxHash21(id);
        float clock = u_time * (0.28 + 0.30 * h) + 9.0 * h;
        vec2 again = id + 37.0 * floor(clock);
        float pick = vfxHash21(again + 3.0);
        float life = sin(3.14159265 * fract(clock));
        float shown = life * life * smoothstep(1.0, 1.1, pick + 1.45 * count);
        vec2 d = abs(p - id - 0.25 - 0.5 * vec2(vfxHash21(again + 11.0), vfxHash21(again + 23.0)));
        float r2 = dot(d, d);
        float heart = exp(-r2 * mix(12.0, 26.0, contrast));
        /* The rays grow with the star. */
        float rays = exp(-min(d.x, d.y) * 11.0) * exp(-r2 * mix(9.0, 3.5, life));
        float halo = exp(-r2 * 3.5) * 0.75 * wash;
        vfxAddLight(lights, shown * max(heart, max(0.8 * rays, halo)), pick);
    }
    vec3 rgb = vfxHsv2rgb(vec3(0.60 + hue + 0.35 * (vfxLightHue(lights) - 0.5), 0.75, 1.0));
    out_color = vec4(mix(rgb, vec3(1.0), 0.8 * lights.x * lights.x) * lights.x * on, 1.0);
}
