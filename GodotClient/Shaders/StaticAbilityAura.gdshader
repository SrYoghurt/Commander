shader_type canvas_item;

// Efectos continuos / estáticos: aura arcana violeta perimetral con ondas rúnicas ascendentes
// y destello suave en esquinas sin oscurecer el arte de la carta.
uniform vec4 aura_color : source_color = vec4(0.64, 0.36, 1.0, 1.0);
uniform vec4 shimmer_color : source_color = vec4(0.86, 0.72, 1.0, 1.0);
uniform float border_width : hint_range(0.02, 0.14) = 0.075;
uniform float wave_speed : hint_range(0.3, 4.0) = 1.6;

void fragment() {
    float edge_dist = min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y));
    float border = 1.0 - smoothstep(0.0, border_width, edge_dist);

    // Ondas rúnicas suaves desplazándose por el aura perimetral
    float rune_wave = 0.5 + 0.5 * sin(UV.y * 18.0 - TIME * wave_speed * 2.5 + sin(UV.x * 10.0) * 1.4);
    float inner_band = smoothstep(border_width * 0.65, border_width * 1.6, edge_dist)
        * (1.0 - smoothstep(border_width * 1.6, border_width * 2.6, edge_dist));
    float breath = 0.75 + 0.25 * sin(TIME * 1.8);

    // Destello sutil en las cuatro esquinas
    vec2 corner = min(UV, 1.0 - UV);
    float corner_glow = 1.0 - smoothstep(0.0, 0.16, length(corner));

    float aura_alpha = clamp(
        border * (0.36 + 0.34 * rune_wave) * breath
        + inner_band * rune_wave * 0.16
        + corner_glow * 0.24 * breath,
        0.0,
        0.82);

    vec3 final_rgb = mix(aura_color.rgb, shimmer_color.rgb, clamp(rune_wave * 0.55 + corner_glow * 0.45, 0.0, 1.0));
    COLOR = vec4(final_rgb, aura_alpha * COLOR.a);
}
