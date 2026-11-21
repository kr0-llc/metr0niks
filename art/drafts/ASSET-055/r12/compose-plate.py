# ASSET-055 r11 (r9b per scene: python3 compose-plate.py <scene> <empty.png>): drop an empty plate (Scenario or any edit of the canon) into the canon panel.
# usage: python3 compose-plate.py <empty.png|jpg>
# The input must be the same framing as art/ui/canon/drop-splash-<scene>-v1.jpeg (2752x1536, or any size of the same 1.79:1 aspect: it is resized).
# Only the white region of plate-erase-mask.png is taken from it (feathered 16 px); everything else is the canon pixel for pixel.
# Checks the alignment (phase correlation on 6 background patches outside the mask) and refuses a shift over 2 px.
# Writes game/<scene>/plate.png (2752x1536) and plate-check.jpg (canon | plate, the impact area at 100%).
import sys, numpy as np
S = sys.argv[1]
from PIL import Image
from scipy import ndimage as nd
ROOT = '../../../../'
C = Image.open(ROOT + f'art/ui/canon/drop-splash-{S}-v1.jpeg').convert('RGB'); W, H = C.size
E = Image.open(sys.argv[2]).convert('RGB')
if abs(E.width / E.height - W / H) > 0.01: sys.exit(f'aspect {E.width}x{E.height} does not match the canon {W}x{H}')
if E.size != (W, H): E = E.resize((W, H), Image.LANCZOS)
c = np.asarray(C).astype(np.float32); e = np.asarray(E).astype(np.float32)
M = np.asarray(Image.open(f'game/{S}/plate-erase-mask.png')) > 0
def pc(a, b):
    w = np.outer(np.hanning(a.shape[0]), np.hanning(a.shape[1])); A = np.fft.fft2((a - a.mean()) * w); B = np.fft.fft2((b - b.mean()) * w)
    r = np.fft.ifft2(A * np.conj(B) / (np.abs(A * np.conj(B)) + 1e-6)).real; i = np.unravel_index(r.argmax(), r.shape)
    return [v if v < s / 2 else v - s for v, s in zip(i, r.shape)]
shifts = [pc(c[y:y + 256, x:x + 256].mean(2), e[y:y + 256, x:x + 256].mean(2)) for x, y in [(250, 250), (250, 850), (1000, 200), (2250, 250), (2350, 850), (600, 1100)]]
print('shifts (dy, dx):', shifts)
if max(abs(v) for s in shifts for v in s) > 2: sys.exit('plate is not aligned with the canon (shift over 2 px): ask for an edit that keeps the framing')
w = nd.gaussian_filter(M.astype(np.float32), 8); w = np.maximum(w, M)[..., None]
out = (c * (1 - w) + e * w).clip(0, 255).astype(np.uint8)
Image.fromarray(out).save(f'game/{S}/plate.png', optimize=True)
outside = ~nd.binary_dilation(M, iterations=30)
print('outside the mask: max diff', int(np.abs(out.astype(int) - c.astype(int))[outside].max()), '(must be 0)')
box = (900, 450, 2450, 1330)
chk = Image.new('RGB', ((box[2] - box[0]) * 2, box[3] - box[1])); chk.paste(C.crop(box), (0, 0)); chk.paste(Image.fromarray(out).crop(box), (box[2] - box[0], 0)); chk.save(f'game/{S}/plate-check.jpg', quality=92)
print('wrote the plate and plate-check.jpg')
