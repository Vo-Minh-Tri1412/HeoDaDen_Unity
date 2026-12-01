"""Construct reusable spruce prototypes from the approved Rime Pass mesh banks and paint distant silhouettes."""
import json
import math
import re
import struct
from pathlib import Path
import cv2 as cv
import numpy as np
from PIL import Image

PROJECT=Path(__file__).resolve().parents[2]
SAMPLES=PROJECT/'Assets/MochiGrove/TitanMission/Content'
OUT=PROJECT/'Assets/MochiGrove/World/BlueCorridor/Timberline/Palette'


def mesh_bank(path):
    for item in re.split(rb'(?m)^--- !u!43 &',path.read_bytes())[1:]:
        name=re.search(rb'm_Name: ([^\r\n]+)',item)[1].decode()
        count=int(re.search(rb'm_VertexCount: (\d+)',item)[1])
        octets=bytes.fromhex(re.search(rb'_typelessdata: ([a-fA-F0-9]+)',item)[1].decode())
        stride=len(octets)//count
        data=np.frombuffer(octets,np.uint8).reshape(-1,stride)
        pos=data[:,:12].copy().view('<f4').reshape(-1,3)
        nrm=data[:,12:24].copy().view('<f4').reshape(-1,3)
        tint=data[:,24:28].copy()
        indices=bytes.fromhex(re.search(rb'm_IndexBuffer: ([a-fA-F0-9]+)',item)[1].decode())
        ix=np.frombuffer(indices,dtype='<u4' if b'm_IndexFormat: 1' in item else '<u2').reshape(-1,3)
        yield name,pos,nrm,tint,ix


def trunk_roots(path,label):
    text=path.read_text()
    pos=[]
    for part in text.split('--- !u!1 &')[1:]:
        if 'm_Name: '+label+'\n' not in part:continue
        fields=re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',part)
        if fields:pos.append([float(s) for s in fields.groups()])
    return np.array(pos)


def tree_pieces(bank,roots,anchor,conifer):
    chosen=np.argmin(np.linalg.norm(roots[:,[0,2]]-anchor,axis=1))
    center=roots[chosen]
    pieces=[]
    names=['Birch and spruce wood','Spruce boughs','Branch snow'] if conifer else ['Alder wood','High canopy']
    for name,v,n,c,ix in bank:
        if not any(name.startswith(k+' ') for k in names):continue
        mids=v[ix].mean(axis=1)
        delta=mids[:,[0,2]]-center[[0,2]]
        candidate=np.where((np.sum(delta*delta,axis=1)<(3.8 if conifer else 5.7)**2)&
                        (mids[:,1]>center[1]-.14)&(mids[:,1]<center[1]+17))[0]
        if not len(candidate):continue
        part=mids[candidate]
        offsets=part[:,None,[0,2]]-roots[None,:,[0,2]]
        candidate=candidate[np.argmin(np.sum(offsets*offsets,axis=2),axis=1)==chosen]
        if not len(candidate):continue
        ids,flat=np.unique(ix[candidate],return_inverse=True)
        verts=v[ids]-center
        pieces.append((name,verts,n[ids],c[ids],flat.reshape(-1,3)))
    return pieces


def glb(pieces,destination):
    blob=bytearray();views=[];acc=[];primitives=[]
    def data(array,mode,typ,component):
        array=np.ascontiguousarray(array)
        while len(blob)%4:blob.append(0)
        offset=len(blob);blob.extend(array.tobytes())
        vi=len(views);views.append(dict(buffer=0,byteOffset=offset,byteLength=array.nbytes,target=mode))
        obj=dict(bufferView=vi,componentType=component,count=len(array),type=typ)
        if typ=='VEC3':obj.update(min=array.min(0).tolist(),max=array.max(0).tolist())
        if component==5121:obj['normalized']=True
        acc.append(obj);return len(acc)-1
    for name,xyz,n,rgba,faces in pieces:
        color=rgba.copy()
        color[:,:3]=np.clip((rgba[:,:3]/255)**2.2*255,0,255).astype('u1')
        pos=data(xyz.astype('<f4'),34962,'VEC3',5126)
        norm=data(n.astype('<f4'),34962,'VEC3',5126)
        tint=data(color,34962,'VEC4',5121)
        # Unity stores clockwise facing triangles, glTF is counterclockwise.
        idx=data(faces[:,[0,2,1]].copy().astype('<u4').ravel(),34963,'SCALAR',5125)
        primitives.append(dict(attributes={'POSITION':pos,'NORMAL':norm,'COLOR_0':tint},indices=idx,material=0))
    info={'asset':{'version':'2.0','generator':'HeoDaDen sample flora'},'scene':0,'scenes':[{'nodes':[0]}],
          'nodes':[{'mesh':0,'name':destination.stem}],'meshes':[{'primitives':primitives}],
          'materials':[{'name':'Winter brushwork','doubleSided':True,'pbrMetallicRoughness':{'metallicFactor':0,'roughnessFactor':1}}],
          'bufferViews':views,'accessors':acc,'buffers':[{'byteLength':len(blob)}]}
    js=json.dumps(info,separators=(',',':')).encode()
    js+=b' '*(-len(js)%4);blob.extend(b'\0'*(-len(blob)%4))
    destination.write_bytes(struct.pack('<4sII',b'glTF',2,28+len(blob)+len(js))+struct.pack('<I4s',len(js),b'JSON')+
        js+struct.pack('<I4s',len(blob),b'BIN\0')+blob)


def silhouette(pieces,destination):
    scale=512
    canvas=np.zeros((scale,scale,4),dtype='u1')
    geo=np.concatenate([p[1] for p in pieces])
    bottom=geo[:,1].min();height=np.ptp(geo[:,1]);extent=max(height*.37,np.max(abs(geo[:,0])))
    shapes=[];sun=np.array([-.37,.79,.48])
    for _,xyz,n,color,faces in pieces:
        xy=np.stack([(xyz[:,0]/(extent*2.16)+.5)*(scale-1),(1-(xyz[:,1]-bottom)/height)*.94*(scale-1)+.03*scale],axis=1)
        for face in faces:
            light=(.77+.29*max(0,float(np.dot(n[face].mean(0),sun))))
            c=np.clip(color[face,:3].mean(0)*light,0,255)
            shapes.append((xyz[face,2].mean(),xy[face].round().astype('i4'),tuple(map(int,c))+(255,)))
    for _,pts,c in sorted(shapes,key=lambda a:a[0]):
        cv.fillConvexPoly(canvas,pts,c,lineType=cv.LINE_AA)
    Image.fromarray(canvas).resize((256,256),Image.Resampling.LANCZOS).save(destination)


def main():
    OUT.mkdir(exist_ok=True,parents=True)
    for conifer,source,pack,label,points in [
        (True,'RimePass','Winter geometry.asset','Spruce trunk',[(-5.7,6.5),(6.7,8.2),(-6.8,24.8)]),
        (False,'AlderRun','Alder Run meshes.asset','Alder trunk support',[(-4.35,4.2),(6.3,5.4)])]:
        base=SAMPLES/source
        bank=list(mesh_bank(base/pack))
        roots=trunk_roots(base/('Rime Pass.prefab' if conifer else 'Alder Run.prefab'),label)
        for i,anchor in enumerate(points):
            pieces=tree_pieces(bank,roots,np.array(anchor),conifer)
            stem=('Rime spruce ' if conifer else 'Alder canopy ')+str(i+1)
            if conifer:glb(pieces,OUT/(stem+'.glb'))
            silhouette(pieces,OUT/(stem+'.png'))
            print(stem,sum(len(x[-1]) for x in pieces),'faces')


if __name__=='__main__':
    main()
