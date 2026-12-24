# Name
name: Traveling Light
class: TravelingLight
category: Volume
description: Soft traveling beams and fronts that survive sparse LED rooms (denser atlas + vfx soft edges)
resolution: 48
global: speed brightness frequency size@mode:0,1,2,3,4,5,7,8 scale fps color surface position path@mode:0,1,2,3,4,5,6 plane@mode:8 strip bands
pattern_label: Style:
pattern_key: mode
pattern: Comet
pattern: Chase (multi)
pattern: Marquee (band)
pattern: ZigZag (snake)
pattern: KITT Scanner
pattern: Wipe
pattern: Moving Panes
pattern: Crossing Beams
pattern: Rotating Beam
pattern: Wave Fronts
combo: front_shape 0 @mode:9 | Front shape:
option: Circles
option: Squares
option: Lines
option: Diagonal
combo: front_edge 0 @mode:9 | Front edge:
option: Round
option: Sharp
option: Square
slider: front_thickness 8 100 38 @mode:9 | Front thickness:
combo: wipe_edge_shape 0 @mode:5 | Wipe edge:
option: Round
option: Sharp
option: Square
slider: num_divisions 2 16 4 @mode:6 | Panes divisions:
slider: glow 15 100 55 unit pct @mode:7,8 | Glow (beams):
param: pattern
param: motion_clock
param: size
param: tight_inv
param: path_axis
param: plane
param: unit glow
param: combo wipe_edge_shape
param: raw num_divisions
param: combo front_shape
param: combo front_edge
param: cent front_thickness
param: travel_freq
colors: 451A03 9A3412 EA580C FBBF24 FEF3C7 FFFBEB
finish: hex

# Effect
float smstep(float e0, float e1, float x)
{
    float t = clamp((x - e0) / max(e1 - e0, 1e-5), 0.0, 1.0);
    return t * t * (3.0 - 2.0 * t);
}
float softBand(float d, float sigma)
{
    return vfxCoreRim(d, max(sigma, 0.028));
}
float axisComp(vec3 p, int ax)
{
    if(ax == 0) return p.x;
    if(ax == 1) return p.y;
    return p.z;
}
float wrapDist01(float a, float b)
{
    float d = abs(a - b);
    return min(d, 1.0 - d);
}
float frontEdgeProfile(float d, float thick, int edge)
{
    float sigma = mix(0.045, 0.24, clamp(thick, 0.05, 1.0));
    if(edge == 1)
    {
        float halfw = sigma * 0.60;
        return 1.0 - smstep(halfw * 0.55, halfw, d);
    }
    if(edge == 2)
    {
        float halfw = sigma * 1.00;
        return 1.0 - smstep(halfw * 0.70, halfw, d);
    }
    return softBand(d, sigma);
}
/* Soft membership along a wrapping 0..1 path (no wrap flash). */
float softTail01(float head, float pos, float tail_len)
{
    float d = head - pos;
    if(d < -0.5) d += 1.0;
    if(d > 0.5) d -= 1.0;
    float tl = max(tail_len, 0.10);
    if(d < -tl * 0.20 || d > tl) return 0.0;
    float t = clamp(d / tl, 0.0, 1.0);
    float head_w = softBand(min(0.0, d), tl * 0.16);
    float tail = (1.0 - t) * (1.0 - t);
    float i = max(head_w, tail);
    i *= 1.0 - smstep(tl * 0.88, tl, max(0.0, d));
    return i;
}
void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = int(clamp(u_params[0], 0.0, 9.0) + 0.5);
    float time_sec = u_params[1];
    float size_scale = max(u_params[2], 0.05);
    float tight_inv = max(u_params[3], 0.25);
    int ax = int(clamp(u_params[4], 0.0, 2.0) + 0.5);
    int plane = int(clamp(u_params[5], 0.0, 2.0) + 0.5);
    float glow = clamp(u_params[6], 0.1, 1.0);
    int wipe_edge = int(clamp(u_params[7], 0.0, 2.0) + 0.5);
    int ndiv = int(clamp(u_params[8], 2.0, 16.0) + 0.5);
    int front_shape = int(clamp(u_params[9], 0.0, 3.0) + 0.5);
    int front_edge = int(clamp(u_params[10], 0.0, 2.0) + 0.5);
    float front_thick = clamp(u_params[11], 0.05, 1.0);
    float freq_n = max(u_params[12], 0.02);

    float travel = time_sec * freq_n * 0.22;
    float progress = fract(travel);

    vec3 l = p01 * 2.0 - 1.0;
    float intensity = 0.0;
    /* The colours run across the light, square to the way it travels, and move on with it. */
    float along = axisComp(p01, ax);
    float across = p01.x + p01.y + p01.z - along;
    float place = across - 0.5;

    if(mode == 4)
    {
        float axis_val = axisComp(p01, ax);
        float p_step = (progress < 0.5) ? (2.0 * progress) : (2.0 * (1.0 - progress));
        float beam = p_step;
        float w = clamp(0.18 * size_scale, 0.06, 0.55) * tight_inv;
        float dist = abs(beam - axis_val);
        intensity = softBand(dist, w * 0.60) * (0.55 + 0.45 * (1.0 - smstep(0.0, w, dist)));
    }
    else if(mode == 5)
    {
        float prog2 = vfxLoop01(travel); /* there and back */
        float edge_distance = abs(along - prog2);
        float thickness_factor = 0.24 * size_scale * tight_inv;
        if(wipe_edge == 0)
        {
            float core = 1.0 - smstep(0.0, thickness_factor * 0.6, edge_distance);
            float glow_ = 0.45 * (1.0 - smstep(thickness_factor * 0.6, thickness_factor * 1.3, edge_distance));
            intensity = min(1.0, core + glow_);
        }
        else if(wipe_edge == 1)
            intensity = 1.0 - smstep(thickness_factor * 0.35, thickness_factor * 0.58, edge_distance);
        else
            intensity = 1.0 - smstep(thickness_factor * 0.70, thickness_factor * 1.10, edge_distance);
        float radial = length(l) * 0.5;
        float depth = 0.55 + 0.45 * (1.0 - min(1.0, radial / 1.7320508) * 0.5);
        intensity *= depth;
        place = across - 0.5;
    }
    else if(mode == 6)
    {
        float prim = axisComp(p01, ax);
        float sec = (ax == 0) ? p01.y : ((ax == 1) ? p01.z : p01.x);
        float zone_size = 1.0 / float(ndiv);
        int zone = int(clamp(floor(prim / zone_size), 0.0, float(ndiv - 1)));
        float zone_id = float(zone - (zone / 2) * 2);
        float s = 0.5 * (1.0 + sin(sec * 3.14159265 * 4.0 + (zone_id > 0.5 ? 1.0 : -1.0) * progress * 6.2831853 + 0.78539816));
        intensity = 1.0;
        place = s;
    }
    else if(mode == 7)
    {
        float sine_x = sin(travel * 3.14159265);
        float sine_y = sin(travel * 3.14159265 * 1.3);
        float xp = 0.5 + sine_x * 0.5;
        float yp = 0.5 + sine_y * 0.5;
        float thick = clamp(0.10 * size_scale, 0.03, 0.24) * tight_inv;
        float soft = mix(0.10, 0.40, glow);
        float v1 = softBand(abs(p01.x - xp), thick * (0.55 + soft));
        float v2 = softBand(abs(p01.y - yp), thick * (0.55 + soft));
        intensity = max(v1, v2);
        /* Each beam has its own run of colours; they blend where the beams cross. */
        place = mix(p01.x + p01.z + 0.5, p01.y + p01.z - 0.5, smstep(-0.35, 0.35, v1 - v2));
    }
    else if(mode == 8)
    {
        float beam_angle = progress * 6.2831853;
        float point_angle = (plane == 0) ? atan(l.z, l.x) : ((plane == 1) ? atan(l.x, l.y) : atan(l.z, l.y));
        float diff = mod(point_angle - beam_angle + 3.14159265, 6.2831853);
        if(diff < 0.0) diff += 6.2831853;
        diff -= 3.14159265;
        float abs_diff = abs(diff);
        float width = clamp(0.18 * size_scale, 0.06, 0.55) * 3.14159265 * tight_inv;
        float core = 1.0 - smstep(0.0, width * 0.55, abs_diff);
        float halo = softBand(abs_diff, width * (0.85 + 0.9 * glow));
        intensity = max(core, halo * 0.65);
        place = 1.2 * length(l) - 0.6;
    }
    else if(mode == 9)
    {
        float pos01 = 0.0;
        if(front_shape == 0)
            pos01 = clamp(length(l.xz) / 2.828427, 0.0, 1.25);
        else if(front_shape == 1)
            pos01 = clamp(max(abs(l.x), abs(l.z)) * 0.5, 0.0, 1.25);
        else if(front_shape == 2)
            pos01 = p01.x;
        else
            pos01 = fract(p01.x * 0.5 + p01.z * 0.5);

        float crests = clamp(1.0 + floor(freq_n * 0.85 + 0.35), 1.0, 4.0);
        float d = 1.0;
        if(front_shape == 0 || front_shape == 1)
        {
            for(int r = 0; r < 4; r++)
            {
                float slot_on = 1.0 - step(crests, float(r));
                float front = fract(progress + float(r) / crests);
                float dr = min(abs(pos01 - front), min(abs(pos01 - (front - 1.0)), abs(pos01 - (front + 1.0))));
                d = min(d, mix(1.0, dr, slot_on));
            }
        }
        else
        {
            for(int r = 0; r < 4; r++)
            {
                float slot_on = 1.0 - step(crests, float(r));
                float front = fract(progress + float(r) / crests);
                d = min(d, mix(1.0, wrapDist01(pos01, front), slot_on));
            }
        }

        intensity = frontEdgeProfile(d, front_thick, front_edge);
        float radial = length(l) * 0.5;
        float depth = 0.72 + 0.28 * (1.0 - min(1.0, radial / 1.7320508) * 0.55);
        intensity *= depth;
        place = p01.y + 0.6 * (p01.x + p01.z) - 0.6;
    }
    else
    {
        float axis_val = along;
        float tail_len = max(0.12, 0.28 * size_scale * tight_inv);
        if(mode == 1)
        {
            for(int c = 0; c < 4; c++)
            {
                float p = fract(progress + float(c) / 4.0);
                float i = softTail01(p, axis_val, tail_len);
                if(i > intensity) { intensity = i; place = across - 0.5 + 0.5 * float(c); }
            }
        }
        else if(mode == 2)
        {
            float head = progress;
            float distance = wrapDist01(head, axis_val);
            float band = max(0.08, tail_len * 0.55);
            float ahead = head - axis_val;
            if(ahead < -0.5) ahead += 1.0;
            if(ahead > 0.5) ahead -= 1.0;
            float core = 1.0 - smstep(0.0, band, max(0.0, ahead));
            float tip = softBand(min(0.0, ahead), band * 0.40) * 0.75;
            intensity = max(core * step(0.0, ahead + band * 0.08), tip);
            intensity *= 1.0 - smstep(band * 0.88, band * 1.20, max(0.0, ahead));
            intensity = max(intensity, softBand(distance, band * 0.55) * 0.35);
        }
        else if(mode == 3)
        {
            float prim = axisComp(p01, ax);
            float sec = (ax == 0) ? p01.y : ((ax == 1) ? p01.z : p01.x);
            float n_cols = 16.0;
            float n_rows = 16.0;
            float col_cont = clamp(prim, 0.0, 0.999) * n_cols;
            float row_cont = clamp(sec, 0.0, 0.999) * n_rows;
            float seg = floor(col_cont);
            float local = (mod(seg, 2.0) < 0.5) ? row_cont : (n_rows - row_cont);
            float path_pos = clamp((seg * n_rows + local) / (n_cols * n_rows), 0.0, 1.0);
            float tail = clamp(0.32 * size_scale, 0.14, 0.58) * tight_inv;
            intensity = softTail01(progress, path_pos, tail);
            float behind = fract(progress - path_pos + 0.2) - 0.2;
            place = 3.2 * behind;
        }
        else
        {
            intensity = softTail01(progress, axis_val, tail_len);
            place += 0.25 * intensity;
        }
    }

    intensity = clamp(intensity, 0.0, 1.0);
    if(mode != 6) place += 2.0 * progress;
    out_color = vec4(intensity, vfxLoop01(place), 0.8 * intensity * intensity, 1.0);
}
