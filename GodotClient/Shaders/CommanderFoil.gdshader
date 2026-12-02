shader_type canvas_item;

uniform float sheen_speed : hint_range(0.1, 4.0) = 0.7;
uniform float sheen_intensity : hint_range(0.0, 0.5) = 0.16;

void fragment() {
    vec4 tex = texture(TEXTURE, UV);
    float diag = UV.x * 0.7 + UV.y * 0.5;
    float wave = sin((diag * 6.0) - (TIME * sheen_speed * 3.14159));
    float band = smoothstep(0.75, 1.0, wave);
    vec3 rainbow = vec3(
        0.5 + 0.5 * sin(diag * 8.0 + TIME),
        0.5 + 0.5 * sin(diag * 8.0 + TIME + 2.094),
        0.5 + 0.5 * sin(diag * 8.0 + TIME + 4.188)
    );
    COLOR = vec4(tex.rgb + rainbow * band * sheen_intensity, tex.a);
}
