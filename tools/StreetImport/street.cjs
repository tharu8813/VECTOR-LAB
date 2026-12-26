// Makes Street.bytes, the street furniture of the town, out of Poly Haven models.
//   node street.cjs <folder with the downloads> <output folder>
// The pictures come from maps.ps1, one tile of a 3 by 2 sheet for each thing.
const fs=require('fs'),path=require('path');const A=process.argv[2],out=process.argv[3];
const loc=n=>{const [x,y,z,w]=n.rotation||[0,0,0,1],s=n.scale||[1,1,1],t=n.translation||[0,0,0];return{turn:v=>[(1-2*(y*y+z*z))*v[0]+2*(x*y-z*w)*v[1]+2*(x*z+y*w)*v[2],2*(x*y+z*w)*v[0]+(1-2*(x*x+z*z))*v[1]+2*(y*z-x*w)*v[2],2*(x*z-y*w)*v[0]+2*(y*z+x*w)*v[1]+(1-2*(x*x+y*y))*v[2]],s,t};};
// All pieces of one thing as one list of corners, each a place, a direction and a place in the picture.
function load(name,keep){
  const d=path.join(A,name),g=JSON.parse(fs.readFileSync(path.join(d,name+'.gltf'),'utf8')),bin=fs.readFileSync(path.join(d,name+'.bin'));
  const acc=i=>{const a=g.accessors[i],v=g.bufferViews[a.bufferView],n={SCALAR:1,VEC2:2,VEC3:3}[a.type],sz={5126:4,5125:4,5123:2}[a.componentType],st=v.byteStride||n*sz,at=(v.byteOffset||0)+(a.byteOffset||0),o=[];
    for(let k=0;k<a.count;k++)for(let j=0;j<n;j++){const p=at+k*st+j*sz;o.push(a.componentType===5126?bin.readFloatLE(p):a.componentType===5125?bin.readUInt32LE(p):bin.readUInt16LE(p));}return o;};
  const m={P:[],N:[],U:[],T:[]};
  for(const n of g.nodes){if(n.mesh==null||!keep(n.name))continue;const L=loc(n);if(L.s.some(x=>x!==1))throw new Error('scaled '+n.name);
    for(const p of g.meshes[n.mesh].primitives){const v=acc(p.attributes.POSITION),q=acc(p.attributes.NORMAL),u=acc(p.attributes.TEXCOORD_0),first=m.P.length;
      for(let k=0;k<v.length/3;k++){m.P.push(L.turn(v.slice(3*k,3*k+3)).map((x,j)=>x+L.t[j]));m.N.push(L.turn(q.slice(3*k,3*k+3)));m.U.push([u[2*k],u[2*k+1]]);}
      const I=acc(p.indices);for(let k=0;k<I.length;k+=3)m.T.push([first+I[k],first+I[k+1],first+I[k+2]]);}}
  return m;
}
const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
// Fewer triangles: a corner moves onto its neighbour where that changes the surface least. Edges of the picture and hard edges stay.
function thin(m,most){
  const place=new Map(),W=[],P=[],C=[],cid=new Map();
  for(let i=0;i<m.P.length;i++){const k=m.P[i].map(x=>Math.round(x*2e4)).join();if(!place.has(k)){place.set(k,P.length);P.push(m.P[i]);}
    const w=place.get(k),c=w+'|'+m.U[i].map(x=>Math.round(x*4e3)).join()+'|'+m.N[i].map(x=>Math.round(x*20)).join();if(!cid.has(c)){cid.set(c,C.length);C.push({p:w,n:m.N[i],u:m.U[i]});}W.push(cid.get(c));}
  let T=m.T.map(t=>t.map(i=>W[i])).filter(t=>{const [a,b,c]=t.map(i=>C[i].p);return a!==b&&b!==c&&c!==a;});
  const Q=P.map(()=>new Float64Array(10)),at=P.map(()=>new Set());const plane=(q,n,d,w)=>{const v=[n[0],n[1],n[2],d];let k=0;for(let i=0;i<4;i++)for(let j=i;j<4;j++)q[k++]+=w*v[i]*v[j];};
  const edges=new Map();T.forEach((t,i)=>{const p=t.map(c=>C[c].p),x=cross(sub(P[p[1]],P[p[0]]),sub(P[p[2]],P[p[0]])),l=Math.hypot(...x)||1e-12,n=x.map(y=>y/l);for(const v of p){plane(Q[v],n,-dot(n,P[p[0]]),l);at[v].add(i);}
    for(let k=0;k<3;k++){const a=p[k],b=p[(k+1)%3],e=a<b?a+','+b:b+','+a;const o=edges.get(e);if(o)o.n2++;else edges.set(e,{a,b,n,n2:1});}});
  for(const e of edges.values())if(e.n2===1){const d=sub(P[e.b],P[e.a]),x=cross(d,e.n),l=Math.hypot(...x)||1e-12,n=x.map(y=>y/l);for(const v of[e.a,e.b])plane(Q[v],n,-dot(n,P[e.a]),dot(d,d)*4);}
  const err=(q,r,v)=>{const x=[...v,1];let s=0,k=0;for(let i=0;i<4;i++)for(let j=i;j<4;j++){s+=(i===j?1:2)*(q[k]+r[k])*x[i]*x[j];k++;}return Math.max(0,s);};
  const stamp=new Int32Array(P.length);const heap=[];const less=(a,b)=>a[0]<b[0];const push=x=>{let i=heap.push(x)-1;while(i){const u=(i-1)>>1;if(!less(heap[i],heap[u]))break;[heap[i],heap[u]]=[heap[u],heap[i]];i=u;}};
  const pop=()=>{const r=heap[0],x=heap.pop();if(heap.length){heap[0]=x;let i=0;for(;;){let c=2*i+1;if(c>=heap.length)break;if(c+1<heap.length&&less(heap[c+1],heap[c]))c++;if(!less(heap[c],heap[i]))break;[heap[i],heap[c]]=[heap[c],heap[i]];i=c;}}return r;};
  const offer=(v,u)=>push([err(Q[v],Q[u],P[u])+1e-13,v,u,stamp[v],stamp[u]]);
  for(const e of edges.values()){offer(e.a,e.b);offer(e.b,e.a);}
  let left=T.length;while(left>most&&heap.length){
    const [,v,u,sv,su]=pop();if(stamp[v]!==sv||stamp[u]!==su||!at[v].size)continue;
    const onto=new Map(),gone=[],stay=[];for(const i of at[v]){const c=T[i],mine=c.find(x=>C[x].p===v),other=c.find(x=>C[x].p===u);if(other!==undefined){gone.push(i);if(!onto.has(mine))onto.set(mine,other);}else stay.push(i);}
    if(!gone.length)continue;let ok=true;
    for(const i of stay){const c=T[i],mine=c.find(x=>C[x].p===v);if(!onto.has(mine)){ok=false;break;}
      const a=c.map(x=>P[C[x].p]),b=c.map(x=>C[x].p===v?P[u]:P[C[x].p]),n=cross(sub(a[1],a[0]),sub(a[2],a[0])),k=cross(sub(b[1],b[0]),sub(b[2],b[0]));if(dot(n,k)<.35*Math.hypot(...n)*Math.hypot(...k)||Math.hypot(...k)<1e-10||c.reduce((s,x)=>s+dot(k,C[C[x].p===v?onto.get(x):x].n),0)<0){ok=false;break;}}
    if(!ok)continue;
    for(const i of gone){for(const x of T[i])at[C[x].p].delete(i);T[i]=null;left--;}
    for(const i of stay){T[i]=T[i].map(x=>C[x].p===v?onto.get(x):x);at[u].add(i);}
    at[v].clear();for(let k=0;k<10;k++)Q[u][k]+=Q[v][k];stamp[v]++;stamp[u]++;
    const near=new Set();for(const i of at[u])for(const x of T[i])if(C[x].p!==u)near.add(C[x].p);for(const w of near){offer(u,w);offer(w,u);}
  }
  const map=new Map(),r={P:[],N:[],U:[],T:[]};for(const t of T)if(t)r.T.push(t.map(c=>{if(!map.has(c)){map.set(c,r.P.length);r.P.push(P[C[c].p]);r.N.push(C[c].n);r.U.push(C[c].u);}return map.get(c);}));return r;
}
// Faces whose corners are shaded from behind get corners of their own, shaded flat.
function upright(m){let n=0;m.T=m.T.map(t=>{const [a,b,c]=t.map(i=>m.P[i]),x=cross(sub(b,a),sub(c,a)),l=Math.hypot(...x);if(l<1e-12||t.reduce((s,i)=>s+dot(x,m.N[i]),0)>=0)return t;n++;return t.map(i=>{m.P.push(m.P[i]);m.U.push(m.U[i]);m.N.push(x.map(y=>y/l));return m.P.length-1;});});m.turned=n;return m;}
// Pressed down, with the shading that goes with it.
function flat(m,k){if(k===1)return m;m.P=m.P.map(p=>[p[0],p[1]*k,p[2]]);m.N=m.N.map(n=>{const y=n[1]/k,l=Math.hypot(n[0],y,n[2])||1;return[n[0]/l,y/l,n[2]/l];});return m;}
const things=[['Hydrant','fire_hydrant',n=>!/aged|chain/.test(n),1500,0],['Bin','metal_trash_can',n=>!/rust|lid/.test(n),1100,1],['Cabinet','utility_box_01',()=>true,800,2],['Planter','planter_box_01',()=>true,700,3],['Cover','water_manhole_cover',()=>true,500,4]];
const chunks=[],i32=x=>{const b=Buffer.alloc(4);b.writeInt32LE(x);chunks.push(b);},f32=a=>{const b=Buffer.alloc(a.length*4);a.forEach((x,i)=>b.writeFloatLE(x,4*i));chunks.push(b);},str=s=>{i32(s.length);chunks.push(Buffer.from(s));};
chunks.push(Buffer.from('VLFLEET1'));i32(things.length);const made=module.exports.made=[];
for(const [name,file,keep,most,tile] of things){
  const whole=load(file,keep),m=upright(flat(thin(whole,most),name==='Cover'?.2:1));let lo=[9,9,9],hi=[-9,-9,-9],a=9,b=-9;for(const p of m.P)for(let k=0;k<3;k++){lo[k]=Math.min(lo[k],p[k]);hi[k]=Math.max(hi[k],p[k]);}for(const u of m.U)for(const x of u){a=Math.min(a,x);b=Math.max(b,x);}
  // In the middle, on the ground (the cover nearly level with the road), with the hand of the axes changed.
  const mx=(lo[0]+hi[0])/2,mz=(lo[2]+hi[2])/2,V=m.P.map(p=>[-(p[0]-mx),name==='Cover'?.001+p[1]:p[1]-lo[1],p[2]-mz]),N=m.N.map(n=>[-n[0],n[1],n[2]]),U=m.U.map(u=>[(tile%3+Math.min(.999,Math.max(.001,u[0])))/3,1-(Math.floor(tile/3)+Math.min(.999,Math.max(.001,u[1])))/2]);
  console.log(name,whole.T.length,'->',m.T.length,'corners',V.length,'shaded anew',m.turned||0,hi.map((x,k)=>(x-lo[k]).toFixed(2)).join(' x '),'picture',a.toFixed(3),b.toFixed(3));
  str(name);i32(0);f32(Array(13).fill(0));i32(V.length);f32(V.flat());f32(N.flat());f32(U.flat());i32(1);i32(2);i32(m.T.length*3);const I=Buffer.alloc(m.T.length*12);m.T.forEach((t,k)=>{I.writeInt32LE(t[0],12*k);I.writeInt32LE(t[2],12*k+4);I.writeInt32LE(t[1],12*k+8);});chunks.push(I);i32(0);i32(0);made.push({name,m,file});
}
fs.writeFileSync(path.join(out,'Street.bytes'),Buffer.concat(chunks));
