using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Uniform grid over sphere centers. Cell width = largest participating diameter.
    // Overlapping spheres necessarily lie in the same or one of 26 adjacent cells.
    // Rebuild each sweep; returned sorted list is reused and invalidated on next Build.
    public sealed class SpatialContactHash
    {
        private readonly float[] radii;
        private readonly double width;
        private readonly (int, int, int)[] cells;
        private readonly int[] next;
        private readonly Dictionary<(int,int,int),int> heads = new Dictionary<(int,int,int),int>();
        private readonly List<long> pairs = new List<long>();
        public const int MaximumCandidates = 2000000;

        public SpatialContactHash(float[] nodeRadii)
        {
            if (nodeRadii == null || nodeRadii.Length > 8192) throw new ArgumentException("Invalid hash node count.");
            radii = (float[])nodeRadii.Clone();
            float largest = 0;
            foreach (float radius in radii)
            {
                if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0 || radius > float.MaxValue / 2)
                    throw new ArgumentException("Invalid sphere radius.");
                largest = Mathf.Max(largest, radius);
            }
            width = largest > 0 ? 2.0 * largest : 1;
            cells = new (int,int,int)[radii.Length];
            next = new int[radii.Length];
        }

        private int Coordinate(float value)
        {
            double q = Math.Floor(value / width);
            if (double.IsNaN(q) || double.IsInfinity(q) || q < -1000000000 || q > 1000000000)
                throw new InvalidOperationException("Spatial cell index outside research envelope.");
            return (int)q;
        }

        public IReadOnlyList<long> Build(Vector3[] positions)
        {
            if (positions == null || positions.Length != radii.Length)
                throw new ArgumentException("Hash position count mismatch.");
            heads.Clear(); pairs.Clear();
            for (int i = 0; i < radii.Length; i++)
            {
                if (radii[i] == 0) continue;
                var p = positions[i];
                var cell = (Coordinate(p.x), Coordinate(p.y), Coordinate(p.z));
                cells[i] = cell;
                next[i] = heads.TryGetValue(cell, out int first) ? first : -1;
                heads[cell] = i;
            }
            for (int i = 0; i < radii.Length; i++)
            {
                if (radii[i] == 0) continue;
                var (x,y,z) = cells[i];
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (!heads.TryGetValue((x+dx,y+dy,z+dz), out int j)) continue;
                    for (; j >= 0; j = next[j])
                    {
                        if (j <= i) continue;
                        if (pairs.Count >= MaximumCandidates)
                            throw new InvalidOperationException("Dense self-contact candidate budget exceeded.");
                        pairs.Add(((long)i << 32) | (uint)j);
                    }
                }
            }
            pairs.Sort();
            return pairs;
        }
    }
}
