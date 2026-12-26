shader_type canvas_item;
render_mode unshaded;
// Somebody going past the window, thrown on whatever's being read: all of them in one thickness, with a soft edge. (For a CanvasGroup.)
uniform sampler2D under : hint_screen_texture, repeat_disable, filter_linear;
uniform float thin : hint_range(0.0, 1.0) = 0.15;
uniform vec3 ink : source_color = vec3(0.078, 0.071, 0.071);
void fragment() {
	float a = 0.0;
	for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) a += textureLod(under, SCREEN_UV + vec2(float(i), float(j)) * 2.6 * SCREEN_PIXEL_SIZE, 0.0).a;
	COLOR = vec4(ink, a / 25.0 * thin);
}
