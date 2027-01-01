"""Accessoires F4 originaux, sans données du jeu. Python + Pillow, police Arial Bold.
Repère de la main : mm, Y vers le haut, Z vers le spectateur. Un seul rendu par objet.
Relancer depuis la racine : python run/objets/roleplay.py
"""
from math import cos, sin, pi, hypot
from pathlib import Path
import struct
from PIL import Image, ImageDraw, ImageFont

out = Path(__file__).resolve().parents[2] / 'assets' / 'roleplay'
out.mkdir(exist_ok=True)
image = Image.new('RGB', (1024, 512), '#20232a')
draw = ImageDraw.Draw(image)
white, black, shell = '#fffaf0', '#14151a', '#333841'
steel, red, darkred = '#b5bcbf', '#d82c25', '#971f20'


def label(x, y, text, size, color=white):
    draw.text((x, y), text, font=ImageFont.truetype('arialbd.ttf', size), fill=color, anchor='mm')


# Couvercle de la mallette et plastron du talkie-walkie.
kit = (8, 8, 504, 298)
draw.rectangle((0, 0, 511, 310), red)
draw.rounded_rectangle(kit, 25, '#e3362d', outline=darkred, width=4)
draw.rounded_rectangle((20, 20, 492, 286), 17, outline='#fc7561', width=3)
draw.rounded_rectangle((44, 55, 468, 251), 13, darkred)
draw.rounded_rectangle((44, 52, 468, 248), 13, red, outline=white, width=4)
draw.rectangle((69, 129, 195, 171), white)
draw.rectangle((111, 87, 153, 213), white)
label(326, 126, 'ENSIAPU', 47)
draw.line((226, 160, 425, 160), white, 3)
label(326, 186, 'FÖRSTA HJÄLPEN', 22)
radio = (532, 8, 736, 504)
draw.rounded_rectangle(radio, 22, shell, outline=black, width=7)
draw.rounded_rectangle((546, 28, 722, 124), 8, black)
draw.rectangle((554, 36, 714, 116), '#a2bc86')
label(634, 59, 'VHF    RX    IIII', 19, '#233934')
label(634, 92, '155.250', 36, '#233934')
label(634, 150, 'S U O M I   •   R X', 15)
for y in range(176, 323, 21):
    draw.rounded_rectangle((553, y, 715, y + 14), 6, '#616773')
    draw.rounded_rectangle((553, y, 715, y + 11), 5, black)
for i, text in enumerate(('CH', '+', '–', '1', '2', '3', '4', '5', '6')):
    x, y = 580 + i % 3 * 54, 366 + i // 3 * 47
    draw.rounded_rectangle((x-23, y-18, x+23, y+20), 7, '#e5722b' if not i else black)
    label(x, y, text, 20)
# Disque de secours uniquement si la scène ne contient plus le panneau de la police.
stop = (762, 8, 1014, 260)
draw.rectangle((754, 0, 1023, 268), red)
draw.ellipse((772, 18, 1004, 250), outline=white, width=10)
label(888, 132, 'STOP', 72)

# Pavés de couleur espacés pour les mipmaps. La carte reçoit sa texture en jeu.
colors = {}
vertices, indices = [], []


def uv(paint, u=.5, v=.5):
    if paint == 'licence':
        return u, v
    if isinstance(paint, str):
        if paint not in colors:
            x = len(colors) * 64
            draw.rectangle((x, 360, x+63, 423), paint)
            colors[paint] = (x+32, 392)
        x, y = colors[paint]
    else:
        l, t, r, b = paint
        x, y = l + u*(r-l), b - v*(b-t)
    return x / image.width, 1 - y / image.height


def solid(x, y, z, w, h, d, radius, color, face=None, back=None, bevel=0, vertical=False, segments=3):
    """Contour arrondi extrudé suivant Z (Y pour l'antenne et les molettes)."""
    def point(a, b, c, nx, ny, nz, tex):
        if vertical:
            b, c, ny, nz = c, -b, nz, -ny
        vertices.append(((x+a, y+b, z+c), (nx, ny, nz), tex))

    # Coins dans le sens trigonométrique, normales radiales.
    ring = []
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for j in range(segments+1):
            angle = (k + j/segments) * pi/2
            nx, ny = cos(angle), sin(angle)
            a = sx*(w/2-radius) + radius*nx
            b = sy*(h/2-radius) + radius*ny
            if not ring or hypot(a-ring[-1][0], b-ring[-1][1]) > .001:
                ring.append((a, b, nx, ny))
    if hypot(ring[0][0]-ring[-1][0], ring[0][1]-ring[-1][1]) < .001:
        ring.pop()
    n = len(ring)
    for side, paint in ((1, face), (-1, back)):
        start = len(vertices)
        point(0, 0, side*d/2, 0, 0, side, uv(paint or color))
        for j, (a, b, nx, ny) in enumerate(ring):
            point(a-bevel*nx, b-bevel*ny, side*d/2, 0, 0, side, uv(paint or color, .5-side*a/w, .5+b/h))
            indices.extend((start, start+1+j, start+1+(j+side)%n))
    levels = [(0, -d/2+bevel), (0, d/2-bevel)]
    if bevel:
        levels = [(bevel, -d/2)] + levels + [(bevel, d/2)]
    for (r1, z1), (r2, z2) in zip(levels, levels[1:]):
        start = len(vertices)
        length = hypot(z2-z1, r2-r1)
        s = (z2-z1)/length
        for j, (a, b, nx, ny) in enumerate(ring):
            for r, depth in ((r1, z1), (r2, z2)):
                point(a-r*nx, b-r*ny, depth, nx*s, ny*s, (r2-r1)/length, uv(color))
            i, k = start+2*j, start+2*((j+1)%n)
            indices.extend((i, k, i+1, k, k+1, i+1))


def save(name):
    with (out / (name+'.mwm')).open('wb') as f:
        f.write(struct.pack('<4sii', b'MWM1', 1, len(vertices)))
        for field in zip(*vertices):
            for values in field:
                f.write(struct.pack('<'+'f'*len(values), *values))
        f.write(struct.pack('<i', len(indices)))
        f.write(struct.pack('<'+'i'*len(indices), *indices))
        f.write(struct.pack('<3f', 1, 1, 1))
    print(name, len(vertices), 'sommets,', len(indices)//3, 'triangles')
    vertices.clear()
    indices.clear()


solid(-46, 63, 0, 156, 104, 2, 6, 'licence', segments=5)
save('card')
solid(0, 324, 0, 252, 252, 12, 126, darkred, stop, stop, 2, segments=12)
solid(0, 83, -9, 30, 30, 310, 15, black, vertical=True)
save('stop')

# Coque, joint, fermoirs à bascule, pieds et poignée à deux attaches.
solid(0, -158, 0, 304, 202, 19, 26, black, bevel=3)
for s in (-1, 1):
    solid(0, -158, s*32, 300, 198, 54, 24, red, bevel=9, segments=5)
    solid(0, -158, s*59, 252, 147, 4, 14, darkred, kit, kit, 1)
    solid(s*94, -65, 0, 39, 19, 66, 6, black, bevel=3)
    solid(s*94, -60, 0, 26, 14, 52, 4, steel, bevel=2)
    solid(s*99, -258, 0, 38, 14, 69, 5, black)
    solid(s*57, -33, 0, 17, 62, 23, 7, shell, bevel=3)
    solid(s*57, -55, 0, 27, 19, 31, 6, black, bevel=3)
solid(0, -4, 0, 130, 22, 25, 9, black, bevel=4)
save('kit')

# Boîtier, batterie amovible, touche d'émission, antenne, volume et sélecteur.
solid(0, 30, 0, 73, 168, 48, 10, black, bevel=5)
solid(0, 31, 24, 68, 160, 8, 8, shell, radio, bevel=2)
solid(0, 5, -24, 66, 105, 14, 8, shell, bevel=3)
solid(0, 30, -35, 32, 93, 8, 5, black, bevel=2)
solid(-36, 57, 0, 8, 41, 24, 3, '#e5722b', bevel=2)
for y in range(-36, 23, 10):
    for x in (-36, 36):
        solid(x, y, 0, 5, 5, 34, 2, shell, segments=1)
for x, y, diameter, height, color in ((-23, 120, 18, 20, shell), (-23, 197, 10, 145, black),
                                      (1, 121, 18, 17, shell), (23, 123, 18, 21, shell),
                                      (23, 133, 16, 3, '#e5722b'), (1, 130, 16, 3, steel)):
    solid(x, y, 0, diameter, diameter, height, diameter/2, color, vertical=True)
save('radio')
image.save(out / 'items.png')
