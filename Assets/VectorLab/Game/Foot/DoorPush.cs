using System;

namespace VectorLab.Research
{
    // A shop door opened by hand: whoever walks up to it lays a palm on the leaf and pushes it open ahead of them.
    // It swings away from them, inwards from the street and outwards from the room.
    public static class DoorPush
    {
        // Degrees of an open door; how far the palm is before the body, and where on the leaf it lies: from the hinge, of its width, and above the floor, m.
        public const float Swing=84,Palm=.42f,Grip=.80f,High=1.18f;
        // From where the hand comes up, m before the door, and how far beyond the door they are when it falls shut.
        public const float From=.80f,Past=1.2f;
        // At that distance the hand has to lie on the shut door already, so nobody walks up to it faster.
        public const double Pace=.55;
        // How far open, 0 to 1, the leaf is for somebody that far before the door; less than 0 behind it.
        public static float Open(double ahead,double wide)
        {
            if(wide<=1e-4||ahead>=Palm||ahead<=-Past)return 0;
            double reach=(Palm-ahead)/(Grip*wide);return reach>=1?1:(float)Math.Min(1,Math.Asin(reach)*180/Math.PI/Swing);
        }
        // Whether the palm lies on the leaf or is on its way there.
        public static bool Touches(double ahead,double aside,float open)=>ahead<From&&ahead>-.15&&open<.55f&&Math.Abs(aside)<.65;
    }
}
