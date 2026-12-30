"""Blender source for the little brass-bound scoreboard and table controls.

Run in background mode. Local X/Y are the printed face in design points. The
front of each label is at Z=0. All moving pieces share a single material.
"""
import sys
from pathlib import Path
from math import sin, cos, pi, tau
import bpy

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
from model import Form, X, Y, Z, outline

BRASS, HONEY, LIGHT = 0xc58037, 0xf2bc64, 0xffdf95
BROWN, OAK, SHELL = 0x492c24, 0x895134, 0xaf6a3b
IVORY, EDGE, PAPER = 0xffebc6, 0xc89358, 0xfff1d0
TEAL, INK, FELT = 0x266762, 0x163536, 0x194b49
AMBER, MINT = 0xffc05c, 0x85c3ae


def stud(m, x, y, z, r=3):
    m.oval((x, y, z), (r, r, r*.42), HONEY, 7)
    m.cord([(x-r*.56, y-r*.21, z+.39*r), (x+r*.56, y+r*.21, z+.39*r)], .16*r, 0x885537, 5)


def rim(m, x, y, z, w, h, r, color, width=.94):
    m.cord([(x+px, y+py, z) for px, py in outline(w, h, r, 6)], width, color, 6, True)


def paw(m, x, y, z, r, color):
    m.oval((x, y-.2*r, z), (.56*r, .41*r, .11*r), color, 10)
    for i in range(4):
        u = (i-1.5)*.45
        m.oval((x + u*r, y+(.62-.76*u*u)*r, z), (.173*r, .225*r, .11*r), color, 8)


def mount(m, w, h, r, z=-4, c=OAK):
    m.slab((0, 0, z-6), w-4, h-4, 8, r-1, 3, BROWN)
    m.slab((0, 0, z), w, h, 8, r, 3.8, c)
    rim(m, 0, 0, z, w-9, h-9, r-4, BRASS, .96)


def pad(m, x, w, color, leaf):
    paper=x<0
    # A few layers of heavy card stock on a dark leather underlay.
    m.slab((x,-2,-6.3),w+6,88,3,9,1.4,0x30271e)
    m.slab((x,-3,-3.5),w+1,85,3,7,1.2,EDGE if paper else 0x592d24)
    m.slab((x,-1.4,-2),w,85,2,7,.8,0xd8b788 if paper else color)
    if not leaf:
        m.slab((x,0,0),w,84,2.5,7,1.2,color)
    else:
        # The hinge line is the origin so a tick can lift just this page.
        page=Form()
        page.slab((0,-35,0),w,84,2.5,7,1.2,color)
        page.object(leaf,None,(x,235,0),surface=(100,100,0))
    for dx in [-w*.315,w*.315]:
        p=x+dx
        m.oval((p,35,.03),(4.4,4.4,.65),0x6c472f,9)
        m.ring((p,35,.8),X*4.32,Y*4.32,.84,HONEY,18,6)
        pts=[(p,42.6-8.2*cos(i*pi/15),-2+10*sin(i*pi/15)) for i in range(16)]
        m.cord(pts,2.15,HONEY,9)


def counter():
    m=Form()
    mount(m,816,110,19,-10,0x854928)
    m.slab((0,0,-7.2),797,95,4,13,1.8,INK)
    m.slab((0,0,-6.7),786,90,2,10,.85,FELT)
    for x,w,c,leaf in [(-326,122,PAPER,'ScoreLeaf'),(-191,122,IVORY,None),
                       (182,112,0x286e98,'BaseLeaf'),(329,112,0xb84436,'FactorLeaf')]:
        pad(m,x,w,c,leaf)
    for x in [-399,399]:
        for y in [-36,36]:
            stud(m,x,y,-8.5,3)
    for x in [-104,97]:
        m.cord([(x,-28,-5.7),(x,28,-5.7)],.72,0x6b9b82,5)
    # Cross between multiplier and base points.
    for u in [1,-1]:
        m.cord([(255-7*u,-19,-5.3),(255+7*u,-5,-5.3)],1.9,IVORY)
    return m


def ticket():
    m=Form()
    # Tan leather luggage label with a double brass eyelet.
    m.slab((0,0,-4),223,70,7,19,3,0x652d1d)
    m.slab((0,0,0),222,67,5,18,2,0x9e452d)
    rim(m,0,0,.24,208,53,12,0xf5b76b,.85)
    m.oval((-85,0,.32),(9,9,1),BROWN,10)
    m.ring((-85,0,1.15),X*7,Y*7,2.25,HONEY,20)
    m.cord([(-85,0,1),(-97,-4,6),(-113,-4,5),(-120,1,1),(-118,5,-5),(-109,7,-8)],2.7,EDGE,8)
    return m


def key(width,height,color,well=False,symbol=None):
    m=Form()
    radius=height*.29
    mount(m,width,height,radius,-9)
    m.slab((0,0,-4),width-9,height-9,7,radius-4,3,BRASS)
    m.slab((0,0,0),width-12,height-12,8,radius-6,3.8,color)
    rim(m,0,0,.02,width-19,height-19,radius-10,0xffde94 if color != TEAL else 0x65998b,.76)
    if well:
        px=width*.5-39
        m.oval((px,0,.2),(22,22,.5),BROWN,13)
        m.ring((px,0,1.2),X*20.7,Y*20.7,1.85,BRASS,40)
        m.oval((px,0,1.4),(19.4,19.4,.6),INK,14)
    if symbol=='play':
        paw(m,-width/2+35,0,1,14,0x965127)
    elif symbol=='start':
        for side in (-1,1):
            paw(m,side*(width/2-37),0,1,13,0xb36932)
    elif symbol=='swap':
        for side in (-1,1):
            px=-width/2+35
            pts=[(px+side*x,side*y,1.4) for x,y in [(-11,1),(-11,5),(-8,7),(9,7),(4,12),(10,7),(4,2)]]
            m.cord(pts,1.65,0x205248,7)
    return m


def sort_holder():
    # Both keys sit in a single inset below the engraved title.
    m=Form()
    m.slab((0,0,-2),234,96,9,17,3.5,OAK)
    m.slab((0,0,0),228,90,4,14,1.9,0x153d3a)
    rim(m,0,0,.08,225,87,13,HONEY,.87)
    for side in (-1,1):
        m.cord([(side*39,26,.15),(side*91,26,.15)],.77,BRASS,6)
        stud(m,side*96,26,.05,2.55)
        m.slab((side*55,-15,.65),107,51,1.5,13,.7,0x102727)
    return m


def sort_key():
    m=Form()
    m.slab((0,0,-4),104,48,18,12,3,INK)
    m.slab((0,0,-2),103,47,5,11,2,BRASS)
    m.slab((0,0,0),99,43,5,9,2,0x286e64)
    rim(m,0,0,.05,94,38,7,0x72a28d,.64)
    return m


def chip(r,pause=False,pile=False):
    m=Form()
    m.slab((0,0,-5),2*r,2*r,9,r-.1,3,BROWN)
    m.slab((0,0,-2),2*r-1,2*r-1,5,r-1,2,HONEY)
    m.slab((0,0,0),2*r-6,2*r-6,4,r-3.1,1.9,0x18645e if not pile else IVORY)
    m.ring((0,0,.25),X*(r-7),Y*(r-7),.86,HONEY if not pile else EDGE,46,6)
    if pause:
        for side in (-1,1):
            m.slab((side*7,0,3),7,25,4,3,1.4,PAPER)
    return m


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.data.materials.new('Paint')
    pieces = [
        ('Counter',counter(),0,200),
        ('Ticket',ticket(),-277,71),
        ('Pause',chip(36,True),235,71),
        ('Speaker',chip(33),317,71),
        ('Pile',chip(31,pile=True),392,71),
        ('Exchange',key(204,76,MINT,True,'swap'),-233,-31),
        ('Submit',key(204,76,AMBER,True,'play'),233,-31),
        ('SortHolder',sort_holder(),0,-22),
        ('Sort',sort_key(),-55,-37),
        ('Start',key(292,84,AMBER,False,'start'),-201,-150),
        ('Small',key(134,58,TEAL),87,-150)
    ]
    for name,m,x,y in pieces:
        m.object(name,None,(x,y,0),surface=(100,100,0))
    bpy.ops.export_scene.fbx(filepath=str(ROOT/'Assets/Art/Interface/DeskObjects.fbx'),
        object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
        apply_unit_scale=True, use_mesh_modifiers=True, bake_anim=False,
        colors_type='SRGB', path_mode='STRIP', embed_textures=False)
    # The Unity prefab instances the same cap twice. Link its second copy
    # for the Blender preview without exporting another FBX mesh.
    first=bpy.data.objects['Sort']
    first.location.z=11
    second=first.copy()
    second.name='Sort (suit)'
    second.location.x=-first.location.x
    bpy.context.scene.collection.objects.link(second)
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            space=area.spaces.active
            space.clip_end=10000
            space.region_3d.view_distance=900
            space.region_3d.view_perspective='ORTHO'
            space.overlay.show_overlays=False
            space.shading.color_type='VERTEX'
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'ArtSource/DeskObjects.blend'),compress=True)
    print('CATCARD',len(pieces),'table pieces')

if __name__ == '__main__':
    build()
