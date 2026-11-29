using System;

namespace VectorLab.Research
{
    // Hybrid cosmetic display: only a detached component with no retained
    // detailed triangle may receive its original physical skin triangles.
    // No fabricated faces, contact changes or duplicate component surfaces.
    public sealed class RefinedFragmentCoverage
    {
        private readonly int[] detailed;
        private readonly int[] scratch=new int[RefinedSkinBinding.IndicesPerPanel];
        public RefinedFragmentCoverage(RefinedFrontChassis model)
        {
            if(model==null||!model.RefineCabinSkin)throw new ArgumentException("Expected refined cabin");
            detailed=new int[model.NodeCount];
        }
        public int DetailedTriangles(int component)=>detailed[component];
        // Call after graph refresh and sedan CopyVertices using that graph.
        public void Refresh(RefinedSedanAsset asset,RefinedSedanBinding sedan)
        {
            if(asset==null||sedan==null||asset.vertices.Length!=sedan.VertexCount)
                throw new ArgumentException("Mismatched detailed mesh");
            Array.Clear(detailed,0,detailed.Length);
            foreach(var group in asset.panels)
                for(int i=0;i<group.indices.Length;i+=3)
                {
                    int a=sedan.VertexComponent(group.indices[i]);
                    if(a==sedan.VertexComponent(group.indices[i+1])&&a==sedan.VertexComponent(group.indices[i+2]))
                        detailed[a]++;
                }
        }
        public int CopyFallbackTriangles(RefinedSkinBinding skin,RefinedComponentGraph graph,
            RefinedSkinBinding.Panel panel,int[] destination)
        {
            if(skin==null||graph==null||destination==null||destination.Length<scratch.Length)
                throw new ArgumentException("Invalid fallback buffer");
            int count=0;
            // Always honor broken edges in hybrid mode, regardless of the
            // diagnostic switch for displaying the full research mesh.
            int available=skin.CopyTriangles(panel,scratch,true);
            for(int i=0;i<available;i+=3)
            {
                int a=scratch[i],b=scratch[i+1],c=scratch[i+2];
                int owner=graph.ComponentOf(skin.NodeId(panel,a));
                if(owner==graph.MainComponent||detailed[owner]!=0||
                    graph.ComponentOf(skin.NodeId(panel,b))!=owner||
                    graph.ComponentOf(skin.NodeId(panel,c))!=owner)continue;
                destination[count++]=a;destination[count++]=b;destination[count++]=c;
            }
            return count;
        }
    }
}
