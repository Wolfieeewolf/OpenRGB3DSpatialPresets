name: Audio Pulse
class: AudioPulse
category: Audio
description: Beat-triggered shockwaves from the origin driven by onset detection
drive: audio
audio_preset: beat
global: audio speed brightness frequency size scale color bands strip
resolution: 48
user_colors: 1
needs_frequency: true
slider: particle_amount 0 100 14 | Surface sparks: | Sparse spark particles on the shell (0 = smooth ring only).
slider: onset_trigger 5 95 32 unit pct | Beat trigger: | Onset sensitivity - raise to ignore quiet hits, lower for hair trigger.
param: audio_beat_mode
param: size_audio
param: detail
param: audio_falloff
param: audio_pulse_speed
param: audio_radius_basis
param: audio_pulse_half_w
param: audio_max_travel
param: cent particle_amount
param: audio_pulse_decay
param: audio_pulse_hw
param: audio_pulse_hh
param: audio_pulse_hd
param: tight_mul
finish: audio
# Effect
float pulseExpandingRing(float coord, float ring_radius, float half_w)
{
    float dist_from_ring = abs(coord - ring_radius);
    float band = 1.0 - smoothstep(0.0, half_w, dist_from_ring);
    band *= band;
    if(coord < ring_radius - half_w * 1.15)
        band = 0.0;
    return band;
}

float pulseClassicShell(float dist, float radius_basis, float age, float pulse_speed,
                        float falloff, float size_m, float detail, float tight_mul, float burst_cap)
{
    float tm = max(tight_mul, 0.25);
    float size_cl = clamp(size_m, 0.2, 2.0);
    float wave_thickness = radius_basis * (0.02 + 0.09 / max(0.2, falloff)) * size_cl;
    wave_thickness /= max(0.25, tm);
    wave_thickness *= clamp(0.85 + 0.15 * detail, 0.7, 1.15);

    float travel_speed = pulse_speed;
    float burst_phase = min(max(burst_cap, 0.1), age * travel_speed * 0.55);
    float explosion_radius = burst_phase * radius_basis * (0.14 + 0.86 * size_cl);

    float primary = 1.0 - smoothstep(explosion_radius - wave_thickness,
                                          explosion_radius + wave_thickness,
                                          dist);
    primary *= exp(-abs(dist - explosion_radius)
                   * (7.0 / max(wave_thickness, radius_basis * 0.0015)));

    float secondary_radius = explosion_radius * 0.68;
    float secondary = 1.0 - smoothstep(secondary_radius - wave_thickness * 0.45,
                                            secondary_radius + wave_thickness * 0.55,
                                            dist);
    secondary *= exp(-abs(dist - secondary_radius) * 0.11) * 0.42;

    float shock_age = exp(-age * 2.4);
    float freq_rip = detail * tm * 0.08 / max(0.08, size_cl);
    float shock = 0.09 * shock_age
        * sin(dist * freq_rip * 10.0 - burst_phase * 6.2831853);
    shock *= exp(-dist * 0.065);

    float core = 0.0;
    if(dist < explosion_radius * 0.24)
        core = (1.0 - dist / (explosion_radius * 0.24 + 1e-4)) * 0.28;

    return min(1.0, primary + secondary + shock + core);
}

/* Sparks on the shell. Each spot has its own moment, so they glint one after another instead of flickering. */
float pulseDebris(vec3 p01, float burst_phase, float dist, float shell_radius, float particle01)
{
    if(particle01 <= 0.001)
        return 0.0;
    vec3 q = p01 * 11.0;
    vec3 spot = floor(q);
    float h = vfxHash31(spot);
    if(h > particle01)
        return 0.0;
    vec3 d = q - spot - 0.5;
    float moment = 0.5 + 0.5 * sin(6.2831853 * (2.0 * burst_phase + vfxHash31(spot + 31.0)));
    return exp(-dot(d, d) * 7.0) * moment * exp(-abs(dist - shell_radius) * 0.12);
}

float pulseBeatShell(int mode, float age, float dist, float ring_radius, float half_w, float expanding)
{
    float instant = exp(-age * 18.0);
    if(mode == 3) return instant;
    if(mode == 2) return expanding;
    if(mode == 4)
    {
        if(age < 0.10) return 0.0;
        return expanding;
    }
    if(mode == 5)
    {
        float lit_outside = smoothstep(0.0, half_w * 1.35, dist - ring_radius);
        return max(instant, lit_outside);
    }
    if(mode == 1) return clamp(expanding + instant * 0.9, 0.0, 1.0);
    return expanding;
}

float pulseContrib(int wave_mode, float age, float strength, float dist, float radius_basis,
                   float pulse_speed, float falloff, float size_m, float detail, float tight_mul,
                   float half_w, float max_travel_or_burst, float particle01, float decay, float height_fade,
                   vec3 p01)
{
    if(strength <= 0.001 || age < 0.0)
        return 0.0;

    if(wave_mode == 0)
    {
        float shell = pulseClassicShell(dist, radius_basis, age, pulse_speed,
                                        falloff, size_m, detail, tight_mul, max_travel_or_burst);
        float burst_phase = min(max(max_travel_or_burst, 0.1), age * pulse_speed * 0.55);
        float explosion_radius = burst_phase * radius_basis * (0.14 + 0.86 * size_m);
        float debris = pulseDebris(p01, burst_phase, dist, explosion_radius, particle01);
        shell = max(shell, debris);
        float fade = strength * exp(-decay * age);
        return fade * height_fade * shell;
    }

    float max_travel = max_travel_or_burst;
    float ring_age = age;
    if(wave_mode == 4) ring_age = max(0.0, age - 0.10);
    float ring_radius = ring_age * pulse_speed * max_travel;
    if(wave_mode != 3 && ring_radius > max_travel * 1.04)
        return 0.0;
    if(wave_mode == 3 && age > 0.35)
        return 0.0;

    float expanding = 0.0;
    if(wave_mode != 3)
        expanding = pulseExpandingRing(dist, ring_radius, half_w);
    float shell = pulseBeatShell(wave_mode, age, dist, ring_radius, half_w, expanding);

    if(particle01 > 0.001 && wave_mode != 3
       && abs(dist - ring_radius) < half_w * 2.0 && shell > 0.02)
    {
        float burst_phase = ring_radius / max(max_travel, 1e-4);
        float debris = pulseDebris(p01, burst_phase, dist, ring_radius, particle01);
        shell = clamp(shell + debris * shell, 0.0, 1.0);
    }

    float fade = strength * exp(-decay * age);
    return fade * height_fade * shell;
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int wave_mode     = int(floor(u_params[0] + 0.5));
    float size_m      = clamp(u_params[1], 0.2, 2.0);
    float detail      = max(u_params[2], 0.05);
    float falloff     = max(u_params[3], 0.25);
    float pulse_speed = max(u_params[4], 0.0);
    float radius_basis = max(u_params[5], 1e-3);
    float half_w      = max(u_params[6], 1e-4);
    float max_travel  = max(u_params[7], 1e-3);
    float particle01  = clamp(u_params[8], 0.0, 1.0);
    float decay       = max(u_params[9], 0.01);
    float hw          = max(u_params[10], 1e-5);
    float hh          = max(u_params[11], 1e-5);
    float hd          = max(u_params[12], 1e-5);
    float tight_mul   = max(u_params[13], 0.25);

    vec3 l = p01 * 2.0 - 1.0;
    float dist = length(vec3(l.x * hw, l.y * hh, l.z * hd));
    /* A little weaker higher up; the ceiling still gets the beat. */
    float height_fade = 1.0 - 0.35 * clamp(p01.y, 0.0, 1.0);

    /* The newest five beats: how old and how strong each one is. */
    float energy = 0.0;
    float best = 0.0;
    float best_idx = 0.0;
    KEEP_LOOP for(int i = 0; i < 5; ++i)
    {
        float c = pulseContrib(wave_mode, u_params[14 + 2 * i], u_params[15 + 2 * i], dist, radius_basis,
                               pulse_speed, falloff, size_m, detail, tight_mul,
                               half_w, max_travel, particle01, decay, height_fade, p01);
        if(c > best)
        {
            best = c;
            best_idx = float(i);
        }
        energy += c;
    }
    energy = clamp(wave_mode == 0 ? energy : best, 0.0, 1.0);

    /* The colours run outwards with the shell, and a little across the room. */
    float gradient     = vfxLoop01(6.0 * dist / radius_basis + 0.30 * (l.x + l.y + l.z));
    float pulse_idx01  = (best_idx + 0.5) / 5.0;
    /* Pack: (energy, gradient, pulse_idx01) - host reads .z for color slot lookup. */
    out_color = vec4(energy, gradient, pulse_idx01, 1.0);
}
