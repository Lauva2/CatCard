"""Physical props and the UV-mapped translucent layers that accompany them."""
from math import sin, cos, pi, tau
from random import Random
from mathutils import Vector, Quaternion
from model import X, Y, Z, Form, accent, rgb, mix


class Air:
    """One mesh per anchor. Seeds are constant across the vertices of each patch."""
    def __init__(self):
        self.mesh = Form('Air')
        self.uv = []
        self.phase = []

    def patch(self, centre, across, up, tint, seed, tile, rows=1):
        x, y, w, h = tile
        rings = []
        for j in range(rows + 1):
            v = j / rows
            loop = []
            for u in (0, 1):
                loop.append(self.mesh.point(Vector(centre) + across * (u - .5) + up * (v - .5), tint))
                self.uv.append((x + (.006 + u*.988)*w, y + (.006 + v*.988)*h))
                self.phase.append(seed)
            rings.append(loop)
        for a, b in zip(rings, rings[1:]):
            self.mesh.face(a[0], a[1], b[1], b[0])

    def glow(self, centre, diameter, tint, seed):
        self.patch(centre, diameter*X, diameter*Y, tint, seed, (0, 0, .5, .5))

    def emit(self, parent, name):
        obj = self.mesh.object(name, parent)
        mesh = obj.data
        uv = mesh.uv_layers.active
        for loop in mesh.loops:
            uv.data[loop.index].uv = self.uv[loop.vertex_index]
        for i, item in enumerate(mesh.color_attributes['Pigment'].data):
            item.color_srgb = (*self.mesh.colors[i], self.phase[i])
        return obj


def flecks(parent, seed, regions, color):
    """Each region is an authored volume above the table edges, away from the hand."""
    rng = Random(seed)
    air = Air()
    for x, y, dx, dy, count in regions:
        for _ in range(count):
            centre = (rng.uniform(x-dx, x+dx), rng.uniform(y-dy, y+dy), rng.uniform(.15, 1.24))
            size = rng.uniform(.033, .097)
            air.patch(centre, size*X, size*Y, color, rng.random(), (0, .5, .5, .5))
    air.emit(parent, 'Airborne fibres')


def lathe(mesh, profile, steps=64):
    rings = []
    for radius, z, color in profile:
        rings.append([mesh.point((radius*cos(tau*i/steps), radius*sin(tau*i/steps), z), color)
                      for i in range(steps)])
    mesh.skin(rings)


def coffee(parent):
    # A thrown stoneware cup with a separate foot, white glaze, gilt lip and a deep green saucer.
    plate = Form('Enamel')
    lathe(plate, [(.32, .005, 0x183833), (.52, .005, 0x1b423e), (.56, .034, 0x37655d),
        (.76, .048, 0x25534b), (1.037,.166,0x35766a), (1.072,.203,0x398478),
        (1.074,.232,0x589c89), (1.061,.25,0x93c1a6), (1.027,.253,0x5d9683),
        (.983,.225,0x377b70), (.803,.151,0x34685a), (.615,.127,0x21554c),
        (.535,.113,0x173833), (.491,.104,0x0f2926), (.406,.103,0x061711), (.30,.103,0x0e251e)])
    plate.finish = 'Brass'
    for r, z, thickness in [(1.056,.251,.016),(.985,.23,.007)]:
        plate.ring((0,0,z), r*X, r*Y, thickness, 0xecc581, 64)
    plate.object('Celadon saucer', parent)
    cup = accent('Cup', parent, (0,0,.104))
    stone = Form('Enamel')
    lathe(stone, [(.24,0,0x9e7859),(.379,0,0x997358),(.398,.046,0xbb8965),
        (.4,.072,0xe2ba8b),(.494,.114,0xffedc9),(.616,.229,0xffebc8),
        (.686,.357,0xffedce),(.742,.55,0xfff4d4),(.76,.735,0xfae9ca),
        (.751,.787,0xffefd5),(.737,.799,0xfff4dc),(.712,.804,0xfff7e8),
        (.693,.786,0xf6e2c0),(.688,.743,0xf0d5b2),(.676,.596,0xb57a4c),
        (.54,.243,0xc1a17c),(.3,.13,0xf9eacf)])
    # A low, flared ear leaves room for a finger even from the high game camera.
    stone.cord([(.699+.439*sin(a)+.014*cos(a), .187*cos(a)+.028*sin(2*a),
                 .478+.159*cos(a)+.073*sin(a)) for a in (pi*i/36 for i in range(37))],
               .069,0xffefd2,n=14)
    stone.finish = 'Brass'
    stone.ring((0,0,.8),.73*X,.73*Y,.011,0xefbe6c,64)
    stone.ring((0,0,.73),.758*X,.758*Y,.008,0xd09b4e,64)
    stone.object('Ivory cup', cup)
    drink = Form('Latte')
    lathe(drink, [(.689,.712,0xffffff),(.669,.702,0xffffff),(.645,.701,0xffffff)])
    drink.object('Milk foam', cup, surface=(1.396,1.396,0))
    air = Air()
    air.patch((.09,.47,1.353), .86*X, .82*Y + 1.21*Z, 0xfff4dc, .15, (.5,0,.5,1), 16)
    air.patch((-.12,.36,1.27), .55*X, .6*Y + .96*Z, 0xffe8c5, .74, (.5,0,.5,1), 16)
    air.emit(cup, 'Rising steam')


def teaser(parent):
    # Two curved vanes share a real swivel at the end of the cord.
    twine = Form('Fleece')
    cord = [Vector((1.44*t,.61*t+.196*sin(2*pi*t),.04+.098*t**5))
            for t in (i/44 for i in range(45))]
    twine.cord(cord, .029, 0xc44335, n=8)
    twine.cord([p+Vector((.006,.016*cos(i*.7),.024)) for i,p in enumerate(cord)],
               .007, 0xffb981, n=5)
    twine.finish = 'Brass'
    twine.ring((0,0,.065),.097*X,.097*Y,.021,0xedb655)
    twine.object('Teaser line', parent)
    hinge = accent('Feather', parent, (-.05,-.053,.069), 142)
    quill = Form('Fleece')
    for side, length, wide, shade, highlight in [
            (-1,1.27,.188,0x9c3737,0xff8261),(1,1.61,.234,0x154f53,0x6bcac4)]:
        spread = Quaternion(Z,side*.219)
        def at(t, u=0):
            radius = wide * sin(pi*t)**.69 * (1.32-.68*t)
            return spread @ Vector((side*.089*sin(pi*t)+u*radius, .185+length*t-.104*abs(u)*sin(pi*t),
                                    .053+.087*sin(pi*t)+.047*u*u*sin(pi*t)+(.034 if side>0 else 0)))
        for sign in (-1,1):
            rows=[]
            for i in range(39):
                t=i/38
                cut = .29 if (i+sign+side)%9==0 and 6<i<33 else .003
                tone = mix(rgb(shade),rgb(highlight),.36 + .35*t + .135*sign)
                if side>0 and i in (28,29,30,33,34):
                    tone = rgb(0xffe6ad)
                rows.append([quill.point(at(t, sign*u),tone) for u in (0,.64,1-cut)])
            for i in range(len(rows)-1):
                for j in (0,1):
                    verts=(rows[i][j],rows[i][j+1],rows[i+1][j+1],rows[i+1][j])
                    quill.face(*(verts if sign>0 else reversed(verts)))
            for i in range(5,32,3):
                t=i/38
                quill.cord([at(t-.063*j/5, sign*.92*j/5)+.006*Z for j in range(6)],
                           .008, highlight, n=4, end=.09)
        quill.cord([at(i/38)+.009*Z for i in range(39)],.017,0xffe6b2,n=6,end=.17)
    quill.finish='Brass'
    for i in range(4):
        quill.ring((0,.069+.043*i,.077), .084*X,.077*Z,.024,0xe9ae55,n=6)
    quill.finish='Enamel'
    quill.oval((0,.249,.084),(.104,.111,.098),0xd74837)
    quill.object('Dyed feathers',hinge)


def notions(parent):
    # A pair of turned beech needles and a sewn button.
    for n, (pos, angle) in enumerate([((-.16,.44,.066), -122), ((-.30,.12,.066), -127)]):
        pivot = accent('Needle', parent, pos, angle)
        length = 1.68
        needle=Form()
        needle.cord([(0,0,0),(0,.08,0),(0,.29,0)],.006,0xf2c58a,n=9,end=9)
        needle.cord([(0,.283,0),(0,length,0)],.053,0xe3a467,n=12)
        needle.cord([(-.025,.296,.044),(-.025,length-.16,.044)],.004,0xffce89,n=5)
        needle.finish='Brass'
        needle.cord([(0,length-.16,0),(0,length,0)],.063,0xe69c40,n=14)
        needle.ring((0,length-.16,0),.061*X,.061*Z,.011,0xeeba61,n=5)
        needle.finish='Enamel'
        needle.oval((0,length,0),(.102,.131,.102),[0xd55642,0xffc24c][n])
        needle.object('Beech needle',pivot)
    button=Form('Enamel')
    lathe(button,[(.16,0,0x7e4520),(.209,.038,0xc57029),(.209,.082,0xe98124),
        (.19,.105,0xffb74b),(.156,.102,0xfca138),(.143,.074,0xe3852a),
        (.105,.07,0xffbe48)],32)
    button.finish='Paint'
    for x in (-.049,.049):
        for y in (-.049,.049):
            button.oval((x,y,.073),(.023,.023,.007),0x5e371d,8)
        button.finish='Fleece'
        button.cord([(x,y,.079+.023*sin(pi*(y+.05)*10)) for y in (-.05,-.028,0,.028,.05)],
                    .012,0xffefbf,n=5)
    button.object('Honey button',parent,(.35,.66,.004),23)


def stars(parent, sign):
    # Catenaries are behind the HUD. All sockets and halos move with their own pendants.
    cable=Form()
    def cord(t):
        return Vector((sign*(-2.83+5.66*t),.68-(.89+.095*sign)*sin(pi*t),.67+.15*t-.17*sin(pi*t)))
    cable.cord([cord(i/56) for i in range(57)],.023,0x332338,n=7)
    cable.cord([cord(i/56)+.019*Z for i in range(57)],.006,0xcc8742,n=4)
    cable.object('Festoon wire',parent)
    bulbs=Form()
    lights=Air()
    for index,t in enumerate((.165,.315,.5,.675,.82)):
        at=cord(t)
        if index==2:
            pendant=accent('Lantern',parent,at)
            star=Form('Brass')
            star.ring((0,0,.014),.044*X,.048*Y,.012,0xebae40,n=6)
            star.cord([(0,.026,0),(0,-.36,0)],.014,0xd99949,n=6)
            star.ring((0,-.326,0),.045*X,.048*Y,.011,0xefb653,n=5)
            origin=-.59*Y
            star.finish='Lantern'
            if sign<0:
                # A watertight fold keeps all twenty triangles facing out on import.
                points=[]
                for i in range(10):
                    a=tau*i/10
                    points.append(origin+(.31 if i%2==0 else .145)*(sin(a)*X+cos(a)*Y))
                rim = [star.point(p, 0xffcd60 if i%2 else 0xff8f2d)
                       for i,p in enumerate(points)]
                front = star.point(origin+.121*Z, 0xffefad)
                back = star.point(origin-.121*Z, 0xfcb85e)
                for i, tip in enumerate(rim):
                    star.face(front, tip, rim[i-1])
                    star.face(back, rim[i-1], tip)
                star.finish='Brass'
                star.cord(points,.012,0xe99039,n=5,close=True)
            else:
                star.oval(origin,(.218,.24,.218),0xff7643,20)
                star.finish='Brass'
                for i in range(-3,4):
                    r=.217*(1-(i*.24)**2)**.5
                    star.ring(origin+i*.058*Y,r*X,r*Z,.009,0xffb357,n=5)
                for y in (-.235,.235):
                    star.cord([origin+(y-.028)*Y,origin+(y+.028)*Y],.093,0xe6ad48,12)
                star.finish='Fleece'
                for j in range(-2,3):
                    star.cord([origin-.26*Y,origin-.297*Y+.023*j*X,
                               origin-.407*Y+.019*j*X],.011,0xff6446,n=5)
            lamp = star.object('Folded star' if sign<0 else 'Paper lantern',pendant)
            if sign < 0:
                for face in lamp.data.polygons:
                    if len(face.vertices) == 3:
                        face.use_smooth = False
            halo=Air()
            tint=0xffb549 if sign<0 else 0xff7740
            halo.glow(origin,1.39,tint,.24 if sign<0 else .64)
            halo.emit(pendant,'Lantern haze')
        else:
            drop=(.103,.161,0,.101,.123)[index]
            socket=at-drop*Y
            bulbs.finish='Brass'
            bulbs.cord([at,socket],.029,0xc88942,n=8)
            bulbs.ring(socket,.053*X,.053*Z,.014,0xf8bf61,n=6)
            bulbs.finish='Lantern'
            tint=(0xffb25d,0xffe699,0xffc058,0xff8451,0xffdc89)[index if sign<0 else 4-index]
            bulbs.oval(socket-.074*Y,(.087,.104,.087),tint,12)
            lights.glow(socket-.074*Y,.907,tint,.03*index+(.61 if sign>0 else .18))
    bulbs.object('Fairy bulbs',parent)
    lights.emit(parent,'Festoon halos')
