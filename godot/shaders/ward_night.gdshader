// The dark over the map: ruled lines that swell till they meet, and go thin round a lamp. What's under a lamp is as it was by day.
shader_type canvas_item;
render_mode blend_mix, unshaded;
uniform float dark : hint_range(0.0, 1.0) = 0.0;
uniform vec4 lamps[11];                                // x, y, radius, strength
uniform vec2 size = vec2(792.0, 718.0);
uniform float flicker = 1.0;
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform sampler2D wob : repeat_enable, filter_linear;
float rule(vec2 p, vec2 n, float pitch, float d) {
	float w = texture(wob, p / 900.0).r - 0.5;
	float x = abs(fract(dot(p, n) / pitch + w * 1.5) - 0.5) * 2.0;
	float cut = d + (texture(wob, p / vec2(150.0, 60.0)).g - 0.5) * 0.4 * smoothstep(0.0, 0.5, d) * (1.0 - smoothstep(0.8, 1.0, d));
	float aa = fwidth(dot(p, n) / pitch) * 2.0;
	return (1.0 - smoothstep(cut - aa, cut + aa, x)) * step(0.02, d);
}
void fragment() {
	vec2 p = UV * size;
	float beat = floor(TIME * 8.0);
	float lit = 0.0;
	for (int i = 0; i < 11; i++) {
		if (lamps[i].w == 0.0) continue;
		float f = 1.0 + flicker * 0.06 * (texture(wob, vec2(beat * 0.137 + float(i) * 0.31, 0.5)).r - 0.5) * 2.0;
		float r = length((p - lamps[i].xy) * vec2(1.0, 1.15)) / (lamps[i].z * f);
		lit += lamps[i].w * (1.0 - smoothstep(0.3, 1.0, r));
	}
	float d = clamp(dark * (1.0 - lit), 0.0, 1.0);
	float a = rule(p, vec2(-0.42, 0.907), 4.4, min(d * 1.15, 1.06));
	a = max(a, rule(p, vec2(0.62, 0.785), 4.4, smoothstep(0.5, 1.0, d) * 0.9));
	COLOR = vec4(ink, a * mix(0.2, 0.86, smoothstep(0.03, 0.5, d)));
}
