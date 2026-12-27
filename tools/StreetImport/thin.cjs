// Shared by street.cjs and tools/SeoulImport: shapes with fewer triangles.
const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
// Fewer triangles: a corner moves onto its neighbour where that changes the surface least. Edges of the picture and hard edges stay.
// Loose: twigs may fold and take their shading from what is left.
function thin(m,most,loose=false){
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
      const a=c.map(x=>P[C[x].p]),b=c.map(x=>C[x].p===v?P[u]:P[C[x].p]),n=cross(sub(a[1],a[0]),sub(a[2],a[0])),k=cross(sub(b[1],b[0]),sub(b[2],b[0]));if(dot(n,k)<(loose?-.2:.35)*Math.hypot(...n)*Math.hypot(...k)||Math.hypot(...k)<1e-10||!loose&&c.reduce((s,x)=>s+dot(k,C[C[x].p===v?onto.get(x):x].n),0)<0){ok=false;break;}}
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
module.exports={sub,cross,dot,thin,upright};
