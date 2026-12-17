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


def outline(im, floor=None):
    """A dark line, one (doubled) pixel wide, around the whole shape. Nothing is drawn below the floor row, so
    her feet stay on the ground."""
    src = im.copy().load()
    for y in range(im.height):
        for x in range(im.width):
            if src[x, y][3] or (floor is not None and y > floor):
                continue
            near = ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
            if any(0 <= a < im.width and 0 <= c < im.height and src[a, c][3] for a, c in near):
                im.putpixel((x, y), LINE + (255,))
    return im


def teacher(step=0, bob=0, blink=False, arm=0, sit=False):
    """step: 0 feet together, 1 and 2 the two strides. arm: 0 book at her side, 1 to 4 raised higher, 5 thrown."""
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    b = bob
    R(im, 8, 1 + b, 11, 2 + b, HAIR)                                   # bun (one row is left above it for the line)
    P(im, [(7, 2 + b), (12, 2 + b)], (200, 60, 60))                    # hair pin
    R(im, 6, 3 + b, 13, 5 + b, HAIR)
    R(im, 7, 4 + b, 12, 9 + b, SKIN)
    R(im, 7, 9 + b, 12, 9 + b, SKIN2)
    if blink:
        P(im, [(8, 6 + b), (11, 6 + b)], SKIN2)
    else:
        P(im, [(8, 6 + b), (11, 6 + b)], (200, 225, 255))
    P(im, [(7, 6 + b), (9, 6 + b), (10, 6 + b), (12, 6 + b)], (90, 90, 110))   # glasses
    P(im, [(9, 8 + b), (10, 8 + b)], (190, 90, 90))
    R(im, 6, 4 + b, 6, 8 + b, HAIR)
    R(im, 13, 4 + b, 13, 8 + b, HAIR)
    R(im, 7, 4 + b, 12, 4 + b, HAIR)
    P(im, [(9, 1 + b), (8, 3 + b), (9, 3 + b)], (96, 78, 100))          # a shine on the hair
    R(im, 13, 3 + b, 13, 8 + b, HAIR2)                                 # the far side of the hair, in shade
    P(im, [(11, 1 + b), (11, 2 + b)], HAIR2)
    P(im, [(12, 7 + b), (12, 8 + b)], SKIN2)                           # and of the face

    hem = 21 if sit else 23
    R(im, 6, 10 + b, 13, hem, RED)                                     # robe
    R(im, 6, hem - 1, 13, hem, RED2)
    R(im, 9, 10 + b, 10, 10 + b, WHT)                                  # collar
    R(im, 9, 11 + b, 9, hem, GOLD)
    P(im, [(8, 13 + b), (8, 16 + b), (8, 19 + b)], GOLD)
    R(im, 12, 11 + b, 13, hem - 2, RED2)                               # the far side of the robe, in shade
    R(im, 7, 11 + b, 7, hem - 2, RED3)                                 # light down the near side
    R(im, 5, 11 + b, 5, 16 + b, RED3)                                  # left sleeve
    R(im, 6, 12 + b, 6, 16 + b, RED2)                                  # the line between sleeve and robe
    P(im, [(5, 17 + b)], SKIN)

    # Right arm and the book.
    if arm == 0:
        R(im, 14, 11 + b, 14, 16 + b, RED)
        P(im, [(14, 17 + b)], SKIN)
        book = (14, 14 + b)
    elif arm == 5:
        R(im, 14, 11 + b, 14, 15 + b, RED)                               # the far arm stays down
        R(im, 3, 11 + b, 5, 12 + b, RED)                                 # the near arm has thrown, forwards
        P(im, [(2, 12 + b)], SKIN)
        book = None
    else:
        top = {1: 10, 2: 9, 3: 7, 4: 5}[arm] + b
        R(im, 14, top + 2, 14, 12 + b, RED)
        R(im, 15, top + 1, 15, top + 3, RED)
        P(im, [(15, top)], SKIN)
        book = (15, top - 4)
    if book:
        x, y = book
        R(im, x, y, x + 3, y + 3, COVER)
        R(im, x + 1, y + 1, x + 2, y + 2, PAGE)
        P(im, [(x + 3, y + 1), (x + 3, y + 2), (x + 1, y + 3), (x + 2, y + 3)], (92, 58, 36))

    if sit:                                                            # knees forward
        R(im, 3, 20, 8, 22, RED)
        R(im, 3, 22, 8, 22, RED2)
        R(im, 3, 23, 5, 25, RED2)
        R(im, 2, 25, 5, 25, K)
    elif step == 0:
        R(im, 7, 24, 12, 24, RED2)
        R(im, 7, 25, 9, 25, K)
        R(im, 10, 25, 12, 25, K)
    else:
        R(im, 6, 24, 8, 24, RED2)
        R(im, 11, 24, 13, 24, RED2)
        if step == 1:
            R(im, 4, 25, 7, 25, K)
            R(im, 11, 25, 13, 25, K)
        else:
            R(im, 6, 25, 8, 25, K)
            R(im, 12, 25, 15, 25, K)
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

    # A sheet for people to look at, not used by the game.
    preview = Image.new("RGBA", (25 * 44 * 2 + 8, 56 * 2 + 16 + 64), (46, 56, 104, 255))
    for i, frame in enumerate(all_frames):
        preview.alpha_composite(double(frame, 4), (8 + i * 88, 8))
    for i, art in enumerate((item(scroll()), item(bell()), item(dictionary()))):
        preview.alpha_composite(double(art, 4), (8 + i * 72, 124))
    preview.alpha_composite(double(head, 4), (240, 124))
    preview.save(os.path.join(MOD, "..", "docs", "teacher-designs", "teacher-in-game.png"))


if __name__ == "__main__":
    main()
