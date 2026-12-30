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
        if name == 'Move_Bell':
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
        elif name == 'Move_Cup':
            key_object(obj,[start,(86,neutral,neutral),(89,neutral,(0,0,-5)),(95,neutral,(0,0,2)),
                (101,neutral,(0,0,-.9)),(116,neutral,neutral),finish])
        elif name == 'Move_Needle':
            f = 52 if '.' in obj.name else 34
            key_object(obj,[start,(f,neutral,neutral),(f+3,neutral,(0,0,2.6)),
                (f+8,neutral,(0,0,-1.4)),(f+14,neutral,(0,0,.55)),(f+23,neutral,neutral),finish])
        elif name == 'Move_Lantern':
            key_object(obj, [(1+i*8,neutral,(0,0,4.3*sin(tau*i/12))) for i in range(25)])
        elif name == 'Move_Feather':
            key_object(obj, [start,(38,neutral,(0,2,5)),(79,neutral,(0,0,0)),(92,neutral,(5,-2,-14)),
                (106,neutral,(0,1,8)),(119,neutral,(0,0,-5)),(146,neutral,(0,0,2)),finish])
        elif name == 'Rising steam':
            key_object(obj, [(1+i*8,(.059*sin(tau*i/12),0,.06*sin(tau*i/8)),neutral)
                             for i in range(25)])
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
