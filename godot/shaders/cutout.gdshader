// Every cut-out piece of the paper theatre: people, bottles, scenery.
//  boil   the line trembles, as if the same block had been cut three times and shown in turn (7 a second)
//  life   how much of that there is: 1 awake, about 0.3 drowsy, 0 asleep for good. Print is always 0.
//  halo   a rim of bare paper round the piece, so that it stands clear of what's behind it
//  tone   how black the ink is: 1 near, 0.7 in the middle of the room, 0.36 across the street
shader_type canvas_item;
render_mode blend_mix;
group_uniforms piece;
instance uniform float life = 1.0;
instance uniform float tone = 1.0;
instance uniform float halo = 0.0;          // in design pixels
instance uniform float px = 0.4;            // design pixels per texel: Size.X / Texture.GetWidth()
group_uniforms shared;
uniform float amp = 0.9;                    // design pixels
uniform float fps = 7.0;
uniform sampler2D wob : repeat_enable, filter_linear;   // assets/art/fx/wobble.png, 128 x 128, two channels
uniform vec3 paper : source_color = vec3(0.937, 0.925, 0.894);
varying float seed;
void vertex() { seed = fract(dot(MODEL_MATRIX[3].xy, vec2(0.0131, 0.0717))); }
void fragment() {
	vec2 t = TEXTURE_PIXEL_SIZE / px;       // one design pixel, in UV
	float f = mod(floor(TIME * fps + seed * 3.0), 3.0);
	vec2 w = texture(wob, UV / t / 128.0 / 1.4 + vec2(f * 0.37 + seed, f * 0.61)).rg - 0.5;
	vec2 uv = UV + w * 2.0 * amp * life * t;
	vec4 c = texture(TEXTURE, uv);
	if (halo > 0.0) {
		vec2 h = t * halo; vec2 k = h * 0.707;
		float a = max(max(max(texture(TEXTURE, uv + vec2(h.x, 0.0)).a, texture(TEXTURE, uv - vec2(h.x, 0.0)).a), max(texture(TEXTURE, uv + vec2(0.0, h.y)).a, texture(TEXTURE, uv - vec2(0.0, h.y)).a)),
			max(max(texture(TEXTURE, uv + k).a, texture(TEXTURE, uv - k).a), max(texture(TEXTURE, uv + vec2(k.x, -k.y)).a, texture(TEXTURE, uv + vec2(-k.x, k.y)).a)));
		c = vec4(mix(paper, c.rgb, c.a), max(a, c.a));
	}
	c.rgb = mix(paper, c.rgb, tone);
	COLOR = c;                              // (COLOR.a as it comes in is the texture's own; modulate is put on after)
}
