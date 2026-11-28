using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Synthetic fully braced cell lattice for solver research, not a vehicle frame.
    public static class NodeBeamLattice
    {
        public static int Index(int x, int y, int z, int cellsX, int cellsY)
            => x + (cellsX + 1) * (y + (cellsY + 1) * z);

        public static NodeBeamSolver Create(int cellsX, int cellsY, int cellsZ, float spacing,
            float nodeMass, float stiffness, float damping, bool anchorRear,
            float yieldStrain = .3f, float breakStrain = .9f, float plasticRate = 0f,
            float maxPlasticStrain = 0f)
        {
            if (cellsX < 1 || cellsX > 8 || cellsY < 1 || cellsY > 8 || cellsZ < 1 || cellsZ > 8)
                throw new ArgumentOutOfRangeException(nameof(cellsX), "Each lattice dimension must contain 1–8 cells.");
            if (float.IsNaN(spacing) || float.IsInfinity(spacing) || spacing <= 0f)
                throw new ArgumentOutOfRangeException(nameof(spacing));

            var nodes = new NodeBeamSolver.NodeSpec[(cellsX + 1) * (cellsY + 1) * (cellsZ + 1)];
            for (int z = 0; z <= cellsZ; z++)
            for (int y = 0; y <= cellsY; y++)
            for (int x = 0; x <= cellsX; x++)
            {
                int id = Index(x, y, z, cellsX, cellsY);
                nodes[id] = new NodeBeamSolver.NodeSpec(new Vector3(x, y, z) * spacing, nodeMass, anchorRear && z == 0);
            }

            // Each eight-corner cell has edge, face-diagonal and body-diagonal links.
            // Adjacent cells share node IDs and a single beam for each common pair.
            var beams = new List<NodeBeamSolver.BeamSpec>();
            var seen = new HashSet<long>();
            var corners = new int[8];
            for (int z = 0; z < cellsZ; z++)
            for (int y = 0; y < cellsY; y++)
            for (int x = 0; x < cellsX; x++)
            {
                int corner = 0;
                for (int dz = 0; dz <= 1; dz++)
                for (int dy = 0; dy <= 1; dy++)
                for (int dx = 0; dx <= 1; dx++)
                    corners[corner++] = Index(x + dx, y + dy, z + dz, cellsX, cellsY);

                for (int i = 0; i < corners.Length; i++)
                for (int j = i + 1; j < corners.Length; j++)
                {
                    int a = corners[i], b = corners[j];
                    long key = ((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);
                    if (!seen.Add(key)) continue;
                    beams.Add(new NodeBeamSolver.BeamSpec(a, b, stiffness, damping,
                        yieldStrain, breakStrain, plasticRate, maxPlasticStrain));
                }
            }
            return new NodeBeamSolver(nodes, beams.ToArray());
        }
    }
}
