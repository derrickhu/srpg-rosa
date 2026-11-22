"""《无尽纹章》全套手绘 2D 暗描边奇幻 UI 切片、白底精抠与 9宫格规整管线。

将 AI 手绘生成的卡牌框（塔罗三选一竖卡、英雄肖像卡、木纹黄铜面板）、
手绘按钮与页签、6阶品质镶框、弹窗顶栏/石盘/商铺竖卡、以及 24 枚高精度纹章/装备/药剂图标
精准抠图裁切并输出至 Assets/Resources/Art/。
"""
from __future__ import annotations

import pathlib
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = pathlib.Path(__file__).resolve().parent.parent
ART = ROOT / "Assets" / "Resources" / "Art"
BRAIN = pathlib.Path("/Users/rosa/.gemini/antigravity/brain/da755057-81c0-4374-a39d-f6830262ec85")
SS = 4


def rgba(hex_str: str, a: int = 255) -> tuple[int, int, int, int]:
    h = hex_str.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def cutout_rgba(cell_rgb: np.ndarray, punch_holes: bool = False) -> Image.Image:
    """从纯白底泛洪抠图，保留所有内部白色高光/羊皮纸浅色区域，反预乘消除白边。"""
    h, w, _ = cell_rgb.shape
    rgb = cell_rgb.astype(np.float32)
    lum = rgb.mean(axis=2)
    sat = rgb.max(axis=2) - rgb.min(axis=2)

    is_white = (lum >= 242.0) & (sat <= 16.0)
    seed = np.zeros((h, w), dtype=bool)
    seed[0, :] = is_white[0, :]
    seed[-1, :] = is_white[-1, :]
    seed[:, 0] = is_white[:, 0]
    seed[:, -1] = is_white[:, -1]
    ext_bg = ndimage.binary_propagation(seed, mask=is_white)

    if punch_holes:
        pure_hole = (lum >= 247.0) & (sat <= 10.0) & (~ext_bg)
        lbl_h, num_h = ndimage.label(pure_hole)
        if num_h > 0:
            areas = ndimage.sum(pure_hole, lbl_h, range(1, num_h + 1))
            for idx, area in enumerate(areas, start=1):
                if area >= 80:
                    mask_i = lbl_h == idx
                    dil = ndimage.binary_dilation(mask_i, iterations=2) & (~mask_i)
                    border_lum = lum[dil].mean() if dil.any() else 255.0
                    if border_lum < 85.0:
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
            touches = cx.min() <= 2 or cy.min() <= 2 or cx.max() >= w - 3 or cy.max() >= h - 3
            if touches or areas[idx - 1] < 24:
                fg[comp] = False
        ext_bg = ~fg

    dist = ndimage.distance_transform_edt(~ext_bg)
    alpha = np.clip((dist - 0.35) / 1.35, 0.0, 1.0)
    edge = (dist > 0) & (dist <= 2.0) & (lum > 185.0) & (sat < 28.0)
    whiteness = np.clip((252.0 - lum) / 46.0, 0.12, 1.0)
    alpha = np.where(edge, np.minimum(alpha, whiteness), alpha)

    a3 = alpha[:, :, None]
    clean_rgb = np.where(
        (a3 > 0.05) & (a3 < 0.96),
        np.clip((rgb - (1.0 - a3) * 255.0) / np.maximum(a3, 0.15), 0.0, 255.0),
        rgb,
    )
    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, :3] = clean_rgb.astype(np.uint8)
    out[:, :, 3] = (alpha * 255.0).astype(np.uint8)
    return Image.fromarray(out, mode="RGBA")


def trim_exact_stretch(img: Image.Image, target_w: int, target_h: int, pad: int = 1) -> Image.Image:
    """紧贴非透明像素裁切并缩放到精确 9 宫格画布尺寸（四边仅留 1px 抗锯齿余量）。"""
    arr = np.array(img)
    ys, xs = np.where(arr[:, :, 3] > 24)
    if len(xs) == 0:
        return Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    crop = img.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    rs = crop.resize((target_w - pad * 2, target_h - pad * 2), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    canvas.paste(rs, (pad, pad), rs)
    return canvas


def trim_and_fit(img: Image.Image, target_w: int, target_h: int, pad: int = 4) -> Image.Image:
    """等比居中置入目标尺寸（用于图标、塔罗卡、徽章等不走 9 宫格拉伸的精灵）。"""
    arr = np.array(img)
    ys, xs = np.where(arr[:, :, 3] > 20)
    if len(xs) == 0:
        return Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    crop = img.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    avail_w = max(8, target_w - pad * 2)
    avail_h = max(8, target_h - pad * 2)
    scale = min(avail_w / crop.width, avail_h / crop.height)
    nw = max(1, int(round(crop.width * scale)))
    nh = max(1, int(round(crop.height * scale)))
    rs = crop.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    canvas.paste(rs, ((target_w - nw) // 2, (target_h - nh) // 2), rs)
    return canvas


def slice_grid(path: pathlib.Path, rows: int, cols: int):
    arr = np.array(Image.open(path).convert("RGB"))
    h, w, _ = arr.shape
    cells = []
    for r in range(rows):
        y0, y1 = int(r * h / rows), int((r + 1) * h / rows)
        row_cells = []
        for c in range(cols):
            x0, x1 = int(c * w / cols), int((c + 1) * w / cols)
            row_cells.append(arr[y0:y1, x0:x1, :])
        cells.append(row_cells)
    return cells


def install_all_hand_painted_sheets():
    ART.mkdir(parents=True, exist_ok=True)

    # 1. 5 张手绘舞台插画底图
    stage_files = [
        ("ui_camp_hub_bg_1795331464748.jpg", "ui_camp_hub_bg.jpg", (900, 1600)),
        ("ui_stage_forge_1795331475318.jpg", "ui_stage_forge.jpg", (960, 540)),
        ("ui_stage_sanctuary_1795331485882.jpg", "ui_stage_sanctuary.jpg", (960, 540)),
        ("ui_stage_radial_1795331495397.jpg", "ui_stage_radial.jpg", (960, 540)),
        ("ui_stage_shop_banner_1795331529496.jpg", "ui_stage_shop_banner.jpg", (960, 540)),
    ]
    for src_name, dst_name, sz in stage_files:
        p = BRAIN / src_name
        if p.exists():
            Image.open(p).convert("RGB").resize(sz, Image.Resampling.LANCZOS).save(ART / dst_name, "JPEG", quality=92)

    # 2. 胜利 / 战败皇冠横幅 + 双翼铭牌 / 羽翼 / 战旗 / 秘匣 + 导航侧边图标
    sb_path = BRAIN / "ui_settlement_banners_sheet_1795331465743.jpg"
    if sb_path.exists():
        g = slice_grid(sb_path, 2, 1)
        trim_and_fit(cutout_rgba(g[0][0]), 640, 290, 6).save(ART / "ui_victory_header.png")
        trim_and_fit(cutout_rgba(g[1][0]), 640, 290, 6).save(ART / "ui_defeat_header.png")

    pc_path = BRAIN / "ui_plaque_and_crests_sheet_1795331477277.jpg"
    if pc_path.exists():
        pc = np.array(Image.open(pc_path).convert("RGB"))
        ph, pw, _ = pc.shape
        mx = pw // 2
        trim_and_fit(cutout_rgba(pc[: int(ph * 0.37), :mx, :]), 520, 136, 4).save(ART / "ui_plaque_winged.png")
        trim_and_fit(cutout_rgba(pc[: int(ph * 0.46), mx:, :]), 340, 260, 4).save(ART / "ui_crest_wings.png")
        trim_and_fit(cutout_rgba(pc[int(ph * 0.40) :, :mx, :]), 300, 330, 4).save(ART / "ui_crest_banner.png")
        trim_and_fit(cutout_rgba(pc[int(ph * 0.48) :, mx:, :]), 280, 260, 4).save(ART / "ui_crest_chest.png")

    ns_path = BRAIN / "ui_nav_and_side_icons_sheet_1795331488133.jpg"
    if ns_path.exists():
        g = slice_grid(ns_path, 3, 4)
        names = [
            ["ui_nav_recruit.png", "ui_nav_heroes.png", "ui_nav_battle.png", "ui_nav_forge.png"],
            ["ui_nav_trials.png", "ui_side_patrol.png", "ui_side_gift.png", "ui_side_quest.png"],
            ["ui_side_rank.png", "ui_side_shop.png", "ui_side_codex.png", "ui_side_gear.png"],
        ]
        for r in range(3):
            for c in range(4):
                nm = names[r][c]
                punch = nm in ("ui_side_rank.png", "ui_side_gear.png")
                sz = 168 if nm == "ui_nav_battle.png" else 136
                trim_and_fit(cutout_rgba(g[r][c], punch_holes=punch), sz, sz, 6).save(ART / nm)

    # 3. 竖版三选一塔罗纹章大卡 (Rare / Epic / Legend)
    tarot_path = BRAIN / "ui_tarot_cards_sheet_1795346083608.jpg"
    if tarot_path.exists():
        g = slice_grid(tarot_path, 1, 3)
        trim_and_fit(cutout_rgba(g[0][0]), 300, 600, 4).save(ART / "ui_tarot_rare.png")
        trim_and_fit(cutout_rgba(g[0][1]), 300, 600, 4).save(ART / "ui_tarot_epic.png")
        trim_and_fit(cutout_rgba(g[0][2]), 300, 600, 4).save(ART / "ui_tarot_legend.png")

    # 4. 手绘英雄名册肖像卡框 (Rare / Epic / Legend) + 木纹黄铜羊皮纸大面板
    hc_path = BRAIN / "ui_herocards_and_panel_sheet_1795346096583.jpg"
    if hc_path.exists():
        g = slice_grid(hc_path, 2, 2)
        trim_exact_stretch(cutout_rgba(g[0][0]), 240, 312, 2).save(ART / "ui_herocard_rare.png")
        trim_exact_stretch(cutout_rgba(g[0][1]), 240, 312, 2).save(ART / "ui_herocard_epic.png")
        trim_exact_stretch(cutout_rgba(g[1][0]), 240, 312, 2).save(ART / "ui_herocard_legend.png")
        trim_exact_stretch(cutout_rgba(g[1][1]), 256, 256, 2).save(ART / "ui_panel_wood.png")

    # 5. 8 款手绘赛璐璐按钮与页签（匹配 750x1334 画布 100 PPU 原生 1:1 比例，保证描边粗细全局统一）
    btn_path = BRAIN / "ui_painted_buttons_sheet_1795346090210.jpg"
    if btn_path.exists():
        g = slice_grid(btn_path, 4, 2)
        btn_map = [
            ("ui_9s_btn_yellow.png", g[0][0], (196, 66)),
            ("ui_9s_btn_green.png", g[0][1], (196, 66)),
            ("ui_9s_btn_blue.png", g[1][0], (196, 66)),
            ("ui_9s_btn_red.png", g[1][1], (196, 66)),
            ("ui_9s_btn_mint.png", g[2][0], (196, 66)),
            ("ui_9s_btn_gray.png", g[2][1], (196, 66)),
            ("ui_9s_tab_active.png", g[3][0], (176, 56)),
            ("ui_9s_tab_idle.png", g[3][1], (176, 56)),
        ]
        for fname, cell, (tw, th) in btn_map:
            trim_exact_stretch(cutout_rgba(cell), tw, th, 2).save(ART / fname)
        # 紫色按钮由蓝色手绘按钮色相偏移生成同质感手绘版
        blue_im = Image.open(ART / "ui_9s_btn_blue.png").convert("RGBA")
        arr_b = np.array(blue_im).astype(np.float32)
        r_ch, g_ch, b_ch, a_ch = arr_b[:, :, 0], arr_b[:, :, 1], arr_b[:, :, 2], arr_b[:, :, 3]
        lum = (r_ch + g_ch + b_ch) / 3.0
        is_colored = (b_ch > r_ch + 18) & (a_ch > 40)
        nr = np.where(is_colored, np.clip(b_ch * 0.62 + 12, 0, 255), r_ch)
        ng = np.where(is_colored, np.clip(g_ch * 0.40, 0, 255), g_ch)
        nb = np.where(is_colored, np.clip(b_ch * 0.96 + 6, 0, 255), b_ch)
        purp = np.stack([nr, ng, nb, a_ch], axis=2).astype(np.uint8)
        Image.fromarray(purp, mode="RGBA").save(ART / "ui_9s_btn_purple.png")

    # 6. 6 阶手绘晶石品质框 + 统帅头像框 + 手绘关闭 X / 返回 <
    fr_path = BRAIN / "ui_painted_frames_sheet_1795346105428.jpg"
    if fr_path.exists():
        g = slice_grid(fr_path, 3, 3)
        trim_exact_stretch(cutout_rgba(g[0][0]), 160, 160, 2).save(ART / "ui_slot_r1.png")
        trim_exact_stretch(cutout_rgba(g[0][1]), 160, 160, 2).save(ART / "ui_slot_r2.png")
        trim_exact_stretch(cutout_rgba(g[0][2]), 160, 160, 2).save(ART / "ui_slot_r3.png")
        trim_exact_stretch(cutout_rgba(g[1][0]), 160, 160, 2).save(ART / "ui_slot_r4.png")
        trim_exact_stretch(cutout_rgba(g[1][1]), 160, 160, 2).save(ART / "ui_slot_r5.png")
        trim_exact_stretch(cutout_rgba(g[1][2]), 160, 160, 2).save(ART / "ui_slot_r6.png")
        trim_exact_stretch(cutout_rgba(g[2][0]), 160, 160, 2).save(ART / "ui_avatar_frame.png")
        trim_and_fit(cutout_rgba(g[2][1]), 128, 128, 3).save(ART / "ui_btn_close.png")
        trim_and_fit(cutout_rgba(g[2][2]), 128, 128, 3).save(ART / "ui_btn_back.png")

    # 7. 手绘弹窗蓝顶栏、金属分隔条、深铁胶囊、蓝石引导牌、商铺竖卡、暖石底盘（按实际行高切分防止上下裁边）
    bp_path = BRAIN / "ui_bars_and_panels_sheet_1795346352109.jpg"
    if bp_path.exists():
        bp_arr = np.array(Image.open(bp_path).convert("RGB"))
        bh, bw, _ = bp_arr.shape
        ys = [0, int(bh * 0.275), int(bh * 0.505), bh]
        xs = [0, bw // 2, bw]
        g = [[bp_arr[ys[r]:ys[r + 1], xs[c]:xs[c + 1], :] for c in range(2)] for r in range(3)]
        trim_exact_stretch(cutout_rgba(g[0][0]), 224, 76, 2).save(ART / "ui_9s_header_blue.png")
        trim_exact_stretch(cutout_rgba(g[0][1]), 200, 36, 1).save(ART / "ui_9s_metal_bar.png")
        trim_exact_stretch(cutout_rgba(g[1][0]), 168, 48, 2).save(ART / "ui_9s_dark_pill.png")
        trim_exact_stretch(cutout_rgba(g[1][1]), 240, 80, 2).save(ART / "ui_9s_guide_blue.png")
        trim_exact_stretch(cutout_rgba(g[2][0]), 204, 216, 2).save(ART / "ui_9s_merch_card.png")
        trim_exact_stretch(cutout_rgba(g[2][1]), 220, 220, 2).save(ART / "ui_9s_tray_stone.png")

        # 保留轻盈内衬羊皮纸 ui_9s_parchment 供弹窗内子卡片使用，重型黄铜木框面板单独存为 ui_panel_wood.png

    # 8. 12 枚手绘纹章圣坛词条与技能图标 (emblem_ic_01..12)
    em_path = BRAIN / "ui_emblem_icons_sheet_1795346085482.jpg"
    if em_path.exists():
        g = slice_grid(em_path, 3, 4)
        em_names = [
            ["emblem_ic_windboots.png", "emblem_ic_bloodblade.png", "emblem_ic_sunshield.png", "emblem_ic_firelance.png"],
            ["emblem_ic_daggers.png", "emblem_ic_fireball.png", "emblem_ic_frost.png", "emblem_ic_harp.png"],
            ["emblem_ic_hammer.png", "emblem_ic_windbow.png", "emblem_ic_chalice.png", "emblem_ic_tome.png"],
        ]
        for r in range(3):
            for c in range(4):
                nm = em_names[r][c]
                punch = nm in ("emblem_ic_harp.png", "emblem_ic_windbow.png")
                trim_and_fit(cutout_rgba(g[r][c], punch_holes=punch), 160, 160, 6).save(ART / nm)

    # 9. 12 枚手绘统帅战备、战术秘药与节点图标（直接替换旧版简陋图标！）
    gp_path = BRAIN / "ui_gear_and_potions_sheet_1795346097658.jpg"
    if gp_path.exists():
        g = slice_grid(gp_path, 3, 4)
        gp_names = [
            ["ic_eq_sword.png", "ic_eq_shield.png", "ic_eq_helm.png", "ic_eq_cloak.png"],
            ["ic_eq_boots.png", "ic_eq_ring.png", "ic_potion_heal.png", "ic_potion_rage.png"],
            ["icon_potion_draught.png", "icon_potion_slow.png", "node_battle.png", "node_boss.png"],
        ]
        for r in range(3):
            for c in range(4):
                nm = gp_names[r][c]
                punch = nm == "ic_eq_ring.png"
                trim_and_fit(cutout_rgba(g[r][c], punch_holes=punch), 160, 160, 6).save(ART / nm)

    print("[build_ui_skin] 全部手绘 2D 卡牌、按钮、镶框与 24 枚高精度纹章/战备图标切片安装完成！")


if __name__ == "__main__":
    install_all_hand_painted_sheets()
