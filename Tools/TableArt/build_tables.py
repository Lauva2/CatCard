"""Run with Blender in background, from the repository root. See Docs/TableArt.md."""
import sys
from pathlib import Path
import bpy
from mathutils import Vector
from math import radians

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
from model import child
from furniture import desk, scratcher, blanket, sill
from preview import animate

ASSETS = ROOT / "Assets" / "Art" / "Tables"
MODELS = ROOT / "Assets" / "Models"
SOURCE = ROOT / "ArtSource" / "CatCardTables.blend"
STAGES = dict(Desk=desk, Scratcher=scratcher, Blanket=blanket, MoonlitSill=sill)

def material(name, rough=.62, metal=0, texture=False):
    mat = bpy.data.materials.new(name)
    if not mat.node_tree:
        mat.use_nodes = True
    nodes, connect = mat.node_tree.nodes, mat.node_tree.links.new
    shader = nodes.get('Principled BSDF')
    shader.inputs['Roughness'].default_value = rough
    shader.inputs['Metallic'].default_value = metal
    if texture:
        color = nodes.new('ShaderNodeTexImage')
        color.image = bpy.data.images.load(str(ASSETS / (name + '.png')))
        color.location = (-640, 320)
        if name == 'Latte':
            shader.inputs['Specular IOR Level'].default_value = .25
        else:
            bump = nodes.new('ShaderNodeBump')
            bump.location = (-280, 0)
            bump.inputs['Strength'].default_value = .42 if name in ('Blanket','Scratcher') else .15
            bump.inputs['Distance'].default_value = .039
            connect(color.outputs['Color'], bump.inputs['Height'])
            connect(bump.outputs['Normal'], shader.inputs['Normal'])
    else:
        color = nodes.new('ShaderNodeVertexColor')
        color.layer_name = 'Pigment'
        color.location = (-475, 240)
    connect(color.outputs['Color'], shader.inputs['Base Color'])
    if name == 'Fleece':
        shader.inputs['Sheen Weight'].default_value = .21
    if name in ('Lantern','Air'):
        connect(color.outputs['Color'], shader.inputs['Emission Color'])
        shader.inputs['Emission Strength'].default_value = 1.25 if name == 'Lantern' else .68
    if name == 'Air':
        mask = nodes.new('ShaderNodeTexImage')
        mask.image = bpy.data.images.load(str(ASSETS / 'Air.png'))
        mask.location = (-640, -360)
        opacity = nodes.new('ShaderNodeMath')
        opacity.operation = 'MULTIPLY'
        opacity.inputs[1].default_value = .31
        opacity.location = (-240, -120)
        connect(mask.outputs['Alpha'], opacity.inputs[0])
        connect(opacity.outputs[0], shader.inputs['Alpha'])

def view(scene, name):
    camera = bpy.data.cameras.new('Table lens')
    camera.lens = 33.1
    scene.camera = child('Overhead', None, (0, -5.12, 13.8), data=camera)
    scene.camera.rotation_euler.x = radians(20.35)
    backdrop = scene.world = bpy.data.worlds.new(name + ' ambient')
    backdrop.color = (.115, .14, .2) if name == 'MoonlitSill' else (.26, .23, .2)
    for i, pos in enumerate([(-6,4,9),(5,-3,8)]):
        lamp = bpy.data.lights.new('Window' if not i else 'Bounce', 'AREA')
        lamp.energy = (1270, 690)[i]
        lamp.size = (4, 12)[i]
        lamp.color = (.62,.77,1) if name == 'MoonlitSill' else (1,.88,.74)
        light = child(lamp.name, None, pos, data=lamp)
        light.rotation_euler = (-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 12
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 900
    scene.view_settings.view_transform = 'AgX'
    scene.frame_start, scene.frame_end = 1, 192

def build():
    if not bpy.app.background:
        raise RuntimeError('Run as a separate Blender background job.')
    exports = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    if set(exports) - STAGES.keys():
        raise ValueError('Unknown table name. Choose from ' + ', '.join(STAGES))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    SOURCE.parent.mkdir(parents=True, exist_ok=True)
    for name in STAGES:
        material(name, .92 if name in ('Blanket','Scratcher') else .47, texture=True)
    material('Latte', .31, texture=True)
    material('Air')
    material('Paint')
    material('Fleece', .93)
    material('Enamel', .28)
    material('Brass', .26, .82)
    material('Lantern', .5)
    material('Foliage', .37)
    for index, (name, make) in enumerate(STAGES.items()):
        scene = bpy.context.scene if not index else bpy.data.scenes.new(name)
        scene.name = name
        bpy.context.window.scene = scene
        furniture = child('Furniture_' + name, None)
        props = child('Props_' + name, None)
        make(furniture, props)
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action='SELECT')
        print('CATCARD', name, len(scene.objects), 'parts,', sum(len(o.data.vertices) for o in scene.objects if o.type == 'MESH'), 'vertices')
        if not exports or name in exports:
            bpy.ops.export_scene.fbx(filepath=str(MODELS / (name + '.fbx')), use_selection=True,
                object_types={'EMPTY','MESH','ARMATURE'}, axis_forward='-Z', axis_up='Y',
                apply_scale_options='FBX_SCALE_UNITS', apply_unit_scale=True,
                use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False,
                use_custom_props=False, colors_type='SRGB', path_mode='STRIP', embed_textures=False)
        bpy.ops.object.select_all(action='DESELECT')
        view(scene, name)
        animate(scene)
    bpy.context.window.scene = bpy.data.scenes['Scratcher']
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            space.region_3d.view_perspective = 'CAMERA'
            space.overlay.show_overlays = False
            space.shading.type = 'MATERIAL'
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE), relative_remap=True, compress=True)
    print('CATCARD source ready', SOURCE)

if __name__ == '__main__':
    build()
