shader_type canvas_item;

// Habilidades activadas: marco dorado-ámbar con destello orbital y chispa de activación en esquina
// sin texto intrusivo sobre la carta.
uniform vec4 accent_color : source_color = vec4(1.0, 0.68, 0.18, 1.0);
uniform vec4 highlight_color : source_color = vec4(1.0, 0.94, 0.68, 1.0);
uniform float border_width : hint_range(0.02, 0.12) = 0.065;
uniform float sweep_speed : hint_range(0.5, 6.0) = 2.6;

void fragment() {
    vec2 centered = UV - vec2(0.5);
    float edge_dist = min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y));
    float border = 1.0 - smoothstep(0.0, border_width, edge_dist);

    // Destello orbital que recorre el perímetro del permanente
    float perim_angle = atan(centered.y, centered.x);
    float sweep = 0.5 + 0.5 * sin(perim_angle * 2.0 - TIME * sweep_speed);
    float glint = smoothstep(0.55, 1.0, sweep);
    float border_alpha = border * (0.34 + 0.46 * glint);

    // Medallón de chispa giratoria en la esquina superior derecha (indicador visual sin texto)
    vec2 spark_delta = vec2((UV.x - 0.84) * 0.72, UV.y - 0.13);
    float spark_dist = length(spark_delta);
    float spark_angle = atan(spark_delta.y, spark_delta.x);
    float ring = 1.0 - smoothstep(0.008, 0.022, abs(spark_dist - 0.058));
    float star = pow(max(0.0, cos(spark_angle * 4.0 + TIME * 2.2)), 4.0);
    float core = (1.0 - smoothstep(0.0, 0.052, spark_dist)) * (0.45 + 0.55 * star);
    float medallion_alpha = clamp(ring * 0.72 + core * 0.85, 0.0, 0.92);

    float combined_alpha = clamp(max(border_alpha, medallion_alpha), 0.0, 0.92);
    float highlight_mix = clamp(glint * border + core * 0.85, 0.0, 1.0);
    vec3 final_rgb = mix(accent_color.rgb, highlight_color.rgb, highlight_mix);

    COLOR = vec4(final_rgb, combined_alpha * COLOR.a);
}
