using System;

namespace VectorLab.Research
{
    // The eye behind the camera. The clock sets the exposure for the hour; this moves it a
    // little for what is really in sight: quickly closed against lamps and a low sun, slowly
    // opened in the dark. Within narrow limits, so that night stays night.
    public sealed class EyeAdaptation
    {
        // Steps of exposure: closed at most, opened at most; seconds for most of the way.
        public const float Closes=.9f,Opens=.7f,Quick=.45f,Slow=4.5f,Share=.45f;
        // Middle brightness of the picture, 0 to 1 as on the screen, that needs no change.
        public const float Usual=.22f;
        public float Offset { get; private set; }
        private float wanted;
        public void Reset(){Offset=wanted=0;}
        // Brightness of the picture that was drawn with the offset of that time.
        public void Look(float brightness,float drawnWith)
        {
            if(!(brightness>=0)||brightness>1.01f)return;
            // The screen's curve: brightness grows with about the power .45 of the light.
            double stops=Math.Log(Math.Max(.004f,brightness)/Usual,2)/.45;
            // What it would be without the offset; so the eye does not chase its own change.
            double bare=stops+drawnWith;wanted=(float)Math.Max(-Opens,Math.Min(Closes,bare*Share));
        }
        // More offset is a smaller opening.
        public void Step(float dt)
        {
            if(!(dt>0))return;
            Offset+=(wanted-Offset)*(1-(float)Math.Exp(-dt/(wanted>Offset?Quick:Slow)));
        }
    }
}
