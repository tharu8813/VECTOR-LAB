// Pictures for the ground, buildings and trees: node surfaces.cjs <folder> [name...]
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
  const n=1024,m=new Float32Array(n*n*5),mask=new Float32Array(n*n*4),night=new Float32Array(n*n*4);
  for(let y=0;y<n;y++)for(let x=0;x<n;x++){
    const u=(x+.5)/n,v=(y+.5)/n,i=Math.floor(u*4),j=Math.floor(v*4),X=(u*4-i)*3.2,Y=(v*4-j)*3.3,q=y*n+x;
    const dirt=fbm(u,v,5,5,5,11),run=fbm(u,v,60,4,3,23),grit=hash(x,y,9),id=hash(i,j,o.wall[0]*1000|0),id2=hash(i,j,77);
    let c=o.wall.map(k=>k*(.90+.22*(dirt-.5)+.10*(run-.5)+.05*(grit-.5))),h=0,shine=.25,metal=0,light=[0,0,0],ao=1;
    if(o.brick){const by=Y/.075,row=Math.floor(by),bx=X/.215+(row&1)*.5,col=Math.floor(bx),e=Math.min((by-row)*.075,(1-by+row)*.075,(bx-col)*.215,(1-bx+col)*.215),t=hash(wrap(col+i*15,60),row+j*44,3),k=smooth(.003,.009,e);
      c=mix3([.50,.47,.43],o.wall.map(a=>a*(.72+.55*t)*(.9+.2*(grit-.5))),k);h=.006*k;}
    if(o.tile){const e=Math.min(Math.abs(((X/.64)%1)-.5),1)*0+Math.min((X/.64%1)*.64,(1-X/.64%1)*.64,(Y/.33%1)*.33,(1-Y/.33%1)*.33),k=smooth(.004,.010,e);c=c.map(a=>a*(.72+.28*k)*(.95+.1*hash(Math.floor(X/.64)+i*5,Math.floor(Y/.33)+j*10,4)));h=.004*k;shine=.42;}
    const inX=X>o.x0&&X<o.x1,inY=Y>o.y0&&Y<o.y1;
    if(o.band&&!inY){c=c.map(a=>a*.97);const e=Math.min((X/1.6%1)*1.6,(1-X/1.6%1)*1.6);h=.01*smooth(.008,.016,e);c=c.map(a=>a*(.8+.2*smooth(.006,.014,e)));}
    if(o.sill&&X>o.x0-.1&&X<o.x1+.1&&Y>o.y0-.1&&Y<=o.y0){c=[.66,.64,.60].map(a=>a*(.9+.2*dirt));h=.05;}
    if(inX&&inY){
      const w=(o.x1-o.x0)/o.bars,part=Math.floor((X-o.x0)/w),fx=(X-o.x0)-part*w,frame=.045,edge=Math.min(fx,w-fx,Y-o.y0,o.y1-Y);
      const cross=o.spandrel?Math.abs(Y-.95):Math.abs(Y-(o.y0+(o.y1-o.y0)*.28));
      const deep=-.10;ao=.55+.45*smooth(0,.35,Math.min(o.y1-Y,X-o.x0,o.x1-X));
      if(edge<frame||(o.spandrel||o.rail)&&cross<.03){c=o.brick?[.80,.79,.75]:[.24,.25,.26];h=deep+.05;shine=.55;metal=o.brick?0:.6;ao=mix(ao,1,.5);}
      else if(o.spandrel&&Y<.95){c=[.16,.21,.24];h=deep+.02;shine=.82;metal=.2;}
      else{
        const curtain=id2<.45&&Y>o.y1-(o.y1-o.y0)*(.35+.6*hash(i*4+part,j,8)),blind=.86+.14*Math.sin(Y*90);
        c=curtain?mix3(o.glass,[.52,.49,.43].map(a=>a*blind),.55):o.glass.map(a=>a*(.8+.5*(Y-o.y0)/(o.y1-o.y0)));h=deep;shine=.93;
        const on=id<o.lit,warm=hash(i,j,5)<.6?[1,.74,.42]:[.86,.93,1];
        if(on){const k=(curtain?.5*blind:.55+.45*smooth(o.y0,o.y1,Y))*(.7+.4*hash(i,j,6))*(.88+.12*noise(u,v,40,40,2));light=warm.map(a=>a*k);
          if(!curtain&&Y<o.y0+.8&&noise(u,v,36,12,14)>.55)light=light.map(a=>a*.45);}
      }
      if(o.rail&&Y<o.y0+.95&&Y>o.y0+.05){const bar=Math.abs((X/.16%1)-.5)*.16;if(bar<.012||Y>o.y0+.90){c=[.60,.61,.61];h=-.01;shine=.5;metal=.4;light=[0,0,0];}}
    }
    m.set([c[0]*mix(1,ao,.35),c[1]*mix(1,ao,.35),c[2]*mix(1,ao,.35),h,shine],q*5);mask.set([metal,ao,1,shine],q*4);night.set([...light,1],q*4);
  }
  relief(name,n,n,12.8,13.2,m);save(name+"Mask",n,n,mask);save(name+"Lights",n,n,night);
}
const all={
  // 24 m of worn runway: paving lanes, patches, tar lines and stains.
  Asphalt(){color("Asphalt",2048,2048,(u,v)=>{
    const wear=fbm(u,v,3,3,5,1),blotch=fbm(u,v,14,14,4,50),grit=hash(Math.floor(u*2048),Math.floor(v*2048),7);
    let g=.37+.10*(wear-.5)+.07*(blotch-.5)+.05*(grit-.5);
    const lane=Math.abs(((u*4)%1)-.5)*6;// metres from the middle of a 6 m paving lane
    g-=.022*smooth(2.5,2.95,lane);
    const tone=hash(Math.floor(u*4),0,3)-.5;g+=.03*tone;
    const w=.03*(fbm(u,v,10,10,3,90)-.5),c=cells(u+w,v+w,5,5,21),edge=c[1]-c[0];
    const cracked=smooth(.58,.68,fbm(u,v,4,4,2,33));
    let tar=(1-smooth(.006,.014,edge))*cracked;
    const seam=Math.abs(lane-3)*1;tar=Math.max(tar,(1-smooth(.02,.045,seam))*smooth(.35,.5,noise(u,v,4,9,61)));
    g=mix(g,.20,tar*.6);
    const oil=smooth(.74,.92,fbm(u,v,7,7,5,77));g=mix(g,g*.88,oil);
    return [g*1.0,g*.995,g*.975];});},
  // 1.5 m of stones in bitumen.
  AsphaltDetail(){detail("AsphaltDetail",1024,1.5,(u,v)=>{
    const a=cells(u,v,110,110,3),b=cells(u,v,190,190,9),s=1-smooth(.15,.6,a[0]),t=1-smooth(.15,.55,b[0]);
    const h=Math.max(s*(.55+.45*a[2]),t*.55*b[2]),pit=smooth(.62,.75,fbm(u,v,24,24,3,5));
    return [h*.0026-.0016*pit,.42+.20*h*(.4+a[2])-.10*pit+.05*(noise(u,v,60,60,2)-.5),.5+.10*h-.1*pit];});},
  // 12 m of cast slabs, 6 m each.
  Concrete(){color("Concrete",1024,1024,(u,v)=>{
    const cloud=fbm(u,v,4,4,6,4),fine=fbm(u,v,40,40,3,14),x=Math.abs(((u*2)%1)-.5)*6,y=Math.abs(((v*2)%1)-.5)*6;
    let g=.60+.15*(cloud-.5)+.08*(fine-.5)+.03*(hash(Math.floor(u*2),Math.floor(v*2),8)-.5);
    const joint=1-smooth(.012,.03,3-Math.max(x,y));g*=1-.45*joint;g*=1-.12*smooth(2.4,3,Math.max(x,y));
    const stain=smooth(.60,.78,fbm(u,v,6,3,4,40));g*=1-.16*stain;return [g,g*.985,g*.95];});},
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
    const k=(.80+.40*fine)*(.62+.76*tuft)*(.80+.40*leaf);return [c[0]*k,c[1]*k,c[2]*k];});},
  // 2.5 m of blades lying over each other.
  GrassDetail(){
    const n=1024,h=new Float32Array(n*n),t=new Float32Array(n*n).fill(.22),r=randoms(5);
    for(let i=0;i<26000;i++){
      let x=r()*n,y=r()*n,a=r()*6.283;const l=18+r()*44,bend=(r()-.5)*.05,z=.35+.65*i/26000,shade=.28+.50*r();
      for(let s=0;s<l;s+=.6){a+=bend*.6;x+=Math.cos(a)*.6;y+=Math.sin(a)*.6;const w=1.7*(1-s/l)+.4;
        for(let o=-w;o<=w;o+=.6){const q=wrap(Math.round(y+Math.cos(a)*o),n)*n+wrap(Math.round(x-Math.sin(a)*o),n);h[q]=z*(1-.35*Math.abs(o)/w)*Math.sin(Math.PI*(.15+.85*s/l));t[q]=shade*(1-.18*Math.abs(o)/w);}}
    }
    detail("GrassDetail",n,2.5,(u,v)=>{const q=Math.floor(v*n)*n+Math.floor(u*n);return [h[q]*.007,t[q]+.10*(noise(u,v,9,9,3)-.5),.5];});},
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
  Bark(){color("Bark",512,512,(u,v)=>{const w=u+.05*(fbm(u,v,3,5,3,8)-.5),r=Math.abs(2*fbm(w,v,18,3,4,3)-1),f=fbm(u,v,30,18,3,4);const g=(.42+.62*smooth(0,.30,r))*(.72+.5*f);return [.42*g,.345*g,.27*g];});},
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
  // A bunch of broad leaves.
  LeafClump(){
    const p=new Canvas(512,512,[.20,.27,.09]),r=randoms(21);
    for(let i=0;i<13;i++){const a=r()*6.283,l=.25+.18*r();p.line(.5,.5,.5+Math.cos(a)*l,.5+Math.sin(a)*l,.006,.002,[.24,.19,.13]);}
    for(let i=0;i<520;i++){const z=i/520,a=r()*6.283,d=.45*Math.sqrt(r())*(.80+.2*Math.sin(5*a+1)),g=(.50+.55*z)*(.85+.3*r());
      p.leaf(.5+Math.cos(a)*d,.5+Math.sin(a)*d,r()*6.283,.026+.013*r(),.014+.006*r(),[(.225+.06*r())*g,.325*g,.105*g]);}
    p.save("LeafClump");},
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
  Blade(){color("Blade",64,64,(u,v)=>{const c=mix3([.22,.30,.10],[.50,.47,.24],smooth(.55,1,u)),k=(.45+.75*v)*(.85+.3*hash(Math.floor(u*64),1,2));return mix3([c[0]*k,c[1]*k,c[2]*k],[.50*k,.50*k,.26*k],.25*v);});},
  Rock(){color("Rock",512,512,(u,v)=>{const f=fbm(u,v,5,5,6,4),e=smooth(0,.05,Math.abs(2*fbm(u,v,4,4,4,8)-1)),moss=smooth(.55,.7,fbm(u,v,7,7,4,19));let g=(.36+.32*f)*(.75+.25*e);return mix3([g,g*.98,g*.93],[.27,.30,.15],.55*moss);});},
  // Worn paint for lines and barriers, tinted by the material.
  Paint(){color("Paint",1024,1024,(u,v)=>{const f=fbm(u,v,8,8,6,3),chip=smooth(.70,.76,fbm(u,v,48,48,4,12)),d=fbm(u,v,3,3,4,24);let g=.90+.12*(f-.5)-.10*smooth(.5,.75,d);g=mix(g,.55,chip*.6);return [g,g,g];});},
  // Tyre rubber left by landing aircraft: 9 m across, 60 m along.
  Rubber(){color("Rubber",1024,1024,(u,v)=>{
    let a=0;for(let i=0;i<26;i++){const x=.12+.76*hash(i,1,5),w=.006+.016*hash(i,2,5),from=hash(i,3,5)*.7,l=.18+.5*hash(i,4,5),d=Math.abs(u-x)/w;if(d<1&&v>from&&v<from+l){const t=(v-from)/l;a=1-(1-a)*(1-.5*hash(i,5,5)*(1-d*d)*smooth(0,.12,t)*smooth(1,.4,t));}}
    a*=.55+.45*fbm(u,v,90,12,3,7);return [.10,.10,.105,clamp(a)*smooth(0,.05,v)*smooth(1,.95,v)];});},
  // Fronts of houses: four windows on four floors, 12.8 by 13.2 m. Each one comes
  // with its relief, its metal and shine, and its windows lit at night.
  Office(){front("Office",{wall:[.60,.58,.54],x0:.16,x1:3.04,y0:.95,y1:2.85,bars:3,glass:[.12,.17,.20],band:1,lit:.42});},
  Brick(){front("Brick",{wall:[.47,.24,.17],x0:.75,x1:2.45,y0:.9,y1:2.55,bars:2,glass:[.13,.16,.17],brick:1,sill:1,lit:.38});},
  Tile(){front("Tile",{wall:[.72,.70,.65],x0:.5,x1:2.7,y0:.85,y1:2.6,bars:2,glass:[.12,.16,.19],tile:1,sill:1,lit:.4});},
  Glass(){front("Glass",{wall:[.20,.23,.26],x0:.05,x1:3.15,y0:.06,y1:3.24,bars:2,glass:[.10,.19,.25],spandrel:1,lit:.35});},
  Apartment(){front("Apartment",{wall:[.80,.78,.72],x0:.22,x1:2.98,y0:.42,y1:2.82,bars:3,glass:[.15,.19,.21],rail:1,lit:.5});},
  // 2 m of pavement in small interlocking blocks.
  Pavers(){
    const n=1024,m=new Float32Array(n*n*5);
    for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const u=(x+.5)/n,v=(y+.5)/n,X=u*20,Y=v*20,i=Math.floor(X),j=Math.floor(Y),k=wrap(i-j,4);
      // Herringbone of 20 by 10 cm.
      let bx,by,fx,fy;if(k===0||k===1){bx=i-k;by=j;fx=(X-bx)/2;fy=Y-j;}else{by=j-(3-k);bx=i;fx=(Y-by)/2;fy=X-i;}
      const tone=hash(wrap(bx,20),wrap(by,20),k<2?1:2),e=Math.min(Math.min(fx,1-fx)*2,Math.min(fy,1-fy)),joint=smooth(.03,.10,e);
      const f=fbm(u,v,9,9,5,3),grit=hash(x,y,5),stain=smooth(.60,.78,fbm(u,v,4,4,4,31));
      const c=tone<.24?[.50,.37,.32]:tone<.5?[.47,.46,.44]:[.56,.545,.52],g=(.80+.28*(f-.5)+.16*(grit-.5)+.14*(tone-.5))*(.42+.58*joint)*(1-.2*stain);
      m.set([c[0]*g,c[1]*g,c[2]*g,.005*joint+.0006*grit+.0012*tone,.28],(y*n+x)*5);
    }
    relief("Pavers",n,n,2,2,m);
  },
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
  // Eight rooms seen through a shop window, 5 by 3 m each.
  Shop(){
    const W=2048,H=1024,p=new Float32Array(W*H*4),r=randoms(77);let ox=0,oy=0;
    const px=(x,y,c,a=1)=>{if(x<0||y<0||x>=512||y>=512)return;const i=((oy+y)*W+ox+x)*4;for(let k=0;k<3;k++)p[i+k]=mix(p[i+k],c[k],a);p[i+3]=1;};
    const box=(x0,y0,x1,y1,c,a=1,shade=0)=>{for(let y=Math.round(y0*512);y<Math.round(y1*512);y++)for(let x=Math.round(x0*512);x<Math.round(x1*512);x++){const k=1+shade*((y/512-y0)/(y1-y0)-.5)+.03*(hash(x,y,3)-.5);px(x,y,[c[0]*k,c[1]*k,c[2]*k],a);}};
    const disc=(cx,cy,rx,ry,c)=>{for(let y=Math.floor((cy-ry)*512);y<=(cy+ry)*512;y++)for(let x=Math.floor((cx-rx)*512);x<=(cx+rx)*512;x++){const a=(x/512-cx)/rx,b=(y/512-cy)/ry,d=a*a+b*b;if(d<1){const k=1.12-.4*d+.12*b;px(x,y,[c[0]*k,c[1]*k,c[2]*k]);}}};
    const pick=l=>l[Math.floor(r()*l.length)],bright=()=>pick([[.75,.12,.10],[.85,.55,.08],[.12,.42,.22],[.10,.25,.60],[.85,.82,.75],[.55,.18,.45],[.10,.45,.55],[.80,.35,.12]]);
    const room=(wall,floor,warm)=>{box(0,0,1,.16,floor,1,.5);box(0,.16,1,.86,wall,1,.35);box(0,.86,1,1,[wall[0]*.8,wall[1]*.8,wall[2]*.8]);
      for(let i=0;i<4;i++)box(.08+.24*i,.93,.20+.24*i,.955,warm?[1,.86,.6]:[1,1,.97]);};
    const shelf=(x0,x1,y0,y1,rows,items,draw)=>{box(x0,y0,x1,y1,[.30,.27,.24]);for(let k=0;k<rows;k++){const a=y0+(y1-y0)*k/rows,h=(y1-y0)/rows;for(let i=0;i<items;i++){const w=(x1-x0)/items;draw(x0+i*w,a+.012,w,h*.86);}box(x0,a,x1,a+.010,[.62,.58,.52]);}};
    const goods=(x,y,w,h)=>box(x+w*.08,y,x+w*.92,y+h*(.55+.4*r()),bright().map(q=>q*(.7+.4*r())),1,.3);
    const rooms=[
      ()=>{room([.82,.84,.82],[.55,.55,.53]);shelf(.02,.98,.42,.84,3,26,goods);shelf(.04,.46,.06,.40,3,14,goods);shelf(.52,.80,.06,.40,3,9,goods);},
      ()=>{room([.40,.29,.20],[.30,.20,.13],1);box(.55,.10,1,.34,[.22,.14,.09],1,.4);box(.54,.34,1,.36,[.55,.42,.30]);shelf(.58,.98,.52,.80,2,10,(x,y,w,h)=>disc(x+w/2,y+h*.3,w*.3,h*.3,[.85,.82,.76]));
        for(const x of [.12,.30,.48]){box(x-.002,.72,x+.002,.86,[.05,.05,.05]);disc(x,.70,.035,.03,[1,.82,.50]);}for(const x of [.14,.38]){box(x-.09,.21,x+.09,.225,[.60,.45,.30]);box(x-.008,.04,x+.008,.21,[.08,.08,.08]);box(x-.15,.05,x-.10,.30,[.16,.11,.08]);box(x+.10,.05,x+.15,.30,[.16,.11,.08]);}},
      ()=>{room([.72,.66,.55],[.42,.30,.20],1);shelf(.02,.98,.10,.84,6,54,(x,y,w,h)=>box(x+w*.04,y,x+w*.96,y+h*(.75+.22*r()),bright().map(q=>q*(.45+.5*r())),1,.2));box(.22,.05,.60,.22,[.38,.27,.18],1,.4);for(let i=0;i<9;i++)box(.24+.04*i,.22,.27+.04*i,.27,bright());},
      ()=>{room([.78,.66,.48],[.40,.30,.22],1);for(let i=0;i<5;i++)box(.06+.19*i,.62,.20+.19*i,.80,i%2?[.90,.86,.74]:[.62,.12,.08],1,.1);for(let i=0;i<5;i++)for(let k=0;k<4;k++)box(.075+.19*i,.65+.035*k,.12+.19*i+.06*r(),.662+.035*k,i%2?[.2,.1,.08]:[.95,.9,.8]);
        for(const x of [.16,.48,.80]){box(x-.12,.20,x+.12,.222,[.62,.44,.27]);box(x-.10,.03,x-.08,.20,[.1,.1,.1]);box(x+.08,.03,x+.10,.20,[.1,.1,.1]);disc(x-.04,.235,.028,.012,[.9,.88,.84]);disc(x+.05,.24,.032,.016,[.70,.22,.10]);}},
      ()=>{room([.80,.81,.82],[.36,.37,.40]);box(.06,.10,.62,.28,[.55,.50,.43],1,.3);box(.05,.28,.63,.30,[.80,.77,.70]);box(.14,.31,.27,.42,[.06,.07,.09]);box(.40,.31,.53,.42,[.06,.07,.09]);box(.10,.52,.50,.78,[.88,.88,.85]);for(let i=0;i<18;i++)box(.12+.06*(i%6),.55+.075*Math.floor(i/6),.165+.06*(i%6),.61+.075*Math.floor(i/6),bright().map(q=>q*.8+.1));shelf(.72,.97,.08,.80,5,12,(x,y,w,h)=>box(x+w*.1,y,x+w*.9,y+h*.9,pick([[.2,.3,.5],[.75,.75,.72],[.5,.15,.15]])));},
      ()=>{room([.86,.83,.79],[.58,.47,.36],1);for(const y of [.70,.40]){box(.05,y+.075,.62,y+.082,[.25,.25,.26]);for(let i=0;i<17;i++){const x=.07+.032*i,c=pick([[.12,.13,.17],[.80,.76,.70],[.40,.15,.16],[.22,.32,.44],[.62,.50,.36],[.30,.36,.28]]);box(x,y-.16-.03*r(),x+.026,y+.07,c,1,.3);}}
        for(const x of [.74,.89]){box(x-.005,.05,x+.005,.3,[.2,.2,.2]);const c=pick([[.16,.17,.24],[.72,.62,.50],[.42,.16,.18]]);box(x-.045,.30,x+.045,.56,c,1,.4);box(x-.05,.10,x+.05,.32,[c[0]*.6,c[1]*.6,c[2]*.6],1,.3);disc(x,.62,.026,.036,[.78,.72,.66]);}},
      ()=>{room([.70,.76,.66],[.38,.36,.32]);for(let k=0;k<3;k++)for(let i=0;i<13;i++){const x=.05+.073*i,y=.12+.17*k,c=pick([[.85,.25,.30],[.90,.65,.15],[.85,.80,.78],[.60,.25,.55],[.88,.45,.12]]);for(let q=0;q<9;q++)disc(x+.05*(r()-.5),y+.055+.055*r(),.013,.013,q%3?c:[.18,.38,.14]);box(x-.026,y-.035,x+.026,y+.045,k%2?[.45,.32,.20]:[.30,.32,.30],1,.4);}shelf(.05,.95,.62,.82,1,16,(x,y,w,h)=>{disc(x+w/2,y+h*.45,w*.42,h*.42,[.16,.36,.15]);box(x+w*.3,y,x+w*.7,y+h*.25,[.75,.70,.62]);});},
      ()=>{room([.88,.91,.92],[.62,.64,.64]);shelf(.03,.97,.44,.84,4,34,(x,y,w,h)=>box(x+w*.06,y,x+w*.94,y+h*(.6+.35*r()),pick([[.92,.93,.93],[.70,.84,.88],[.30,.55,.72],[.85,.60,.50],[.45,.70,.50]]),1,.2));box(.10,.06,.90,.30,[.86,.87,.86],1,.3);box(.09,.30,.91,.32,[.45,.60,.58]);box(.46,.13,.54,.155,[.10,.50,.25]);box(.4875,.09,.5125,.195,[.10,.50,.25]);},
    ];
    rooms.forEach((draw,k)=>{
      ox=(k%4)*512;oy=Math.floor(k/4)*512;draw();
      // Corners get darker, the frame and the door stand before them in the town.
      for(let y=0;y<512;y++)for(let x=0;x<512;x++){const u=x/512,v=y/512,d=.72+.28*smooth(0,.2,Math.min(u,1-u))*smooth(-.1,.3,v);const i=((oy+y)*W+ox+x)*4;for(let c=0;c<3;c++)p[i+c]*=d;}
    });
    save("Shop",W,H,p);
  },
  // 24 m of trodden sand on a playground.
  Sand(){color("Sand",1024,1024,(u,v)=>{
    const big=fbm(u,v,3,3,4,111),mid=fbm(u,v,16,16,4,112),grit=hash(Math.floor(u*1024),Math.floor(v*1024),113),foot=cells(u,v,60,60,115);
    let c=mix3([.56,.46,.335],[.655,.555,.415],smooth(.3,.7,big));c=mix3(c,[.47,.39,.29],.45*smooth(.58,.76,mid));
    const k=.90+.12*mid+.09*(grit-.5)-.07*(1-smooth(.12,.3,foot[0]))*smooth(.4,.6,fbm(u,v,8,8,2,117));return [c[0]*k,c[1]*k,c[2]*k];});},
  // 64 m of a wood seen from above: crowns of several kinds, gaps between them in the dark.
  Forest(){
    const crown=(u,v)=>{const w=.006*(fbm(u,v,30,30,2,95)-.5),c=cells(u+w,v-w,15,15,91),d=cells(u,v,27,27,97),a=1-smooth(.1,.75,c[0]),b=1-smooth(.1,.7,d[0]),leaf=fbm(u,v,130,130,3,99);
      const big=a*(.75+.5*c[2]),low=.62*b;return big>low?[big,c[2],leaf]:[low,d[2],leaf];};
    color("Forest",1024,1024,(u,v)=>{
      const [h,id,leaf]=crown(u,v),big=fbm(u,v,3,3,3,101);let c=id<.3?[.115,.170,.085]:id<.62?[.185,.235,.095]:id<.86?[.235,.265,.110]:[.300,.255,.110];
      c=mix3(c,[.20,.235,.10],.35*smooth(.35,.65,big));const k=(.34+.72*smooth(.02,.9,h))*(.62+.76*leaf);return [c[0]*k,c[1]*k,c[2]*k];});
    detail("ForestNormal",1024,64,(u,v)=>{const [h,,leaf]=crown(u,v);return [2.6*h+.5*leaf,0,0];},true);},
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
