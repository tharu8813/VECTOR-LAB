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
};
for(const name of process.argv.length>3?process.argv.slice(3):Object.keys(all)){const t=Date.now();all[name]();console.log(name,((Date.now()-t)/1000).toFixed(1)+" s");}
