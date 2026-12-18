"""
Generates the textures for the open lower-leg wound of P02 (pure Python, no packages):

    python make_wound_textures.py ../../Assets/MciTriage/Art/Props/OpenFracture

- Wound_albedo.png  (RGBA) - torn wound with dark clotted blood, fresh blood, raw edge, bruising, blood running down
- Wound_normal.png         - depth of the wound and raised edge (tangent-space normal map)
- BloodPool_albedo.png (RGBA) - irregular puddle with drops

Texture space of the wound: the square covers WOUND_PATCH metres of skin, the bone leaves the skin at
(0.5, WOUND_CENTER_V), +V is "up" (away from the ground), so the blood runs towards -V.
Keep WOUND_PATCH / WOUND_CENTER_V in sync with PatientModelSetup.cs.
"""
import math
import os
import struct
import sys
import zlib

SIZE = 512
WOUND_PATCH = 0.16       # m of skin covered by the texture
WOUND_CENTER_V = 0.62
HALF_W = 0.026           # m, half width of the opening
HALF_H = 0.040           # m, half length of the opening (along the shin)


# ------------------------------------------------------------------ noise

def _hash(ix, iy, seed):
    h = (ix * 374761393 + iy * 668265263 + seed * 2147483647) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0


def noise(x, y, seed=0):
    ix, iy = math.floor(x), math.floor(y)
    fx, fy = x - ix, y - iy
    sx, sy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = _hash(ix, iy, seed)
    b = _hash(ix + 1, iy, seed)
    c = _hash(ix, iy + 1, seed)
    d = _hash(ix + 1, iy + 1, seed)
    return (a + (b - a) * sx) + ((c + (d - c) * sx) - (a + (b - a) * sx)) * sy


def fbm(x, y, octaves=4, seed=0):
    total, amp, norm = 0.0, 0.5, 0.0
    for o in range(octaves):
        total += noise(x, y, seed + o * 17) * amp
        norm += amp
        x, y, amp = x * 2.03, y * 2.03, amp * 0.5
    return total / norm


def smooth(e0, e1, x):
    t = min(1.0, max(0.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return [a[i] + (b[i] - a[i]) * t for i in range(len(a))]


# ------------------------------------------------------------------ png

def write_png(path, pixels, channels):
    rows = b"".join(b"\x00" + bytes(row) for row in pixels)
    colour_type = 6 if channels == 4 else 2

    def chunk(tag, data):
        c = struct.pack(">I", len(data)) + tag + data
        return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", SIZE, SIZE, 8, colour_type, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(rows, 9)))
        f.write(chunk(b"IEND", b""))


def to_byte(x):
    return max(0, min(255, int(round(x * 255))))


# ------------------------------------------------------------------ wound

STREAKS = [  # (x offset in half-widths, length m, start width m, wobble phase)
    (-0.55, 0.045, 0.0045, 0.3),
    (-0.10, 0.062, 0.0060, 1.7),
    (0.30, 0.038, 0.0040, 2.9),
    (0.62, 0.052, 0.0035, 4.1),
]


def wound_pixel(u, v):
    """Returns (rgb, alpha, height) for texture coordinates u, v."""
    x = (u - 0.5) * WOUND_PATCH            # metres
    y = (v - WOUND_CENTER_V) * WOUND_PATCH
    theta = math.atan2(y / HALF_H, x / HALF_W)
    c, s_ = math.cos(theta), math.sin(theta)  # periodic in theta: no seam at +-180 degrees
    rim = 1.0 + 0.42 * (fbm(c * 1.6 + 7, s_ * 1.6 + 7, 3, 1) - 0.5) + 0.12 * (fbm(c * 6 + 20, s_ * 6 + 20, 2, 2) - 0.5)
    d = math.hypot(x / HALF_W, y / HALF_H) / rim
    grain = fbm(u * 38, v * 38, 4, 3)
    blotch = fbm(u * 9, v * 9, 3, 4)

    rgb, alpha, h = [0, 0, 0], 0.0, 0.0
    if d < 1.0:
        # Opening: dark, clotted towards the depth, some fresh blood and a little exposed tissue at the edge.
        t = 1 - d
        rgb = mix([0.46, 0.05, 0.04], [0.09, 0.01, 0.01], t ** 0.6)
        rgb = mix(rgb, [0.60, 0.06, 0.05], smooth(0.6, 0.78, grain) * 0.45)
        if d > 0.8:
            rgb = mix(rgb, [0.78, 0.55, 0.40], smooth(0.62, 0.74, blotch) * smooth(0.8, 0.95, d) * 0.35)
        alpha = 1.0
        h = -0.9 * (t ** 0.7) + 0.2 * (grain - 0.5)
    elif d < 1.12:
        # Torn, raw skin edge, slightly raised, crusted with blood.
        e = (d - 1.0) / 0.12
        rgb = mix([0.52, 0.12, 0.10], [0.68, 0.36, 0.30], e)
        rgb = mix(rgb, [0.30, 0.03, 0.03], smooth(0.58, 0.7, grain) * 0.6)
        alpha = 1.0 - 0.4 * smooth(0.6, 1.0, e)
        h = 0.35 * math.sin(e * math.pi)
    else:
        # Reddish bruising and a few smears of blood close around the wound, fading out quickly.
        fade = 1 - smooth(1.12, 1.55 + 0.2 * blotch, d)
        smear = smooth(0.56, 0.64, blotch) * smooth(1.8, 1.15, d)
        rgb = mix([0.42, 0.12, 0.14], [0.34, 0.03, 0.03], smear)
        alpha = max(fade * (0.22 + 0.12 * grain), smear * 0.8)

    # Blood running down from the lower edge: thin, slightly wavy, tapering, fading at the end.
    for k, length, width, phase in STREAKS:
        x0 = k * HALF_W
        y0 = -HALF_H * 0.7
        s = (y0 - y) / length
        if s < 0 or s > 1:
            continue
        cx = x0 * (1 - 0.15 * s) + 0.0012 * math.sin(s * 6 + phase)
        w = width * 0.55 * (1 - 0.6 * s) * (0.85 + 0.3 * noise(s * 10, phase, 6))
        dist = abs(x - cx)
        if dist < w:
            a = 0.9 * smooth(w, w * 0.5, dist) * (1 - smooth(0.75, 1.0, s))
            if d >= 1.0:
                rgb = mix(rgb, [0.38, 0.02, 0.02], a)
                alpha = max(alpha, a)
                h = max(h, 0.1 * a)
    # Fully transparent border so the clamped texture does not smear.
    border = min(u, v, 1 - u, 1 - v)
    alpha *= smooth(0.0, 0.03, border)
    return rgb, alpha, h


def make_wound(out_dir):
    heights = [[0.0] * SIZE for _ in range(SIZE)]
    albedo = []
    for j in range(SIZE):
        v = 1 - (j + 0.5) / SIZE  # PNG rows go top to bottom
        row = []
        for i in range(SIZE):
            u = (i + 0.5) / SIZE
            rgb, a, h = wound_pixel(u, v)
            heights[j][i] = h
            row += [to_byte(rgb[0]), to_byte(rgb[1]), to_byte(rgb[2]), to_byte(a)]
        albedo.append(row)
    write_png(os.path.join(out_dir, "Wound_albedo.png"), albedo, 4)

    strength = 6.0
    normal = []
    for j in range(SIZE):
        row = []
        for i in range(SIZE):
            dx = heights[j][min(SIZE - 1, i + 1)] - heights[j][max(0, i - 1)]
            dy = heights[max(0, j - 1)][i] - heights[min(SIZE - 1, j + 1)][i]  # +V is up
            nx, ny, nz = -dx * strength, -dy * strength, 1.0
            ln = math.sqrt(nx * nx + ny * ny + nz * nz)
            row += [to_byte(nx / ln * 0.5 + 0.5), to_byte(ny / ln * 0.5 + 0.5), to_byte(nz / ln * 0.5 + 0.5)]
        normal.append(row)
    write_png(os.path.join(out_dir, "Wound_normal.png"), normal, 3)


# ------------------------------------------------------------------ blood pool

def make_pool(out_dir):
    drops = [(0.83, 0.62, 0.035), (0.18, 0.30, 0.025), (0.74, 0.20, 0.02), (0.88, 0.45, 0.015)]
    rows = []
    for j in range(SIZE):
        v = 1 - (j + 0.5) / SIZE
        row = []
        for i in range(SIZE):
            u = (i + 0.5) / SIZE
            x, y = (u - 0.47) / 0.34, (v - 0.5) / 0.30
            theta = math.atan2(y, x)
            rim = 1.0 + 0.45 * (fbm(math.cos(theta) * 1.4 + 3, math.sin(theta) * 1.4 + 3, 4, 11) - 0.5)
            d = math.hypot(x, y) / rim
            inside = smooth(1.0, 0.93, d)
            for dx, dy, r in drops:
                inside = max(inside, smooth(r, r * 0.8, math.hypot(u - dx, v - dy)))
            g = fbm(u * 20, v * 20, 3, 12)
            rgb = mix([0.36, 0.02, 0.02], [0.20, 0.01, 0.01], smooth(0.7, 1.0, d) * 0.8 + 0.2 * g)
            a = inside * 0.96 * smooth(0.0, 0.03, min(u, v, 1 - u, 1 - v))
            row += [to_byte(rgb[0]), to_byte(rgb[1]), to_byte(rgb[2]), to_byte(a)]
        rows.append(row)
    write_png(os.path.join(out_dir, "BloodPool_albedo.png"), rows, 4)


if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    make_wound(out)
    make_pool(out)
    print("written to", out)
