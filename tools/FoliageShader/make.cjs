// Makes VectorLabFoliage.shader for leaves and VectorLabGrass.shader for blades from the Lit shader of the installed HDRP: the same light, but wind moves the vertices.
//   node tools/FoliageShader/make.cjs
// Run it again after an update of HDRP.
const fs=require("fs"),path=require("path"),cache="Library/PackageCache",pack=fs.readdirSync(cache).find(d=>d.startsWith("com.unity.render-pipelines.high-definition@"));
let s=fs.readFileSync(path.join(cache,pack,"Runtime/Material/Lit/Lit.shader"),"utf8").replace(/\r\n/g,"\n");
const must=(a,b)=>{if(!s.includes(a))throw new Error("Lit.shader has changed: "+a);s=s.replace(a,b);};
must('Shader "HDRP/Lit"','// Made by tools/FoliageShader/make.cjs from Lit.shader of the High Definition Render Pipeline,\n// copyright Unity Technologies, Unity Companion License. Do not edit by hand.\nShader "VectorLab/Foliage"');
// Passes that leaves never use.
for(const name of ["ScenePickingPass","SceneSelectionPass","TransparentDepthPrepass","TransparentBackface","TransparentDepthPostpass","RayTracingPrepass","FullScreenDebug","SubSurfaceDXR","DebugDXR","PathTracingDXR"]){
  const at=s.indexOf(`Name "${name}"`);if(at<0)throw new Error("No pass "+name);
  const from=s.lastIndexOf("        Pass\n",at),end=s.indexOf("ENDHLSL",at),to=s.indexOf("        }\n",end)+10;s=s.slice(0,from)+s.slice(to);}
const wind=`
            #define HAVE_MESH_MODIFICATION
            float _VectorWind;
            // The whole crown leans with the gusts that pass over the land; every bunch trembles by itself.
            AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
            {
                float3 at = GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS)); float t = timeParameters.x, wind = 1 + _VectorWind;
                float gust = sin(t * .8 + at.x * .11 + at.z * .07) + .6 * sin(t * 1.7 + at.x * .23 - at.z * .19);
                float3 tremble = sin(t * float3(4.1, 5.3, 4.7) + at.yzx * 5.1 + at.zxy * 3.7);
                // Wind is in metres. A unit tree can be instanced at any height or baked into a grove.
                float3 offsetWS = (float3(.030, 0, .018) * gust + .012 * tremble) * wind;
                input.positionOS += TransformWorldToObjectDir(offsetWS, false);
                return input;
            }
`;
const include='#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"',half=s.indexOf('Name "IndirectDXR"');
const fadeWrap='#define GetSurfaceAndBuiltinData LitSurface\n            '+include+'\n            #undef GetSurfaceAndBuiltinData\n            #include "Assets/VectorLab/Game/Hdrp/VectorLabSurface.hlsl"';
s=s.slice(0,half).split(include).join(fadeWrap+wind)+s.slice(half);
const out="Assets/VectorLab/Game/Hdrp/Resources/";fs.writeFileSync(out+"VectorLabFoliage.shader",s);
// Blades stand firm at the root (v = 0) and bend at the tip.
let g=s.replace('"VectorLab/Foliage"','"VectorLab/Grass"').split("float3 at = GetAbsolute").join("float bend = input.uv0.y * input.uv0.y; float3 at = GetAbsolute").split("(float3(.030, 0, .018) * gust + .012 * tremble) * wind").join("(float3(.034, 0, .021) * gust + float3(.011, .002, .011) * tremble) * wind * bend");
const split=g.indexOf('Name "IndirectDXR"');g=g.slice(0,split).replace(/( *#define SHADERPASS SHADERPASS_\w+\n)/g,"$1            #define ATTRIBUTES_NEED_TEXCOORD0\n")+g.slice(split);
if(g===s||!g.includes("bend = input"))throw new Error("No grass");fs.writeFileSync(out+"VectorLabGrass.shader",g);console.log("made from "+pack+", "+s.split("\n").length+" lines");
