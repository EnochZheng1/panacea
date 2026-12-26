// A black table with one lamp on it: what can be seen of the wood is what the lamp falls on. The grain is cut white, and breaks up as the
// light goes; round the lamp there are rings, ruled by an engraver, that draw in as the oil does, and go in and out a little with the flame.
// Whatever flies about the lamp is in its light. Words are printed over it in paper, on a dark of their own, and keep still.
shader_type canvas_item;
render_mode unshaded;
uniform sampler2D grain : filter_linear_mipmap;
uniform sampler2D wob : repeat_enable, filter_linear;
uniform vec2 lamp = vec2(742.0, 640.0);
uniform float reach = 900.0;
uniform float flicker = 1.0;
uniform vec4 moth = vec4(-9999.0, 0.0, 1.0, 1.0); // its shadow: where, how large, and how far the wings are open
uniform vec2 size = vec2(1280.0, 744.0);
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform vec3 paper : source_color = vec3(0.937, 0.925, 0.894);
void fragment() {
	vec2 p = UV * size;
	// the flame draws, a breath at a time, and now and then it catches (on eights: it's cut, and not poured)
	float t = floor(TIME * 8.0) / 8.0;
	float f = 1.0 + flicker * (0.016 * sin(t * 2.3) + 0.007 * sin(t * 5.3 + 1.7) + 0.006 * (texture(wob, vec2(t * 1.1, 0.5)).r - 0.5));
	// (the rings go in and out: the wood's wood, and stays where it is)
	float o = length((p - lamp) * vec2(1.0, 1.3)) / reach, r = o / f;
	float lit = 1.0 - smoothstep(0.06, 1.0, o);
	float n = texture(wob, p / vec2(210.0, 90.0)).g;
	float g = texture(grain, UV).a * smoothstep(0.0, 0.22, lit * 1.15 - n * 0.55);
	float w = lit * lit * 0.34;
	float x = abs(fract(r * reach / 10.0 + (texture(wob, p / 700.0).r - 0.5) * 0.8) - 0.5) * 2.0;
	float aa = fwidth(r * reach / 10.0) * 2.0;
	float ring = (1.0 - smoothstep(w - aa, w + aa, x)) * step(0.02, w);
	// two wings, and what's between them
	vec2 q = (p - moth.xy) / moth.z;
	float wing = length(vec2((abs(q.x) - 0.52 * moth.w) / (0.56 * moth.w + 0.05), (q.y + abs(q.x) * 0.28) / 0.62));
	float dark = 1.0 - 0.9 * (1.0 - smoothstep(0.86, 1.04, min(wing, length(q / vec2(0.16, 0.8)))));
	COLOR = vec4(mix(ink, paper, max(g * 0.34, ring * 0.34 * lit) * dark), 1.0);
}
