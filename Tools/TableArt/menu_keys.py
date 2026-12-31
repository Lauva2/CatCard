"""Export only the three menu keycaps, leaving the in-game desk objects alone."""
import sys
from pathlib import Path

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from desk_ui import Form, ROOT, mount, rim


def key(name, y, width, height, radius, brass, face, trim):
    form = Form()
    mount(form, width, height, radius, -9)
    form.slab((0, 0, -4), width-7, height-7, 7, radius-3, 3, brass)
    form.slab((0, 0, 0), width-12, height-12, 8, radius-6, 3.8, face)
    rim(form, 0, 0, .02, width-21, height-21, radius-10, trim, .8)
    form.object(name, None, (0, y, 0), surface=(100, 100, 0))


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.data.materials.new('Paint')
    key('Honey', 125, 416, 94, 23, 0xffe5a9, 0xffc663, 0xcc873c)
    key('Jade', 0, 416, 94, 23, 0xf2c979, 0x206354, 0x709e7a)
    key('Walnut', -115, 199, 74, 18, 0xe6ba74, 0x6c3b23, 0x915d32)
    bpy.ops.export_scene.fbx(filepath=str(ROOT / 'Assets/Models/MenuKeys.fbx'),
        object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
        apply_unit_scale=True, use_mesh_modifiers=True, bake_anim=False,
        colors_type='SRGB', path_mode='STRIP', embed_textures=False)


if __name__ == '__main__':
    build()
