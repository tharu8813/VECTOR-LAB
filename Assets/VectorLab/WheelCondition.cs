using UnityEngine;

namespace VectorLab
{
    public sealed class WheelCondition
    {
        private readonly WheelCollider wheel;
        private readonly JointSpring originalSpring;
        private readonly float originalRadius;
        private readonly Transform wheelVisual;
        private readonly Transform tyreMesh;
        private readonly Vector3 originalTyreScale;

        public float Damage { get; private set; }
        public float Pressure { get; private set; } = 1f;
        public bool Punctured => !Detached && Damage >= .23f;
        public bool Detached => DetachedBody != null;
        public float GripScale => Detached ? 0f : (1f - .25f * Damage) * Mathf.Lerp(.52f, 1f, Pressure);
        internal Rigidbody DetachedBody { get; private set; }

        internal WheelCondition(WheelCollider wheel, Transform wheelVisual)
        {
            this.wheel = wheel;
            originalSpring = wheel.suspensionSpring;
            originalRadius = wheel.radius;
            this.wheelVisual = wheelVisual;
            tyreMesh = wheelVisual.Find("Tyre");
            if (tyreMesh != null)
                originalTyreScale = tyreMesh.localScale;
        }

        internal void ApplyDamage(float amount)
        {
            Damage = Mathf.Clamp01(Damage + amount);
            JointSpring spring = originalSpring;
            spring.spring *= 1f - .65f * Damage;
            spring.damper *= 1f - .45f * Damage;
            wheel.suspensionSpring = spring;
        }

        internal void Detach(SedanDynamics car, int index, Vector3 impactDirection)
        {
            wheel.GetWorldPose(out Vector3 position, out Quaternion rotation);
            var debris = Object.Instantiate(wheelVisual.gameObject, position, rotation);
            debris.name = "Detached " + wheelVisual.name;
            var collider = debris.AddComponent<SphereCollider>();
            collider.radius = wheel.radius;
            DetachedBody = debris.AddComponent<Rigidbody>();
            DetachedBody.mass = 22f;
            DetachedBody.linearDamping = .25f;
            DetachedBody.angularDamping = .5f;
            DetachedBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            DetachedBody.interpolation = RigidbodyInterpolation.Interpolate;
            foreach (var attachedCollider in car.GetComponentsInChildren<Collider>())
                if (attachedCollider.enabled)
                    Physics.IgnoreCollision(collider, attachedCollider);

            Vector3 outward = car.transform.right * (index % 2 == 0 ? -1f : 1f);
            float axleDirection = index < 2 ? 1f : -1f;
            DetachedBody.linearVelocity = Vector3.ClampMagnitude(car.Body.GetPointVelocity(position), 4f) +
                1.25f * outward + 1.7f * axleDirection * car.transform.forward + impactDirection + 2f * Vector3.up;
            DetachedBody.angularVelocity = (rotation * Vector3.right) * Mathf.Clamp(wheel.rpm * Mathf.PI / 30f, -18f, 18f)
                + Vector3.up * (2f * axleDirection);
            wheel.motorTorque = 0f;
            wheel.brakeTorque = 0f;
            wheel.enabled = false;
            wheelVisual.gameObject.SetActive(false);
        }

        internal void Step()
        {
            if (!Punctured || Pressure <= .22f)
                return;

            Pressure = Mathf.MoveTowards(Pressure, .22f, .32f * SedanDynamics.StepSeconds);
            SetRadiusScale(Mathf.Lerp(.85f, 1f, Pressure));
        }

        internal void Reset()
        {
            ClearDebris();
            Damage = 0f;
            Pressure = 1f;
            wheel.enabled = true;
            wheelVisual.gameObject.SetActive(true);
            wheel.suspensionSpring = originalSpring;
            SetRadiusScale(1f);
        }

        internal void ClearDebris()
        {
            if (DetachedBody == null)
                return;

            var debris = DetachedBody.gameObject;
            DetachedBody = null;
            if (Application.isPlaying)
            {
                debris.SetActive(false);
                Object.Destroy(debris);
            }
            else
            {
                Object.DestroyImmediate(debris);
            }
        }

        private void SetRadiusScale(float scale)
        {
            wheel.radius = originalRadius * scale;
            if (tyreMesh != null)
                tyreMesh.localScale = new Vector3(originalTyreScale.x * scale, originalTyreScale.y, originalTyreScale.z * scale);
        }
    }
}
