// The lamplight on a page that's lying in its frame: engraved, as in shaders/lamplight.gdshader, and dark only at the far corners of it. It draws
// back from every word that's there to be read (the holes), and it never comes nearer to one than it is now.
shader_type canvas_item;
render_mode blend_mix, unshaded;
uniform vec2 size = vec2(760.0, 720.0);
uniform float dark = 0.36;
uniform vec4 lamps[3];                                 // x, y, reach, strength
uniform vec4 holes[10];                                // left, top, right, bottom; nothing if it has no width
uniform float soft = 40.0;                             // how far from a word it begins
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform sampler2D wob : repeat_enable, filter_linear;
float rule(vec2 p, vec2 n, float pitch, float d) {
	float w = texture(wob, p / 900.0).r - 0.5;
	float x = abs(fract(dot(p, n) / pitch + w * 1.5) - 0.5) * 2.0;
	float cut = d + (texture(wob, p / vec2(150.0, 60.0)).g - 0.5) * 0.5 * smoothstep(0.0, 0.5, d);
	float aa = fwidth(dot(p, n) / pitch) * 2.0;
	return (1.0 - smoothstep(cut - aa, cut + aa, x)) * step(0.02, d);
}
void fragment() {
	vec2 p = UV * size;
	float lit = 0.0;
	for (int i = 0; i < 3; i++) {
		if (lamps[i].w == 0.0) continue;
		lit += lamps[i].w * (1.0 - smoothstep(0.3, 1.0, length((p - lamps[i].xy) * vec2(1.0, 0.92)) / lamps[i].z));
	}
	float d = clamp(dark * (1.0 - lit), 0.0, 1.0);
	for (int i = 0; i < 10; i++) {
		if (holes[i].z <= holes[i].x) continue;
		vec2 a = max(holes[i].xy - p, p - holes[i].zw);
		float away = length(max(a, vec2(0.0)));
		d *= smoothstep(3.0, soft, away);
	}
	float a = rule(p, vec2(-0.42, 0.907), 5.2, min(d * 1.15, 0.9));
	COLOR = vec4(ink, a * 0.8 * smoothstep(0.02, 0.2, d));
}
