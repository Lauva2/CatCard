"""Separate hinged, rolling and skinned ornaments for the four table edges."""
import bpy
from math import sin, cos, pi, tau, sqrt, radians
from mathutils import Quaternion, Vector
from model import X, Y, Z, Form, child, accent, rgb, mix

def smooth(keys, value):
    # Smooth interpolation of section centres and radii without over-shoot.
    for i, row in enumerate(keys[1:]):
        if value <= row[0]:
            a, b = keys[i], row
            t = (value-a[0])/(b[0]-a[0])
            t = t*t*(3-2*t)
            return mix(a[1:],b[1:],t)
    return keys[-1][1:]

def plant(parent):
    # The planter sits beyond the camera crop. Keep the stems attached from
    # any editor viewing angle, even when the leaves are turning in the light.
    pot=Form('Paint')
    centre=Vector((.92,.645,0))
    walls=[]
    for radius,z,c in ((.437,-1.205,0x753d2c),(.463,-1.174,0xae502f),
            (.607,-.24,0xc8693e),(.665,-.223,0xf09357),(.671,-.086,0xe47b41),
            (.648,-.055,0xef9860),(.57,-.055,0xf29a61),(.567,-.164,0x813d29),
            (.552,-.16,0x4a2617),(.154,-.145,0x56351d)):
        walls.append([pot.point(centre+radius*(X*cos(j*tau/42)+Y*sin(j*tau/42))+Z*z,c) for j in range(42)])
    pot.skin(walls)
    pot.object('Terracotta',parent)
    stems=Form('Foliage')
    for idx,(ox,oy,oz,angle,length,wide) in enumerate((
        (-.14,.19,.326,146,2.14,.512),(-.215,-.05,.14,104,1.31,.431),
        (.107,-.32,.035,177,1.55,.44),(-.202,.38,.989,135,1.31,.435))):
        end=Vector((ox,oy,oz))
        tangent=Quaternion(Z,radians(angle)) @ Y
        root=centre+Vector((.055*(idx-1.5),.065*sin(idx*1.9),-.21))
        # Curve out of the pot upright and meet the petiole tangentially.
        arc=root.lerp(end,.19)+Z*(.77+.38*oz)
        neck=end-.31*tangent-Z*.058
        stems.cord([(1-t)**3*root+3*t*(1-t)**2*arc+3*t*t*(1-t)*neck+t**3*end
                    for t in (j/24 for j in range(25))],.044,0x5e8034,7,end=.72)
        stem=accent('Leaf',parent,(ox,oy,oz),angle)
        f=Form('Foliage')
        # The young, upper leaf arches over the three trailing leaves. Keep
        # clearance as the neighbouring blades sway in opposite directions.
        droop=.025 if idx==3 else .35
        def edge(t,w):
            u=t*pi
            r=wide*(max(.00008,sin(u))**.69)*(1.19-.53*t)
            return Vector((r*w+sin(u)*.089, .39+t*length-.14*w*w*sin(u)*(1-t),
                -.13*t - droop*t*t + .199*sin(u) + .103*w*w*sin(u) + .114*w*sin(t*pi*1.2+idx)*sin(u)**.45))
        f.cord([(0,-.014,-.002),(.003,.09,.016),(.02,.23,.016),edge(0,0)],.029,0x68823d,8,end=.65)
        rings=[]
        for i in range(31):
            t=i/30
            ring=[]
            for side in (1,-1):
                for k in range(-10,11):
                    w=k*.10*side
                    pos=edge(t,w)
                    pos.z += side*.013
                    pigment = mix(rgb(0x275c3b),rgb(0x8baa48),.48+.26*w+.2*cos(t*9+idx))
                    pale = .33*sin(6*t+2*w+idx)+.16*sin(17*t-4*w)+.15*cos(21*w+7*t)
                    pigment = mix(pigment,rgb(0xdcc85a),max(0,pale+abs(w)*.35-.26)*1.65)
                    ring.append(f.point(pos,pigment))
            rings.append(ring)
        f.skin(rings, caps=False)
        for edge_row in (rings[0],rings[-1]):
            for n in range(20):
                f.face(edge_row[n],edge_row[n+1],edge_row[-n-2],edge_row[-n-1])
        f.cord([edge(i/20,0)+.017*Z for i in range(21)],.015,0xb2b95d,n=6,end=.10)
        for side in (-1,1):
            for i in range(5):
                f.cord([edge(.10+.14*i+.18*(j/10)**1.45,side*.92*j/10)+.015*Z for j in range(11)],
                        .006,0xaab25b,n=4,end=.18)
        f.object('Pothos blade',stem)
    stems.object('Vines',parent)

def yarn(parent):
    roll=accent('Yarn',parent,(0,0,.71))
    ball=Form('Fleece')
    ball.oval((0,0,0),(.66,.66,.66),0xab4346,30)
    shades=[0xd7655b,0xef8c72,0xc54e51,0xe47a65,0xe8856e,0xd86558,0xe57762]
    # Bundles of adjacent turns. Alternate their axes and build up the outer layers.
    for k in range(7):
        q=Quaternion(Z,k*2.12) @ Quaternion(X,.48+.38*k)
        r=.656+.011*k
        for j in range(7):
            h=(j-3)*.056
            def turn(a):
                shift = h+.073*sin(2*a+.74*k)
                radius = sqrt(r*r-shift*shift)
                return q @ Vector((radius*cos(a),radius*sin(a),shift))
            ball.cord([turn(tau*i/56) for i in range(56)],.032,shades[(k*2+j)%7],n=7,close=True)
    ball.object('Wrapped coral wool',roll)
    loose=Form('Fleece')
    # Tuck the loose end into a curl between the ball and the lower blanket stitch.
    thread=[(.13+.98*sin(t*1.94),-.04-.17*sin(t*5.52)-.19*sin(t*pi),
             .041+.19*max(0,1-2.8*t)**2) for t in (i/53 for i in range(54))]
    loose.cord(thread,.036,0xe67861,n=8)
    loose.object('Loose yarn',parent)

def mouse(parent):
    pivot=accent('Mouse',parent)
    body=Form('Fleece')
    profile=[(-.83,.01,.01,.365),(-.76,.20,.20,.362),(-.55,.36,.32,.343),
             (-.23,.44,.365,.37),(.02,.41,.34,.359),(.36,.34,.276,.305),
             (.67,.222,.19,.242),(.83,.107,.093,.211),(.885,.012,.017,.195)]
    sections=[]
    for i in range(52):
        y=-.83+1.715*i/51
        w,h,z=smooth(profile,y)
        sections.append((0,y,z,w,h))
    body.loft(sections,0xe9d2ab,32)
    body.oval((0,.878,.238),(.099,.077,.078),0xe28177)
    for s in (-1,1):
        turn=Quaternion(Y,s*.59) @ Quaternion(X,-.48)
        body.oval((s*.326,.032,.611),(.178,.106,.203),0xd58d78,18,turn)
        body.oval((s*.345,.069,.664),(.137,.086,.156),0xf7aa96,18,turn)
        body.finish='Enamel'
        body.oval((s*.202,.52,.445),(.058,.057,.061),0x34242b)
        body.oval((s*.196,.531,.494),(.02,.02,.016),0xfff4dc,10)
        body.finish='Paint'
        for j in range(3):
            body.cord([(s*(.133+t*.043),.725+.008*t*(j-1)+.08*sin(t*.29+j),.269+.049*sin(.25*t))
                       for t in range(11)],.008,0xfff3d4,n=5,end=.23)
    body.finish='Fleece'
    body.cord([(.33*sin(t/12),-.69-.038*t,.068+.27*max(0,1-t/15)**2) for t in range(40)],
              .036,0xde7c76,8,end=.74)
    for j in range(11):
        y=-.55+j*.089
        def seam(v):
            w,h,z=smooth(profile,v)
            return (.008*sin(10*v),v,z+h+.005)
        body.cord([seam(y),seam(y+.031),seam(y+.055)],.011,0xb76552,n=5)
    body.object('Hand sewn mouse',pivot)

def tail(parent):
    pivot=accent('Tail',parent)
    length=3.04
    def axis(t):
        return Vector((.48*t*t*t-.13*sin(pi*t),length*t,.375+.043*sin(pi*t)))
    body=Form('Fleece')
    rings=[]
    for i in range(132):
        t=i/131
        center=axis(t)
        radius=(.35-.111*t+.045*sin(pi*t))*sqrt(max(.0008,1-max(0,(t-.9)*10)**2))
        rings.append((center.x,center.y,center.z,radius,radius*.94))
    def stripes(p,a,i):
        t=i/131
        k=sin(t*10.2*pi+.48*sin(3*a)+.12*sin(a*11+t*4))
        col=mix(rgb(0xa39a94),rgb(0x4b4450),(k-.14)*2.7)
        return mix(col,rgb(0xf0d6b4),(t-.854+.012*sin(5*a))*42)
    body.loft(rings,stripes,36)
    obj=body.object('Ringed tail',pivot)
    # One continuous surface, with weights fading between neighbouring bones.
    skeleton=bpy.data.armatures.new('Tail rig')
    rig=child('Tail rig',pivot,data=skeleton)
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    previous=None
    count=7
    for i in range(count):
        bone=skeleton.edit_bones.new('Curl_'+str(i))
        bone.head=(0,length*i/count,0)
        bone.tail=(0,length*(i+1)/count,0)
        if previous:
            bone.parent=previous
            bone.use_connect=True
        previous=bone
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.modifiers.new('Flexible spine','ARMATURE').object=rig
    groups=[obj.vertex_groups.new(name=b.name) for b in skeleton.bones]
    for vertex in obj.data.vertices:
        t=max(0,min(count-1,vertex.co.y/length*count-.5))
        n=int(t)
        groups[n].add([vertex.index],1-(t-n),'REPLACE')
        if t>n:
            groups[n+1].add([vertex.index],t-n,'REPLACE')

def collar(parent):
    band=Form()
    def base(t):
        return Vector((t,-.38+.315*t*t,.048))
    for lift,width,color in ((0,.36,0x7e3823),(.05,.316,0xad4431)):
        rows=[]
        for i in range(67):
            a=-2.4+i*.07
            p=base(a)+Z*lift
            across=Vector((-.63*a,1,0)).normalized()
            rows.append([band.point(p+across*(w*width)+Z*z,color)
                         for w,z in ((-.5,0),(-.5,.032),(-.47,.048),(.47,.048),(.5,.032),(.5,0))])
        band.skin(rows)
    for sign in (-1,1):
        for j in range(34):
            a=-2.25+.12*j
            band.cord([base(t)+Vector((-.63*t,1,0)).normalized()*sign*.124+.102*Z
                       for t in (a,a+.072)],.008,0xeaa56d,n=5)
    for j in range(4):
        band.oval(base(.86+j*.264)+.102*Z,(.037,.039,.011),0x472521,10)
    link=base(.51)
    band.finish='Brass'
    band.ring(link+.048*Z,.084*X,.27*Y,.033,0xeab452)
    band.ring(link-.28*Y+.068*Z,.109*X,.132*Y,.023,0xe6a841)
    band.object('Saddle stitch collar',parent)
    pivot=accent('Bell',parent,link-.36*Y+.11*Z,-17)
    bell=Form('Brass')
    c=Vector((0,-.33,.092))
    bell.oval(c,(.237,.24,.232),0xe7a53c,28)
    bell.ring(c,.238*X,.236*Z,.019,0xf1ba52,40)
    bell.ring((0,-.055,.07),.086*Y,.069*Z,.021,0xe7ad4c)
    bell.finish='Paint'
    bell.oval(c-.12*Y+.199*Z,(.056,.039,.019),0x472826,16,Quaternion(X,.55))
    bell.cord([c+Vector((0,-.24*sin(.52+j*.093),.233*cos(.52+j*.093))) for j in range(13)],
              .014,0x552f1b)
    bell.object('Brass jingle',pivot)

def notebook(parent):
    cover=Form()
    for z in (.084,.334):
        cover.slab((0,0,z),2.24,2.73,.08,.086,.026,0x697350)
    cover.slab((0,0,.259),2.13,2.64,.181,.057,.014,0xe9c993)
    for i in range(5):
        cover.slab((0,0,.104+.029*i),2.14,2.65,.01,.05,.004,0xc2a678)
    cover.slab((-.99,0,.339),.233,2.72,.31,.05,.028,0x535f45)
    cover.slab((-.55,.50,.19),.129,2.17,.025,.034,.01,0xab4a39)
    cover.finish='Brass'
    cover.slab((-.735,0,.338),.018,2.54,.009,.008,.003,0xedbe70)
    cover.slab((0,1.265,.338),1.48,.018,.009,.008,.003,0xedbe70)
    cover.object('Bound notebook',parent)
