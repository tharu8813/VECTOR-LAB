// Pictures for the ground, buildings and trees: node surfaces.cjs <folder> [name...]
// Some take their grain from photographs of ambientcg.com (CC0, see docs/assets.md):
// raw.ps1 turns each .jpg into <name>.raw, and PHOTOS names the folder with them.
// Everything repeats without a seam. "Detail" pictures hold the close-up grain
// the way HDRP/Lit reads it: brightness, normal y, smoothness, normal x.
const fs=require("fs"),path=require("path"),zlib=require("zlib");
const clamp=(x,a=0,b=1)=>Math.min(b,Math.max(a,x)),mix=(a,b,t)=>a+(b-a)*t;
const smooth=(a,b,x)=>{x=clamp((x-a)/(b-a));return x*x*(3-2*x);};
const mix3=(a,b,t)=>[mix(a[0],b[0],t),mix(a[1],b[1],t),mix(a[2],b[2],t)];
function randoms(seed){return()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;let x=seed;x^=x>>>15;x=Math.imul(x,0x2c1b3c6d);x^=x>>>12;return (x>>>0)/4294967296;};}
function hash(x,y,s){let h=Math.imul(x,374761393)^Math.imul(y,668265263)^Math.imul(s,1274126177);h=Math.imul(h^(h>>>13),1274126177);h^=h>>>16;return (h>>>0)/4294967296;}
const wrap=(i,n)=>((i%n)+n)%n;
// u and v run 0..1 over the picture, n is the number of cells across it.
function noise(u,v,nx,ny,s){
  const x=u*nx,y=v*ny,i=Math.floor(x),j=Math.floor(y);let a=x-i,b=y-j;a=a*a*(3-2*a);b=b*b*(3-2*b);
  const h=(p,q)=>hash(wrap(i+p,nx),wrap(j+q,ny),s);
  return mix(mix(h(0,0),h(1,0),a),mix(h(0,1),h(1,1),a),b);
}
function fbm(u,v,nx,ny,octaves,s){let sum=0,a=.5,t=0;for(let o=0;o<octaves;o++){sum+=a*noise(u,v,nx<<o,ny<<o,s+o*17);t+=a;a*=.5;}return sum/t;}
// Distance to the nearest and second nearest point, and which one it is.
function cells(u,v,nx,ny,s){
  const x=u*nx,y=v*ny,i=Math.floor(x),j=Math.floor(y);let d1=9,d2=9,id=0;
  for(let q=-1;q<=1;q++)for(let p=-1;p<=1;p++){
    const a=wrap(i+p,nx),b=wrap(j+q,ny),dx=i+p+.1+.8*hash(a,b,s)-x,dy=j+q+.1+.8*hash(a,b,s+1)-y,d=Math.sqrt(dx*dx+dy*dy);
    if(d<d1){d2=d1;d1=d;id=hash(a,b,s+2);}else if(d<d2)d2=d;
  }
  return [d1,d2,id];
}
const crcTable=[...Array(256)].map((_,n)=>{for(let k=0;k<8;k++)n=n&1?0xedb88320^(n>>>1):n>>>1;return n>>>0;});
function save(name,w,h,pixels){
  const raw=Buffer.alloc((w*4+1)*h);
  // The first row of a picture is v = 0, at the bottom.
  for(let y=0;y<h;y++)for(let x=0;x<w*4;x++)raw[y*(w*4+1)+1+x]=clamp(Math.round(pixels[(h-1-y)*w*4+x]*255),0,255);
  const crc=b=>{let c=~0>>>0;for(const x of b)c=crcTable[(c^x)&255]^(c>>>8);return ~c>>>0;};
  const chunk=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]),l=Buffer.alloc(4),c=Buffer.alloc(4);l.writeUInt32BE(d.length);c.writeUInt32BE(crc(b));return Buffer.concat([l,b,c]);};
  const head=Buffer.alloc(13);head.writeUInt32BE(w,0);head.writeUInt32BE(h,4);head[8]=8;head[9]=6;
  fs.writeFileSync(path.join(process.argv[2],name+".png"),Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk("IHDR",head),chunk("IDAT",zlib.deflateSync(raw,{level:9})),chunk("IEND",Buffer.alloc(0))]));
}
function color(name,w,h,at){
  const p=new Float32Array(w*h*4);
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){const c=at((x+.5)/w,(y+.5)/h),i=(y*w+x)*4;p[i]=c[0];p[i+1]=c[1];p[i+2]=c[2];p[i+3]=c.length>3?c[3]:1;}
  save(name,w,h,p);
}
// at gives [height in metres, brightness, smoothness], the last two around one half.
function detail(name,size,metres,at,plain){
  const v=new Float32Array(size*size*3);
  for(let y=0;y<size;y++)for(let x=0;x<size;x++)v.set(at((x+.5)/size,(y+.5)/size),(y*size+x)*3);
  const p=new Float32Array(size*size*4),step=2*metres/size,H=(x,y)=>v[(wrap(y,size)*size+wrap(x,size))*3];
  for(let y=0;y<size;y++)for(let x=0;x<size;x++){
    let nx=-(H(x+1,y)-H(x-1,y))/step,ny=-(H(x,y+1)-H(x,y-1))/step;const l=1/Math.hypot(nx,ny,1),i=(y*size+x)*4,o=(y*size+x)*3;
    nx=nx*l*.5+.5;ny=ny*l*.5+.5;
    if(plain)p.set([nx,ny,l*.5+.5,1],i);else p.set([v[o+1],ny,v[o+2],nx],i);
  }
  save(name,size,size,p);
}
// Painter for leaves and branches, four samples per pixel.
class Canvas{
  constructor(w,h,back){this.w=w;this.h=h;this.k=2;this.W=w*2;this.H=h*2;this.p=new Float32Array(this.W*this.H*4);this.back=back;}
  dot(x,y,c){x=Math.floor(x);y=Math.floor(y);if(this.wide)x=wrap(x,this.W);if(x<0||y<0||x>=this.W||y>=this.H)return;const i=(y*this.W+x)*4;this.p[i]=c[0];this.p[i+1]=c[1];this.p[i+2]=c[2];this.p[i+3]=1;}
  // A tapered stroke in 0..1 coordinates, shaded across like a round stem.
  line(x0,y0,x1,y1,w0,w1,c){
    const W=this.W,H=this.H;x0*=W;x1*=W;y0*=H;y1*=H;w0*=W;w1*=W;const dx=x1-x0,dy=y1-y0,l2=dx*dx+dy*dy||1,r=Math.max(w0,w1)+1;
    for(let y=Math.floor(Math.min(y0,y1)-r);y<=Math.max(y0,y1)+r;y++)for(let x=Math.floor(Math.min(x0,x1)-r);x<=Math.max(x0,x1)+r;x++){
      const t=clamp(((x+.5-x0)*dx+(y+.5-y0)*dy)/l2),d=Math.hypot(x+.5-x0-t*dx,y+.5-y0-t*dy),w=mix(w0,w1,t);
      if(d<=w){const s=1.08-.3*d/Math.max(w,1);this.dot(x,y,[c[0]*s,c[1]*s,c[2]*s]);}
    }
  }
  leaf(x,y,a,l,w,c){
    const W=this.W,H=this.H;x*=W;y*=H;l*=W;w*=W;const ca=Math.cos(a),sa=Math.sin(a);
    for(let q=Math.floor(y-l);q<=y+l;q++)for(let p=Math.floor(x-l);p<=x+l;p++){
      const s=((p+.5-x)*ca+(q+.5-y)*sa)/l,t=(-(p+.5-x)*sa+(q+.5-y)*ca)/w;
      if(Math.abs(s)>1||Math.abs(t)>(1-s*s)*(1-.3*s))continue;
      const k=(Math.abs(t)<.07?1.25:t>0?1.06:.9)*(.92+.12*s);this.dot(p,q,[c[0]*k,c[1]*k,c[2]*k]);
    }
  }
  // A leaf by its outline: reach(angle from the tip, 0..PI) is 0..1; veins run from the stalk. Grain comes from a photographed leaf.
  shape(x,y,a,l,thin,reach,kind,c,veins){
    const W=this.W,H=this.H;x*=W;y*=H;l*=W;const ca=Math.cos(a),sa=Math.sin(a),{p}=kind;
    for(let q=Math.floor(y-l*1.1);q<=y+l*1.1;q++)for(let r=Math.floor(x-l*1.1);r<=x+l*1.1;r++){
      const s=((r+.5-x)*ca+(q+.5-y)*sa)/l,t=(-(r+.5-x)*sa+(q+.5-y)*ca)/(l*thin),d=Math.hypot(s,t),w=Math.atan2(t,s);if(d>reach(Math.abs(w),w))continue;
      const k=p.get(Math.floor(kind.x+t*.35*kind.r),Math.floor(kind.y+(s*.5)*kind.r)),g=(k[0]+k[1]+k[2])/(kind.mean[0]+kind.mean[1]+kind.mean[2]);
      const f=(t>0?1.08:.90)*(.9+.12*d)*(.55+.45*g)*veins(d,w);this.dot(r,q,c.map(a=>a*f));
    }
  }
  // A leaf cut out of a photograph, seen from the side as much as "thin" says.
  stamp(x,y,a,l,thin,kind,c){
    const W=this.W,H=this.H;x*=W;y*=H;l*=W;const ca=Math.cos(a),sa=Math.sin(a),{p,o}=kind;
    for(let q=Math.floor(y-l);q<=y+l;q++)for(let r=Math.floor(x-l);r<=x+l;r++){
      const s=((r+.5-x)*ca+(q+.5-y)*sa)/l,t=(-(r+.5-x)*sa+(q+.5-y)*ca)/(l*thin);if(Math.abs(s)>1||Math.abs(t)>1)continue;
      const px=Math.floor(kind.x+t*kind.r),py=Math.floor(kind.y+s*kind.r);if(o.lum(px,py)<.5)continue;
      const k=p.get(px,py),f=(t>0?1.07:.91)*(.94+.10*s);this.dot(r,q,[c[0]*f*k[0]/kind.mean[0],c[1]*f*k[1]/kind.mean[1],c[2]*f*(.5+.5*k[2]/kind.mean[2])]);
    }
  }
  save(name){
    const {w,h}=this,o=new Float32Array(w*h*4);
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
      let r=0,g=0,b=0,a=0;for(const [i,j] of [[0,0],[1,0],[0,1],[1,1]]){const q=((y*2+j)*this.W+x*2+i)*4;if(this.p[q+3]){r+=this.p[q];g+=this.p[q+1];b+=this.p[q+2];a++;}}
      const i=(y*w+x)*4;o.set(a?[r/a,g/a,b/a,a/4]:[...this.back,0],i);
    }
    save(name,w,h,o);
  }
}
// Colour, relief and shine of one front out of colour, height in metres and smoothness per pixel.
function relief(name,w,h,metresX,metresY,m,step=5){
  const o=new Float32Array(w*h*4),H=(x,y)=>m[(wrap(y,h)*w+wrap(x,w))*step+3],sx=2*metresX/w,sy=2*metresY/h,c=new Float32Array(w*h*4);
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const nx=-(H(x+1,y)-H(x-1,y))/sx,ny=-(H(x,y+1)-H(x,y-1))/sy,l=1/Math.hypot(nx,ny,1),i=(y*w+x)*4,k=(y*w+x)*step;
    o.set([nx*l*.5+.5,ny*l*.5+.5,l*.5+.5,1],i);c.set([m[k],m[k+1],m[k+2],1],i);
  }
  save(name,w,h,c);save(name+"Normal",w,h,o);
}
function front(name,o){
  const n=o.brick?2048:1024,m=new Float32Array(n*n*5),mask=new Float32Array(n*n*4),night=new Float32Array(n*n*4);
  for(let y=0;y<n;y++)for(let x=0;x<n;x++){
    const u=(x+.5)/n,v=(y+.5)/n,i=Math.floor(u*4),j=Math.floor(v*4),X=(u*4-i)*3.2,Y=(v*4-j)*3.3,q=y*n+x;
    const dirt=fbm(u,v,5,5,5,11),run=fbm(u,v,60,4,3,23),grit=hash(x,y,9),id=hash(i,j,o.wall[0]*1000|0),id2=hash(i,j,77);
    let c=o.wall.map(k=>k*(.90+.22*(dirt-.5)+.10*(run-.5)+.05*(grit-.5))),h=0,shine=.25,metal=0,light=[0,0,0],ao=1;
    if(o.brick){
      // Five by eleven photographs of 2.4 by 1.2 m. The fine grain of the same bricks lies over them as BrickDetail.
      // The joints of the photograph are nearly as dark as its bricks: pale ones can be told apart across a street.
      const p=photo("Bricks105"),b=p.at(u*5,v*11,5),up=smooth(.70,.78,photo("Bricks105","Displacement").at(u*5,v*11,5)[1]),l=(b[0]*.3+b[1]*.59+b[2]*.11)/.605,f=.93+.24*(dirt-.5)+.12*(run-.5);
      c=b.map((a,q)=>mix([.56,.53,.48][q]*(.55+.45*l),a*[.60,.44,.45][q]*Math.pow(l,.9),up)*f);}
    if(o.tile){const e=Math.min(Math.abs(((X/.64)%1)-.5),1)*0+Math.min((X/.64%1)*.64,(1-X/.64%1)*.64,(Y/.33%1)*.33,(1-Y/.33%1)*.33),k=smooth(.004,.010,e);c=c.map(a=>a*(.72+.28*k)*(.95+.1*hash(Math.floor(X/.64)+i*5,Math.floor(Y/.33)+j*10,4)));h=.004*k;shine=.42;}
    const inX=X>o.x0&&X<o.x1,inY=Y>o.y0&&Y<o.y1;
    if(o.band&&!inY){c=c.map(a=>a*.97);const e=Math.min((X/1.6%1)*1.6,(1-X/1.6%1)*1.6);h=.01*smooth(.008,.016,e);c=c.map(a=>a*(.8+.2*smooth(.006,.014,e)));}
    if(o.sill&&X>o.x0-.1&&X<o.x1+.1&&Y>o.y0-.1&&Y<=o.y0){c=[.66,.64,.60].map(a=>a*(.9+.2*dirt));h=.05;}
    // Rain draws dirt down the wall, most of it from the ends of the sills.
    if(!(inX&&inY)&&!o.spandrel){const below=Y<o.y0?1:0,ends=Math.min(Math.abs(X-o.x0),Math.abs(X-o.x1)),streak=smooth(.46,.72,fbm(u,v,110,2,3,31))*(.35+.65*fbm(u,v,24,8,3,37));
      const k=1-.34*streak*(below?1:.45)-.22*below*(1-smooth(.03,.16,ends))*smooth(.1,.9,noise(u,v,64,8,41));c=c.map((a,i)=>a*mix([1,.985,.95][i],1,k)*k);}
    if(inX&&inY){
      const w=(o.x1-o.x0)/o.bars,part=Math.floor((X-o.x0)/w),fx=(X-o.x0)-part*w,frame=.045,edge=Math.min(fx,w-fx,Y-o.y0,o.y1-Y);
      const cross=o.spandrel?Math.abs(Y-.95):Math.abs(Y-(o.y0+(o.y1-o.y0)*.28));
      const deep=-.10;ao=.55+.45*smooth(0,.35,Math.min(o.y1-Y,X-o.x0,o.x1-X));
      if(edge<frame||(o.spandrel||o.rail)&&cross<.03){c=o.brick?[.80,.79,.75]:[.24,.25,.26];h=deep+.05;shine=.55;metal=o.brick?0:.6;ao=mix(ao,1,.5);}
      else if(o.spandrel&&Y<.95){c=[.30,.37,.42];h=deep+.02;shine=.88;metal=.5;}
      else{
        const curtain=id2<.45&&Y>o.y1-(o.y1-o.y0)*(.35+.6*hash(i*4+part,j,8)),blind=.86+.14*Math.sin(Y*90);
        // Coated glass gives back a good part of the sky, and every pane hangs a little out of true.
        c=curtain?mix3(o.glass,[.52,.51,.48].map(a=>a*blind),o.spandrel?.22:.45):o.glass.map(a=>a*(.8+.5*(Y-o.y0)/(o.y1-o.y0)));shine=.95;metal=o.spandrel?.62:.30;
        h=deep+(fx-w*.5)*.010*(hash(i*4+part,j,51)-.5)+(Y-o.y0)*.008*(hash(i*4+part,j,52)-.5);
        const on=id<o.lit,warm=hash(i,j,5)<.6?[1,.83,.58]:[.88,.95,1];
        if(on){const k=(curtain?.5*blind:.55+.45*smooth(o.y0,o.y1,Y))*(.7+.4*hash(i,j,6))*(.88+.12*noise(u,v,40,40,2));light=warm.map(a=>a*k);
          if(!curtain&&Y<o.y0+.8&&noise(u,v,36,12,14)>.55)light=light.map(a=>a*.45);}
      }
      if(o.rail&&Y<o.y0+.95&&Y>o.y0+.05){const bar=Math.abs((X/.16%1)-.5)*.16;if(bar<.012||Y>o.y0+.90){c=[.60,.61,.61];h=-.01;shine=.5;metal=.4;light=[0,0,0];}}
    }
    m.set([c[0]*mix(1,ao,.35),c[1]*mix(1,ao,.35),c[2]*mix(1,ao,.35),h,shine],q*5);mask.set([metal,ao,inX&&inY||o.sill&&h>.04?0:1,shine],q*4);night.set([...light,1],q*4);
  }
  relief(name,n,n,12.8,13.2,m);save(name+"Mask",n,n,mask);save(name+"Lights",n,n,night);
}
// A photograph of a surface; v = 0 is its lower edge, as in the pictures here.
const photos={};
function photo(name,kind="Color"){
  const key=name+"_2K-JPG_"+kind;if(photos[key])return photos[key];
  if(!process.env.PHOTOS)throw new Error("PHOTOS must name the folder with "+key+".raw");
  const b=fs.readFileSync(path.join(process.env.PHOTOS,key+".raw")),w=b.readInt32LE(0),h=b.readInt32LE(4);
  const px=(x,y)=>8+((h-1-wrap(y,h))*w+wrap(x,w))*4,get=(x,y)=>{const i=px(x,y);return [b[i+2]/255,b[i+1]/255,b[i]/255];};
  const lum=(x,y)=>{const i=px(x,y);return (b[i+2]*.3+b[i+1]*.59+b[i]*.11)/255;};
  // The mean of a patch of that many pixels around a place.
  const at=(u,v,s=1)=>{const x0=Math.round(u*w-s/2),y0=Math.round(v*h-s/2),n=Math.max(1,Math.round(s)),o=[0,0,0];for(let j=0;j<n;j++)for(let i=0;i<n;i++){const c=get(x0+i,y0+j);o[0]+=c[0];o[1]+=c[1];o[2]+=c[2];}return o.map(c=>c/n/n);};
  const mean=[0,0,0];let n=0;for(let y=0;y<h;y+=3)for(let x=0;x<w;x+=3){const c=get(x,y);mean[0]+=c[0];mean[1]+=c[1];mean[2]+=c[2];n++;}
  return photos[key]={w,h,get,lum,at,mean:mean.map(c=>c/n)};
}
// Brightness blurred over a box of that many pixels, across the edges.
function blurred(p,size){
  const {w,h}=p,r=size>>1,n=2*r+1;let a=new Float32Array(w*h);for(let y=0;y<h;y++)for(let x=0;x<w;x++)a[y*w+x]=p.lum(x,y);
  const o=new Float32Array(w*h);
  for(let y=0;y<h;y++){let s=0;for(let i=-r;i<=r;i++)s+=a[y*w+wrap(i,w)];for(let x=0;x<w;x++){o[y*w+x]=s/n;s+=a[y*w+wrap(x+r+1,w)]-a[y*w+wrap(x-r,w)];}}
  for(let x=0;x<w;x++){let s=0;for(let i=-r;i<=r;i++)s+=o[wrap(i,h)*w+x];for(let y=0;y<h;y++){a[y*w+x]=s/n;s+=o[wrap(y+r+1,h)*w+x]-o[wrap(y-r,h)*w+x];}}
  return a;
}
// The grain of a photograph for a surface that is about that bright. HDRP/Lit squares the
// brightness of a detail picture and moves towards black or white by it: this is the way back.
// What is wider than "even" pixels stays out, for it would show the repeats.
function photoDetail(name,from,bright,{even=512,contrast=1,shine=.5,relief=1}={}){
  const p=photo(from),q=photo(from,"NormalGL"),r=photo(from,"Roughness"),{w,h}=p,base=blurred(p,even),o=new Float32Array(w*h*4),rough=r.mean[1];
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const k=1+(p.lum(x,y)/base[y*w+x]-1)*contrast,d=k<1?-Math.sqrt(1-Math.max(k,0)):Math.sqrt(Math.min(1,bright*(k-1)/(1-bright))),n=q.get(x,y);
    o.set([d*.5+.5,(n[1]-.5)*relief+.5,.5-(r.get(x,y)[1]-rough)*shine,(n[0]-.5)*relief+.5],(y*w+x)*4);
  }
  save(name,w,h,o);
}
function photoNormal(name,from){const p=photo(from,"NormalGL"),{w,h}=p,o=new Float32Array(w*h*4);for(let y=0;y<h;y++)for(let x=0;x<w;x++)o.set([...p.get(x,y),1],(y*w+x)*4);save(name,w,h,o);}
const all={
  // 24 m of worn runway: paving lanes, patches, tar lines and stains.
  Asphalt(){color("Asphalt",2048,2048,(u,v)=>{
    const wear=fbm(u,v,3,3,5,1),blotch=fbm(u,v,14,14,4,50),grit=hash(Math.floor(u*2048),Math.floor(v*2048),7);
    let g=.315+.09*(wear-.5)+.07*(blotch-.5)+.05*(grit-.5);
    g-=.018*smooth(.5,.8,fbm(u,v,40,40,3,63))*smooth(.4,.6,fbm(u,v,5,5,3,64));
    const pale=smooth(.62,.8,fbm(u,v,9,9,4,65));g+=.035*pale;
    const oil=smooth(.74,.92,fbm(u,v,7,7,5,77));g=mix(g,g*.94,oil);
    return [g*1.0,g*.995,g*.975];});},
  // 3.2 m of bitumen, from a photograph.
  AsphaltDetail(){photoDetail("AsphaltDetail","Asphalt033",.31,{even:200,contrast:2.4,shine:.8,relief:1.3});},
  // 12 m of cast slabs, 6 m each.
  Concrete(){color("Concrete",1024,1024,(u,v)=>{
    const cloud=fbm(u,v,4,4,6,4),fine=fbm(u,v,40,40,3,14),x=Math.abs(((u*2)%1)-.5)*6,y=Math.abs(((v*2)%1)-.5)*6;
    // The trowel left its marks: a photograph, wide enough to look different in every slab.
    const p=photo("Concrete034"),cast=p.at(u*1.5+.13,v*3,3)[1]/p.mean[1]-1;
    let g=.60+.13*(cloud-.5)+.05*(fine-.5)+.55*cast+.03*(hash(Math.floor(u*2),Math.floor(v*2),8)-.5);
    const joint=1-smooth(.012,.03,3-Math.max(x,y));g*=1-.45*joint;g*=1-.12*smooth(2.4,3,Math.max(x,y));
    const stain=smooth(.60,.78,fbm(u,v,6,3,4,40));g*=1-.16*stain;return [g,g*.985,g*.95];});},
  // 3.2 by 1.6 m of cast concrete, from a photograph; ConcreteDetail is plain grain for sand and rock.
  CastDetail(){photoDetail("CastDetail","Concrete034",.60,{even:400,contrast:1.35,shine:.6});},
  ConcreteDetail(){detail("ConcreteDetail",512,1.5,(u,v)=>{
    const f=fbm(u,v,12,12,6,3),c=cells(u,v,34,34,6),hole=(1-smooth(.08,.16,c[0]))*(c[2]>.72?1:0);
    return [.0022*f-.0016*hole,.5+.22*(f-.5)-.18*hole,.5-.1*hole+.1*(f-.5)];});},
  // 48 m of field: dry and lush patches, clover, bare soil.
  Grass(){color("Grass",2048,2048,(u,v)=>{
    const big=fbm(u,v,3,3,4,11),mid=fbm(u,v,14,14,4,12),fine=fbm(u,v,150,150,3,13);
    const leaf=noise(u,v,620,620,17),tuft=fbm(u,v,260,260,2,18);
    let c=mix3([.255,.300,.135],[.335,.355,.180],smooth(.34,.66,big));
    c=mix3(c,[.44,.41,.235],.55*smooth(.55,.74,mid));c=mix3(c,[.20,.285,.105],.5*smooth(.60,.72,fbm(u,v,24,24,3,15)));
    c=mix3(c,[.36,.30,.215],.6*smooth(.68,.78,fbm(u,v,30,30,4,16)));
    const k=(.80+.40*fine)*(.76+.48*tuft)*(.88+.24*leaf);return [c[0]*k,c[1]*k,c[2]*k];});},
  // 2.2 m of lawn, from a photograph.
  GrassDetail(){photoDetail("GrassDetail","Grass005",.32,{even:300,contrast:1.35,shine:.3});},
  // Across the 9.2 m wide strip, 18.4 m along. The edge is ragged.
  DirtRoad(){color("DirtRoad",1024,2048,(u,v)=>{
    const x=(u-.5)*9.2,wander=.35*(noise(.5,v,1,3,5)-.5),d=Math.abs(x+wander);
    const f=fbm(u,v,10,20,5,2),fine=fbm(u,v,120,240,2,9),big=fbm(u,v,2,4,4,31);
    let c=mix3([.40,.325,.235],[.545,.465,.355],smooth(.3,.7,f*.6+big*.4));
    const rut=Math.max(0,1-Math.abs(d-1.15)/.62);c=mix3(c,[.60,.53,.43],.55*smooth(0,.8,rut));
    const grow=smooth(.50,.66,fbm(u,v,26,52,4,44)),middle=1-smooth(.25,.75,d),side=smooth(2.5,4.0,d+.9*(f-.5));
    c=mix3(c,[.31,.335,.15],clamp(grow*middle*.85+side*(.35+.65*grow)));
    const wet=smooth(.66,.74,fbm(u,v,5,10,3,66))*rut;c=mix3(c,[.30,.235,.17],.6*wet);
    const k=.78+.44*fine;const edge=4.0+.7*(fbm(u,v,8,16,3,71)-.5)+1.9*(fbm(u,v,70,140,3,73)-.5);
    c=mix3(c,[.27,.315,.135],.8*smooth(3.3,4.0,d+.8*(fine-.5)));
    return [c[0]*k,c[1]*k,c[2]*k,smooth(.06,-.06,d-edge)];});},
  // 2 m of small stones and grit.
  GravelDetail(){detail("GravelDetail",1024,2,(u,v)=>{
    const a=cells(u,v,26,26,3),b=cells(u,v,70,70,13),c=cells(u,v,150,150,23),big=a[2]>.62?1-smooth(.12,.36,a[0]):0,mid=b[2]>.4?1-smooth(.15,.48,b[0]):0,s=1-smooth(.1,.6,c[0]);
    const f=fbm(u,v,8,8,5,33),h=Math.max(big*1.0,mid*.5,s*.16);
    return [.013*h+.006*f,.44+.20*big*(a[2]-.55)*2+.12*mid*(b[2]-.3)+.16*(f-.5)-.10*smooth(.0,.10,Math.max(0,.10-h))*(big+mid),.5];});},
  // 6 m of ribbed steel sheet, with rain streaks.
  Cladding(){color("Cladding",1024,1024,(u,v)=>{
    const rib=(u*24)%1,groove=smooth(.0,.06,rib)*smooth(.30,.24,rib),streak=fbm(u,v,40,2,4,3),dirt=fbm(u,v,5,5,5,8);
    let g=.80+.05*(dirt-.5)-.14*smooth(.52,.75,streak);g*=1-.13*groove;
    const sheet=Math.min((v*2)%1,1-(v*2)%1)*3;g*=1-.25*(1-smooth(.008,.02,sheet));
    if(sheet>.04&&sheet<.07&&Math.abs(rib-.65)<.1)g*=.75;
    return [g,g*.995,g*.98];});},
  CladdingNormal(){detail("CladdingNormal",1024,6,(u,v)=>{const rib=(u*24)%1;return [-.028*smooth(0,.08,rib)*smooth(.32,.24,rib)+.0006*fbm(u,v,30,30,2,1),0,0];},true);},
  // 0.8 by 1.6 m of bark, from a photograph.
  Bark(){const p=photo("Bark001"),b=blurred(p,512),m=p.mean[1];color("Bark",p.w,p.h,(u,v)=>{const x=Math.floor(u*p.w),y=Math.floor(v*p.h),k=.62*m/b[y*p.w+x]+.12;return p.get(x,y).map((c,i)=>c*k*[1.02,.95,.85][i]);});photoNormal("BarkNormal","Bark001");},
  // A fir branch: the stem runs up the middle.
  FirBranch(){
    const p=new Canvas(512,512,[.13,.19,.085]),r=randoms(9);
    const needle=(x,y,a,l,k)=>{const g=.65+.6*r()*k;p.line(x,y,x+Math.cos(a)*l,y+Math.sin(a)*l,.0022,.0010,[.155*g,.235*g,.10*g]);};
    const twig=(x,y,a,l,deep)=>{
      const n=Math.max(4,Math.round(l*70));for(let i=0;i<=n;i++){const t=i/n,px=x+Math.cos(a)*l*t,py=y+Math.sin(a)*l*t;
        for(const s of [-1,1])for(let q=0;q<2;q++)needle(px,py,a+s*(.75+.35*r()),.026+.012*r(),.6+.4*t);
        if(deep&&i>1&&i<n&&i%4===0){const s=(i/4)%2?1:-1;twig(px,py,a+s*.75,l*.36*(1.15-t),false);}}
      p.line(x,y,x+Math.cos(a)*l,y+Math.sin(a)*l,.004,.0015,[.22,.16,.10]);needle(x+Math.cos(a)*l,y+Math.sin(a)*l,a,.03,1);
    };
    for(let i=0;i<15;i++){const t=.05+.86*i/14,l=.43*Math.pow(1-t,.75)*(.85+.3*r())+.04;for(const s of [-1,1])twig(.5,t,Math.PI/2-s*(1.12-.35*t+.12*(r()-.5)),l,true);}
    twig(.5,.86,Math.PI/2,.10,false);p.line(.5,0,.5,.92,.007,.002,[.25,.18,.115]);p.save("FirBranch");},
  // Four bunches of broad leaves: in the shade, two in the light, a thin yellowish one.
  LeafClump(){
    // Six leaves of a photograph, each in its own cell.
    const from=photo("LeafSet009"),holes=photo("LeafSet009","Opacity"),leaves=[];
    for(let j=0;j<2;j++)for(let i=0;i<3;i++){
      let x0=1e9,x1=0,y0=1e9,y1=0,n=0,s=[0,0,0];const cw=from.w/3,ch=from.h/2;
      for(let y=Math.floor(j*ch);y<(j+1)*ch-1;y+=2)for(let x=Math.floor(i*cw);x<(i+1)*cw-1;x+=2)if(holes.lum(x,y)>.5){x0=Math.min(x0,x);x1=Math.max(x1,x);y0=Math.min(y0,y);y1=Math.max(y1,y);const c=from.get(x,y);s=s.map((a,q)=>a+c[q]);n++;}
      leaves.push({p:from,o:holes,x:(x0+x1)/2,y:(y0+y1)/2,r:Math.max(x1-x0,y1-y0)/2,mean:s.map(a=>a/n)});}
    const p=new Canvas(2048,2048,[.27,.34,.13]),r=randoms(21),kinds=[[.78,300,[1,1,1.05]],[1,250,[1,1,1]],[1.22,230,[1.04,1,.92]],[1.08,150,[1.32,1.08,.9]]];
    kinds.forEach(([k,n,tint],q)=>{
      const x0=q%2*.5+.25,y0=(q>>1)*.5+.25;
      for(let i=0;i<9;i++){const a=r()*6.283,l=.11+.10*r();p.line(x0,y0,x0+Math.cos(a)*l,y0+Math.sin(a)*l,.0032,.0012,[.20,.16,.115]);}
      for(let i=0;i<n;i++){const z=i/n,a=r()*6.283,d=.215*Math.sqrt(r())*(.86+.14*Math.sin(3*a+q*2+1)),g=k*(.45+.6*z)*(.75+.5*r()),b=r();
        p.stamp(x0+Math.cos(a)*d,y0+Math.sin(a)*d,r()*6.283,.017+.009*r(),.45+.5*r(),leaves[Math.floor(r()*6)],[(.285+.105*b)*g*tint[0],(.385+.045*b)*g*tint[1],.140*g*tint[2]]);}});
    p.save("LeafClump");},
  // Sprays of street trees, each growing up from the middle of its lower edge. From the bottom: zelkova and cherry, ginkgo, plane, and box for hedges.
  // From the left: two in the light, a dense one for the shade within the crown, a thin one at the end of the season. The last column of the hedge is bark, for trees far away.
  Sprays(){
    const from=photo("LeafSet009"),holes=photo("LeafSet009","Opacity"),leaves=[];
    for(let j=0;j<2;j++)for(let i=0;i<3;i++){
      let x0=1e9,x1=0,y0=1e9,y1=0,n=0,s=[0,0,0];const cw=from.w/3,ch=from.h/2;
      for(let y=Math.floor(j*ch);y<(j+1)*ch-1;y+=2)for(let x=Math.floor(i*cw);x<(i+1)*cw-1;x+=2)if(holes.lum(x,y)>.5){x0=Math.min(x0,x);x1=Math.max(x1,x);y0=Math.min(y0,y);y1=Math.max(y1,y);const c=from.get(x,y);s=s.map((a,q)=>a+c[q]);n++;}
      leaves.push({p:from,o:holes,x:(x0+x1)/2,y:(y0+y1)/2,r:Math.max(x1-x0,y1-y0)/2,mean:s.map(a=>a/n)});}
    const p=new Canvas(2048,2048,[.20,.26,.12]),r=randoms(77),pick=()=>leaves[Math.floor(r()*6)];
    // Fan with a cleft; five pointed lobes with teeth.
    const fan=(w,q)=>w<1.12?(.97+.03*Math.cos(q*17))*(w<.09?.62+3*w:1):Math.max(0,.93-(w-1.12)*2.6),fine=(d,w)=>.94+.08*Math.cos(w*46),
      lobes=(w,q)=>{let m=.40;for(const [at,l] of [[0,1],[.92,.90],[1.85,.66]]){const e=Math.abs(w-at)/.44;if(e<1)m=Math.max(m,.40+(l-.40)*Math.pow(1-e,.85));}return m*(.96+.05*Math.cos(q*37));},ribs=(d,w)=>{let k=1;for(const at of [0,.92,-.92,1.85,-1.85])k+=.28*Math.max(0,1-Math.abs(w-at)*d*22);return k;};
    const kinds=[{len:.215,twigs:11,each:11,size:.0125,shape:null,c:[.235,.325,.120],wood:[.21,.165,.125]},{len:.21,twigs:7,each:7,size:.0165,shape:fan,veins:fine,c:[.285,.365,.120],wood:[.30,.26,.21]},{len:.20,twigs:6,each:5,size:.031,shape:lobes,veins:ribs,c:[.245,.330,.125],wood:[.31,.28,.22]},{len:.20,twigs:12,each:12,size:.0088,shape:null,c:[.175,.265,.095],wood:[.22,.18,.13]}];
    const light=[1,.92,.66,1.02],much=[1,.86,1.35,.55];
    for(let row=0;row<4;row++)for(let col=0;col<4;col++){
      if(row===3&&col===3)continue;const k=kinds[row],x0=col*.25+.125,y0=row*.25+.004,put=[];
      const inside=(x,y,m)=>x>col*.25+m&&x<col*.25+.25-m&&y>row*.25+m*.5&&y<row*.25+.25-m;
      const bend=.05*(r()-.5),at=t=>[x0+bend*Math.sin(t*2.6),y0+k.len*1.08*t];
      const leaf=(x,y,a,z)=>{const l=k.size*(.72+.5*r());if(inside(x,y,l*1.15))put.push([z+r()*.35,x,y,a+(r()-.5)*.9,l]);};
      const twig=(x,y,a,l,z)=>{for(let q=0;q<9&&!inside(x+Math.cos(a)*l,y+Math.sin(a)*l,.008);q++)l*=.85;const nx=x+Math.cos(a)*l,ny=y+Math.sin(a)*l;p.line(x,y,nx,ny,.0013,.0006,k.wood);const n=Math.max(2,Math.round(k.each*much[col]*(.5+l*6)));
        for(let i=1;i<=n;i++){const t=i/n,s=i%2?1:-1;leaf(x+(nx-x)*t+Math.cos(a+s*1.1)*k.size*.55,y+(ny-y)*t+Math.sin(a+s*1.1)*k.size*.55,a+s*(i===n?.1:.85),z);}};
      for(let i=0;i<14;i++){const a=at(i/14),b=at((i+1)/14);p.line(a[0],a[1],b[0],b[1],.0024*(1.08-i/14),.0024*(1.08-(i+1)/14),k.wood);}
      for(let i=0;i<k.twigs;i++){const t=.14+.86*i/(k.twigs-1),s=i%2?1:-1,b=at(Math.min(1,t)),wide=.112*Math.pow(Math.sin(Math.PI*(.20+.68*t)),.8)*(.8+.35*r());twig(b[0],b[1],Math.PI/2+s*(1.08-.45*t+.2*(r()-.5)),wide,r());if(col!==3&&r()<.55)twig(b[0],b[1],Math.PI/2-s*(.95-.4*t),wide*.62,r()*.6);}
      twig(...at(.9),Math.PI/2+.15*(r()-.5),.028,1);
      put.sort((a,b)=>a[0]-b[0]);
      put.forEach(([z,x,y,a,l],i)=>{const g=light[col]*(.62+.42*i/put.length)*(.84+.32*r()),old=r()<(col===3?.30:.025)?1:0,warm=.92+.18*r(),c=[k.c[0]*g*warm*(1+.75*old),k.c[1]*g*(1+.18*old),k.c[2]*g*(1-.15*old)];
        if(k.shape)p.shape(x,y,a,l,.72+.28*r(),k.shape,pick(),c,k.veins);else p.stamp(x,y,a,l,.55+.45*r(),pick(),c);});
    }
    for(let y=0;y<p.H/4;y++)for(let x=0;x<p.W/4;x++){const u=x/p.W*4,v=y/p.H*4,g=.55+.9*(fbm(u,v,26,5,4,41)-.5)+.35*(fbm(u,v,4,4,3,43)-.5);p.dot(p.W*.75+x,p.H*.75+y,[.27*g+.05,.235*g+.045,.19*g+.04]);}
    p.save("Sprays");},
  // 60 m of far forest edge, 15 m high.
  TreeLine(){
    const p=new Canvas(2048,512,[.16,.20,.10]),r=randoms(33);p.wide=true;
    for(let i=0;i<78;i++){const z=i/78,x=r(),fir=r()<.45,top=(fir?.62:.52)+.34*r()*(1-.35*z)-.16*z,k=(.62+.45*z)*(.85+.3*r());
      p.line(x,0,x,top*.7,.0016,.0008,[.17,.135,.10]);
      for(let j=0;j<420;j++){let t=r(),w,y;
        if(fir){t=1-Math.sqrt(1-t)*.98;y=.06+(top-.06)*t;w=.021*(1.04-t);}else{const a=r()*6.283,d=Math.sqrt(r()),lump=.78+.22*Math.sin(3*a+i*2.1)+.10*Math.sin(7*a+i);y=top*.62+top*.38*d*lump*Math.sin(a);w=Math.abs(.036*d*lump*Math.cos(a));t=(y-top*.24)/(top*.76);}
        const o=(r()*2-1)*w,g=k*(.62+.5*t)*(.8+.4*r());p.leaf(x+o,y,r()*6.283,.0035+.002*r(),.0026,fir?[.145*g,.20*g,.095*g]:[.23*g,.285*g,.11*g]);}}
    // Undergrowth closes the bottom.
    for(let i=0;i<9000;i++){const y=.13*Math.pow(r(),1.4),g=.55+.4*r();p.leaf(r(),y,r()*6.283,.004,.003,[.18*g,.225*g,.095*g]);}
    p.save("TreeLine");},
  // Blades: colour changes across, root to tip going up.
  // The last tenth holds the flowers: violet, white and yellow, pale at the edge and darker in the middle.
  Blade(){color("Blade",128,64,(u,v)=>{if(u>.91){const c=u<.94?[.62,.46,.78]:u<.97?[.90,.89,.84]:[.90,.74,.16],k=.62+.42*v;return c.map(a=>a*k);}if(u>.86)return mix3([.52,.43,.26],[.74,.66,.45],v);const c=mix3([.22,.30,.10],[.50,.47,.24],smooth(.55,1,u)),k=(.45+.75*v)*(.85+.3*hash(Math.floor(u*64),1,2));return mix3([c[0]*k,c[1]*k,c[2]*k],[.50*k,.50*k,.26*k],.25*v);});},
  Rock(){color("Rock",512,512,(u,v)=>{const f=fbm(u,v,5,5,6,4),e=smooth(0,.05,Math.abs(2*fbm(u,v,4,4,4,8)-1)),moss=smooth(.55,.7,fbm(u,v,7,7,4,19));let g=(.36+.32*f)*(.75+.25*e);return mix3([g,g*.98,g*.93],[.27,.30,.15],.55*moss);});},
  // Worn paint for lines and barriers, tinted by the material: thin where wheels go, broken in small flakes.
  Paint(){color("Paint",1024,1024,(u,v)=>{const f=fbm(u,v,8,8,6,3),thin=smooth(.52,.72,fbm(u,v,5,5,4,24)),flake=smooth(.60-.10*thin,.66-.08*thin,fbm(u,v,250,250,2,12)),d=fbm(u,v,30,4,3,25);let g=.92+.16*(f-.5)-.12*smooth(.5,.8,d)-.10*thin;g=mix(g,.40,.7*flake*(.15+.85*thin));return [g,g*.995,g*.98];});},
  // What years of traffic leave on a lane, 28 m of it: tyre tracks, drops of oil, cracks from hair lines to nets,
  // dust at the sides; and on the right half mended places with tar in the seams as well.
  Wear(){color("Wear",2048,4096,(u,v)=>{
    const mended=u>=.5,x=(u%.5)*2*3.5-1.75,y=v*28,s=mended?50:0,long=fbm(u,v,8,5,4,131+s),fine=fbm(u,v,120,300,3,133+s),wander=.10*(noise(.5,v,1,5,137+s)-.5);
    let ink=[.075,.075,.078],a=0;const lay=(k,c)=>{if(k>a){a=k;ink=c;}};
    for(const c of [-.78,.78]){const d=Math.abs(x+wander-c)/.38;if(d<1)a=Math.max(a,.27*(1-d*d)*(.30+.95*long)*(.65+.7*fine));}
    const mid=Math.max(0,1-Math.abs(x+wander)/.42);a=Math.max(a,.32*mid*smooth(.25,.7,fbm(u,v,8,14,4,139+s))*(.6+.8*fine));
    const c=cells(u,v,16,64,141+s);if(c[2]>.80&&Math.abs(x)<.6)a=Math.max(a,.46*(1-smooth(.10,.32,c[0]+.15*fine)));
    // One long smear of oil, thin at its ends.
    {const e=Math.hypot((x-.12+.25*(long-.5))/.34,(y-21.5)/1.5);if(e<1)a=Math.max(a,.40*(1-e*e)*smooth(.3,.62,fbm(u,v,60,90,3,145+s)));}
    // Dust gathers where no wheel goes.
    const edge=smooth(1.20,1.7,Math.abs(x));if(edge>0&&a<.24)lay(.20*edge*(.3+1.1*long),[.44,.42,.375]);
    // Cracks: the borders of big and of small stones, bent, here and there only.
    const bu=u+.020*(fbm(u,v,20,60,3,171+s)-.5),bv=v+.0055*(fbm(u,v,20,60,3,172+s)-.5);
    const crack=(nx,ny,q,wide,zone,k)=>{if(zone<=0)return;const e=cells(bu,bv,nx,ny,q),gap=(e[1]-e[0])*7/nx;if(gap<wide)lay(k*Math.min(1,zone)*(1-smooth(wide*.35,wide,gap)),[.055,.053,.05]);};
    crack(4,14,173+s,.016,smooth(.50,.60,fbm(u,v,6,9,3,174+s)),.72);
    crack(12,46,175+s,.010,smooth(.56,.66,fbm(u,v,7,12,3,176+s)),.62);
    crack(56,224,177+s,.0085,smooth(.60,.70,fbm(u,v,8,11,3,178+s))*smooth(.75,.3,Math.abs(Math.abs(x)-.78)),.60);
    if(mended){
      // Mended places: cut out roughly, another mix, sealed around.
      const rag=.05*(fbm(u,v,60,240,3,181)-.5)+.02*(fine-.5);
      for(const [x0,x1,y0,y1,k,tone] of [[-1.55,-.15,3.2,7.9,.46,.085],[-.4,1.5,16.5,18.3,.40,.10],[.25,.95,20,27,.32,.30]]){const e=Math.min(x-x0,x1-x,y-y0,y1-y)+rag;
        if(e>0){const g=tone*(.8+.4*fine);a=k*smooth(0,.012,e)*(.80+.4*fine);ink=[g,g,g*1.03];}const seam=Math.abs(e+.004);if(seam<.022&&e>-.03)lay(.74*(1-smooth(.008,.022,seam))*smooth(.30,.42,long),[.045,.045,.048]);}
      // Tar poured along cracks: a narrow band with ragged sides that follows the crack, and branches.
      for(const [at,from,to,seed,lean] of [[-1.0,9,15.5,151,.02],[.55,1,13,157,-.03],[1.30,11,25,163,.0],[-.75,11.6,13.1,165,.62],[.42,5.2,6.6,167,-.7]])if(y>from&&y<to){
        const w=at+lean*(y-from)+.22*(noise(.5,v,1,20,seed)-.5)+.12*(noise(.5,v,1,110,seed+1)-.5)+.05*(noise(.5,v,1,420,seed+2)-.5),wide=.010+.014*noise(.5,v,1,160,seed+3),d=Math.abs(x-w)+.006*(fine-.5),g=smooth(from,from+.3,y)*smooth(to,to-.3,y);
        if(d<wide)lay(.80*g*(1-smooth(wide*.65,wide,d)),[.048,.048,.051]);}
    }
    return [...ink,clamp(a)];});},
  // Tyre rubber left by landing aircraft: 9 m across, 60 m along.
  Rubber(){color("Rubber",1024,1024,(u,v)=>{
    let a=0;for(let i=0;i<26;i++){const x=.12+.76*hash(i,1,5),w=.006+.016*hash(i,2,5),from=hash(i,3,5)*.7,l=.18+.5*hash(i,4,5),d=Math.abs(u-x)/w;if(d<1&&v>from&&v<from+l){const t=(v-from)/l;a=1-(1-a)*(1-.5*hash(i,5,5)*(1-d*d)*smooth(0,.12,t)*smooth(1,.4,t));}}
    a*=.55+.45*fbm(u,v,90,12,3,7);return [.10,.10,.105,clamp(a)*smooth(0,.05,v)*smooth(1,.95,v)];});},
  // Fronts of houses: four windows on four floors, 12.8 by 13.2 m. Each one comes
  // with its relief, its metal and shine, and its windows lit at night.
  Office(){front("Office",{wall:[.60,.58,.54],x0:.16,x1:3.04,y0:.95,y1:2.85,bars:3,glass:[.24,.31,.36],band:1,lit:.42});},
  Brick(){front("Brick",{wall:[.47,.24,.17],x0:.75,x1:2.45,y0:.9,y1:2.55,bars:2,glass:[.13,.16,.17],brick:1,sill:1,lit:.38});},
  BrickDetail(){photoDetail("BrickDetail","Bricks105",.45,{even:9,contrast:1.2,shine:.5});},
  Tile(){front("Tile",{wall:[.72,.70,.65],x0:.5,x1:2.7,y0:.85,y1:2.6,bars:2,glass:[.23,.29,.34],tile:1,sill:1,lit:.4});},
  Glass(){front("Glass",{wall:[.20,.23,.26],x0:.05,x1:3.15,y0:.06,y1:3.24,bars:2,glass:[.36,.45,.51],spandrel:1,lit:.35});},
  Apartment(){front("Apartment",{wall:[.80,.78,.72],x0:.22,x1:2.98,y0:.42,y1:2.82,bars:3,glass:[.25,.31,.35],rail:1,lit:.5});},
  // 2 m of pavement in small interlocking blocks.
  Pavers(){
    const n=1024,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,X=u*20,Y=v*20,i=Math.floor(X),j=Math.floor(Y),k=wrap(i-j,4);
      // Herringbone of 20 by 10 cm.
      let bx,by,fx,fy;if(k===0||k===1){bx=i-k;by=j;fx=(X-bx)/2;fy=Y-j;}else{by=j-(3-k);bx=i;fx=(Y-by)/2;fy=X-i;}
      const tone=hash(wrap(bx,20),wrap(by,20),k<2?1:2),e=Math.min(Math.min(fx,1-fx)*2,Math.min(fy,1-fy)),joint=smooth(.03,.10,e);
      const f=fbm(u,v,9,9,5,3),grit=hash(x,y,5),stain=smooth(.60,.78,fbm(u,v,4,4,4,31));
      const c=tone<.24?[.44,.36,.325]:tone<.5?[.445,.435,.42]:[.50,.49,.47],g=(.80+.28*(f-.5)+.16*(grit-.5)+.14*(tone-.5))*(.42+.58*joint)*(1-.2*stain);
      m.set([c[0]*g,c[1]*g,c[2]*g,.005*joint+.0006*grit+.0012*tone,.28],(y*n+x)*5);
    }
    relief("Pavers",n,n,2,2,m);
  },
  // Yellow blocks of 30 cm with studs for those who cannot see, worn bare on top; 60 cm.
  Tactile(){
    const n=512,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,X=u*12,Y=v*12,fx=X%1-.5,fy=Y%1-.5,d=Math.hypot(fx,fy),stud=1-smooth(.24,.36,d),e=Math.min(u*2%1,1-u*2%1,v*2%1,1-v*2%1)*30,joint=smooth(.15,.5,e);
      const f=fbm(u,v,5,5,5,61),grit=hash(x,y,62),worn=smooth(.42,.66,fbm(u,v,7,7,4,63))*(.35+.65*stud),dirt=smooth(.30,.42,d)*(.25+.5*smooth(.4,.7,f)),tone=hash(Math.floor(u*2),Math.floor(v*2),64);
      let c=mix3([.66,.49,.13],[.56,.53,.45],.55*worn);const g=(.86+.22*(f-.5)+.14*(grit-.5)+.10*(tone-.5))*(1-.42*dirt)*(.45+.55*joint);
      m.set([c[0]*g,c[1]*g,c[2]*g,.004*stud+.004*joint+.0003*grit,.26],(y*n+x)*5);}
    relief("Tactile",n,n,.6,.6,m);},
  // Boards of 12 cm, 1.2 m of them, stained and greyed.
  Wood(){
    const n=512,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,k=Math.floor(v*10),fy=v*10%1,joint=smooth(.02,.07,Math.min(fy,1-fy)),tone=hash(k,3,71),ring=fbm(u,v,4,90,4,72+k),line=fbm(u,v,3,160,3,79);
      const grey=smooth(.45,.7,fbm(u,v,5,12,4,73)),g=(.72+.42*(ring-.5)+.30*(line-.5)+.24*(tone-.5))*(.35+.65*joint);const c=mix3([.50,.34,.21],[.44,.40,.35],.5*grey);
      m.set([c[0]*g*1.25,c[1]*g*1.25,c[2]*g*1.25,.003*joint+.0008*line,.32],(y*n+x)*5);}
    relief("Wood",n,n,1.2,1.2,m);},
  // Half a metre of walnut veneer for the cabin: long bent rings, fine lines and open pores.
  Veneer(){
    const n=1024,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,bend=fbm(u,v,2,5,4,61),phase=(v*22+7*bend)%1,ring=smooth(0,.75,phase)*(1-smooth(.90,1,phase)),line=fbm(u,v,3,170,3,63),pore=smooth(.60,.74,fbm(u,v,26,420,2,65)),cloud=fbm(u,v,3,4,3,67);
      const g=(.90-.26*ring+.34*(line-.5)+.36*(cloud-.5))*(1-.30*pore),c=mix3([.66,.60,.55],[.62,.62,.62],ring*.6);
      m.set([c[0]*g,c[1]*g,c[2]*g,-.00006*pore+.00001*line,.5],(y*n+x)*5);}
    relief("Veneer",n,n,.5,.5,m);},
  // 1 by 2 m of old stones with moss between, for the paths of the parks, from a photograph.
  Cobbles(){const p=photo("PavingStones138");color("Cobbles",p.w,p.h,(u,v)=>{const c=p.get(Math.floor(u*p.w),Math.floor(v*p.h)),g=c[0]*.3+c[1]*.59+c[2]*.11,moss=smooth(.03,.16,c[1]-c[2]);return c.map(a=>mix(a,g,.35+.3*moss)*(.66-.10*moss));});photoNormal("CobblesNormal","PavingStones138");},
  // Leather, 25 cm of it: pebbles with creases between.
  Leather(){
    const n=1024,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){const u=(x+.5)/n,v=(y+.5)/n,c=cells(u,v,180,180,41),e=smooth(.02,.30,c[1]-c[0]),f=fbm(u,v,6,6,4,43),g=(.86+.14*e)*(.94+.12*f);m.set([g*.66,g*.66,g*.66,.00007*e+.00008*f,.4],(y*n+x)*5);}
    relief("Leather",n,n,.25,.25,m);},
  // A metre of a seat, from the middle of the car outwards: pleats between two sewn seams.
  SeatPleats(){
    const n=2048,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,c=cells(u,v,640,640,41),e=smooth(.02,.30,c[1]-c[0]),f=fbm(u,v,20,20,4,43);let h=.00007*e+.0002*f,g=(.86+.14*e)*(.94+.12*f),k=[g,g,g];
      const a=.245,b=.455,wide=.035;
      if(u>a&&u<b){const t=((u-a)/wide)%1,d=Math.min(t,1-t)*wide;h+=.0032*(1-Math.pow(1-clamp(d/(wide*.5)),2.4));const crease=1-smooth(.0005,.004,d);k=k.map(q=>q*(1-.38*crease));
        // Small holes in the middle of each pleat.
        const hx=((u-a)/.0056)%1-.5,hy=(v/.0056)%1-.5,hole=1-smooth(.12,.24,Math.hypot(hx,hy));if(d>.006){h-=.0008*hole;k=k.map(q=>q*(1-.55*hole));}}
      for(const [at,side] of [[a,-1],[b,1]]){const d=Math.abs(u-at);h-=.0022*(1-smooth(.0008,.0030,d));k=k.map(q=>q*(1-.5*(1-smooth(.0004,.0022,d))));
        const w=(u-at)*side-.0065;if(Math.abs(w)<.0013&&(v/.0078)%1<.66){const r=1-Math.abs(w)/.0013;h+=.0007*r;k=[1.5,1.45,1.3].map(q=>q*(.8+.2*r));}}
      m.set([k[0]*.66,k[1]*.66,k[2]*.66,h,.4],(y*n+x)*5);}
    relief("SeatPleats",n,n,1,1,m);},
  // Striped cloth, four colours above each other.
  Awning(){const c=[[.62,.10,.09],[.08,.32,.18],[.10,.20,.42],[.55,.32,.06]];color("Awning",256,256,(u,v)=>{const k=c[Math.min(3,Math.floor(v*4))],w=.92+.12*noise(u,v,64,64,3);return (u*2%1<.5?k:[.86,.84,.78]).map(x=>x*w);});},
  // 24 m of trodden sand on a playground.
  Sand(){color("Sand",1024,1024,(u,v)=>{
    const big=fbm(u,v,3,3,4,111),mid=fbm(u,v,16,16,4,112),grit=hash(Math.floor(u*1024),Math.floor(v*1024),113),foot=cells(u,v,60,60,115);
    let c=mix3([.56,.46,.335],[.655,.555,.415],smooth(.3,.7,big));c=mix3(c,[.47,.39,.29],.45*smooth(.58,.76,mid));
    const k=.90+.12*mid+.09*(grit-.5)-.07*(1-smooth(.12,.3,foot[0]))*smooth(.4,.6,fbm(u,v,8,8,2,117));return [c[0]*k,c[1]*k,c[2]*k];});},
  // 64 m of a wood seen from above: crowns of several kinds, gaps between them in the dark.
  Forest(){
    const crown=(u,v)=>{const w=.006*(fbm(u,v,30,30,2,95)-.5),c=cells(u+w,v-w,19,19,91),d=cells(u,v,34,34,97),a=1-smooth(.1,.75,c[0]),b=1-smooth(.1,.7,d[0]),leaf=fbm(u,v,130,130,3,99);
      const big=a*(.75+.5*c[2]),low=.62*b;return big>low?[big,c[2],leaf]:[low,d[2],leaf];};
    color("Forest",1024,1024,(u,v)=>{
      const [h,id,leaf]=crown(u,v),big=fbm(u,v,3,3,3,101);let c=id<.3?[.125,.190,.100]:id<.62?[.170,.240,.110]:id<.9?[.205,.265,.120]:[.245,.275,.130];
      c=mix3(c,[.180,.240,.110],.35*smooth(.35,.65,big));const k=(.52+.54*smooth(.02,.9,h))*(.62+.76*leaf);return [c[0]*k,c[1]*k,c[2]*k];});
    detail("ForestNormal",1024,64,(u,v)=>{const [h,,leaf]=crown(u,v);return [1.9*h+.9*leaf,0,0];},true);},
  // 6 by 6 m of a wall of dressed granite: courses of 60 cm, blocks of different length and tone, worn edges, stains that run down.
  Ashlar(){
    const n=2048,rows=10,m=new Float32Array(n*n*5),cuts=[];for(let r=0;r<rows;r++){const list=[0];let at=0;while(at<1){at+=.13+.12*hash(list.length,r,301);if(at>.91)break;list.push(at);}list.push(1);cuts.push({list,slip:hash(r,5,302)});}
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,r=Math.floor(v*rows),c=cuts[r],s=(u+c.slip)%1;let k=0;while(s>=c.list[k+1])k++;
      const a=(s-c.list[k])*6,b=(c.list[k+1]-s)*6,g=(v*rows-r)*.6,d=Math.min(a,b,g,.6-g)+.006*(fbm(u,v,60,60,3,303)-.5),id=hash(k,r,304),id2=hash(k,r,305);
      const joint=1-smooth(.004,.011,d),round=smooth(.006,.045,d),rough=fbm(u,v,150,150,3,306),pit=hash(x,y,307),big=fbm(u,v,4,4,4,308),run=fbm(u,v,70,3,4,309),mica=pit>.955?.14:pit<.05?-.16:0;
      let t=(.60+.13*(id-.5))*(.93+.16*(rough-.5)+.18*(big-.5))+mica*.55;t*=1-.20*smooth(.52,.78,run)*smooth(.35,.7,big);const warm=.5+.5*id2;let q=[t*(1.0+.035*warm),t*(.985+.01*warm),t*(.945-.03*warm)];q=mix3(q,[.17,.165,.15],.85*joint);
      m.set([q[0],q[1],q[2],.018*round+.0035*rough*(1-joint)-.010*joint+.004*(id-.5),.2],(y*n+x)*5);}
    relief("Ashlar",n,n,6,6,m);},
  // 1.2 by 1.2 m of a tiled roof: four rolls between wide troughs, laid in rows of 30 cm that overlap.
  Giwa(){
    const n=1024,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,i=Math.floor(u*4),X=(u*4-i)*.3-.15,roll=Math.abs(X)<.07,rowAt=roll?v*4+.5:v*4,j=Math.floor(rowAt)%4,f=rowAt-Math.floor(rowAt),id=hash(roll?i*2+1:Math.floor(u*4+.5)%4*2,j,321);
      let h=roll?.02+Math.sqrt(Math.max(0,.0049-X*X)):.012*Math.pow((Math.abs(X)-.07)/.08*-1+1,2)*-1+.012;h+=.012*(1-f);const lap=1-smooth(.0,.06,f)*1,dirt=fbm(u,v,5,5,4,322),moss=smooth(.60,.80,fbm(u,v,9,9,3,323))*(roll?.3:1),edge=roll?1-smooth(.060,.070,Math.abs(X)):smooth(.070,.082,Math.abs(X));
      let g=(.275+.09*(id-.5)+.08*(dirt-.5)+.04*(hash(x,y,324)-.5))*(.55+.45*edge)*(1-.45*lap*(f<.05?1:0));let c=[g*.97,g,g*1.05];c=mix3(c,[.20,.215,.15],.35*moss);m.set([c[0],c[1],c[2],h,.3],(y*n+x)*5);}
    relief("Giwa",n,n,1.2,1.2,m);},
  // 4.8 by 4.8 m of a paved square: slabs of 60 by 30 cm in three greys, now and then a dark row.
  Plaza(){
    const n=2048,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,j=Math.floor(v*16),s=(u*8+(j%2)*.5)%8,i=Math.floor(s),a=(s-i)*.6,b=(v*16-j)*.3,d=Math.min(a,.6-a,b,.3-b),id=hash(i,j,331),dark=j%8===0,joint=1-smooth(.0025,.0055,d),grit=hash(x,y,332),big=fbm(u,v,4,4,4,333),fine=fbm(u,v,200,200,2,334),spot=smooth(.55,.85,fbm(u,v,30,30,3,335));
      let g=(dark?.30:id<.25?.47:id<.6?.56:.62)*(.94+.10*(big-.5)+.10*(fine-.5))+.07*(grit-.5);g*=1-.10*spot;let c=[g*1.01,g,g*.965];c=mix3(c,[.20,.195,.18],.8*joint);m.set([c[0],c[1],c[2],.0035*(1-joint)+.0009*fine+.0008*(id-.5),.25],(y*n+x)*5);}
    relief("Plaza",n,n,4.8,4.8,m);},
  // 8 by 8 m of the court of a palace: rough thin slabs, no two alike, with sand and grass between them.
  Court(){
    const n=2048,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,wx=.006*(fbm(u,v,14,14,3,341)-.5),wy=.006*(fbm(u,v,14,14,3,342)-.5),c=cells(u+wx,v+wy,9,15,343),d=(c[1]-c[0])*.5,joint=1-smooth(.02,.055,d),rough=fbm(u,v,60,60,4,344),big=fbm(u,v,5,5,4,345),grit=hash(x,y,346),grass=smooth(.50,.66,fbm(u,v,12,12,3,347));
      const g=(.60+.13*(c[2]-.5))*(.90+.24*(rough-.5)+.14*(big-.5))+.05*(grit-.5);let q=[g*1.02,g*.98,g*.90];q=mix3(q,mix3([.42,.35,.25],[.20,.25,.11],grass),joint*(.85+.15*grit));m.set([q[0],q[1],q[2],.030*smooth(.02,.12,d)+.012*rough+.006*(c[2]-.5),.2],(y*n+x)*5);}
    relief("Court",n,n,8,8,m);},
  // Water on the road as HDRP/Lit reads it: metal, light, share of the fine grain, smoothness.
  PuddleMask(){color("PuddleMask",1024,1024,(u,v)=>{const f=fbm(u,v,5,5,5,71),w=smooth(.545,.60,f),damp=fbm(u,v,14,14,3,75);return [0,1,1-w,mix(.60+.16*damp,.96,w)];});},
  // The same for the ruts of the dirt road, and for the gutter: water stands at the kerb, u = 0.
  // Research/GroundWater.cs has these formulas too; the check ground-water compares them.
  DirtPuddleMask(){color("DirtPuddleMask",512,1024,(u,v)=>{
    const x=(u-.5)*9.2,d=Math.abs(x+.35*(noise(.5,v,1,3,5)-.5)),rut=Math.max(0,1-Math.abs(d-1.15)/.62);
    const w=smooth(.50,.60,fbm(u,v,3,8,4,141))*smooth(.15,.55,rut),damp=fbm(u,v,14,28,3,75);return [0,1,1-w,mix(.34+.18*damp,.95,w)];});},
  GutterMask(){color("GutterMask",64,1024,(u,v)=>{const w=1-u,damp=fbm(u,v,2,40,3,79);return [0,1,1-w,mix(.62+.14*damp,.96,smooth(0,.5,w))];});},
  // 25 cm of cast concrete across, 8 m along, in pieces of one metre; dirt lies where the water runs.
  Gutter(){color("Gutter",128,2048,(u,v)=>{
    const m=v*8,joint=Math.abs(((m+.5)%1)-.5),tone=hash(Math.floor(m)%8,3,151)-.5,f=fbm(u,v,4,128,4,152),big=fbm(u,v,1,9,4,153),grit=hash(Math.floor(u*128),Math.floor(v*2048),154);
    let g=.50+.07*tone+.12*(f-.5)+.05*(grit-.5);g=mix(g,.30+.06*f,.75*smooth(.95,.0,u)*smooth(.32,.62,big+.25*(1-u)));g=mix(g,.17,1-smooth(.004,.011,joint));
    return [g*1.01,g*.99,g*.94];});},
};
for(const name of process.argv.length>3?process.argv.slice(3):Object.keys(all)){const t=Date.now();all[name]();console.log(name,((Date.now()-t)/1000).toFixed(1)+" s");}
