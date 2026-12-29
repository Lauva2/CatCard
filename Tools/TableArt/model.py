"""Small modelling vocabulary for the CatCard Blender source. Z up, +Y away from the player."""
from math import cos, sin, pi, tau, sqrt, radians
from functools import lru_cache
import bpy
import bmesh
from mathutils import Vector, Quaternion

X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))

@lru_cache(None)
def rgb(code):
    return tuple(((code >> shift) & 255) / 255 for shift in (16, 8, 0))

def mix(a, b, t):
    t = max(0., min(1., t))
    return tuple(x + (y - x) * t for x, y in zip(a, b))

def child(name, parent, pos=(0, 0, 0), angle=0, data=None):
    item = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(item)
    item.parent = parent
    item.location = pos
    item.rotation_euler.z = radians(angle)
    if data is None:
        item.empty_display_size = .12
    return item

def accent(kind, parent, pos=(0, 0, 0), angle=0):
    return child('Move_' + kind, parent, pos, angle)

def outline(w, d, corner, n=10):
    # Even the smallest chamfer is modelled. The bevel normals are shared.
    for i in range(4):
        ox = (w / 2 - corner) * (1 if i in (0, 3) else -1)
        oy = (d / 2 - corner) * (1 if i < 2 else -1)
        for j in range(n + 1):
            a = pi / 2 * (i + j / n)
            yield ox + corner * cos(a), oy + corner * sin(a)

class Form:
    def __init__(self, finish='Paint'):
        self.verts, self.colors, self.faces, self.slots = [], [], [], []
        self.finish = finish

    def point(self, pos, color):
        self.verts.append(tuple(pos))
        self.colors.append(rgb(color) if isinstance(color, int) else color)
        return len(self.verts) - 1

    def face(self, *indices):
        self.faces.append(indices)
        self.slots.append(self.finish)

    def skin(self, loops, caps=True, closed=False):
        for a, b in zip(loops, loops[1:] + ([loops[0]] if closed else [])):
            for j in range(len(a)):
                self.face(a[j-1], a[j], b[j], b[j-1])
        if caps:
            self.face(*reversed(loops[0]))
            self.face(*loops[-1])

    def profile(self, pos, w, d, corner, sections, color, caps=False):
        loops = []
        for h, inset in sections:
            r = max(.001, corner - inset)
            loops.append([self.point((x + pos[0], y + pos[1], h + pos[2]), color)
                          for x, y in outline(w - 2 * inset, d - 2 * inset, r)])
        self.skin(loops, caps, not caps)

    def slab(self, pos, w, d, h, corner, bevel, color=0xffffff):
        b = min(bevel, h * .48, corner * .8)
        profile = [(0, 1.25*b), (0, b), (-.134*b, .50*b), (-.50*b, .134*b),
                   (-b, 0), (b-h, 0), (.5*b-h, .134*b), (.134*b-h, .50*b),
                   (-h, b), (-h, 1.25*b)]
        self.profile(pos, w, d, corner, profile, color, True)

    def box(self, pos, w, d, h, color):
        rows=[[self.point((pos[0]+x*w/2,pos[1]+y*d/2,pos[2]+z),color)
               for x,y in ((-1,-1),(1,-1),(1,1),(-1,1))] for z in (-h,0)]
        self.skin(rows)

    def loft(self, sections, color, n=28):
        # Sections run in local Y. Each contains the centre and two elliptical radii.
        loops = []
        for i, (cx, y, cz, rx, rz) in enumerate(sections):
            ring = []
            for j in range(n):
                a = tau * j / n
                p = cx + rx * cos(a), y, cz + rz * sin(a)
                ring.append(self.point(p, color(p, a, i) if callable(color) else color))
            loops.append(ring)
        self.skin(loops)

    def oval(self, pos, radii, color, n=16, rotate=None):
        loops = []
        for i in range(1, n):
            t = pi * i / n
            ring = []
            for j in range(n):
                a = tau * j / n
                v = Vector((sin(t) * cos(a) * radii[0], sin(t) * sin(a) * radii[1], cos(t) * radii[2]))
                ring.append(self.point(Vector(pos) + (rotate @ v if rotate else v), color))
            loops.append(ring)
        self.skin(loops, False)
        for side, loop in ((1, loops[0]), (-1, loops[-1])):
            v = Z * (radii[2] * side)
            end = self.point(Vector(pos) + (rotate @ v if rotate else v), color)
            for j in range(n):
                self.face(end, loop[j-1], loop[j])

    def cord(self, points, radius, color, n=7, close=False, end=1):
        path = [Vector(p) for p in points]
        loops, tangent, right = [], None, None
        for i, p in enumerate(path):
            a = path[i-1] if i or close else p
            b = path[(i+1) % len(path)] if close or i + 1 < len(path) else p
            forward = (b - a).normalized()
            if tangent is None:
                right = forward.cross(Z if abs(forward.z) < .94 else X).normalized()
            else:
                right = tangent.rotation_difference(forward) @ right
            up = forward.cross(right)
            tangent = forward
            r = radius * (1 + (end - 1) * i / (len(path) - 1))
            loops.append([self.point(p + r * (right * cos(tau*j/n) + up * sin(tau*j/n)), color)
                          for j in range(n)])
        self.skin(loops, not close, close)

    def ring(self, pos, x, y, radius, color, steps=36, n=8):
        self.cord([Vector(pos) + x * cos(tau*i/steps) + y * sin(tau*i/steps)
                   for i in range(steps)], radius, color, n, True)

    def object(self, name, parent, pos=(0, 0, 0), angle=0, surface=None):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts, [], self.faces)
        materials = list(dict.fromkeys(self.slots))
        for slot in materials:
            mesh.materials.append(bpy.data.materials[slot])
        for face, slot in zip(mesh.polygons, self.slots):
            face.material_index = materials.index(slot)
            face.use_smooth = len(face.vertices) < 8 and name != 'Distant eaves'
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        layer = mesh.color_attributes.new(name='Pigment', type='BYTE_COLOR', domain='POINT')
        for attr, col in zip(layer.data, self.colors):
            attr.color_srgb = (*col, 1.)
        uv = mesh.uv_layers.new(name='Grain')
        w, d, offset = surface or (1., 1., 0.)
        for loop in mesh.loops:
            x, y, z = self.verts[loop.vertex_index]
            uv.data[loop.index].uv = (.5 + x/w, .5 + (y-offset)/d)
        mesh.update()
        return child(name, parent, pos, angle, mesh)
