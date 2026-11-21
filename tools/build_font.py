"""把思源黑体可变字体定成三个字重（标题 Heavy 750、正文 Bold 570、招式特写 Brush/Display 900），
再裁成游戏内实际用到的字（扫描 Assets/Scripts、Tests、Editor 里的非 ASCII 字符 + ASCII），输出到 Resources/Fonts。

用法：/opt/homebrew/bin/uv run --with fonttools python3 tools/build_font.py
依赖：fontTools
"""
import pathlib
import re
import shutil

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

ROOT = pathlib.Path(__file__).resolve().parent.parent
VF_CANDIDATES = [
    ROOT.parent / "game_assets" / "code_2" / "fonts" / "NotoSansSC-VF.ttf",
    ROOT.parent / "game_assets" / "black-rosa" / "字体" / "NotoSansSC[wght].ttf",
]
OUT = ROOT / "Assets" / "Resources" / "Fonts"
LICENSES = ROOT / "LICENSES"

# (输出名, 字重, 改名后的家族名)。OFL 字体改动后要换家族名。
FONTS = [
    ("Heavy.ttf", 750, "Wujin Heavy"),
    ("Bold.ttf", 570, "Wujin Bold"),
    ("Brush.ttf", 900, "Wujin Display"),
]

EXTRA = (
    "，。！？、：；「」『』（）【】《》—…·★☆◆◇▲▼◀▶↑↓←→♂♀"
    "×÷＋－±％‰✓!?•"
    "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"
)


def find_vf() -> pathlib.Path:
    for p in VF_CANDIDATES:
        if p.exists():
            return p
    raise FileNotFoundError(f"未找到思源黑体可变字体，已查找: {VF_CANDIDATES}")


def collect_chars() -> str:
    chars = set(chr(c) for c in range(0x20, 0x7F))
    chars.update(EXTRA)
    for folder in ("Scripts", "Tests", "Editor"):
        base = ROOT / "Assets" / folder
        if not base.exists():
            continue
        for p in base.rglob("*.cs"):
            for m in re.finditer(r"[^\x00-\x7F]", p.read_text(encoding="utf-8")):
                chars.add(m.group(0))
    return "".join(sorted(chars))


def rename(font: TTFont, family: str) -> None:
    ps = family.replace(" ", "")
    for rec in font["name"].names:
        if rec.nameID in (1, 4, 16, 21):
            rec.string = family
        elif rec.nameID in (3, 6, 20):
            rec.string = ps
        elif rec.nameID in (2, 17, 22):
            rec.string = "Regular"


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    LICENSES.mkdir(exist_ok=True)
    vf_path = find_vf()
    text = collect_chars()
    for dst, weight, family in FONTS:
        vf = TTFont(vf_path)
        font = instancer.instantiateVariableFont(vf, {"wght": weight})
        cmap = font.getBestCmap()
        missing = [c for c in text if ord(c) not in cmap and not c.isspace()]
        opts = subset.Options()
        opts.layout_features = ["*"]
        opts.name_IDs = ["*"]
        opts.name_languages = ["*"]
        opts.notdef_outline = True
        sub = subset.Subsetter(opts)
        sub.populate(text=text)
        sub.subset(font)
        rename(font, family)
        font.save(OUT / dst)
        size = (OUT / dst).stat().st_size // 1024
        print(f"{dst}: {len(text)} 字, {size} KB, 缺字 {''.join(missing) or '无'}")

    ofl_src = vf_path.parent / "OFL-NotoSansSC.txt"
    if ofl_src.exists():
        shutil.copy(ofl_src, LICENSES / "OFL-NotoSansSC.txt")

    num_src = ROOT.parent / "game_assets" / "code_2" / "fonts" / "LilitaOne-Regular.ttf"
    num_dst = OUT / "Number.ttf"
    if num_src.exists():
        font = TTFont(num_src)
        want = "".join(chr(c) for c in range(0x20, 0x7F)) + "×"
        opts = subset.Options()
        opts.layout_features = ["*"]
        opts.name_IDs = ["*"]
        opts.name_languages = ["*"]
        opts.notdef_outline = True
        sub = subset.Subsetter(opts)
        sub.populate(text=want)
        sub.subset(font)
        rename(font, "Wujin Number")
        font.save(num_dst)
    elif num_dst.exists():
        font = TTFont(num_dst)
        rename(font, "Wujin Number")
        font.save(num_dst)
    if num_dst.exists():
        print(f"Number.ttf: {(num_dst.stat().st_size // 1024)} KB (Wujin Number)")


if __name__ == "__main__":
    main()
