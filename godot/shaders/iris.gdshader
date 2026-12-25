// The ink closes round a place, to a hole that's been cut with a pair of scissors; or opens from it.
shader_type canvas_item;
render_mode unshaded;
uniform vec2 at = vec2(640.0, 400.0);
uniform float hole = 2000.0;
uniform vec2 size = vec2(1280.0, 800.0);
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform sampler2D wob : repeat_enable, filter_linear;
void fragment() {
	vec2 q = UV * size - at;
	float a = atan(q.y, q.x) / 6.2831853;
	float r = length(q) + (texture(wob, vec2(a * 2.0, 0.37)).r - 0.5) * min(hole * 0.12, 22.0);
	COLOR = vec4(ink, smoothstep(hole - 1.0, hole + 1.0, r) * step(0.5, hole) + step(hole, 0.5));
}
