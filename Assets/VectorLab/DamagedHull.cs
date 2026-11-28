using UnityEngine;

namespace VectorLab
{
    internal sealed class DamagedHull
    {
        private readonly BoxCollider original;
        private readonly BoxCollider[] sections = new BoxCollider[6];

        public float MaximumRetreat { get; private set; }

        public DamagedHull(BoxCollider original)
        {
            this.original = original;
        }

        public bool Apply(Vector3[] originalVertices, Vector3[] deformedVertices)
        {
            Vector3 min = original.center - original.size * .5f;
            Vector3 max = original.center + original.size * .5f;
            float middleLength = original.size.z * .146f;
            float[] ends = { min.z, original.center.z - middleLength, original.center.z + middleLength, max.z };
            var bounds = new Bounds[sections.Length];
            MaximumRetreat = 0f;
            for (int row = 0; row < 3; row++)
            for (int side = 0; side < 2; side++)
            {
                bool right = side == 1;
                Vector3 low = new Vector3(right ? original.center.x : min.x, min.y, ends[row]);
                Vector3 high = new Vector3(right ? max.x : original.center.x, max.y, ends[row + 1]);
                float lateral = Retreat(originalVertices, deformedVertices, low, high, 0, right ? 1f : -1f);
                if (right)
                    high.x -= lateral;
                else
                    low.x += lateral;

                float longitudinal = 0f;
                if (row != 1)
                {
                    // Use the original section span when sampling the bumper-facing surface.
                    Vector3 sampleMin = new Vector3(right ? original.center.x : min.x, min.y, low.z);
                    Vector3 sampleMax = new Vector3(right ? max.x : original.center.x, max.y, high.z);
                    longitudinal = Retreat(originalVertices, deformedVertices, sampleMin, sampleMax, 2, row == 2 ? 1f : -1f);
                    if (row == 2)
                        high.z -= longitudinal;
                    else
                        low.z += longitudinal;
                }

                MaximumRetreat = Mathf.Max(MaximumRetreat, Mathf.Max(lateral, longitudinal));
                bounds[row * 2 + side].SetMinMax(low, high);
            }

            if (MaximumRetreat < .02f && original.enabled)
            {
                MaximumRetreat = 0f;
                return false;
            }

            for (int index = 0; index < sections.Length; index++)
            {
                if (sections[index] == null)
                {
                    var section = original.gameObject.AddComponent<BoxCollider>();
                    section.enabled = false;
                    section.sharedMaterial = original.sharedMaterial;
                    section.contactOffset = original.contactOffset;
                    sections[index] = section;
                }

                sections[index].center = bounds[index].center;
                sections[index].size = bounds[index].size;
            }

            original.enabled = false;
            foreach (var section in sections)
                section.enabled = true;
            return true;
        }

        private static float Retreat(Vector3[] original, Vector3[] deformed, Vector3 min, Vector3 max, int axis, float sign)
        {
            int across = axis == 0 ? 2 : 0;
            float face = sign * (sign < 0f ? min[axis] : max[axis]);
            float originalEdge = float.NegativeInfinity;
            float damagedEdge = float.NegativeInfinity;
            for (int index = 0; index < original.Length; index++)
            {
                Vector3 point = original[index];
                if (point.y < min.y - .05f || point.y > max.y + .1f ||
                    point[across] < min[across] - .075f || point[across] > max[across] + .075f ||
                    sign * point[axis] < face - .18f)
                    continue;

                originalEdge = Mathf.Max(originalEdge, sign * point[axis]);
                damagedEdge = Mathf.Max(damagedEdge, sign * deformed[index][axis]);
            }

            return float.IsNegativeInfinity(originalEdge) ? 0f : Mathf.Clamp(originalEdge - damagedEdge, 0f, .42f);
        }

        public void IgnoreDebris(Rigidbody debris)
        {
            if (debris == null || !debris.TryGetComponent(out Collider collider))
                return;

            foreach (var section in sections)
                Physics.IgnoreCollision(collider, section);
        }

        public void Reset()
        {
            foreach (var section in sections)
                if (section != null)
                    section.enabled = false;
            original.enabled = true;
            MaximumRetreat = 0f;
        }
    }
}
