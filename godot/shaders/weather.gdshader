// What's coming down, or blowing past, on the other side of the glass. A ColorRect the size of the window.
shader_type canvas_item;
uniform int kind = 0;               // 0 nothing, 1 snow, 2 rain, 3 fog
uniform float much = 0.5;
uniform float wind = 0.2;           // -1 .. 1
uniform vec2 size = vec2(384.0, 336.0);
uniform vec3 paper : source_color = vec3(0.976, 0.968, 0.945);
uniform vec3 ink : source_color = vec3(0.42, 0.41, 0.40);
uniform float fps = 12.0;
uniform sampler2D wob : repeat_enable, filter_linear;
float hash(vec2 p) { vec3 p3 = fract(vec3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return fract((p3.x + p3.y) * p3.z); }
void fragment() {
	vec2 p = UV * size; float t = floor(TIME * fps) / fps;
	vec4 c = vec4(0.0);
	if (kind == 1) {
		for (int i = 0; i < 3; i++) {
			float s = 34.0 - float(i) * 8.0; float v = 46.0 - float(i) * 11.0;
			vec2 q = p + vec2(-wind * v * t + sin(t * 0.9 + float(i) * 2.0 + p.y * 0.02) * 5.0, -v * t);
			vec2 g = floor(q / s); vec2 f = fract(q / s) - 0.5;
			vec2 o = vec2(hash(g + float(i) * 7.0), hash(g + 3.7 + float(i))) - 0.5;
			float on = step(hash(g + 11.0 + float(i)), much);
			float r = (3.1 - float(i) * 0.7) / s;
			float d = length(f - o * 0.7);
			float rim = on * (1.0 - smoothstep(r * 1.25, r * 1.5, d)); float fl = on * (1.0 - smoothstep(r * 0.8, r, d));
			c = mix(c, vec4(ink, 1.0), rim * (1.0 - fl)); c = mix(c, vec4(paper, 1.0), fl);
		}
	} else if (kind == 2) {
		for (int i = 0; i < 2; i++) {
			float s = 13.0 + float(i) * 6.0; float v = 620.0 - float(i) * 160.0;
			vec2 q = vec2(p.x + p.y * wind * 0.5, p.y - v * t);
			vec2 g = vec2(floor(q.x / s), 0.0); float y = q.y / 90.0 + hash(g + float(i)) * 9.0;
			float on = step(hash(vec2(g.x, floor(y)) + float(i) * 5.0), much);
			float l = on * step(fract(y), 0.32) * (1.0 - smoothstep(0.5, 1.1, abs(fract(q.x / s) * s - s * 0.5)));
			c = mix(c, vec4(ink, 0.9), l);
		}
	} else if (kind == 3) {
		float n = texture(wob, p / 500.0 + vec2(t * 0.012, 0.0)).r * 0.6 + texture(wob, p / 210.0 - vec2(t * 0.02, 0.0)).g * 0.4;
		float band = step(0.5, fract(p.y / 5.0 + n * 0.8));
		c = vec4(paper, clamp(much * smoothstep(0.35, 0.62, n + UV.y * 0.25) * (0.65 + 0.35 * band), 0.0, 1.0));
	}
	COLOR = c;
}
