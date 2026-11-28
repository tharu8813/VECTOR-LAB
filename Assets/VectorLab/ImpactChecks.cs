#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using UnityEngine;

namespace VectorLab
{
    internal static class ImpactChecks
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Run()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-vector-impact-checks") < 0)
                return;

            try
            {
                var session = UnityEngine.Object.FindFirstObjectByType<ProvingGround>();
                session.enabled = false;
                Physics.simulationMode = SimulationMode.Script;
                var car = session.Car;
                var bodyMesh = car.GetComponent<MeshFilter>();
                var originalVertices = bodyMesh.sharedMesh.vertices;
                long originalIndexCount = CountIndices(bodyMesh.sharedMesh);
                float nominalRadius = car.Wheels[0].radius;
                float nominalSpring = car.Wheels[0].suspensionSpring.spring;
                car.Body.interpolation = RigidbodyInterpolation.None;
                car.Wheels[0].ConfigureVehicleSubsteps(5f, 4, 2);
                foreach (int scenario in new[] { 3, 4 })
                {
                    float previousImpulse = 0f, previousDent = 0f;
                    foreach (int speed in new[] { 40, 60, 80 })
                    {
                        car.ResetPose(ProvingGround.Starts[scenario]);
                        VerifyWheelReset(car, nominalRadius, nominalSpring);
                        VerifyDoors(car, 0);
                        VerifyBumper(car, bodyMesh.sharedMesh, originalIndexCount, false, false);
                        Physics.SyncTransforms();
                        for (int step = 0; step < 120; step++)
                            Step(car, 1f);

                        car.Launch(speed / 3.6f);
                        for (int step = 0; step < 1200 && car.MaximumDent == 0f; step++)
                            Step(car, 0f);

                        var (left, center, right, hoodLift) = MeasureFront(originalVertices, bodyMesh.sharedMesh.vertices);
                        Debug.Log($"IMPACT | {(scenario == 3 ? "frontal" : "offset")} | {speed} km/h launch | " +
                            $"{car.PeakImpact / 1000f:F2} kN·s | {car.MaximumDent * 100f:F2} cm | {car.SteeringDamage:F2}° | " +
                            $"front L/C/R {left * 100f:F2}/{center * 100f:F2}/{right * 100f:F2} cm | hood +{hoodLift * 100f:F2} cm");
                        if (car.PeakImpact <= previousImpulse || car.MaximumDent + .002f < previousDent ||
                            car.MaximumDent <= 0f || (scenario == 3 && Mathf.Abs(car.SteeringDamage) > .1f) ||
                            (scenario == 4 && car.SteeringDamage >= -.1f))
                            throw new InvalidOperationException($"Unexpected impact result at scenario {scenario}, launch {speed} km/h.");
                        if (scenario == 3 && (Mathf.Min(left, right) < center * .7f || Mathf.Min(left, right) < .05f || hoodLift < .02f))
                            throw new InvalidOperationException("A full frontal impact must crush both front corners and lift the hood.");
                        if (scenario == 4 && (left < .05f || right > left * .35f))
                            throw new InvalidOperationException("A left-offset impact must concentrate crush on the struck side.");
                        if (car.EngineDamage <= 0f || car.DrivetrainDamage != 0f)
                            throw new InvalidOperationException("Front impacts must damage the engine bay without damaging the rear drivetrain.");
                        VerifyDetachedWheels(car, false);

                        previousImpulse = car.PeakImpact;
                        previousDent = car.MaximumDent;
                        var bumper = VerifyBumper(car, bodyMesh.sharedMesh, originalIndexCount, speed == 80, false);
                        Vector3 bumperStart = bumper != null ? bumper.position : Vector3.zero;
                        VerifyWheelDamage(car, scenario, speed);
                        if (bumper != null)
                            VerifyBumperMotion(bumper, bumperStart);
                    }
                }
                VerifySideAndRear(car, bodyMesh, originalVertices, originalIndexCount);
                VerifyLocalDoorHits(car, bodyMesh, originalIndexCount);
                VerifyHullContacts(car);
                car.ResetPose(ProvingGround.Starts[0]);
                VerifyWheelReset(car, nominalRadius, nominalSpring);
                VerifyBumper(car, bodyMesh.sharedMesh, originalIndexCount, false, false);
                if (car.EngineDamage != 0f || car.DrivetrainDamage != 0f || car.EngineOutputScale != 1f ||
                    car.DrivetrainTorqueScale != 1f || !Mathf.Approximately(car.ShiftDuration, .22f))
                    throw new InvalidOperationException("Reset must restore engine output and drivetrain operation.");
                Debug.Log("VECTOR LAB IMPACT PASS");
                Application.Quit();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Application.Quit(1);
            }
        }

        private static void VerifySideAndRear(SedanDynamics car, MeshFilter bodyMesh, Vector3[] original, long originalIndexCount)
        {
            foreach (int scenario in new[] { 6, 7 })
            {
                bool rear = scenario == 7;
                float previousImpulse = 0f;
                float previousDent = 0f;
                foreach (int speed in new[] { 40, 60, 80 })
                {
                    car.ResetPose(ProvingGround.Starts[scenario], ProvingGround.StartYaw(scenario));
                    VerifyDoors(car, 0);
                    VerifyBumper(car, bodyMesh.sharedMesh, originalIndexCount, false, false);
                    Physics.SyncTransforms();
                    for (int step = 0; step < 120; step++)
                        Step(car, 1f);

                    car.Launch(speed / 3.6f, Vector3.forward);
                    for (int step = 0; step < 1200 && car.MaximumDent == 0f; step++)
                        Step(car, 0f);

                    Vector3[] deformed = bodyMesh.sharedMesh.vertices;
                    float struckDent = 0f;
                    float oppositeDent = 0f;
                    for (int index = 0; index < original.Length; index++)
                    {
                        float axis = rear ? original[index].z : original[index].x;
                        float edge = rear ? 1.6f : .55f;
                        float displacement = Vector3.Distance(original[index], deformed[index]);
                        if (axis < -edge)
                            struckDent = Mathf.Max(struckDent, displacement);
                        else if (axis > edge)
                            oppositeDent = Mathf.Max(oppositeDent, displacement);
                    }

                    Debug.Log($"ZONE IMPACT | {(rear ? "rear" : "side")} | {speed} km/h launch | {car.PeakImpact / 1000f:F2} kN·s | " +
                        $"struck/opposite {struckDent * 100f:F2}/{oppositeDent * 100f:F2} cm | " +
                        $"engine {car.EngineOutputScale:P0} | drivetrain {car.DrivetrainTorqueScale:P0} | shift {car.ShiftDuration:F2} s");
                    if (struckDent < .01f || oppositeDent > struckDent * .25f ||
                        car.PeakImpact <= previousImpulse || struckDent + .002f < previousDent)
                        throw new InvalidOperationException($"Expected local, speed-dependent damage in scenario {scenario} at {speed} km/h.");
                    if (car.EngineDamage != 0f || (rear ? car.DrivetrainDamage <= 0f : car.DrivetrainDamage != 0f))
                        throw new InvalidOperationException("Side and rear impacts must affect their intended systems.");
                    if (speed == 80)
                    {
                        car.ApplyControls(0f, 0f, 0f, false, false);
                        float affectedEdge = HullEdge(car, rear ? 2 : 0, false, centerSection: !rear);
                        float oppositeEdge = HullEdge(car, rear ? 2 : 0, true, centerSection: !rear);
                        float nominalEdge = rear ? 2.225f : .895f;
                        if (affectedEdge > nominalEdge - .15f || Mathf.Abs(oppositeEdge - nominalEdge) > .08f)
                            throw new InvalidOperationException("The collision hull must retreat on the struck side without shrinking the far side.");
                        Debug.Log($"HULL | {(rear ? "rear" : "side")} | affected face retreat {nominalEdge - affectedEdge:F3} m");
                    }

                    bool leftDoors = !rear && speed == 80;
                    long doorIndices = VerifyDoors(car, leftDoors ? 0b0101 : 0);
                    var door = car.DetachedPanelBody(BodyPanel.LeftFrontDoor);
                    Vector3 doorStart = door != null ? door.position : Vector3.zero;
                    VerifyDetachedWheels(car, leftDoors);
                    if (door != null)
                    {
                        float travel = Vector3.Distance(door.position, doorStart);
                        if (travel < .2f)
                            throw new InvalidOperationException("A detached door panel must move independently.");
                        Debug.Log($"DOOR OFF | 80 km/h side | FL and RL | front panel moved {travel:F2} m");
                    }
                    var bumper = VerifyBumper(car, bodyMesh.sharedMesh, originalIndexCount, false, rear && speed == 80, doorIndices);
                    if (bumper != null)
                    {
                        Vector3 bumperStart = bumper.position;
                        for (int step = 0; step < 90; step++)
                            Step(car, 0f);
                        VerifyBumperMotion(bumper, bumperStart);
                    }
                    previousImpulse = car.PeakImpact;
                    previousDent = struckDent;
                }
            }
        }

        private static void VerifyHullContacts(SedanDynamics car)
        {
            car.ResetPose(ProvingGround.Starts[3]);
            float healthy = MeasureWallContact(car, 0f);
            car.ResetPose(ProvingGround.Starts[4]);
            float healthyOffset = MeasureWallContact(car, 23.3f);

            foreach (int scenario in new[] { 3, 4 })
            {
                car.ResetPose(ProvingGround.Starts[scenario]);
                Physics.SyncTransforms();
                for (int step = 0; step < 120; step++)
                    Step(car, 1f);

                car.Launch();
                for (int step = 0; step < 900 && car.MaximumDent == 0f; step++)
                    Step(car, 0f);
                car.ApplyControls(0f, 0f, 0f, false, false);
                float leftEnd = HullEdge(car, 2, true, false, -1);
                float rightEnd = HullEdge(car, 2, true, false, 1);
                float recontact = MeasureWallContact(car, ProvingGround.Starts[scenario].x);
                float additionalTravel = recontact - (scenario == 3 ? healthy : healthyOffset);
                if (additionalTravel < .18f || additionalTravel > .48f || leftEnd > 2.04f ||
                    (scenario == 3 ? rightEnd > 2.04f : rightEnd < 2.15f))
                    throw new InvalidOperationException($"Expected local front crush and delayed wall recontact for scenario {scenario}.");
                Debug.Log($"HULL | {(scenario == 3 ? "frontal" : "offset")} | recontact {additionalTravel:F3} m later | " +
                    $"left/right retreat {2.225f - leftEnd:F3}/{2.225f - rightEnd:F3} m");
            }

            car.ResetPose(ProvingGround.Starts[3]);
            float restored = MeasureWallContact(car, 0f);
            if (car.MaximumHullRetreat != 0f || Mathf.Abs(healthy - restored) > .035f)
                throw new InvalidOperationException("Reset must restore the original wall contact distance.");
        }

        private static float HullEdge(SedanDynamics car, int axis, bool positive, bool centerSection, int side = 0)
        {
            float edge = float.NegativeInfinity;
            float sign = positive ? 1f : -1f;
            foreach (var box in car.GetComponents<BoxCollider>())
            {
                if (!box.enabled || box.center.y > .2f ||
                    (centerSection && Mathf.Abs(box.center.z) > .65f) || (side != 0 && box.center.x * side <= 0f))
                    continue;
                edge = Mathf.Max(edge, sign * box.center[axis] + box.size[axis] * .5f);
            }
            return edge;
        }

        private static float MeasureWallContact(SedanDynamics car, float x)
        {
            Rigidbody body = car.Body;
            RigidbodyConstraints previous = body.constraints;
            Vector3 position = new Vector3(x, .55f, 69.5f);
            body.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionX |
                RigidbodyConstraints.FreezePositionY;
            body.position = position;
            body.rotation = Quaternion.identity;
            body.angularVelocity = Vector3.zero;
            car.transform.SetPositionAndRotation(position, Quaternion.identity);
            Physics.SyncTransforms();
            try
            {
                for (int step = 0; step < 210; step++)
                {
                    body.linearVelocity = Vector3.forward * 4f;
                    Physics.Simulate(SedanDynamics.StepSeconds);
                    if (body.linearVelocity.z < 2.3f)
                        return body.position.z;
                }
                throw new InvalidOperationException("Controlled second pass did not contact the wall.");
            }
            finally
            {
                body.constraints = previous;
                body.linearVelocity = Vector3.zero;
            }
        }

        private static Rigidbody VerifyBumper(SedanDynamics car, Mesh body, long originalIndexCount, bool front, bool rear,
            long doorIndices = 0)
        {
            if (car.FrontBumperDetached != front || car.RearBumperDetached != rear)
                throw new InvalidOperationException("Only the expected bumper may detach at this impact strength.");
            long removedIndices = originalIndexCount - CountIndices(body) - doorIndices;
            if (!front && !rear)
            {
                if (removedIndices != 0 || GameObject.Find("Detached front bumper") != null ||
                    GameObject.Find("Detached rear bumper") != null)
                    throw new InvalidOperationException("The attached mesh and debris must return to their baseline after reset.");
                return null;
            }

            var bumper = car.DetachedPanelBody(front ? BodyPanel.FrontBumper : BodyPanel.RearBumper);
            if (bumper == null || !bumper.TryGetComponent(out BoxCollider collider) || !collider.enabled ||
                removedIndices <= 0 || CountIndices(bumper.GetComponent<MeshFilter>().sharedMesh) != removedIndices * 2)
                throw new InvalidOperationException("The detached mesh must contain the panels removed from the body.");
            return bumper;
        }

        private static long VerifyDoors(SedanDynamics car, int expectedMask)
        {
            long removedIndices = 0;
            for (int index = 0; index < car.Wheels.Length; index++)
            {
                bool expected = (expectedMask & (1 << index)) != 0;
                if (car.IsDoorDetached(index) != expected)
                    throw new InvalidOperationException($"Door panel {index} had an unexpected detachment state.");
                if (!expected)
                    continue;

                var door = car.DetachedPanelBody(BodyPanel.LeftFrontDoor + index);
                long indices = CountIndices(door.GetComponent<MeshFilter>().sharedMesh);
                if (indices <= 0 || !door.TryGetComponent(out BoxCollider collider) || !collider.enabled)
                    throw new InvalidOperationException("A detached door must have geometry and an active collision shape.");
                removedIndices += indices / 2;
            }
            return removedIndices;
        }

        private static void VerifyLocalDoorHits(SedanDynamics car, MeshFilter bodyMesh, long originalIndexCount)
        {
            car.ResetPose(ProvingGround.Starts[0]);
            var leftFront = new Vector3(-.90f, .08f, .66f);
            car.ApplyImpact(leftFront, Vector3.right, 33000f);
            long frontIndices = VerifyDoors(car, 0b0001);
            var first = car.DetachedPanelBody(BodyPanel.LeftFrontDoor);
            car.ApplyImpact(new Vector3(.90f, .08f, -.66f), Vector3.left, 33000f);
            long twoIndices = VerifyDoors(car, 0b1001);
            var second = car.DetachedPanelBody(BodyPanel.RightRearDoor);
            car.ApplyImpact(leftFront, Vector3.right, 33000f);
            if (twoIndices <= frontIndices || car.DetachedPanelBody(BodyPanel.LeftFrontDoor) != first ||
                CountIndices(bodyMesh.sharedMesh) != originalIndexCount - twoIndices)
                throw new InvalidOperationException("Local impacts must remove only the struck panels without duplicating debris.");
            car.ResetPose(ProvingGround.Starts[0]);
            VerifyDoors(car, 0);
            if (first.gameObject.activeSelf || second.gameObject.activeSelf || CountIndices(bodyMesh.sharedMesh) != originalIndexCount)
                throw new InvalidOperationException("Reset must restore the removed door triangles and clear debris.");
            Debug.Log("DOOR OFF | local FL/RR hits, repeated impact and reset passed");
        }

        private static long CountIndices(Mesh mesh)
        {
            long count = 0;
            for (int panel = 0; panel < mesh.subMeshCount; panel++)
                count += mesh.GetIndexCount(panel);
            return count;
        }

        private static void VerifyDetachedWheels(SedanDynamics car, bool leftWheelsExpected)
        {
            for (int index = 0; index < car.Wheels.Length; index++)
            {
                bool expected = leftWheelsExpected && index % 2 == 0;
                var condition = car.GetWheelCondition(index);
                if (condition.Detached != expected || car.Wheels[index].enabled == expected ||
                    car.WheelMeshes[index].gameObject.activeSelf == expected)
                    throw new InvalidOperationException($"Wheel {index} had an unexpected detachment state.");
                if (expected && (!condition.DetachedBody.TryGetComponent(out SphereCollider collider) ||
                    !collider.enabled || car.Wheels[index].motorTorque != 0f || car.Wheels[index].brakeTorque != 0f ||
                    condition.GripScale != 0f))
                    throw new InvalidOperationException("A detached wheel must leave the car's suspension and powertrain.");
            }

            if (!leftWheelsExpected)
                return;

            var front = car.GetWheelCondition(0).DetachedBody;
            var rear = car.GetWheelCondition(2).DetachedBody;
            Vector3 frontStart = front.position;
            Vector3 rearStart = rear.position;
            for (int step = 0; step < 60; step++)
                Step(car, 0f);
            float frontTravel = Vector3.Distance(frontStart, front.position);
            float rearTravel = Vector3.Distance(rearStart, rear.position);
            if (Mathf.Min(frontTravel, rearTravel) < .2f)
                throw new InvalidOperationException("Both detached wheels must move independently.");
            Debug.Log($"WHEEL OFF | 80 km/h side | FL moved {frontTravel:F2} m | RL moved {rearTravel:F2} m");
        }

        private static void VerifyBumperMotion(Rigidbody bumper, Vector3 start)
        {
            float travel = Vector3.Distance(bumper.position, start);
            if (travel < .15f)
                throw new InvalidOperationException("The bumper must move independently after it comes off.");
            Debug.Log($"BUMPER | {bumper.name} | movement {travel:F2} m");
        }

        private static void VerifyWheelDamage(SedanDynamics car, int scenario, int speed)
        {
            var left = car.GetWheelCondition(0);
            var right = car.GetWheelCondition(1);
            if (car.GetWheelCondition(2).Damage > .01f || car.GetWheelCondition(3).Damage > .01f)
                throw new InvalidOperationException("A front impact must leave the rear wheels intact.");
            if (speed == 40 && (left.Punctured || right.Punctured))
                throw new InvalidOperationException("A lower-speed impact must not puncture the front tires in this fixture.");
            if (speed != 80)
                return;

            if (!left.Punctured || (scenario == 3 && !right.Punctured) || (scenario == 4 && right.Damage > .04f))
                throw new InvalidOperationException("Wheel damage must follow the actual frontal contact span.");

            float inflatedRadius = car.Wheels[0].radius;
            var tyre = car.WheelMeshes[0].Find("Tyre");
            Vector3 inflatedScale = tyre.localScale;
            for (int step = 0; step < 240; step++)
                Step(car, 0f);

            var wheel = car.Wheels[0];
            if (left.Pressure > .45f || wheel.radius >= inflatedRadius || wheel.forwardFriction.stiffness > .75f * car.Grip)
                throw new InvalidOperationException("A puncture must deflate over time and change effective radius and grip.");
            if (!(tyre.localScale.x < inflatedScale.x && tyre.localScale.z < inflatedScale.z && tyre.localScale.y == inflatedScale.y))
                throw new InvalidOperationException("The tyre mesh must follow the smaller radius.");
            if (scenario == 4 && (right.Pressure < 1f || wheel.suspensionSpring.spring >= car.Wheels[1].suspensionSpring.spring))
                throw new InvalidOperationException("The struck side must lose suspension stiffness while the other tire stays inflated.");

            Debug.Log($"WHEELS | {(scenario == 3 ? "frontal" : "offset")} | {speed} km/h | after 2 s | " +
                $"pressure FL/FR {left.Pressure:P0}/{right.Pressure:P0} | spring FL/FR " +
                $"{wheel.suspensionSpring.spring:F0}/{car.Wheels[1].suspensionSpring.spring:F0} N/m | " +
                $"grip FL/FR {wheel.forwardFriction.stiffness:F2}/{car.Wheels[1].forwardFriction.stiffness:F2}");
        }

        private static void VerifyWheelReset(SedanDynamics car, float radius, float spring)
        {
            for (int index = 0; index < car.Wheels.Length; index++)
            {
                var condition = car.GetWheelCondition(index);
                var wheel = car.Wheels[index];
                if (condition.Detached || !wheel.enabled || !car.WheelMeshes[index].gameObject.activeSelf ||
                    GameObject.Find("Detached " + car.WheelMeshes[index].name) != null ||
                    condition.Damage != 0f || condition.Pressure != 1f ||
                    !Mathf.Approximately(wheel.radius, radius) || !Mathf.Approximately(wheel.suspensionSpring.spring, spring) ||
                    !Mathf.Approximately(wheel.forwardFriction.stiffness, car.Grip))
                    throw new InvalidOperationException("Reset must restore tire pressure, radius, grip and suspension stiffness.");
            }
        }

        private static (float Left, float Center, float Right, float HoodLift) MeasureFront(Vector3[] original, Vector3[] deformed)
        {
            float left = 0f, center = 0f, right = 0f, hoodLift = 0f;
            for (int index = 0; index < original.Length; index++)
            {
                Vector3 point = original[index];
                Vector3 delta = deformed[index] - point;
                if (point.z > 1.95f)
                {
                    if (point.x < -.55f)
                        left = Mathf.Max(left, -delta.z);
                    if (Mathf.Abs(point.x) < .25f)
                        center = Mathf.Max(center, -delta.z);
                    if (point.x > .55f)
                        right = Mathf.Max(right, -delta.z);
                }
                if (point.z > 1.35f && point.z < 1.85f && point.y > .06f)
                    hoodLift = Mathf.Max(hoodLift, delta.y);
            }
            return (left, center, right, hoodLift);
        }

        private static void Step(SedanDynamics car, float brake)
        {
            car.ApplyControls(0f, brake, 0f, false, false);
            Physics.Simulate(SedanDynamics.StepSeconds);
        }
    }
}
#endif
