import os
from collections import deque
import numpy as np
from PIL import Image, ImageDraw

DESIGN_IMAGES = r"C:\Users\LENOVO\.gemini\antigravity\brain\fbb12e9b-3aad-4be1-bd33-aa62dc8f77bf\design_pack\images"
UNITY_SKILLS = r"D:\Dev\Projects\stickman-game\Assets\_Game\Art\UI\Skills"
UNITY_ITEMS = r"D:\Dev\Projects\stickman-game\Assets\_Game\Art\UI\Items"
PREVIEW_OUT = r"C:\Users\LENOVO\.gemini\antigravity\brain\fbb12e9b-3aad-4be1-bd33-aa62dc8f77bf\scratch\extracted_icons_preview.png"


def rounded_alpha_mask(size, radius):
    mask = Image.new("L", (size, size), 0)
    draw = ImageDraw.Draw(mask)
    draw.rounded_rectangle([0, 0, size - 1, size - 1], radius=radius, fill=255)
    return mask


def extract_skill_icons():
    src = Image.open(os.path.join(DESIGN_IMAGES, "task3_skill_icons_sheet.jpg")).convert("RGBA")
    boxes = [(69, 243), (275, 449), (481, 656), (688, 861), (894, 1068), (1100, 1274)]
    y0, y1 = 186, 360
    names = [
        "Icon_Skill_DashWind",
        "Icon_Skill_SlashFlurry",
        "Icon_Skill_FireBeam",
        "Icon_Skill_LightPillar",
        "Icon_Skill_VoidVortex",
        "Icon_Skill_WaterDome",
    ]
    out_paths = []
    inset = 18  # Strip metal riveted border cleanly
    mask = rounded_alpha_mask(256, 20)

    for (x0, x1), name in zip(boxes, names):
        crop = src.crop((x0 + inset, y0 + inset, x1 - inset, y1 - inset))
        resized = crop.resize((256, 256), Image.Resampling.LANCZOS)
        resized.putalpha(mask)
        dest = os.path.join(UNITY_SKILLS, f"{name}.png")
        resized.save(dest, "PNG")
        out_paths.append((name, dest))
    return out_paths


def flood_remove_bg(rgba_img, bg_ref_rgb, dist_thresh=30.0, feather=10.0):
    arr = np.array(rgba_img, dtype=np.float32)
    h, w, _ = arr.shape
    rgb = arr[:, :, :3]
    dist = np.linalg.norm(rgb - np.array(bg_ref_rgb, dtype=np.float32), axis=2)

    visited = np.zeros((h, w), dtype=bool)
    q = deque()
    for x in range(w):
        q.append((0, x))
        q.append((h - 1, x))
    for y in range(h):
        q.append((y, 0))
        q.append((y, w - 1))

    while q:
        cy, cx = q.popleft()
        if cy < 0 or cy >= h or cx < 0 or cx >= w or visited[cy, cx]:
            continue
        if dist[cy, cx] <= dist_thresh:
            visited[cy, cx] = True
            q.append((cy - 1, cx))
            q.append((cy + 1, cx))
            q.append((cy, cx - 1))
            q.append((cy, cx + 1))

    alpha = np.where(visited, 0.0, 255.0)
    # Soft feather 1-pixel fringe touching transparent background
    bg_float = visited.astype(np.float32)
    # Compute 4-neighbor background count
    pad = np.pad(bg_float, 1, mode="constant", constant_values=1.0)
    nbr_bg = pad[:-2, 1:-1] + pad[2:, 1:-1] + pad[1:-1, :-2] + pad[1:-1, 2:]
    fringe = (~visited) & (nbr_bg > 0) & (dist < dist_thresh + feather * 2.2)
    frac = np.clip((dist - dist_thresh * 0.65) / (feather * 1.8 + 1e-5), 0.0, 1.0)
    alpha = np.where(fringe, frac * 255.0, alpha)

    arr[:, :, 3] = np.clip(alpha, 0, 255)
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def center_and_fit(rgba_img, canvas_size=256, pad=18, rotate_deg=0.0):
    bbox = rgba_img.getbbox()
    if bbox:
        rgba_img = rgba_img.crop(bbox)
    if abs(rotate_deg) > 0.1:
        rgba_img = rgba_img.rotate(rotate_deg, resample=Image.Resampling.BICUBIC, expand=True)
        bbox = rgba_img.getbbox()
        if bbox:
            rgba_img = rgba_img.crop(bbox)

    w, h = rgba_img.size
    target = canvas_size - pad * 2
    scale = min(target / max(1, w), target / max(1, h))
    nw = max(1, int(round(w * scale)))
    nh = max(1, int(round(h * scale)))
    resized = rgba_img.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    canvas.paste(resized, ((canvas_size - nw) // 2, (canvas_size - nh) // 2), resized)
    return canvas


def extract_weapon_and_gear_icons():
    src = Image.open(os.path.join(DESIGN_IMAGES, "task4_weapons_and_equipment_ui.jpg")).convert("RGBA")
    arr = np.array(src)
    bg_light = tuple(arr[15, 15, :3].astype(float))

    # Top row: 7 sculpted weapons (y1=262 excludes slot frame top border below!)
    weapons = [
        ("Icon_Wpn_StarterSword", (130, 30, 255, 262), 32.0),
        ("Icon_Wpn_FireSword", (295, 30, 420, 262), 32.0),
        ("Icon_Wpn_StarterSpear", (450, 30, 575, 262), 34.0),
        ("Icon_Wpn_StarterStaff", (615, 30, 735, 262), 32.0),
        ("Icon_Wpn_LightStaff", (765, 30, 895, 262), 32.0),
        ("Icon_Wpn_StarterHammer", (920, 30, 1055, 262), 30.0),
        ("Icon_Wpn_BossHammer", (1075, 30, 1225, 262), 30.0),
    ]

    out_paths = []
    for name, (x0, y0, x1, y1), rot in weapons:
        crop = src.crop((x0, y0, x1, y1))
        matted = flood_remove_bg(crop, bg_light, dist_thresh=30.0, feather=12.0)
        final_img = center_and_fit(matted, canvas_size=256, pad=18, rotate_deg=-rot)
        dest = os.path.join(UNITY_ITEMS, f"{name}.png")
        final_img.save(dest, "PNG")
        out_paths.append((name, dest))

    # Bottom-left gear & accessory slots (crop inside steel frame, remove green corner badge on armor)
    gears = [
        ("Icon_Gear_Helmet", (167, 506, 234, 572), False),
        ("Icon_Gear_Armor", (167, 580, 239, 650), True),
        ("Icon_Gear_Gloves", (262, 646, 328, 712), False),
        ("Icon_Gear_Boots", (344, 647, 410, 712), False),
        ("Icon_Gear_Necklace", (520, 427, 586, 492), False),
        ("Icon_Gear_Ring", (520, 506, 586, 572), False),
        ("Icon_Gear_Charm", (519, 585, 586, 651), False),
    ]
    inset = 10
    for name, (x0, y0, x1, y1), clear_tr_badge in gears:
        crop = src.crop((x0 + inset, y0 + inset, x1 - inset, y1 - inset))
        g_arr = np.array(crop)
        if clear_tr_badge:
            # Erase tiny green equipped badge at top-right if present
            bg_fill = g_arr[4, 4]
            gw = g_arr.shape[1]
            g_arr[:12, gw - 12 :] = bg_fill
            crop = Image.fromarray(g_arr, "RGBA")

        bg_dark = tuple(g_arr[2, 2, :3].astype(float))
        thresh = 19.0 if name == "Icon_Gear_Ring" else 28.0
        matted = flood_remove_bg(crop, bg_dark, dist_thresh=thresh, feather=8.0)
        final_img = center_and_fit(matted, canvas_size=256, pad=22, rotate_deg=0.0)
        dest = os.path.join(UNITY_ITEMS, f"{name}.png")
        final_img.save(dest, "PNG")
        out_paths.append((name, dest))

    return out_paths


def make_preview_grid(entries):
    os.makedirs(os.path.dirname(PREVIEW_OUT), exist_ok=True)
    cols = 5
    cell = 140
    rows = (len(entries) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * cell, rows * cell), (22, 26, 36))
    draw = ImageDraw.Draw(sheet)

    # Checkerboard tiles to reveal alpha transparency cleanly
    for idx, (name, path) in enumerate(entries):
        r, c = divmod(idx, cols)
        ox, oy = c * cell, r * cell
        for cy in range(0, cell, 14):
            for cx in range(0, cell, 14):
                col = (34, 38, 50) if ((cx // 14 + cy // 14) % 2 == 0) else (24, 28, 38)
                draw.rectangle([ox + cx, oy + cy, ox + cx + 13, oy + cy + 13], fill=col)

        icon = Image.open(path).convert("RGBA").resize((112, 112), Image.Resampling.LANCZOS)
        sheet.paste(icon, (ox + 14, oy + 6), icon)
        draw.text((ox + 6, oy + 122), name.replace("Icon_", ""), fill=(210, 220, 240))

    sheet.save(PREVIEW_OUT, "PNG")


if __name__ == "__main__":
    os.makedirs(UNITY_SKILLS, exist_ok=True)
    os.makedirs(UNITY_ITEMS, exist_ok=True)
    all_entries = extract_skill_icons() + extract_weapon_and_gear_icons()
    make_preview_grid(all_entries)
    print(f"Extracted {len(all_entries)} painted icons -> {PREVIEW_OUT}")
