"""Fabrication details for the four play surfaces."""
from math import cos, sin, pi
from random import Random
from model import child, Form, outline
from companions import plant, mouse, yarn, tail, collar, notebook
from details import coffee, flecks, teaser, notions, stars

def support(body):
    base = Form('Desk')
    base.slab((0, .45, -.385), 22, 12, .33, .45, .06, 0x965f46)
    base.object('Walnut underlay', body, surface=(22, 12, .45))

def boards(body, name, widths, start, shade):
    base = Form()
    base.slab((0, .46, -.085), 16.32, 9.16, .35, .30, .05, shade)
    base.object('Apron', body)
    wood = Form(name)
    y = start
    for width in widths:
        wood.slab((0, y + width / 2, 0), 16.44, width-.018, .31, .11, .027)
        y += width
    wood.object('Joined boards', body, surface=(16.44,sum(widths),.5*(start+y)))

def desk(body, props):
    support(body)
    boards(body, 'Desk', [2.16,2.68,2.39,1.99], -4.11, 0x422220)
    collar(child('Collar stand',props,(-7.26,4.72,.08),-10))
    notebook(child('Book stand',props,(7.03,-4.19,.03),33))
    coffee(child('Cafe anchor',props,(-5.91,-2.81,.008),-8))
    flecks(child('Window air',props,(4.8,3.18,.025)),721,
           [(0,0,1.69,.72,17),(1.6,-1,.35,.93,6)],0xffe1a2)

def scratcher(body, props):
    support(body)
    w, d, r = 16.35, 9.16, .61
    tray = Form()
    tray.slab((0,.53,-.21), w-.06, d-.06, .17, r,.056,0x88502b)
    # Raised, folded paper perimeter. Alternating thin layers are visible
    # along the near edge and at the radiused corners.
    tray.profile((0,.53,0),w,d,r,[(.063,.182),(.083,.17),(.10,.14),(.10,.037),
        (.09,.016),(.063,0),(-.31,0),(-.37,.048),(-.37,.17),(-.31,.182)],0xc3834c)
    for i in range(4):
        k = -.026 - i*.074
        tray.profile((0,.53,k),w,d,r,[(0,0),(-.004,-.002),(-.012,-.002),(-.016,0)],0x744024)
    tray.profile((0,.53,0),w,d,r,[(.101,.129),(.102,.121),(.099,.115)],0xe4ad6c)
    tray.object('Laminated kraft frame',body)
    absorbent = Form('Scratcher')
    absorbent.slab((0,.53,0),w-.365,d-.365,.24,r-.18,.028)
    absorbent.object('Corrugated core',body,surface=(w-.36,d-.36,.53))
    # Inset seam of the replaceable core, below the paper lip.
    seam = Form()
    seam.cord([(x,y+.53,.002) for x,y in outline(w-.41,d-.41,r-.20)],.017,0x804528,close=True)
    seam.object('Core seam',body)
    plant(child('Plant anchor',props,(7.98,4.67,.82),0))
    teaser(child('Teaser anchor',props,(6.87,-2.09,.015)))
    flecks(child('Afternoon air',props,(-5.43,2.22,.04)),22,
           [(0,0,1.34,1.21,21),(.65,-1.07,.61,.44,6)],0xffe5ac)

def blanket(body, props):
    support(body)
    w,d,r=16.52,9.18,.46
    cloth=Form('Blanket')
    cloth.slab((0,.53,0),w,d,.36,r,.166)
    cloth.object('Double knit',body,surface=(w,d,.53))
    hem=Form('Fleece')
    hem.cord([(x,y+.53,.004) for x,y in outline(w-.28,d-.28,r-.14,14)],.066,0x245055,n=10,close=True)
    for inset, radius, tone in [(.50,.037,0x3b7872),(.64,.021,0x215154),(.76,.012,0x87a894)]:
        hem.cord([(x,y+.53,.007) for x,y in outline(w-inset,d-inset,r-inset*.37,14)],
                 radius,tone,n=8,close=True)
    for side in (-1,1):
        for i in range(109):
            x=(i-54)*.142
            hem.cord([(x+.025*sin(pi*t/6),.53+side*(d/2-.245+.21*t/6),.01+.067*sin(pi*t/6))
                      for t in range(7)],.017,0x82b0a2,n=5)
        # A contrasting stretch of blanket stitch follows the straight edges.
        for i in range(61):
            x=(i-30)*.251
            y=.53+side*(d/2-.456)
            hem.cord([(x+t*.066,y+.009*sin(t*2),.009+.012*cos(t)) for t in (-1,0,1)],
                     .014,0xd7a96c,n=5)
    hem.object('Blanket stitch',body)
    yarn(child('Yarn anchor',props,(-6.23,-2.97,0)))
    mouse(child('Mouse anchor',props,(7.43,4.01,0),131))
    notions(child('Needles anchor',props,(5.75,-2.52,.02)))
    flecks(child('Wool fibres',props,(-5.96,2.18,.02)),827,
           [(0,0,1.09,1.28,21)],0xffedbc)

def sill(body, props):
    ledge=Form('MoonlitSill')
    ledge.slab((0,-.47,-.385),22,10.16,.24,.13,.046,0x746c7e)
    ledge.object('Sill support',body,surface=(22,10.16,-.47))
    boards(body, 'MoonlitSill', [2.01,3.03,3.59],-4.12,0x151830)
    rail=Form()
    rail.slab((0,4.56,.062),16.86,.236,.39,.056,.043,0x474360)
    rail.slab((0,4.69,.031),16.9,.062,.16,.02,.01,0x22223a)
    rail.slab((0,4.52,.066),16.75,.019,.017,.008,.004,0xa38567)
    for s in (-1,1):
        rail.slab((s*8.05,4.37,.36),.26,1.08,.55,.038,.022,0x443548)
        rail.slab((s*7.9,4.49,.21),.083,.59,.23,.014,.014,0xc88e54)
    rail.object('Open window rail',body)
    # A miniature night street seen from above, beyond the window rail.
    town=Form()
    rng=Random(19)
    town.box((0,6,-2.1),23,4,.19,0x292540)
    for row in range(2):
        x=-10.4
        while x<10.4:
            w=rng.uniform(1.06,1.96)
            x+=w*.5
            y=5.06+row*.83+rng.uniform(-.05,.07)
            h=rng.uniform(-.2,.024)-row*.63
            peak=h+rng.uniform(.28,.45)
            town.finish='Paint'
            facade=rng.choice((0x4e4353,0x473e50,0x343047))
            town.box((x,y+.32,h),w-.13,.60,1.14,facade)
            town.skin([[town.point((x+ix,iy,iz),facade) for ix,iz in
                        ((-.5*w+.06,h),(.5*w-.06,h),(0,peak))]
                       for iy in (y+.02,y+.62)])
            for side in (-1,1):
                roof=rng.choice((0x2a334e,0x38405c,0x303752))
                ends=[(0,peak),(.51*w*side,h-.03)]
                town.skin([[town.point((x+ix,iy,iz),roof) for ix,iz in
                            (ends+[ (ex,ez+.048) for ex,ez in reversed(ends)])]
                           for iy in (y-.06,y+.69)])
                town.cord([(x+ix,y-.063,iz+.045) for ix,iz in ends],.018,0x5d6280,n=5)
            town.box((x,y+.32,peak+.094),.06,.79,.063,0x515976)
            if rng.random()>.68:
                town.box((x-w*.23,y+.3,peak+.068),.117,.139,.26,0x393a52)
            town.finish='Lantern'
            if rng.random()>.17:
                tint=rng.choice((0xffab63,0xffcf84,0xff9147))
                for j in range(rng.choice((1,2,3))):
                    town.box((x-.105+.125*j,y+.003,h+.062),.087,.036,.203,tint)
            x+=w*.5+.05
    town.object('Distant eaves',body)
    tail(child('Tabby anchor',props,(7.94,-3.21,0),107))
    collar(child('Night collar',props,(-7.25,-3.36,.08),47))
    for side in (-1,1):
        stars(child('Festoon anchor',props,(side*4.80,4.80,0)),side)
    flecks(child('Moonbeam',props,(-5.15,1.35,0)),285,
           [(0,0,1.57,1.64,19)],0xb5dcff)
