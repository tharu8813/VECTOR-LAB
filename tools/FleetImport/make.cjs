// Vehicles of the town out of the two packs: Fleet.bytes, pictures as raw files, and a sheet to look at.
const fs=require('fs'),path=require('path');const {load,draw,tex,pic}=require('./gltf.cjs');
// A third word 'bus' makes only the city bus of the same pack: Bus.bytes, and its stripe in the colour of every line.
const out=process.argv[2],bus=process.argv[3]==='bus';fs.mkdirSync(out+'/raw',{recursive:true});
const sub=(a,b)=>a.map((x,i)=>x-b[i]),bbox=V=>{const lo=[1e9,1e9,1e9],hi=[-1e9,-1e9,-1e9];for(const v of V)for(let k=0;k<3;k++){lo[k]=Math.min(lo[k],v[k]);hi[k]=Math.max(hi[k],v[k]);}return{lo,hi,mid:lo.map((x,k)=>(x+hi[k])/2),size:hi.map((x,k)=>x-lo[k])};};
const cars=bus?[]:load('generic_passenger_car_pack'),civil=load('generic_civil_service_vehicles_pack');
const Lin=x=>Math.pow(x/255,2.2),Enc=x=>Math.round(255*Math.pow(Math.min(1,Math.max(0,x)),1/2.2));
const hsv=(r,g,b)=>{const m=Math.max(r,g,b),d=m-Math.min(r,g,b);let h=0;if(d)h=m===r?((g-b)/d+6)%6:m===g?(b-r)/d+2:(r-g)/d+4;return[h*60,m?d/m:0,m/255];};
// The painted part of the picture in grey, to be coloured in the game. Returns whether a place is paint.
// With whole, stripes of other colours count as paint too.
function strip(file,name,whole){
  const p=Buffer.from(pic(file)),hist=new Float64Array(72);
  for(let i=0;i<p.length;i+=4){const [h,s,v]=hsv(p[i+2],p[i+1],p[i]);if(s>.3&&v>.12)hist[Math.floor(h/5)%72]+=s*v;}
  let best=0;for(let k=0;k<72;k++)if(hist[k]>hist[best])best=k;const hue=best*5+2.5,mask=new Uint8Array(1<<20),vals=[];
  for(let i=0;i<1<<20;i++){const [h,s,v]=hsv(p[4*i+2],p[4*i+1],p[4*i]),own=Math.abs((h-hue+540)%360-180)<28;if(whole&&!own&&s>.3&&v>.2)mask[i]=2;else if(s>.3&&v>.05&&own){mask[i]=1;if(v>.15)vals.push(Lin(Math.max(p[4*i],p[4*i+1],p[4*i+2])));}}
  vals.sort((a,b)=>a-b);const ref=vals[Math.floor(vals.length*.6)]||1;
  for(let i=0;i<1<<20;i++)if(mask[i]){const g=Enc(Lin(Math.max(p[4*i],p[4*i+1],p[4*i+2]))/(mask[i]===2?1:ref));p[4*i]=p[4*i+1]=p[4*i+2]=g;}
  const f=out+'/raw/'+name+'.bgra';fs.writeFileSync(f,p);return{f,share:vals.length/(1<<20),hue,at:(u,v)=>mask[Math.min(1023,Math.floor((v-Math.floor(v))*1024))*1024+Math.min(1023,Math.floor((u-Math.floor(u))*1024))]};
}
// Joins separate pieces: numbers of the piece for every corner.
function pieces(p){const key=v=>v.map(x=>Math.round(x*2000)).join(),id=new Map(),up=[];const find=i=>{while(up[i]!==i)i=up[i]=up[up[i]];return i;};const at=p.V.map(v=>{const k=key(v);if(!id.has(k)){id.set(k,up.length);up.push(up.length);}return id.get(k);});for(let t=0;t<p.I.length;t+=3){const a=find(at[p.I[t]]);up[find(at[p.I[t+1]])]=a;up[find(at[p.I[t+2]])]=a;}return at.map(find);}
const pick=(p,keep)=>{const map=new Map(),q={...p,V:[],N:[],U:p.U&&[],I:[]};for(let t=0;t<p.I.length;t+=3)if(keep(t))for(let k=0;k<3;k++){const i=p.I[t+k];if(!map.has(i)){map.set(i,q.V.length);q.V.push(p.V[i]);q.N.push(p.N[i]);if(p.U)q.U.push(p.U[i]);}q.I.push(map.get(i));}return q;};
const L={Paint:0,Glass:1,Dark:2,Metal:3,Tail:4,Head:5,Tire:6,Cargo:7};
function vehicle(name,body,wheels,opt={}){
  // Wheels of one body: their middles, then the car's own axes.
  let mids=wheels.map(w=>bbox(w.flatMap(p=>p.V)).mid);const all=body.flatMap(p=>p.V),mid=bbox(all).mid;
  let far=[0,0];for(const a of mids)for(const b of mids){const d=[a[0]-b[0],a[2]-b[2]];if(d[0]*far[0]+d[1]*far[1]>=0||!far[0]&&!far[1])if(Math.hypot(...d)>Math.hypot(...far)+1e-6)far=d;}
  // The longest line runs across the car; the axle distance is the second longest class.
  const d0=mids.map(m=>[m[0]-mids[0][0],m[2]-mids[0][2],m]).slice(1).sort((a,b)=>Math.hypot(a[0],a[1])-Math.hypot(b[0],b[1]));let f=[d0[1][0],d0[1][1]],l;
  // Twin tyres behind stand further in than those in front: from the middle of one axle to that of the other.
  if(opt.axles)f=[0,2].map(k=>d0[1][2][k]+d0[2][2][k]-mids[0][k]-d0[0][2][k]);l=Math.hypot(...f);f=f.map(x=>x/l);
  const red=[0,0,0],opt_=body.filter(p=>/optics/i.test(p.mat));let rs=0,ws=0,rn=0,wn=0;for(const p of opt_)for(let t=0;t<p.I.length;t+=3){const c=colour(p,t),z=(p.V[p.I[t]][0]-mids[0][0])*f[0]+(p.V[p.I[t]][2]-mids[0][2])*f[1];if(c==='red'){rs+=z;rn++;}else if(c==='white'){ws+=z;wn++;}}
  if(rn&&wn&&rs/rn>ws/wn)f=f.map(x=>-x);
  const right=[-f[1],f[0]];// forward x up in the file's right handed frame
  const w0=mids.reduce((a,m)=>[a[0]+m[0]/4,a[1]+m[2]/4],[0,0]);const ground=Math.min(...wheels.flatMap(w=>w.flatMap(p=>p.V.map(v=>v[1]))));
  const s=opt.scale||1.06;let turn=v=>[(v[0]-w0[0])*right[0]+(v[2]-w0[1])*right[1],v[1]-ground,(v[0]-w0[0])*f[0]+(v[2]-w0[1])*f[1]].map(x=>x*s),dir=v=>[v[0]*right[0]+v[2]*right[1],v[1],v[0]*f[0]+v[2]*f[1]];
  const place=p=>({...p,V:p.V.map(turn),N:p.N.map(dir)});body=body.map(place);wheels=wheels.map(w=>w.map(place));
  const b=bbox(body.flatMap(p=>p.V)),cx=b.mid[0],cz=b.mid[2];for(const p of [...body,...wheels.flat()])for(const v of p.V){v[0]-=cx;v[2]-=cz;}
  const hubs=wheels.map(w=>bbox(w.flatMap(p=>p.V)).mid);const slot=[[-1,1],[1,1],[-1,-1],[1,-1]].map(([x,z])=>hubs.findIndex(h=>h[0]*x>0&&h[2]*z>hubs.reduce((a,q)=>a+q[2],0)/4*z));
  if(slot.some(i=>i<0)||new Set(slot).size<4)throw new Error(name+' hubs '+JSON.stringify(hubs));
  const wheel=wheels[slot[0]].map(p=>({...p,V:p.V.map(v=>sub(v,hubs[slot[0]]))})),radius=bbox(wheel.flatMap(p=>p.V)).size[1]/2;
  const groups=[];const main=body.find(p=>p.pic&&!/optics|glass|decal/i.test(p.mat)),st=opt.plain?null:strip(main.pic,name,opt.whole);if(opt.plain)fs.copyFileSync(main.pic,out+'/raw/'+name+'.bgra');
  const add=(look,p,keep)=>{const q=pick(p,keep);if(q.I.length)groups.push({look,...q});};
  for(const p of body){
    if(/decal/i.test(p.mat))continue;if(/glass/i.test(p.mat)){add(L.Glass,p,()=>true);continue;}
    if(/optics/i.test(p.mat)){const kind=t=>{const c=colour(p,t),z=p.V[p.I[t]][2];return c==='red'&&z<0?L.Tail:c==='white'&&z>0?L.Head:L.Cargo;};/* reversing lamps and signs do not shine */for(const look of [L.Tail,L.Head,L.Cargo])add(look,p,t=>kind(t)===look);continue;}
    if(p.pic!==main.pic){add(L.Dark,{...p,U:p.V.map(()=>[.5,.5])},()=>true);continue;}
    const is=t=>{if(!st)return false;let n=0;const u=[0,1,2].map(k=>p.U[p.I[t+k]]);for(const w of [[1/3,1/3,1/3],[.6,.2,.2],[.2,.6,.2],[.2,.2,.6],[.44,.44,.12],[.12,.44,.44],[.44,.12,.44]])n+=+!!st.at(w[0]*u[0][0]+w[1]*u[1][0]+w[2]*u[2][0],w[0]*u[0][1]+w[1]*u[1][1]+w[2]*u[2][1]);return n>=2;};
    const flag=[];for(let t=0;t<p.I.length;t+=3)flag[t]=is(t);add(L.Paint,p,t=>flag[t]);add(L.Dark,p,t=>!flag[t]);
  }
  const wp=wheel.filter(p=>p.pic).sort((a,b)=>b.I.length-a.I.length)[0];const own=wp.pic!==main.pic;if(own)fs.copyFileSync(wp.pic,out+'/raw/'+name+'_wheel.bgra');
  const rim=wheel.filter(p=>p.pic===wp.pic).map(p=>({look:L.Tire,...p}));
  const mb=bbox([...groups,...wheels.flat()].flatMap(p=>p.V));
  return{name,hubs:slot.map(i=>hubs[i]),radius,groups,wheel:rim,own,size:mb.size,tris:groups.reduce((a,g)=>a+g.I.length/3,0),wtris:rim.reduce((a,g)=>a+g.I.length/3,0),st,wheelRaw:out+'/raw/'+name+(own?'_wheel':'')+'.bgra',high:mb.hi[1],long:mb.size[2],wide:bbox(groups.filter(g=>g.look===0||g.look===2).flatMap(p=>p.V.filter(v=>v[1]<.8))).size[0]};
}
function colour(p,t){let r=0,g=0,b=0;const u=[0,1,2].map(k=>p.U[p.I[t+k]]);for(const w of [[1/3,1/3,1/3],[.6,.2,.2],[.2,.6,.2],[.2,.2,.6]]){const c=tex(p.pic,w[0]*u[0][0]+w[1]*u[1][0]+w[2]*u[2][0],w[0]*u[0][1]+w[1]*u[1][1]+w[2]*u[2][1]);r+=c[0];g+=c[1];b+=c[2];}const [h,s]=hsv(r,g,b);return s<.45?'white':h<14||h>330?'red':h<60?'amber':'white';}
const made=[];
// The blue stripe of the bus in the colour of another line, as light as it was painted.
function stripes(){
  const p=fs.readFileSync(out+'/raw/Bus.bgra');for(const [name,to,light] of [['Bus_green',[.10,.52,.22],1.25],['Bus_yellow',[.95,.62,.06],1.9]]){
    const q=Buffer.from(p);for(let i=0;i<q.length;i+=4){const [h,s]=hsv(p[i+2],p[i+1],p[i]);if(s<.35||h<195||h>250)continue;const m=Math.min(1,p[i]/120*light*.8);for(let k=0;k<3;k++)q[i+2-k]=Math.round(255*Math.min(1,to[k]*m));}
    fs.writeFileSync(out+'/raw/'+name+'.bgra',q);}
}
const wheelNodes=[];{let last=null;for(const p of cars)if(/^Wheel/.test(p.name)){const m=bbox(p.V).mid;let w=wheelNodes.find(w=>Math.hypot(w.mid[0]-m[0],w.mid[2]-m[2])<.3);if(!w)wheelNodes.push(w={mid:m,parts:[]});w.parts.push(p);}}
for(const [node,name,opt] of bus?[]:[['Sedan Body','Sedan'],['Hatchback Body','Hatchback'],['Compact Body','Compact',{scale:1.1}],['Coupe Body','Coupe'],['minivan body','Minivan'],['SUV Body','Suv',{plain:true}],['Offroad Body','Offroad'],['Pickup Body','Pickup'],['Sport body','Sport'],[null,'Wagon']]){
  const names=[...new Set(cars.map(p=>p.node))],n=node||names.find(x=>/wagon|estate|universal|station/i.test(x));if(!n){console.log('no',name,names.filter(x=>!/^Wheel/.test(x)));continue;}
  const body=cars.filter(p=>p.node===n),m=bbox(body.flatMap(p=>p.V)).mid;const near=wheelNodes.map(w=>[Math.hypot(w.mid[0]-m[0],w.mid[2]-m[2]),w]).sort((a,b)=>a[0]-b[0]).slice(0,4).map(x=>x[1].parts);made.push(vehicle(name,body,near,opt));
}
for(const [node,name,opt] of bus?[['citybus','Bus',{plain:true,axles:true}]]:[['taxi','Taxi',{scale:.97}],['postvan','Van',{scale:1,whole:true}]]){
  const parts=civil.filter(p=>p.node===node),main=parts.find(p=>p.pic&&!/optics|glass|decal/i.test(p.mat)),id=pieces(main),by=new Map();main.V.forEach((v,i)=>{if(!by.has(id[i]))by.set(id[i],[]);by.get(id[i]).push(v);});
  const low=Math.min(...main.V.map(v=>v[1]));let tires=[...by].map(([k,V])=>({k,...bbox(V)})).filter(b=>b.lo[1]<low+.04&&b.size[1]>.5&&b.size[1]<1.2&&Math.hypot(b.size[0],b.size[2])<b.size[1]*1.5);
  // Twin tyres count as one wheel.
  const sets=[];for(const t of tires){const s=sets.find(s=>Math.hypot(s.mid[0]-t.mid[0],s.mid[2]-t.mid[2])<.45);if(s)s.t.push(t);else sets.push({mid:t.mid,t:[t]});}
  if(sets.length!==4){console.log(name,'wheels',sets.length);continue;}
  const own=new Map();for(const [k,V] of by){const b=bbox(V);const s=sets.findIndex(s=>{const R=s.t[0].size[1]/2;return b.size[1]<=2*R+.01&&Math.abs(b.mid[1]-(low+R))<R*.35&&s.t.some(t=>Math.hypot(b.mid[0]-t.mid[0],b.mid[2]-t.mid[2])<R*.55)&&Math.hypot(b.size[0],b.size[2])<2*R*1.6;});if(s>=0)own.set(k,s);}
  const wheels=sets.map((_,s)=>[pick(main,t=>own.get(id[main.I[t]])===s)]);made.push(vehicle(name,[pick(main,t=>!own.has(id[main.I[t]])),...parts.filter(p=>p!==main)],wheels,opt));
}
if(bus)stripes();else fs.copyFileSync(process.env.VECTOR_FLEET+'/bmp/generic_passenger_car_pack/Optics_baseColor.bgra',out+'/raw/Lamps.bgra');
// File: little endian, corners in the game's left handed frame, clockwise.
const chunks=[];const i32=x=>{const b=Buffer.alloc(4);b.writeInt32LE(x);chunks.push(b);},f32=a=>{const b=Buffer.alloc(a.length*4);a.forEach((x,i)=>b.writeFloatLE(x,4*i));chunks.push(b);},str=s=>{i32(s.length);chunks.push(Buffer.from(s));};
const shape=gs=>{let n=0;for(const g of gs)n+=g.V.length;i32(n);f32(gs.flatMap(g=>g.V.flat()));f32(gs.flatMap(g=>g.N.flat()));f32(gs.flatMap(g=>(g.U||g.V.map(()=>[0,0])).flatMap(u=>[u[0],1-u[1]])));i32(gs.length);let first=0;for(const g of gs){i32(g.look);i32(g.I.length);const b=Buffer.alloc(g.I.length*4);for(let t=0;t<g.I.length;t+=3){b.writeInt32LE(first+g.I[t],4*t);b.writeInt32LE(first+g.I[t+2],4*t+4);b.writeInt32LE(first+g.I[t+1],4*t+8);}chunks.push(b);first+=g.V.length;}};
chunks.push(Buffer.from('VLFLEET1'));i32(made.length);
for(const m of made){str(m.name);i32(m.own?1:0);f32([m.radius,...m.hubs.flat()]);shape(m.groups);shape(m.wheel);console.log(m.name.padEnd(10),'long',m.long.toFixed(2),'wide',m.wide.toFixed(2),'high',m.high.toFixed(2),'axles',m.hubs[0][2].toFixed(2),m.hubs[2][2].toFixed(2),'track',m.hubs[1][0].toFixed(2),'r',m.radius.toFixed(3),'tris',m.tris,m.wtris,'paint',m.st?m.st.share.toFixed(2)+' hue '+m.st.hue:'-','looks',m.groups.map(g=>g.look+':'+g.I.length/3).join(' '));}
fs.writeFileSync(out+(bus?'/Bus.bytes':'/Fleet.bytes'),Buffer.concat(chunks));
const W=1600,H=1200,img=Buffer.alloc(W*H*4,110),tint=[[.92,.92,.91],[.10,.17,.32],[.55,.57,.59],[.44,.06,.06],[.8,.79,.74],[1,1,1],[.16,.24,.22],[.06,.065,.07],[.44,.06,.06],[.23,.25,.28],[.85,.43,.09],[.92,.92,.91]];
made.forEach((m,i)=>{const list=[];const flip=v=>[v[0],v[1],-v[2]];const add=(g,o,back)=>{const s=back?-1:1;list.push({...g,V:g.V.map(v=>flip([v[0]*s+o[0],v[1]+o[1],v[2]*s+o[2]])),N:g.N.map(v=>flip([v[0]*s,v[1],v[2]*s])),pic:g.look===1?null:g.look===6?m.wheelRaw:g.look===0||g.look===2?out+'/raw/'+m.name+'.bgra':g.pic,color:g.look===1?[.03,.04,.05]:g.look===0?tint[i]||[1,1,1]:[1,1,1]});};
  for(const g of m.groups)add(g,[0,0,0]);for(let k=0;k<4;k++)for(const g of m.wheel)add(g,m.hubs[k],k%2===1);draw(img,W,(i%4)*400,Math.floor(i/4)*300,400,300,list,i%2?.65:Math.PI+.65,.3);});
fs.writeFileSync(out+'/sheet.raw',img);
console.log('--- table');for(const m of made){const g=m.groups.find(g=>g.look===1);const z=g.V.map(v=>v[2]);let lo=1e9,hi=-1e9,top=0;for(const v of g.V){lo=Math.min(lo,v[2]);hi=Math.max(hi,v[2]);top=Math.max(top,v[1]);}const hood=Math.max(...m.groups.filter(g=>g.look===0||g.look===2).flatMap(g=>g.V.filter(v=>v[2]>hi+.05&&Math.abs(v[0])<.5).map(v=>v[1])));const rear=Math.max(...m.groups.filter(g=>g.look===0||g.look===2).flatMap(g=>g.V.filter(v=>v[2]<lo-.1&&Math.abs(v[0])<.5).map(v=>v[1])));console.log(m.name,'len',m.long.toFixed(2),'wide',m.wide.toFixed(2),'high',m.high.toFixed(2),'glass',lo.toFixed(2),hi.toFixed(2),top.toFixed(2),'hood',hood.toFixed(2),'rear',rear.toFixed(2));}
