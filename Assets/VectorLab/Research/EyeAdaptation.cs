using System;

namespace VectorLab.Research
{
    // The eye behind the camera. The clock sets the exposure for the hour; this moves it a
    // little for what is really in sight: quickly closed against glare, slowly opened in the dark.
    // Only for what is far out of the usual: between a street and the sky over it, or a lit and a
    // dark side of the road, nothing changes. Else the whole picture got darker and brighter with
    // every turn of the view, by day as well as at night.
    public sealed class EyeAdaptation
    {
        // Steps of exposure: closed at most, opened at most; seconds for most of the way.
        public const float Closes=.4f,Opens=.4f,Quick=.7f,Slow=4.5f,Share=.3f;
        // Middle brightness of the picture, 0 to 1 as on the screen, that needs no change.
        public const float Usual=.22f;
        // Stops under and over it that are left alone: from .13 to .54 on the screen. Views of the towns by day, at dusk and at night lie at .17 to .47.
        public const float Dim=1.7f,Bright=2.9f;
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
            double bare=stops+drawnWith;bare=bare<-Dim?bare+Dim:bare>Bright?bare-Bright:0;wanted=(float)Math.Max(-Opens,Math.Min(Closes,bare*Share));
        }
        // More offset is a smaller opening.
        public void Step(float dt)
        {
            if(!(dt>0))return;
            Offset+=(wanted-Offset)*(1-(float)Math.Exp(-dt/(wanted>Offset?Quick:Slow)));
        }
    }
}
