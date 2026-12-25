// A black table with one lamp on it: what can be seen of the wood is what the lamp falls on. The grain is cut white, and breaks up as the
// light goes; round the lamp there are rings, ruled by an engraver, that draw in as the oil does. Words are printed over it in paper.
shader_type canvas_item;
render_mode unshaded;
uniform sampler2D grain : filter_linear_mipmap;
uniform sampler2D wob : repeat_enable, filter_linear;
uniform vec2 lamp = vec2(742.0, 600.0);
uniform float reach = 900.0;
uniform float flicker = 1.0;
uniform vec2 size = vec2(1280.0, 744.0);
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform vec3 paper : source_color = vec3(0.937, 0.925, 0.894);
void fragment() {
	vec2 p = UV * size;
	float f = 1.0 + flicker * 0.035 * (texture(wob, vec2(floor(TIME * 8.0) * 0.137, 0.5)).r - 0.5) * 2.0;
	float r = length((p - lamp) * vec2(1.0, 1.3)) / (reach * f);
	float lit = 1.0 - smoothstep(0.06, 1.0, r);
	float n = texture(wob, p / vec2(210.0, 90.0)).g;
	float g = texture(grain, UV).a * smoothstep(0.0, 0.22, lit * 1.15 - n * 0.55);
	float w = lit * lit * 0.34;
	float x = abs(fract(r * reach / 10.0 + (texture(wob, p / 700.0).r - 0.5) * 0.8) - 0.5) * 2.0;
	float aa = fwidth(r * reach / 10.0) * 2.0;
	float ring = (1.0 - smoothstep(w - aa, w + aa, x)) * step(0.02, w);
	COLOR = vec4(mix(ink, paper, max(g * 0.34, ring * 0.30 * lit)), 1.0);
}
