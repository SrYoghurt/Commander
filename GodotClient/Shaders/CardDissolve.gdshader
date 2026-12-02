shader_type canvas_item;

uniform float dissolve_amount : hint_range(0.0, 1.0) = 0.0;
uniform vec4 burn_color : source_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform float edge_size : hint_range(0.01, 0.2) = 0.06;

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

void fragment() {
    vec4 tex = texture(TEXTURE, UV);
    float n = hash(floor(UV * 48.0));
    if (n < dissolve_amount) {
        discard;
    }
    float edge = 1.0 - smoothstep(dissolve_amount, dissolve_amount + edge_size, n);
    COLOR = vec4(mix(tex.rgb, burn_color.rgb, edge), tex.a);
}
