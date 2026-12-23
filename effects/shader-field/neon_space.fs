name: Neon Space
class: shader_field_neon_space
category: Shader Field
description: A glowing nebula in two colours with stars twinkling through it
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
slider: amount 0 100 50 pct | Amount | Star amount (0 = off)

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
    vec2 p = (uv - 0.5) * 2.2 * zoom * mix(0.5, 2.0, density) * (0.8 + detail);
    p += u_time * vec2(0.05, 0.02);
    float t = u_time * 0.12;
    float swirl = vfxNoise3(vec3(p * 0.7, t));
    float gas = vfxFbm3(vec3(p * 1.1 + 1.8 * swirl, t), 3.0);
    float cloud = smoothstep(0.30, 0.66, gas);
    float a = smoothstep(0.35, 0.65, swirl);
    vec3 neb = mix(vfxHsv2rgb(vec3(0.76 + hue, 0.95, 1.0)), vfxHsv2rgb(vec3(0.52 + hue, 0.95, 1.0)), a);
    vec3 rgb = neb * cloud * (0.15 + 0.95 * wash);

    float star = 0.0;
    vec2 q = p * 1.7;
    vec2 cell = floor(q);
    for(int j = -1; j <= 1; j++)
    for(int i = -1; i <= 1; i++)
    {
        vec2 id = cell + vec2(float(i), float(j));
        float h = vfxHash21(id);
        vec2 d = q - id - 0.2 - 0.6 * vec2(vfxHash21(id + 41.0), vfxHash21(id + 83.0));
        float twinkle = 0.55 + 0.45 * sin(u_time * (0.8 + 1.6 * h) + 40.0 * h);
        float shown = smoothstep(1.0, 1.15, h + 1.4 * amount) * twinkle;
        star = max(star, shown * exp(-dot(d, d) * mix(14.0, 34.0, contrast)));
    }
    rgb = mix(rgb, mix(neb, vec3(1.0), 0.75), star);
    out_color = vec4(rgb * on, 1.0);
}
