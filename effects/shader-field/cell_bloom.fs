name: Cell Bloom
class: shader_field_cell_bloom
category: Shader Field
description: Living cells that swell and fade, each in its own colour
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #40E0FF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: scale
slider: wash 0 100 60 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)
slider: scale 0 100 50 pct | Scale | Cell size (0 = off)

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float scale = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density) * smoothstep(0.0, 0.06, scale);
    vec2 p = (uv - 0.5) * 3.0 * zoom * mix(0.35, 2.2, density) * mix(2.0, 0.6, scale) * (0.8 + detail);
    p += u_time * vec2(0.10, -0.07);
    vec2 cell = floor(p);
    vec2 f = p - cell;
    float near = 8.0;
    float next = 8.0;
    vec3 tint = vec3(0.0);
    float bloom = 0.0;
    float total = 0.0;
    for(int j = -1; j <= 1; j++)
    for(int i = -1; i <= 1; i++)
    {
        vec2 o = vec2(float(i), float(j));
        float h = vfxHash21(cell + o);
        float h2 = vfxHash21(cell + o + 57.0);
        vec2 at = o + 0.5 + 0.34 * vec2(sin(u_time * 0.45 + 6.2831853 * h), cos(u_time * 0.38 + 6.2831853 * h2));
        float d = length(at - f);
        next = min(next, max(d, near));
        near = min(near, d);
        /* Near cells share their colour, so it never jumps at a border. */
        float w = exp(-d * 14.0);
        float swell = 0.5 + 0.5 * sin(u_time * (0.5 + 0.5 * h2) + 6.2831853 * h);
        tint += w * vfxHsv2rgb(vec3(hue + 0.85 * h, 0.9, 1.0));
        bloom += w * swell;
        total += w;
    }
    tint /= total;
    bloom /= total;
    float wall = smoothstep(0.02, 0.30, next - near);
    float heart = exp(-near * near * mix(5.0, 9.0, contrast));
    float v = heart * (0.45 + 0.55 * bloom) + wall * wash * (0.12 + 0.38 * bloom);
    out_color = vec4(mix(tint, vec3(1.0), 0.35 * heart * bloom) * clamp(v, 0.0, 1.0) * on, 1.0);
}
