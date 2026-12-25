shader_type canvas_item;
// Somebody cut out of paper. The line is cut again a few times a second by a hand that isn't quite steady, for as long as
// they're awake; there's a rim of bare paper where the scissors went round; and whoever is farther off is printed paler.
// The figure is drawn twice in one go: first the rim of every piece (drawn in black: see Puppet._Draw), and then the pieces.
uniform float life = 1.0;           // 1 awake, about 0.3 drowsy, 0 asleep for good; 1.6 is coca
uniform float tone : hint_range(0.0, 1.0) = 1.0;
uniform float amount = 1.1;         // texels
uniform float rate = 7.0;           // cuts a second (0: it keeps still)
uniform float halo = 0.0;           // texels
uniform vec4 paper : source_color = vec4(0.937, 0.925, 0.894, 1.0);
uniform float seed = 0.0;
// (in the fragment, COLOR has the texture in it already)
varying vec4 tint;
void vertex() { tint = COLOR; }

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec2 at = UV / TEXTURE_PIXEL_SIZE;
	float cut = mod(floor(TIME * rate + seed * 3.0), 3.0);
	vec2 off = vec2(noise(at * 0.045 + cut * 7.3 + seed * 9.0), noise(at * 0.045 + 40.0 - cut * 5.1)) - 0.5;
	vec2 uv = UV + off * 2.0 * amount * life * step(0.01, rate) * TEXTURE_PIXEL_SIZE;
	if (tint.r < 0.5) {
		vec2 h = halo * TEXTURE_PIXEL_SIZE, k = h * 0.707;
		float a = max(max(max(texture(TEXTURE, uv + vec2(h.x, 0.0)).a, texture(TEXTURE, uv - vec2(h.x, 0.0)).a), max(texture(TEXTURE, uv + vec2(0.0, h.y)).a, texture(TEXTURE, uv - vec2(0.0, h.y)).a)),
			max(max(texture(TEXTURE, uv + k).a, texture(TEXTURE, uv - k).a), max(texture(TEXTURE, uv + vec2(k.x, -k.y)).a, texture(TEXTURE, uv + vec2(-k.x, k.y)).a)));
		COLOR = vec4(paper.rgb, max(a, texture(TEXTURE, uv).a) * tint.a);
	} else {
		vec4 c = texture(TEXTURE, uv);
		c.rgb = mix(paper.rgb, c.rgb, tone);
		COLOR = c * tint;
	}
}
