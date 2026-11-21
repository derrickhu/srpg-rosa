"""《无尽纹章》新版 2D 战棋全套美术切片、精细白底抠图、尺寸规整与 1080x1920 启动图合成管线。

用法：
  /opt/homebrew/bin/uv run --with pillow --with numpy --with scipy python3 tools/build_srpg_art.py
"""
from __future__ import annotations

import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage

ROOT = pathlib.Path(__file__).resolve().parent.parent
ART_DIR = ROOT / "Assets" / "Resources" / "Art"
BRAIN = pathlib.Path("/Users/rosa/.gemini/antigravity/brain/da755057-81c0-4374-a39d-f6830262ec85")

MAPS = {
    "battle_ch1.jpg": BRAIN / "style_anchor_battle_grassland_1795273382817.jpg",
    "battle_ch2.jpg": BRAIN / "battle_map_ch2_forest_v2_1795274235198.jpg",
    "battle_ch3.jpg": BRAIN / "battle_map_ch3_fortress_1795274060303.jpg",
    "battle_ch4.jpg": BRAIN / "battle_map_ch4_swamp_1795274074856.jpg",
    "battle_ch5.jpg": BRAIN / "battle_map_ch5_dragon_1795274086059.jpg",
    "battle_ch6.jpg": BRAIN / "battle_map_ch6_altar_1795274113692.jpg",
    "battle_ch7.jpg": BRAIN / "battle_map_ch7_mist_1795274127454.jpg",
    "battle_ch8.jpg": BRAIN / "battle_map_ch8_hush_1795274139625.jpg",
    "camp_bg.jpg": BRAIN / "camp_shop_bg_1795274152394.jpg",
    "recruit_bg.jpg": BRAIN / "recruit_sanctuary_bg_1795274189383.jpg",
}

HERO_SHEETS = [
    (
        BRAIN / "style_anchor_heroes_lineup_v3_1795273478781.jpg",
        [
            ["hero_ray", "hero_hill", "hero_gron"],
            ["hero_lance", "hero_aoli", "hero_qingxian"],
        ],
    ),
    (
        BRAIN / "heroes_sheet_b_1795274109432.jpg",
        [
            ["hero_mir", "hero_torun", "hero_linyu"],
            ["hero_floe", "hero_luoling", "hero_kelan"],
        ],
    ),
    (
        BRAIN / "heroes_sheet_c_1795274057128.jpg",
        [
            ["hero_yuan", "hero_baron", "hero_rosa"],
            ["hero_ailin", "hero_caesar", "hero_vera"],
        ],
    ),
    (
        BRAIN / "heroes_sheet_d_1795274073429.jpg",
        [
            ["hero_sera", "hero_luna"],
        ],
    ),
]

ENEMY_SHEETS = [
    (
        BRAIN / "monsters_sheet_1_1795274057646.jpg",
        [
            ["en_slime", "en_spore", "en_wolf", "en_turtle"],
            ["en_panther", "en_dartbug", "en_vine", "en_gargoyle"],
            ["en_ballista", "en_gator", "en_bat", "en_wyrm"],
        ],
    ),
    (
        BRAIN / "monsters_sheet_2_1795274072961.jpg",
        [
            ["en_magma", "en_cultist", "en_gorecrow", "en_bonepup"],
            ["en_misthoof", "en_bellshell", "en_silverheron", "en_hushshell"],
            ["en_elite_boar", "en_elite_ent", "en_elite_ram", "en_elite_drake"],
        ],
    ),
    (
        BRAIN / "bosses_sheet_8_clean_1795274139372.jpg",
        [
            ["boss_bloodfang", "boss_mossking", "boss_castellan", "boss_mirequeen"],
            ["boss_drakelord", "boss_ritespeaker", "boss_mistlord", "boss_afterbell"],
        ],
    ),
]

TERRAIN_SHEET = (
    BRAIN / "terrain_tiles_sheet_1795274101252.jpg",
    [
        ["ter_high", "ter_forest", "ter_river", "ter_wall"],
        ["ter_swamp", "ter_abyss", "ter_blood", "ter_mist"],
        ["ter_hush", "ter_burning", "ter_lever", "ter_gate"],
    ],
)

ICON_SHEET = (
    BRAIN / "srpg_icons_sheet_1795274112059.jpg",
    [
        ["ic_soul", "ic_gem", "ic_gold", "ic_scroll"],
        ["ic_eq_sword", "ic_eq_shield", "ic_eq_boots", "ic_eq_ring"],
        ["ic_eq_helm", "ic_eq_cloak", "ic_chest", "ic_seal"],
        ["ic_banner", "ic_tome", "ic_potion_heal", "ic_potion_rage"],
    ],
)


def find_cuts(fg: np.ndarray, count: int, axis: int) -> list[int]:
    """在理论等分线 ±7.5% 窗口内寻找前景密度最低的分界沟槽。"""
    length = fg.shape[axis]
    proj = fg.sum(axis=1 - axis)
    cuts = [0]
    win = max(6, int(length * 0.075))
    for k in range(1, count):
        ideal = int(round(length * k / count))
        lo = max(1, ideal - win)
        hi = min(length - 1, ideal + win)
        best = lo + int(np.argmin(proj[lo:hi]))
        cuts.append(best)
    cuts.append(length)
    return cuts


def cutout_cell(cell_rgb: np.ndarray, punch_holes: bool = True) -> Image.Image:
    """高精度白底抠图：边缘泛洪 + 闭合纯白空洞剔除 + 反预乘去白边 + 边缘闯入碎块清理。"""
    h, w, _ = cell_rgb.shape
    rgb = cell_rgb.astype(np.float32)
    lum = rgb.mean(axis=2)
    sat = rgb.max(axis=2) - rgb.min(axis=2)

    is_white_bg = (lum >= 241.0) & (sat <= 18.0)
    seed = np.zeros((h, w), dtype=bool)
    seed[0, :] = is_white_bg[0, :]
    seed[-1, :] = is_white_bg[-1, :]
    seed[:, 0] = is_white_bg[:, 0]
    seed[:, -1] = is_white_bg[:, -1]
    ext_bg = ndimage.binary_propagation(seed, mask=is_white_bg)

    if punch_holes:
        pure_hole = (lum >= 248.0) & (sat <= 8.0) & (~ext_bg)
        lbl_h, num_h = ndimage.label(pure_hole)
        if num_h > 0:
            areas = ndimage.sum(pure_hole, lbl_h, range(1, num_h + 1))
            for idx, area in enumerate(areas, start=1):
                if area >= 36:
                    # 只有当该白块四周紧邻深色描边或背景（而非角色眼白高光）且面积较大时作为镂空处理
                    mask_i = lbl_h == idx
                    dil = ndimage.binary_dilation(mask_i, iterations=2) & (~mask_i)
                    border_lum = lum[dil].mean() if dil.any() else 255.0
                    if area >= 95 and border_lum < 95.0:
                        ext_bg |= mask_i

    fg = ~ext_bg
    lbl, num = ndimage.label(fg)
    if num > 1:
        areas = ndimage.sum(fg, lbl, range(1, num + 1))
        main_idx = int(np.argmax(areas)) + 1
        for idx in range(1, num + 1):
            if idx == main_idx:
                continue
            comp = lbl == idx
            cy, cx = np.where(comp)
            touches_border = (
                cx.min() <= 2 or cy.min() <= 2 or cx.max() >= w - 3 or cy.max() >= h - 3
            )
            if touches_border or areas[idx - 1] < 18:
                fg[comp] = False
        ext_bg = ~fg

    # 软边缘羽化与去白边反预乘
    dist_to_bg = ndimage.distance_transform_edt(~ext_bg)
    alpha = np.clip((dist_to_bg - 0.35) / 1.35, 0.0, 1.0)
    edge_band = (dist_to_bg > 0) & (dist_to_bg <= 2.2) & (lum > 180.0) & (sat < 30.0)
    whiteness = np.clip((252.0 - lum) / 48.0, 0.15, 1.0)
    alpha = np.where(edge_band, np.minimum(alpha, whiteness), alpha)

    a3 = alpha[:, :, None]
    clean_rgb = np.where(
        (a3 > 0.05) & (a3 < 0.96),
        np.clip((rgb - (1.0 - a3) * 255.0) / np.maximum(a3, 0.15), 0.0, 255.0),
        rgb,
    )
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, :3] = clean_rgb.astype(np.uint8)
    rgba[:, :, 3] = (alpha * 255.0).astype(np.uint8)
    return Image.fromarray(rgba, mode="RGBA")


def pack_unit_sprite(img: Image.Image, target_size: int = 256) -> Image.Image:
    """将角色/怪物底边贴齐（底部留 4px），水平居中，输出正方形透明 PNG 以便脚底锚定一致。"""
    arr = np.array(img)
    ys, xs = np.where(arr[:, :, 3] > 16)
    if len(xs) == 0:
        return Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    crop = img.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    cw, ch = crop.size
    avail = target_size - 12
    scale = min(avail / cw, avail / ch)
    nw, nh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
    resized = crop.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    ox = (target_size - nw) // 2
    oy = target_size - 4 - nh
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def pack_centered_sprite(img: Image.Image, target_size: int = 192, pad: int = 10) -> Image.Image:
    """将地形贴纸或图标几何居中输出正方形透明 PNG。"""
    arr = np.array(img)
    ys, xs = np.where(arr[:, :, 3] > 16)
    if len(xs) == 0:
        return Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    crop = img.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    cw, ch = crop.size
    avail = target_size - pad * 2
    scale = min(avail / cw, avail / ch)
    nw, nh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
    resized = crop.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    canvas.paste(resized, ((target_size - nw) // 2, (target_size - nh) // 2), resized)
    return canvas


def process_grid_sheet(
    path: pathlib.Path,
    names: list[list[str]],
    mode: str,
    target_size: int,
) -> None:
    src = Image.open(path).convert("RGB")
    arr = np.array(src)
    fg = (arr.mean(axis=2) < 240.0) | ((arr.max(axis=2) - arr.min(axis=2)) > 18.0)
    rows = len(names)
    cols = len(names[0])
    y_cuts = find_cuts(fg, rows, axis=0)
    x_cuts = find_cuts(fg, cols, axis=1)

    for r in range(rows):
        for c in range(cols):
            name = names[r][c]
            cell = arr[y_cuts[r] : y_cuts[r + 1], x_cuts[c] : x_cuts[c + 1]]
            rgba = cutout_cell(cell, punch_holes=(mode != "terrain"))
            out = (
                pack_unit_sprite(rgba, target_size)
                if mode == "unit"
                else pack_centered_sprite(rgba, target_size, pad=8)
            )
            out.save(ART_DIR / f"{name}.png")


def build_logo() -> Image.Image:
    src = Image.open(BRAIN / "logo_wujin_2d_1795274222253.jpg").convert("RGB")
    rgba = cutout_cell(np.array(src), punch_holes=True)
    arr = np.array(rgba)
    ys, xs = np.where(arr[:, :, 3] > 16)
    crop = rgba.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))

    # 外衬一圈 4px 米白贴纸边（#FCFCF6），压在蓝天和草地上都醒目清透
    cw, ch = crop.size
    scale = min(840 / cw, 360 / ch)
    nw, nh = int(round(cw * scale)), int(round(ch * scale))
    fg = crop.resize((nw, nh), Image.Resampling.LANCZOS)
    pad = 14
    canvas = Image.new("RGBA", (nw + pad * 2, nh + pad * 2), (0, 0, 0, 0))
    alpha = np.array(fg)[:, :, 3] > 24
    halo_mask = ndimage.binary_dilation(alpha, iterations=5)
    halo = np.zeros((nh + pad * 2, nw + pad * 2, 4), dtype=np.uint8)
    padded_mask = np.zeros((nh + pad * 2, nw + pad * 2), dtype=bool)
    padded_mask[pad : pad + nh, pad : pad + nw] = halo_mask
    padded_mask = ndimage.binary_dilation(padded_mask, iterations=4)
    halo[padded_mask] = [252, 252, 246, 255]
    halo_img = Image.fromarray(halo, mode="RGBA").filter(ImageFilter.GaussianBlur(0.7))
    canvas.alpha_composite(halo_img)
    canvas.paste(fg, (pad, pad), fg)
    canvas.save(ART_DIR / "logo.png")
    return canvas


def load_cjk_font(size: int) -> ImageFont.FreeTypeFont:
    candidates = [
        pathlib.Path("/System/Library/Fonts/PingFang.ttc"),
        pathlib.Path("/System/Library/Fonts/STHeiti Medium.ttc"),
        ROOT / "Assets" / "Resources" / "Fonts" / "Bold.ttf",
    ]
    for p in candidates:
        if p.exists():
            return ImageFont.truetype(str(p), size)
    return ImageFont.load_default()


def build_loading(logo: Image.Image) -> None:
    """合成 1080x1920 启动封面（含 Logo、CADPA 12+ 适龄提示、进度底槽与健康游戏忠告）。"""
    W, H = 1080, 1920
    splash = Image.open(BRAIN / "splash_key_art_1795274206860.jpg").convert("RGB")
    sw, sh = splash.size
    scale = max(W / sw, H / sh)
    rw, rh = int(round(sw * scale)), int(round(sh * scale))
    bg = splash.resize((rw, rh), Image.Resampling.LANCZOS)
    ox, oy = (rw - W) // 2, (rh - H) // 2
    canvas = bg.crop((ox, oy, ox + W, oy + H)).convert("RGBA")

    # 底部柔和压暗遮罩保证白字清晰
    grad = Image.new("RGBA", (W, 470), (0, 0, 0, 0))
    g_arr = np.zeros((470, W, 4), dtype=np.uint8)
    for y in range(470):
        t = y / 469.0
        a = int(min(220, (t ** 1.35) * 215))
        g_arr[y, :] = [24, 32, 46, a]
    grad = Image.fromarray(g_arr, mode="RGBA")
    canvas.alpha_composite(grad, (0, H - 470))

    # 顶部居中粘贴游戏 Logo
    lw, lh = logo.size
    target_lw = 840
    target_lh = int(round(lh * (target_lw / lw)))
    logo_r = logo.resize((target_lw, target_lh), Image.Resampling.LANCZOS)
    canvas.alpha_composite(logo_r, ((W - target_lw) // 2, 132))

    draw = ImageDraw.Draw(canvas)

    # 左上角 CADPA 12+ 适龄提示章
    bx, by, bw, bh = 52, 74, 108, 126
    draw.rounded_rectangle([bx - 4, by - 4, bx + bw + 4, by + bh + 4], radius=20, fill=(252, 252, 246, 255))
    draw.rounded_rectangle([bx, by, bx + bw, by + bh], radius=17, fill=(43, 108, 219, 255), outline=(26, 20, 16, 255), width=4)
    f_age = load_cjk_font(44)
    f_sub = load_cjk_font(18)
    draw.text((bx + bw // 2, by + 46), "12+", font=f_age, fill=(255, 255, 255, 255), anchor="mm")
    draw.text((bx + bw // 2, by + 95), "适龄提示", font=f_sub, fill=(235, 244, 255, 255), anchor="mm")

    # 进度条预留槽位（对齐 LoadingScreen: BarW=640, BarBottom=315）
    bar_w, bar_h = 640, 26
    bar_x = (W - bar_w) // 2
    bar_y = H - 315 - bar_h // 2
    draw.rounded_rectangle(
        [bar_x - 5, bar_y - 5, bar_x + bar_w + 5, bar_y + bar_h + 5],
        radius=16,
        fill=(252, 252, 246, 235),
        outline=(26, 20, 16, 255),
        width=4,
    )
    draw.rounded_rectangle(
        [bar_x, bar_y, bar_x + bar_w, bar_y + bar_h],
        radius=12,
        fill=(38, 48, 66, 245),
    )

    # 健康游戏忠告
    f_title = load_cjk_font(25)
    f_notice = load_cjk_font(23)
    draw.text((W // 2, H - 230), "《健康游戏忠告》", font=f_title, fill=(238, 196, 98, 255), anchor="mm")
    lines = [
        "抵制不良游戏，拒绝盗版游戏。注意自我保护，谨防受骗上当。",
        "适度游戏益脑，沉迷游戏伤身。合理安排时间，享受健康生活。",
    ]
    for i, line in enumerate(lines):
        draw.text((W // 2, H - 182 + i * 38), line, font=f_notice, fill=(236, 240, 246, 235), anchor="mm")

    out = canvas.convert("RGB")
    out.save(ART_DIR / "loading.jpg", quality=92, optimize=True)


def install_maps() -> None:
    for dst_name, src_path in MAPS.items():
        img = Image.open(src_path).convert("RGB")
        # 规整为 960x1440 (2:3) 高清尺寸，兼顾真机锐度与小游戏首包体积
        w, h = 960, 1440
        sw, sh = img.size
        scale = max(w / sw, h / sh)
        rw, rh = int(round(sw * scale)), int(round(sh * scale))
        resized = img.resize((rw, rh), Image.Resampling.LANCZOS)
        ox, oy = (rw - w) // 2, (rh - h) // 2
        cropped = resized.crop((ox, oy, ox + w, oy + h))
        cropped.save(ART_DIR / dst_name, quality=88, optimize=True)


def main() -> None:
    ART_DIR.mkdir(parents=True, exist_ok=True)
    print("[1/5] 安装 8 章俯视战场底图与营地/圣殿场景...")
    install_maps()

    print("[2/5] 裁切与精细抠图 20 位战棋英雄...")
    for sheet_path, grid in HERO_SHEETS:
        process_grid_sheet(sheet_path, grid, mode="unit", target_size=256)

    print("[3/5] 裁切与精细抠图 32 种魔物、精英与首领...")
    for sheet_path, grid in ENEMY_SHEETS:
        sz = 320 if "bosses" in sheet_path.name else 256
        process_grid_sheet(sheet_path, grid, mode="unit", target_size=sz)

    print("[4/5] 裁切 12 种无黑边地形贴纸与 16 枚战备/货币图标...")
    process_grid_sheet(TERRAIN_SHEET[0], TERRAIN_SHEET[1], mode="terrain", target_size=192)
    process_grid_sheet(ICON_SHEET[0], ICON_SHEET[1], mode="icon", target_size=160)

    print("[5/5] 合成游戏 Logo 与 1080x1920 微信启动封面...")
    logo = build_logo()
    build_loading(logo)
    print(f"完成！共生成 {len(list(ART_DIR.glob('*')))} 个美术文件至 {ART_DIR}")


if __name__ == "__main__":
    main()
