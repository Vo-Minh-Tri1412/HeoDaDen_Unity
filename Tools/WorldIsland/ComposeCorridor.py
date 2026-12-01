"""Bake an authored interval of the existing world route. Local work never rewrites the island heightmap."""
import argparse
import json
import math
import struct
from collections import defaultdict
from pathlib import Path
from random import Random

import numpy as np
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree

from CorridorGrass import add_grass, grass_parameters
from BuildCorridor import AUTHORING, CELL_SIZE, WORLD_MIN, Terrain, Geometry, mix, shade

TAU = math.tau


def ease(value):
    t = np.clip(value, 0, 1)
    return t*t*(3-2*t)


def undulation(x,z):
    return .48*np.sin(.26*x+.33*z)+.31*np.sin(.77*x-.43*z)+.21*np.cos(.59*z+.28*x)


class CorridorSite:
    def __init__(self, settings, route):
        self.config=settings
        self.points=np.asarray(route)
        self.station=np.r_[0,np.cumsum(np.linalg.norm(np.diff(self.points,axis=0),axis=1))]
        direction=np.gradient(self.points,axis=0)
        self.forward=direction/np.linalg.norm(direction,axis=1)[:,None]
        self.cross=self.forward[:,[1,0]]*[1,-1]
        self.tree=cKDTree(self.points)
        self.terrain=Terrain()
        self.first,self.last=settings["first"],settings["last"]
        self.near=settings["nearRadius"]
        self.intervals=settings["formations"]
        self.landmarks=[]
        self.canopies=[]
        for begin,end,kind,side,offset,scale in self.intervals:
            rng=Random(settings["seed"]+int(begin))
            for along in np.linspace(begin+3,end-3,max(2,int((end-begin)/8))):
                t=along+rng.uniform(-2,2)
                x,z=self.location(t,side*(offset+rng.uniform(-2.4,3.4)))
                self.landmarks.append((x,z,rng.uniform(3,6)*scale,rng.uniform(4.5,8)*scale,
                                       rng.uniform(.63,1.78)*scale,kind))
                for sign in (side,-side):
                    depth=rng.uniform(4.5,10) if sign==side else rng.uniform(11,24)
                    cx,cz=self.location(t+rng.uniform(-3,3),sign*depth)
                    radius=rng.uniform(5.3,10.2)
                    self.canopies.append((cx,cz,radius,kind))

    def location(self,station,side=0):
        p=np.array([np.interp(station,self.station,self.points[:,j]) for j in range(2)])
        i=np.searchsorted(self.station,station).clip(1,len(self.points)-1)
        return p+side*self.cross[i]

    def coordinates(self,points):
        points=np.atleast_2d(points)
        _,idx=self.tree.query(points)
        idx=np.clip(idx,1,len(self.points)-2)
        # Project onto both actual adjacent segments to avoid 3 m station banding along the trail.
        vectors=self.points[idx+1]-self.points[idx]
        t=(np.sum((points-self.points[idx])*vectors,axis=1)/np.sum(vectors*vectors,axis=1))
        idx=np.where(t<0,idx-1,idx)
        vectors=self.points[idx+1]-self.points[idx]
        length=np.linalg.norm(vectors,axis=1)
        t=np.clip(np.sum((points-self.points[idx])*vectors,axis=1)/(length*length),0,1)
        delta=points-(self.points[idx]+vectors*t[:,None])
        lateral=delta[:,0]*vectors[:,1]/length-delta[:,1]*vectors[:,0]/length
        return self.station[idx]+length*t,lateral

    @staticmethod
    def trail_center(s):
        return .58*np.sin(s*.143)+.31*np.sin(s*.257+.45)+.18*np.sin(s*.47)

    def width(self,s):
        snow=1-ease((s-self.config["transition"][0])/(self.config["transition"][1]-self.config["transition"][0]))
        a,b=self.config["path"]["snow"]; c,d=self.config["path"]["forest"]
        rhythm=.5+.26*np.sin(s*.093)+.19*np.sin(s*.205+.9)
        return snow*(a+(b-a)*rhythm)+(1-snow)*(c+(d-c)*rhythm)

    def sample(self,points):
        points=np.atleast_2d(points)
        x,z=points.T
        s,side=self.coordinates(points)
        lat=np.abs(side)
        path=self.width(s)
        end= ease((s-self.first)/7)*ease((self.last-s)/7)
        blend=end*ease((self.near-lat)/9)
        rim=ease((lat-path+.15)/2.4)
        snow=1-ease((s-self.config["transition"][0])/(self.config["transition"][1]-self.config["transition"][0]))
        n=undulation(x,z)
        bank=np.zeros(len(points))
        for xx,zz,wx,wz,h,kind in self.landmarks:
            weight=np.exp(-np.minimum(55,((x-xx)/wx)**2+((z-zz)/wz)**2))
            bank+=h*weight*(.46 if kind in ("clearing","stony-clearing") else 1.0)
        canopy=np.zeros(len(points))
        for xx,zz,r,kind in self.canopies:
            strength=.38 if kind in ("clearing","stony-clearing") else .97
            weight=np.exp(-np.minimum(48,((x-xx)**2+(z-zz)**2)/(r*r)))
            canopy=np.maximum(canopy,weight*strength)
        relief=(.13+rim*(.19+.23*n+bank))*blend
        height=self.terrain.samples(points)+relief-.22*(1-blend)
        path_cover=ease((np.abs(side-self.trail_center(s))-path+.24+.46*undulation(x*1.68,z*1.68))/.79)
        snow_mask=ease((snow-.05-.19*np.sin(x*.15+z*.19)-.13*n-.08*canopy)/.71)
        moss=(.36+.34*n+.37*canopy).clip(0,1)
        green=np.array([50,88,52])+(np.array([123,158,78])-np.array([50,88,52]))*moss[:,None]
        frost=np.array([172,195,212])+(np.array([235,242,247])-np.array([172,195,212]))*(.65+.27*n)[:,None]
        color=green+(frost-green)*snow_mask[:,None]
        soil=np.array([161,129,91])+snow_mask[:,None]*np.array([21,51,76])+9*n[:,None]
        color=soil+(color-soil)*path_cover[:,None]
        return height,color,blend,rim,canopy,snow_mask,path_cover

    def height(self,x,z):
        return float(self.sample([[x,z]])[0][0])

    def grass_floor(self, positions):
        # The cache is sampled on the same world-space grid used by floor().
        gx=positions[:,0]/self.config["meshStep"]; gz=positions[:,1]/self.config["meshStep"]
        ix=np.floor(gx).astype(int)-self.floor_lo[0]; iz=np.floor(gz).astype(int)-self.floor_lo[1]
        fx=gx-np.floor(gx); fz=gz-np.floor(gz)
        y=self.floor_heights
        v00=y[iz,ix];v10=y[iz,ix+1];v01=y[iz+1,ix];v11=y[iz+1,ix+1]
        return np.where(fz>fx,v00+(v01-v00)*fz+(v11-v01)*fx,v00+(v10-v00)*fx+(v11-v10)*fz)

    def prepare_grass_floor(self,lo,hi):
        self.floor_lo=lo-3
        gx=np.arange(self.floor_lo[0],hi[0]+4);gz=np.arange(self.floor_lo[1],hi[1]+4)
        self.floor_heights=np.empty((len(gz),len(gx)))
        for j in range(0,len(gz),8):
            x,z=np.meshgrid(gx,gz[j:j+8])
            pts=np.stack((x.ravel(),z.ravel()),axis=-1)*self.config["meshStep"]
            self.floor_heights[j:j+8]=self.sample(pts)[0].reshape(x.shape)


class Composition:
    def __init__(self,site):
        self.site=site
        self.mesh=Geometry({"chunkMetres":site.config["chunk"]})
        self.items=[]
        self.trunks=[]
        self.cards=[]
        self.rocks=[]

    def add(self,index,x,y,z,height,yaw,squash=1):
        if index in (7,8,20,21,22):
            station=float(self.site.coordinates([[x,z]])[0][0])
            climate=self.site.config["grassLayers"]
            frost=float(self.site.sample([[x,z]])[5][0])
            if station>=climate["snowTreeLastStation"] or frost<climate["minimumSnowForSnowTrees"]:
                index=5+(index%2)
        self.items.append([int(index),*[round(float(n),4) for n in (x,y,z,height,yaw,squash)]])

    def floor(self):
        site=self.site;step=site.config["meshStep"]
        selected=site.points[(site.station>=site.first)&(site.station<=site.last)]
        lo=np.floor((selected.min(axis=0)-site.near-3)/step).astype(int)
        hi=np.ceil((selected.max(axis=0)+site.near+3)/step).astype(int)
        site.prepare_grass_floor(lo,hi)
        # Skip inactive tiles, preserving a single continuous sampling lattice through cell seams.
        for ix in range(lo[0],hi[0],16):
            for iz in range(lo[1],hi[1],16):
                grid=np.array([(x*step,z*step) for z in range(iz,iz+17) for x in range(ix,ix+17)])
                s,l=site.coordinates(grid)
                if not np.any((s>site.first-1)&(s<site.last+1)&(np.abs(l)<site.near+1)):
                    continue
                y,color,blend,_,cc,ff,_=site.sample(grid)
                turf,_,_=grass_parameters(site,grid,s,l,cc,ff)
                mid=grid[144]
                m=self.mesh.part(0,*mid)
                faces=np.arange(289).reshape((17,17))
                ids=[self.mesh.vertex(m,(x,yy,z),c,round(255*t)) for (x,z),yy,c,t in zip(grid,y,color,turf)]
                for j in range(16):
                    for k in range(16):
                        v=faces[j,k]
                        if max(blend[v],blend[v+17],blend[v+18],blend[v+1])<.001:continue
                        self.mesh.quad(m,ids[v],ids[v+17],ids[v+18],ids[v+1])

    def tree_stands(self):
        site=self.site;seed=site.config["seed"]
        rng=Random(seed)
        accepted=[]
        for cx,cz,r,kind in site.canopies:
            local=Random(rng.getrandbits(60))
            count=local.randrange(2,5) if kind not in ("clearing","stony-clearing") else 1
            for i in range(count):
                a=local.uniform(0,TAU);radius=r*local.uniform(.12,.68)
                x,z=cx+math.cos(a)*radius,cz+math.sin(a)*radius
                s,side=site.coordinates([(x,z)]); s,side=float(s[0]),float(side[0])
                if abs(side)<3.55 or not site.first-2<s<site.last+2:continue
                small=i>0 and local.random()<.54
                h=local.uniform(3.7,7.9) if small else local.uniform(9.0,17.8)
                if any((x-xx)**2+(z-zz)**2<(2 if small else 4.8)**2 for xx,zz,_ in accepted):continue
                accepted.append((x,z,h))
                y,_,_,_,_,snow,_=site.sample([[x,z]])
                snowy=snow[0]
                if local.random()<.12+.82*snowy:
                    idx=local.choice([20,21,22]) if local.random()<snowy else local.choice([5,6])
                else:idx=4 if small else local.choice([0,1,1,2,3])
                self.add(idx,x,float(y[0])-.14,z,h,local.uniform(0,360),local.uniform(.83,1.22))
                if not small:
                    self.trunks.append((x,z,h))
        # A second band of irregular crowns establishes depth when walking across or looking back.
        s=site.first-25
        while s<site.last+25:
            for side in (-1,1):
                r=rng.uniform(23,66)
                x,z=site.location(s+rng.uniform(-9,9),side*r)
                snow=1-float(ease((s-site.config['transition'][0])/170))
                for _ in range(rng.randrange(2,5)):
                    xx,zz=x+rng.uniform(-7,7),z+rng.uniform(-6,6)
                    yy=site.terrain.point(xx,zz)
                    if r<site.near:yy=max(yy,site.height(xx,zz))
                    idx=rng.choice([20,21,22,5]) if rng.random()<snow else rng.choice([0,1,3,4])
                    self.add(idx,xx,yy-.14,zz,rng.uniform(6.3,15.4),rng.uniform(0,360),rng.uniform(.83,1.20))
            s+=rng.uniform(10,20)

    def shoulders(self):
        site=self.site;g=self.mesh
        for k,(x,z,wx,wz,h,kind) in enumerate(site.landmarks):
            rng=Random(site.config["seed"]+k*109)
            s,_=site.coordinates([[x,z]])
            if kind in ("old-growth","mixed-grove","fern-hollow") and k%3: continue
            for i in range(rng.randrange(4,9)):
                xx=x+rng.uniform(-wx*.67,wx*.65); zz=z+rng.uniform(-wz*.61,wz*.64)
                _,side=site.coordinates([[xx,zz]])
                if abs(side[0])<2.40:continue
                yy,col,_,_,_,snow,_=site.sample([[xx,zz]])
                size=rng.uniform(.43,1.55)*(1.38 if i==0 else .79)
                if kind=="rock-shelf" and i==0: size*=1.40
                if abs(side[0]) < 2.65+size*1.7: continue
                if snow[0]>.35:
                    rock=g.part(1,xx,zz)
                    first=len(rock[0])
                    g.volume(rock,xx,yy[0]-.20,zz,size*1.47,size*.85,size,(116,139,151),rng,float(snow[0])*.96,10,True)
                    footprint=np.array([[v[0],v[2]] for v in rock[0][first:first+20]])
                    foot,_,_,_,_,_,_=site.sample(footprint)
                    for j,ground in enumerate(foot):
                        v=rock[0][first+j]; inset=.12 if j<10 else -.045
                        rock[0][first+j]=(v[0],min(v[1],ground-inset),*v[2:])
                else:
                    self.add(16+(k%2),xx,yy[0]-.28-size*.35,zz,size*.96,rng.uniform(0,360),rng.uniform(.9,1.45))
                self.rocks.append((xx,zz,size))
            if kind in ("old-growth","fern-hollow","moss-bank","mixed-grove") and k%2==0:
                xx,zz=site.location(float(s[0]),rng.choice([-1,1])*rng.uniform(4.7,9.8))
                self.add(13,xx,site.height(xx,zz)-.11,zz,rng.uniform(.59,1.08),rng.uniform(0,360))
                self.add(14,xx+1.2,site.height(xx+1.2,zz+.7)-.11,zz+.7,rng.uniform(.51,.97),rng.uniform(0,360))
        for k,(x,z,h) in enumerate(self.trunks):
            rng=Random(831+k);base=site.height(x,z)
            if abs(site.coordinates([[x,z]])[1][0])>16: continue
            for j in range(4):
                angle=rng.uniform(0,TAU);length=rng.uniform(.8,2.3)*h/13
                dx,dz=math.cos(angle),math.sin(angle)
                a=(x+dx*.18,base+.52,z+dz*.18)
                xx=x+dx*length;zz=z+dz*length
                if abs(site.coordinates([[xx,zz]])[1][0])<2.2:continue
                b=(xx,site.height(xx,zz)-.045,zz)
                g.limb(g.part(3,x,z),a,b,.18*h/12,.022,(106,91,64),6)

    def planting(self):
        site=self.site;rng=Random(site.config['seed']+10);g=self.mesh
        centers=[]
        for s in np.arange(site.first,site.last+.01,1.55):
            for side in (-1,1):
                offset=rng.uniform(1.05,5.2) if rng.random()<.68 else rng.uniform(5.2,29)
                x,z=site.location(s+rng.uniform(-.7,.7),offset*side)
                centers.append((x,z))
        for x,z,h in self.trunks:
            for _ in range(3):
                a=rng.uniform(0,TAU);distance=rng.uniform(.5,3.5)
                centers.append((x+math.cos(a)*distance,z+math.sin(a)*distance))
        for x,z,_ in self.rocks[::2]:centers.append((x+.6,z-.35))
        sy,_,_,_,cover,snow,_=site.sample(centers)
        for (x,z),y,canopy,frost in zip(centers,sy,cover,snow):
            if abs(site.coordinates([[x,z]])[1][0])<.99:continue
            if rng.random()<.27+.41*canopy:
                ident=9 if rng.random()<.59 else 10
                if frost>.72 and rng.random()<.76:ident=20+(int(abs(x+z))%3)
                self.add(ident,x,y-.035,z,rng.uniform(.36,.96)*(1.23 if canopy>.7 else .8),rng.uniform(0,360),rng.uniform(.88,1.27))
            xs=[];rand=[]
            for j in range(rng.randrange(10,24)):
                xx,zz=x+rng.gauss(0,1.03),z+rng.gauss(0,.83)
                xs.append((xx,zz));rand.append(rng.random())
            ys,colors,b,_,_,sn,_=site.sample(xs)
            ss,side=site.coordinates(xs)
            for (xx,zz),yy,co,amt,f,q,off,st in zip(xs,ys,colors,b,sn,rand,side,ss):
                if abs(off)<max(.91,site.width(st)*.96) or amt<.1:continue
                if q<.081 and f<.69 and canopy>.23:
                    self.add(15,xx,yy-.024,zz,rng.uniform(.33,.77),rng.uniform(0,360))
                elif q>.968 and f<.65:
                    self.add(12,xx,yy-.009,zz,rng.uniform(.16,.33),rng.uniform(0,360))
                else:
                    m=g.part(4,xx,zz); a=rng.uniform(0,TAU)
                    c=mix((75,133,72),(193,214,223),f*.93)
                    if f<.30:c=mix(c,(137,167,82),rng.random()*.65)
                    for blade in range(rng.randrange(7,12)):
                        g.blade(m,xx,yy-.017,zz,a+blade*2.39,rng.uniform(.085,.23),rng.uniform(.009,.020),
                                rng.uniform(.095,.27),shade(c,rng.uniform(.80,1.14)))
        # Low warm herbs and scattered pebbles nibble into visual margins while preserving capsule clearance.
        for s in np.arange(site.first+3,site.last-3,1.16):
            width=float(site.width(s))
            x,z=site.location(s,rng.choice([-1,1])*rng.uniform(width*.82,width*1.72))
            yy,_,_,_,_,sf,_=site.sample([[x,z]])
            size=rng.uniform(.035,.19)
            g.volume(g.part(1,x,z),x,yy[0]-.015,z,size*1.32,size*.26,size,(142,143,125),rng,float(sf[0])*.47,6,True)

    def vistas(self):
        # March rays from several off-axis gameplay viewpoints. A ridge beyond an occluder contributes
        # only if it rises above that occluder, avoiding a rectangular background cut-off.
        site=self.site;c=site.config;rng=Random(c['seed']+52);sites={}
        for s in np.arange(site.first+7,site.last,32):
            for offset in (-4,4):
                eye=site.location(s,offset);eyeY=site.terrain.point(*eye)+3
                for a in np.arange(0,TAU,.081):
                    dist=np.arange(32,c['viewshedRadius'],8)
                    path=eye+np.outer(dist,[math.cos(a),math.sin(a)])
                    y=site.terrain.samples(path)
                    elevation=(y-eyeY)/dist
                    highest=-10
                    for row,h,angle,t in zip(path,y,elevation,dist):
                        if angle>highest-.027 and t>63:
                            key=tuple(np.floor(row/16).astype(int));sites[key]=(h,t)
                        highest=max(highest,angle)
        # Paint land that participates in the sampled views, including openings between crowns.
        # Keep this envelope aligned to the source lattice, so narrow ridges retain their real profile.
        from scipy.ndimage import binary_dilation, distance_transform_edt
        visible=np.array(list(sites))
        low=visible.min(axis=0)-6
        hi=visible.max(axis=0)+6
        footprint=np.zeros(tuple(hi-low+1),dtype=bool)
        vv=visible-low
        footprint[vv[:,0],vv[:,1]]=True
        footprint=binary_dilation(footprint,iterations=3)
        distance=distance_transform_edt(footprint)
        step=16000/4032
        for tx in range(int(low[0]*16//(step*16)),int((hi[0]+1)*16//(step*16))+1):
            for tz in range(int(low[1]*16//(step*16)),int((hi[1]+1)*16//(step*16))+1):
                gx=np.arange(tx*16,tx*16+17)*step
                gz=np.arange(tz*16,tz*16+17)*step
                xx,zz=np.meshgrid(gx,gz)
                grid=np.column_stack((xx.ravel(),zz.ravel()))
                ij=np.floor(grid/16).astype(int)-low
                local=distance[ij[:,0].clip(0,footprint.shape[0]-1),ij[:,1].clip(0,footprint.shape[1]-1)]
                if max(local)<1:continue
                s,side=site.coordinates(grid)
                y=site.terrain.samples(grid)
                grade=np.gradient(y.reshape(17,17),step)
                steep=np.hypot(*grade).ravel()
                frost=ease((1285-s)/230+.20*np.sin(grid[:,0]*.021)+.16*np.cos(grid[:,1]*.018))
                moss=ease(.48+.31*np.sin(grid[:,0]*.044)*np.cos(grid[:,1]*.035)+.20*undulation(grid[:,0]*.1,grid[:,1]*.1))
                color=np.array([64,96,58]) + moss[:,None]*np.array([61,59,21])
                snow=np.array([162,190,207])+moss[:,None]*np.array([58,48,37])
                color=color+(snow-color)*frost[:,None]
                color=color+(np.array([113,133,134])-color)*ease((steep-.42)/.68)[:,None]*.69
                alpha=ease(local/3.7)
                # The composition floor begins on the existing terrain, avoiding double surfaces along the road.
                alpha*=1-ease((s-site.first)/7)*ease((site.last-s)/7)*ease((site.near-np.abs(side)-3)/6)
                mid=grid[144];m=self.mesh.part(5,*mid)
                ids=[self.mesh.vertex(m,(x,yy+.15,z),c,round(255*al)) for (x,z),yy,c,al in zip(grid,y,color,alpha)]
                for j in range(16):
                    for k in range(16):
                        i=j*17+k
                        if max(alpha[i],alpha[i+1],alpha[i+17],alpha[i+18])<.04:continue
                        self.mesh.quad(m,ids[i],ids[i+17],ids[i+18],ids[i+1])

        anchors=np.array(list(sites))*16+8
        grounds=site.terrain.samples(anchors)
        stations,side=site.coordinates(anchors)
        for (x,z),y,s,lateral in zip(anchors,grounds,stations,side):
            dd=np.linalg.norm(site.points[np.argmin(abs(site.station-s))]-[x,z])
            if dd<47 or rng.random()<.14:continue
            # Feather formations across ridges in habitat patches; far crowns share low-cost geometry.
            strength=(math.sin(x*.014+z*.013)*math.cos(z*.032-x*.007)+1)*.5
            if strength<.21:continue
            frost=float(1-ease((s-site.config['transition'][0])/195))
            for j in range(2+int(4*strength)):
                xx,zz=x+rng.uniform(-9,9),z+rng.uniform(-9,9)
                h=rng.uniform(5.2,12.9); yy=site.terrain.point(xx,zz)
                conifer=(s<site.config["grassLayers"]["snowTreeLastStation"] and frost>=site.config["grassLayers"]["minimumSnowForSnowTrees"] and rng.random()<frost*.78+.19)
                template=rng.randrange(2,5) if conifer else rng.randrange(0,2)
                self.cards.append([template,round(xx,3),round(yy-.22,3),round(zz,3),
                                   round(h,3),round(rng.uniform(.80,1.22),3),round(rng.uniform(0,math.pi),4)])

    def ground_beds(self):
        # Foliage clusters share jittered spreading runners and tufts rather than one plant per grid point.
        site=self.site;rng=Random(site.config["seed"]+240)
        centers=[]
        for s in np.arange(site.first+2,site.last-1,1.9):
            for sign in (-1,1):
                distance=rng.uniform(1.45,4.9) if rng.random()<.71 else rng.uniform(5,18)
                centers.append(site.location(s+rng.uniform(-1,1),sign*distance))
        for x,z in centers:
            positions=np.array([(x+rng.gauss(0,.67),z+rng.gauss(0,.94)) for _ in range(rng.randrange(7,21))])
            height,_,mask,_,cover,snow,_=site.sample(positions)
            station,side=site.coordinates(positions)
            for (px,pz),yy,cc,sc,ss,off,active in zip(positions,height,cover,snow,station,side,mask):
                if abs(off-site.trail_center(ss))<site.width(ss)*.85 or active<.1:continue
                m=self.mesh.part(4,px,pz)
                a=rng.uniform(0,TAU)
                col=mix((105,151,64),(213,226,224),sc*.94)
                if sc<.5 and cc>.46:
                    # Violet wood sorrel, paired leaves along a creeping stem.
                    for j in range(4):
                        self.mesh.blade(m,px,yy+.018,pz,a+j*1.61,rng.uniform(.09,.21),rng.uniform(.033,.068),
                                        rng.uniform(.045,.13),shade(col,rng.uniform(.81,1.12)))
                    if rng.random()<.16:
                        for j in range(5):
                            self.mesh.blade(m,px,yy+.13,pz,a+j*TAU/5,.057,.021,.028,(226,209,231))
                else:
                    for j in range(8):
                        self.mesh.blade(m,px,yy,pz,a+j*2.4,rng.uniform(.06,.22),.014,
                                        rng.uniform(.13,.40),shade(col,rng.uniform(.71,1.12)))

    def bake(self,output):
        self.floor();self.tree_stands();self.shoulders();self.planting();self.ground_beds();add_grass(self);self.vistas()
        if self.cards:
            climate=self.site.config["grassLayers"]
            end=climate["snowTreeLastStation"]
            positions=np.array([(row[1],row[3]) for row in self.cards])
            stations,_=self.site.coordinates(positions)
            for row,station in zip(self.cards,stations):
                if row[0]>=2 and station>=end:
                    row[0]=int(abs(row[1]+row[3]))%2
        self.mesh.save(output/'land.bin')
        (output/'layout.json').write_text(json.dumps({'items':[{'id':a,'x':b,'y':c,'z':d,'height':h,'yaw':r,'breadth':s}
            for a,b,c,d,h,r,s in self.items], 'cards':[dict(id=i,x=x,y=y,z=z,height=h,breadth=w,yaw=r) for i,x,y,z,h,w,r in self.cards]},separators=(',',':')),encoding='utf-8')
        print(len(self.items),'authored-asset instances,',sum(len(t)//3 for _,t in self.mesh.parts.values()),'combined triangles')


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('output',type=Path)
    parser.add_argument('--profile',type=Path,default=AUTHORING/'Timberline composition.json')
    parser.add_argument('--route',type=Path,default=AUTHORING/'Route spine.json')
    args=parser.parse_args()
    args.output.mkdir(parents=True,exist_ok=True)
    profile=json.loads(args.profile.read_text(encoding='utf-8'))
    route=json.loads(args.route.read_text(encoding='utf-8'))['points']
    Composition(CorridorSite(profile,route)).bake(args.output)


if __name__=='__main__':
    main()
