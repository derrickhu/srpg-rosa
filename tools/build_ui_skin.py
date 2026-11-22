"""生成《无尽纹章》商业级 Q 版暗描边休闲 RPG 9宫格 UI 皮肤与矢量徽章套件（4x 超采样抗锯齿）。

输出目录：Assets/Resources/Art/
包含：
- 9宫格卡片与面板：ui_9s_parchment, ui_9s_modal_shell, ui_9s_header_blue, ui_9s_subrow,
  ui_9s_task_card, ui_9s_sec_gold, ui_9s_sec_lavender, ui_9s_tray_stone, ui_9s_metal_bar,
  ui_9s_merch_card, ui_9s_dark_pill, ui_9s_guide_blue
- 5层立体高光按钮：ui_9s_btn_yellow, ui_9s_btn_green, ui_9s_btn_blue, ui_9s_btn_red,
  ui_9s_btn_mint, ui_9s_btn_purple, ui_9s_btn_gray, ui_9s_tab_active, ui_9s_tab_idle
- 6阶品质斜切高光槽位框：ui_slot_r1 .. ui_slot_r6
- 圆形返回/关闭按钮、属性圆章、上升箭头、双箭头、气泡框、头像框、战力飘带、折扣角标、红点
"""
import math
import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

ROOT = pathlib.Path(__file__).resolve().parent.parent
ART = ROOT / "Assets" / "Resources" / "Art"
BRAIN = pathlib.Path("/Users/rosa/.gemini/antigravity/brain/da755057-81c0-4374-a39d-f6830262ec85")
SS = 4  # 4x 超采样倍率


def rgba(hex_str: str, a: int = 255) -> tuple[int, int, int, int]:
    h = hex_str.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def lerp_col(c1, c2, t: float):
    t = max(0.0, min(1.0, t))
    return tuple(int(round(c1[i] + (c2[i] - c1[i]) * t)) for i in range(4))


def new_ss(w: int, h: int) -> Image.Image:
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def save_ss(img_ss: Image.Image, name: str, w: int, h: int):
    ART.mkdir(parents=True, exist_ok=True)
    out = img_ss.resize((w, h), Image.Resampling.LANCZOS)
    out.save(ART / name, "PNG")


def vgrad_mask_fill(base: Image.Image, bbox, radius: int, top_col, bot_col):
    x0, y0, x1, y1 = [int(round(v)) for v in bbox]
    gw = max(1, x1 - x0)
    gh = max(1, y1 - y0)
    grad = Image.new("RGBA", (gw, gh), (0, 0, 0, 0))
    px = grad.load()
    for yy in range(gh):
        c = lerp_col(top_col, bot_col, yy / max(1, gh - 1))
        for xx in range(gw):
            px[xx, yy] = c
    mask = Image.new("L", (gw, gh), 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle((0, 0, gw - 1, gh - 1), radius=radius, fill=255)
    base.paste(grad, (x0, y0), mask)


def alpha_round_rect(base: Image.Image, bbox, radius: int, fill_col) -> Image.Image:
    ov = Image.new("RGBA", base.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov).rounded_rectangle(bbox, radius=radius, fill=fill_col)
    return Image.alpha_composite(base, ov)


def build_parchment_card():
    w, h = 128, 128
    im = new_ss(w, h)
    d = ImageDraw.Draw(im)
    m = 4 * SS
    r = 22 * SS
    # 柔和底投影
    d.rounded_rectangle((m, m + 3 * SS, w * SS - m, h * SS - 1 * SS), radius=r, fill=(22, 16, 12, 85))
    # 外层粗墨边 #241D18
    ink = rgba("#241D18")
    d.rounded_rectangle((m, m, w * SS - m, h * SS - m), radius=r, fill=ink)
    bw = 4 * SS
    # 底部立体饼干厚唇 #CFC0A4
    d.rounded_rectangle((m + bw, m + bw, w * SS - m - bw, h * SS - m - bw), radius=r - bw, fill=rgba("#CFC0A4"))
    # 顶部米白亮边
    lip = 6 * SS
    d.rounded_rectangle((m + bw, m + bw, w * SS - m - bw, h * SS - m - bw - lip), radius=r - bw, fill=rgba("#FFFEFA"))
    # 奶油羊皮纸渐变主体
    vgrad_mask_fill(
        im,
        (m + bw + 2 * SS, m + bw + 2 * SS, w * SS - m - bw - 2 * SS, h * SS - m - bw - lip),
        r - bw - 2 * SS,
        rgba("#FBF5E6"),
        rgba("#F4EBDA"),
    )
    # 内嵌精致暖金细线框 + 四角小菱形装饰（还原参考图2/11）
    ins = m + 12 * SS
    d.rounded_rectangle(
        (ins, ins, w * SS - ins, h * SS - ins - lip + 2 * SS),
        radius=12 * SS,
        outline=rgba("#DFD0B5"),
        width=max(2, int(1.5 * SS)),
    )
    for cx, cy in [
        (ins + 8 * SS, ins + 8 * SS),
        (w * SS - ins - 8 * SS, ins + 8 * SS),
        (ins + 8 * SS, h * SS - ins - lip - 6 * SS),
        (w * SS - ins - 8 * SS, h * SS - ins - lip - 6 * SS),
    ]:
        s = 3 * SS
        d.polygon([(cx, cy - s), (cx + s, cy), (cx, cy + s), (cx - s, cy)], fill=rgba("#D5C2A1"))
    save_ss(im, "ui_9s_parchment.png", w, h)


def build_modal_shell():
    w, h = 128, 128
    im = new_ss(w, h)
    d = ImageDraw.Draw(im)
    m = 3 * SS
    r = 22 * SS
    d.rounded_rectangle((m, m + 3 * SS, w * SS - m, h * SS), radius=r, fill=(10, 14, 20, 110))
    d.rounded_rectangle((m, m, w * SS - m, h * SS - m), radius=r, fill=rgba("#1D2530"))
    bw = 4 * SS
    d.rounded_rectangle((m + bw, m + bw, w * SS - m - bw, h * SS - m - bw), radius=r - bw, fill=rgba("#D7C8B0"))
    vgrad_mask_fill(
        im,
        (m + bw + 2 * SS, m + bw + 2 * SS, w * SS - m - bw - 2 * SS, h * SS - m - bw - 5 * SS),
        r - bw - 2 * SS,
        rgba("#F8F2E4"),
        rgba("#EFE6D4"),
    )
    save_ss(im, "ui_9s_modal_shell.png", w, h)


def build_header_blue():
    w, h = 128, 96
    im = new_ss(w, h)
    d = ImageDraw.Draw(im)
    m = 3 * SS
    r = 20 * SS
    d.rounded_rectangle((m, m, w * SS - m, h * SS - m), radius=r, fill=rgba("#1B2533"))
    bw = 4 * SS
    d.rounded_rectangle((m + bw, m + bw, w * SS - m - bw, h * SS - m - bw), radius=r - bw, fill=rgba("#3E70A8"))
    vgrad_mask_fill(
        im,
        (m + bw, m + bw, w * SS - m - bw, h * SS - m - bw - 6 * SS),
        r - bw,
        rgba("#79B3EC"),
        rgba("#548ECA"),
    )
    # 顶部高光带（alpha 叠加，绝不挖空底色！）
    im = alpha_round_rect(
        im,
        (m + bw + 4 * SS, m + bw + 3 * SS, w * SS - m - bw - 4 * SS, m + bw + 28 * SS),
        12 * SS,
        (255, 255, 255, 58),
    )
    save_ss(im, "ui_9s_header_blue.png", w, h)


def build_subrow_and_sections():
    # 属性条底衬
    w, h = 96, 64
    im = new_ss(w, h)
    d = ImageDraw.Draw(im)
    m = 2 * SS
    r = 13 * SS
    d.rounded_rectangle((m, m, w * SS - m, h * SS - m), radius=r, fill=rgba("#DFD3BD"))
    d.rounded_rectangle((m + 2 * SS, m + 2 * SS, w * SS - m - 2 * SS, h * SS - m - 3 * SS), radius=r - 2 * SS, fill=rgba("#EFE7D6"))
    save_ss(im, "ui_9s_subrow.png", w, h)

    # 任务白底立体子卡（参考图3）
    w2, h2 = 112, 96
    im2 = new_ss(w2, h2)
    d2 = ImageDraw.Draw(im2)
    m2 = 3 * SS
    r2 = 16 * SS
    d2.rounded_rectangle((m2, m2 + 2 * SS, w2 * SS - m2, h2 * SS - 1 * SS), radius=r2, fill=(30, 24, 18, 55))
    d2.rounded_rectangle((m2, m2, w2 * SS - m2, h2 * SS - m2), radius=r2, fill=rgba("#2A231D"))
    bw = 3 * SS
    d2.rounded_rectangle((m2 + bw, m2 + bw, w2 * SS - m2 - bw, h2 * SS - m2 - bw), radius=r2 - bw, fill=rgba("#D7C9B2"))
    d2.rounded_rectangle((m2 + bw, m2 + bw, w2 * SS - m2 - bw, h2 * SS - m2 - bw - 5 * SS), radius=r2 - bw, fill=rgba("#FDF9F1"))
    save_ss(im2, "ui_9s_task_card.png", w2, h2)

    # 金色与淡紫分组标题条（参考图3/9/10/11）
    for fname, border_hex, top_hex, bot_hex in [
        ("ui_9s_sec_gold.png", "#DFD096", "#F8F0C6", "#EFE3AE"),
        ("ui_9s_sec_lavender.png", "#C4AAEC", "#E5D4FC", "#D6C0F6"),
    ]:
        ims = new_ss(96, 56)
        ds = ImageDraw.Draw(ims)
        ds.rounded_rectangle((2 * SS, 2 * SS, 94 * SS, 54 * SS), radius=13 * SS, fill=rgba(border_hex))
        vgrad_mask_fill(ims, (4 * SS, 4 * SS, 92 * SS, 51 * SS), 11 * SS, rgba(top_hex), rgba(bot_hex))
        save_ss(ims, fname, 96, 56)


def build_stone_tray_and_bars():
    # 下半区石材底盘（参考图5/11）
    w, h = 128, 128
    im = new_ss(w, h)
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, w * SS, h * SS), fill=rgba("#231E1A"))
    vgrad_mask_fill(im, (0, 4 * SS, w * SS, h * SS), 0, rgba("#BCB3A3"), rgba("#9F9687"))
    im = alpha_round_rect(im, (0, 4 * SS, w * SS, 8 * SS), 0, (255, 252, 244, 95))
    save_ss(im, "ui_9s_tray_stone.png", w, h)

    # 钢蓝金属分隔进度横条（参考图5/7/11）
    im2 = new_ss(128, 64)
    d2 = ImageDraw.Draw(im2)
    d2.rectangle((0, 0, 128 * SS, 64 * SS), fill=rgba("#1C2532"))
    vgrad_mask_fill(im2, (0, 4 * SS, 128 * SS, 60 * SS), 0, rgba("#7495BD"), rgba("#4D6B91"))
    im2 = alpha_round_rect(im2, (0, 4 * SS, 128 * SS, 9 * SS), 0, (225, 240, 255, 95))
    im2 = alpha_round_rect(im2, (0, 55 * SS, 128 * SS, 60 * SS), 0, (25, 38, 56, 110))
    save_ss(im2, "ui_9s_metal_bar.png", 128, 64)

    # 顶部半透明深炭货币胶囊（参考图4/5/11）
    im3 = new_ss(96, 56)
    d3 = ImageDraw.Draw(im3)
    d3.rounded_rectangle((2 * SS, 2 * SS, 94 * SS, 54 * SS), radius=24 * SS, fill=(18, 23, 30, 222), outline=(72, 86, 106, 210), width=2 * SS)
    im3 = alpha_round_rect(im3, (6 * SS, 5 * SS, 90 * SS, 21 * SS), 12 * SS, (255, 255, 255, 26))
    save_ss(im3, "ui_9s_dark_pill.png", 96, 56)

    # 战败提升引导蓝石卡（参考图6）
    im4 = new_ss(128, 96)
    d4 = ImageDraw.Draw(im4)
    m = 3 * SS
    r = 16 * SS
    d4.rounded_rectangle((m, m, 128 * SS - m, 96 * SS - m), radius=r, fill=rgba("#263552"))
    bw = 3 * SS
    d4.rounded_rectangle((m + bw, m + bw, 128 * SS - m - bw, 96 * SS - m - bw), radius=r - bw, fill=rgba("#5B74B0"))
    vgrad_mask_fill(im4, (m + bw + 3 * SS, m + bw + 3 * SS, 128 * SS - m - bw - 3 * SS, 96 * SS - m - bw - 5 * SS), r - bw - 2 * SS, rgba("#87A1DC"), rgba("#6E89C8"))
    ov4 = Image.new("RGBA", im4.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov4).rounded_rectangle((m + 9 * SS, m + 9 * SS, 128 * SS - m - 9 * SS, 96 * SS - m - 11 * SS), radius=10 * SS, outline=(215, 228, 255, 130), width=2 * SS)
    im4 = Image.alpha_composite(im4, ov4)
    save_ss(im4, "ui_9s_guide_blue.png", 128, 96)


def build_merch_card():
    # 商店商品竖卡：上奶油白 + 下暖棕金价格底栏（参考图4）
    w, h = 128, 160
    im = new_ss(w, h)
    d = ImageDraw.Draw(im)
    m = 3 * SS
    r = 16 * SS
    d.rounded_rectangle((m, m + 3 * SS, w * SS - m, h * SS), radius=r, fill=(35, 24, 14, 70))
    d.rounded_rectangle((m, m, w * SS - m, h * SS - m), radius=r, fill=rgba("#5C4126"))
    bw = 3 * SS
    d.rounded_rectangle((m + bw, m + bw, w * SS - m - bw, h * SS - m - bw), radius=r - bw, fill=rgba("#DFB880"))
    # 上半部奶油区
    split_y = (h - 46) * SS
    d.rounded_rectangle((m + bw + 2 * SS, m + bw + 2 * SS, w * SS - m - bw - 2 * SS, split_y + 12 * SS), radius=r - bw - 2 * SS, fill=rgba("#FCF5E5"))
    d.rectangle((m + bw + 2 * SS, split_y, w * SS - m - bw - 2 * SS, split_y + 14 * SS), fill=rgba("#DFB880"))
    d.line([(m + bw + 2 * SS, split_y), (w * SS - m - bw - 2 * SS, split_y)], fill=rgba("#CFA46B"), width=2 * SS)
    save_ss(im, "ui_9s_merch_card.png", w, h)


def build_glossy_button(fname: str, body_hex: str, top_hex: str, lip_hex: str, w: int = 128, h: int = 96, radius: int = 20):
    im = new_ss(w, h)
    d = ImageDraw.Draw(im)
    m = 3 * SS
    r = radius * SS
    # 投影
    d.rounded_rectangle((m, m + 3 * SS, w * SS - m, h * SS), radius=r, fill=(18, 14, 10, 90))
    # 1. 粗黑墨边
    d.rounded_rectangle((m, m, w * SS - m, h * SS - m), radius=r, fill=rgba("#1E1814"))
    bw = 4 * SS
    # 2. 白色清透内描边圈（参考图2/3/8/10 按钮标志性细节！）
    d.rounded_rectangle((m + bw, m + bw, w * SS - m - bw, h * SS - m - bw), radius=r - bw, fill=rgba("#FFFFFF"))
    rim = 2 * SS
    # 3. 底部厚立体唇边
    d.rounded_rectangle((m + bw + rim, m + bw + rim, w * SS - m - bw - rim, h * SS - m - bw - rim), radius=r - bw - rim, fill=rgba(lip_hex))
    lip = 8 * SS
    # 4. 主体渐变色
    bx0, by0 = m + bw + rim, m + bw + rim
    bx1, by1 = w * SS - m - bw - rim, h * SS - m - bw - rim - lip
    vgrad_mask_fill(im, (bx0, by0, bx1, by1), r - bw - rim, rgba(top_hex), rgba(body_hex))
    # 5. 上半部玻璃高光带（alpha_composite 叠加，不透明度保持 255！）
    mid_y = by0 + int((by1 - by0) * 0.44)
    im = alpha_round_rect(im, (bx0 + 5 * SS, by0 + 3 * SS, bx1 - 5 * SS, mid_y), 10 * SS, (255, 255, 255, 76))
    save_ss(im, fname, w, h)


def build_rarity_slots():
    specs = [
        ("ui_slot_r1.png", "#B5BECB", "#8692A2", "#626C7B", None),
        ("ui_slot_r2.png", "#84E88D", "#50C45C", "#338E3D", None),
        ("ui_slot_r3.png", "#88CCFF", "#47A0EE", "#2A70B8", None),
        ("ui_slot_r4.png", "#CE96FC", "#9C52E2", "#6B2BA8", None),
        ("ui_slot_r5.png", "#FFE888", "#F4BC28", "#BA7E08", (255, 206, 48, 105)),
        ("ui_slot_r6.png", "#FFA098", "#EE4E44", "#AD261E", (245, 76, 66, 105)),
    ]
    w, h = 128, 128
    for fname, rim_hex, mid_hex, deep_hex, glow in specs:
        im = new_ss(w, h)
        if glow is not None:
            gd = ImageDraw.Draw(im)
            gd.rounded_rectangle((2 * SS, 2 * SS, (w - 2) * SS, (h - 2) * SS), radius=24 * SS, fill=glow)
            im = im.filter(ImageFilter.GaussianBlur(radius=3.5 * SS))
        d = ImageDraw.Draw(im)
        m = 7 * SS
        r = 18 * SS
        # 粗墨外框
        d.rounded_rectangle((m, m, w * SS - m, h * SS - m), radius=r, fill=rgba("#1F1915"))
        bw = 4 * SS
        # 外高光斜角框
        vgrad_mask_fill(im, (m + bw, m + bw, w * SS - m - bw, h * SS - m - bw), r - bw, rgba(rim_hex), rgba(deep_hex))
        # 内凹槽底
        ins = m + bw + 5 * SS
        vgrad_mask_fill(im, (ins, ins, w * SS - ins, h * SS - ins), r - bw - 4 * SS, rgba(mid_hex), rgba(deep_hex))
        # 斜向光泽亮纹 + 白色内亮圈（全部走 alpha_composite，绝不挖空实心槽底！）
        ov = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
        od = ImageDraw.Draw(ov)
        od.polygon([(ins, ins + 28 * SS), (ins + 44 * SS, ins), (ins + 74 * SS, ins), (ins, ins + 58 * SS)], fill=(255, 255, 255, 48))
        od.rounded_rectangle((ins, ins, w * SS - ins, h * SS - ins), radius=r - bw - 4 * SS, outline=(255, 255, 255, 110), width=2 * SS)
        mask = Image.new("L", (w * SS, h * SS), 0)
        ImageDraw.Draw(mask).rounded_rectangle((ins, ins, w * SS - ins, h * SS - ins), radius=r - bw - 4 * SS, fill=255)
        clipped_ov = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
        clipped_ov.paste(ov, (0, 0), mask)
        im = Image.alpha_composite(im, clipped_ov)
        save_ss(im, fname, w, h)


def build_round_close_and_back():
    # 红色圆形关闭按钮 ✕（参考图3/10）
    sz = 96
    im = new_ss(sz, sz)
    d = ImageDraw.Draw(im)
    m = 5 * SS
    d.ellipse((m, m + 3 * SS, (sz - 5) * SS, (sz - 2) * SS), fill=(20, 14, 12, 95))
    d.ellipse((m, m, (sz - 5) * SS, (sz - 5) * SS), fill=rgba("#1F1814"))
    bw = 4 * SS
    d.ellipse((m + bw, m + bw, (sz - 5) * SS - bw, (sz - 5) * SS - bw), fill=rgba("#B9322A"))
    d.ellipse((m + bw, m + bw, (sz - 5) * SS - bw, (sz - 11) * SS - bw), fill=rgba("#F0584E"))
    ov1 = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov1).ellipse((m + 14 * SS, m + 8 * SS, (sz - 19) * SS, m + 30 * SS), fill=(255, 255, 255, 76))
    im = Image.alpha_composite(im, ov1)
    d = ImageDraw.Draw(im)
    c = sz * SS // 2
    off = 15 * SS
    for col, wd in [(rgba("#7A1D18"), 13 * SS), (rgba("#FFF7F2"), 8 * SS)]:
        d.line([(c - off, c - off - 2 * SS), (c + off, c + off - 2 * SS)], fill=col, width=wd)
        d.line([(c + off, c - off - 2 * SS), (c - off, c + off - 2 * SS)], fill=col, width=wd)
    save_ss(im, "ui_btn_close.png", sz, sz)

    # 左下角橙红圆返回按钮 ◀（参考图4/7/9/10）
    im2 = new_ss(sz, sz)
    d2 = ImageDraw.Draw(im2)
    d2.ellipse((m, m + 3 * SS, (sz - 5) * SS, (sz - 2) * SS), fill=(15, 18, 25, 110))
    d2.ellipse((m, m, (sz - 5) * SS, (sz - 5) * SS), fill=rgba("#1E1814"))
    d2.ellipse((m + bw, m + bw, (sz - 5) * SS - bw, (sz - 5) * SS - bw), fill=rgba("#BD3B2E"))
    d2.ellipse((m + bw, m + bw, (sz - 5) * SS - bw, (sz - 11) * SS - bw), fill=rgba("#F26452"))
    ov2 = Image.new("RGBA", im2.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov2).ellipse((m + 14 * SS, m + 8 * SS, (sz - 19) * SS, m + 28 * SS), fill=(255, 255, 255, 76))
    im2 = Image.alpha_composite(im2, ov2)
    d2 = ImageDraw.Draw(im2)
    pts = [(c - 14 * SS, c - 2 * SS), (c + 8 * SS, c - 20 * SS), (c + 8 * SS, c - 9 * SS), (c - 1 * SS, c - 2 * SS), (c + 8 * SS, c + 5 * SS), (c + 8 * SS, c + 16 * SS)]
    d2.polygon(pts, fill=rgba("#FFFDF9"), outline=rgba("#7A2018"))
    save_ss(im2, "ui_btn_back.png", sz, sz)


def build_stat_badges_and_icons():
    # 四维圆章（攻击粉红剑、防御橙盾、生命翠绿心十、速度天蓝闪电 — 还原参考图3/10/11）
    configs = [
        ("ui_stat_atk.png", "#F26B7A", "sword"),
        ("ui_stat_def.png", "#F49A42", "shield"),
        ("ui_stat_hp.png", "#52C878", "cross"),
        ("ui_stat_spd.png", "#68B6F8", "bolt"),
    ]
    sz = 64
    for fname, bg_hex, kind in configs:
        im = new_ss(sz, sz)
        d = ImageDraw.Draw(im)
        m = 3 * SS
        d.ellipse((m, m, (sz - 3) * SS, (sz - 3) * SS), fill=rgba("#FFFFFF"))
        d.ellipse((m + 3 * SS, m + 3 * SS, (sz - 6) * SS, (sz - 6) * SS), fill=rgba(bg_hex))
        c = sz * SS // 2
        wcol = (255, 255, 255, 255)
        if kind == "sword":
            d.polygon([(c + 12 * SS, c - 14 * SS), (c + 15 * SS, c - 8 * SS), (c - 4 * SS, c + 11 * SS), (c - 10 * SS, c + 5 * SS)], fill=wcol)
            d.line([(c - 12 * SS, c + 2 * SS), (c - 1 * SS, c + 13 * SS)], fill=wcol, width=4 * SS)
            d.line([(c - 7 * SS, c + 8 * SS), (c - 14 * SS, c + 15 * SS)], fill=wcol, width=5 * SS)
        elif kind == "shield":
            pts = [(c, c - 15 * SS), (c + 13 * SS, c - 10 * SS), (c + 11 * SS, c + 5 * SS), (c, c + 16 * SS), (c - 11 * SS, c + 5 * SS), (c - 13 * SS, c - 10 * SS)]
            d.polygon(pts, outline=wcol, fill=None)
            d.line(pts + [pts[0]], fill=wcol, width=4 * SS)
            pts2 = [(c, c - 9 * SS), (c + 7 * SS, c - 6 * SS), (c + 6 * SS, c + 3 * SS), (c, c + 10 * SS), (c - 6 * SS, c + 3 * SS), (c - 7 * SS, c - 6 * SS)]
            d.polygon(pts2, fill=wcol)
        elif kind == "cross":
            d.rounded_rectangle((c - 5 * SS, c - 14 * SS, c + 5 * SS, c + 14 * SS), radius=3 * SS, fill=wcol)
            d.rounded_rectangle((c - 14 * SS, c - 5 * SS, c + 14 * SS, c + 5 * SS), radius=3 * SS, fill=wcol)
        elif kind == "bolt":
            pts = [(c + 4 * SS, c - 16 * SS), (c - 11 * SS, c + 2 * SS), (c - 1 * SS, c + 2 * SS), (c - 5 * SS, c + 16 * SS), (c + 12 * SS, c - 2 * SS), (c + 2 * SS, c - 2 * SS)]
            d.polygon(pts, fill=wcol)
        save_ss(im, fname, sz, sz)

    # 绿色上升箭头 ↑（参考图2）
    im_up = new_ss(48, 48)
    du = ImageDraw.Draw(im_up)
    pts = [(24 * SS, 5 * SS), (42 * SS, 24 * SS), (31 * SS, 24 * SS), (31 * SS, 42 * SS), (17 * SS, 42 * SS), (17 * SS, 24 * SS), (6 * SS, 24 * SS)]
    du.polygon(pts, fill=rgba("#45DE5B"), outline=rgba("#1E1814"))
    du.line(pts + [pts[0]], fill=rgba("#1E1814"), width=3 * SS)
    save_ss(im_up, "ui_arrow_up.png", 48, 48)

    # 金色双箭头 »»（参考图3/10）
    im_ch = new_ss(64, 48)
    dc = ImageDraw.Draw(im_ch)
    for ox in [6 * SS, 26 * SS]:
        pts = [(ox, 8 * SS), (ox + 22 * SS, 24 * SS), (ox, 40 * SS), (ox + 6 * SS, 24 * SS)]
        dc.polygon(pts, fill=rgba("#FFD342"))
        dc.line(pts + [pts[0]], fill=rgba("#3B2A14"), width=3 * SS)
    save_ss(im_ch, "ui_chevron_double.png", 64, 48)

    # 绿色 + 号角标（参考图4/5/11 货币栏）
    im_pl = new_ss(48, 48)
    dp = ImageDraw.Draw(im_pl)
    dp.ellipse((4 * SS, 4 * SS, 44 * SS, 44 * SS), fill=rgba("#1E1814"))
    dp.ellipse((7 * SS, 7 * SS, 41 * SS, 41 * SS), fill=rgba("#47D95B"))
    dp.rounded_rectangle((21 * SS, 13 * SS, 27 * SS, 35 * SS), radius=2 * SS, fill=rgba("#FFFFFF"))
    dp.rounded_rectangle((13 * SS, 21 * SS, 35 * SS, 27 * SS), radius=2 * SS, fill=rgba("#FFFFFF"))
    save_ss(im_pl, "ui_plus_green.png", 48, 48)

    # 红点提示（参考图5/11）
    im_rd = new_ss(40, 40)
    dr = ImageDraw.Draw(im_rd)
    dr.ellipse((3 * SS, 3 * SS, 37 * SS, 37 * SS), fill=rgba("#1E1814"))
    dr.ellipse((6 * SS, 6 * SS, 34 * SS, 34 * SS), fill=rgba("#F43F3B"))
    dr.ellipse((11 * SS, 9 * SS, 22 * SS, 18 * SS), fill=(255, 255, 255, 130))
    save_ss(im_rd, "ui_red_dot.png", 40, 40)

    # 商店折扣红花角标（参考图4 "4折"）
    im_ds = new_ss(72, 72)
    dd = ImageDraw.Draw(im_ds)
    cx, cy = 36 * SS, 36 * SS
    pts = []
    lobes = 10
    for i in range(lobes * 2):
        ang = i * math.pi / lobes
        rad = (31 if i % 2 == 0 else 26) * SS
        pts.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
    dd.polygon(pts, fill=rgba("#D93832"))
    dd.line(pts + [pts[0]], fill=rgba("#5E1814"), width=3 * SS)
    dd.ellipse((cx - 21 * SS, cy - 21 * SS, cx + 21 * SS, cy + 21 * SS), outline=(255, 220, 210, 150), width=2 * SS)
    save_ss(im_ds, "ui_discount_tag.png", 72, 72)

    # 钢蓝双层头像框（参考图5/8/11）
    im_av = new_ss(128, 128)
    da = ImageDraw.Draw(im_av)
    m = 4 * SS
    r = 20 * SS
    da.rounded_rectangle((m, m, 124 * SS, 124 * SS), radius=r, fill=rgba("#1A222D"))
    bw = 4 * SS
    vgrad_mask_fill(im_av, (m + bw, m + bw, 124 * SS - bw, 124 * SS - bw), r - bw, rgba("#8FB2D8"), rgba("#4D6C8E"))
    ins = 16 * SS
    vgrad_mask_fill(im_av, (ins, ins, 128 * SS - ins, 128 * SS - ins), 12 * SS, rgba("#38516E"), rgba("#26384E"))
    da.rounded_rectangle((ins, ins, 128 * SS - ins, 128 * SS - ins), radius=12 * SS, outline=rgba("#1A222D"), width=3 * SS)
    save_ss(im_av, "ui_avatar_frame.png", 128, 128)

    # 战力斜切暖红琥珀飘带（参考图5/11）
    im_pw = new_ss(220, 52)
    dpw = ImageDraw.Draw(im_pw)
    pts = [(8 * SS, 6 * SS), (212 * SS, 6 * SS), (196 * SS, 46 * SS), (8 * SS, 46 * SS)]
    dpw.polygon(pts, fill=(176, 62, 24, 215))
    dpw.line([(8 * SS, 6 * SS), (212 * SS, 6 * SS)], fill=(255, 196, 110, 165), width=2 * SS)
    save_ss(im_pw, "ui_power_ribbon.png", 220, 52)

    # 深木纹铭牌条（参考图9/10 "萌芽之羽"）
    im_np = new_ss(192, 56)
    dnp = ImageDraw.Draw(im_np)
    pts = [(18 * SS, 6 * SS), (174 * SS, 6 * SS), (186 * SS, 28 * SS), (174 * SS, 50 * SS), (18 * SS, 50 * SS), (6 * SS, 28 * SS)]
    dnp.polygon(pts, fill=rgba("#6E4B32"))
    dnp.line(pts + [pts[0]], fill=rgba("#1E1510"), width=4 * SS)
    pts_in = [(22 * SS, 11 * SS), (170 * SS, 11 * SS), (179 * SS, 28 * SS), (170 * SS, 45 * SS), (22 * SS, 45 * SS), (13 * SS, 28 * SS)]
    dnp.line(pts_in + [pts_in[0]], fill=rgba("#A87C58"), width=2 * SS)
    save_ss(im_np, "ui_nameplate_brown.png", 192, 56)

    # 奶油对话气泡框（参考图5/9/11）
    im_sb = new_ss(160, 84)
    dsb = ImageDraw.Draw(im_sb)
    dsb.rounded_rectangle((4 * SS, 4 * SS, 156 * SS, 64 * SS), radius=14 * SS, fill=rgba("#FAF3E2"), outline=rgba("#231C16"), width=3 * SS)
    tail = [(70 * SS, 61 * SS), (92 * SS, 61 * SS), (81 * SS, 79 * SS)]
    dsb.polygon(tail, fill=rgba("#FAF3E2"))
    dsb.line([(70 * SS, 62 * SS), (81 * SS, 79 * SS), (92 * SS, 62 * SS)], fill=rgba("#231C16"), width=3 * SS)
    save_ss(im_sb, "ui_speech_bubble.png", 160, 84)


def cutout_rgba(cell_rgb: np.ndarray, punch_holes: bool = True) -> Image.Image:
    h, w, _ = cell_rgb.shape
    rgb = cell_rgb.astype(np.float32)
    lum = rgb.mean(axis=2)
    sat = rgb.max(axis=2) - rgb.min(axis=2)

    is_white = (lum >= 241.0) & (sat <= 18.0)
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

    dist = ndimage.distance_transform_edt(~ext_bg)
    alpha = np.clip((dist - 0.35) / 1.35, 0.0, 1.0)
    edge = (dist > 0) & (dist <= 2.2) & (lum > 180.0) & (sat < 30.0)
    whiteness = np.clip((252.0 - lum) / 48.0, 0.15, 1.0)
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


def trim_and_fit(img: Image.Image, target_w: int, target_h: int, pad: int = 6) -> Image.Image:
    arr = np.array(img)
    ys, xs = np.where(arr[:, :, 3] > 18)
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


def install_illustrated_ui_assets():
    # 1. 5 张手绘级场景/展台插画底图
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
            im = Image.open(p).convert("RGB").resize(sz, Image.Resampling.LANCZOS)
            im.save(ART / dst_name, "JPEG", quality=92)

    # 2. 胜利 / 战败皇冠双翼横幅
    sb_path = BRAIN / "ui_settlement_banners_sheet_1795331465743.jpg"
    if sb_path.exists():
        sb = np.array(Image.open(sb_path).convert("RGB"))
        sh, sw, _ = sb.shape
        mid = sh // 2
        vic = cutout_rgba(sb[:mid, :, :], punch_holes=False)
        trim_and_fit(vic, 640, 290, pad=6).save(ART / "ui_victory_header.png", "PNG")
        dft = cutout_rgba(sb[mid:, :, :], punch_holes=False)
        trim_and_fit(dft, 640, 290, pad=6).save(ART / "ui_defeat_header.png", "PNG")

    # 3. 飞翼铭牌 + 圣印羽翼 + 誓约战旗 + 耀金战备箱 (按实际安全空白切分，避免战旗枪尖跨界)
    pc_path = BRAIN / "ui_plaque_and_crests_sheet_1795331477277.jpg"
    if pc_path.exists():
        pc = np.array(Image.open(pc_path).convert("RGB"))
        ph, pw, _ = pc.shape
        mx = pw // 2
        plaque = cutout_rgba(pc[: int(ph * 0.37), :mx, :], punch_holes=False)
        trim_and_fit(plaque, 520, 136, pad=4).save(ART / "ui_plaque_winged.png", "PNG")

        wings = cutout_rgba(pc[: int(ph * 0.46), mx:, :], punch_holes=False)
        trim_and_fit(wings, 340, 260, pad=4).save(ART / "ui_crest_wings.png", "PNG")

        banner = cutout_rgba(pc[int(ph * 0.40) :, :mx, :], punch_holes=False)
        trim_and_fit(banner, 300, 330, pad=4).save(ART / "ui_crest_banner.png", "PNG")

        chest = cutout_rgba(pc[int(ph * 0.48) :, mx:, :], punch_holes=False)
        trim_and_fit(chest, 280, 260, pad=4).save(ART / "ui_crest_chest.png", "PNG")

    # 4. 底部 5 大导航徽章 + 侧边 7 大功能手绘图标 (4列 x 3行)
    ns_path = BRAIN / "ui_nav_and_side_icons_sheet_1795331488133.jpg"
    if ns_path.exists():
        ns = np.array(Image.open(ns_path).convert("RGB"))
        nh, nw, _ = ns.shape
        names = [
            ["ui_nav_recruit.png", "ui_nav_heroes.png", "ui_nav_battle.png", "ui_nav_forge.png"],
            ["ui_nav_trials.png", "ui_side_patrol.png", "ui_side_gift.png", "ui_side_quest.png"],
            ["ui_side_rank.png", "ui_side_shop.png", "ui_side_codex.png", "ui_side_gear.png"],
        ]
        for r in range(3):
            y0, y1 = int(r * nh / 3), int((r + 1) * nh / 3)
            for c in range(4):
                x0, x1 = int(c * nw / 4), int((c + 1) * nw / 4)
                nm = names[r][c]
                punch = nm in ("ui_side_rank.png", "ui_side_gear.png")
                ic = cutout_rgba(ns[y0:y1, x0:x1, :], punch_holes=punch)
                sz = 168 if nm == "ui_nav_battle.png" else 136
                trim_and_fit(ic, sz, sz, pad=6).save(ART / nm, "PNG")


def main():
    build_parchment_card()
    build_modal_shell()
    build_header_blue()
    build_subrow_and_sections()
    build_stone_tray_and_bars()
    build_merch_card()

    build_glossy_button("ui_9s_btn_yellow.png", "#FFCA24", "#FFE47A", "#C88E06")
    build_glossy_button("ui_9s_btn_green.png", "#3DD456", "#7BF08E", "#1C9632")
    build_glossy_button("ui_9s_btn_blue.png", "#3EB0F5", "#82D2FF", "#1C78BC")
    build_glossy_button("ui_9s_btn_red.png", "#F0645B", "#FFA09A", "#BA3830")
    build_glossy_button("ui_9s_btn_mint.png", "#2ACFA4", "#6CEAC8", "#159272")
    build_glossy_button("ui_9s_btn_purple.png", "#964CE0", "#BC84F6", "#6624AA")
    build_glossy_button("ui_9s_btn_gray.png", "#9AA3B0", "#BDC5D0", "#69717C")
    build_glossy_button("ui_9s_tab_active.png", "#F0CA60", "#FBE295", "#B88C28", 128, 84, 16)
    build_glossy_button("ui_9s_tab_idle.png", "#6E6258", "#85786D", "#4A413A", 128, 84, 16)

    build_rarity_slots()
    build_round_close_and_back()
    build_stat_badges_and_icons()
    install_illustrated_ui_assets()
    print("[build_ui_skin] 全部商业级 9宫格 UI 皮肤、舞台插画与手绘徽章安装完成！")


if __name__ == "__main__":
    main()
