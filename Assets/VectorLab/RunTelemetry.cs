using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace VectorLab
{
    public sealed class RunTelemetry : IDisposable
    {
        private static readonly string[] WheelNames = { "fl", "fr", "rl", "rr" };
        private readonly StreamWriter writer;
        private readonly StringBuilder row = new(512);
        private int step;

        public RunTelemetry(string path)
        {
            var header = new StringBuilder("step,time_s,run,scenario,speed_kmh,engine_rpm,gear,throttle,brake,steer,handbrake,grip,abs_enabled,brake_phase,brake_distance_m,peak_impulse_ns,max_dent_m,steering_bias_deg,x_m,z_m,heading_deg,yaw_rate_deg_s,yaw_assist_enabled,yaw_brake_correction,engine_damage,drivetrain_damage,engine_output_ratio,drivetrain_torque_ratio,shift_duration_s,front_bumper_detached,rear_bumper_detached,max_hull_retreat_m");
            foreach (string wheel in WheelNames)
                header.Append($",{wheel}_grounded,{wheel}_contact_force_n,{wheel}_forward_slip,{wheel}_sideways_slip,{wheel}_rpm,{wheel}_motor_nm,{wheel}_brake_nm,{wheel}_grip,{wheel}_damage,{wheel}_pressure_ratio,{wheel}_punctured,{wheel}_radius_m,{wheel}_spring_n_m,{wheel}_detached,{wheel}_door_detached");

            writer = new StreamWriter(path, false, new UTF8Encoding(false));
            writer.WriteLine(header.ToString());
        }

        public void Sample(string scenario, SedanDynamics car, BrakeRun run,
            float throttle, float brake, float steer, bool handbrake, int runNumber = 1)
        {
            row.Clear();
            row.Append(step++);
            Add((step - 1) * (double)SedanDynamics.StepSeconds);
            Add(runNumber);
            row.Append(',').Append(scenario);
            Add(car.Speed * 3.6f);
            Add(car.Rpm);
            Add(car.Gear);
            Add(throttle);
            Add(brake);
            Add(steer);
            Add(handbrake ? 1 : 0);
            Add(car.Grip);
            Add(car.Abs ? 1 : 0);
            row.Append(',').Append(run.State);
            Add(run.Distance);
            Add(car.PeakImpact);
            Add(car.MaximumDent);
            Add(car.SteeringDamage);
            Add(car.Body.position.x);
            Add(car.Body.position.z);
            Add(Mathf.DeltaAngle(0f, car.Body.rotation.eulerAngles.y));
            Add(car.Body.angularVelocity.y * Mathf.Rad2Deg);
            Add(car.SplitGrip && car.Abs && car.BrakeYawAssist ? 1 : 0);
            Add(car.BrakeYawCorrection);
            Add(car.EngineDamage);
            Add(car.DrivetrainDamage);
            Add(car.EngineOutputScale);
            Add(car.DrivetrainTorqueScale);
            Add(car.ShiftDuration);
            Add(car.FrontBumperDetached ? 1 : 0);
            Add(car.RearBumperDetached ? 1 : 0);
            Add(car.MaximumHullRetreat);

            for (int index = 0; index < car.Wheels.Length; index++)
            {
                var wheel = car.Wheels[index];
                var condition = car.GetWheelCondition(index);
                WheelHit hit = default;
                bool grounded = !condition.Detached && wheel.GetGroundHit(out hit);
                Add(grounded ? 1 : 0);
                if (grounded)
                {
                    Add(hit.force);
                    Add(hit.forwardSlip);
                    Add(hit.sidewaysSlip);
                }
                else
                {
                    row.Append(",,,");
                }
                Add(condition.Detached ? 0f : wheel.rpm);
                Add(wheel.motorTorque);
                Add(wheel.brakeTorque);
                Add(condition.Detached ? 0f : wheel.forwardFriction.stiffness);
                Add(condition.Damage);
                Add(condition.Detached ? 0f : condition.Pressure);
                Add(condition.Punctured ? 1 : 0);
                Add(condition.Detached ? 0f : wheel.radius);
                Add(condition.Detached ? 0f : wheel.suspensionSpring.spring);
                Add(condition.Detached ? 1 : 0);
                Add(car.IsDoorDetached(index) ? 1 : 0);
            }

            writer.WriteLine(row.ToString());
            if (step % 120 == 0)
                writer.Flush();
        }

        private void Add(double value) => row.Append(',').Append(value.ToString("0.######", CultureInfo.InvariantCulture));

        public void Dispose() => writer.Dispose();
    }
}
