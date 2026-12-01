"""Short turf and larger tussocks on authored corridor surfaces."""
import math

import numpy as np


def smooth(value):
    t=np.clip(value,0,1)
    return t*t*(3-2*t)


def grass_parameters(site, points, stations, lateral, cover, frost):
    config=site.config["grassLayers"]
    green=config["forest"]
    winter=config["snow"]
    # On continuous snow leave exposed, sparsely frosted grass only on wind-scoured microsites.
    winter_weight=smooth((frost-.10)/.75)
    shade=1-cover*(1-green["shadeMultiplier"])
    rhythm=(.50+.23*np.sin(points[:,0]*.70+.39*points[:,1])+
            .15*np.cos(points[:,0]*1.14-points[:,1]*.88)+.12*np.sin(stations*.16))
    turf=(green["surfaceCoverage"]*(1-winter_weight)+winter["surfaceCoverage"]*winter_weight)
    turf*=shade*(.85+.15*rhythm)
    turf*=1-winter_weight*smooth((frost+.16*rhythm-.71)/.30)*.95
    off=np.abs(lateral-site.trail_center(stations))
    turf*=smooth((off-site.width(stations)*.86)/.65)
    h0=green["shortHeightMetres"][0]*(1-winter_weight)+winter["shortHeightMetres"][0]*winter_weight
    h1=green["shortHeightMetres"][1]*(1-winter_weight)+winter["shortHeightMetres"][1]*winter_weight
    return np.clip(turf,0,1),h0,h1


def add_grass(composition):
    site=composition.site
    config=site.config["grassLayers"]
    rng=np.random.default_rng(config["seed"])
    step=config["cardSpacingMetres"]
    samples=site.points[(site.station>=site.first)&(site.station<=site.last)]
    lo=np.floor((samples.min(0)-site.near)/step).astype(int)
    hi=np.ceil((samples.max(0)+site.near)/step).astype(int)
    # Batch surface queries. Every tuft is based on its own patch of ground, not its nearest tree pivot.
    for ix in range(lo[0],hi[0],22):
        for iz in range(lo[1],hi[1],32):
            gx,gz=np.meshgrid(np.arange(ix,ix+22),np.arange(iz,iz+32))
            p=(np.stack((gx.ravel(),gz.ravel()),axis=-1)+rng.uniform(.05,.95,(gx.size,2)))*step
            station,offset=site.coordinates(p)
            keep=(station>site.first+1)&(station<site.last-1)&(np.abs(offset)<site.near-3)
            if not np.any(keep):continue
            p,station,offset=p[keep],station[keep],offset[keep]
            y,color,edge,_,canopy,frost,_=site.sample(p)
            turf,h0,h1=grass_parameters(site,p,station,offset,canopy,frost)
            tuft_noise=smooth((np.sin(p[:,0]*.58+p[:,1]*.32)*np.cos(p[:,1]*.40)-.03)/.78)
            for (x,z),s,side,yy,c,extent,amount,low,high,snow,patch in zip(p,station,offset,y,color,edge,turf,h0,h1,frost,tuft_noise):
                if amount*extent<=.012 or rng.random() > amount:continue
                density=1.0 if abs(side)<15 else .65
                if rng.random()>density:continue
                # Distributed roots across each strip form a carpet. UVs select an atlas quarter per quad.
                yaw=rng.uniform(0,math.tau)
                width=rng.uniform(.32,.60)
                angle=site.forward[min(len(site.station)-1,np.searchsorted(site.station,s))]
                dir_x,dir_z=math.cos(yaw)*width*.5,math.sin(yaw)*width*.5
                h=rng.uniform(low,high)*(.82+.25*patch)
                lean=rng.uniform(-.24,.24)*h
                base=yy-.006
                blade=np.clip(c*np.array([.92,1.04,.84])+np.array([6,9,0]),0,255)
                m=composition.mesh.part(6,x,z)
                # Derive local grade cheaply from the canonical grid; recompute the small bank correction below.
                endpoints=np.array([[x-dir_x,z-dir_z],[x+dir_x,z+dir_z]])
                # Use the fitted shell, including hummocks, so blades on a slope grow from the surface.
                rise=site.grass_floor(endpoints)
                shade=rng.uniform(.80,1.06)
                k=composition.mesh.vertex(m,(x-dir_x,rise[0]-.012,z-dir_z),blade*shade*.84)
                composition.mesh.vertex(m,(x+dir_x,rise[1]-.012,z+dir_z),blade*shade*.84)
                composition.mesh.vertex(m,(x+dir_x+lean,rise[1]+h,z+dir_z),blade*shade*1.13)
                composition.mesh.vertex(m,(x-dir_x+lean,rise[0]+h,z-dir_z),blade*shade*1.13)
                composition.mesh.quad(m,k,k+1,k+2,k+3)
                species=config["snow"] if snow>.60 else config["forest"]
                chance=species["clumpsPerSquareMetre"]*step**2*patch
                if rng.random()<chance and abs(side)>site.width(s)+.28:
                    height=rng.uniform(*species["clumpHeightMetres"])
                    asset=int(rng.choice(species["clumpAssetIndices"]))
                    composition.add(asset,x,yy-.01,z,height,rng.uniform(0,360),rng.uniform(1.30,2.03))
