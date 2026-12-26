// Shrinks the Rocketbox pictures: node textures.cjs <rocketbox folder> <out folder> [size]
// Colour and normal pictures become PNG here and JPG in convert.ps1; hair keeps its alpha.
const fs=require('fs'),path=require('path'),zlib=require('zlib');
const [,,from,out,only]=process.argv,size=1024;
function tga(file){
  const d=fs.readFileSync(file),type=d[2],w=d.readUInt16LE(12),h=d.readUInt16LE(14),n=d[16]/8,top=d[17]&32;let at=18+d[0];const p=Buffer.alloc(w*h*n);
  if(type===2)d.copy(p,0,at,at+p.length);
  else if(type===10)for(let i=0;i<p.length;){const c=d[at++],k=(c&127)+1;if(c&128){for(let j=0;j<k;j++,i+=n)d.copy(p,i,at,at+n);at+=n;}else{d.copy(p,i,at,at+k*n);at+=k*n;i+=k*n;}}
  else throw new Error('TGA type '+type+' '+file);
  return {w,h,n,at:(x,y)=>((top?y:h-1-y)*w+x)*n,p};
}
const crcs=new Uint32Array(256).map((_,i)=>{for(let k=0;k<8;k++)i=i&1?0xedb88320^(i>>>1):i>>>1;return i;});
const crc=b=>{let c=~0;for(const x of b)c=crcs[(c^x)&255]^(c>>>8);return ~c>>>0;};
function png(file,w,h,n,p){
  const raw=Buffer.alloc((w*n+1)*h);for(let y=0;y<h;y++){raw[y*(w*n+1)]=1;for(let x=0;x<w*n;x++)raw[y*(w*n+1)+1+x]=p[y*w*n+x]-(x>=n?p[y*w*n+x-n]:0);}
  const chunk=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]),r=Buffer.alloc(b.length+8);r.writeUInt32BE(d.length);b.copy(r,4);r.writeUInt32BE(crc(b),b.length+4);return r;};
  const head=Buffer.alloc(13);head.writeUInt32BE(w);head.writeUInt32BE(h,4);head[8]=8;head[9]=n===4?6:2;
  fs.writeFileSync(file,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',head),chunk('IDAT',zlib.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]));
}
for(const group of ['Adults','Professions'])for(const who of fs.existsSync(path.join(from,'Assets/Avatars',group))?fs.readdirSync(path.join(from,'Assets/Avatars',group)):[]){
  if(only&&who!==only)continue;const dir=path.join(from,'Assets/Avatars',group,who,'Textures');
  for(const f of fs.readdirSync(dir).filter(f=>f.endsWith('.tga'))){
    const t=tga(path.join(dir,f)),k=Math.max(1,t.w/size),w=t.w/k,h=t.h/k,p=Buffer.alloc(w*h*t.n),order=[2,1,0,3];
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
      const s=[0,0,0,0];let weight=0;
      for(let j=0;j<k;j++)for(let i=0;i<k;i++){const q=t.at(x*k+i,y*k+j),a=t.n===4?t.p[q+3]+.01:1;weight+=a;for(let c=0;c<3;c++)s[c]+=t.p[q+order[c]]*a;if(t.n===4)s[3]+=t.p[q+3];}
      for(let c=0;c<3;c++)p[(y*w+x)*t.n+c]=Math.round(s[c]/weight);if(t.n===4)p[(y*w+x)*t.n+3]=Math.round(s[3]/(k*k));
    }
    png(path.join(out,who+'_'+f.match(/_((?:body|head|opacity)_(?:color|normal))/)[1]+'.png'),w,h,t.n,p);
  }
}
