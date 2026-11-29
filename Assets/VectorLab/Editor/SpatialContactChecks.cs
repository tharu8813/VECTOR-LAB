using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class SpatialContactChecks
    {
        internal static void Run()
        {
            // Mixed radii, negative coordinates, disabled nodes and cell crossings.
            var random = new System.Random(374);
            var points = new Vector3[256];
            var radii = new float[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector3((float)random.NextDouble()*4-2,
                    (float)random.NextDouble()*4-2,(float)random.NextDouble()*4-2);
                radii[i] = i % 13 == 0 ? 0 : .05f + (float)random.NextDouble()*.2f;
            }
            var hash = new SpatialContactHash(radii);
            for (int frame = 0; frame < 4; frame++)
            {
                var list = hash.Build(points);
                var keys = new HashSet<long>(list);
                Require(keys.Count == list.Count, "Duplicate broadphase pair.");
                for (int i = 1; i < list.Count; i++) Require(list[i-1] < list[i], "Unsorted broadphase pairs.");
                for (int a = 0; a < points.Length; a++)
                for (int b = a+1; b < points.Length; b++)
                    if (radii[a] > 0 && radii[b] > 0 && Vector3.Distance(points[a],points[b]) <= radii[a]+radii[b])
                        Require(keys.Contains(((long)a << 32) | (uint)b), "Broadphase missed overlap.");
                for (int i = 0; i < points.Length; i++) points[i] += new Vector3(.17f,-.13f,.09f)*(i%3-1);
            }
            var hashed = Stack(true);
            var brute = Stack(false);
            for (int i = 0; i < 120; i++)
            {
                hashed.Step(1f/120,8,Vector3.down*9.81f);
                brute.Step(1f/120,8,Vector3.down*9.81f);
                for (int j = 0; j < 3; j++)
                    Require((hashed.Position(j)-brute.Position(j)).magnitude < 1e-5f &&
                        (hashed.Velocity(j)-brute.Velocity(j)).magnitude < 1e-5f, "Stack reference mismatch.");
                Require(Math.Abs(hashed.TotalContactKineticLoss-brute.TotalContactKineticLoss)<.001,
                    "Stack energy reference mismatch.");
            }
            int small = Grid(8), large = Grid(16), biggest = Grid(20);
            Require(small == 5068 && large == 46620 && biggest == 93556, "Grid candidate count mismatch.");
            var largeNodes = new NodeBeamSolver.NodeSpec[4096];
            for (int i = 0; i < largeNodes.Length; i++)
                largeNodes[i] = new NodeBeamSolver.NodeSpec(new Vector3(i%16,(i/16)%16,i/256),1,false,.125f);
            var solver = new NodeBeamSolver(largeNodes,Array.Empty<NodeBeamSolver.BeamSpec>(),
                selfContactSettings:new SelfContactSettings(iterations:1));
            solver.Step(1f/120,1,Vector3.zero);
            Require(solver.LastSelfCandidateCount == 0 && solver.TotalSelfCandidateChecks == 0 &&
                solver.SelfContactImpulseCount == 0, "Sparse large solver fixture failed.");
            solver.Reset();
            Require(solver.LastSelfCandidateCount == 0 && solver.TotalSelfCandidateChecks == 0, "Hash reset failed.");
            Debug.Log($"VECTOR LAB SPATIAL CONTACT PASS | 512: {small} | 4096: {large} | 8000: {biggest}");
        }

        private static int Grid(int side)
        {
            int n = side*side*side;
            var p = new Vector3[n]; var radii = new float[n];
            for (int i = 0; i < n; i++)
            {
                p[i] = new Vector3(i%side,(i/side)%side,i/(side*side))*.25f;
                radii[i] = .125f;
            }
            return new SpatialContactHash(radii).Build(p).Count;
        }

        private static NodeBeamSolver Stack(bool spatial) => new NodeBeamSolver(new[] {
            new NodeBeamSolver.NodeSpec(Vector3.up*.2f,2,false,.2f),
            new NodeBeamSolver.NodeSpec(Vector3.up*.6f,2,false,.2f),
            new NodeBeamSolver.NodeSpec(Vector3.up*1.01f,2,false,.2f)
        },Array.Empty<NodeBeamSolver.BeamSpec>(),
            contactPlanes:new[] {new StaticPlaneContact(Vector3.up,0,0)},
            selfContactSettings:new SelfContactSettings(iterations:8,useSpatialHash:spatial));
        private static void Require(bool condition,string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
