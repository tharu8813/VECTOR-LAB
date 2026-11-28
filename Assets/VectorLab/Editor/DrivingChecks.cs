using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VectorLab
{
    public static class DrivingChecks
    {
        public static void Run()
        {
            var previousMode = Physics.simulationMode;
            float previousStep = Time.fixedDeltaTime;
            Physics.simulationMode = SimulationMode.Script;
            Time.fixedDeltaTime = SedanDynamics.StepSeconds;
            try
            {
                var car = Stage(0, 1.02f);
                Require(Array.TrueForAll(car.Wheels, wheel => wheel.isGrounded), "Four wheels must settle on the track.");
                for (int step = 0; step < 600; step++)
                    Step(car, 1f, 0f);
                float speed = car.Speed * 3.6f;
                Require(speed > 35f && speed < 125f && Mathf.Abs(car.Body.position.x) < 1f,
                    $"Five-second acceleration left the expected envelope: {speed:F1} km/h.");

                string directory = "Logs/DrivingChecks";
                Directory.CreateDirectory(directory);
                float dry = MeasureBraking(Path.Combine(directory, "dry-80-abs.csv"), 1.02f, true).Distance;
                float wet = MeasureBraking(Path.Combine(directory, "wet-80-abs.csv"), .58f, true).Distance;
                float wetUnassisted = MeasureBraking(Path.Combine(directory, "wet-80-no-abs.csv"), .58f, false).Distance;
                float dryReferenceSpeed = MeasureBraking(Path.Combine(directory, "dry-70mph-abs.csv"),
                    1.02f, true, 70f * .44704f).Distance;
                Require(dry > 20f && dry < 75f && wet > dry * 1.15f && wet < 140f,
                    $"Unexpected dry/wet brake distances: {dry:F2} m / {wet:F2} m.");
                Require(wet < wetUnassisted * .85f,
                    $"ABS must recover grip on the wet test pad: {wet:F2} m on / {wetUnassisted:F2} m off.");
                var split = MeasureBraking(Path.Combine(directory, "split-80-abs.csv"), 1.02f, true, scenario: 5);
                var splitUnassisted = MeasureBraking(Path.Combine(directory, "split-80-no-abs.csv"), 1.02f, false, scenario: 5);
                var splitYaw = MeasureBraking(Path.Combine(directory, "split-80-abs-yaw.csv"), 1.02f, true, scenario: 5, yawAssist: true);
                Require(split.Distance > dry && split.Distance < wet && split.Distance < splitUnassisted.Distance,
                    $"Expected split-grip braking between uniform dry and wet: {split.Distance:F2} m, ABS off {splitUnassisted.Distance:F2} m.");
                Debug.Log($"VECTOR LAB YAW | peak heading {split.PeakHeading:F2}° -> {splitYaw.PeakHeading:F2}° | " +
                    $"lateral displacement {split.MaxLateral:F2} -> {splitYaw.MaxLateral:F2} m | " +
                    $"distance {split.Distance:F2} -> {splitYaw.Distance:F2} m");
                Require(splitYaw.PeakHeading < split.PeakHeading * .8f && splitYaw.MaxLateral < split.MaxLateral * .9f &&
                    splitYaw.Distance < splitUnassisted.Distance,
                    "Yaw assist must reduce both heading error and lane departure while preserving an ABS distance benefit.");

                float coastSpeed = MeasureCoastDown(Path.Combine(directory, "dry-80-coast.csv"));
                Require(coastSpeed > 50f && coastSpeed < 79f,
                    $"Unexpected 5-second coast-down speed: {coastSpeed:F2} km/h.");
                float turnRadius = MeasureSteadyTurn(Path.Combine(directory, "dry-steady-turn.csv"));
                Require(turnRadius > 8f && turnRadius < 40f,
                    $"Unexpected steady-turn radius: {turnRadius:F2} m.");

                car = Stage(2, 1.02f);
                car.Body.linearVelocity = Vector3.forward * 12f;
                float slalomStart = car.Body.position.x;
                for (int step = 0; step < 85; step++)
                    Step(car, .2f, 0f, .42f);
                Require(car.Body.position.x > slalomStart + .4f, "Right steering must move the car right.");
                float rightHeading = car.transform.forward.x;
                for (int step = 0; step < 110; step++)
                    Step(car, .2f, 0f, -.42f);
                Require(car.transform.forward.x < rightHeading - .15f, "Countersteering must turn the heading back.");

                car = Stage(3, 1.02f);
                car.Launch();
                for (int step = 0; step < 480; step++)
                    Step(car, 0f, 0f);
                Require(car.Body.position.z > 55f && car.Body.position.z < 74f && car.Speed < 5f,
                    $"Barrier run completed outside its expected envelope ({car.Body.position.z:F2} m; {car.Speed:F2} m/s).");

                VerifyDamage(Stage(4, 1.02f));
                VerifyPowertrainDamage(Stage(0, 1.02f));

                var interrupted = new BrakeRun();
                interrupted.Observe(Vector3.zero, SedanDynamics.LaunchSpeed, true, false);
                interrupted.Observe(Vector3.forward, 18f, false, false);
                interrupted.Observe(Vector3.forward * 2f, 0f, true, false);
                Require(interrupted.State == BrakeRun.Phase.Cancelled, "A released brake must cancel the run.");

                Debug.Log($"VECTOR LAB PASS | 5 s acceleration {speed:F1} km/h | 80 km/h dry {dry:F2} m | wet {wet:F2} m | steering, barrier and damage passed");
                Debug.Log($"VECTOR LAB BRAKING | wet ABS off {wetUnassisted:F2} m | 70 mph dry {dryReferenceSpeed:F2} m");
                Debug.Log($"VECTOR LAB SPLIT | 80 km/h ABS on {split.Distance:F2} m | off {splitUnassisted.Distance:F2} m");
                Debug.Log($"VECTOR LAB COAST | 80 km/h launch, 5 s without input: {coastSpeed:F2} km/h");
                Debug.Log($"VECTOR LAB TURN | dry, 36 km/h, right steering 0.35: {turnRadius:F2} m mean radius");
            }
            finally
            {
                Time.fixedDeltaTime = previousStep;
                Physics.simulationMode = previousMode;
            }
        }

        private static SedanDynamics Stage(int scenario, float grip)
        {
            EditorSceneManager.OpenScene(CreateProvingGround.ScenePath);
            var car = UnityEngine.Object.FindFirstObjectByType<SedanDynamics>();
            car.Body.interpolation = RigidbodyInterpolation.None;
            car.Wheels[0].ConfigureVehicleSubsteps(5f, 4, 2);
            car.Grip = grip;
            car.SplitGrip = scenario == 5;
            car.ResetPose(ProvingGround.Starts[scenario]);
            Physics.SyncTransforms();
            for (int step = 0; step < 120; step++)
                Step(car, 0f, 1f);
            return car;
        }

        private static (float Distance, float PeakHeading, float MaxLateral) MeasureBraking(
            string path, float grip, bool abs, float speed = SedanDynamics.LaunchSpeed, int scenario = 1, bool yawAssist = false)
        {
            var car = Stage(scenario, grip);
            car.Abs = abs;
            car.BrakeYawAssist = yawAssist;
            if (car.SplitGrip)
                for (int index = 0; index < car.Wheels.Length; index++)
                {
                    float expected = index % 2 == 0 ? SedanDynamics.WetGrip : SedanDynamics.DryGrip;
                    Require(Mathf.Approximately(car.Wheels[index].forwardFriction.stiffness, expected),
                        "Each wheel must use the grip on its side of the lane.");
                }
            car.Launch(speed);
            var run = new BrakeRun();
            float initialX = car.Body.position.x;
            float initialHeading = car.Body.rotation.eulerAngles.y;
            float peakHeading = 0f, maxLateral = 0f;
            using (var telemetry = new RunTelemetry(path))
            {
                run.Observe(car.Body.position, car.Speed, true, false);
                for (int step = 0; step < 1800; step++)
                {
                    car.ApplyControls(0f, 1f, 0f, false, false);
                    telemetry.Sample(car.SplitGrip ? "SPLIT GRIP" : "BRAKE TEST", car, run, 0f, 1f, 0f, false);
                    if (run.State != BrakeRun.Phase.Measuring)
                        break;
                    Physics.Simulate(SedanDynamics.StepSeconds);
                    peakHeading = Mathf.Max(peakHeading,
                        Mathf.Abs(Mathf.DeltaAngle(initialHeading, car.Body.rotation.eulerAngles.y)));
                    maxLateral = Mathf.Max(maxLateral, Mathf.Abs(car.Body.position.x - initialX));
                    run.Observe(car.Body.position, car.Speed, true, false);
                }
            }
            Require(run.State == BrakeRun.Phase.Finished && Mathf.Abs(run.EntryKmh - speed * 3.6f) < .01f,
                "Braking must finish from the requested launch speed.");
            return (run.Distance, peakHeading, maxLateral);
        }

        private static float MeasureCoastDown(string path)
        {
            var car = Stage(1, 1.02f);
            car.Launch();
            using var telemetry = new RunTelemetry(path);
            var brakeRun = new BrakeRun();
            for (int step = 0; step <= 600; step++)
            {
                car.ApplyControls(0f, 0f, 0f, false, false);
                telemetry.Sample("COAST DOWN", car, brakeRun, 0f, 0f, 0f, false);
                if (step < 600)
                    Physics.Simulate(SedanDynamics.StepSeconds);
            }
            return car.Speed * 3.6f;
        }

        private static void VerifyDamage(SedanDynamics car)
        {
            var filter = car.GetComponent<MeshFilter>();
            var original = filter.sharedMesh;
            var baseline = original.vertices;
            Vector3 impact = new(-.7f, -.1f, 2.2f);
            car.ApplyImpact(impact, Vector3.back, 2000f);
            Require(filter.sharedMesh == original && car.SteeringDamage == 0f, "Minor contact must not deform the car.");
            car.ApplyImpact(impact, Vector3.back, 22000f);
            Require(filter.sharedMesh != original && car.MaximumDent > .1f && car.SteeringDamage < 0f,
                "Front-left impact must dent the body and bias steering left.");
            var deformed = filter.sharedMesh.vertices;
            for (int index = 0; index < baseline.Length; index++)
                if (baseline[index].z < 0f)
                    Require(baseline[index] == deformed[index], "A front dent must leave the rear body intact.");
            car.ApplyControls(0f, 0f, 0f, false, false);
            Require(car.Wheels[0].steerAngle < 0f && car.Wheels[2].steerAngle == 0f,
                "Steering damage must affect the front axle.");
            car.ResetPose(ProvingGround.Starts[0]);
            Require(car.SteeringDamage == 0f && car.MaximumDent == 0f &&
                System.Linq.Enumerable.SequenceEqual(filter.sharedMesh.vertices, baseline),
                "Reset must restore body geometry and steering.");
        }

        private static float MeasureSteadyTurn(string path)
        {
            const float targetSpeed = 10f;
            const float steer = .35f;
            var car = Stage(1, 1.02f);
            car.Launch(targetSpeed);
            using var telemetry = new RunTelemetry(path);
            var brakeRun = new BrakeRun();
            float distance = 0f;
            float headingChange = 0f;
            for (int step = 0; step < 720; step++)
            {
                float throttle = Mathf.Clamp01((targetSpeed - car.Speed) * .8f);
                float heading = car.Body.rotation.eulerAngles.y;
                Vector3 position = car.Body.position;
                car.ApplyControls(throttle, 0f, steer, false, false);
                telemetry.Sample("STEADY TURN", car, brakeRun, throttle, 0f, steer, false);
                Physics.Simulate(SedanDynamics.StepSeconds);
                if (step >= 360)
                {
                    Require(car.Speed > 8f && car.Speed < 11f, "Steady turn must hold its test speed.");
                    distance += Vector3.ProjectOnPlane(car.Body.position - position, Vector3.up).magnitude;
                    headingChange += Mathf.DeltaAngle(heading, car.Body.rotation.eulerAngles.y);
                }
            }
            Require(headingChange > 30f, "Steady turn must sustain a right turn.");
            return distance / (headingChange * Mathf.Deg2Rad);
        }

        private static void VerifyPowertrainDamage(SedanDynamics car)
        {
            car.TractionControl = false;
            car.Launch();
            car.ApplyControls(1f, 0f, 0f, false, false);
            float healthyTorque = car.Wheels[2].motorTorque;
            Require(healthyTorque > 0f, "The reference throttle input must produce drive torque.");

            car.ApplyImpact(new Vector3(0f, -.05f, 2.2f), Vector3.back, 24500f);
            car.Launch();
            car.ApplyControls(1f, 0f, 0f, false, false);
            Require(car.EngineOutputScale < .7f && car.DrivetrainTorqueScale == 1f &&
                Mathf.Abs(car.Wheels[2].motorTorque / healthyTorque - car.EngineOutputScale) < .01f,
                "Engine damage must reduce the actual commanded drive torque.");

            car.ResetPose(ProvingGround.Starts[0]);
            car.ApplyImpact(new Vector3(0f, -.05f, -2.2f), Vector3.forward, 24500f);
            car.Launch();
            car.ApplyControls(1f, 0f, 0f, false, false);
            Require(car.EngineOutputScale == 1f && car.ShiftDuration > .45f &&
                Mathf.Abs(car.Wheels[2].motorTorque / healthyTorque - car.DrivetrainTorqueScale) < .01f,
                "Rear drivetrain damage must reduce commanded torque and increase shift duration.");
            float damagedShift = MeasureShiftTorqueCut(car);

            car.ResetPose(ProvingGround.Starts[0]);
            car.Launch();
            car.ApplyControls(1f, 0f, 0f, false, false);
            Require(Mathf.Approximately(car.Wheels[2].motorTorque, healthyTorque) && Mathf.Approximately(car.ShiftDuration, .22f),
                "Reset must restore healthy torque and shift duration.");
            float healthyShift = MeasureShiftTorqueCut(car);
            Require(Mathf.Abs(healthyShift - .22f) < .02f && damagedShift > healthyShift + .25f,
                "Transmission damage must extend the actual torque cut during a gearshift.");
            Debug.Log($"VECTOR LAB SHIFT | healthy torque cut {healthyShift:F3} s | damaged {damagedShift:F3} s");
        }

        private static float MeasureShiftTorqueCut(SedanDynamics car)
        {
            car.Launch(41f);
            car.ApplyControls(1f, 0f, 0f, false, false);
            Require(car.Gear == 4 && car.Wheels[2].motorTorque == 0f, "A high-RPM upshift must start the torque cut.");
            for (int step = 1; step <= 120; step++)
            {
                car.ApplyControls(1f, 0f, 0f, false, false);
                if (car.Wheels[2].motorTorque > 0f)
                    return step * SedanDynamics.StepSeconds;
            }
            throw new InvalidOperationException("Drive torque must return after the upshift.");
        }

        private static void Step(SedanDynamics car, float throttle, float brake, float steer = 0f)
        {
            car.ApplyControls(throttle, brake, steer, false, false);
            Physics.Simulate(SedanDynamics.StepSeconds);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
