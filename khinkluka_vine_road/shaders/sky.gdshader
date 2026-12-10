shader_type canvas_item;

uniform vec4 top_color : source_color = vec4(0.42, 0.16, 0.48, 1.0);
uniform vec4 mid_color : source_color = vec4(0.7, 0.4, 0.6, 1.0);
uniform float mid_pos : hint_range(0.05, 0.95) = 0.5;
uniform vec4 bottom_color : source_color = vec4(1.0, 0.7, 0.81, 1.0);
uniform vec4 sun_color : source_color = vec4(1.0, 0.84, 0.91, 1.0);
uniform vec2 sun_pos = vec2(0.72, 0.6);
uniform float sun_size = 0.08;
uniform float star_amount : hint_range(0.0, 1.0) = 0.0;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

void fragment() {
	float y = UV.y;
	vec3 base = y < mid_pos
		? mix(top_color.rgb, mid_color.rgb, y / mid_pos)
		: mix(mid_color.rgb, bottom_color.rgb, (y - mid_pos) / (1.0 - mid_pos));
	vec2 d = (UV - sun_pos) * vec2(1.78, 1.0);
	float dist = length(d);
	float glow = smoothstep(sun_size * 4.0, 0.0, dist) * 0.45;
	float disc = smoothstep(sun_size, sun_size * 0.85, dist);
	float shimmer = 0.03 * sin(TIME * 0.7 + UV.x * 8.0);
	vec3 col = base + sun_color.rgb * glow + sun_color.rgb * disc + shimmer;

	// twinkling stars (upper sky only)
	vec2 g = UV * vec2(96.0, 54.0);
	vec2 id = floor(g);
	vec2 f = fract(g);
	float h = hash21(id);
	vec2 pos = vec2(hash21(id + 1.7), hash21(id + 9.1)) * 0.6 + 0.2;
	float sd = length(f - pos);
	float present = step(1.0 - 0.06 * star_amount, h);
	float size = 0.10 + 0.14 * hash21(id + 4.4);
	float tw = 0.6 + 0.4 * sin(TIME * (1.5 + 3.0 * hash21(id + 2.2)) + h * 40.0);
	float star = smoothstep(size, 0.0, sd) * present * tw;
	float mask = smoothstep(0.62, 0.12, y);
	col += vec3(1.0, 0.96, 0.9) * star * mask * 1.2;

	COLOR = vec4(col, 1.0);
}
