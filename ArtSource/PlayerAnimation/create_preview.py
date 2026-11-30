"""Assemble Blender-rendered PNGs into comparison GIFs using Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 24)
rows = {}
for clip in ('Move', 'Fall'):
    paths = sorted((HERE / 'PreviewFrames').glob(clip + '_*.png'))
    assert len(paths) == 20, (clip, len(paths))
    rows[clip] = [Image.open(p).convert('RGB') for p in paths]
    rows[clip][0].save(HERE / (clip + '.png'))
    rows[clip][0].save(HERE / (clip + '.gif'), save_all=True,
        append_images=rows[clip][1:], duration=[70, 60, 70]*6+[70,70], loop=0)
frames = []
for i in range(20):
    image = Image.new('RGB', (960, 610), (30, 33, 39))
    image.paste(rows['Move'][i], (0, 50))
    image.paste(rows['Fall'][i], (480, 50))
    draw = ImageDraw.Draw(image)
    draw.text((22, 13), 'MOVE / ASCENT', font=font, fill=(227, 235, 247))
    draw.text((502, 13), 'FALL / DESCENT', font=font, fill=(227, 235, 247))
    frames.append(image)
frames[0].save(HERE / 'Comparison.png')
frames[0].save(HERE / 'Comparison.gif', save_all=True, append_images=frames[1:],
    duration=[70, 60, 70]*6+[70,70], loop=0)
print('Created Move.gif, Fall.gif, Comparison.gif and stills')
landing_paths = sorted((HERE / 'PreviewFrames').glob('Landing_*.png'))
if landing_paths:
    assert len(landing_paths) == 10
    landing = [Image.open(p).convert('RGB') for p in landing_paths]
    # Nine 30fps intervals = 300 ms. The endpoint hold is preview-only.
    landing[0].save(HERE / 'Landing.gif', save_all=True, append_images=landing[1:],
        duration=[30, 40, 30]*3+[700], loop=0)
    sheet = Image.new('RGB', (1440, 610), (30, 33, 39))
    draw = ImageDraw.Draw(sheet)
    for x, index, label in [(0, 0, 'CONTACT / 0.00 s'), (480, 2, 'IMPACT / 0.07 s'), (960, 9, 'IDLE POSE / 0.30 s')]:
        sheet.paste(landing[index], (x, 50))
        draw.text((x+22, 13), label, font=font, fill=(227, 235, 247))
    sheet.save(HERE / 'Landing.png')
    print('Created Landing.gif (300 ms motion + 700 ms preview hold) and Landing.png')
continuation_paths = sorted((HERE / 'PreviewFrames').glob('LandingToIdle_*.png'))
if continuation_paths:
    assert len(continuation_paths) == 22
    continuation = []
    for path in continuation_paths:
        frame = Image.new('RGB', (480, 610), (30, 33, 39))
        frame.paste(Image.open(path).convert('RGB'), (0, 50))
        ImageDraw.Draw(frame).text((16, 13), 'LANDING 0.30s -> IDLE', font=font, fill=(227, 235, 247))
        continuation.append(frame)
    continuation[0].save(HERE / 'LandingToIdle.gif', save_all=True,
        append_images=continuation[1:], duration=[30, 40, 30]*7+[700], loop=0)
    print('Created LandingToIdle.gif with real Idle continuation and preview-only end hold')
