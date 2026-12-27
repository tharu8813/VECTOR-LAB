// Fair weather clouds for the sky: node clouds.cjs <out.bytes> [preview.png]
// One byte of density per pixel; across is the compass direction, up is the
// elevation from the horizon (first row) to straight overhead.
const fs=require("fs"),zlib=require("zlib");
const W=2048,H=512,N=256;
let seed=20261224;const random=()=>{seed=(seed*1664525+1013904223)>>>0;return seed/4294967296;};
const grid=Float32Array.from({length:N*N},random);
const at=(x,y)=>grid[((y%N+N)%N)*N+((x%N+N)%N)];
function noise(x,y){const i=Math.floor(x),j=Math.floor(y);let u=x-i,v=y-j;u=u*u*(3-2*u);v=v*v*(3-2*v);
  return (at(i,j)*(1-u)+at(i+1,j)*u)*(1-v)+(at(i,j+1)*(1-u)+at(i+1,j+1)*u)*v;}
function fbm(x,y,octaves){let sum=0,a=.5,total=0;for(let o=0;o<octaves;o++){sum+=a*noise(x,y);total+=a;a*=.5;const t=x*1.6-y*1.2+17.3;y=x*1.2+y*1.6+9.1;x=t;}return sum/total;}
// 1 in the middle of round heads, 0 where they meet: what makes a heap of cloud look like cauliflower.
function heads(x,y){const i=Math.floor(x),j=Math.floor(y);let d=9;for(let q=-1;q<=1;q++)for(let p=-1;p<=1;p++){const a=i+p+at(i+p+31,j+q+7)-x,b=j+q+at(i+p+101,j+q+53)-y;d=Math.min(d,a*a+b*b);}return Math.max(0,1-Math.sqrt(d));}
function heaps(x,y){let sum=0,a=.5,total=0;for(let o=0;o<5;o++){sum+=a*heads(x,y);total+=a;a*=.55;const t=x*1.7-y*1.1+5.7;y=x*1.1+y*1.7+3.3;x=t;}return sum/total;}
const smooth=(a,b,x)=>{x=Math.min(1,Math.max(0,(x-a)/(b-a)));return x*x*(3-2*x);};
const out=Buffer.alloc(W*H);let mean=0;
for(let v=0;v<H;v++)for(let u=0;u<W;u++){
  const elevation=(v+.5)/H*Math.PI/2,azimuth=((u+.5)/W-.5)*2*Math.PI;
  // A flat layer seen from below; the curve of the earth keeps the horizon finite.
  const far=1/(Math.tan(elevation)+.075),x=far*Math.sin(azimuth),y=far*Math.cos(azimuth);
  // Heaps of round heads in loose groups with blue between them, firm at the edge and thick in the middle; a thin veil high above.
  const wx=.22*(fbm(x*3+11,y*3+7,4)-.5),wy=.22*(fbm(x*3+71,y*3+37,4)-.5),patch=fbm(x*.62+40,y*.62+80,3),body=fbm(x*1.7+5+wx,y*1.7+3+wy,3),puff=heaps(x*3.1+wx*3+60,y*3.1+wy*3+20);
  const h=patch*.46+body*.34+puff*.34,veil=smooth(.50,.80,fbm(x*.9+9+wx*2,y*.9+140+wy*2,6))*.08;
  let d=Math.max(smooth(.582,.640,h)*(.45+.55*smooth(.60,.77,h)),veil);
  d*=.35+.65*smooth(0,.12,elevation);
  out[v*W+u]=Math.round(255*d);mean+=d;
}
fs.writeFileSync(process.argv[2],out);console.log("cover",(mean/W/H).toFixed(3));
if(process.argv[3]){
  const raw=Buffer.alloc((W*3+1)*H);
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){const d=out[(H-1-y)*W+x]/255,o=y*(W*3+1)+1+x*3;raw[o]=90+150*d;raw[o+1]=140+105*d;raw[o+2]=210+40*d;}
  const table=[...Array(256)].map((_,n)=>{for(let k=0;k<8;k++)n=n&1?0xedb88320^(n>>>1):n>>>1;return n>>>0;});
  const crc=b=>{let c=~0>>>0;for(const x of b)c=table[(c^x)&255]^(c>>>8);return ~c>>>0;};
  const chunk=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]),l=Buffer.alloc(4),c=Buffer.alloc(4);l.writeUInt32BE(d.length);c.writeUInt32BE(crc(b));return Buffer.concat([l,b,c]);};
  const head=Buffer.alloc(13);head.writeUInt32BE(W,0);head.writeUInt32BE(H,4);head[8]=8;head[9]=2;
  fs.writeFileSync(process.argv[3],Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk("IHDR",head),chunk("IDAT",zlib.deflateSync(raw)),chunk("IEND",Buffer.alloc(0))]));
}
