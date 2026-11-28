using System;
using System.IO;
using UnityEngine;

namespace VectorLab
{
    public sealed class ProvingGround : MonoBehaviour
    {
        private static readonly string[] Scenarios =
        {
            "FREE DRIVE", "BRAKE TEST", "SLALOM", "FRONTAL IMPACT", "OFFSET IMPACT", "SPLIT GRIP", "SIDE IMPACT", "REAR IMPACT"
        };
        private static readonly string[] Surfaces = { "DRY", "WET", "ICE" };
        private static readonly string[] WheelLabels = { "FL", "FR", "RL", "RR" };
        private static readonly float[] Grip = { SedanDynamics.DryGrip, SedanDynamics.WetGrip, .20f };
        public static readonly Vector3[] Starts =
        {
            new(0f, .53f, -45f), new(-35f, .53f, -45f), new(35f, .53f, -45f),
            new(0f, .53f, 19f), new(23.3f, .53f, 19f), new(SedanDynamics.SplitGripBoundaryX, .53f, -45f),
            new(0f, .53f, 70f), new(0f, .53f, 19f)
        };

        public static float StartYaw(int scenario) => scenario == 6 ? 90f : scenario == 7 ? 180f : 0f;

        public SedanDynamics Car;
        public Camera ChaseCamera;
        public UnityEngine.UI.Text Status;
        public UnityEngine.UI.Text SpeedReadout;
        public UnityEngine.UI.Text Result;

        private readonly BrakeRun brakeRun = new();
        private int scenario;
        private bool IsBrakeScenario => scenario == 1 || scenario == 5;
        private int surface;
        private float throttle, brake, steer;
        private bool handbrake;
        private Vector3 heading;
        private bool sideView;
        private float cameraYaw;
        private float cameraPitch = 20f;
        private float cameraDistance = 8f;
        private int settleSteps;
        private bool launchAfterSettling;
        private bool testSettingsChanged;
        private Rigidbody[] markers;
        private Vector3[] markerStarts;
        private RunTelemetry telemetry;
        private string telemetryStatus = "F8 CSV";
        private int runNumber;

        private void Start()
        {
            Time.fixedDeltaTime = SedanDynamics.StepSeconds;
            Car.Wheels[0].ConfigureVehicleSubsteps(5f, 4, 2);
            var track = GameObject.Find("Proving Ground");
            markers = track.GetComponentsInChildren<Rigidbody>();
            markerStarts = System.Array.ConvertAll(markers, marker => marker.position);
            ResetRun(false);
        }

        private void ResetRun(bool launch)
        {
            runNumber++;
            Car.SplitGrip = scenario == 5;
            Car.ResetPose(Starts[scenario], StartYaw(scenario));
            for (int index = 0; index < markers.Length; index++)
            {
                var marker = markers[index];
                marker.position = markerStarts[index];
                marker.rotation = Quaternion.identity;
                marker.linearVelocity = marker.angularVelocity = Vector3.zero;
            }
            settleSteps = 36;
            launchAfterSettling = launch;
            testSettingsChanged = false;
            brakeRun.Reset();
            heading = Car.transform.forward;
            MoveCamera(1f);
        }

        private void Update()
        {
            for (int index = 0; index < Scenarios.Length; index++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + index))
                {
                    scenario = index;
                    sideView = scenario == 7;
                    cameraYaw = 0f;
                    ResetRun(false);
                }

            if (Input.GetKeyDown(KeyCode.R)) ResetRun(false);
            if (Input.GetKeyDown(KeyCode.L)) ResetRun(true);
            if (Input.GetKeyDown(KeyCode.C))
            {
                sideView = !sideView;
                cameraYaw = 0f;
            }
            if (Input.GetKeyDown(KeyCode.V))
            {
                sideView = false;
                cameraYaw = 0f;
                cameraPitch = 20f;
                cameraDistance = 8f;
            }
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1))
            {
                cameraYaw = Mathf.Repeat(cameraYaw + Input.GetAxisRaw("Mouse X") * 4f + 180f, 360f) - 180f;
                cameraPitch = Mathf.Clamp(cameraPitch - Input.GetAxisRaw("Mouse Y") * 3f, 6f, 70f);
            }
            cameraDistance = Mathf.Clamp(cameraDistance - Input.mouseScrollDelta.y * .8f, 4f, 18f);
            if (Input.GetKeyDown(KeyCode.F8)) ToggleTelemetry();
            if (!Car.SplitGrip && Input.GetKeyDown(KeyCode.T))
            {
                surface = (surface + 1) % Surfaces.Length;
                testSettingsChanged = brakeRun.State == BrakeRun.Phase.Measuring;
            }
            if (Input.GetKeyDown(KeyCode.B))
            {
                Car.Abs = !Car.Abs;
                testSettingsChanged = brakeRun.State == BrakeRun.Phase.Measuring;
            }
            if (Car.SplitGrip && Input.GetKeyDown(KeyCode.Y))
            {
                Car.BrakeYawAssist = !Car.BrakeYawAssist;
                testSettingsChanged = brakeRun.State == BrakeRun.Phase.Measuring;
            }
            Car.Grip = Grip[surface];

            throttle = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f;
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f;
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            steer = (right ? 1f : 0f) - (left ? 1f : 0f);
            handbrake = Input.GetKey(KeyCode.Space);

            string surfaceName = Car.SplitGrip ? "WET L / DRY R" : Surfaces[surface];
            string yawAssist = Car.SplitGrip ? $" / YAW {(Car.Abs && Car.BrakeYawAssist ? "ON" : "OFF")} [Y]" : "";
            Status.text = $"{Scenarios[scenario]} / {surfaceName} / ABS {(Car.Abs ? "ON" : "OFF")}{yawAssist} / {telemetryStatus}";
            string gear = Car.Gear < 0 ? "R" : Car.Gear.ToString();
            SpeedReadout.text = $"{Car.Speed * 3.6f:0} km/h    {gear}    {Car.Rpm:0} RPM";
            Result.text = IsBrakeScenario ? brakeRun.State switch
            {
                BrakeRun.Phase.Ready => "L  Launch at 80 km/h   /   Hold S until stopped",
                BrakeRun.Phase.Measuring => $"Braking from {brakeRun.EntryKmh:F1} km/h   /   {brakeRun.Distance:F1} m",
                BrakeRun.Phase.Finished => $"{brakeRun.Distance:F2} m from {brakeRun.EntryKmh:F1} km/h   /   L to retry",
                _ => "Run cancelled   /   L to retry"
            } : Car.PeakImpact > 0f
                ? $"Impact {Car.PeakImpact / 1000f:F1} kN·s   Dent {Car.MaximumDent * 100f:F0} cm{DamageStatus()}"
                : "";
        }

        private string DamageStatus()
        {
            string status = "";
            if (Mathf.Abs(Car.SteeringDamage) > .05f)
                status += $"   Steer {Car.SteeringDamage:+0.0;-0.0}°";
            if (Car.EngineDamage > 0f)
                status += $"   ENG {Car.EngineOutputScale:P0}";
            if (Car.DrivetrainDamage > 0f)
                status += $"   DRIVE {Car.DrivetrainTorqueScale:P0}";
            if (Car.FrontBumperDetached || Car.RearBumperDetached)
                status += Car.FrontBumperDetached && Car.RearBumperDetached ? "   BUMPERS OFF" :
                    Car.FrontBumperDetached ? "   F-BUMPER OFF" : "   R-BUMPER OFF";
            for (int index = 0; index < Car.Wheels.Length; index++)
            {
                var condition = Car.GetWheelCondition(index);
                if (condition.Detached)
                    status += $"   {WheelLabels[index]} OFF";
                else if (condition.Punctured)
                    status += $"   {WheelLabels[index]} {condition.Pressure:P0}";
                else if (condition.Damage > .02f)
                    status += $"   {WheelLabels[index]} SUSP";
                if (Car.IsDoorDetached(index))
                    status += $"   {WheelLabels[index]} DOOR OFF";
            }
            return status;
        }

        private void FixedUpdate()
        {
            if (settleSteps > 0)
            {
                settleSteps--;
                Car.ApplyControls(0f, 1f, 0f, false, false);
                return;
            }
            if (launchAfterSettling)
            {
                launchAfterSettling = false;
                Car.Launch(direction: Vector3.forward);
            }
            if (IsBrakeScenario)
                brakeRun.Observe(Car.Body.position, Car.Speed, brake > 0f,
                    handbrake || throttle > 0f || Car.PeakImpact > 50f || testSettingsChanged);
            Car.ApplyControls(throttle, brake, steer, handbrake, !IsBrakeScenario);
            if (telemetry != null)
            {
                try
                {
                    telemetry.Sample(Scenarios[scenario], Car, brakeRun, throttle, brake, steer, handbrake, runNumber);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    StopTelemetry();
                    telemetryStatus = "CSV ERROR";
                    Debug.LogWarning(error.Message);
                }
            }
        }

        private void ToggleTelemetry()
        {
            if (telemetry != null)
            {
                StopTelemetry();
                return;
            }

            try
            {
                string directory = Path.Combine(Application.persistentDataPath, "Telemetry");
                Directory.CreateDirectory(directory);
                string filename = $"run-{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}.csv";
                string path = Path.Combine(directory, filename);
                telemetry = new RunTelemetry(path);
                telemetryStatus = "REC";
                Debug.Log($"Recording telemetry to {path}");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                telemetryStatus = "CSV ERROR";
                Debug.LogWarning(error.Message);
            }
        }

        private void StopTelemetry()
        {
            if (telemetry == null)
                return;

            var recording = telemetry;
            telemetry = null;
            try
            {
                recording.Dispose();
                telemetryStatus = "CSV SAVED";
            }
            catch (IOException error)
            {
                telemetryStatus = "CSV ERROR";
                Debug.LogWarning(error.Message);
            }
        }

        private void OnDisable() => StopTelemetry();

        private void LateUpdate() => MoveCamera(1f - Mathf.Exp(-Time.deltaTime * 6f));

        private void MoveCamera(float blend)
        {
            Vector3 forward = Vector3.ProjectOnPlane(Car.transform.forward, Vector3.up);
            if (forward.sqrMagnitude > .04f)
                heading = Vector3.Slerp(heading, forward.normalized, blend);

            Vector3 direction = Quaternion.AngleAxis(cameraYaw + (sideView ? 90f : 0f), Vector3.up) * heading;
            Vector3 pivot = Car.transform.position + Vector3.up * .8f;
            float distance = cameraDistance + Mathf.Min(2f, Car.Speed * .055f);
            float pitch = cameraPitch * Mathf.Deg2Rad;
            Vector3 offset = distance * (-direction * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch));
            Vector3 desired = pivot + offset;
            const int EnvironmentMask = 1 << 0;
            bool blocked = Physics.SphereCast(pivot, .2f, offset.normalized, out RaycastHit hit, offset.magnitude, EnvironmentMask);
            if (blocked)
                desired = pivot + offset.normalized * Mathf.Max(.3f, hit.distance - .2f);

            Transform cameraTransform = ChaseCamera.transform;
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, desired, blocked ? 1f : blend);
            cameraTransform.LookAt(pivot + heading * (Mathf.Cos(cameraYaw * Mathf.Deg2Rad) * (sideView ? 0f : 1.5f)));
        }
    }
}
