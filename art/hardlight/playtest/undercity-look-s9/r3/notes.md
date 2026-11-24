# S9 round 3 (night with rain)
Figure faceless: blank white head with one eye (red almond, white iris, red pupil) in the State eye banner's language; no smile. Sunburst tips and the outline breathe slowly (vertex flag, alpha 0.72 to 1); core stays opaque so the depth prepass holds it. White parts get an extra glow (_WhiteBoost 1.2) but still grade to grey at night: the Volume grade, not the shader, is what holds them (S3's to tune, or give the figure a Volume-exempt white).
Exposed for S3: `UndercityLandmark.Enabled`, `LightPos` (672, 132, 262), `LightColor` (State red), `LightRange` 160; set at Mount, cleared when off.
Sky glow card not added: the ink pass paints sky over every pixel the depth prepass calls far, so a depth-less additive card over the sky would be painted out (the r2 finding); a depth-writing card would have hard edges. S3's glow belongs in its own pass.
Frames: avenue-up, C1-view, podium-100m, slum-street (still blocked by the street-end block).
