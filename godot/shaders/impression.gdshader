// The way one screen becomes the next: a roller goes across, and what's behind it has been printed again.
// Put on a full-size ColorRect over the new screen, or on the old screen's own CanvasGroup with keep = true.
shader_type canvas_item;
uniform float at : hint_range(-0.2, 1.2) = 0.0;   // tweened from -0.1 to 1.1
uniform vec2 dir = vec2(1.0, 0.0);
uniform float band = 0.06;
uniform vec3 paper : source_color = vec3(0.937, 0.925, 0.894);
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform sampler2D wob : repeat_enable, filter_linear;
void fragment() {
	float x = dot(UV, dir) + (texture(wob, UV * vec2(2.0, 5.0)).r - 0.5) * 0.006;
	float d = x - at;
	vec4 c = vec4(paper, 1.0);                                                         // not reached: bare paper
	if (d < 0.0) c = vec4(ink, 0.0);                                                   // been over: printed
	if (abs(d) < band) c = vec4(mix(ink, vec3(0.3), 0.5 * (0.5 + 0.5 * cos(d / band * 3.1416))), 1.0);   // the roller
	if (d < -band && d > -band * 2.2) c = vec4(ink, 0.12 * (1.0 - (-d - band) / (band * 1.2)));          // still wet
	COLOR = c;
}
