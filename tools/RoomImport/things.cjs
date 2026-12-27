// Makes RoomModels.bytes and the sheet RoomThings out of Poly Haven models (CC0, see docs/assets.md) for the inside of shops, stations and trains.
//   node --max-old-space-size=6000 tools/RoomImport/things.cjs <folder with the downloads> <output folder>
// The same file format as that of tools/SeoulImport. Looks: 0 as it is, 1 cut out where the mask says so, 2 shines. Things stand on zero and face +Z.
const fs=require('fs'),path=require('path'),os=require('os'),{spawnSync,spawn}=require('child_process');const {thin,upright}=require('../StreetImport/thin.cjs');const cells=require('./cells.cjs');const A=process.argv[2],out=process.argv[3];
const opened=new Map();
function open(name){if(opened.has(name))return opened.get(name);const d=path.join(A,name),g=JSON.parse(fs.readFileSync(path.join(d,name+'_1k.gltf'),'utf8')),B=fs.readFileSync(path.join(d,g.buffers[0].uri));
  const acc=i=>{const a=g.accessors[i],v=g.bufferViews[a.bufferView];if(v.byteStride&&v.byteStride!=={VEC2:8,VEC3:12,SCALAR:4}[a.type])throw new Error('stride in '+name);
    const n={SCALAR:1,VEC2:2,VEC3:3}[a.type],T={5126:Float32Array,5125:Uint32Array,5123:Uint16Array}[a.componentType],o=B.byteOffset+(v.byteOffset||0)+(a.byteOffset||0);return new T(B.buffer.slice(o,o+a.count*n*T.BYTES_PER_ELEMENT));};const r={g,acc};opened.set(name,r);return r;}
const turn=(q,v)=>{const [x,y,z,w]=q;return[(1-2*(y*y+z*z))*v[0]+2*(x*y-z*w)*v[1]+2*(x*z+y*w)*v[2],2*(x*y+z*w)*v[0]+(1-2*(x*x+z*z))*v[1]+2*(y*z-x*w)*v[2],2*(x*z-y*w)*v[0]+2*(y*z+x*w)*v[1]+(1-2*(x*x+y*y))*v[2]];};
// Nodes by name, each with a place of its own if wanted: [name, x, y, z].
function load(name,nodes,materials){const {g,acc}=open(name),m={P:[],N:[],U:[],T:[]};
  for(const want of nodes){const [id,...at]=Array.isArray(want)?want:[want],n=g.nodes.find(x=>x.name===id);if(!n)throw new Error(name+' has no '+id);const q=n.rotation||[0,0,0,1],t=at.length?at:n.translation||[0,0,0],s=n.scale||[1,1,1];
    for(const p of g.meshes[n.mesh].primitives){if(materials&&!materials.includes(p.material))continue;const v=acc(p.attributes.POSITION),k=acc(p.attributes.NORMAL),u=acc(p.attributes.TEXCOORD_0),first=m.P.length;
      for(let i=0;i<v.length/3;i++){m.P.push(turn(q,[v[3*i]*s[0],v[3*i+1]*s[1],v[3*i+2]*s[2]]).map((x,j)=>x+t[j]));m.N.push(turn(q,[k[3*i],k[3*i+1],k[3*i+2]]));m.U.push([u[2*i],u[2*i+1]]);}
      const I=acc(p.indices);for(let i=0;i<I.length;i+=3)m.T.push([first+I[i],first+I[i+1],first+I[i+2]]);}}return m;}
const things=[];
// parts: [folder, nodes, cell, triangles, look, materials]. middle: foot, back (its back at zero), top (hangs from zero).
function thing(name,parts,middle='foot',size=1,spin=0){
  const all=parts.map(([f,nodes,cell,most,look=0,materials])=>({m:load(f,nodes,materials),cell:cells.find(c=>c[0]===cell),most,look}));const lo=[9e9,9e9,9e9],hi=[-9e9,-9e9,-9e9];
  const c=Math.cos(spin),s=Math.sin(spin);for(const a of all){const r=v=>[v[0]*c+v[2]*s,v[1],-v[0]*s+v[2]*c];a.m.P=a.m.P.map(r);a.m.N=a.m.N.map(r);for(const p of a.m.P)for(let k=0;k<3;k++){lo[k]=Math.min(lo[k],p[k]);hi[k]=Math.max(hi[k],p[k]);}}
  const at=[(lo[0]+hi[0])/2,middle==='top'?hi[1]:middle==='wall'?(lo[1]+hi[1])/2:lo[1],middle==='back'||middle==='wall'?lo[2]:(lo[2]+hi[2])/2];
  const shape=all.map(({m,cell,most,look})=>{const t=upright(m.T.length>most?thin(m,most,look===1):m),[, , ,x,y,n]=cell;let far=0;for(const u of t.U)far=Math.max(far,-u[0],u[0]-1,-u[1],u[1]-1);if(far>.02)console.log('  picture of',name,'leaves its place by',far.toFixed(2));
    const S=v=>Math.min(.996,Math.max(.004,far>.02?v-Math.floor(v):v));
    return[look,{V:t.P.map(p=>[-(p[0]-at[0])*size,(p[1]-at[1])*size,(p[2]-at[2])*size]),N:t.N.map(k=>[-k[0],k[1],k[2]]),U:t.U.map(u=>[(x+n*S(u[0]))/8,1-(y+n*S(u[1]))/8]),T:t.T.map(k=>[k[0],k[2],k[1]])}];});
  things.push({name,shapes:[shape]});console.log(name,all.map(a=>a.m.T.length).join('+'),'->',shape.map(p=>p[1].T.length).join('+'),'size',hi.map((v,k)=>((v-lo[k])*size).toFixed(2)).join(' x '));
}
const seats='modular_street_seating';
thing('Chair',[['dining_chair_02',['dining_chair_02'],'chair',900]]);
thing('School',[['SchoolChair_01',['SchoolChair_01'],'school',800]],'foot',.88);
thing('Stool',[['metal_stool_01',['metal_stool_01'],'stool',900]]);
thing('Table',[['round_wooden_table_01',['round_wooden_table_01'],'table',900]]);
thing('Coffee',[['coffee_table_round_01',['coffee_table_round_01'],'coffee',500]]);
thing('Sofa',[['sofa_02',['sofa_02_Base','sofa_02_Seat'],'sofa',1500]]);
thing('Armchair',[['modern_arm_chair_01',['modern_arm_chair_01'],'armlegs',450,0,[0]],['modern_arm_chair_01',['modern_arm_chair_01'],'armseat',700,0,[1]]]);
thing('Plant',[['potted_plant_02',['potted_plant_02_leaves'],'leaves',2600,1],['potted_plant_02',['potted_plant_02_pot'],'pot',260]]);
thing('Barber',[['BarberShopChair_01',['BarberShopChair_01'],'barber',2600]]);
thing('Extinguisher',[['korean_fire_extinguisher_01',['korean_fire_extinguisher_01'],'extinguisher',1300,0,[0]]]);
thing('Clock',[['wall_clock',['wall_clock','wall_clock_minute_hand','wall_clock_hours_hand'],'clock',420,0,[0]]],'wall');
thing('Camera',[['security_camera_01',['security_camera_01'],'camera',700,0,[0]]],'back');
thing('Croissant',[['croissant',['croissant'],'croissant',220]]);
thing('Carrot',[['carrot_cake',['carrot_cake'],'carrot',420]]);
thing('Strawberry',[['strawberry_chocolate_cake',['strawberry_chocolate_cake'],'strawberry',800]]);
thing('Bun',[['hamburger_buns',['hamburger_buns_01'],'buns',160]]);
thing('Apple',[['food_apple_01',['food_apple_01'],'apple',110]]);
thing('Milk',[['long_life_food',['long_life_food_milk'],'food',116]]);thing('Tin',[['long_life_food',['long_life_food_beans'],'food',140]]);
thing('Alarm',[['fire_alarm',['fire_alarm','fire_alarm_lever'],'alarm',300]],'wall');
thing('Easel',[['standing_chalkboard_01',['standing_chalkboard_01'],'board',500,0,[0]]]);
thing('Lamp',[['modern_ceiling_lamp_01',['modern_ceiling_lamp_01'],'lamp',500,0,[1]],['modern_ceiling_lamp_01',['modern_ceiling_lamp_01'],'lamp',900,2,[0,2]]],'top');
thing('Desk',[['metal_office_desk',['metal_office_desk','metal_office_desk_drawer_01','metal_office_desk_drawer_02','metal_office_desk_drawer_03','metal_office_desk_drawer_04','metal_office_desk_drawer_05','metal_office_desk_drawer_06'],'desk',1100]]);
// A bench of boards on steel feet, with a back or without one.
const feet=[['legs_single',-.80,0,0],['legs_single',.75,0,0]];
thing('Bench',[[seats,[['seat',0,.45,0],['seat_back',0,.445,0]],'timber',500],[seats,[...feet,['back_support_r',-.62,.45,0],['back_support_l',.62,.45,0]],'legs',1700]]);
thing('BenchLow',[[seats,[['seat',0,.45,0]],'timber',360],[seats,feet,'legs',1200]]);
const chunks=[Buffer.from('VLMODEL1')],i32=x=>{const b=Buffer.alloc(4);b.writeInt32LE(x);chunks.push(b);},f32=a=>chunks.push(Buffer.from(Float32Array.from(a).buffer));
i32(things.length);for(const t of things){i32(t.name.length);chunks.push(Buffer.from(t.name));i32(1);for(const s of t.shapes){i32(s.length);for(const [look,m]of s){for(const a of[m.V,m.N,m.U])if(a.flat().some(x=>!Number.isFinite(x)))throw new Error('Not finite in '+t.name);
  i32(look);i32(m.V.length);f32(m.V.flat());f32(m.N.flat());f32(m.U.flat());i32(m.T.length*3);chunks.push(Buffer.from(Uint16Array.from(m.T.flat()).buffer));}}}
fs.mkdirSync(out,{recursive:true});const file=Buffer.concat(chunks);fs.writeFileSync(path.join(out,'RoomModels.bytes'),file);console.log('bytes',file.length);
// ---- The sheet ----
const tmp=fs.mkdtempSync(path.join(os.tmpdir(),'rooms-')),ff=a=>new Promise((ok,no)=>{const p=spawn('ffmpeg',['-v','error','-nostdin','-y',...a]);let e='';p.stderr.on('data',d=>e+=d);p.on('close',c=>c?no(new Error(e+a.join(' '))):ok());});
const files=d=>{const all=[];const walk=x=>{for(const f of fs.readdirSync(x,{withFileTypes:true})){const p=path.join(x,f.name);f.isDirectory()?walk(p):all.push(p);}};walk(path.join(A,d));return all;};
(async()=>{
  const jobs=cells.map(([name,d,pic,,,n,filter],i)=>async()=>{
    const all=files(d),find=(...ends)=>{for(const e of ends){const f=all.find(p=>path.basename(p).toLowerCase().startsWith((pic+'_'+e).toLowerCase())||path.basename(p).toLowerCase().startsWith(e));if(f)return f;}return null;};
    const c=find('diff'),k=find('nor_gl'),m=find('arm','rough'),rough=!find('arm');if(!c||!k||!m)throw new Error('pictures of '+name);const s=512*n;let paint=filter||'null';
    if(paint.startsWith('CLOTH=')){const rgb=paint.slice(6).split('\\,').map(Number);const r=spawnSync('ffmpeg',['-v','error','-nostdin','-i',c,'-vf','scale=1:1:flags=area,format=gray','-f','rawvideo','-']);const mean=r.stdout[0];paint='hue=s=0,format=rgb24,lutrgb='+['r','g','b'].map((x,j)=>`${x}=clip(val*${rgb[j]}/${mean}\\,0\\,255)`).join(':');}
    if(name==='leaves'){const a=find('alpha');await ff(['-i',c,'-i',a,'-filter_complex',`color=0x4c7a34:s=1024x1024,format=rgb24[g];[0]scale=1024:1024,format=rgb24[c];[1]scale=1024:1024,format=gray[a];[c][a]alphamerge[k];[g][k]overlay=shortest=1,scale=${s}:${s},format=rgb24`,'-frames:v','1',path.join(tmp,`c${i}.png`)]);
      await ff(['-i',a,'-i',m,'-filter_complex',`[0]scale=${s/2}:${s/2},format=gray,split[a][w];[w]lutyuv=y=235[one];[1]scale=${s/2}:${s/2},format=gray[r];[r][a][one]mergeplanes=0x001020:gbrp,format=rgb24`,'-frames:v','1',path.join(tmp,`m${i}.png`)]);}
    else{
      // Where shade was never baked it is zero all over, which would be black.
      const r=spawnSync('ffmpeg',['-v','error','-nostdin','-i',m,'-vf','scale=1:1:flags=area,format=rgb24','-f','rawvideo','-']).stdout[0],baked=rough||r>60;if(!baked)console.log('no shade in',name,r);
      await ff(['-i',c,'-vf',`scale=${s}:${s}:flags=lanczos,format=rgb24,${paint},format=rgb24`,'-frames:v','1',path.join(tmp,`c${i}.png`)]);
      await ff(['-i',m,'-vf',`scale=${s/2}:${s/2}:flags=lanczos,format=${rough?'gray,format=rgb24,lutrgb=r=235:b=0':baked?'rgb24':'rgb24,lutrgb=r=235'}`,'-frames:v','1',path.join(tmp,`m${i}.png`)]);}
    await ff(['-i',k,'-vf',`scale=${s/2}:${s/2}:flags=lanczos,format=rgb24`,'-frames:v','1',path.join(tmp,`n${i}.png`)]);});
  const work=async()=>{while(jobs.length)await jobs.shift()();};await Promise.all([1,2,3,4,5,6].map(work));
  const lay=(kind,unit,ground,to)=>{const a=['-f','lavfi','-i',`color=${ground}:s=${unit*8}x${unit*8}`];let g='[0]format=rgb24[s0];';cells.forEach(([, , ,x,y],i)=>{a.push('-i',path.join(tmp,`${kind}${i}.png`));g+=`[s${i}][${i+1}]overlay=${x*unit}:${y*unit}:format=rgb[s${i+1}];`;});return ff([...a,'-filter_complex',g+`[s${cells.length}]format=rgb24`,'-frames:v','1','-q:v','2',path.join(out,to)]);};
  await Promise.all([lay('c',512,'0x808080','RoomThings.jpg'),lay('n',256,'0x8080ff','RoomThingsNormal.jpg'),lay('m',256,'0xffa000','RoomThingsMask.jpg')]);fs.rmSync(tmp,{recursive:true});
})().catch(e=>{console.error(e.message);process.exit(1);});
