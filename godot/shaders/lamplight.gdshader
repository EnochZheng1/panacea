// Darkness, engraved: over the whole room, ruled lines that swell where there's no light and thin out to
// nothing round a lamp, the stove or the window. A ColorRect over the room, and a second inside the window's
// clip for the street; whoever is at the counter stands in front of the first one. No reading of the screen.
shader_type canvas_item;
render_mode blend_mix, unshaded;
uniform float dark : hint_range(0.0, 1.0) = 0.0;       // the room
uniform vec4 pane = vec4(0.0);                         // the glass, left top right bottom: it has a darkness of its own
uniform vec4 pane2 = vec4(0.0);                        // and the glass in the door
uniform vec4 lamps[6];                                 // x, y, radius, strength
uniform float beam = 0.0;                              // daylight from the window, across the floor and the wall
uniform float flicker = 1.0;                           // 0 for less motion
uniform vec2 size = vec2(1280.0, 800.0);
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform sampler2D wob : repeat_enable, filter_linear;
float inside(vec2 p, vec4 r) { vec2 a = step(r.xy, p) * step(p, r.zw); return a.x * a.y; }
float rule(vec2 p, vec2 n, float pitch, float d) {
	float w = texture(wob, p / 900.0).r - 0.5;
	float x = abs(fract(dot(p, n) / pitch + w * 1.5) - 0.5) * 2.0;       // 0 on the line, 1 between two
	float cut = d + (texture(wob, p / vec2(150.0, 60.0)).g - 0.5) * 0.5 * smoothstep(0.0, 0.5, d);
	float aa = fwidth(dot(p, n) / pitch) * 2.0;
	return (1.0 - smoothstep(cut - aa, cut + aa, x)) * step(0.02, d);
}
void fragment() {
	vec2 p = UV * size;
	float step_t = floor(TIME * 8.0);
	float d = dark * (1.0 - max(inside(p, pane), inside(p, pane2)));
	float lit = 0.0;
	for (int i = 0; i < 6; i++) {
		if (lamps[i].w == 0.0) continue;
		float f = 1.0 + flicker * 0.05 * (texture(wob, vec2(step_t * 0.137 + float(i) * 0.31, 0.5)).r - 0.5) * 2.0;
		float r = length((p - lamps[i].xy) * vec2(1.0, 1.12)) / (lamps[i].z * f);
		lit += lamps[i].w * (1.0 - smoothstep(0.25, 1.0, r));
	}
	// daylight falls in from the window, down and to the right
	vec2 q = p - vec2((p.y - 82.0) * 0.55, 0.0);
	lit += beam * smoothstep(20.0, 90.0, q.x) * (1.0 - smoothstep(330.0, 470.0, q.x)) * step(420.0, p.y);
	d = clamp(d * (1.0 - lit), 0.0, 1.0);
	float a = rule(p, vec2(-0.42, 0.907), 5.2, min(d * 1.15, 0.9));
	a = max(a, rule(p, vec2(0.62, 0.785), 5.2, smoothstep(0.45, 1.0, d) * 0.8));
	// by day it's only a breath of it: the lines go pale before they can go any thinner
	COLOR = vec4(ink, a * 0.92 * mix(0.16, 1.0, smoothstep(0.03, 0.24, d)));
}
