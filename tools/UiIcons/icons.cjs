// Draws the pictures of the menus, the instruments and the game's icon.
// node tools/UiIcons/icons.cjs   (needs Microsoft Edge)
// Order and grid belong to UiIcon in RefinedSkinPreviewUi.cs.
const fs=require("fs"),os=require("os"),path=require("path"),{execFileSync}=require("child_process");
const root=path.resolve(__dirname,"../.."),edge=process.env.EDGE||"C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";
const text=(t,size=24)=>`<text x="32" y="${32+size*.36}" font-family="Bahnschrift,Arial" font-weight="700" font-size="${size}" text-anchor="middle" fill="#fff" stroke="none">${t}</text>`;
const ring=`<circle cx="32" cy="32" r="17"/><path d="M11 15a27 27 0 0 0 0 34M53 15a27 27 0 0 1 0 34"/>`;
const car=`<path d="M19 28l4-11h18l4 11M14 28h36v14H14zM18 42v5M46 42v5"/>`;
const icons=[
 /* Lights     */ `<path d="M34 14c14 0 20 8 20 18s-6 18-20 18c-3-12-3-24 0-36z"/><path d="M26 18L8 23M24 28L6 33M24 38L6 43M26 48L8 53" />`,
 /* Parking    */ ring+text("P",26),
 /* Abs        */ ring+text("ABS",15),
 /* Traction   */ car+`<path d="M20 60c-5-5 5-6 0-11M44 60c-5-5 5-6 0-11"/>`,
 /* Stability  */ `<path d="M21 24l4-10h14l4 10M16 24h32v12H16z"/><path d="M14 58c14 0 4-14 16-14M34 58c14 0 4-14 16-14"/>`,
 /* Engine     */ `<path d="M18 22h8v-6h-6M26 16h16M34 16v6M26 22h16l6 7v5h6v-7h4v20h-4v-7h-6v10H26l-6-7h-4v-14zM8 28v14M8 35h8"/>`,
 /* Heat       */ `<path d="M28 36V12a5 5 0 0 1 10 0v24a9 9 0 1 1-10 0zM38 16h8M38 24h8"/><circle cx="33" cy="43" r="4" fill="#fff"/><path d="M8 54c5-4 7 4 12 0M46 54c5-4 7 4 12 0"/>`,
 /* Brakes     */ ring+`<path d="M32 21v14"/><circle cx="32" cy="42" r="1.6" fill="#fff"/>`,
 /* Wheel      */ `<circle cx="32" cy="32" r="23"/><circle cx="32" cy="32" r="13"/><circle cx="32" cy="32" r="3" fill="#fff"/><path d="M32 19v10M32 35v10M19 32h10M35 32h10"/>`,
 /* Drift      */ `<path d="M30 8l16 6-9 24-16-6zM27 17l13 5"/><path d="M14 38c2 8-6 10-2 18M30 44c2 6-5 8-1 14M42 46c6 0 8 4 14 2"/>`,
 /* Warning    */ `<path d="M32 9l25 44H7z"/><path d="M32 25v13"/><circle cx="32" cy="45.5" r="1.6" fill="#fff"/>`,
 /* Sound      */ `<path d="M10 25h10l13-11v36L20 39H10z"/><path d="M41 24a11 11 0 0 1 0 16M48 17a21 21 0 0 1 0 30"/>`,
 /* Silent     */ `<path d="M10 25h10l13-11v36L20 39H10z"/><path d="M42 25l14 14M56 25L42 39"/>`,
 /* Camera     */ `<path d="M8 20h12l4-7h16l4 7h12v30H8z"/><circle cx="32" cy="34" r="10"/>`,
 /* Sun        */ `<circle cx="32" cy="32" r="11"/><path d="M32 6v8M32 50v8M6 32h8M50 32h8M14 14l5 5M45 45l5 5M50 14l-5 5M19 45l-5 5"/>`,
 /* Mark       */ `MARK`,
 /* Wipers     */ `<path d="M7 24c16-12 34-12 50 0l-8 20c-11-7-23-7-34 0z"/><path d="M32 52L20 27M32 52v4"/>`,
 /* HighBeam   */ `<path d="M34 14c14 0 20 8 20 18s-6 18-20 18c-3-12-3-24 0-36z"/><path d="M26 17H7M24 27H5M24 37H5M26 47H7"/>`,
 /* Horn       */ `<path d="M8 26h12l24-12v36L20 38H8zM18 38l3 14h7l-3-12M51 24c4 5 4 11 0 16"/>`,
 /* Hazards    */ `<path d="M32 9l25 44H7z"/><path d="M32 25l11 20H21z"/>`,
 /* Ignition   */ `<path d="M44 16a21 21 0 1 1-24 0M32 8v22"/>`,
 /* Lever      */ `<circle cx="32" cy="15" r="8" fill="#fff"/><path d="M32 23v22M16 54v-9h32v9"/>`,
 /* SignalLeft */ `<path d="M6 32l24-20v11h28v18H30v11z" fill="#fff"/>`,
 /* SignalRight*/ `<path d="M58 32L34 12v11H6v18h28v11z" fill="#fff"/>`];
const logo=fs.readFileSync(path.join(root,"docs/icon/vector-lab.svg"),"utf8");
const inner=logo.slice(logo.indexOf(">",logo.indexOf("<svg"))+1,logo.lastIndexOf("</svg>"));
function shot(svg,size,file,tall=size)
{
	const dir=fs.mkdtempSync(path.join(os.tmpdir(),"ui-icons-")),page=path.join(dir,"p.html");
	fs.writeFileSync(page,`<!doctype html><style>html,body{margin:0;background:transparent;overflow:hidden}svg{display:block}</style>${svg}`);
	execFileSync(edge,["--headless","--disable-gpu","--default-background-color=00000000","--force-device-scale-factor=1","--user-data-dir="+path.join(dir,"e"),`--window-size=${size},${tall}`,"--screenshot="+file,"file:///"+page.replace(/\\/g,"/")],{stdio:"ignore",timeout:40000});
	if(!fs.existsSync(file))throw Error("No picture "+file);
}
// The mark without its tile, in one colour: yellow parts and the wall.
const mark=inner.replace(/<rect[^>]*(width="512")[^>]*\/>/,"").replace(/#FFC72C|#F2F0EA/gi,"#fff");
const cells=icons.map((s,i)=>s==="MARK"?`<svg x="${i%4*128}" y="${(i>>2)*128}" width="128" height="128" viewBox="40 50 432 412">${mark}</svg>`:
	`<svg x="${i%4*128}" y="${(i>>2)*128}" width="128" height="128" viewBox="0 0 64 64" fill="none" stroke="#fff" stroke-width="4.2" stroke-linecap="round" stroke-linejoin="round">${s}</svg>`).join("");
const out=path.join(root,"Assets/VectorLab/Game/Menu/Resources");fs.mkdirSync(out,{recursive:true});
shot(`<svg xmlns="http://www.w3.org/2000/svg" width="512" height="768">${cells}</svg>`,512,path.join(os.tmpdir(),"ui-atlas.png"),768);
fs.copyFileSync(path.join(os.tmpdir(),"ui-atlas.png"),path.join(out,"VectorLabIcons.bytes"));
const tile=path.join(root,"Assets/VectorLab/Game/Icon");fs.mkdirSync(tile,{recursive:true});
shot(logo.replace(/<svg([^>]*?)\s(width|height)="[^"]*"/g,"<svg$1").replace("<svg",`<svg width="512" height="512"`),512,path.join(tile,"VectorLab.png"));
console.log("done");
