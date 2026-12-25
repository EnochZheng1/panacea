// The composing room's table, at night: black, with the gaslight cut into it in white lines, thicker where it's brighter.
shader_type canvas_item;
render_mode blend_mix, unshaded;
uniform vec2 size = vec2(1280.0, 744.0);
uniform vec2 lamp = vec2(824.0, 150.0);
uniform vec2 reach = vec2(520.0, 560.0);
uniform float flicker = 1.0;                           // 0 for less motion
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform vec3 paper : source_color = vec3(0.937, 0.925, 0.894);
uniform sampler2D wob : repeat_enable, filter_linear;
void fragment() {
	vec2 p = UV * size;
	float f = 1.0 + flicker * 0.05 * sin(TIME * 1.35) + flicker * 0.14 * (texture(wob, vec2(floor(TIME * 8.0) * 0.137, 0.5)).r - 0.5) * 2.0;
	float l = 1.0 - smoothstep(0.05, 1.0, length((p - lamp) / (reach * f)));
	float w = texture(wob, p / 900.0).r - 0.5;
	float x = abs(fract(dot(p, vec2(-0.42, 0.907)) / 5.2 + w * 1.5) - 0.5) * 2.0;
	float cut = l * 0.62 + (texture(wob, p / vec2(150.0, 60.0)).g - 0.5) * 0.5 * smoothstep(0.0, 0.4, l);
	float aa = fwidth(dot(p, vec2(-0.42, 0.907)) / 5.2) * 2.0;
	float a = (1.0 - smoothstep(cut - aa, cut + aa, x)) * step(0.03, l);
	COLOR = vec4(mix(ink, paper, a * (0.18 + 0.5 * l)), 1.0);
}
