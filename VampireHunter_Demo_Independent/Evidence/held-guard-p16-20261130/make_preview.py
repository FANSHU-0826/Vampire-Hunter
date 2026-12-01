"""Encode actual Unity frames as phone-compatible H.264 MP4. Requires Pillow, NumPy, OpenCV."""
import csv
from pathlib import Path
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parent
rows = list(csv.reader(open(root / 'captions.csv')))
font_path = '/System/Library/Fonts/STHeiti Medium.ttc'
font = ImageFont.truetype(font_path, 28)
small = ImageFont.truetype(font_path, 23)
labels = {'Raise and hold': '按住右键：举剑并保持防守', 'Guard walking': '保持举剑：WASD 减速移动', 'Block and return': '挡住攻击：推剑 → 回到举剑准备', 'Beast block': '血兽爪击：挡击并回到准备姿势', 'Release': '松开右键：收剑并恢复体力', 'Low stamina': '体力耗尽：收剑退出防守'}
states = {'Raise': '举剑起手', 'Hold': '保持准备', 'Push': '向前推剑', 'Return': '回到准备', 'Lower': '收剑复位', 'None': '自由行动'}
output = cv2.VideoWriter(str(root / 'held-guard-demo.mp4'), cv2.VideoWriter_fourcc(*'avc1'), 15, (960, 720))
assert output.isOpened()
for row in rows:
    im = Image.open(root / 'frames' / f'frame-{int(row[0]):04}.png').convert('RGB')
    draw = ImageDraw.Draw(im)
    draw.rectangle((0, 0, 960, 106), fill=(15, 22, 29))
    draw.text((24, 13), labels.get(row[1], row[1]), font=font, fill=(240, 240, 240))
    draw.text((24, 57), f'体力 {float(row[2]):.1f} / 100   |   {states.get(row[3], row[3])}', font=small, fill=(159, 219, 198))
    draw.rectangle((24, 94, 924, 99), fill=(65, 70, 78))
    draw.rectangle((24, 94, 24 + int(900 * min(100, float(row[2])) / 100), 99), fill=(118, 202, 168))
    output.write(cv2.cvtColor(np.array(im), cv2.COLOR_RGB2BGR))
output.release()
capture = cv2.VideoCapture(str(root / 'held-guard-demo.mp4'))
assert capture.read()[0]
print(f'{capture.get(cv2.CAP_PROP_FRAME_COUNT):.0f} frames, {capture.get(cv2.CAP_PROP_FPS):.0f} fps; H.264')
capture.release()
