using System.Collections.Generic;
using UnityEngine;

namespace VectorLab
{
    internal enum BodyPanel
    {
        FrontBumper,
        RearBumper,
        LeftFrontDoor,
        RightFrontDoor,
        LeftRearDoor,
        RightRearDoor
    }

    internal sealed class DetachedPanel
    {
        public Rigidbody Body { get; }
        private readonly Mesh mesh;

        private DetachedPanel(Rigidbody body, Mesh mesh)
        {
            Body = body;
            this.mesh = mesh;
        }

        public static bool IncludesTriangle(Vector3[] vertices, int a, int b, int c, BodyPanel panel) =>
            IncludesVertex(vertices[a], panel) && IncludesVertex(vertices[b], panel) && IncludesVertex(vertices[c], panel);

        private static bool IncludesVertex(Vector3 point, BodyPanel panel)
        {
            if (panel == BodyPanel.FrontBumper || panel == BodyPanel.RearBumper)
                return (panel == BodyPanel.FrontBumper ? point.z : -point.z) >= 2.04f && point.y <= .14f;

            float side = panel is BodyPanel.LeftFrontDoor or BodyPanel.LeftRearDoor ? -1f : 1f;
            float length = panel is BodyPanel.LeftFrontDoor or BodyPanel.RightFrontDoor ? point.z : -point.z;
            return side * point.x >= .78f && point.y >= -.38f && point.y <= .23f && length >= 0f && length <= .9f;
        }

        public static DetachedPanel Spawn(SedanDynamics car, Mesh source, Vector3[] original, Vector3[] deformed,
            BodyPanel part, Vector3 localImpact, Vector3 inward)
        {
            var points = new List<Vector3>();
            var panels = new List<int>[source.subMeshCount];
            for (int panel = 0; panel < panels.Length; panel++)
            {
                panels[panel] = new List<int>();
                int[] triangles = source.GetTriangles(panel);
                for (int index = 0; index < triangles.Length; index += 3)
                {
                    int a = triangles[index], b = triangles[index + 1], c = triangles[index + 2];
                    if (!IncludesTriangle(original, a, b, c, part))
                        continue;

                    // The torn panel can be seen from both sides after it leaves the car.
                    AddTriangle(points, panels[panel], deformed[a], deformed[b], deformed[c]);
                    AddTriangle(points, panels[panel], deformed[c], deformed[b], deformed[a]);
                }
            }
            if (points.Count == 0)
                return null;

            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 point in points)
                bounds.Encapsulate(point);
            Vector3 center = bounds.center;
            for (int index = 0; index < points.Count; index++)
                points[index] -= center;

            string name = part switch
            {
                BodyPanel.FrontBumper => "Detached front bumper",
                BodyPanel.RearBumper => "Detached rear bumper",
                BodyPanel.LeftFrontDoor => "Detached FL door skin",
                BodyPanel.RightFrontDoor => "Detached FR door skin",
                BodyPanel.LeftRearDoor => "Detached RL door skin",
                _ => "Detached RR door skin"
            };
            var mesh = new Mesh { name = name + " mesh", subMeshCount = panels.Length };
            mesh.SetVertices(points);
            for (int panel = 0; panel < panels.Length; panel++)
                mesh.SetTriangles(panels[panel], panel, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            bool door = (int)part >= (int)BodyPanel.LeftFrontDoor;
            bool front = part == BodyPanel.FrontBumper || part is BodyPanel.LeftFrontDoor or BodyPanel.RightFrontDoor;
            var debris = new GameObject(name);
            Transform carTransform = car.transform;
            Vector3 direction = carTransform.TransformDirection(inward);
            Vector3 position = carTransform.TransformPoint(center);
            Vector3 separation = door ? -direction * .20f + Vector3.up * .09f
                : direction * .06f + Vector3.up * .06f;
            debris.transform.SetPositionAndRotation(position + separation, carTransform.rotation);
            debris.AddComponent<MeshFilter>().sharedMesh = mesh;
            debris.AddComponent<MeshRenderer>().sharedMaterials = car.GetComponent<MeshRenderer>().sharedMaterials;
            var collider = debris.AddComponent<BoxCollider>();
            collider.size = Vector3.Max(bounds.size, new Vector3(.10f, .08f, .10f));
            var body = debris.AddComponent<Rigidbody>();
            body.mass = door ? 11f : 7f;
            body.linearDamping = .4f;
            body.angularDamping = .6f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            foreach (var attachedCollider in car.GetComponentsInChildren<Collider>())
                if (attachedCollider.enabled)
                    Physics.IgnoreCollision(collider, attachedCollider);

            Vector3 exit;
            Vector3 spin;
            if (door)
            {
                exit = -direction * 1.5f + carTransform.forward * (front ? 2.8f : -2.8f) + Vector3.up * 2.2f;
                spin = new Vector3(.8f, 1.1f, 4f * Mathf.Sign(center.x));
            }
            else
            {
                float exitSide = Mathf.Abs(localImpact.x) > .15f ? Mathf.Sign(localImpact.x) : front ? 1f : -1f;
                exit = direction * .9f + carTransform.right * (3.2f * exitSide) + Vector3.up * 2.6f;
                spin = new Vector3(3.1f, 3f * localImpact.x, 0f);
            }
            body.linearVelocity = Vector3.ClampMagnitude(car.Body.GetPointVelocity(position), 3.5f) + exit;
            body.angularVelocity = carTransform.TransformDirection(spin);
            return new DetachedPanel(body, mesh);
        }

        private static void AddTriangle(List<Vector3> points, List<int> indices, Vector3 a, Vector3 b, Vector3 c)
        {
            indices.Add(points.Count);
            indices.Add(points.Count + 1);
            indices.Add(points.Count + 2);
            points.Add(a);
            points.Add(b);
            points.Add(c);
        }

        public void Remove()
        {
            if (Application.isPlaying)
            {
                if (Body != null)
                {
                    Body.gameObject.SetActive(false);
                    Object.Destroy(Body.gameObject);
                }
                Object.Destroy(mesh);
            }
            else
            {
                if (Body != null)
                    Object.DestroyImmediate(Body.gameObject);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
