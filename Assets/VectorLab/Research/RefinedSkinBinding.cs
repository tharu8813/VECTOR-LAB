using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Read-only render binding for the five synthetic skin patches.
    // Triangle visibility is a visualization policy, not contact topology.
    public sealed class RefinedSkinBinding
    {
        public enum Panel { Hood, Bumper, Roof, Left, Right }
        public const int VerticesPerPanel=25, IndicesPerPanel=96;
        private readonly NodeBeamSolver solver;
        private readonly int[,] nodes=new int[5,VerticesPerPanel];
        private readonly int[,] indices=new int[5,IndicesPerPanel];
        private readonly int[,] edges=new int[5,IndicesPerPanel];
        public RefinedSkinBinding(RefinedFrontChassis model,NodeBeamSolver solver)
        {
            if(model==null||solver==null)throw new ArgumentNullException();
            if(!model.RefineCabinSkin||solver.BeamCount!=model.BeamCount||
                (solver.NodeCount!=model.NodeCount&&solver.NodeCount!=model.NodeCount+1))
                throw new ArgumentException("Expected matching refined cabin solver.");
            this.solver=solver;
            var links=new Dictionary<(int,int),int>();
            (int,int) Key(int a,int b)=>(Math.Min(a,b),Math.Max(a,b));
            for(int i=0;i<model.BeamCount;i++)
            {
                var b=model.Beam(i);var key=Key(b.A,b.B);
                if(!links.ContainsKey(key))links.Add(key,i);
                else links[key]=-1;
            }
            for(int p=0;p<5;p++)
            {
                var local=new Dictionary<int,int>();
                for(int y=0;y<5;y++)for(int x=0;x<5;x++)
                {
                    int i=y*5+x,id=p<2?model.PanelNode((FrontPanelChassis.Panel)p,x,y):
                        model.PanelNode((MultiPanelChassis.Panel)(p-2),x,y);
                    if(id<0||id>=model.NodeCount)throw new InvalidOperationException("Skin node index");
                    nodes[p,i]=id;local.Add(id,i);
                }
                for(int i=0;i<IndicesPerPanel;i++)
                {
                    int id=p<2?model.TriangleIndex((FrontPanelChassis.Panel)p,i):
                        model.TriangleIndex((MultiPanelChassis.Panel)(p-2),i);
                    indices[p,i]=local[id];
                }
                for(int i=0;i<IndicesPerPanel;i+=3)
                    for(int k=0;k<3;k++)
                    {
                        int a=nodes[p,indices[p,i+k]],b=nodes[p,indices[p,i+(k+1)%3]];
                        if(a==b||!links.TryGetValue(Key(a,b),out int edge)||edge<0)
                            throw new InvalidOperationException("Skin triangle requires unique physical edge");
                        edges[p,i+k]=edge;
                    }
            }
        }
        private static int Index(Panel panel)
        {int p=(int)panel;if(p<0||p>=5)throw new ArgumentOutOfRangeException(nameof(panel));return p;}
        public int NodeId(Panel panel,int vertex)=>nodes[Index(panel),vertex];
        public int TriangleIndex(Panel panel,int index)=>indices[Index(panel),index];
        public int EdgeBeam(Panel panel,int index)=>edges[Index(panel),index];
        public void CopyVertices(Panel panel,Vector3[] destination)=>CopyVertices(panel,destination,solver.Position);
        public void CopyVertices(Panel panel,Vector3[] destination,Func<int,Vector3> position)
        {
            if(destination==null||destination.Length!=VerticesPerPanel||position==null)throw new ArgumentException("Vertex buffer or pose");
            int p=Index(panel);
            for(int i=0;i<VerticesPerPanel;i++)destination[i]=position(nodes[p,i]);
        }
        // Caller owns reusable storage. Return the active index count;
        // entries beyond count are not valid and must never be rendered.
        public int CopyTriangles(Panel panel,int[] destination,bool hideBrokenEdges=true)
        {
            if(destination==null||destination.Length<IndicesPerPanel)throw new ArgumentException("Index buffer size");
            int p=Index(panel),count=0;
            for(int i=0;i<IndicesPerPanel;i+=3)
            {
                if(hideBrokenEdges&&(solver.IsBroken(edges[p,i])||solver.IsBroken(edges[p,i+1])||solver.IsBroken(edges[p,i+2])))continue;
                destination[count++]=indices[p,i];destination[count++]=indices[p,i+1];destination[count++]=indices[p,i+2];
            }
            return count;
        }
    }
}
