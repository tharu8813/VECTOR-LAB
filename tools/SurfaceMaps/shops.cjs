// Pictures of the shops: everything is drawn here, nothing is taken from anywhere.
//   node shops.cjs <folder of the pictures> <new empty folder for work> [sheet ...]
// Needs a browser of the Chromium family: set BROWSER, or Edge is taken.
const fs=require('fs'),path=require('path'),zlib=require('zlib'),{execFileSync}=require('child_process');
const [out,work,...only]=process.argv.slice(2),edge=process.env.BROWSER||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const parse=file=>fs.readFileSync(path.join(__dirname,file),'utf8').split(/\r?\n/).filter(l=>l&&l[0]!='#').map(l=>{const [type,fit,goods,back,ink,accent,font,name,sub]=l.split('|');return {type,fit,goods:+goods,back:'#'+back,ink:'#'+ink,accent:'#'+accent,font,name,sub}});
const list=parse('shops.txt');
const rows=26,venues=parse('venues.txt');if(list.length>rows*4||venues.length!=rows*4)throw new Error('The sheets hold up to '+rows*4+' signs');
const FITS=['con','cafe','book','food','desk','wear','flower','pharm','mart','bakery','hair','pub','wash','optic','snack','lobby','vacant','stationery','pet','tech','gym','photo','music','sushi','hardware'];
const crcs=new Int32Array(256).map((_,n)=>{for(let k=0;k<8;k++)n=n&1?0xedb88320^(n>>>1):n>>>1;return n});
const crc=b=>{let c=-1;for(const v of b)c=crcs[(c^v)&255]^(c>>>8);return (c^-1)>>>0};
function read(file){const b=fs.readFileSync(file);let at=8,w,h,type,parts=[];while(at<b.length){const n=b.readUInt32BE(at),t=b.toString('latin1',at+4,at+8),d=b.subarray(at+8,at+8+n);if(t=='IHDR'){w=d.readUInt32BE(0);h=d.readUInt32BE(4);type=d[9]}if(t=='IDAT')parts.push(d);at+=12+n}
 const raw=zlib.inflateSync(Buffer.concat(parts)),c=type==6?4:3,s=w*c,p=Buffer.alloc(s*h);for(let y=0;y<h;y++){const f=raw[y*(s+1)];for(let i=0;i<s;i++){const v=raw[y*(s+1)+1+i],a=i>=c?p[y*s+i-c]:0,u=y?p[(y-1)*s+i]:0,q=i>=c&&y?p[(y-1)*s+i-c]:0;let e=0;if(f==1)e=a;else if(f==2)e=u;else if(f==3)e=(a+u)>>1;else if(f==4){const m=a+u-q,A=Math.abs(m-a),B=Math.abs(m-u),C=Math.abs(m-q);e=A<=B&&A<=C?a:B<=C?u:q}p[y*s+i]=v+e}}
 return {w,h,c,p}}
function write(file,{w,h,c,p}){const s=w*c,raw=Buffer.alloc((s+1)*h);for(let y=0;y<h;y++){raw[y*(s+1)]=y?2:0;for(let i=0;i<s;i++)raw[y*(s+1)+1+i]=y?p[y*s+i]-p[(y-1)*s+i]:p[i]}
 const chunk=(t,d)=>{const b=Buffer.alloc(12+d.length);b.writeUInt32BE(d.length,0);b.write(t,4,'latin1');d.copy(b,8);b.writeUInt32BE(crc(b.subarray(4,8+d.length)),8+d.length);return b},head=Buffer.alloc(13);head.writeUInt32BE(w,0);head.writeUInt32BE(h,4);head[8]=8;head[9]=c==4?6:2;
 fs.writeFileSync(file,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',head),chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]))}
// Colour runs out under the clear parts, so that edges stay clean when the picture is made smaller.
function bleed({w,h,c,p}){if(c!=4)return;for(let n=0;n<10;n++){const q=Buffer.from(p),step=1;for(let y=0;y<h;y++)for(let x=0;x<w;x++){const i=(y*w+x)*4;if(p[i+3]>0||p[i+3]==0&&(p[i]|p[i+1]|p[i+2]))continue;let r=0,g=0,b=0,k=0;for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){const X=x+dx,Y=y+dy;if(X<0||Y<0||X>=w||Y>=h)continue;const j=(Y*w+X)*4;if(q[j+3]||q[j]|q[j+1]|q[j+2]){r+=q[j];g+=q[j+1];b+=q[j+2];k++}}if(k){p[i]=r/k;p[i+1]=g/k;p[i+2]=b/k}}}}
const page=fs.readFileSync(path.join(__dirname,'shops.html'),'utf8');
const sw=list.length>rows*2?4096:2048;
const sheets={goods:['Goods',4096,4096],street:['Storefront',2048,2048],sign:['Sign',sw,4096],signlights:['SignLights',sw,4096],letters:['Letters',sw,4096],banner:['Banner',2048,2048],decals:['WindowText',2048,2048],venuesign:['VenueSign',4096,4096]};
for(const [sheet,[name,w,h]] of Object.entries(sheets)){if(only.length&&!only.includes(sheet))continue;
 const html=path.join(work,sheet+'.html'),shot=path.join(work,sheet+'.png');fs.writeFileSync(html,page.replace('/*LIST*/[]',()=>JSON.stringify(sheet=='venuesign'?venues:list)).replace('/*SHEET*/"goods"',()=>JSON.stringify(sheet=='venuesign'?'sign':sheet)));
 execFileSync(edge,['--headless=new','--disable-gpu','--hide-scrollbars','--force-device-scale-factor=1','--no-first-run','--disable-extensions','--disable-sync','--default-background-color=00000000','--virtual-time-budget=60000','--user-data-dir='+path.resolve(work,'profile-'+sheet),'--window-size='+w+','+h,'--screenshot='+path.resolve(shot),'file:///'+path.resolve(html).replace(/\\/g,'/')],{stdio:'ignore',timeout:110000});
 const p=read(shot);if(p.w!=w||p.h!=h)throw new Error(sheet+' is '+p.w+' x '+p.h);let clear=false;if(p.c==4&&['goods','street','letters','decals'].includes(sheet))for(let i=3;i<p.p.length;i+=4)if(p.p[i]<255){clear=true;break}
 if(clear)bleed(p);else if(p.c==4){const q=Buffer.alloc(p.w*p.h*3);for(let i=0,k=0;i<p.p.length;i+=4){q[k++]=p.p[i];q[k++]=p.p[i+1];q[k++]=p.p[i+2]}p.p=q;p.c=3}
 write(path.join(out,name+'.png'),p);console.log(name,w,h,clear?'with clear parts':'')}
if(!only.length||only.includes('list')){
 const q=s=>'"'+s+'"';fs.writeFileSync(path.join(__dirname,'../../Assets/VectorLab/Research/SpatialCityShopList.cs'),'// Written by tools/SurfaceMaps/shops.cjs from shops.txt.\nnamespace VectorLab.Research\n{\n    public static partial class SpatialCityScenery\n    {\n        public const int ShopKinds='+list.length+',Lobbies='+list.filter(s=>s.fit=='lobby').length+',SignRows='+rows+',SignCols='+(list.length>rows*2?4:2)+';\n        // Name over the door, how the room is fitted out, what is sold, and how the sign is made.\n        private static readonly string[] shopNames={'+list.map(s=>q(s.name)).join(',')+'};\n        private static readonly int[] fits={'+list.map(s=>FITS.indexOf(s.fit)).join(',')+'};\n        private static readonly int[] interior={'+list.map(s=>s.goods).join(',')+'};\n        private const string signTypes="'+list.map(s=>s.type).join('')+'";\n    }\n}\n')}
