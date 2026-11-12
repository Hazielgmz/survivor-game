"""Extract the supplied 5x4 contact sheet and synthesize 24 nearest-neighbour frames.
Usage: python generate_enemy_sheets.py SOURCE --output DIRECTORY [--preview PATH]
Requires Pillow, numpy, opencv-python-headless. No Unity metadata is written here.
"""
import argparse
import json
from pathlib import Path
import cv2
import numpy as np
from PIL import Image, ImageDraw
from enemy_articulation import frames as articulated_frames, RIGS

CELL = 128
BOTTOM = 2
ROWS = ['WALK', 'ATTACK', 'SPAWN', 'DEATH']


def extract(image, box):
    rgb = np.array(image.crop(box).convert('RGB'))
    r, g, b = [rgb[:, :, i].astype(np.int16) for i in range(3)]
    # The source background is cool purple; use chroma AND brightness as seeds,
    # then graph-cut spatial continuity retains dark outlines and interior shadows.
    seed = (np.maximum.reduce([r, g, b]) > 91) | (r-b > 19) | (g-b > 10)
    dark_ink = (b <= r+1) & (b <= g+3) & (np.maximum.reduce([r,g,b]) < 78)
    colour_seed = seed.copy()
    blue_ink = (g > r+12) & (b > g+2)
    seed |= dark_ink | blue_ink
    neighbourhood = cv2.dilate(seed.astype('uint8'), np.ones((9, 9), 'uint8')) != 0
    mask = np.full(seed.shape, cv2.GC_BGD, dtype='uint8')
    mask[neighbourhood] = cv2.GC_PR_FGD
    mask[seed] = cv2.GC_FGD
    purple = (b > r+2) & (b > g+5) & (np.maximum.reduce([r,g,b]) < 86)
    mask[purple & ~blue_ink] = cv2.GC_BGD
    mask[:1] = mask[-1:] = cv2.GC_BGD
    mask[:, :1] = mask[:, -1:] = cv2.GC_BGD
    cv2.setRNGSeed(73)
    cv2.grabCut(rgb, mask, None, np.zeros((1, 65)), np.zeros((1, 65)), 6, cv2.GC_INIT_WITH_MASK)
    alpha = ((mask == cv2.GC_FGD) | (mask == cv2.GC_PR_FGD)).astype('uint8')
    # Retain disconnected sparkles, but reject components unsupported by a colour seed.
    count, labels, stats, _ = cv2.connectedComponentsWithStats(alpha, 8)
    for i in range(1, count):
        part = labels == i
        if stats[i, cv2.CC_STAT_AREA] < 2 or not np.any(colour_seed & part):
            alpha[part] = 0
    rgba = np.dstack([rgb, alpha*255])
    rgba[alpha == 0] = 0
    sprite = Image.fromarray(rgba, 'RGBA')
    bounds = sprite.getbbox()
    if bounds is None:
        raise ValueError('Empty extraction: ' + str(box))
    sprite = sprite.crop(bounds)
    scale = min(1, 96 / max(sprite.size))
    sprite = sprite.resize(tuple(max(1, round(s*scale)) for s in sprite.size), Image.Resampling.NEAREST)
    return sprite, bounds


def frame(sprite, sx=1, sy=1, angle=0, dx=0, lift=0, tint=None, reveal=1, opacity=1, dissolve=0, seed=0):
    s = sprite.resize((max(1, round(sprite.width*sx)), max(1, round(sprite.height*sy))), Image.Resampling.NEAREST)
    if angle:
        s = s.rotate(angle, resample=Image.Resampling.NEAREST, expand=True)
    if s.getbbox():
        s = s.crop(s.getbbox())
    data = np.array(s)
    if tint is not None:
        data[:, :, :3] = np.clip(data[:, :, :3].astype(float) * np.array(tint), 0, 255).astype('uint8')
    if reveal < 1:
        data[:round(s.height*(1-reveal)), :, 3] = 0
    if dissolve:
        noise = np.random.RandomState(seed).random_sample(data.shape[:2])
        data[noise < dissolve, 3] = 0
    data[:, :, 3] = (data[:, :, 3].astype(float)*opacity).astype('uint8')
    data[data[:, :, 3] == 0] = 0
    result = Image.new('RGBA', (CELL, CELL))
    x = (CELL-s.width)//2+dx
    y = CELL-BOTTOM-s.height-lift
    assert x >= 0 and y >= 0 and x+s.width <= CELL and y+s.height <= CELL-BOTTOM, 'Animation exceeds cell'
    result.alpha_composite(Image.fromarray(data), (x, y))
    return result


def generate(source, output, preview):
    image = Image.open(source).convert('RGB')
    # Grid bounds calibrated to this promotional image; scaled for equal-aspect exports.
    xs = [123, 232, 342, 455, 566, 682]
    ys = [143, 252, 367, 478, 597]
    xs = [round(x*image.width/794) for x in xs]
    ys = [round(y*image.height/630) for y in ys]
    output.mkdir(parents=True, exist_ok=True)
    (output/'Base_Sprites').mkdir(exist_ok=True)
    metadata = dict(cell_width=CELL, cell_height=CELL, columns=6, rows=ROWS,
                    sheet_width=768, sheet_height=512, row_origin='top', bottom_margin_pixels=BOTTOM,
                    unity_pivot=[0.5, BOTTOM/CELL], pixels_per_unit=48, interpolation='NEAREST', enemies=[])
    contact = Image.new('RGB', (5*CELL, 4*(CELL+20)), '#c4c4c4')
    draw = ImageDraw.Draw(contact)
    for index in range(20):
        row, col = divmod(index, 5)
        box = (xs[col], ys[row], xs[col+1], ys[row+1])
        sprite, bounds = extract(image, box)
        name = 'Enemy_%02d' % (index+1)
        base = frame(sprite)
        base.save(output/'Base_Sprites'/(name+'.png'))
        frames = articulated_frames(base,index+1)
        for f in range(6):
            scale=[.3,.44,.58,.72,.86,1][f]
            brightness=.35+.65*f/5
            frames.append(frame(sprite,sx=scale,sy=scale,reveal=(f+1)/6,tint=[brightness]*3))
        for f in range(6):
            frames.append(frame(sprite,sx=1+.12*f/5,sy=[1,.86,.62,.35,.15,.05][f],
                                tint=[.9,.45,.4] if f<2 else [.4]*3,
                                dissolve=[0,0,.2,.45,.75,1][f],opacity=[1,1,.85,.6,.3,0][f],seed=index))
        sheet = Image.new('RGBA', (6*CELL, 4*CELL))
        for i, im in enumerate(frames):
            sheet.paste(im, ((i%6)*CELL,(i//6)*CELL))
        sheet.save(output/(name+'_Sheet.png'))
        assert frames[-1].getbbox() is None
        assert base.getbbox()[3] == CELL-BOTTOM
        metadata['enemies'].append(dict(name=name,source_box=box,extracted_bounds=bounds,
                                        base_size=list(sprite.size),sheet=name+'_Sheet.png',rig=RIGS[index+1][0]))
        contact.paste(base, (col*CELL,row*(CELL+20)),base)
        draw.text((col*CELL+5,row*(CELL+20)+CELL),name,fill='black')
    (output/'metadata.json').write_text(json.dumps(metadata,indent=2),encoding='utf-8')
    if preview:
        contact.save(preview)
    pngs=list(output.rglob('*.png'))
    assert len(pngs)==40, 'Expected exactly 40 PNG outputs'
    for path in pngs:
        with Image.open(path) as check:
            assert check.mode=='RGBA'
            assert check.size==((128,128) if path.parent.name=='Base_Sprites' else (768,512))
    print('Validated: 20 sheets, 20 bases, 480 frames; 40 RGBA PNG files.')


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('source',type=Path)
    parser.add_argument('--output',type=Path,required=True)
    parser.add_argument('--preview',type=Path)
    args=parser.parse_args()
    generate(args.source,args.output,args.preview)
