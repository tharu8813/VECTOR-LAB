// Reads the glTF files as lists of triangles with places, directions, texture places and material.
const fs=require('fs'),path=require('path');
// The unpacked downloads, one folder each, with the decoded pictures in bmp/.
const A=(process.env.VECTOR_FLEET||'').replace(/\\/g,'/');if(!A)throw new Error('Set VECTOR_FLEET to the folder with the unpacked downloads.');
const mul=(a,b)=>{const r=Array(16).fill(0);for(let c=0;c<4;c++)for(let i=0;i<4;i++)for(let k=0;k<4;k++)r[c*4+i]+=a[k*4+i]*b[c*4+k];return r;};
const loc=n=>{if(n.matrix)return n.matrix;const [x,y,z,w]=n.rotation||[0,0,0,1],s=n.scale||[1,1,1],t=n.translation||[0,0,0];return[(1-2*(y*y+z*z))*s[0],2*(x*y+z*w)*s[0],2*(x*z-y*w)*s[0],0,2*(x*y-z*w)*s[1],(1-2*(x*x+z*z))*s[1],2*(y*z+x*w)*s[1],0,2*(x*z+y*w)*s[2],2*(y*z-x*w)*s[2],(1-2*(x*x+y*y))*s[2],0,...t,1];};
function load(pack){
  const d=path.join(A,pack),g=JSON.parse(fs.readFileSync(d+'/scene.gltf','utf8')),bin=fs.readFileSync(d+'/scene.bin');
  const acc=i=>{const a=g.accessors[i],v=g.bufferViews[a.bufferView],n={SCALAR:1,VEC2:2,VEC3:3,VEC4:4}[a.type],sz={5126:4,5125:4,5123:2,5121:1}[a.componentType],st=v.byteStride||n*sz,at=(v.byteOffset||0)+(a.byteOffset||0),o=[];
    for(let k=0;k<a.count;k++)for(let j=0;j<n;j++){const p=at+k*st+j*sz;o.push(a.componentType===5126?bin.readFloatLE(p):a.componentType===5125?bin.readUInt32LE(p):a.componentType===5123?bin.readUInt16LE(p):bin[p]);}return o;};
  const parts=[];(function go(i,m,up){const n=g.nodes[i];m=mul(m,loc(n));if(n.mesh!=null)for(const p of g.meshes[n.mesh].primitives){
    const v=acc(p.attributes.POSITION),q=acc(p.attributes.NORMAL),u=p.attributes.TEXCOORD_0!=null?acc(p.attributes.TEXCOORD_0):null,V=[],N=[];
    // Directions by the cofactors, so uneven scales are right too.
    const c=[[m[5]*m[10]-m[9]*m[6],m[8]*m[6]-m[4]*m[10],m[4]*m[9]-m[8]*m[5]],[m[9]*m[2]-m[1]*m[10],m[0]*m[10]-m[8]*m[2],m[8]*m[1]-m[0]*m[9]],[m[1]*m[6]-m[5]*m[2],m[4]*m[2]-m[0]*m[6],m[0]*m[5]-m[4]*m[1]]];
    for(let k=0;k<v.length;k+=3){V.push([0,1,2].map(r=>m[r]*v[k]+m[4+r]*v[k+1]+m[8+r]*v[k+2]+m[12+r]));const w=[0,1,2].map(r=>c[0][r]*q[k]+c[1][r]*q[k+1]+c[2][r]*q[k+2]),l=Math.hypot(...w)||1;N.push(w.map(x=>x/l));}
    const I=acc(p.indices);
    // Mirrored parts come out with their directions inside out: they follow the way round of the corners.
    let same=0;for(let k=0;k<I.length;k+=3){const [a,b,c]=[V[I[k]],V[I[k+1]],V[I[k+2]]],e=[0,1,2].map(j=>b[j]-a[j]),g=[0,1,2].map(j=>c[j]-a[j]),x=[e[1]*g[2]-e[2]*g[1],e[2]*g[0]-e[0]*g[2],e[0]*g[1]-e[1]*g[0]],q=N[I[k]];same+=x[0]*q[0]+x[1]*q[1]+x[2]*q[2]>0?1:-1;}if(same<0){for(const q of N)for(let j=0;j<3;j++)q[j]=-q[j];}const mat=g.materials[p.material],pb=mat.pbrMetallicRoughness||{},tx=pb.baseColorTexture??mat.extensions?.KHR_materials_pbrSpecularGlossiness?.diffuseTexture;
    parts.push({node:up,name:n.name,mat:mat.name,color:pb.baseColorFactor||mat.extensions?.KHR_materials_pbrSpecularGlossiness?.diffuseFactor||[1,1,1,1],metal:pb.metallicFactor??1,rough:pb.roughnessFactor??1,pic:tx?path.join(A,'bmp',pack,path.parse(g.images[g.textures[tx.index].source].uri).name+'.bgra'):null,V,N,U:u&&V.map((_,k)=>[u[2*k],u[2*k+1]]),I});}
    (n.children||[]).forEach(x=>go(x,m,n.name));})(g.scenes[0].nodes[0],[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1],'');
  return parts;
}
const pics={};const pic=f=>f?pics[f]??=fs.readFileSync(f):null;
const tex=(f,u,v)=>{const p=pic(f);if(!p)return[255,255,255];const x=Math.min(1023,Math.floor((u-Math.floor(u))*1024)),y=Math.min(1023,Math.floor((v-Math.floor(v))*1024)),i=(y*1024+x)*4;return[p[i+2],p[i+1],p[i],p[i+3]];};
// A plain picture: from a direction, fitted into a tile.
function draw(img,W,ox,oy,tw,th,parts,yaw,pitch){
  const cy=Math.cos(yaw),sy=Math.sin(yaw),cp=Math.cos(pitch),sp=Math.sin(pitch);const R=v=>{const x=v[0]*cy+v[2]*sy,z=-v[0]*sy+v[2]*cy;return[x,v[1]*cp-z*sp,v[1]*sp+z*cp];};
  let lo=[1e9,1e9],hi=[-1e9,-1e9];for(const p of parts)for(const v of p.V){const r=R(v);for(let k=0;k<2;k++){lo[k]=Math.min(lo[k],r[k]);hi[k]=Math.max(hi[k],r[k]);}}
  const s=Math.min(tw/(hi[0]-lo[0]),th/(hi[1]-lo[1]))*.94,depth=new Float32Array(tw*th).fill(-1e9);
  for(const p of parts){const q=p.V.map(v=>{const r=R(v);return[tw/2+(r[0]-(lo[0]+hi[0])/2)*s,th/2-(r[1]-(lo[1]+hi[1])/2)*s,r[2]];}),n=p.N.map(R);
    for(let t=0;t<p.I.length;t+=3){const [a,b,c]=[p.I[t],p.I[t+1],p.I[t+2]],A=q[a],B=q[b],C=q[c],ar=(B[0]-A[0])*(C[1]-A[1])-(C[0]-A[0])*(B[1]-A[1]);if(Math.abs(ar)<1e-9)continue;if(p.cull!==false&&ar>0)continue;
      for(let y=Math.max(0,Math.floor(Math.min(A[1],B[1],C[1])));y<=Math.min(th-1,Math.max(A[1],B[1],C[1]));y++)for(let x=Math.max(0,Math.floor(Math.min(A[0],B[0],C[0])));x<=Math.min(tw-1,Math.max(A[0],B[0],C[0]));x++){
        const g=((B[0]-A[0])*(y+.5-A[1])-(x+.5-A[0])*(B[1]-A[1]))/ar,f=((x+.5-A[0])*(C[1]-A[1])-(C[0]-A[0])*(y+.5-A[1]))/ar,e=1-f-g;if(e<0||f<0||g<0)continue;const z=e*A[2]+f*B[2]+g*C[2],i=y*tw+x;if(z<=depth[i])continue;
        let col=p.paint||p.color.slice(0,3).map(k=>k);let tx=[255,255,255];if(p.pic&&p.U)tx=tex(p.pic,e*p.U[a][0]+f*p.U[b][0]+g*p.U[c][0],e*p.U[a][1]+f*p.U[b][1]+g*p.U[c][1]);if(p.clip&&tx[3]<128)continue;depth[i]=z;
        const nn=[0,1,2].map(k=>e*n[a][k]+f*n[b][k]+g*n[c][k]),l=Math.max(0,(nn[0]*-.4+nn[1]*.7+nn[2]*.6))*.75+.35;const o=((oy+y)*W+ox+x)*4;
        for(let k=0;k<3;k++)img[o+2-k]=Math.min(255,tx[k]*Math.pow(Math.max(0,col[k]),1/2.2)*l);img[o+3]=255;}}}
}
module.exports={load,draw,tex,pic,A};
