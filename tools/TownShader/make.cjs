// Makes VectorLabTown.shader from the Lit shader of the installed HDRP: the same light, but the walls, windows and grounds of a town that has been lived in.
//   node tools/TownShader/make.cjs
// Run it again after an update of HDRP.
const fs=require("fs"),path=require("path"),cache="Library/PackageCache",pack=fs.readdirSync(cache).find(d=>d.startsWith("com.unity.render-pipelines.high-definition@"));
let s=fs.readFileSync(path.join(cache,pack,"Runtime/Material/Lit/Lit.shader"),"utf8").replace(/\r\n/g,"\n");
const must=(a,b)=>{if(!s.includes(a))throw new Error("Lit.shader has changed: "+a);s=s.replace(a,b);};
must('Shader "HDRP/Lit"','// Made by tools/TownShader/make.cjs from Lit.shader of the High Definition Render Pipeline,\n// copyright Unity Technologies, Unity Companion License. Do not edit by hand.\nShader "VectorLab/Town"');
// Passes that walls never use.
for(const name of ["ScenePickingPass","SceneSelectionPass","TransparentDepthPrepass","TransparentBackface","TransparentDepthPostpass","FullScreenDebug","SubSurfaceDXR","DebugDXR","PathTracingDXR"]){
  const at=s.indexOf(`Name "${name}"`);if(at<0)throw new Error("No pass "+name);
  const from=s.lastIndexOf("        Pass\n",at),end=s.indexOf("ENDHLSL",at),to=s.indexOf("        }\n",end)+10;s=s.slice(0,from)+s.slice(to);}
const include='#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"';if(!s.includes(include))throw new Error("No LitData");
s=s.split(include).join('#define GetSurfaceAndBuiltinData LitSurface\n            '+include+'\n            #undef GetSurfaceAndBuiltinData\n            #include "Assets/VectorLab/Game/Hdrp/VectorLabTown.hlsl"');
fs.writeFileSync("Assets/VectorLab/Game/Hdrp/Resources/VectorLabTown.shader",s);console.log("made from "+pack+", "+s.split("\n").length+" lines");
