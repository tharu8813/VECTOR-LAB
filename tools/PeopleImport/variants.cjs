// The same people in other clothes: node variants.cjs <rocketbox folder> <out folder> [sheet.png]
// Skin, as the face shows it, and shoes stay; the cloth falls into three parts by its colour and each gets a dye.
// Writes <name>_body_color_2.png and _3.png, 1024 wide; convert.ps1 makes JPG of them.
const fs=require('fs'),path=require('path'),zlib=require('zlib');
const [,,from,out,sheet]=process.argv,size=1024;
function tga(file){
  const d=fs.readFileSync(file),type=d[2],w=d.readUInt16LE(12),h=d.readUInt16LE(14),n=d[16]/8,top=d[17]&32;let at=18+d[0];const p=Buffer.alloc(w*h*n);
  if(type===2)d.copy(p,0,at,at+p.length);
  else if(type===10)for(let i=0;i<p.length;){const c=d[at++],k=(c&127)+1;if(c&128){for(let j=0;j<k;j++,i+=n)d.copy(p,i,at,at+n);at+=n;}else{d.copy(p,i,at,at+k*n);at+=k*n;i+=k*n;}}
  const s=Math.max(1,w/size),W=w/s,H=h/s,q=new Float32Array(W*H*3);
  for(let y=0;y<H;y++)for(let x=0;x<W;x++)for(let j=0;j<s;j++)for(let i=0;i<s;i++){const Y=top?y*s+j:h-1-y*s-j,a=(Y*w+x*s+i)*n;for(let c=0;c<3;c++)q[(y*W+x)*3+c]+=p[a+2-c]/(s*s);}
  return {w:W,h:H,q};
}
const crcs=new Uint32Array(256).map((_,i)=>{for(let k=0;k<8;k++)i=i&1?0xedb88320^(i>>>1):i>>>1;return i;});
const crc=b=>{let c=~0;for(const x of b)c=crcs[(c^x)&255]^(c>>>8);return ~c>>>0;};
function png(file,w,h,p){
  const raw=Buffer.alloc((w*3+1)*h);for(let y=0;y<h;y++){raw[y*(w*3+1)]=1;for(let x=0;x<w*3;x++)raw[y*(w*3+1)+1+x]=p[y*w*3+x]-(x>=3?p[y*w*3+x-3]:0);}
  const chunk=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]),r=Buffer.alloc(b.length+8);r.writeUInt32BE(d.length);b.copy(r,4);r.writeUInt32BE(crc(b),b.length+4);return r;};
  const head=Buffer.alloc(13);head.writeUInt32BE(w);head.writeUInt32BE(h,4);head[8]=8;head[9]=2;
  fs.writeFileSync(file,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',head),chunk('IDAT',zlib.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]));
}
const lab=(r,g,b)=>[.299*r+.587*g+.114*b,.564*(b-(.299*r+.587*g+.114*b)),.713*(r-(.299*r+.587*g+.114*b))];
const dyes=[[52,78,120],[128,44,48],[70,92,66],[196,186,166],[60,60,66],[176,130,62],[104,74,120],[150,166,184],[214,212,206],[44,96,104],[186,110,96],[86,64,48]];
const suits=[[44,54,80],[70,70,74],[92,76,60],[120,122,128],[150,136,114]];
const all=[];let seed=0;
for(const group of ['Adults','Professions'])for(const who of fs.readdirSync(path.join(from,'Assets/Avatars',group))){
  const dir=path.join(from,'Assets/Avatars',group,who,'Textures'),files=fs.readdirSync(dir),body=tga(path.join(dir,files.find(f=>f.endsWith('body_color.tga')))),face=tga(path.join(dir,files.find(f=>f.endsWith('head_color.tga')))),N=body.w*body.h;seed++;
  // The colour of the skin: the middle of what looks like skin in the picture of the head.
  const cb=[],cr=[],lu=[];for(let i=0;i<face.w*face.h;i+=7){const [y,b,r]=lab(face.q[i*3],face.q[i*3+1],face.q[i*3+2]);if(y>50&&r>6&&r<45&&b<-3&&b>-45){cb.push(b);cr.push(r);lu.push(y);}}
  const mid=a=>a.sort((x,y)=>x-y)[a.length>>1],B=mid(cb),R=mid(cr),L=mid(lu);
  const mask=new Float32Array(N),px=[];for(let i=0;i<N;i++){const [y,b,r]=lab(body.q[i*3],body.q[i*3+1],body.q[i*3+2]);const d=Math.hypot((b-B)/8,(r-R)/8,(y-L)/62);mask[i]=Math.min(1,Math.max(0,(d-1)/.5));px.push([y,b,r]);}
  // Skin comes in patches: a lone pixel in the cloth is cloth.
  const soft=new Float32Array(N),k=5,W=body.w,H=body.h,sum=new Float64Array((W+1)*(H+1));for(let y=0;y<H;y++)for(let x=0;x<W;x++)sum[(y+1)*(W+1)+x+1]=mask[y*W+x]+sum[y*(W+1)+x+1]+sum[(y+1)*(W+1)+x]-sum[y*(W+1)+x];
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){const a=Math.max(0,x-k),b=Math.min(W,x+k+1),c=Math.max(0,y-k),e=Math.min(H,y+k+1);const m=(sum[e*(W+1)+b]-sum[c*(W+1)+b]-sum[e*(W+1)+a]+sum[c*(W+1)+a])/((b-a)*(e-c));soft[y*W+x]=Math.min(1,Math.max(0,(m-.35)/.4));}
  const cloth=[];for(let i=0;i<N;i+=13)if(soft[i]>.9)cloth.push(px[i]);
  let mids=[.12,.5,.88].map(t=>cloth.slice().sort((a,b)=>a[0]-b[0])[Math.floor(cloth.length*t)].slice());const far=(p,m)=>((p[0]-m[0])/2.2)**2+(p[1]-m[1])**2*2+(p[2]-m[2])**2*2;
  for(let t=0;t<14;t++){const s=mids.map(()=>[0,0,0,0]);for(const p of cloth){let b=0;for(let m=1;m<3;m++)if(far(p,mids[m])<far(p,mids[b]))b=m;for(let c=0;c<3;c++)s[b][c]+=p[c];s[b][3]++;}mids=mids.map((m,i)=>s[i][3]?s[i].slice(0,3).map(v=>v/s[i][3]):m);}
  const pics=[body.q];
  const suit=who.startsWith('Business');for(const v of [2,3]){
    // Parts of nearly the same colour, light and worn places of one pair of jeans, get one dye.
    const same=mids.map((m,j)=>{for(let k=0;k<j;k++)if(Math.hypot(m[1]-mids[k][1],m[2]-mids[k][2])<11)return k;return j;});for(let j=0;j<3;j++)same[j]=same[same[j]];
    const o=new Float32Array(N*3),dye=mids.map((m,j)=>{const k=same[j],d=lab(...(suit?suits[(seed*3+v*2+k)%suits.length]:dyes[(seed*5+v*7+k*4)%dyes.length])),base=mids[k];
      // White and metal stay what they are.
      if(base[0]>118&&Math.hypot(base[1],base[2])<9&&k===2)return {b:base[1]/base[0],r:base[2]/base[0],gain:1};
      // Dark cloth stays rather dark and light cloth rather light, or shading would be lost.
      const goal=base[0]*.6+d[0]*.4;return {b:d[1]/d[0]*.8,r:d[2]/d[0]*.8,gain:Math.min(1.5,Math.max(.6,goal/Math.max(12,base[0])))};});
    for(let i=0;i<N;i++){const p=px[i],s=soft[i];if(s<=0){for(let c=0;c<3;c++)o[i*3+c]=body.q[i*3+c];continue;}
      const w=mids.map(m=>1/(far(p,m)+25)**2),t=w[0]+w[1]+w[2];let g=0,cb=0,cr=0;for(let j=0;j<3;j++){const k=w[j]/t;g+=k*dye[j].gain;cb+=k*dye[j].b;cr+=k*dye[j].r;}
      const y=Math.min(235,p[0]*g),u=Math.min(y,95+(y-95)*.35),B=u*cb,R=u*cr,rgb=[y+R/.713,0,y+B/.564];rgb[1]=(y-.299*rgb[0]-.114*rgb[2])/.587;
      for(let c=0;c<3;c++)o[i*3+c]=body.q[i*3+c]*(1-s)+Math.min(250,Math.max(0,rgb[c]))*s;}
    pics.push(o);const b=Buffer.alloc(N*3);for(let i=0;i<N*3;i++)b[i]=Math.round(o[i]);png(path.join(out,who+'_body_color_'+v+'.png'),W,H,b);
  }
  all.push({pics,W,H});console.log(who,'skin',B.toFixed(0),R.toFixed(0),L.toFixed(0),mids.map(m=>m.map(x=>x.toFixed(0)).join('/')).join(' '));
}
if(sheet){const s=192,w=s*8,h=s*6,b=Buffer.alloc(w*h*3);all.forEach((a,n)=>a.pics.forEach((q,v)=>{const X=(n%8)*s,Y=(Math.floor(n/8)*3+v)*s;for(let y=0;y<s;y++)for(let x=0;x<s;x++){const f=a.W/s,i=(Math.floor(y*f)*a.W+Math.floor(x*f))*3;for(let c=0;c<3;c++)b[((Y+y)*w+X+x)*3+c]=q[i+c];}}));png(sheet,w,h,b);}
