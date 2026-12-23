name: Rainbow Drip
class: shader_field_rainbow_drip
category: Shader Field
description: Drops of colour that run down in columns and leave a tail
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #40E0FF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: columns
slider: wash 0 100 60 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)
slider: columns 0 100 50 pct | Columns | Drip column count (0 = off)

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float columns = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density) * smoothstep(0.0, 0.06, columns);
    float x = (uv.x - 0.5) * zoom * mix(3.0, 18.0, columns);
    float col = floor(x);
    vec3 sum = vec3(0.0);
    float best = 0.0;
    float tip = 0.0;
    /* The two columns next door shine in as well. */
    for(int i = -1; i <= 1; i++)
    {
        float id = col + float(i);
        float h = vfxHash11(id + 0.5);
        float drops = mix(0.5, 1.8, density) * (0.8 + 0.6 * detail);
        /* 0 at the drop, up to 1 at the end of the tail above it. */
        float tail = fract(uv.y * drops + u_time * (0.30 + 0.35 * h) + 7.0 * h);
        /* The round front of the next drop, just below it. */
        float front = smoothstep(0.86, 1.0, tail);
        float ahead = min(tail, 1.0 - tail);
        float length_ = mix(9.0, 2.2, wash);
        float d = x - id - 0.5;
        float side = exp(-d * d * mix(3.0, 6.0, contrast) * (1.0 + 1.5 * tail * (1.0 - front)));
        float v = side * max(front, exp(-tail * length_));
        sum += v * v * vfxHsv2rgb(vec3(hue + 0.13 * id + 0.12 * tail * (1.0 - front), 0.95, 1.0));
        best = max(best, v);
        tip = max(tip, side * exp(-ahead * 22.0));
    }
    vec3 rgb = sum / max(max(sum.r, max(sum.g, sum.b)), 1e-4);
    out_color = vec4(mix(rgb, vec3(1.0), 0.45 * tip) * best * on, 1.0);
}
