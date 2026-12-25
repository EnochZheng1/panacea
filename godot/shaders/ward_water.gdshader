// The two rivers, on the map of the round: the same short waves over and over, as an engraver does it, which run.
shader_type canvas_item;
render_mode unshaded;
uniform vec2 size = vec2(792.0, 718.0);
uniform vec3 paper : source_color = vec3(1.0, 0.996, 0.976);
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform float going = 1.0;
uniform sampler2D wob : repeat_enable, filter_linear;
float hash(vec2 p) { vec3 p3 = fract(vec3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return fract((p3.x + p3.y) * p3.z); }
void fragment() {
	vec2 p = UV * size;
	float t = floor(TIME * 6.0) / 6.0 * going;
	// one row runs the one way, and the next the other, slower
	float row = floor(p.y / 11.0);
	float way = mod(row, 2.0) < 0.5 ? 9.0 : -6.0;
	float x = p.x + hash(vec2(row, 3.0)) * 60.0 - way * t;
	float cell = floor(x / 58.0);
	float at = x - cell * 58.0;
	float here = hash(vec2(cell, row));
	float len = 11.0 * (1.0 + floor(here * 2.99));
	// it comes up, and goes down again
	float up = 0.6 + 0.4 * sin(t * 2.1 + here * 40.0);
	float y = p.y - (row + 0.5) * 11.0 - (hash(vec2(cell, row + 9.0)) - 0.5) * 4.0 + (texture(wob, p / 300.0).r - 0.5) * 3.0;
	float wave = (abs(fract(at / 11.0) - 0.5) * 2.0 - 0.5) * 6.0 * up;
	float d = abs(y - wave);
	float on = (1.0 - smoothstep(0.4, 1.2, d)) * step(0.0, at) * step(at, len) * step(0.18, here);
	COLOR = vec4(mix(paper, ink, on * 0.5), 1.0);
}
