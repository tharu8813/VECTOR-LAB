using System;
using UnityEditor;
using UnityEngine;

namespace VectorLab
{
    // Import settings and materials for the pictures of tools/SurfaceMaps.
    // Materials are saved assets, so the build keeps the shader variants they use.
    //   -executeMethod VectorLab.MapMaterialSetup.Create
    public sealed class MapMaterialSetup:AssetPostprocessor
    {
        public const string Folder="Assets/VectorLab/Game/Hdrp/Resources/Surfaces/";
        private const string People="Assets/VectorLab/Game/City/Resources/People/",Fleet="Assets/VectorLab/Game/City/Resources/Fleet/",Street="Assets/VectorLab/Game/City/Resources/Street/",Seoul="Assets/VectorLab/Game/City/Resources/Seoul/",Rooms="Assets/VectorLab/Game/City/Resources/Rooms/";
        private void OnPreprocessTexture()
        {
            if(assetPath.StartsWith(People,StringComparison.Ordinal))
            {
                var picture=(TextureImporter)assetImporter;bool bumps=assetPath.Contains("_normal"),hair=assetPath.Contains("_opacity");
                picture.textureType=bumps?TextureImporterType.NormalMap:TextureImporterType.Default;picture.sRGBTexture=!bumps;picture.maxTextureSize=1024;picture.anisoLevel=2;
                picture.mipMapsPreserveCoverage=hair;picture.alphaTestReferenceValue=.35f;picture.alphaIsTransparency=hair;return;
            }
            if(assetPath.StartsWith(Fleet,StringComparison.Ordinal)){var picture=(TextureImporter)assetImporter;picture.maxTextureSize=2048;picture.anisoLevel=4;picture.textureCompression=TextureImporterCompression.CompressedHQ;return;}
            if(assetPath.StartsWith(Street,StringComparison.Ordinal))
            {
                var picture=(TextureImporter)assetImporter;bool bumps=assetPath.Contains("Normal");picture.textureType=bumps?TextureImporterType.NormalMap:TextureImporterType.Default;picture.sRGBTexture=!bumps&&!assetPath.Contains("Mask");
                picture.npotScale=TextureImporterNPOTScale.ToLarger;picture.maxTextureSize=4096;picture.anisoLevel=4;picture.textureCompression=TextureImporterCompression.CompressedHQ;return;
            }
            if(assetPath.StartsWith(Seoul,StringComparison.Ordinal))
            {
                var picture=(TextureImporter)assetImporter;bool bumps=assetPath.Contains("Normal"),cutOut=assetPath.Contains("Leaves")||assetPath.Contains("Grille");
                picture.textureType=bumps?TextureImporterType.NormalMap:TextureImporterType.Default;picture.sRGBTexture=!bumps&&!assetPath.Contains("Mask");picture.maxTextureSize=4096;picture.anisoLevel=assetPath.Contains("Things")||cutOut?4:9;
                picture.mipMapsPreserveCoverage=cutOut;picture.alphaTestReferenceValue=.5f;picture.textureCompression=TextureImporterCompression.CompressedHQ;return;
            }
            // Eight surfaces in one sheet, 2 by 4, become the layers of one picture.
            if(assetPath.StartsWith(Rooms,StringComparison.Ordinal))
            {
                var picture=(TextureImporter)assetImporter;bool bumps=assetPath.Contains("Normal");picture.textureType=bumps?TextureImporterType.NormalMap:TextureImporterType.Default;picture.sRGBTexture=!bumps&&!assetPath.Contains("Mask");
                picture.maxTextureSize=4096;picture.anisoLevel=9;picture.wrapMode=TextureWrapMode.Repeat;picture.mipmapEnabled=true;picture.textureCompression=bumps?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Compressed;
                if(assetPath.Contains("RoomSurfaces")){var all=new TextureImporterSettings();picture.ReadTextureSettings(all);all.textureShape=TextureImporterShape.Texture2DArray;all.flipbookColumns=2;all.flipbookRows=4;picture.SetTextureSettings(all);}
                return;
            }
            if(!assetPath.StartsWith(Folder,StringComparison.Ordinal))return;
            var importer=(TextureImporter)assetImporter;string name=System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool shops=name=="Goods"||name=="VenueSign"||name=="Storefront"||name=="Letters"||name=="WindowText"||name=="Sign"||name=="SignLights"||name=="Banner"||name=="Shop";
            bool normal=name.EndsWith("Normal",StringComparison.Ordinal),detail=name.EndsWith("Detail",StringComparison.Ordinal)||name.EndsWith("Mask",StringComparison.Ordinal),
                cut=name=="FirBranch"||name=="LeafClump"||name=="Sprays"||name=="TreeLine"||name=="DirtRoad"||shops&&name!="VenueSign"&&name!="Sign"&&name!="SignLights"&&name!="Banner"&&name!="Shop",sheet=name=="Goods"||name=="VenueSign"||name=="Wear"||name=="Sign"||name=="SignLights"||name=="Letters";
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!normal&&!detail;importer.maxTextureSize=sheet?4096:2048;importer.mipmapEnabled=true;importer.anisoLevel=shops?8:cut?4:12;
            importer.wrapModeU=name=="FirBranch"||name=="LeafClump"||name=="Sprays"||name=="Rubber"||name=="Wear"||name=="DirtRoad"||name=="RoadSign"||name=="GuideSign"||name=="CitySign"||name=="Boards"||shops||name.StartsWith("Gutter",StringComparison.Ordinal)||name=="DirtPuddleMask"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            importer.wrapModeV=name=="FirBranch"||name=="LeafClump"||name=="Sprays"||name=="Rubber"||name=="TreeLine"||name=="Blade"||name=="RoadSign"||name=="GuideSign"||name=="CitySign"||name=="Boards"||name=="Dancheong"||shops?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            // Keeps leaves from thinning out far away.
            importer.mipMapsPreserveCoverage=cut;importer.alphaTestReferenceValue=name=="Sprays"?.42f:.5f;
            if(name=="Sprays")
            {
                // Dilate colour beyond the cutout so a filtered edge never samples
                // empty black texels. Filter grazing angles across adjacent mip levels.
                importer.filterMode=FilterMode.Trilinear;
                importer.alphaIsTransparency=true;
                importer.anisoLevel=8;
                importer.textureCompression=TextureImporterCompression.CompressedHQ;
                return;
            }
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
        }
        [MenuItem("Vector Lab/Render/Create Map Materials")]
        public static void Create()
        {
            AssetDatabase.Refresh();int made=0;var leaves=new System.Collections.Generic.List<Material>();
            Texture2D Picture(string name)
            {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+name+".png");
                if(texture==null)throw new InvalidOperationException("Missing picture "+name);
                return texture;
            }
            // Metres are the size of one picture; zero means the mesh brings its own coordinates.
            Material Make(string name,string picture,float metres,float smoothness,string detail=null,float detailMetres=1,string normal=null,float metallic=0)
            {
                string path=Folder+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material==null){material=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(material,path);}
                material.SetColor("_BaseColor",Color.white);material.SetTexture("_BaseColorMap",Picture(picture));
                var scale=metres>0?new Vector2(1/metres,1/metres):Vector2.one;material.SetTextureScale("_BaseColorMap",scale);
                material.SetFloat("_Smoothness",smoothness);material.SetFloat("_Metallic",metallic);
                if(normal!=null)material.SetTexture("_NormalMap",Picture(normal));
                if(detail!=null)
                {
                    material.SetTexture("_DetailMap",Picture(detail));material.SetFloat("_LinkDetailsWithBase",0);
                    material.SetTextureScale("_DetailMap",new Vector2(1/detailMetres,1/detailMetres));
                    material.SetFloat("_DetailAlbedoScale",1);material.SetFloat("_DetailNormalScale",1);material.SetFloat("_DetailSmoothnessScale",1);
                }
                made++;return material;
            }
            void Cut(Material material,bool twoSided)
            {
                material.SetFloat("_AlphaCutoffEnable",1);material.SetFloat("_AlphaCutoff",.5f);
                // Both sides take the light of the crown, not of the single leaf card.
                if(twoSided){material.SetFloat("_DoubleSidedEnable",1);material.SetFloat("_DoubleSidedNormalMode",2);}
            }
            // Leaves let the sun through, and the wind moves them: see tools/FoliageShader.
            void Leaf(Material m)
            {
                m.shader=Shader.Find("HDRP/Lit");Cut(m,true);m.SetFloat("_MaterialID",5);m.SetFloat("_TransmissionEnable",1);m.SetFloat("_Thickness",.35f);m.SetFloat("_TransmissionMask",1);
                var light=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.HighDefinition.DiffusionProfileSettings>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset");
                if(light==null)throw new InvalidOperationException("Missing foliage profile");UnityEngine.Rendering.HighDefinition.HDMaterial.SetDiffusionProfile(m,light);leaves.Add(m);
            }
            Make("Asphalt","Asphalt",24,.30f,"AsphaltDetail",3.2f);
            var wet=Make("WetAsphalt","Asphalt",24,1,"AsphaltDetail",3.2f);wet.SetTexture("_MaskMap",Picture("PuddleMask"));wet.SetColor("_BaseColor",new Color(.52f,.53f,.55f));
            wet.SetFloat("_DetailAlbedoScale",.8f);wet.SetFloat("_DetailNormalScale",.55f);wet.SetFloat("_DetailSmoothnessScale",.5f);
            // The photograph of cast concrete is twice as wide as it is high.
            void Cast(Material m,float wide,float high){m.SetTexture("_DetailMap",Picture("CastDetail"));m.SetTextureScale("_DetailMap",new Vector2(wide,high));}
            Cast(Make("Concrete","Concrete",12,.28f,"CastDetail"),1/3.2f,1/1.6f);
            var turf=Make("Grass","Grass",48,.08f,"GrassDetail",2.2f);turf.SetColor("_BaseColor",new Color(.86f,.80f,.80f));
            var road=Make("DirtRoad","DirtRoad",0,.14f,"GravelDetail");road.SetTextureScale("_DetailMap",new Vector2(4.6f,9.2f));Cut(road,false);road.SetFloat("_DetailAlbedoScale",1.7f);road.SetFloat("_DetailNormalScale",1.8f);
            // The same roads with water on them: the mask says where it stands. The game draws the masks in between.
            Material Wet(string name,string picture,string mask,float metres,string detail,Vector2 detailScale)
            {var m=Make(name,picture,metres,1,detail);m.SetTexture("_MaskMap",Picture(mask));m.SetTextureScale("_DetailMap",detailScale);return m;}
            Cut(Wet("WetDirtRoad","DirtRoad","DirtPuddleMask",0,"GravelDetail",new Vector2(4.6f,9.2f)),false);
            Cast(Make("Gutter","Gutter",0,.24f,"CastDetail"),.08f,5);
            Wet("WetGutter","Gutter","GutterMask",0,"CastDetail",new Vector2(.08f,5));
            // Lacquer over metal flakes: a dull metallic coat under a clear one.
            var lacquer=Make("CarPaint","Paint",0,.58f,metallic:.5f);lacquer.SetTexture("_BaseColorMap",null);lacquer.SetFloat("_CoatMask",1);lacquer.SetFloat("_IridescenceMask",0);lacquer.SetFloat("_Thickness",0);lacquer.SetFloat("_IridescenceThickness",0);
            Make("Cladding","Cladding",6,.42f,normal:"CladdingNormal");
            Make("Bark","Bark",.8f,.12f,normal:"BarkNormal").SetTextureScale("_BaseColorMap",new Vector2(1/.8f,1/1.6f));Make("Rock","Rock",3,.22f,"ConcreteDetail",1.1f);
            Make("Paint","Paint",4,.34f,"AsphaltDetail",3.2f);
            Cut(Make("FirBranch","FirBranch",0,.18f),true);Leaf(Make("LeafClump","LeafClump",0,.22f));var spray=Make("Sprays","Sprays",0,.30f);Leaf(spray);spray.SetFloat("_Thickness",.55f);spray.SetFloat("_AlphaCutoff",.42f);var edge=Make("TreeLine","TreeLine",0,.03f);edge.SetColor("_BaseColor",new Color(.80f,.74f,.76f));Cut(edge,true);
            var blade=Make("Blade","Blade",0,.24f);Leaf(blade);blade.SetFloat("_Thickness",.25f);
            foreach(string film in new[]{"Rubber","Wear"}){var rubber=Make(film,film,0,film=="Wear"?.16f:.35f);rubber.SetFloat("_SurfaceType",1);rubber.SetFloat("_BlendMode",0);rubber.SetFloat("_EnableBlendModePreserveSpecularLighting",0);if(film=="Wear")rubber.SetColor("_BaseColor",new Color(.38f,.38f,.38f,.55f));}
            // Fronts of the town with their windows; the game turns the glow up after dark.
            foreach(string name in new[]{"Office","Brick","Tile","Glass","Apartment"})
            {
                var front=Make(name,name,0,1,normal:name+"Normal");front.SetTexture("_MaskMap",Picture(name+"Mask"));
                // Bricks lie where the picture has them: five by eleven photographs. The others are cast or plastered.
                if(name=="Brick"){front.SetTexture("_DetailMap",Picture("BrickDetail"));front.SetTextureScale("_DetailMap",new Vector2(5,11));}else if(name!="Glass")Cast(front,4,8);
                front.SetFloat("_LinkDetailsWithBase",0);front.SetTexture("_EmissiveColorMap",Picture(name+"Lights"));front.SetColor("_EmissiveColor",Color.black);
            }
            foreach(var lit in new[]{("Shop",.88f),("Sign",.45f),("Banner",.45f),("VenueSign",.45f)})
            {var material=Make(lit.Item1,lit.Item1,0,lit.Item2);material.SetTexture("_EmissiveColorMap",Picture(lit.Item1=="Sign"?"SignLights":lit.Item1));material.SetColor("_EmissiveColor",Color.black);}
            var letters=Make("Letters","Letters",0,.55f);Cut(letters,false);letters.SetTexture("_EmissiveColorMap",Picture("Letters"));letters.SetColor("_EmissiveColor",Color.black);
            Cut(Make("Storefront","Storefront",0,.42f),false);Cut(Make("WindowText","WindowText",0,.3f),false);Picture("Goods");
            Texture2D Things(string file){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Street+file);if(t==null)throw new InvalidOperationException("Missing picture "+file);return t;}
            var things=Make("Street","Paint",0,1);things.SetTexture("_BaseColorMap",Things("Street.jpg"));things.SetTexture("_NormalMap",Things("StreetNormal.jpg"));things.SetTexture("_MaskMap",Things("StreetMask.png"));
            // Models and photographed walls of the streets made over, see tools/SeoulImport.
            Texture2D Shot(string file){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Seoul+file);if(t==null)throw new InvalidOperationException("Missing picture "+file);return t;}
            Material Photo(string name,float metres,bool mask)
            {
                var m=Make("Seoul"+name,"Paint",metres,mask?1:.16f);m.SetTexture("_BaseColorMap",Shot(name+".jpg"));m.SetTexture("_NormalMap",Shot(name+"Normal.jpg"));if(mask)m.SetTexture("_MaskMap",Shot(name+"Mask.png"));return m;
            }
            Photo("Things",0,true);Photo("Trunk",0,false);
            foreach(var wall in new[]{("LongTile",2f),("SquareTile",2f),("RedBrick",1f),("Stucco",2f),("Plaster",2.6f),("Granite",1.8f)})Cast(Photo(wall.Item1,wall.Item2,true),1/3.2f,1/1.6f);
            var sprigs=Make("SeoulLeaves","Paint",0,.24f);sprigs.SetTexture("_BaseColorMap",Shot("Leaves.png"));Leaf(sprigs);
            var wire=Make("SeoulGrille","Paint",0,.4f);wire.SetTexture("_BaseColorMap",Shot("Grille.png"));Cut(wire,true);
            var blocks=Make("Pavers","Pavers",2,.26f,"CastDetail",normal:"PaversNormal");Cast(blocks,1/2f,1);blocks.SetFloat("_DetailNormalScale",.8f);
            Make("Tactile","Tactile",.6f,.24f,normal:"TactileNormal");Make("Wood","Wood",1.2f,.34f,normal:"WoodNormal");Make("Veneer","Veneer",.5f,.58f,normal:"VeneerNormal");
            Make("Cobbles","Cobbles",1,.22f,normal:"CobblesNormal").SetTextureScale("_BaseColorMap",new Vector2(1,.5f));
            Make("Leather","Leather",.25f,.42f,normal:"LeatherNormal");Make("SeatPleats","SeatPleats",1,.42f,normal:"SeatPleatsNormal");
            Make("Sand","Sand",24,.08f,"ConcreteDetail",1.3f);Make("RoadSign","RoadSign",0,.5f);Make("GuideSign","GuideSign",0,.5f);Make("CitySign","CitySign",0,.5f);Make("Ashlar","Ashlar",6,.20f,normal:"AshlarNormal");Make("Giwa","Giwa",1.2f,.34f,normal:"GiwaNormal");Make("Plaza","Plaza",4.8f,.30f,normal:"PlazaNormal");Make("Court","Court",8,.16f,normal:"CourtNormal");Make("Dancheong","Dancheong",0,.26f);
            var boards=Make("Boards","Boards",0,.45f);boards.SetTexture("_EmissiveColorMap",Picture("Boards"));boards.SetColor("_EmissiveColor",Color.black);Make("Forest","Forest",64,.06f,normal:"ForestNormal");
            var cloth=Make("Awning","Awning",0,.12f);cloth.SetFloat("_DoubleSidedEnable",1);
            // People take their own pictures while the game runs; these carry the shader variants.
            Texture2D Look(string name){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(People+name);if(t==null)throw new InvalidOperationException("Missing picture "+name);return t;}
            var person=Make("Person","Paint",0,.26f);person.SetTexture("_BaseColorMap",Look("Male_Adult_01_body_color.jpg"));person.SetTexture("_NormalMap",Look("Male_Adult_01_body_normal.jpg"));
            var inside=Make("PersonLit","Paint",0,.26f);inside.SetTexture("_BaseColorMap",Look("Male_Adult_01_body_color.jpg"));inside.SetTexture("_NormalMap",Look("Male_Adult_01_body_normal.jpg"));inside.SetTexture("_EmissiveColorMap",Look("Male_Adult_01_body_color.jpg"));inside.SetColor("_EmissiveColor",Color.black);
            var hair=Make("PersonHair","Paint",0,.30f);hair.SetTexture("_BaseColorMap",Look("Male_Adult_01_opacity_color.png"));Cut(hair,true);hair.SetFloat("_AlphaCutoff",.35f);
            foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{Folder.TrimEnd('/')}))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                RenderPipelineSetup.ResetKeywords(material);EditorUtility.SetDirty(material);
            }
            // The keywords stay as they were found for the shader that it was made from.
            Shader foliage=Shader.Find("VectorLab/Foliage"),grass=Shader.Find("VectorLab/Grass");foreach(var m in leaves){int queue=m.renderQueue;m.shader=m.name=="Blade"?grass:foliage;m.renderQueue=queue;EditorUtility.SetDirty(m);}
            {int queue=lacquer.renderQueue;lacquer.shader=Shader.Find("VectorLab/CarPaint");if(lacquer.shader==null)throw new InvalidOperationException("Missing paint shader");lacquer.renderQueue=queue;EditorUtility.SetDirty(lacquer);}
            // Walls, fronts and grounds of the towns: rooms behind the windows, and what weather and years leave. See VectorLabTown.hlsl for the numbers.
            var town=Shader.Find("VectorLab/Town");if(town==null)throw new InvalidOperationException("Missing town shader");
            void Lived(string name,float kind,float years,float front=0)
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>(Folder+name+".mat");if(m==null)throw new InvalidOperationException("Missing material "+name);
                int queue=m.renderQueue;m.shader=town;m.SetFloat("_IridescenceMask",kind);m.SetFloat("_Anisotropy",years);m.SetFloat("_Thickness",front);m.renderQueue=queue;EditorUtility.SetDirty(m);
            }
            Lived("Office",1,.75f,.1f);Lived("Brick",1,.8f,.2f);Lived("Tile",1,.8f,.3f);Lived("Glass",1,.35f,.4f);Lived("Apartment",1,.6f,.5f);
            foreach(string wall in new[]{"SeoulLongTile","SeoulSquareTile","SeoulRedBrick","SeoulStucco","SeoulPlaster"})Lived(wall,0,.95f);Lived("SeoulGranite",0,.6f);Lived("Concrete",0,.85f);Lived("Cladding",0,.7f);
            foreach(string ground in new[]{"Asphalt","WetAsphalt","Pavers","Cobbles"})Lived(ground,.5f,ground=="Pavers"?.9f:1);
            AssetDatabase.SaveAssets();
            Debug.Log("VECTOR LAB MAP MATERIALS PASS | "+made+" materials");
        }
    }
}
