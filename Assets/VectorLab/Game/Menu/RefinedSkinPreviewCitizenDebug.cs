#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Dev debug overlay (F9) for inspecting nearby citizens' goals, states, destinations,
    // state duration, path failure counts, and NormalWait vs PathError classification.
    public sealed partial class RefinedSkinPreview
    {
        private bool citizenDebugOpen;
        private readonly List<CityLife.CitizenDiagnostic> citizenDiagList = new List<CityLife.CitizenDiagnostic>(8);
        private float citizenDiagNextAt;
        private int citizenDiagMoving, citizenDiagNormalWait, citizenDiagPathErrors;

        private void StepCitizenDebugInput()
        {
            if (Input.GetKeyDown(KeyCode.F9))
                citizenDebugOpen = !citizenDebugOpen;
        }

        private void DrawCitizenDebugOverlay()
        {
            if (!citizenDebugOpen || cityLife == null || (menu != null && menu.Open)) return;

            if (Time.unscaledTime >= citizenDiagNextAt)
            {
                citizenDiagNextAt = Time.unscaledTime + 0.25f;
                var origin = MapPlace;
                cityLife.GatherNearestDiagnostics(origin, 6, citizenDiagList, out citizenDiagMoving, out citizenDiagNormalWait, out citizenDiagPathErrors);
            }

            float w = 520f, h = 66f + citizenDiagList.Count * 22f;
            float x = 14f, y = 14f;
            GUI.color = new Color(0.05f, 0.07f, 0.10f, 0.86f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            string header = FormattableString.Invariant(
                $"[F9] Citizen AI Debug | Total={cityLife.People.Count} (Staff={cityLife.StaffAgents.Count}) | Moving={citizenDiagMoving} Wait={citizenDiagNormalWait} PathErr={citizenDiagPathErrors} | Fails={cityLife.TotalPathFailures} Recov={cityLife.PathRecoveries} | Jams={cityLife.World.DeadlocksUnresolved}");
            GUI.Label(new Rect(x + 8, y + 6, w - 16, 22), header);
            GUI.Label(new Rect(x + 8, y + 26, w - 16, 20), "ID   | Role                | Goal            | State        | Dur   | Fail | Stop");

            for (int i = 0; i < citizenDiagList.Count; i++)
            {
                var d = citizenDiagList[i];
                string line = FormattableString.Invariant(
                    $"#{d.Index,-4} {d.Role,-19} {d.Goal,-15} {d.State,-12} {d.StateDuration,5:F1}s f={d.PathFailures} {d.StopKind}:{d.StopDetail} -> ({d.Destination.X:F0},{d.Destination.Z:F0})");
                GUI.Label(new Rect(x + 8, y + 48 + i * 22, w - 16, 20), line);
            }
        }
    }
}
#endif
