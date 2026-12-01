"""Bake a terrain-conforming environment corridor into render sections addressed by world cell."""
import argparse
import json
import math
import struct
from collections import defaultdict
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree


PROJECT = Path(__file__).resolve().parents[2]
AUTHORING = PROJECT / "Assets/MochiGrove/World/BlueCorridor/Authoring"
RASTERS = PROJECT / "SourceArt/WorldIsland/v004"
GRID = 16000.0 / 4032
CELL_SIZE = 512 * GRID
WORLD_MIN = -4 * CELL_SIZE
FULL_TURN = math.tau

SNOW = (210, 231, 242)
MEADOW = (101, 150, 75)
FOREST = (62, 112, 62)
TRAIL = (178, 144, 97)
STONY_TRAIL = (155, 157, 152)


def clean_float(value):
    return max(0.0, min(1.0, value))


def smooth(value):
    value = clean_float(value)
    return value * value * (3.0 - 2.0 * value)


def mix(left, right, ratio):
    ratio = clean_float(ratio)
    return tuple(a + (b - a) * ratio for a, b in zip(left, right))


def shade(color, amount):
    return tuple(c * amount for c in color)


def wave(x, z, scale):
    return (math.sin(x * 0.159 * scale + z * 0.11 * scale) *
            math.cos(z * 0.097 * scale - x * 0.11 * scale) * .5 + .5)


def directions(angle):
    return math.cos(angle), math.sin(angle)


class Terrain:
    def __init__(self):
        with Image.open(RASTERS / "Heightmap.png") as source:
            self.height = np.asarray(source).astype(np.float32) * (3200 / 65535) - 180

    def samples(self, points):
        points = np.asarray(points)
        return map_coordinates(self.height, ((points[:, 1] + 8000) / GRID, (points[:, 0] + 8000) / GRID),
                               order=1, mode="nearest")

    def point(self, x, z):
        return float(self.samples([(x, z)])[0])


class Route:
    def __init__(self, profile, points):
        self.segments = profile["segments"]
        self.transitions = profile["transitionMetres"]
        self.keep_out = profile["keepOut"]
        self.points = np.asarray(points)
        self.station = np.r_[0, np.cumsum(np.linalg.norm(np.diff(self.points, axis=0), axis=1))]
        self.tree = cKDTree(self.points)

    def preserve(self, x, z, extra=0.0):
        return any(math.hypot(x - spot["at"][0], z - spot["at"][1]) < spot["radius"] + extra
                   for spot in self.keep_out)

    def context(self, s):
        for i, segment in enumerate(self.segments[:-1]):
            if s < segment["endsAt"] + self.transitions * .5:
                blend = smooth((s - segment["endsAt"]) / self.transitions + .5)
                return segment, self.segments[i + 1], blend
        return self.segments[-1], self.segments[-1], 0.0

    def coverage(self, s):
        first, second, amount = self.context(s)
        left = first["biome"]
        right = second["biome"]
        snow = (1 - amount) * (left == "Snow") + amount * (right == "Snow")
        forest = (1 - amount) * (left == "Forest") + amount * (right == "Forest")
        def profile(name):
            return first[name] + (second[name] - first[name]) * amount
        return snow, forest, profile("core"), profile("view"), profile("crownDensity"), profile("groundDensity")

    def offsets(self, i):
        delta = self.points[min(len(self.points) - 1, i + 1)] - self.points[max(i - 1, 0)]
        return delta / np.linalg.norm(delta)


class Geometry:
    def __init__(self, profile):
        self.parts = defaultdict(lambda: ([], []))
        self.chunk = profile["chunkMetres"]

    def part(self, surface, x, z):
        cell = int((x - WORLD_MIN) // CELL_SIZE), int((z - WORLD_MIN) // CELL_SIZE)
        return self.parts[(cell, int(x // self.chunk), int(z // self.chunk), surface)]

    @staticmethod
    def vertex(mesh, position, color, alpha=255):
        mesh[0].append((*position, *[max(0, min(255, round(c))) for c in color], alpha))
        return len(mesh[0]) - 1

    @staticmethod
    def triangle(mesh, a, b, c):
        mesh[1].extend((a, b, c))

    def quad(self, mesh, a, b, c, d):
        self.triangle(mesh, a, b, c)
        self.triangle(mesh, a, c, d)

    def blade(self, mesh, x, y, z, a, length, width, rise, color):
        dx, dz = directions(a)
        p = self.vertex(mesh, (x, y, z), shade(color, .71))
        left = self.vertex(mesh, (x + dx * length * .48 - dz * width, y + rise * .66, z + dz * length * .48 + dx * width),
                           shade(color, .88))
        crest = self.vertex(mesh, (x + dx * length * .52, y + rise * .77 + .11 * length, z + dz * length * .52), color)
        right = self.vertex(mesh, (x + dx * length * .48 + dz * width, y + rise * .66, z + dz * length * .48 - dx * width),
                            shade(color, .97))
        tip = self.vertex(mesh, (x + dx * length, y + rise, z + dz * length), shade(color, 1.12))
        self.quad(mesh, p, left, tip, crest)
        self.quad(mesh, p, crest, tip, right)

    def limb(self, mesh, start, end, radius, tip, color, sides=6):
        x, y, z = start
        xx, yy, zz = end
        if abs(yy - y) < .05:
            yy += .06
        axis = np.array((xx - x, yy - y, zz - z))
        axis /= np.linalg.norm(axis)
        normal = np.cross(axis, [0, 0, 1] if abs(axis[2]) < .85 else [1, 0, 0])
        normal /= np.linalg.norm(normal)
        tangent = np.cross(normal, axis)
        lower, upper = [], []
        for i in range(sides):
            a = FULL_TURN * i / sides
            offset = (normal * math.cos(a) + tangent * math.sin(a))
            bark = shade(color, .79 + (i * 13 % sides) * .06)
            lower.append(self.vertex(mesh, np.array(start) + radius * offset, bark))
            upper.append(self.vertex(mesh, np.array((xx, yy, zz)) + tip * offset, shade(bark, 1.07)))
        for i in range(sides):
            j = (i + 1) % sides
            self.quad(mesh, lower[i], upper[i], upper[j], lower[j])

    def volume(self, mesh, x, y, z, rx, ry, rz, color, rng, snow=0, sides=7, rock=False):
        phase = rng.uniform(0, FULL_TURN)
        silhouette = [rng.uniform(.78, 1.19) for _ in range(sides)]
        rings = []
        steps = [(-.42, .67), (-.08, 1), (.57, .91), (.86, .55)] if rock else [(-.56, .63), (0, 1), (.66, .73)]
        for j, (level, scale) in enumerate(steps):
            row = []
            for i in range(sides):
                a = phase + FULL_TURN * i / sides + j * .078
                cosa, sina = directions(a)
                r = scale * silhouette[i]
                tone = shade(color, .68 + .15 * j + .086 * math.sin(i * 2.7 + j))
                tone = mix(tone, SNOW, snow * smooth((level + .16) / .72))
                row.append(self.vertex(mesh, (x + rx * (r * cosa + .08 * level), y + ry * (level + rng.uniform(-.13, .11)),
                                              z + rz * (r * sina + .11 * level)), tone))
            if rings:
                for i in range(sides):
                    k = (i + 1) % sides
                    self.quad(mesh, rings[-1][i], row[i], row[k], rings[-1][k])
            rings.append(row)
        top = self.vertex(mesh, (x + .12 * rx, y + ry, z), mix(shade(color, 1.07), SNOW, snow))
        for i in range(sides):
            self.triangle(mesh, rings[-1][i], top, rings[-1][(i + 1) % sides])

    def save(self, destination):
        with destination.open("wb") as file:
            file.write(struct.pack("<i", len(self.parts)))
            dtype = np.dtype([("xyz", "<f4", 3), ("rgba", "u1", 4)])
            for ((cx, cz), tx, tz, surface), (vertices, indices) in sorted(self.parts.items()):
                file.write(struct.pack("<iii", cx, cz, surface))
                name = f"{cx}_{cz} {tx}_{tz} {surface}".encode()
                file.write(struct.pack("<i", len(name)) + name + struct.pack("<ii", len(vertices), len(indices)))
                xyzrgba = np.asarray(vertices)
                packed = np.empty(len(vertices), dtype=dtype)
                packed["xyz"], packed["rgba"] = xyzrgba[:, :3], xyzrgba[:, 3:]
                file.write(packed.tobytes())
                file.write(np.asarray(indices, dtype="<i4").tobytes())


def paint_road(g, route, terrain):
    lanes = np.array([-6.2, -4.6, -3.1, -2.0, -1.1, 0, 1.1, 2, 3.1, 4.6, 6.2])
    offsets = np.array([route.offsets(i) for i in range(len(route.points))])
    across = offsets[:, [1, 0]] * [1, -1]
    trail = route.points[:, None, :] + across[:, None, :] * lanes[None, :, None]
    height = terrain.samples(trail.reshape(-1, 2)).reshape(len(trail), len(lanes))
    for i in range(len(trail) - 1):
        x, z = (route.points[i:i + 2]).mean(axis=0)
        if route.preserve(x, z):
            continue
        mesh = g.part(0, x, z)
        rows = []
        for j in (i, i+1):
            snow, forest, *_ = route.coverage(route.station[j])
            dirt = mix(TRAIL, STONY_TRAIL, snow)
            outside = mix(mix(MEADOW, FOREST, forest), SNOW, snow)
            row = []
            for k, side in enumerate(lanes):
                xx, zz = trail[j, k]
                center = abs(side) + .38 * math.sin(j * .53 + side * .29)
                color = mix(shade(dirt, .91 + .13 * wave(xx, zz, 6)), outside, smooth((center - 1.1) / 3))
                # Small depth bias keeps the marking attached to the v004 terrain.
                alpha = round(255 * (1 - smooth((center - 3.4) / 2.75)))
                row.append(g.vertex(mesh, (xx, height[j, k] + .205, zz), color, alpha))
            rows.append(row)
        a, b = rows
        for j in range(len(lanes) - 1):
            g.quad(mesh, a[j], b[j], b[j + 1], a[j + 1])


def spruce(g, x, y, z, h, span, snow, rng, far):
    wood = g.part(3, x, z)
    leaves = g.part(2, x, z)
    lean = rng.uniform(-.82,.85)
    g.limb(wood, (x,y-.18,z), (x+lean*.25,y+h*.61,z),h*.034,h*.017,(95,91,77))
    g.limb(wood, (x+lean*.25,y+h*.61,z), (x+lean,y+h,z),h*.017,.025,(108,103,89))
    count = 6 if far else 8
    offset = rng.uniform(0,FULL_TURN)
    for tier in range(count):
        f = .25 + .73 * tier / count
        cx = x + lean * f
        yy = y + h * f
        tone = mix((49,91,83), (147,184,196), snow * (.25 + .047 * tier))
        for i in range(5):
            a = i * FULL_TURN / 5 + tier * 2.132 + offset
            l = h * span * (.34 + rng.uniform(-.062,.041)) * (1 - f) ** 1.18
            dx, dz = directions(a)
            g.blade(leaves, cx, yy, z, a, l*1.17, l*.19, -l*.22, tone)
            if not far:
                for side in (-1,1):
                    g.blade(leaves,cx+l*.49*dx,yy-l*.095,z+l*.49*dz,a+side*.86,l*.55,l*.16,-l*.29,shade(tone,.89))
            if snow > .26 and rng.random() < snow*.82:
                g.blade(leaves,cx+.11*l*dx,yy+.089*l,z+.11*l*dz,a,l*.90,l*.185,-l*.18,mix(tone,SNOW,.77))
    g.blade(leaves,x+lean*.87,y+h*.9,z,offset,h*.10,h*.018,h*.072,mix((75,109,105),SNOW,snow*.61))


def broadleaf(g, x, y, z, h, size, snow, rng, far):
    wood=g.part(3,x,z)
    leaves=g.part(2,x,z)
    nc=3 if far else 5
    c=mix((43,109,61),(103,153,78),rng.uniform(0,1))
    c=mix(c,(145,178,165),snow*.67)
    bend=rng.uniform(-.8,.8)
    g.limb(wood,(x,y-.20,z),(x+bend*.46,y+h*.53,z),h*.055,h*.025,(112,93,62))
    for j in range(nc):
        a=j*2.4+rng.uniform(-.34,.34)
        dx,dz=directions(a)
        r=rng.uniform(.40,.90)*size
        xx,zz=x+dx*r+bend,z+dz*r
        yy=y+h*rng.uniform(.72,.98)
        g.limb(wood,(x+bend*.46,y+h*.50,z),(xx,yy,zz),h*.021,.021,(109,85,55),5)
        rad=size*rng.uniform(.47,.71)
        g.volume(leaves,xx,yy,zz,rad*1.18,rad*.62,rad,c,rng,snow*.26,6)
        if not far:
            for i in range(4):
                an=a+i*1.862
                co,si=directions(an)
                g.volume(leaves,xx+rad*.75*co,yy+rng.uniform(-.45,.37)*rad,zz+rad*.8*si,rad*.52,rad*.39,rad*.44,
                         shade(c,rng.uniform(.92,1.15)),rng,snow*.14,5)


def understory(g,x,y,z,snow,forest,rng):
    small=g.part(4,x,z)
    tone=mix(mix((100,152,67),(50,120,74),forest),(164,199,210),snow*.82)
    f=rng.uniform(.65,1.40); a=rng.uniform(0,FULL_TURN)
    for i in range(5):
        g.blade(small,x,y,z,a+i*2.399,f*rng.uniform(.145,.55),f*rng.uniform(.032,.084),f*rng.uniform(.09,.43),tone)
    if rng.random() > .83:
        c=mix((241,218,173),(99,179,223),snow)
        for i in range(3):
            g.blade(small,x+.018*i,y+.23*f,z,a+i*2.4,.093,.028,.024,c)


def contours_and_planting(g, route, terrain, profile):
    rng=Random(profile["seed"])
    margin=max(155,max(segment["view"] for segment in profile["segments"])+2)
    low=route.points.min(axis=0)-margin
    high=route.points.max(axis=0)+margin
    stride=profile["innerPace"]
    x=np.arange(low[0],high[0],stride)
    z=np.arange(low[1],high[1],stride)
    xx,zz=np.meshgrid(x,z)
    sites=np.stack([xx.ravel(),zz.ravel()],axis=1)
    distance,index=route.tree.query(sites)
    near=distance < max(segment["view"] for segment in profile["segments"])+1
    sites=sites[near]
    index=index[near]
    distance=distance[near]
    ground=terrain.samples(sites)
    for n,((x,z),i,dist,y) in enumerate(zip(sites,index,distance,ground)):
        if dist < 3.35 or route.preserve(x,z,1.5):
            continue
        station=route.station[i]
        snow,forest,core,view,crown,cover=route.coverage(station)
        if dist > view:
            continue
        far=dist > core
        if far and n % max(1, round((profile["outerPace"] / stride)**2)) != 0:
            continue
        front=route.offsets(i)
        side=front[1]*(x-route.points[i,0])-front[0]*(z-route.points[i,1])
        clearing=.38+.62*smooth((wave(x,z,.43)-.19)/.52)
        grove=smooth((wave(x,z,.80)-.20)/.65)
        silhouette=(.22 if far else .31)*crown*clearing*(.19+1.15*grove)
        if 6 < abs(side) < 20:
            silhouette*=.48+.78*smooth((wave(x,z,.51)-.29)/.45)
        if abs(side)>9 and rng.random()<silhouette:
            h=rng.uniform(5.5,11.7)*(1.06 if forest>.5 else .93)
            if rng.random()<snow*.87+.18:
                spruce(g,x,y,z,h,rng.uniform(.78,1.3),snow,rng,far)
            else:
                broadleaf(g,x,y,z,h,h*rng.uniform(.28,.43),snow,rng,far)
            if not far:
                for j in range(4):
                    a=rng.uniform(0,FULL_TURN)
                    dx,dz=directions(a)
                    xx,zz=x+dx*1.9,z+dz*1.9
                    understory(g,xx,terrain.point(xx,zz),zz,snow,forest,rng)
            continue
        if rng.random()<.042+snow*.035 and abs(side)>5.1:
            s=rng.uniform(.48,2.55)*(1.26 if snow>.55 else 1)
            g.volume(g.part(1,x,z),x,y+s*.07,z,s*1.15,s*.75,s*.83,
                     mix((121,134,120),(139,166,181),snow),rng,snow*.77,7,True)
        if not far and rng.random() < cover*(.19+.40*clearing):
            for j in range(2 if forest>.32 or snow>.37 else 4):
                dx,dz=rng.uniform(-1.6,1.6),rng.uniform(-1.32,1.32)
                xx,zz=x+dx,z+dz
                yy=terrain.point(xx,zz)
                if route.tree.query((xx,zz))[0]>2.9:
                    understory(g,xx,yy,zz,snow,forest,rng)
        if snow+forest<.48 and 9 < abs(side) < 48 and station < route.station[-1]-48:
            plot=math.floor((station + 2.5*math.sin(side*.18))/26)
            lane=math.floor((side+1.55*math.sin(station*.082))/12)
            u=(station+2.5*math.sin(side*.18))%26
            v=(side+1.55*math.sin(station*.082))%12
            if 1.5 < u < 24.8 and 1 < v < 10.8 and (plot*5+lane*7)%6<4:
                g0=g.part(4,x,z)
                color=mix((156,177,74),(216,192,88),((plot+lane)%4)/3)
                for h in range(6):
                    tt=h/5
                    shift=(tt-.5)*stride
                    for k in range(3):
                        lateral=(k-1)*.30
                        xx=x+front[0]*shift+front[1]*lateral
                        zz=z+front[1]*shift-front[0]*lateral
                        yy=terrain.point(xx,zz)
                        g.blade(g0,xx,yy,zz,rng.uniform(0,FULL_TURN),.14,.045,rng.uniform(.31,.64),color)


def dress_shoulders(g, route, terrain):
    # Ground paint follows the same transverse stations as the trail and fades before the native terrain.
    widths = np.array([3.15, 4.8, 6.4, 9, 12.2, 16.5, 22, 28, 36, 44, 52])
    sides = np.r_[-widths[::-1], widths]
    ahead = np.array([route.offsets(i) for i in range(len(route.points))])
    cross = ahead[:, [1, 0]] * [1, -1]
    shoulder = route.points[:, None, :] + cross[:, None, :] * sides[None, :, None]
    height = terrain.samples(shoulder.reshape(-1, 2)).reshape(len(shoulder), len(sides))
    for i in range(len(shoulder) - 1):
        x, z = route.points[i]
        if route.preserve(x, z, 3):
            continue
        mesh = g.part(7, x, z)
        rows = []
        for j in (i, i+1):
            snow, forest, *_ = route.coverage(route.station[j])
            station = route.station[j]
            row = []
            for k, offset in enumerate(sides):
                xx, zz = shoulder[j, k]
                d = abs(offset)
                n = wave(xx, zz, 2.8)
                biome = mix(mix((103,154,73), (65,113,65),forest), (197,222,233),snow)
                color = shade(biome, .82+.23*n)
                farm = 1-snow-forest
                field = (storm := (station + 4.2*math.sin(offset*.115))) % 46
                lane = (offset + 2.25*math.sin(station*.107)) % 13
                if d>6.4 and field>2.1 and lane>1.8 and farm>.07:
                    kind = (math.floor(storm/46)*5 + math.floor(offset/13)*7)%5
                    palette = [(166,179,79),(134,163,70),(184,172,92),(97,145,61),(117,158,65)]
                    color = mix(color,shade(palette[kind],.87+.21*n),farm*.92)
                if farm>.3 and d>8:
                    bank=1-smooth((min(field,46-field)-.6)/2.1)
                    verge=1-smooth((min(lane,13-lane)-.4)/1.35)
                    color=mix(color,(151,127,88),max(bank,verge)*farm*.66)
                if d<6.5:
                    color=mix(mix(TRAIL,STONY_TRAIL,snow),color,smooth((d-2.35)/4.15))
                high = height[j,k]+.11+.11*n
                alpha=round(255*(1-smooth((d-20.5)/31))*.96)
                row.append(g.vertex(mesh,(xx,high,zz),color,alpha))
            rows.append(row)
        for k in range(len(sides)-1):
            if k==len(widths)-1:
                continue
            g.quad(mesh,rows[0][k],rows[1][k],rows[1][k+1],rows[0][k+1])


def frame_landmarks(g, route, terrain, profile):
    rng=Random(profile["seed"]+80)
    for i in range(22,len(route.points)-27,7):
        station=route.station[i]
        snow,forest,_,_,_,_=route.coverage(station)
        front=route.offsets(i)
        origin=route.points[i]
        for side in (-1,1):
            distance=rng.uniform(5.5,12.5)
            x,z=origin + np.array([front[1],-front[0]])*side*distance
            if route.preserve(x,z,3):
                continue
            natural=wave(x,z,.57)
            y=terrain.point(x,z)
            if snow>.37 and natural>.42:
                for j in range(rng.randrange(3,8)):
                    a=rng.uniform(0,FULL_TURN)
                    q=rng.uniform(.1,4.1)
                    xx=x+math.cos(a)*q
                    zz=z+math.sin(a)*q
                    if route.tree.query((xx,zz))[0]<3.8:
                        continue
                    yy=terrain.point(xx,zz)
                    size=rng.uniform(.48,1.8)
                    g.volume(g.part(1,xx,zz),xx,yy+size*.12,zz,size*1.21,size*rng.uniform(.44,.92),size*.99,
                             (127,159,174),rng,snow*.81,7,True)
                if rng.random()<.62:
                    spruce(g,x,y,z,rng.uniform(5.3,9.8),rng.uniform(.94,1.2),snow,rng,False)
            if forest>.27 and natural>.31:
                if forest>.56 and natural>.47 and distance<10.6:
                    if rng.random()>.18:
                        broadleaf(g,x,y,z,rng.uniform(3.4,7.7),rng.uniform(1.8,2.75),snow,rng,False)
                    else:
                        spruce(g,x,y,z,rng.uniform(3.8,6.3),1.06,snow,rng,False)
                for j in range(6):
                    xx=x+rng.uniform(-4,4); zz=z+rng.uniform(-3,3)
                    if route.tree.query((xx,zz))[0]<3.5:
                        continue
                    yy=terrain.point(xx,zz)
                    color=mix((62,118,65),(123,166,77),rng.uniform(.07,.79))
                    size=rng.uniform(.46,1.2)
                    g.volume(g.part(4,xx,zz),xx,yy+size*.27,zz,size*1.24,size*.68,size,color,rng,0,6)
                    for _ in range(3):
                        u,v=xx+rng.uniform(-1.3,1.3),zz+rng.uniform(-1,1)
                        understory(g,u,terrain.point(u,v)+.15,v,snow,forest,rng)
                if natural>.47:
                    h=rng.uniform(.7,2.1)
                    g.volume(g.part(1,x,z),x,y+h*.03,z,h*1.45,h*.67,h*1.08,(111,140,117),rng,.11,8,True)
            if 1-snow-forest>.63 and natural>.49 and station<route.station[-1]-45:
                # Low retaining rows and meadow margins frame an open view without mirroring both sides.
                for j in range(rng.randrange(4,10)):
                    xx,zz=(x+front[0]*(j-3)*1.24, z+front[1]*(j-3)*1.24)
                    yy=terrain.point(xx,zz)
                    s=rng.uniform(.28,.60)
                    g.volume(g.part(1,xx,zz),xx,yy+.05,zz,s*1.7,s*.90,s*.93,(155,146,111),rng,0,6,True)


def field_crossing(g, route, terrain, profile):
    # The stream is a local hand-authored override attached to the existing mapped tributary.
    settings = profile.get("fieldCrossing")
    if not settings:
        return
    river = np.asarray(settings["channel"], dtype=float)
    rng = Random(profile["seed"] + 192)
    arc = np.r_[0, np.cumsum(np.linalg.norm(np.diff(river, axis=0), axis=1))]
    stations = np.r_[np.arange(0, arc[-1], 1.4), arc[-1]]
    center = np.stack([np.interp(stations, arc, river[:, j]) for j in range(2)], axis=-1)
    direction = np.gradient(center, axis=0)
    direction /= np.linalg.norm(direction, axis=-1, keepdims=True)
    banks = direction[:, [1, 0]] * [1, -1]
    half_width = settings["halfWidth"]
    for i in range(len(center) - 1):
        x, z = center[i]
        wet = g.part(8, x, z)
        rows = []
        for j in (i, i+1):
            row = []
            w = half_width * (.88+.22*wave(center[j,0],center[j,1],.86))
            for u in np.linspace(-1,1,9):
                xx,zz=center[j]+banks[j]*u*w
                # Running water shading is local to the channel, above its native terrain.
                height=terrain.point(xx,zz)+.31
                alpha=round(255*(.90+.10*wave(xx,zz,4)))
                color=mix((36,109,145),(139,205,176),smooth((abs(u)-.29)/.72))
                row.append(g.vertex(wet,(xx,height,zz),color,alpha))
            rows.append(row)
        for j in range(8):
            g.quad(wet,rows[0][j],rows[1][j],rows[1][j+1],rows[0][j+1])
        if i%3==0:
            for side in (-1,1):
                xx,zz=center[i]+banks[i]*side*(w+.92)
                if route.preserve(xx,zz,.6):
                    continue
                yy=terrain.point(xx,zz)
                edge=g.part(1,xx,zz)
                radius=rng.uniform(.39,.95)
                g.volume(edge,xx,yy+.035,zz,radius*1.19,radius*.52,radius*.88,(124,148,136),rng,0,7,True)
                for tug in range(3):
                    xp=xx+rng.uniform(-.7,.7)
                    zp=zz+rng.uniform(-.8,.8)
                    understory(g,xp,terrain.point(xp,zp)+.04,zp,0,.12,rng)

    crossing = int(np.argmin(abs(route.station-settings["station"])))
    points = route.points[crossing-5:crossing+6]
    offsets=np.array([route.offsets(i) for i in range(crossing-5,crossing+6)])
    cross=offsets[:,[1,0]]*[1,-1]
    for i in range(len(points)-1):
        if np.linalg.norm(points[i+1]-points[i])<.1:
            continue
        origin=points[i]
        mesh=g.part(9,*origin)
        for band in range(8):
            start=band/8
            end=(band+.96)/8
            rows=[]
            for t in (start,end):
                xz=points[i]*(1-t)+points[i+1]*t
                right=cross[i]*(1-t)+cross[i+1]*t
                blend_up=smooth(min(i+t,10-i-t)*.43)
                row=[]
                for side in (-1,1):
                    xx,zz=xz+right*(1.47*side)
                    yy=terrain.point(xx,zz)+.18+.33*blend_up
                    row.append(g.vertex(mesh,(xx,yy,zz),
                                         shade((153,111,70),rng.uniform(.85,1.2))))
                rows.append(row)
            g.quad(mesh,rows[0][0],rows[1][0],rows[1][1],rows[0][1])
    # A continuous walk plane follows the planks and carries the controller over the shallow wash.
    mesh=g.part(10,*route.points[crossing])
    rows=[]
    for i,p in enumerate(points):
        row=[]
        for side in (-1,1):
            xx,zz=p+cross[i]*(side*1.40)
            yy=terrain.point(xx,zz)+.17+.33*smooth(min(i,10-i)*.43)
            row.append(g.vertex(mesh,(xx,yy,zz),(0,0,0)))
        rows.append(row)
    for a,b in zip(rows,rows[1:]):
        u,v,w,x=a[0],b[0],b[1],a[1]
        p,q,r=(np.array(mesh[0][i][:3]) for i in (u,v,w))
        if np.cross(q-p,r-p)[1]<0:
            g.quad(mesh,x,w,v,u)
        else:
            g.quad(mesh,u,v,w,x)
    for side in (-1,1):
        before=None
        for i in range(1,len(points)-1):
            xx,zz=points[i]+cross[i]*(side*1.5)
            y=terrain.point(xx,zz)+.41+.33*smooth(min(i,10-i)*.43)
            wood=g.part(3,xx,zz)
            post=(xx,y+.89,zz)
            g.limb(wood,(xx,y-.42,zz),post,.082,.062,(140,101,66))
            if before:
                g.limb(wood,before,post,.052,.052,(170,124,75),5)
            before=post


def gate(g, route, terrain):
    last=route.points[-1]
    approach=route.offsets(len(route.points)-1)
    right=np.array((approach[1],-approach[0]))
    center=last+approach*16
    x,z=center
    y=terrain.point(x,z)
    stone=g.part(5,x,z); bronze=g.part(6,x,z)
    rand=Random(114)
    def at(dx,dy,dz):
        v=center+right*dx+approach*dz
        return (v[0],y+dy,v[1])
    def block(target,x0,x1,y0,y1,z0,z1,c):
        rings=[]
        for dy in (y0,y1):
            r=[]
            for dx,dz in ((x0,z0),(x0,z1),(x1,z1),(x1,z0)):
                r.append(g.vertex(target,at(dx,dy,dz),c))
            rings.append(r)
        a,b=rings
        g.quad(target,b[0],b[1],b[2],b[3])
        for i in range(4):
            j=(i+1)%4
            g.quad(target,a[i],b[i],b[j],a[j])
    apron=g.part(0,x,z)
    for j in range(14):
        forward=-29+j*2.1
        for lateral in range(-8,8):
            ips=[]
            for dx,dz in ((lateral,forward),(lateral,forward+2.1),(lateral+1,forward+2.1),(lateral+1,forward)):
                xx,_,zz=at(dx,0,dz)
                yy=terrain.point(xx,zz)+.16
                ips.append(g.vertex(apron,(xx,yy,zz),shade((147,148,124),rand.uniform(.88,1.12)),
                                    255 if -6<lateral<6 else 176))
            g.quad(apron,*ips)
    for side in (-1,1):
        centerX=side*6.05
        for k in range(8):
            b=1.96-(k/8)*.42
            c=shade((194,193,173),rand.uniform(.75,1.05))
            block(stone,centerX-b,centerX+b,-1+k*1.3,.27+k*1.3,-1.68,1.77,c)
        block(stone,centerX-1.95,centerX+1.95,9.37,10.02,-2.1,2.08,(206,207,188))
        block(stone,centerX-1.68,centerX+1.68,10.02,11.02,-1.37,1.38,(177,185,178))
        for dx in [-1.31,1.31]:
            block(stone,centerX+dx-.34,centerX+dx+.34,11.02,12.1,-1.16,1.16,(218,208,185))
        block(bronze,centerX-.74,centerX+.74,5.1,8.28,-1.83,-1.72,(191,121,55))
        block(bronze,centerX-.074,centerX+.074,5.57,7.85,-1.87,-1.83,(248,213,135))
        block(stone,min(side*19,side*7.4),max(side*19,side*7.4),-1,4.7,-.56,1.01,(171,177,163))
    for j in range(13):
        begin=j*math.pi/13;end=(j+1)*math.pi/13
        c=shade((212,209,190),rand.uniform(.87,1.07))
        a,b=([g.vertex(stone,at(math.cos(t)*r,5.25+math.sin(t)*r,d),c)
               for t,r in ((begin,3.98),(begin,5.04),(end,5.04),(end,3.98))] for d in (-1.32,1.41))
        g.quad(stone,*a);g.quad(stone,*reversed(b))
        for i in range(4):
            k=(i+1)%4
            g.quad(stone,a[i],b[i],b[k],a[k])
    block(bronze,-3.82,3.82,-1,5.27,-.7,.18,(105,86,58))
    for j in range(16):
        dx=-3.82+j*.48
        crown=5+math.sqrt(max(0,3.93**2-(dx+.24)**2))
        block(bronze,dx+.021,dx+.47,0,crown,-.74,-.53,(129+rand.randrange(39),106,69))
    block(stone,-.54,.54,9.39,10.54,-1.51,-1.16,(224,185,88))
    for atStation in (route.station[-1]-24, route.station[-1]-38, route.station[-1]-56):
        index=np.argmin(abs(route.station-atStation))
        xp,zp=route.points[index]
        for side in (-1,1):
            xx=xp+right[0]*side*4.4;zz=zp+right[1]*side*4.4
            yy=terrain.point(xx,zz)
            g.volume(g.part(1,xx,zz),xx,yy+.57,zz,.36,1,.40,(183,191,168),rand,0,6,True)


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("destination",type=Path)
    parser.add_argument("--profile", type=Path, default=AUTHORING / "Route profile.json")
    parser.add_argument("--route", type=Path, default=AUTHORING / "Route spine.json")
    args=parser.parse_args()
    profile=json.loads(args.profile.read_text(encoding="utf-8"))
    route=Route(profile,json.loads(args.route.read_text(encoding="utf-8"))["points"])
    if route.points.shape[1]!=2 or not np.isfinite(route.points).all() or np.any(np.diff(route.station)<.1):
        raise ValueError("Route points must be finite XZ coordinates at least 0.1 metre apart.")
    if not math.isfinite(profile["chunkMetres"]) or profile["chunkMetres"]<=0 or profile["innerPace"]<=0:
        raise ValueError("Chunk size and placement interval must be positive.")
    ends=[section["endsAt"] for section in profile["segments"]]
    if not ends or ends[-1]<route.station[-1] or np.any(np.diff(ends)<=0):
        raise ValueError("Segment endpoints must increase and cover the entire route.")
    terrain=Terrain()
    g=Geometry(profile)
    dress_shoulders(g,route,terrain)
    paint_road(g,route,terrain)
    contours_and_planting(g,route,terrain,profile)
    frame_landmarks(g,route,terrain,profile)
    field_crossing(g,route,terrain,profile)
    if profile.get("outerGate", False):
        gate(g,route,terrain)
    g.save(args.destination)
    grades=np.degrees(np.arctan(abs(np.diff(terrain.samples(route.points)))/np.diff(route.station)))
    print(f"{len(g.parts)} sections, {(sum(len(p[1]) for p in g.parts.values())//3):,} triangles, {len({p[0] for p in g.parts})} streamed cells.")
    print(f"{route.station[-1]:.1f} m, 95th percentile grade {np.percentile(grades,95):.1f}°, max {grades.max():.1f}°.")


if __name__ == "__main__":
    main()
