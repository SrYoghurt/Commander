shader_type canvas_item;

// Mareo de invocación estilo MTG Arena: espiral etérea animada + borde frío sutil
// sin ocultar el arte ni la fuerza/resistencia de la criatura.
uniform vec4 mist_color : source_color = vec4(0.32, 0.84, 1.0, 1.0);
uniform vec4 core_color : source_color = vec4(0.75, 0.94, 1.0, 1.0);
uniform float swirl_speed : hint_range(0.5, 6.0) = 2.4;
uniform float border_width : hint_range(0.02, 0.16) = 0.085;

void fragment() {
    vec2 centered = UV - vec2(0.5);
    vec2 aspect = vec2(centered.x * 0.72, centered.y);
    float radius = length(aspect);
    float angle = atan(aspect.y, aspect.x);

    // Espiral de 3 brazos rotando alrededor del centro de la carta
    float spiral = sin(angle * 3.0 - radius * 18.0 + TIME * swirl_speed);
    float secondary = sin(angle * 2.0 + radius * 11.0 - TIME * swirl_speed * 0.65);
    float wisp = smoothstep(0.25, 0.95, spiral * 0.7 + secondary * 0.3);
    float ring_mask = smoothstep(0.04, 0.18, radius) * (1.0 - smoothstep(0.32, 0.50, radius));
    float swirl_alpha = wisp * ring_mask * 0.38;

    // Borde frío respirando suavemente alrededor de la carta
    float edge_dist = min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y));
    float border = 1.0 - smoothstep(0.0, border_width, edge_dist);
    float breathe = 0.72 + 0.28 * sin(TIME * 2.2);
    float border_alpha = border * 0.42 * breathe;

    // Velo etéreo muy sutil para diferenciar criaturas recién invocadas
    float veil_alpha = 0.08;
    float combined_alpha = clamp(veil_alpha + swirl_alpha + border_alpha, 0.0, 0.72);
    vec3 final_rgb = mix(mist_color.rgb, core_color.rgb, clamp(wisp * ring_mask + border * 0.35, 0.0, 1.0));

    COLOR = vec4(final_rgb, combined_alpha * COLOR.a);
}
