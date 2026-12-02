shader_type canvas_item;

uniform vec4 glow_color : source_color = vec4(0.35, 0.85, 1.0, 1.0);
uniform float border_width : hint_range(0.01, 0.12) = 0.045;
uniform float pulse_speed : hint_range(0.5, 8.0) = 3.0;

void fragment() {
    vec4 tex = texture(TEXTURE, UV);
    float edge_dist = min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y));
    float border = 1.0 - smoothstep(0.0, border_width, edge_dist);
    float pulse = 0.55 + 0.45 * sin(TIME * pulse_speed);
    vec3 mixed = mix(tex.rgb, glow_color.rgb, border * 0.65 * pulse);
    COLOR = vec4(mixed, tex.a);
}
