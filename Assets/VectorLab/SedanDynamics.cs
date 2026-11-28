using System.Collections.Generic;
using UnityEngine;

namespace VectorLab
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class SedanDynamics : MonoBehaviour
    {
        public const float StepSeconds = 1f / 120f;
        public const float LaunchSpeed = 80f / 3.6f;
        public const float DryGrip = 1.02f;
        public const float WetGrip = .58f;
        public const float SplitGripBoundaryX = -35f;
        private static readonly float[] GearRatios = { 3.65f, 2.19f, 1.52f, 1.19f, .94f, .77f };
        private const float FinalDrive = 3.73f;

        public Rigidbody Body;
        public WheelCollider[] Wheels;
        public Transform[] WheelMeshes;

        public float Speed => Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up).magnitude;
        public float Rpm { get; private set; } = 850f;
        public int Gear { get; private set; } = 1;
        public float Grip { get; set; } = 1f;
        public bool SplitGrip { get; set; }
        public bool BrakeYawAssist { get; set; } = true;
        public float BrakeYawCorrection { get; private set; }
        public bool Abs { get; set; } = true;
        public bool TractionControl { get; set; } = true;
        public float PeakImpact { get; private set; }
        public float SteeringDamage { get; private set; }
        public float MaximumDent { get; private set; }
        public float MaximumHullRetreat => damagedHull?.MaximumRetreat ?? 0f;
        public float EngineDamage { get; private set; }
        public float DrivetrainDamage { get; private set; }
        public float EngineOutputScale => 1f - .72f * EngineDamage;
        public float DrivetrainTorqueScale => 1f - .60f * DrivetrainDamage;
        public float ShiftDuration => .22f + .55f * DrivetrainDamage;
        public bool FrontBumperDetached => detachedPanels[(int)BodyPanel.FrontBumper] != null;
        public bool RearBumperDetached => detachedPanels[(int)BodyPanel.RearBumper] != null;
        public bool IsDoorDetached(int index) => detachedPanels[(int)BodyPanel.LeftFrontDoor + index] != null;

        private float steering;
        private float shiftRemaining;
        private bool brakeHeld;
        private bool reverseRequested;
        private float? brakeHeading;
        private readonly float[] absBrakeScale = { 1f, 1f, 1f, 1f };
        private Mesh dentedMesh;
        private Mesh originalMesh;
        private readonly DetachedPanel[] detachedPanels = new DetachedPanel[6];
        private Vector3[] originalVertices;
        private Vector3[] vertices;
        private readonly List<Vector3> impactContacts = new(8);
        private DamagedHull damagedHull;
        private bool hullNeedsUpdate;
        private WheelCondition[] wheelConditions;

        public WheelCondition GetWheelCondition(int index) => wheelConditions[index];

        private void InitializeWheelConditions()
        {
            if (wheelConditions != null)
                return;

            wheelConditions = new WheelCondition[Wheels.Length];
            for (int index = 0; index < Wheels.Length; index++)
                wheelConditions[index] = new WheelCondition(Wheels[index], WheelMeshes[index]);
        }

        public void ResetPose(Vector3 position, float yaw = 0f)
        {
            InitializeWheelConditions();
            hullNeedsUpdate = false;
            damagedHull?.Reset();
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            Body.position = position;
            Body.rotation = heading;
            transform.SetPositionAndRotation(position, heading);
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.WakeUp();
            Rpm = 850f;
            Gear = 1;
            steering = shiftRemaining = PeakImpact = 0f;
            SteeringDamage = MaximumDent = 0f;
            EngineDamage = DrivetrainDamage = 0f;
            if (dentedMesh != null)
            {
                if (RemoveDetachedPanels())
                    RebuildBodyTriangles();
                System.Array.Copy(originalVertices, vertices, vertices.Length);
                UpdateBodyMesh();
            }
            brakeHeld = reverseRequested = false;
            brakeHeading = null;
            BrakeYawCorrection = 0f;
            System.Array.Fill(absBrakeScale, 1f);
            for (int index = 0; index < Wheels.Length; index++)
            {
                wheelConditions[index].Reset();
                var wheel = Wheels[index];
                wheel.motorTorque = 0f;
                wheel.brakeTorque = 0f;
                wheel.steerAngle = 0f;
                var forward = wheel.forwardFriction;
                var lateral = wheel.sidewaysFriction;
                forward.stiffness = Grip;
                lateral.stiffness = Grip;
                wheel.forwardFriction = forward;
                wheel.sidewaysFriction = lateral;
            }
        }

        public void Launch(float speed = LaunchSpeed, Vector3? direction = null)
        {
            Body.linearVelocity = (direction ?? transform.forward) * speed;
            Gear = 3;
            Rpm = speed / Wheels[2].radius * 30f / Mathf.PI * GearRatios[2] * FinalDrive;
        }

        public void ApplyControls(float throttle, float brake, float steer, bool handbrake, bool allowReverse)
        {
            ApplyHullDamage();
            float longitudinal = Vector3.Dot(Body.linearVelocity, transform.forward);
            if (brake > 0f && !brakeHeld)
                reverseRequested = allowReverse && Speed < .45f;
            brakeHeld = brake > 0f;
            if (!brakeHeld || throttle > 0f || !allowReverse)
                reverseRequested = false;

            if (reverseRequested)
            {
                Gear = -1;
                throttle = brake;
                brake = 0f;
            }
            else if (Gear == -1 && throttle > 0f)
            {
                if (longitudinal < -.5f)
                {
                    throttle = 0f;
                    brake = 1f;
                }
                else
                {
                    Gear = 1;
                }
            }

            if (brake > 0f || handbrake)
                throttle = 0f;

            float ratio = Gear < 0 ? -3.42f : GearRatios[Gear - 1];
            int drivenWheels = 0;
            float drivenRpm = 0f;
            for (int index = 2; index < Wheels.Length; index++)
            {
                if (wheelConditions[index].Detached)
                    continue;

                drivenRpm += Wheels[index].rpm;
                drivenWheels++;
            }
            float coupledRpm = drivenWheels == 0 ? 0f : Mathf.Abs(drivenRpm / drivenWheels * ratio * FinalDrive);
            float targetRpm = Mathf.Clamp(Mathf.Max(coupledRpm, 850f + throttle * 850f), 850f, 7400f);
            Rpm = Mathf.MoveTowards(Rpm, targetRpm, 4200f * StepSeconds);

            shiftRemaining = Mathf.Max(0f, shiftRemaining - StepSeconds);
            if (Gear > 0 && shiftRemaining == 0f)
            {
                if (Gear < GearRatios.Length && Rpm > (throttle > .5f ? 6100f : 3200f))
                {
                    Gear++;
                    shiftRemaining = ShiftDuration;
                }
                else if (Gear > 1 && Rpm < (throttle > .5f ? 2300f : 1350f))
                {
                    Gear--;
                    shiftRemaining = ShiftDuration;
                }
            }

            steering = Mathf.MoveTowards(steering, steer, 3.6f * StepSeconds);
            float degrees = steering * 33f / (1f + Speed * .035f);
            float engineTorque = EngineOutputScale * (155f + 155f * Mathf.Exp(-Mathf.Pow((Rpm - 3900f) / 2400f, 2f)));
            float driveTorque = shiftRemaining > 0f || Rpm >= 7200f
                ? 0f : throttle * engineTorque * ratio * FinalDrive * .91f * DrivetrainTorqueScale / 2f;

            UpdateBrakeYawAssist(brake, steer, handbrake);
            for (int index = 0; index < Wheels.Length; index++)
            {
                var wheel = Wheels[index];
                var condition = wheelConditions[index];
                if (condition.Detached)
                    continue;
                condition.Step();
                bool front = index < 2;
                bool grounded = wheel.GetGroundHit(out WheelHit hit);
                float surfaceGrip = SplitGrip && grounded ? GripAt(hit.point.x) : Grip;
                float grip = surfaceGrip * condition.GripScale;
                var forward = wheel.forwardFriction;
                var lateral = wheel.sidewaysFriction;
                forward.stiffness = grip;
                lateral.stiffness = grip;
                wheel.forwardFriction = forward;
                wheel.sidewaysFriction = lateral;

                float slip = grounded ? Mathf.Abs(hit.forwardSlip) : 0f;
                wheel.steerAngle = front ? degrees + SteeringDamage : 0f;
                wheel.motorTorque = front ? 0f : driveTorque *
                    (TractionControl && slip > .35f && Speed > 2f ? .45f : 1f);

                float serviceBrake = brake * (front ? 1800f : 1050f);
                float groundSpeed = grounded ? Mathf.Abs(Vector3.Dot(Body.GetPointVelocity(hit.point), hit.forwardDir)) : 0f;
                if (Abs && serviceBrake > 0f && groundSpeed > 2.5f)
                {
                    float treadSpeed = Mathf.Abs(wheel.rpm) * wheel.radius * (Mathf.PI / 30f);
                    float brakingSlip = 1f - treadSpeed / groundSpeed;
                    if (brakingSlip > forward.extremumSlip)
                        absBrakeScale[index] = 0f;
                    else if (brakingSlip < forward.extremumSlip * .65f)
                        absBrakeScale[index] = Mathf.MoveTowards(absBrakeScale[index], 1f, 15f * StepSeconds);
                    serviceBrake *= absBrakeScale[index];
                }
                else
                {
                    absBrakeScale[index] = 1f;
                }
                if (grounded)
                {
                    float side = index % 2 == 0 ? -1f : 1f;
                    serviceBrake *= 1f - Mathf.Max(0f, side * BrakeYawCorrection);
                }
                wheel.brakeTorque = serviceBrake + (!front && handbrake ? 2400f : 0f);
            }

            Vector3 velocity = Body.linearVelocity;
            Body.AddForce(-.5f * 1.225f * .68f * velocity.magnitude * velocity);
        }

        private static float GripAt(float x) => x < SplitGripBoundaryX ? WetGrip : DryGrip;

        private void UpdateBrakeYawAssist(float brake, float steer, bool handbrake)
        {
            if (!SplitGrip || !BrakeYawAssist || !Abs || brake <= .05f || handbrake || Mathf.Abs(steer) > .05f || Speed < 2.5f)
            {
                brakeHeading = null;
                BrakeYawCorrection = 0f;
                return;
            }

            float heading = Body.rotation.eulerAngles.y;
            brakeHeading ??= heading;
            float headingError = Mathf.DeltaAngle(brakeHeading.Value, heading) * Mathf.Deg2Rad;
            float yawRate = Body.angularVelocity.y;
            float correction = Mathf.Clamp(1.6f * headingError + 1.1f * yawRate, -.85f, .85f);
            BrakeYawCorrection = Mathf.MoveTowards(BrakeYawCorrection, correction, 8f * StepSeconds);
        }

        private void LateUpdate()
        {
            for (int index = 0; index < Wheels.Length; index++)
            {
                if (!Wheels[index].enabled)
                    continue;

                Wheels[index].GetWorldPose(out Vector3 position, out Quaternion rotation);
                WheelMeshes[index].SetPositionAndRotation(position, rotation);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount == 0)
                return;

            float impulse = collision.impulse.magnitude;
            PeakImpact = Mathf.Max(PeakImpact, impulse);
            if (impulse < 2500f)
                return;

            impactContacts.Clear();
            Vector3 point = Vector3.zero, normal = Vector3.zero;
            for (int index = 0; index < collision.contactCount; index++)
            {
                ContactPoint contact = collision.GetContact(index);
                if (Mathf.Abs(contact.normal.y) < .7f)
                {
                    Vector3 local = transform.InverseTransformPoint(contact.point);
                    impactContacts.Add(local);
                    point += local;
                    normal += contact.normal;
                }
            }

            if (impactContacts.Count == 0)
                return;

            Vector3 center = point / impactContacts.Count;
            Vector3 inward = transform.InverseTransformDirection(normal.normalized);
            if (collision.collider is BoxCollider barrier)
            {
                // A continuous collision can start with one contact even when the wall covers the bumper.
                // Extend the footprint only where the actual barrier is close to the body surface.
                if (IsEndImpact(center, inward))
                {
                    for (int station = -4; station <= 4; station++)
                        AddBarrierContact(barrier, new Vector3(station * .2f, center.y, Mathf.Sign(center.z) * 2.225f));
                }
                else if (IsSideImpact(center, inward))
                {
                    for (int station = -8; station <= 8; station++)
                        AddBarrierContact(barrier, new Vector3(Mathf.Sign(center.x) * .895f, center.y, station * .25f));
                }
            }
            DeformImpact(center, inward, impulse);
        }

        private void AddBarrierContact(BoxCollider barrier, Vector3 point)
        {
            Vector3 world = transform.TransformPoint(point);
            if ((barrier.ClosestPoint(world) - world).sqrMagnitude <= .13f * .13f)
                impactContacts.Add(point);
        }

        private static bool IsEndImpact(Vector3 center, Vector3 inward) =>
            Mathf.Abs(center.z) > 1.55f && Mathf.Sign(center.z) * inward.z < -.72f;

        private static bool IsSideImpact(Vector3 center, Vector3 inward) =>
            Mathf.Abs(center.x) > .50f && Mathf.Sign(center.x) * inward.x < -.72f;

        public void ApplyImpact(Vector3 localPoint, Vector3 inward, float impulse)
        {
            impactContacts.Clear();
            impactContacts.Add(localPoint);
            DeformImpact(localPoint, inward, impulse);
        }

        private void DeformImpact(Vector3 center, Vector3 inward, float impulse)
        {
            if (impulse < 2500f || inward.sqrMagnitude < .5f)
                return;

            if (dentedMesh == null)
            {
                var bodyMesh = GetComponent<MeshFilter>();
                originalMesh = bodyMesh.sharedMesh;
                dentedMesh = Instantiate(originalMesh);
                dentedMesh.MarkDynamic();
                bodyMesh.sharedMesh = dentedMesh;
                originalVertices = originalMesh.vertices;
                vertices = dentedMesh.vertices;
            }

            float amount = Mathf.Min(.42f, (impulse - 2500f) / 65000f);
            bool end = IsEndImpact(center, inward);
            bool side = IsSideImpact(center, inward);
            bool front = end && center.z > 0f;
            for (int index = 0; index < vertices.Length; index++)
            {
                Vector3 vertex = originalVertices[index];
                float contactWeight = 0f, widthWeight = 0f;
                foreach (Vector3 contact in impactContacts)
                {
                    Vector3 delta = vertex - contact;
                    if (end)
                        delta.x *= 1.7f;
                    contactWeight = Mathf.Max(contactWeight, Mathf.Clamp01(1f - delta.magnitude / 1.35f));
                    if (end)
                        widthWeight = Mathf.Max(widthWeight, Mathf.Clamp01(1f - Mathf.Abs(vertex.x - contact.x) / .52f));
                    else if (side)
                        widthWeight = Mathf.Max(widthWeight, Mathf.Clamp01(1f - Mathf.Abs(vertex.z - contact.z) / .55f));
                }

                float crush = end ? Mathf.Clamp01((vertex.z * Mathf.Sign(center.z) - .6f) / 1.65f)
                    : Mathf.Clamp01((vertex.x * Mathf.Sign(center.x) - .24f) / .65f);
                float depth = Mathf.Max(contactWeight * contactWeight, widthWeight * crush * crush);
                float hoodFold = front ? widthWeight * Mathf.Clamp01((vertex.y + .04f) / .18f)
                    * Mathf.Sin(Mathf.PI * Mathf.Clamp01((vertex.z - 1.08f) / 1.15f)) : 0f;
                Vector3 offset = vertices[index] - vertex + amount * (inward * depth + Vector3.up * (.34f * hoodFold));
                offset = Vector3.ClampMagnitude(offset, .42f);
                vertices[index] = vertex + offset;
                MaximumDent = Mathf.Max(MaximumDent, offset.magnitude);
            }

            if (center.z > .55f && Mathf.Abs(center.x) > .35f)
                SteeringDamage = Mathf.Clamp(SteeringDamage + Mathf.Sign(center.x) * amount * 14f, -5f, 5f);
            DamageWheels(impulse, inward);
            DamagePowertrain(center, inward, impulse);
            bool detached = false;
            if (end && impulse >= 26000f)
                detached = DetachPanel(front ? BodyPanel.FrontBumper : BodyPanel.RearBumper, center, inward);
            else if (side && impulse >= 30000f)
                detached = DetachDoors(center, inward);
            if (detached)
                RebuildBodyTriangles();
            UpdateBodyMesh();
            hullNeedsUpdate = true;
        }

        private void ApplyHullDamage()
        {
            if (!hullNeedsUpdate)
                return;

            hullNeedsUpdate = false;
            if (damagedHull == null)
            {
                BoxCollider lowerBody = null;
                foreach (var box in GetComponents<BoxCollider>())
                    if (lowerBody == null || box.size.z > lowerBody.size.z)
                        lowerBody = box;
                if (lowerBody == null)
                    return;
                damagedHull = new DamagedHull(lowerBody);
            }

            if (!damagedHull.Apply(originalVertices, vertices))
                return;

            foreach (var panel in detachedPanels)
                damagedHull.IgnoreDebris(panel?.Body);
            foreach (var wheel in wheelConditions)
                damagedHull.IgnoreDebris(wheel.DetachedBody);
        }

        internal Rigidbody DetachedPanelBody(BodyPanel panel) => detachedPanels[(int)panel]?.Body;

        private bool DetachDoors(Vector3 center, Vector3 inward)
        {
            bool left = center.x < 0f;
            bool front = false, rear = false;
            foreach (Vector3 contact in impactContacts)
            {
                front |= Mathf.Abs(contact.z - .45f) <= .50f;
                rear |= Mathf.Abs(contact.z + .45f) <= .50f;
            }

            bool detached = front && DetachPanel(left ? BodyPanel.LeftFrontDoor : BodyPanel.RightFrontDoor, center, inward);
            if (rear)
                detached |= DetachPanel(left ? BodyPanel.LeftRearDoor : BodyPanel.RightRearDoor, center, inward);
            return detached;
        }

        private bool DetachPanel(BodyPanel panel, Vector3 center, Vector3 inward)
        {
            int index = (int)panel;
            if (detachedPanels[index] != null)
                return false;

            detachedPanels[index] = DetachedPanel.Spawn(this, originalMesh, originalVertices, vertices, panel, center, inward);
            return detachedPanels[index] != null;
        }

        private void RebuildBodyTriangles()
        {
            for (int panel = 0; panel < originalMesh.subMeshCount; panel++)
            {
                int[] triangles = originalMesh.GetTriangles(panel);
                var remaining = new List<int>(triangles.Length);
                for (int index = 0; index < triangles.Length; index += 3)
                {
                    int a = triangles[index], b = triangles[index + 1], c = triangles[index + 2];
                    if (IsTriangleDetached(a, b, c))
                        continue;
                    remaining.Add(a);
                    remaining.Add(b);
                    remaining.Add(c);
                }
                dentedMesh.SetTriangles(remaining, panel, false);
            }
        }

        private bool IsTriangleDetached(int a, int b, int c)
        {
            for (int index = 0; index < detachedPanels.Length; index++)
                if (detachedPanels[index] != null && DetachedPanel.IncludesTriangle(originalVertices, a, b, c, (BodyPanel)index))
                    return true;
            return false;
        }

        private bool RemoveDetachedPanels()
        {
            bool removed = false;
            for (int index = 0; index < detachedPanels.Length; index++)
            {
                if (detachedPanels[index] == null)
                    continue;
                detachedPanels[index].Remove();
                detachedPanels[index] = null;
                removed = true;
            }
            return removed;
        }

        private void DamagePowertrain(Vector3 center, Vector3 inward, float impulse)
        {
            float severity = Mathf.Clamp01((impulse - 6500f) / 30000f);
            if (center.z > 1.30f && inward.z < -.56f)
                EngineDamage = Mathf.Clamp01(EngineDamage + severity * Mathf.Lerp(1f, .55f, Mathf.Abs(center.x) / .9f));
            else if (center.z < -1.25f && inward.z > .56f)
                DrivetrainDamage = Mathf.Clamp01(DrivetrainDamage + severity * Mathf.Lerp(1f, .65f, Mathf.Abs(center.x) / .9f));
        }

        private void DamageWheels(float impulse, Vector3 inward)
        {
            float severity = Mathf.Clamp01((impulse - 4500f) / 26000f);
            if (severity <= 0f)
                return;

            InitializeWheelConditions();
            for (int index = 0; index < Wheels.Length; index++)
            {
                var condition = wheelConditions[index];
                if (condition.Detached)
                    continue;

                Vector3 mount = transform.InverseTransformPoint(Wheels[index].transform.position);
                float proximity = 0f;
                foreach (Vector3 contact in impactContacts)
                {
                    Vector3 delta = contact - mount;
                    delta.x *= 1.35f;
                    proximity = Mathf.Max(proximity, Mathf.Clamp01(1f - delta.magnitude / 1.55f));
                }

                if (proximity > 0f)
                {
                    condition.ApplyDamage(severity * proximity);
                    if (condition.Damage >= .72f)
                        condition.Detach(this, index, transform.TransformDirection(inward));
                }
            }
        }

        private void UpdateBodyMesh()
        {
            dentedMesh.vertices = vertices;
            dentedMesh.RecalculateNormals();
            dentedMesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            RemoveDetachedPanels();
            if (wheelConditions != null)
                foreach (var condition in wheelConditions)
                    condition.ClearDebris();
            if (dentedMesh == null)
                return;
            if (Application.isPlaying)
                Destroy(dentedMesh);
            else
                DestroyImmediate(dentedMesh);
        }
    }
}
