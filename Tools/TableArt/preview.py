"""Editable Blender timeline previews. Gameplay owns the interactive timing in Unity."""
from math import radians, sin, cos, tau
from mathutils import Vector

def key_object(obj, poses):
    loc, turn = obj.location.copy(), obj.rotation_euler.copy()
    for frame, shift, angles in poses:
        obj.location = loc + Vector(shift)
        obj.rotation_euler = [v + radians(d) for v, d in zip(turn, angles)]
        obj.keyframe_insert(data_path='location', frame=frame)
        obj.keyframe_insert(data_path='rotation_euler', frame=frame)

def animate(scene):
    scene.render.fps = 24
    scene.frame_end = 192
    neutral = (0,0,0)
    start, finish = (1,neutral,neutral),(193,neutral,neutral)
    leaves = 0
    for obj in scene.objects:
        name = obj.name.split('.')[0]
        if name == 'Move_Paw':
            key_object(obj,[start,
                (9,(-.02,.15,.126),(6,-3,2)),
                (21,(-.044,.412,.085),(3,-4,3.5)),
                (25,(-.05,.43,0),(0,0,4)),
                (31,(-.05,.42,.009),(1,0,4)),
                (39,(-.016,.26,.109),(5,-1,2)),
                (52,neutral,neutral),
                (116,(0,.032,.019),(0,0,-1.5)),
                (123,(0,.09,.05),(3,-1,1)),
                (129,(0,.058,0),(0,0,0)),
                (147,neutral,neutral),finish])
            for i,toe in enumerate(sorted(obj.children,key=lambda t:t.name)):
                if not toe.name.startswith('Toe_'):
                    continue
                dx = i-1.5
                key_object(toe,[start,(12+i,neutral,(4,0,0)),
                    (25+i,neutral,(-4,0,-dx*4)),(42+i,neutral,(3,0,0)),
                    (52,neutral,neutral),(127+i,neutral,(-3,0,-dx*2)),
                    (142,neutral,neutral),finish])
        elif name == 'Move_Bell':
            key_object(obj,[start,(9,neutral,(0,2,9)),(24,neutral,(0,-1,-6)),
                (40,neutral,(0,.6,3)),(56,neutral,(0,0,-1.6)),(72,neutral,neutral),
                (142,neutral,(0,1,4)),(163,neutral,(0,-1,-2)),finish])
        elif name == 'Move_Leaf':
            shift=leaves*1.48
            leaves+=1
            poses=[]
            for frame in range(1,194,8):
                a=tau*(frame-1)/192
                wind=sin(a*2+shift)+.46*cos(a*3+.7*shift)
                poses.append((frame,neutral,(2.8*wind,3.6*wind,4.2*sin(a+shift))))
            key_object(obj,poses)
        elif name == 'Move_Yarn':
            key_object(obj,[start,(29,(.155,0,0),(0,12.2,0)),
                (56,neutral,neutral),(122,(.04,0,0),(0,3.18,0)),finish])
        elif name == 'Move_Mouse':
            key_object(obj,[start,(14,(.032,.168,.056),(5,0,-7)),
                (24,(.023,.091,0),(0,0,-3)),(36,neutral,neutral),
                (126,(.021,.09,.033),(2,0,-3)),(142,neutral,neutral),finish])
        elif obj.type == 'ARMATURE':
            for j,bone in enumerate(obj.pose.bones):
                bone.rotation_mode='XYZ'
                for frame in range(1,194,6):
                    wave=sin(1.5*tau*(frame-1)/192-j*.6)*sin(.5*tau*(frame-1)/192)**2
                    flick=max(0,1-abs(frame-118-j*1.4)/12)**2
                    bone.rotation_euler=(radians(.68*(1+wave)+flick),0,
                        radians((4+.74*j)*wave+(j-2.5)*flick*1.8))
                    bone.keyframe_insert(data_path='rotation_euler',frame=frame)
        elif obj.type == 'LIGHT' and name == 'Window':
            key_object(obj,[start,(63,(.52,-.15,.21),(0,1,3)),
                (141,(-.29,.32,-.19),(0,-1,-2)),finish])
    scene.frame_set(1)
