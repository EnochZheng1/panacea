// What's in the measuring glass, or a bottle: up to six pours in layers that swirl together and settle, with a
// surface that slops. Drawn on a ColorRect the size of the inside of the glass.
shader_type canvas_item;
uniform float level = 0.0;                   // 0 .. 1, tweened
uniform float water = 1.0;                   // up to here with water over it, 0 for none
uniform vec4 pours[6];                       // x: top of this layer (0..1 from the foot), y: tone 0..1, z: 1 if it's opium or coca
uniform float stir = 0.0;                    // 1 while something is going in, falling back to 0
uniform float tilt = 0.0;                    // the slop: set from a damped spring
uniform vec3 green : source_color = vec3(0.137, 0.659, 0.384);
uniform vec3 paper : source_color = vec3(0.937, 0.925, 0.894);
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
uniform vec2 size = vec2(140.0, 470.0);
uniform sampler2D wob : repeat_enable, filter_linear;
void fragment() {
	float t = floor(TIME * 12.0) / 12.0;
	vec2 p = vec2(UV.x, 1.0 - UV.y);
	float n = texture(wob, vec2(UV.x * 0.5, UV.y * 1.6) + vec2(t * 0.05, t * 0.21)).r - 0.5;
	float y = p.y + n * 0.20 * stir;
	float top = max(level, water) + tilt * (UV.x - 0.5) * 0.09 + sin(UV.x * 9.0 + t * 7.0) * 0.004 * (stir + abs(tilt));
	if (p.y > top) { COLOR = vec4(0.0); }
	else {
		vec3 c = mix(paper, green, 0.14); float strong = 0.0; float lower = 0.0;
		for (int i = 0; i < 6; i++) {
			if (pours[i].x <= lower) break;
			if (y >= lower && y < pours[i].x) { c = mix(paper, green, pours[i].y); strong = pours[i].z; }
			lower = pours[i].x;
		}
		// the strong ones are gouged darker, in upright strokes
		float g = abs(fract((UV.x * size.x + n * 6.0) / 6.0) - 0.5) * 2.0;
		c = mix(c, ink, strong * (1.0 - smoothstep(0.42, 0.58, g)) * 0.62);
		c = mix(c, ink, (1.0 - smoothstep(0.0, 3.0 / size.y, abs(p.y - top))) * 0.85);
		c = mix(c, paper, (1.0 - smoothstep(0.03, 0.05, abs(UV.x - 0.12))) * 0.55);     // the light down the side of the glass
		COLOR = vec4(c, 1.0);
	}
}
