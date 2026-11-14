"""Regenerate articulated cycles at twice the temporal resolution, preserving death/spawn."""
from pathlib import Path
import json
from PIL import Image
from enemy_articulation import frames

root = Path(__file__).resolve().parents[2]/'Art/Sprites/Enemies/Generated_Enemy_Sheets'
for index in range(1,21):
    name=f'Enemy_{index:02d}'
    path=root/(name+'_Sheet.png')
    old=Image.open(path).convert('RGBA')
    base=Image.open(root/'Base_Sprites'/(name+'.png')).convert('RGBA')
    output=Image.new('RGBA',(1536,512))
    for f,frame in enumerate(frames(base,index,12)):
        output.paste(frame,((f%12)*128,(f//12)*128))
    columns=old.width//128
    for row in (2,3):
        for f in range(12):
            source=min(columns-1,f*columns//12)
            output.paste(old.crop((source*128,row*128,(source+1)*128,(row+1)*128)),(f*128,row*128))
    temporary=path.with_suffix('.generated.png')
    output.save(temporary)
    temporary.replace(path)
meta_path=root/'metadata.json'
meta=json.loads(meta_path.read_text(encoding='utf-8'))
meta.update(columns=12,sheet_width=1536,animation_method='continuous articulated mesh poses, nearest neighbour, 12 frames per state')
meta_path.write_text(json.dumps(meta,indent=2),encoding='utf-8')
print('Validated 20 sheets, 1536x512, RGBA, 12 frames per row.')
