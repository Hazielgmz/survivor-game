"""Small cutout rigs for the twenty existing silhouettes (offline, nearest neighbour).

Coordinates are normalized to the opaque base bounds. Each part has an anatomical
pivot and is reassembled over an overlapping joint. There are no runtime bones.
"""
import math
import cv2
import numpy as np
from PIL import Image, ImageDraw


def sample(values, frame):
    a = min(int(frame), len(values)-1)
    b = min(a+1, len(values)-1)
    t = frame-a
    t = t*t*(3-2*t)
    return values[a]*(1-t)+values[b]*t


def part(role, polygon, pivot, phase=0):
    return dict(role=role, polygon=polygon, pivot=pivot, phase=phase)


def box(role, bounds, pivot, phase=0):
    x0,y0,x1,y1=bounds
    return part(role,[(x0,y0),(x1,y0),(x1,y1),(x0,y1)],pivot,phase)


# The masks differ by anatomy; quadrupeds alternate feet, bipeds swing their arms,
# serpents bend along the spine, and winged creatures flap rather than walk.
RIGS = {
  1: ('quadruped', [
      part('leg',[(.20,.72),(.52,.65),(.53,.83),(.42,1),(.17,1)],(.43,.73)),
      part('leg',[(.66,.69),(.89,.72),(1,1),(.72,1)],(.76,.76),math.pi),
      box('head',(0,0,.52,.75),(.43,.59))]),
  2: ('quadruped', [box('leg',(.27,.64,.57,1),(.44,.69)),
      box('leg',(.65,.60,.98,1),(.78,.68),math.pi),
      box('tail',(.77,0,1,.61),(.8,.58)), box('head',(0,.08,.54,.56),(.40,.47))]),
  3: ('serpent', [box('head',(.22,0,.83,.39),(.59,.35))]),
  4: ('biped', [box('leg',(.19,.7,.45,1),(.35,.75)),
      box('leg',(.48,.64,.74,1),(.61,.72),math.pi),
      box('arm',(.68,.41,1,.69),(.72,.46)),box('tail',(0,.24,.38,.76),(.32,.68)),
      box('head',(.43,0,.89,.39),(.64,.35))]),
  5: ('winged', [
      part('wing',[(0,0),(.45,.22),(.45,.43),(.27,.77),(.10,.6)],(.44,.32)),
      part('wing',[(.59,.23),(1,0),(.94,.61),(.73,.79),(.56,.43)],(.58,.32),math.pi)]),
  6: ('serpent', [box('head',(0,0,.69,.49),(.52,.44)),
      box('tail',(.55,.72,1,.96),(.59,.85))]),
  7: ('quadruped', [box('leg',(.13,.65,.36,1),(.28,.71)),
      box('leg',(.48,.61,.71,1),(.58,.68),math.pi),
      box('leg',(.72,.65,.99,.95),(.78,.68)),box('head',(.65,.3,1,.64),(.69,.51))]),
  8: ('wraith', [box('arm',(0,.39,.36,.67),(.33,.44)),
      part('arm',[(.52,.37),(.67,.19),(.98,.23),(.86,.55),(.55,.57)],(.57,.41),math.pi),
      box('head',(.16,0,.67,.36),(.44,.31))]),
  9: ('serpent', [box('arm',(.69,.30,1,.58),(.73,.37)),
      box('arm',(.04,.35,.35,.60),(.33,.38),math.pi),box('head',(.26,0,.66,.31),(.49,.27))]),
 10: ('biped', [box('leg',(.08,.70,.43,1),(.32,.76)),
      box('leg',(.43,.66,.72,1),(.55,.74),math.pi),box('tail',(.69,.24,1,.89),(.73,.81)),
      box('head',(0,0,.73,.41),(.43,.35))]),
 11: ('robed', [box('leg',(.15,.9,.43,1),(.31,.91)),
      box('leg',(.54,.9,.81,1),(.62,.91),math.pi),
      box('arm',(0,.40,.31,.63),(.29,.43)),box('arm',(.67,.23,1,.48),(.69,.40),math.pi),
      box('head',(.18,0,.72,.33),(.47,.30))]),
 12: ('wraith', [box('ring',(0,.22,.33,.45),(.27,.35)),
      box('ring',(.65,.30,1,.49),(.70,.40),math.pi)]),
 13: ('winged', [
      part('wing',[(0,0),(.35,.24),(.44,.39),(.30,.45),(.06,.25)],(.40,.36)),
      part('wing',[(.58,.34),(.77,.16),(1,0),(.94,.28),(.69,.46)],(.60,.36),math.pi),
      box('tail',(.32,.67,.75,1),(.62,.69))]),
 14: ('quadruped', [box('leg',(.05,.65,.25,1),(.17,.71)),
      box('leg',(.24,.60,.40,1),(.32,.68),math.pi),box('leg',(.43,.78,.69,1),(.53,.84)),
      box('tail',(.69,.48,1,.85),(.71,.78)),box('head',(0,0,.57,.53),(.40,.46))]),
 15: ('quadruped', [box('leg',(.08,.57,.31,1),(.23,.67)),
      box('leg',(.33,.60,.54,1),(.44,.68),math.pi),box('leg',(.74,.56,1,1),(.83,.67)),
      box('head',(0,0,.51,.61),(.44,.43))]),
 16: ('biped', [box('leg',(.10,.68,.40,1),(.31,.75)),
      box('leg',(.43,.70,.72,1),(.54,.77),math.pi),box('arm',(0,.34,.27,.55),(.24,.40)),
      box('arm',(.50,.34,.80,.53),(.54,.43),math.pi),box('tail',(.69,.27,1,.84),(.72,.76)),
      box('head',(.14,0,.67,.35),(.44,.31))]),
 17: ('biped', [box('leg',(.27,.74,.57,1),(.46,.81)),
      box('leg',(.62,.68,.94,1),(.75,.76),math.pi),box('arm',(.45,.44,.66,.80),(.57,.49)),
      box('tail',(0,.49,.29,.83),(.27,.77)),box('head',(.27,0,.89,.38),(.69,.33))]),
 18: ('biped', [box('leg',(.14,.63,.40,.88),(.34,.67)),
      box('leg',(.48,.65,.71,1),(.58,.71),math.pi),box('leg',(.78,.53,1,.83),(.82,.60)),
      box('head',(0,0,.53,.61),(.46,.53))]),
 19: ('biped', [box('leg',(.27,.71,.50,1),(.44,.76)),
      box('leg',(.56,.69,.77,1),(.60,.76),math.pi),box('arm',(0,.48,.32,.80),(.31,.53)),
      box('arm',(.65,.47,1,.80),(.65,.53),math.pi),box('head',(.25,0,.79,.48),(.50,.42))]),
 20: ('quadruped', [box('leg',(.06,.51,.35,.80),(.26,.58)),
      box('leg',(.35,.59,.63,.96),(.46,.64),math.pi),box('leg',(.66,.58,1,1),(.75,.64)),
      box('tail',(.68,.28,1,.60),(.70,.57)),box('head',(0,0,.48,.48),(.34,.40))]),
}


def transform(image, pivot, angle=0, dx=0, dy=0, sx=1, sy=1):
    """Rigid pivot rotation with optional joint foreshortening, on a padded canvas."""
    a=math.radians(angle)
    m=np.array([[math.cos(a)*sx,-math.sin(a)*sy],[math.sin(a)*sx,math.cos(a)*sy]])
    inv=np.linalg.inv(m)
    p=np.array(pivot)
    translation=p-inv@(p+np.array([dx,dy]))
    coefficients=(inv[0,0],inv[0,1],translation[0],inv[1,0],inv[1,1],translation[1])
    return image.transform(image.size,Image.Transform.AFFINE,coefficients,Image.Resampling.NEAREST)


class Rig:
    def __init__(self,base,index):
        self.kind, definitions=RIGS[index]
        self.direction=1 if index in (4,7) else -1
        self.index=index
        self.source=Image.new('RGBA',(256,256))
        self.source.paste(base,(64,64))
        x0,y0,x1,y1=base.getbbox(); w,h=x1-x0,y1-y0
        self.height=h
        self.center=(128,64+126-h*.45)
        def point(v): return (64+x0+v[0]*w,64+y0+v[1]*h)
        core=np.array(self.source)
        self.parts=[]
        # Earlier parts own their pixels: legs/arms precede head or tail masks.
        claimed=np.zeros((256,256),dtype=bool)
        for definition in definitions:
            mask=Image.new('L',(256,256)); d=ImageDraw.Draw(mask)
            d.polygon([point(v) for v in definition['polygon']],fill=255)
            selected=(np.array(mask)>0)&~claimed
            pixels=np.array(self.source); pixels[~selected]=0
            claimed|=selected
            core[selected]=0
            pivot=point(definition['pivot'])
            self.parts.append((definition,Image.fromarray(pixels),pivot))
        # Keep a small original cap at each joint so rotations never expose a hole.
        joint_mask=Image.new('L',(256,256)); d=ImageDraw.Draw(joint_mask)
        for definition,pixels,(x,y) in self.parts:
            radius=2 if definition['role']=='leg' else 3
            d.ellipse((x-radius,y-radius,x+radius,y+radius),fill=255)
        keep=np.array(joint_mask)>0
        original=np.array(self.source);core[keep]=original[keep]
        self.core=Image.fromarray(core)
        # Skin a continuous mesh instead of moving disconnected pieces. This keeps
        # necks, shoulders and hips joined even during the strike's strongest pose.
        bounds=self.source.getbbox()
        xs=np.arange(max(0,bounds[0]-16),min(256,bounds[2]+17),4,dtype=np.float32)
        ys=np.arange(max(0,bounds[1]-16),min(256,bounds[3]+17),4,dtype=np.float32)
        self.vertices=np.array([(x,y) for y in ys for x in xs],dtype=np.float32)
        self.triangles=[]
        for y in range(len(ys)-1):
            for x in range(len(xs)-1):
                a=y*len(xs)+x;b=a+1;c=a+len(xs);d=c+1
                self.triangles.extend([(a,b,c),(b,d,c)])
        self.weights=[]
        for definition,pixels,pivot in self.parts:
            mask=Image.new('L',(256,256));ImageDraw.Draw(mask).polygon([point(v) for v in definition['polygon']],fill=255)
            smooth=cv2.GaussianBlur(np.array(mask,dtype=np.float32)/255,(0,0),2.2)
            self.weights.append(smooth[self.vertices[:,1].astype(int),self.vertices[:,0].astype(int)])
        total=np.sum(self.weights,axis=0)
        self.weights=[w/np.maximum(1,total) for w in self.weights]

    def mesh(self,poses,phase,attack,frame):
        vertices=self.vertices.copy()
        for weight,((spec,image,pivot),(angle,dx,dy,sx,sy)) in zip(self.weights,zip(self.parts,poses)):
            a=math.radians(angle)
            matrix=np.array([[math.cos(a)*sx,-math.sin(a)*sy],[math.sin(a)*sx,math.cos(a)*sy]])
            relative=self.vertices-np.array(pivot)
            # Translational follow-through fades to zero at each joint.
            reach=np.minimum(1,np.linalg.norm(relative,axis=1)/18)
            displaced=relative@matrix.T-relative+np.array([dx,dy])*reach[:,None]
            vertices+=displaced*weight[:,None]
        if self.kind in ('serpent','wraith','robed'):
            b=self.source.getbbox();t=np.clip((self.vertices[:,1]-b[1])/(b[3]-b[1]),0,1)
            wave=np.sin(t*math.tau*1.2-phase)*(3 if self.kind=='serpent' else 2)*t
            if attack:wave+=sample([0,-2,6,4,1,0],frame)*self.direction*(1-t)
            vertices[:,0]+=wave
        source=np.array(self.source)
        result=np.zeros_like(source)
        for indices in self.triangles:
            src=self.vertices[list(indices)];dst=vertices[list(indices)]
            x,y,w,h=cv2.boundingRect(src)
            if not np.any(source[y:y+h,x:x+w,3]):continue
            xx,yy,ww,hh=cv2.boundingRect(dst)
            if xx<0 or yy<0 or xx+ww>256 or yy+hh>256:raise ValueError('Rig left padded canvas')
            matrix=cv2.getAffineTransform(src-np.array([x,y],dtype=np.float32),dst-np.array([xx,yy],dtype=np.float32))
            warped=cv2.warpAffine(source[y:y+h,x:x+w],matrix,(ww,hh),flags=cv2.INTER_NEAREST,borderMode=cv2.BORDER_REPLICATE)
            mask=np.zeros((hh,ww),dtype=np.uint8)
            cv2.fillConvexPoly(mask,np.round(dst-[xx,yy]).astype('int32'),255)
            patch=result[yy:yy+hh,xx:xx+ww]
            visible=(mask>0)&(warped[:,:,3]>0)
            patch[visible]=warped[visible]
        return Image.fromarray(result)

    def pose(self,frame,attack=False):
        phase=frame*math.tau/6
        result=Image.new('RGBA',(256,256))
        front=[]
        poses=[]
        for spec,image,pivot in self.parts:
            role=spec['role']; wave=math.sin(phase+spec['phase'])
            angle=dx=dy=0; sx=sy=1
            if role=='leg':
                angle=wave*(19 if self.kind=='quadruped' else 22)
                dx=wave*2
                dy=-max(0,math.cos(phase+spec['phase']))*4
                # Toe folds on the lifted step; heel returns before weight transfer.
                sy=1-.10*max(0,wave)
                if attack:
                    angle=sample([0,-9,-18,16,8,0],frame)*(1 if spec['phase']==0 else -1)
                    dx=sample([0,1,-2,-3,-1,0],frame)*self.direction
                    dy=0;sy=1
            elif role=='arm':
                angle=wave*18
                if attack:
                    angle=sample([-15,-30,40,28,10,0],frame)*self.direction*(1 if spec['phase']==0 else -.7)
                    dx=sample([0,-2,8,6,2,0],frame)*self.direction
                    dy=sample([-1,-4,-2,1,0,0],frame)
            elif role=='head':
                angle=math.sin(phase+.7)*3
                dy=-round(abs(math.sin(phase))*1)
                if attack:
                    angle=sample([-3,-10,14,10,3,0],frame)*self.direction
                    dx=sample([-1,-3,7,5,1,0],frame)*self.direction
                    dy=sample([-1,-2,3,2,0,0],frame)
            elif role=='tail':
                angle=math.sin(phase-.8)*12
                if attack:angle=sample([-6,-16,20,12,5,0],frame)
            elif role=='wing':
                side=1 if spec['phase']==0 else -1
                angle=wave*26*side if spec['phase']==0 else -math.sin(phase)*26
                sy=1-.12*max(0,math.sin(phase))
                if attack:
                    angle=sample([-12,-25,32,20,6,0],frame)*side
                    sy=sample([1,1,.82,.9,1,1],frame)
            elif role=='ring':
                dx=wave*3;dy=math.cos(phase+spec['phase'])*2
                if attack: dx=sample([0,-3,7,5,2,0],frame)*(1 if spec['phase']==0 else -1)
            moved=transform(image,pivot,angle,dx,dy,sx,sy)
            poses.append((angle,dx,dy,sx,sy))
            if role in ('head','arm'):front.append(moved)
            else:result.alpha_composite(moved)
        core=self.core
        if self.kind in ('serpent','wraith','robed'):
            # A travelling wave along the body/cape, using integer nearest sampling.
            src=np.array(core); dst=np.zeros_like(src)
            bbox=self.source.getbbox()
            for y in range(bbox[1],bbox[3]):
                t=(y-bbox[1])/max(1,bbox[3]-bbox[1])
                amplitude=3 if self.kind=='serpent' else 2
                shift=round(math.sin(t*math.tau*1.2-phase)*amplitude*t)
                if attack:shift+=round(sample([0,-2,6,4,1,0],frame)*self.direction*(1-t))
                dst[y]=np.roll(src[y],shift,axis=0)
            core=Image.fromarray(dst)
        result.alpha_composite(core)
        for layer in front:result.alpha_composite(layer)
        result=self.mesh(poses,phase,attack,frame)
        # Final torso weight shift is much smaller than the limb movement.
        if attack:
            lean=sample([-2,-6,9,6,2,0],frame)*self.direction
            lunge=sample([-1,-3,5,4,1,0],frame)*self.direction
            result=transform(result,(128,190),lean,lunge,0)
        bbox=result.getbbox()
        # Preserve ground contact despite swinging feet. Hovering is only 1-2 pixels.
        lift=round((1-math.cos(phase))*1) if self.kind in ('winged','wraith') and not attack else 0
        dy=190-bbox[3]-lift
        dx=max(0,66-bbox[0])+min(0,190-bbox[2])
        result=transform(result,(128,190),0,dx,dy)
        output=result.crop((64,64,192,192))
        assert output.getbbox() is not None
        assert output.getbbox()[3]<=126
        return output


def frames(base,index,count=6):
    rig=Rig(base,index)
    return [rig.pose(i*6/count) for i in range(count)]+[rig.pose(i*5/(count-1),True) for i in range(count)]


if __name__=='__main__':
    import argparse
    import json
    from pathlib import Path
    parser=argparse.ArgumentParser()
    parser.add_argument('--root',type=Path,required=True)
    parser.add_argument('--preview',type=Path)
    args=parser.parse_args()
    cycles=[]
    for i in range(1,21):
        name='Enemy_%02d'%i
        base=Image.open(args.root/'Base_Sprites'/(name+'.png')).convert('RGBA')
        animated=frames(base,i)
        sheet_path=args.root/(name+'_Sheet.png')
        sheet=Image.open(sheet_path).convert('RGBA')
        for f,im in enumerate(animated):sheet.paste(im,((f%6)*128,(f//6)*128))
        sheet.save(sheet_path)
        for start in (0,6):
            assert len({im.tobytes() for im in animated[start:start+6]})>=5
        cycles.append(animated)
    meta_path=args.root/'metadata.json'
    meta=json.loads(meta_path.read_text(encoding='utf-8'))
    meta['animation_method']='anatomical cutout rigs, articulated limbs, nearest neighbour'
    for i,enemy in enumerate(meta['enemies']):enemy['rig']=RIGS[i+1][0]
    meta_path.write_text(json.dumps(meta,indent=2),encoding='utf-8')
    if args.preview:
        args.preview.mkdir(parents=True,exist_ok=True)
        for state,start in [('Walking',0),('Attacking',6)]:
            contact=[]
            for f in range(6):
                canvas=Image.new('RGB',(640,592),'#abb1b9');d=ImageDraw.Draw(canvas)
                for i,cycle in enumerate(cycles):
                    x=i%5*128;y=i//5*148
                    canvas.paste(cycle[start+f],(x,y),cycle[start+f]);d.text((x+5,y+129),'Enemy_%02d'%(i+1),fill='black')
                contact.append(canvas)
            contact[0].save(args.preview/(state+'.gif'),save_all=True,append_images=contact[1:],duration=100,loop=0)
            strip=Image.new('RGB',(768,20*132),'#abb1b9');d=ImageDraw.Draw(strip)
            for i,cycle in enumerate(cycles):
                for f in range(6):strip.paste(cycle[start+f],(f*128,i*132),cycle[start+f])
                d.text((2,i*132),'%02d'%(i+1),fill='black')
            strip.save(args.preview/(state+'.png'))
    print('Updated 20 sheets: 120 articulated walk frames and 120 attack frames; spawn/death unchanged.')
