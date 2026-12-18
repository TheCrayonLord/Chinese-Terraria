"""Draws the things the teacher sells as the world's bosses fall, the calligraphy she sells, and the graduation cap.

    python3 scripts/art/items.py path/to/MaShanZheng-Regular.ttf

The calligraphy is written with Ma Shan Zheng, a brush typeface under the SIL Open Font License 1.1:
    https://github.com/google/fonts/tree/main/ofl/mashanzheng
Only the pictures made from it are in this repository, not the font.
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

from teacher import MOD, PAL, P, R, double, item, outline

INK, PAPER, PAPER2, ROD, ROD2, SEAL = (26, 22, 30), (238, 228, 204), (214, 200, 170), (120, 80, 50), (86, 54, 34), (196, 44, 48)
JADE, JADE2, JADE3 = (96, 190, 140), (150, 226, 180), (52, 128, 96)

# The calligraphy, in the order of the tile's styles: file name, character, pinyin, meaning.
CALLIGRAPHY = [
    ("Xue", "学", "xué", "to study"), ("Yong", "永", "yǒng", "forever"), ("Shi", "师", "shī", "teacher"),
    ("Fu", "福", "fú", "good fortune"), ("Dao", "道", "dào", "the way"), ("Long", "龙", "lóng", "dragon"),
    ("Shou", "寿", "shòu", "long life"), ("Tian", "天", "tiān", "heaven"),
]


def blank(w=14, h=14):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def brush():
    im = blank()
    for k in range(7):                                                  # bamboo handle, up to the right
        P(im, [(6 + k, 7 - k)], (196, 160, 90))
        P(im, [(7 + k, 7 - k)], (150, 112, 58))
    P(im, [(12, 0), (13, 0), (13, 1)], PAL["x"])                         # a red cord at the end
    P(im, [(5, 8), (6, 8), (5, 7)], PAL["g"])                            # the gold band
    P(im, [(4, 9), (5, 9), (4, 8), (3, 10), (4, 10), (3, 9)], (236, 230, 220))   # white hair
    P(im, [(2, 11), (3, 11), (2, 10), (1, 12), (2, 12), (1, 11), (0, 13), (1, 13)], INK)   # dipped in ink
    return im


def pendant():
    im = blank()
    P(im, [(6, 0), (7, 0), (5, 1), (8, 1), (6, 2), (7, 2)], PAL["x"])     # the cord's knot
    P(im, [(6, 3), (7, 3)], PAL["q"])
    R(im, 4, 4, 9, 9, JADE)                                             # a jade disc
    P(im, [(4, 4), (9, 4), (4, 9), (9, 9)], (0, 0, 0, 0))
    R(im, 5, 4, 7, 4, JADE2)
    R(im, 4, 5, 4, 7, JADE2)
    R(im, 9, 6, 9, 8, JADE3)
    R(im, 6, 9, 8, 9, JADE3)
    R(im, 6, 6, 7, 7, (0, 0, 0, 0))                                     # the hole in the middle
    P(im, [(6, 10), (7, 10)], PAL["q"])
    R(im, 6, 11, 7, 13, PAL["x"])                                       # tassel
    P(im, [(5, 12), (8, 12), (5, 13), (8, 13)], PAL["r"])
    return im


def masters_scroll():
    im = blank()
    R(im, 2, 1, 11, 2, PAL["g"])
    R(im, 3, 3, 10, 10, PAPER)
    R(im, 2, 11, 11, 12, PAL["g"])
    R(im, 2, 2, 11, 2, PAL["G"])
    R(im, 2, 12, 11, 12, PAL["G"])
    P(im, [(1, 1), (12, 1), (1, 12), (12, 12)], PAL["x"])
    R(im, 5, 4, 8, 4, INK)                                              # a line of writing
    R(im, 5, 6, 7, 6, INK)
    R(im, 6, 8, 8, 9, SEAL)                                             # and a seal
    R(im, 10, 3, 10, 10, PAPER2)
    return im


def ink_stone():
    im = blank()
    R(im, 1, 5, 11, 11, (58, 54, 66))                                   # the stone
    R(im, 1, 5, 11, 5, (92, 88, 102))
    R(im, 1, 11, 11, 11, (38, 34, 46))
    R(im, 3, 7, 9, 9, INK)                                              # the well of ink
    P(im, [(4, 7), (5, 7)], (70, 80, 120))
    R(im, 9, 1, 12, 3, (40, 36, 48))                                    # an ink stick resting on it
    R(im, 9, 1, 12, 1, PAL["g"])
    R(im, 10, 4, 11, 6, (40, 36, 48))
    return im


def fan(size=16):
    """An open folding fan, seen from the front: red paper, gold ribs, the pivot at the bottom."""
    im = blank(size, size)
    cx, cy = size / 2 - 0.5, size - 2.5
    for y in range(size):
        for x in range(size):
            dx, dy = x - cx, y - cy
            d = (dx * dx + dy * dy) ** 0.5
            if dy <= -abs(dx) * 0.35 and d <= size * 0.78:
                if d >= size * 0.36:
                    rib = int((dx / max(d, 0.1)) * 6 + 60) % 2 == 0
                    im.putpixel((x, y), (PAL["r"] if rib else PAL["R"]) + (255,))
                    if d >= size * 0.72:
                        im.putpixel((x, y), PAL["g"] + (255,))
                elif d >= 1.5:
                    im.putpixel((x, y), ((150, 112, 58) if (x + y) % 2 else (196, 160, 90)) + (255,))
    R(im, int(cx), int(cy), int(cx) + 1, int(cy) + 1, PAL["G"])
    return im


def cap_icon():
    im = blank()
    R(im, 1, 4, 12, 5, (38, 36, 52))                                    # the board
    R(im, 1, 4, 12, 4, (72, 70, 96))
    R(im, 3, 6, 10, 9, (38, 36, 52))                                    # the cap under it
    R(im, 3, 9, 10, 9, (24, 22, 34))
    P(im, [(6, 3), (7, 3)], PAL["g"])                                    # button and tassel
    R(im, 11, 5, 11, 9, PAL["g"])
    P(im, [(11, 10), (10, 10), (12, 10)], PAL["G"])
    return im


def cap_head_sheet():
    """The cap as worn: 20 frames of 40 x 56, the player facing right. The head is two pixels higher in the
    walking frames 7 to 9 and 14 to 16."""
    sheet = Image.new("RGBA", (40, 56 * 20), (0, 0, 0, 0))
    for frame in range(20):
        im = blank(20, 28)
        up = 1 if frame in (7, 8, 9, 14, 15, 16) else 0
        y = 4 - up
        R(im, 4, y, 16, y + 1, (38, 36, 52))                            # the board, wider than the head
        R(im, 4, y, 16, y, (72, 70, 96))
        R(im, 6, y + 2, 14, y + 3, (38, 36, 52))                        # the cap
        R(im, 6, y + 3, 14, y + 3, (24, 22, 34))
        P(im, [(10, y - 1)], PAL["g"])
        R(im, 5, y + 1, 5, y + 5, PAL["g"])                             # the tassel hangs behind her
        P(im, [(5, y + 6), (4, y + 6)], PAL["G"])
        sheet.paste(double(outline(im)), (0, frame * 56))
    return sheet


def buff_icon(draw_symbol, back):
    im = blank(16, 16)
    R(im, 0, 0, 15, 15, (22, 14, 22))
    R(im, 1, 1, 14, 14, back)
    R(im, 1, 1, 14, 1, tuple(min(255, c + 40) for c in back))
    draw_symbol(im)
    return double(im)


def written(font_path, character, size):
    """The character in brush writing, as hard-edged ink: (image, mask)."""
    font = ImageFont.truetype(font_path, size)
    box = font.getbbox(character)
    mask = Image.new("L", (box[2] - box[0] + 2, box[3] - box[1] + 2), 0)
    ImageDraw.Draw(mask).text((1 - box[0], 1 - box[1]), character, font=font, fill=255)
    return mask.point(lambda v: 255 if v >= 110 else 0)


def hanging(font_path, character):
    """A hanging scroll, 48 x 48: rods above and below, the character on paper, a red seal."""
    im = Image.new("RGBA", (48, 48), (0, 0, 0, 0))
    R(im, 2, 0, 45, 3, ROD)
    R(im, 2, 2, 45, 3, ROD2)
    R(im, 0, 0, 1, 3, PAL["g"])
    R(im, 46, 0, 47, 3, PAL["g"])
    R(im, 4, 4, 43, 43, PAPER)
    R(im, 4, 4, 5, 43, PAPER2)
    R(im, 42, 4, 43, 43, PAPER2)
    R(im, 2, 44, 45, 47, ROD)
    R(im, 2, 46, 45, 47, ROD2)
    R(im, 0, 44, 1, 47, PAL["g"])
    R(im, 46, 44, 47, 47, PAL["g"])
    mask = written(font_path, character, 34)
    ink = Image.new("RGBA", mask.size, INK + (255,))
    im.paste(ink, ((48 - mask.width) // 2, 5 + (36 - mask.height) // 2), mask)
    R(im, 36, 36, 39, 39, SEAL)                                         # the seal
    P(im, [(37, 37), (38, 38)], PAPER)
    return im


def hanging_icon(font_path, character):
    """The same scroll as it looks in the inventory, 32 x 32."""
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    R(im, 4, 2, 27, 5, ROD)
    R(im, 4, 4, 27, 5, ROD2)
    R(im, 6, 6, 25, 25, PAPER)
    R(im, 24, 6, 25, 25, PAPER2)
    R(im, 4, 26, 27, 29, ROD)
    R(im, 4, 28, 27, 29, ROD2)
    mask = written(font_path, character, 19)
    ink = Image.new("RGBA", mask.size, INK + (255,))
    im.paste(ink, ((32 - mask.width) // 2, 6 + (20 - mask.height) // 2), mask)
    line = outline(im.resize((16, 16), Image.NEAREST))                  # only to find where the dark line goes
    line = line.resize((32, 32), Image.NEAREST)
    line.alpha_composite(im)
    return line


def tile_sheet(pictures):
    """Each 48 x 48 picture cut into nine 16 x 16 tiles with the two spare pixels the game expects after each."""
    sheet = Image.new("RGBA", (54 * len(pictures), 54), (0, 0, 0, 0))
    for n, picture in enumerate(pictures):
        for ty in range(3):
            for tx in range(3):
                sheet.paste(picture.crop((tx * 16, ty * 16, tx * 16 + 16, ty * 16 + 16)), (n * 54 + tx * 18, ty * 18))
    return sheet


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    font_path = sys.argv[1]
    items = os.path.join(MOD, "Content", "Items")
    for name, art in (("ScholarsBrush", brush()), ("JadePendant", pendant()), ("MastersScroll", masters_scroll()),
                      ("InkStone", ink_stone()), ("GraduationCap", cap_icon())):
        double(item(art)).save(os.path.join(items, name + ".png"))
    double(item(fan())).save(os.path.join(items, "TeachersFan.png"))
    double(item(fan())).save(os.path.join(MOD, "Content", "Projectiles", "ThrownFan.png"))
    cap_head_sheet().save(os.path.join(items, "GraduationCap_Head.png"))

    def gold_scroll(im):
        im.alpha_composite(masters_scroll().crop((1, 1, 13, 13)), (2, 2))

    def brush_mark(im):
        im.alpha_composite(brush().crop((0, 0, 14, 14)), (1, 1))

    buff_icon(gold_scroll, (86, 50, 120)).save(os.path.join(MOD, "Content", "Buffs", "MastersPraise.png"))
    buff_icon(brush_mark, (60, 110, 96)).save(os.path.join(MOD, "Content", "Buffs", "ScholarsCalm.png"))

    pictures = [hanging(font_path, character) for _, character, _, _ in CALLIGRAPHY]
    tile_sheet(pictures).save(os.path.join(MOD, "Content", "Tiles", "Calligraphy.png"))
    for (name, character, _, _), picture in zip(CALLIGRAPHY, pictures):
        hanging_icon(font_path, character).save(os.path.join(items, "Calligraphy" + name + ".png"))

    # A sheet for people to look at, not used by the game.
    preview = Image.new("RGBA", (8 * 56 + 8, 56 + 40 + 44 + 60), (120, 170, 230, 255))
    for n, picture in enumerate(pictures):
        preview.alpha_composite(picture, (8 + n * 56, 6))
        preview.alpha_composite(hanging_icon(font_path, CALLIGRAPHY[n][1]), (16 + n * 56, 60))
    for n, name in enumerate(("ScholarsBrush", "JadePendant", "InkStone", "MastersScroll", "TeachersFan", "GraduationCap")):
        preview.alpha_composite(Image.open(os.path.join(items, name + ".png")), (8 + n * 40, 100))
    preview.alpha_composite(Image.open(os.path.join(MOD, "Content", "Buffs", "MastersPraise.png")), (260, 100))
    preview.alpha_composite(Image.open(os.path.join(MOD, "Content", "Buffs", "ScholarsCalm.png")), (300, 100))
    head = cap_head_sheet()
    preview.alpha_composite(head.crop((0, 0, 40, 56)), (350, 96))
    preview.alpha_composite(head.crop((0, 7 * 56, 40, 8 * 56)), (400, 96))
    preview.resize((preview.width * 3, preview.height * 3), Image.NEAREST).save(
        os.path.join(MOD, "..", "docs", "teacher-designs", "shop-items.png"))


if __name__ == "__main__":
    main()
