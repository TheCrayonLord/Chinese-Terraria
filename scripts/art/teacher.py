"""Draws the teacher's sprite sheet, map head, quiz portrait and the three things she sells.

    python3 scripts/art/teacher.py

Everything is drawn at half size and doubled, like Terraria's own art. The sheet follows the layout the game
expects of a town NPC that throws things (25 frames of 40 x 56): 0 standing, 1 in the air, 2 to 15 walking,
16 and 17 talking, 18 sitting, 19 gesturing, 20 blinking, 21 to 24 throwing. The game flips the sheet when she
faces right, so she is drawn facing left: things she throws leave to the left.
"""
import os
from PIL import Image, ImageDraw

MOD = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "ChineseTerraria")
W, H = 20, 28
SKIN, SKIN2, K, WHT = (240, 200, 165), (214, 170, 138), (30, 24, 30), (245, 245, 245)
RED, RED2, GOLD, HAIR = (178, 44, 52), (140, 30, 40), (240, 200, 80), (62, 48, 66)
HAIR2, RED3, GOLD2 = (40, 30, 44), (206, 70, 74), (200, 150, 50)
COVER, PAGE = (120, 80, 50), (235, 225, 200)
LINE = (22, 14, 22)   # the dark line around everything, as on the game's own characters


def R(im, x0, y0, x1, y1, c):
    ImageDraw.Draw(im).rectangle([min(x0, x1), min(y0, y1), max(x0, x1), max(y0, y1)], fill=c)


def P(im, pts, c):
    for x, y in pts:
        im.putpixel((x, y), c)


PAL = {
    "h": (62, 48, 66), "H": (104, 84, 108), "d": (40, 30, 44),          # hair: mid, shine, shade
    "s": (240, 200, 165), "S": (212, 166, 134), "t": (190, 90, 90),     # skin, skin in shade, mouth
    "w": (245, 245, 245), "l": (84, 84, 108), "L": (200, 225, 255),     # collar, glasses frame, lens
    "r": (184, 46, 54), "R": (214, 78, 80), "q": (136, 28, 40),         # jacket: mid, light, shade
    "g": (240, 200, 80), "G": (196, 146, 48),                           # gold trim
    "b": (120, 80, 50), "B": (90, 58, 36), "p": (235, 225, 200),        # book cover, its shade, page
    "n": (52, 58, 96), "N": (78, 86, 134), "k": (34, 26, 34),           # trousers, their light side, shoes
    "x": (224, 72, 72),                                                 # hair pins
}

HEAD = [            # rows 1 to 10; she faces left
    "........hHhd........",
    ".......xhhhdx.......",
    "......hhHHhhdd......",
    ".....hhHhhhhhdd.....",
    ".....hhhssshhhd.....",
    ".....hsssssssSd.....",
    ".....hlLlslLlSd.....",
    ".....hsssssssSd.....",
    "......ssttssSd......",
    ".......sssSS........",
]
BODY = [            # rows 11 to 20: collar, jacket to the knee, without the arms
    "........rwwq........",
    "......rRgrrrqq......",
    "......rRgrrrq.......",
    "......RRgGrrq.......",
    "......RRgrrrq.......",
    "......RRgGrrq.......",
    ".......Rgrrrq.......",
    ".......RgGrrq.......",
    "......RRgrrrqq......",
    "......qqGqqqqq......",
]


def stamp(im, rows, top):
    for y, row in enumerate(rows):
        assert len(row) == W, row
        for x, ch in enumerate(row):
            if ch != "." and 0 <= top + y < H:
                im.putpixel((x, top + y), PAL[ch] + (255,))


def outline(im, floor=None):
    """A dark line, one (doubled) pixel wide, around the whole shape, tinted by what it runs along (dark red by
    the jacket, dark plum by the hair) as on the game's own characters. Nothing is drawn below the floor row,
    so her feet stay on the ground."""
    src = im.copy().load()
    for y in range(im.height):
        for x in range(im.width):
            if src[x, y][3] or (floor is not None and y > floor):
                continue
            near = [src[a, c] for a, c in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
                    if 0 <= a < im.width and 0 <= c < im.height and src[a, c][3]]
            if near:
                red, green, blue = (sum(n[k] for n in near) / len(near) for k in range(3))
                im.putpixel((x, y), (int(red * 0.22 + 8), int(green * 0.18 + 4), int(blue * 0.22 + 10), 255))
    return im


def teacher(step=0, bob=0, blink=False, arm=0, sit=False):
    """step: 0 feet together, 1 and 2 the two strides. arm: 0 book at her side, 1 to 4 raised higher, 5 thrown."""
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    b = bob
    c = PAL

    # Legs first, so the jacket's hem covers their tops.
    if sit:                                                            # knees forward
        R(im, 4, 21, 10, 22, c["n"])
        R(im, 4, 21, 10, 21, c["N"])
        R(im, 4, 23, 6, 24, c["n"])
        P(im, [(5, 23), (5, 24)], c["N"])
        R(im, 3, 25, 6, 25, c["k"])
    else:
        near, far = {0: (7, 11), 1: (6, 12), 2: (8, 10)}[step]         # where each leg's lower half starts
        R(im, 11, 21, 13, 22, c["n"])                                  # far leg
        R(im, far, 23, far + 2, 24, c["n"])
        R(im, 7, 21, 9, 22, c["n"])                                    # near leg, with light down the middle
        R(im, near, 23, near + 2, 24, c["n"])
        P(im, [(8, 21), (8, 22), (near + 1, 23), (near + 1, 24)], c["N"])
        if step == 0:
            R(im, 6, 25, 9, 25, c["k"])
            R(im, 11, 25, 14, 25, c["k"])
        elif step == 1:                                                # near foot forward, far foot back
            R(im, 4, 25, 8, 25, c["k"])
            R(im, 12, 25, 15, 25, c["k"])
        else:                                                          # legs passing each other
            R(im, 7, 25, 10, 25, c["k"])
            R(im, 9, 25, 12, 25, c["k"])

    stamp(im, BODY, 11 + b)
    head = list(HEAD)
    if blink:
        head[6] = head[6].replace("L", "S")
    stamp(im, head, 1 + b)

    # Near arm (in front of her, on the left).
    if arm == 5:                                                       # it has thrown, forwards
        R(im, 3, 12 + b, 5, 13 + b, c["r"])
        R(im, 3, 12 + b, 5, 12 + b, c["R"])
        P(im, [(2, 13 + b)], c["s"])
    else:
        R(im, 5, 13 + b, 5, 16 + b, c["r"])
        P(im, [(5, 17 + b)], c["s"])

    # Far arm, and the book it holds.
    book = None
    if arm in (0, 5):
        R(im, 13, 13 + b, 13, 16 + b, c["r"])
        R(im, 14, 13 + b, 14, 16 + b, c["q"])
        R(im, 13, 17 + b, 14, 17 + b, c["s"])
        if arm == 0:
            book = (15, 15 + b)
    else:
        top = {1: 10, 2: 9, 3: 7, 4: 5}[arm] + b
        R(im, 13, 13 + b, 13, 14 + b, c["q"])
        R(im, 14, top + 2, 14, 13 + b, c["r"])
        R(im, 15, top + 1, 15, top + 3, c["q"])
        P(im, [(15, top)], c["s"])
        book = (15, top - 4)
    if book:
        x, y = book
        R(im, x, y, x + 3, y + 3, c["b"])
        R(im, x + 1, y + 1, x + 2, y + 2, c["p"])
        P(im, [(x + 3, y + 1), (x + 3, y + 2), (x + 1, y + 3), (x + 2, y + 3), (x + 3, y + 3)], c["B"])
    return outline(im, floor=25)


def frames():
    out = [teacher(), teacher(step=1)]
    walk = [(1, 0), (1, 1), (0, 1), (0, 0), (2, 0), (2, 1), (0, 1)]    # (step, bob), played twice
    out += [teacher(step=s, bob=b) for s, b in walk + walk]
    out += [teacher(arm=1), teacher(arm=2), teacher(sit=True), teacher(arm=3), teacher(blink=True)]
    out += [teacher(arm=2), teacher(arm=3), teacher(arm=4), teacher(arm=5)]
    return out


def double(im, n=2):
    return im.resize((im.width * n, im.height * n), Image.NEAREST)


def item(art):
    """An item's picture with a spare pixel all round and the dark line in it."""
    im = Image.new("RGBA", (art.width + 2, art.height + 2), (0, 0, 0, 0))
    im.paste(art, (1, 1))
    return outline(im)


def scroll():
    im = Image.new("RGBA", (14, 14), (0, 0, 0, 0))
    R(im, 2, 1, 11, 2, COVER)
    R(im, 3, 3, 10, 10, PAGE)
    R(im, 2, 11, 11, 12, COVER)
    P(im, [(1, 1), (12, 1), (1, 12), (12, 12)], GOLD)
    R(im, 6, 4, 7, 9, RED)                                             # a red seal
    P(im, [(5, 5), (8, 5), (5, 8), (8, 8)], RED)
    return im


def bell():
    im = Image.new("RGBA", (14, 14), (0, 0, 0, 0))
    R(im, 6, 0, 7, 1, RED)
    R(im, 5, 2, 8, 3, GOLD)
    R(im, 4, 4, 9, 8, GOLD)
    R(im, 3, 9, 10, 10, GOLD)
    R(im, 2, 11, 11, 11, (200, 150, 50))
    R(im, 6, 12, 7, 13, COVER)
    R(im, 5, 5, 5, 8, (255, 235, 150))
    return im


def dictionary():
    im = Image.new("RGBA", (14, 14), (0, 0, 0, 0))
    R(im, 2, 1, 11, 12, RED)
    R(im, 2, 1, 3, 12, RED2)
    R(im, 11, 2, 12, 12, PAGE)
    R(im, 3, 12, 12, 13, PAGE)
    R(im, 5, 3, 9, 3, GOLD)                                            # a rough 字 on the cover
    R(im, 7, 3, 7, 9, GOLD)
    R(im, 5, 6, 9, 6, GOLD)
    P(im, [(6, 9), (5, 5), (9, 5)], GOLD)
    return im


def thrown_book():
    """The book in the air: the one she carries, a little larger so it can be seen."""
    im = Image.new("RGBA", (6, 6), (0, 0, 0, 0))
    R(im, 0, 0, 5, 5, PAL["b"])
    R(im, 1, 1, 4, 4, PAL["p"])
    R(im, 5, 1, 5, 5, PAL["B"])
    R(im, 1, 5, 5, 5, PAL["B"])
    P(im, [(2, 2), (3, 2), (2, 3)], PAL["r"])                           # a red mark on the cover
    return item(im)


def icon(size, scale):
    """The mod's icon: the teacher's head and shoulders in a gold-edged blue frame, like the quiz panel."""
    im = Image.new("RGBA", (size, size), (33, 43, 90, 255))
    edge = max(2, size // 40)
    R(im, 0, 0, size - 1, size - 1, (22, 14, 22))
    R(im, edge, edge, size - 1 - edge, size - 1 - edge, PAL["g"])
    R(im, 2 * edge, 2 * edge, size - 1 - 2 * edge, size - 1 - 2 * edge, (33, 43, 90))
    R(im, 2 * edge, size // 2, size - 1 - 2 * edge, size - 1 - 2 * edge, (26, 34, 74))   # a darker lower half
    face = double(teacher().crop((3, 0, 17, 14)), scale)
    im.alpha_composite(face, ((size - face.width) // 2, size - 2 * edge - face.height))
    return im


def main():
    all_frames = frames()
    assert len(all_frames) == 25
    sheet = Image.new("RGBA", (W * 2, H * 2 * len(all_frames)), (0, 0, 0, 0))
    for i, frame in enumerate(all_frames):
        sheet.paste(double(frame), (0, i * H * 2))
    sheet.save(os.path.join(MOD, "Content", "NPCs", "Laoshi.png"))

    head = teacher().crop((4, 0, 16, 11))
    double(head).save(os.path.join(MOD, "Content", "NPCs", "Laoshi_Head.png"))
    double(teacher().crop((4, 0, 16, 12)), 4).save(os.path.join(MOD, "Images", "Teacher.png"))

    for name, art in (("PraiseScroll", item(scroll())), ("QuizBell", item(bell())), ("PocketDictionary", item(dictionary()))):
        double(art).save(os.path.join(MOD, "Content", "Items", name + ".png"))

    icon(80, 5).save(os.path.join(MOD, "icon.png"))                      # shown in the game's mod list
    icon(512, 32).save(os.path.join(MOD, "icon_workshop.png"))           # shown on the Steam Workshop page
    double(thrown_book()).save(os.path.join(MOD, "Content", "Projectiles", "ThrownBook.png"))

    # A sheet for people to look at, not used by the game.
    preview = Image.new("RGBA", (25 * 44 * 2 + 8, 56 * 2 + 16 + 72), (120, 170, 230, 255))
    for i, frame in enumerate(all_frames):
        preview.alpha_composite(double(frame, 4), (8 + i * 88, 8))
    for i, art in enumerate((item(scroll()), item(bell()), item(dictionary()))):
        preview.alpha_composite(double(art, 4), (8 + i * 72, 124))
    preview.alpha_composite(double(head, 4), (240, 124))
    preview.save(os.path.join(MOD, "..", "docs", "teacher-designs", "teacher-in-game.png"))


if __name__ == "__main__":
    main()
