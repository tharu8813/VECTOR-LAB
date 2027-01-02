#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Smooth dithered appearance/disappearance for distance-culled scenery, shadows, vehicles, people,
    // shop interiors, doors and street models so optimization boundaries never pop abruptly.
    public sealed partial class CityView
    {
        private struct SmallFade
        {
            public ShadowCastingMode BaseShadow;
            public float Fade, TargetFade;
            public float ShadowFade, TargetShadow;
            public bool Queued;
        }

        private readonly List<SmallFade> smallFades = new List<SmallFade>();
        private readonly List<int> activeSmallFades = new List<int>();

        private void RegisterSmallFade(Renderer renderer)
        {
            bool on = renderer.enabled;
            var mode = renderer.shadowCastingMode;
            smallFades.Add(new SmallFade
            {
                BaseShadow = mode == ShadowCastingMode.Off ? ShadowCastingMode.On : mode,
                Fade = on ? 1f : 0f,
                TargetFade = on ? 1f : 0f,
                ShadowFade = mode != ShadowCastingMode.Off ? 1f : 0f,
                TargetShadow = mode != ShadowCastingMode.Off ? 1f : 0f
            });
        }

        private void UpdateSmallTarget(int index, Renderer drawn, bool near, bool hasShadowLimit, bool casts, bool jump)
        {
            var s = smallFades[index];
            float targetFade = near ? 1f : 0f;
            float targetShadow = hasShadowLimit ? (near && casts ? 1f : 0f) : 1f;

            if (jump)
            {
                s.Fade = s.TargetFade = targetFade;
                s.ShadowFade = s.TargetShadow = targetShadow;
                s.Queued = false;
                if (drawn.enabled != near) drawn.enabled = near;
                if (hasShadowLimit)
                {
                    var mode = near && casts ? s.BaseShadow : ShadowCastingMode.Off;
                    if (drawn.shadowCastingMode != mode) drawn.shadowCastingMode = mode;
                }
                RenderMaterials.SetFade(drawn, 1f, 1f);
                smallFades[index] = s;
                return;
            }

            if (Mathf.Approximately(s.TargetFade, targetFade) && Mathf.Approximately(s.TargetShadow, targetShadow))
                return;

            s.TargetFade = targetFade;
            s.TargetShadow = targetShadow;
            if (near && !drawn.enabled)
            {
                drawn.enabled = true;
                if (s.Fade <= 0.001f) s.Fade = 0.01f;
            }
            if (hasShadowLimit && near && casts && drawn.shadowCastingMode == ShadowCastingMode.Off)
            {
                drawn.shadowCastingMode = s.BaseShadow;
                if (s.ShadowFade <= 0.001f) s.ShadowFade = 0.01f;
            }
            if (!s.Queued)
            {
                s.Queued = true;
                activeSmallFades.Add(index);
            }
            smallFades[index] = s;
        }

        private void StepSmallFades(float dt, bool jump)
        {
            if (jump)
            {
                activeSmallFades.Clear();
                return;
            }
            if (activeSmallFades.Count == 0 || dt <= 0f) return;

            float visualStep = Mathf.Min(dt, 0.08f) * 2.6f;
            float shadowStep = Mathf.Min(dt, 0.08f) * 1.9f;

            for (int k = activeSmallFades.Count - 1; k >= 0; k--)
            {
                int i = activeSmallFades[k];
                var (drawn, _, _, cast, _) = small[i];
                if (drawn == null)
                {
                    activeSmallFades.RemoveAt(k);
                    continue;
                }

                var s = smallFades[i];
                bool hasShadowLimit = cast > 0f && !float.IsInfinity(cast);
                s.Fade = Mathf.MoveTowards(s.Fade, s.TargetFade, visualStep);
                if (hasShadowLimit)
                    s.ShadowFade = Mathf.MoveTowards(s.ShadowFade, s.TargetShadow, shadowStep);
                else
                    s.ShadowFade = 1f;

                bool visualDone = Mathf.Abs(s.Fade - s.TargetFade) <= 0.001f;
                bool shadowDone = !hasShadowLimit || Mathf.Abs(s.ShadowFade - s.TargetShadow) <= 0.001f;

                if (s.Fade <= 0.001f && s.TargetFade <= 0f)
                {
                    if (drawn.enabled) drawn.enabled = false;
                    if (hasShadowLimit && drawn.shadowCastingMode != ShadowCastingMode.Off)
                        drawn.shadowCastingMode = ShadowCastingMode.Off;
                    RenderMaterials.SetFade(drawn, 1f, 1f);
                }
                else
                {
                    if (!drawn.enabled) drawn.enabled = true;
                    if (hasShadowLimit)
                    {
                        if (s.ShadowFade <= 0.001f && s.TargetShadow <= 0f)
                        {
                            if (drawn.shadowCastingMode != ShadowCastingMode.Off)
                                drawn.shadowCastingMode = ShadowCastingMode.Off;
                        }
                        else if (drawn.shadowCastingMode == ShadowCastingMode.Off)
                        {
                            drawn.shadowCastingMode = s.BaseShadow;
                        }
                    }
                    RenderMaterials.SetFade(drawn, s.Fade, hasShadowLimit ? s.ShadowFade : 1f);
                }

                if (visualDone && shadowDone)
                {
                    s.Fade = s.TargetFade;
                    s.ShadowFade = s.TargetShadow;
                    s.Queued = false;
                    if (s.Fade >= 0.999f && (!hasShadowLimit || s.ShadowFade >= 0.999f || s.ShadowFade <= 0.001f))
                        RenderMaterials.SetFade(drawn, 1f, 1f);
                    activeSmallFades.RemoveAt(k);
                }
                smallFades[i] = s;
            }
        }

        private static void ApplyCarFade(DrawnCar d, float visualFade, float shadowFade)
        {
            d.Fade = visualFade;
            d.ShadowFade = shadowFade;
            RenderMaterials.SetFade(d.Renderer, visualFade, shadowFade);
            if (d.Sign != null) RenderMaterials.SetFade(d.Sign, visualFade, shadowFade);
            if (d.WheelRenderers != null && d.Level == 0)
            {
                for (int i = 0; i < d.WheelRenderers.Length; i++)
                {
                    var wr = d.WheelRenderers[i];
                    if (wr != null) RenderMaterials.SetFade(wr, visualFade, shadowFade);
                }
            }
        }

        private static void ApplyPersonFade(DrawnPerson d, float visualFade, float shadowFade)
        {
            d.Fade = visualFade;
            d.ShadowFade = shadowFade;
            if (d.Renderer != null && d.Renderer.enabled)
                RenderMaterials.SetFade(d.Renderer, visualFade, shadowFade, 1f, defaultCameraFilter: true);
            if (d.StillLook != null && d.StillLook.enabled)
                RenderMaterials.SetFade(d.StillLook, visualFade, shadowFade, 1f, defaultCameraFilter: true);
            for (int i = 0; i < d.Worn.Count; i++)
            {
                var r = d.Worn[i];
                if (r != null && r.enabled)
                    RenderMaterials.SetFade(r, visualFade, shadowFade, 1f, defaultCameraFilter: true);
            }
            for (int i = 0; i < d.GuardDress.Count; i++)
            {
                var r = d.GuardDress[i];
                if (r != null && r.enabled)
                    RenderMaterials.SetFade(r, visualFade, shadowFade, 1f, defaultCameraFilter: true);
            }
        }
    }
}
#endif
