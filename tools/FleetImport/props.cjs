// Pump, nozzle, hoses and umbrella in the same kind of file: Props.bytes
const fs=require('fs');const {load,draw}=require('./gltf.cjs');const out=process.argv[2];
const bb=V=>{const lo=[1e9,1e9,1e9],hi=[-1e9,-1e9,-1e9];for(const v of V)for(let k=0;k<3;k++){lo[k]=Math.min(lo[k],v[k]);hi[k]=Math.max(hi[k],v[k]);}return{lo,hi};};
const pick=(p,keep)=>{const map=new Map(),q={...p,V:[],N:[],U:[],I:[]};for(let t=0;t<p.I.length;t+=3)if(keep(t))for(let k=0;k<3;k++){const i=p.I[t+k];if(!map.has(i)){map.set(i,q.V.length);q.V.push(p.V[i]);q.N.push(p.N[i]);q.U.push(p.U[i]);}q.I.push(map.get(i));}return q;};
const turn=(p,f,n=f)=>({...p,V:p.V.map(f),N:p.N.map(n)});
const flip=v=>[-v[0],v[1],v[2]],round=v=>[-v[0],v[1],-v[2]];
const [body,,hoseL,hoseR,nozL,nozR]=load('fuel_dispenser_-_free_3d_model');const made=[];const L={Paint:0,Dark:2};
// Two fronts back to back: the maker's pump has one.
const front=turn(pick(body,t=>[0,1,2].some(k=>body.V[body.I[t+k]][2]>1e-4)),flip);made.push({name:'Pump',groups:[{look:2,...front},{look:2,...turn(front,round)}]});
// Seen from the front, so left and right change with the hand of the axes.
made.push({name:'HungLeft',groups:[{look:2,...turn(nozR,flip)}]},{name:'HungRight',groups:[{look:2,...turn(nozL,flip)}]},{name:'HoseLeft',groups:[{look:2,...turn(hoseR,flip)}]},{name:'HoseRight',groups:[{look:2,...turn(hoseL,flip)}]});
const tail=bb(nozL.V.filter(v=>v[1]<.66)),x0=(tail.lo[0]+tail.hi[0])/2,z0=(tail.lo[2]+tail.hi[2])/2,y0=bb(nozL.V).hi[1]-.235;
made.push({name:'Nozzle',groups:[{look:2,...turn(nozL,v=>[v[2]-z0,-(v[0]-x0),v[1]-y0],n=>[n[2],-n[0],n[1]])}]});
{const u=load('elegant_umbrella')[0],key=v=>v.map(x=>Math.round(x*500)).join(),id=new Map(),up=[];const find=i=>{while(up[i]!==i)i=up[i]=up[up[i]];return i;};const at=u.V.map(v=>{const k=key(v);if(!id.has(k)){id.set(k,up.length);up.push(up.length);}return id.get(k);});for(let t=0;t<u.I.length;t+=3){const a=find(at[u.I[t]]);up[find(at[u.I[t+1]])]=a;up[find(at[u.I[t+2]])]=a;}
 const by=new Map();u.V.forEach((v,i)=>{const k=find(at[i]);if(!by.has(k))by.set(k,[]);by.get(k).push(v);});const kinds=new Map();for(const [k,V] of by){const b=bb(V);const r=Math.max(...b.lo.map(Math.abs).filter((_,j)=>j!==1),b.hi[0],b.hi[2]);kinds.set(k,{r,b,n:V.length});}
 console.log('umbrella pieces',[...kinds].map(([k,q])=>q.n+' r'+q.r.toFixed(1)+' y'+q.b.lo[1].toFixed(1)+'..'+q.b.hi[1].toFixed(1)).slice(0,30).join(' | '));
 const cloth=k=>kinds.get(k).r>40&&kinds.get(k).n>200;const s=.0092;const up_=y=>y<10?(y-5)*s:y<44.2?.046+(y-10)*(.72-.046)/34.2:y<79?.72+(y-44.2)*.21/34.8:.93+(y-79)*.0055;const f=v=>[-v[0]*s,up_(v[1]),v[2]*s];
 const c=turn(pick(u,t=>cloth(find(at[u.I[t]]))),f,flip),r=turn(pick(u,t=>!cloth(find(at[u.I[t]]))),f,flip);let down=0;for(const n of c.N)if(n[1]<-.2)down++;console.log('cloth',c.I.length/3,'rest',r.I.length/3,'normals down',down,'of',c.N.length,bb(c.V));
 const groups=[{look:0,...c},{look:2,...r}];if(down<c.N.length*.25){const under=turn(c,v=>v.map((x,k)=>k===1?x-.002:x),n=>n.map(x=>-x));const I=[];for(let t=0;t<c.I.length;t+=3)I.push(c.I[t],c.I[t+2],c.I[t+1]);groups.push({look:0,...under,I});}made.push({name:'Umbrella',groups});}
const chunks=[];const i32=x=>{const b=Buffer.alloc(4);b.writeInt32LE(x);chunks.push(b);},f32=a=>{const b=Buffer.alloc(a.length*4);a.forEach((x,i)=>b.writeFloatLE(x,4*i));chunks.push(b);},str=s=>{i32(s.length);chunks.push(Buffer.from(s));};
const shape=gs=>{let n=0;for(const g of gs)n+=g.V.length;i32(n);f32(gs.flatMap(g=>g.V.flat()));f32(gs.flatMap(g=>g.N.flat()));f32(gs.flatMap(g=>g.U.flatMap(u=>[u[0],1-u[1]])));i32(gs.length);let first=0;for(const g of gs){i32(g.look);i32(g.I.length);const b=Buffer.alloc(g.I.length*4);for(let t=0;t<g.I.length;t+=3){b.writeInt32LE(first+g.I[t],4*t);b.writeInt32LE(first+g.I[t+2],4*t+4);b.writeInt32LE(first+g.I[t+1],4*t+8);}chunks.push(b);first+=g.V.length;}};
chunks.push(Buffer.from('VLFLEET1'));i32(made.length);for(const m of made){str(m.name);i32(0);f32(Array(13).fill(0));shape(m.groups);shape([]);const b=bb(m.groups.flatMap(g=>g.V));console.log(m.name,m.groups.map(g=>g.I.length/3).join('+'),b.lo.map(x=>x.toFixed(3)).join(' '),'..',b.hi.map(x=>x.toFixed(3)).join(' '));}
fs.writeFileSync(out+'/Props.bytes',Buffer.concat(chunks));
const W=1600,H=600,img=Buffer.alloc(W*H*4,120);const back=v=>[v[0],v[1],-v[2]];const see=(names,x,w,yaw,pit)=>draw(img,W,x,0,w,600,made.filter(m=>names.includes(m.name)).flatMap(m=>m.groups).map(g=>({...turn(g,back),pic:g.look===0?null:g.pic,color:g.look===0?[.45,.06,.07]:[1,1,1]})),yaw,pit);
see(['Pump','HungLeft','HungRight','HoseLeft','HoseRight'],0,400,Math.PI+.5,.15);see(['Pump','HungLeft'],400,400,.5,.15);see(['Nozzle'],800,400,-Math.PI/2,.0);see(['Umbrella'],1200,400,.4,-.35);fs.writeFileSync(out+'/props.raw',img);
