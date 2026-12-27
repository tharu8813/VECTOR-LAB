// Makes Models.bytes, the things of the rebuilt streets, out of Poly Haven models (CC0, see docs/assets.md).
//   node --max-old-space-size=6000 tools/SeoulImport/models.cjs <folder with the downloads> <output folder>
// Every thing has up to three shapes, for near by and further away. Pictures: pictures.sh.
const fs=require('fs'),path=require('path');const {thin,upright}=require('../StreetImport/thin.cjs');const A=process.argv[2],out=process.argv[3];
const files=new Map();
function open(name){
  if(files.has(name))return files.get(name);
  const d=path.join(A,name),g=JSON.parse(fs.readFileSync(path.join(d,name+'_1k.gltf'),'utf8')),B=fs.readFileSync(path.join(d,g.buffers[0].uri));
  const acc=i=>{const a=g.accessors[i],v=g.bufferViews[a.bufferView];if(v.byteStride&&v.byteStride!==0&&v.byteStride!=={VEC2:8,VEC3:12,SCALAR:4}[a.type])throw new Error('stride in '+name);
    const n={SCALAR:1,VEC2:2,VEC3:3}[a.type],T={5126:Float32Array,5125:Uint32Array,5123:Uint16Array}[a.componentType],o=B.byteOffset+(v.byteOffset||0)+(a.byteOffset||0);return new T(B.buffer.slice(o,o+a.count*n*T.BYTES_PER_ELEMENT));};
  const r={g,acc};files.set(name,r);return r;
}
const turn=(q,v)=>{const [x,y,z,w]=q;return[(1-2*(y*y+z*z))*v[0]+2*(x*y-z*w)*v[1]+2*(x*z+y*w)*v[2],2*(x*y+z*w)*v[0]+(1-2*(x*x+z*z))*v[1]+2*(y*z-x*w)*v[2],2*(x*z-y*w)*v[0]+2*(y*z+x*w)*v[1]+(1-2*(x*x+y*y))*v[2]];};
// The named nodes together. Each may be moved to a place of its own: [name, x, y, z].
function load(name,nodes,materials,shut){
  const {g,acc}=open(name),m={P:[],N:[],U:[],T:[]};
  for(const want of nodes){const [id,...at]=Array.isArray(want)?want:[want],n=g.nodes.find(x=>x.name===id);if(!n)throw new Error(name+' has no '+id);const q=shut?[0,0,0,1]:n.rotation||[0,0,0,1],t=at.length?at:n.translation||[0,0,0];
    for(const p of g.meshes[n.mesh].primitives){if(materials&&!materials.includes(p.material))continue;const v=acc(p.attributes.POSITION),k=acc(p.attributes.NORMAL),u=acc(p.attributes.TEXCOORD_0),first=m.P.length;
      for(let i=0;i<v.length/3;i++){m.P.push(turn(q,[v[3*i],v[3*i+1],v[3*i+2]]).map((x,j)=>x+t[j]));m.N.push(turn(q,[k[3*i],k[3*i+1],k[3*i+2]]));m.U.push([u[2*i],u[2*i+1]]);}
      const I=acc(p.indices);for(let i=0;i<I.length;i+=3)m.T.push([first+I[i],first+I[i+1],first+I[i+2]]);}}
  return m;
}
const box=m=>{const lo=[9e9,9e9,9e9],hi=[-9e9,-9e9,-9e9];for(const p of m.P)for(let k=0;k<3;k++){lo[k]=Math.min(lo[k],p[k]);hi[k]=Math.max(hi[k],p[k]);}return{lo,hi};};
// Into Unity's axes; pictures from one tile of the 4 by 4 sheet, a little inside its border.
function finish(m,at,tile,scale=1){const S=(x)=>Math.min(.998,Math.max(.002,x-Math.floor(x===1?0:x)));
  return{V:m.P.map(p=>[-(p[0]-at[0])*scale,(p[1]-at[1])*scale,(p[2]-at[2])*scale]),N:m.N.map(n=>[-n[0],n[1],n[2]]),U:m.U.map(u=>tile<0?[u[0],1-u[1]]:[(tile%4+S(u[0]))/4,1-(Math.floor(tile/4)+S(u[1]))/4]),T:m.T.map(t=>[t[0],t[2],t[1]])};}
const things=[];// name, shapes: each a list of [material, mesh]
// Materials: 0 the sheet of things, 1 bark, 2 leaves, 3 the wire before the fans.
function thing(name,file,nodes,tile,most,middle='foot',materials,shut,grille){
  const whole=load(file,nodes,materials,shut),{lo,hi}=box(whole),at=[(lo[0]+hi[0])/2,middle==='own'?0:lo[1],middle==='back'?lo[2]:middle==='own'?0:(lo[2]+hi[2])/2];if(middle==='own')at[0]=0;
  let u=[9,9,-9,-9];for(const x of whole.U){u=[Math.min(u[0],x[0]),Math.min(u[1],x[1]),Math.max(u[2],x[0]),Math.max(u[3],x[1])];}
  const wire=grille===undefined?null:finish(load(file,nodes,[grille]),at,-1);const shapes=most.map((n,k)=>[[0,finish(upright(whole.T.length>n?thin(whole,n):{P:whole.P.slice(),N:whole.N.slice(),U:whole.U.slice(),T:whole.T.slice()}),at,tile)],...(wire&&k<2?[[3,wire]]:[])]);
  things.push({name,shapes});console.log(name,whole.T.length,'->',shapes.map(s=>s[0][1].T.length).join(' '),'size',hi.map((x,k)=>(x-lo[k]).toFixed(2)).join(' x '),'depth from',(lo[2]-at[2]).toFixed(2),'picture',u.map(x=>x.toFixed(2)).join());
}
thing('Aircon','exterior_aircon_unit',['exterior_aircon_unit'],0,[3200,1900],'foot',[0],false,1);
thing('AirconOld','exterior_aircon_unit',['exterior_aircon_unit_rusted'],1,[3200,1900],'foot',[2],false,3);
thing('Shutter','rollershutter_door',['rollershutter_door'],2,[552,160],'foot');
thing('ShutterPainted','rollershutter_door',['rollershutter_door_graffiti'],3,[552,160],'foot');
thing('ShutterWindow','rollershutter_window_03',['rollershutter_window_03'],4,[560,160],'foot');
thing('PowerBox','power_box_01',['power_box_01_door','power_box_01_box'],5,[1500,300],'foot',null,true);
thing('Gutter','modular_metal_gutter',['modular_metal_gutter_section'],6,[500,120],'foot');
thing('GutterFoot','modular_metal_gutter',['modular_metal_gutter_outlet'],6,[700,160],'foot');
thing('CableBox','modular_electric_cables',['cable_box_4way'],7,[700,160],'foot');
thing('Cabinet','utility_box_02',['utility_box_02'],8,[1600,400],'foot');
thing('Chair','plastic_monobloc_chair_01',['plastic_monobloc_chair_01'],9,[1500,400],'foot');
thing('Bag','trashbag',['trashbag'],10,[1200,250],'foot');
thing('Crate','plastic_crate_02',['plastic_crate_02'],11,[1400,300],'foot');
thing('Box','cardboard_box_01',['cardboard_box_01'],12,[900,200],'foot');
thing('Planter','planter_box_02',['planter_box_02'],13,[1200,250],'foot');
thing('Pot','potted_plant_04',['potted_plant_04_ground','potted_plant_04_dirt','potted_plant_04_plant','potted_plant_04_pot'],14,[3000,600],'foot');
thing('Insulators','modular_electricity_poles',['support_large_01',['insulators_large',2.7,3.40,0]],15,[1800,400],'foot');
thing('Transformer','modular_electricity_poles',['transformer_01'],15,[1600,350],'foot');
thing('Fuse','modular_electricity_poles',['fuse_02'],15,[900,200],'foot');

function leafMesh(){return{V:[],N:[],U:[],T:[]};}
{ // The tree, one metre high; the game makes it as tall as the place wants.
  const {g,acc}=open('jacaranda_tree'),part=g.meshes[0].primitives,tall=19.47;let seed=7;const next=()=>(seed=(seed*1664525+1013904223)>>>0)/4294967296;
  const pieces=(p,weld)=>{const I=acc(p.indices),P=acc(p.attributes.POSITION),N=acc(p.attributes.NORMAL),U=acc(p.attributes.TEXCOORD_0),f=new Int32Array(P.length/3).map((_,i)=>i),r=i=>{while(f[i]!==i)i=f[i]=f[f[i]];return i;};
    if(weld){const at=new Map();for(let i=0;i<f.length;i++){const k=P[3*i]+','+P[3*i+1]+','+P[3*i+2];if(at.has(k))f[r(i)]=r(at.get(k));else at.set(k,i);}}
    for(let i=0;i<I.length;i+=3){f[r(I[i+1])]=r(I[i]);f[r(I[i+2])]=r(I[i]);}const m=new Map();for(let i=0;i<I.length;i+=3){const k=r(I[i]);let l=m.get(k);if(!l)m.set(k,l=[]);l.push(i);}return{I,P,N,U,all:[...m.values()]};};
  const pick=(s,list)=>{const m={P:[],N:[],U:[],T:[]},map=new Map();for(const l of list)for(const i of l)m.T.push([0,1,2].map(k=>{const c=s.I[i+k];if(!map.has(c)){map.set(c,m.P.length);m.P.push([s.P[3*c],s.P[3*c+1],s.P[3*c+2]]);m.N.push([s.N[3*c],s.N[3*c+1],s.N[3*c+2]]);m.U.push([s.U[2*c],s.U[2*c+1]]);}return map.get(c);}));return m;};
  const by=k=>part.find(p=>p.material===k),trunk=pieces(by(1),true),limbs=pieces(by(0),true),leaves=pieces(by(2),false);
  // Bark lies on wood from the side, in metres of the tree as it was: seams of the old pictures would keep every corner.
  const plain=m=>{const at=new Map();m.P.forEach((p,i)=>{const k=p.join();if(!at.has(k))at.set(k,[0,0,0]);const n=at.get(k);for(let j=0;j<3;j++)n[j]+=m.N[i][j];});m.N=m.P.map(p=>{const n=at.get(p.join()),l=Math.hypot(...n)||1;return n.map(x=>x/l);});m.U=m.P.map(()=>[0,0]);return m;};
  const barked=m=>{m.U=m.P.map((p,i)=>[(Math.abs(m.N[i][0])>Math.abs(m.N[i][2])?p[2]:p[0])*.55,p[1]*.4]);return m;};
  // Limbs by how long they are; the twigs under the leaves are left out.
  const long=limbs.all.map(l=>{const lo=[9e9,9e9,9e9],hi=[-9e9,-9e9,-9e9];for(const i of l)for(let k=0;k<3;k++){const c=limbs.I[i+k];for(let j=0;j<3;j++){const x=limbs.P[3*c+j];lo[j]=Math.min(lo[j],x);hi[j]=Math.max(hi[j],x);}}return[Math.hypot(hi[0]-lo[0],hi[1]-lo[1],hi[2]-lo[2]),l];}).sort((a,b)=>b[0]-a[0]).map(x=>x[1]);
  // Each sprig as one flat card over its part of the picture, by the best even fit of the picture to its corners.
  const cards=[];const spots=[[.155,.02,.99,.475],[0,.32,.435,.70],[.24,.585,1,1]];let heart=[0,0,0];
  for(const l of leaves.all){const c=new Set();for(const i of l)for(let k=0;k<3;k++)c.add(leaves.I[i+k]);const n=c.size;let mu=0,mv=0,mp=[0,0,0];for(const i of c){mu+=leaves.U[2*i]/n;mv+=leaves.U[2*i+1]/n;for(let j=0;j<3;j++)mp[j]+=leaves.P[3*i+j]/n;}
    let uu=0,uv=0,vv=0,pu=[0,0,0],pv=[0,0,0];for(const i of c){const a=leaves.U[2*i]-mu,b=leaves.U[2*i+1]-mv;uu+=a*a;uv+=a*b;vv+=b*b;for(let j=0;j<3;j++){const x=leaves.P[3*i+j]-mp[j];pu[j]+=x*a;pv[j]+=x*b;}}
    const det=uu*vv-uv*uv;if(det<1e-9)continue;const du=pu.map((x,j)=>(x*vv-pv[j]*uv)/det),dv=pv.map((x,j)=>(x*uu-pu[j]*uv)/det);const spot=spots.find(s=>mu>s[0]&&mu<s[2]&&mv>s[1]&&mv<s[3]);if(!spot)continue;cards.push({mu,mv,mp,du,dv,spot});for(let j=0;j<3;j++)heart[j]+=mp[j];}
  heart=heart.map(x=>x/cards.length);for(let i=cards.length-1;i>0;i--){const j=Math.floor(next()*(i+1));[cards[i],cards[j]]=[cards[j],cards[i]];}
  const crown=(count,size)=>{const m=leafMesh();for(const c of cards.filter(c=>c.mp[1]>tall*.2).slice(0,count)){const first=m.V.length,[u0,v0,u1,v1]=c.spot;for(const [u,v]of[[u0,v0],[u1,v0],[u1,v1],[u0,v1]]){const p=[0,1,2].map(j=>c.mp[j]+size*(c.du[j]*(u-c.mu)+c.dv[j]*(v-c.mv)));m.V.push([-p[0]/tall,p[1]/tall,p[2]/tall]);
        const n=[p[0]-heart[0],(p[1]-heart[1])*1.2+2.2,p[2]-heart[2]],l=Math.hypot(...n)||1;m.N.push([-n[0]/l,n[1]/l,n[2]/l]);m.U.push([u,1-v]);}m.T.push([first,first+2,first+1],[first,first+3,first+2]);}return m;};
  const t0=Date.now(),stem=[1800,900,600].map(n=>finish(upright(barked(thin(plain(pick(trunk,trunk.all)),n))),[0,0,0],-1,1/tall)),first=thin(plain(pick(limbs,long.slice(0,260))),9000,true);const wood=[6500,1800,350].map(n=>finish(upright(barked(thin(first,n,true))),[0,0,0],-1,1/tall));
  const leaf=[crown(5600,3.5),crown(2600,4.8),crown(950,7.4)];// A tree of the street: its stem goes up clear of heads and shop windows, and the crown is kept narrower.
  const low=.11,longer=2.7,all=1+low*(longer-1);for(const m of[...stem,...wood,...leaf])m.V=m.V.map(([x,y,z])=>[x*.68/all,(y<low?y*longer:y+low*(longer-1))/all,z*.68/all]);
  things.push({name:'Tree',shapes:[0,1,2].map(k=>[[1,stem[k]],[1,wood[k]],[2,leaf[k]]])});
  console.log('Tree sprigs',cards.length,'of',leaves.all.length,'->',[0,1,2].map(k=>[stem[k].T.length,wood[k].T.length,leaf[k].T.length].join('+')).join(' '),'in',Date.now()-t0,'ms');
}
const chunks=[Buffer.from('VLMODEL1')],i32=x=>{const b=Buffer.alloc(4);b.writeInt32LE(x);chunks.push(b);},f32=a=>{const f=Float32Array.from(a);chunks.push(Buffer.from(f.buffer));};
i32(things.length);for(const t of things){i32(t.name.length);chunks.push(Buffer.from(t.name));i32(t.shapes.length);for(const s of t.shapes){i32(s.length);for(const [material,m]of s){for(const a of[m.V,m.N,m.U])if(a.flat().some(x=>!Number.isFinite(x)))throw new Error('Not finite in '+t.name);
  if(m.V.length>65535)throw new Error('Too many corners');i32(material);i32(m.V.length);f32(m.V.flat());f32(m.N.flat());f32(m.U.flat());i32(m.T.length*3);chunks.push(Buffer.from(Uint16Array.from(m.T.flat()).buffer));}}}
fs.mkdirSync(out,{recursive:true});const all=Buffer.concat(chunks);fs.writeFileSync(path.join(out,'Models.bytes'),all);console.log('bytes',all.length,require('crypto').createHash('sha256').update(all).digest('hex'));
