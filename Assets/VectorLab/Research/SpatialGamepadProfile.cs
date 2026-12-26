using System;
using System.Globalization;

namespace VectorLab.Research
{
    // Explicit legacy axis/button profile, independent of Unity and PlayerPrefs.
    public sealed class SpatialGamepadProfile
    {
        public const int AxisCount=16,ButtonCount=20,DeviceCount=8;
        // 0 = automatic single-device mode; 1..8 = explicit Unity joystick slot.
        public int SteerDevice,ThrottleDevice,BrakeDevice,ClutchDevice,ButtonDevice;
        public bool ExplicitDevices=>SteerDevice!=0;
        public bool HPatternEnabled;
        public int ShifterDevice;
        public int[] GearButtons={14,8,9,10,11,12,13};
        public bool ValidHPattern
        {
            get
            {
                if(GearButtons==null||GearButtons.Length!=SpatialHPattern.PositionCount||
                    (ExplicitDevices?!Slot(ShifterDevice):ShifterDevice!=0))return false;
                int seen=0;
                foreach(int button in GearButtons)
                {
                    if(button<0||button>=ButtonCount||(seen&(1<<button))!=0)return false;
                    if(HPatternEnabled&&ShifterDevice==ButtonDevice&&(button==StarterButton||button==ReverseButton))return false;
                    seen|=1<<button;
                }
                return true;
            }
        }
        public SpatialAxisCalibration SteerCalibration,ThrottleCalibration,BrakeCalibration,ClutchCalibration;
        public string CalibrationIdentity="";
        public bool HasCalibration=>SteerCalibration.Enabled||ThrottleCalibration.Enabled||BrakeCalibration.Enabled||ClutchCalibration.Enabled;
        public bool CalibrationMatches(string identity)=>!HasCalibration||
            (!string.IsNullOrEmpty(identity)&&identity==CalibrationIdentity);
        public string AxisBindingKey=>FormattableString.Invariant($"{SteerDevice}/{SteerAxis}|{ThrottleDevice}/{ThrottleAxis}|{BrakeDevice}/{BrakeAxis}|{ClutchDevice}/{ClutchAxis}|{ButtonDevice}|{(int)ThrottleMode}|{(int)BrakeMode}|{(int)ClutchMode}");
        public void ClearCalibrations()
        {SteerCalibration=ThrottleCalibration=BrakeCalibration=ClutchCalibration=default;CalibrationIdentity="";}
        public SpatialAxisCalibration GetCalibration(int channel)
        {
            switch(channel){case 0:return SteerCalibration;case 1:return ThrottleCalibration;case 2:return BrakeCalibration;case 3:return ClutchCalibration;default:throw new ArgumentOutOfRangeException(nameof(channel));}
        }
        public void SetCalibration(int channel,SpatialAxisCalibration value,string identity)
        {
            if(channel<0||channel>3||!value.Valid(channel==0)||(value.Enabled&&string.IsNullOrEmpty(identity)))
                throw new ArgumentException("Invalid axis calibration");
            if(value.Enabled&&HasCalibration&&!CalibrationMatches(identity))ClearCalibrations();
            switch(channel){case 0:SteerCalibration=value;break;case 1:ThrottleCalibration=value;break;case 2:BrakeCalibration=value;break;case 3:ClutchCalibration=value;break;}
            if(value.Enabled)CalibrationIdentity=identity;
            if(!HasCalibration)CalibrationIdentity="";
        }
        public void SetExplicitDevices(bool enabled)
        {
            ClearCalibrations();
            // A steering wheel has its paddles where a pad has the shoulder buttons.
            if(enabled&&HasButtons(12,13,1,2))SetButtons(1,2,5,4);else if(!enabled&&HasButtons(1,2,5,4))SetButtons(12,13,1,2);
            SteerDevice=ThrottleDevice=BrakeDevice=ClutchDevice=ButtonDevice=ShifterDevice=enabled?1:0;
        }
        public bool UsesDevice(int slot)=>slot==SteerDevice||slot==ThrottleDevice||slot==BrakeDevice||slot==ClutchDevice||slot==ButtonDevice||(HPatternEnabled&&slot==ShifterDevice);
        private static bool Slot(int value)=>value>=1&&value<=DeviceCount;
        private bool ValidDevices=>ExplicitDevices?
            Slot(SteerDevice)&&Slot(ThrottleDevice)&&Slot(BrakeDevice)&&Slot(ClutchDevice)&&Slot(ButtonDevice):
            ThrottleDevice==0&&BrakeDevice==0&&ClutchDevice==0&&ButtonDevice==0;
        private static bool Different(int slotA,int axisA,int slotB,int axisB)=>slotA!=slotB||axisA!=axisB;
        private bool ValidAxes=>SteerAxis>=0&&SteerAxis<AxisCount&&ThrottleAxis>=0&&ThrottleAxis<AxisCount&&
            BrakeAxis>=0&&BrakeAxis<AxisCount&&ClutchAxis>=0&&ClutchAxis<AxisCount&&
            Different(SteerDevice,SteerAxis,ThrottleDevice,ThrottleAxis)&&Different(SteerDevice,SteerAxis,BrakeDevice,BrakeAxis)&&
            Different(SteerDevice,SteerAxis,ClutchDevice,ClutchAxis)&&Different(ThrottleDevice,ThrottleAxis,BrakeDevice,BrakeAxis)&&
            Different(ThrottleDevice,ThrottleAxis,ClutchDevice,ClutchAxis)&&Different(BrakeDevice,BrakeAxis,ClutchDevice,ClutchAxis);
        // Only selected slots participate in the identity check; unused devices do not affect driving.
        public string DeviceIdentity(string[] names)
        {
            if(!Valid||names==null)return null;
            if(!ExplicitDevices)
            {
                string single=null;
                for(int i=0;i<names.Length;i++)
                {
                    if(string.IsNullOrEmpty(names[i]))continue;
                    if(single!=null||i>=DeviceCount)return null;
                    single=(i+1)+":"+names[i].Length+":"+names[i];
                }
                return single;
            }
            var identity=new System.Text.StringBuilder();
            for(int slot=1;slot<=DeviceCount;slot++)
            {
                if(!UsesDevice(slot))continue;
                if(slot>names.Length||string.IsNullOrEmpty(names[slot-1]))return null;
                string name=names[slot-1];identity.Append(slot).Append(':').Append(name.Length).Append(':').Append(name).Append(';');
            }
            return identity.ToString();
        }
        public enum PedalMode { Positive, Negative, SignedPositive, SignedNegative }
        public int SteerAxis=0,ThrottleAxis=9,BrakeAxis=8,ClutchAxis=4;
        // An ordinary pad has ten buttons. It needs neither a reverse button (the brake does that) nor one for
        // the key (that is in the menu of the car); both can still be given one.
        public int ReverseButton=12,StarterButton=13,UpButton=1,DownButton=2;
        public bool HasButtons(int reverse,int starter,int up,int down)=>ReverseButton==reverse&&StarterButton==starter&&UpButton==up&&DownButton==down;
        public void SetButtons(int reverse,int starter,int up,int down){ReverseButton=reverse;StarterButton=starter;UpButton=up;DownButton=down;}
        public bool InvertSteer;
        public PedalMode ThrottleMode,BrakeMode,ClutchMode;
        public float PedalDeadzone=.05f,SteerDeadzone=.12f,SteerExponent=1f;
        public SpatialGamepadProfile Copy()
        {
            var copy=(SpatialGamepadProfile)MemberwiseClone();
            copy.GearButtons=(int[])GearButtons.Clone();return copy;
        }
        private static bool Between(float x,float min,float max)=>x>=min&&x<=max;
        private static bool Distinct(int a,int b,int c,int d,int limit)=>
            a>=0&&a<limit&&b>=0&&b<limit&&c>=0&&c<limit&&d>=0&&d<limit&&
            a!=b&&a!=c&&a!=d&&b!=c&&b!=d&&c!=d;
        public bool Valid=>ValidDevices&&ValidAxes&&ValidHPattern&&
            SteerCalibration.Valid(true)&&ThrottleCalibration.Valid(false)&&BrakeCalibration.Valid(false)&&ClutchCalibration.Valid(false)&&
            (HasCalibration?!string.IsNullOrEmpty(CalibrationIdentity):string.IsNullOrEmpty(CalibrationIdentity))&&
            Distinct(ReverseButton,StarterButton,UpButton,DownButton,ButtonCount)&&
            (int)ThrottleMode>=0&&(int)ThrottleMode<=3&&(int)BrakeMode>=0&&(int)BrakeMode<=3&&(int)ClutchMode>=0&&(int)ClutchMode<=3&&
            Between(PedalDeadzone,0,.4f)&&Between(SteerDeadzone,0,.4f)&&Between(SteerExponent,.5f,3f);
        public static bool ValidRaw(float raw)=>Between(raw,-1,1);
        public float Pedal(float raw,PedalMode mode,SpatialAxisCalibration calibration=default)
        {
            if(!ValidRaw(raw))return 0;
            if(calibration.Enabled)return SpatialAnalogInput.Pedal(calibration.Normalize(raw,false),PedalDeadzone);
            switch(mode)
            {
                case PedalMode.Negative:raw=-raw;break;
                case PedalMode.SignedPositive:raw=(raw+1)*.5f;break;
                case PedalMode.SignedNegative:raw=(1-raw)*.5f;break;
            }
            return SpatialAnalogInput.Pedal(raw,PedalDeadzone);
        }
        public float Steer(float raw)
        {
            if(!ValidRaw(raw))return 0;
            if(SteerCalibration.Enabled)raw=SteerCalibration.Normalize(raw,true);
            float value=SpatialAnalogInput.Steer(InvertSteer?-raw:raw,SteerDeadzone);
            return Math.Sign(value)*(float)Math.Pow(Math.Abs(value),SteerExponent);
        }
        public string Encode()=>FormattableString.Invariant($"4|{SteerAxis}|{ThrottleAxis}|{BrakeAxis}|{ClutchAxis}|{ReverseButton}|{StarterButton}|{UpButton}|{DownButton}|{(InvertSteer?1:0)}|{(int)ThrottleMode}|{(int)BrakeMode}|{(int)ClutchMode}|{PedalDeadzone:R}|{SteerDeadzone:R}|{SteerExponent:R}|{SteerDevice}|{ThrottleDevice}|{BrakeDevice}|{ClutchDevice}|{ButtonDevice}|{SteerCalibration.Encode()}|{ThrottleCalibration.Encode()}|{BrakeCalibration.Encode()}|{ClutchCalibration.Encode()}|{Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(CalibrationIdentity??""))}|{(HPatternEnabled?1:0)}|{ShifterDevice}|{string.Join(",",GearButtons)}");
        public static bool TryDecode(string encoded,out SpatialGamepadProfile profile)
        {
            profile=new SpatialGamepadProfile();
            if(string.IsNullOrEmpty(encoded))return false;
            var fields=encoded.Split('|');
            bool legacy=fields.Length==16&&fields[0]=="1";
            bool version2=fields.Length==21&&fields[0]=="2";
            bool version3=fields.Length==26&&fields[0]=="3";
            bool version4=fields.Length==29&&fields[0]=="4";
            if(!legacy&&!version2&&!version3&&!version4)return false;
            var numbers=new int[12];
            for(int i=0;i<numbers.Length;i++)
                if(!int.TryParse(fields[i+1],NumberStyles.Integer,CultureInfo.InvariantCulture,out numbers[i]))return false;
            if(numbers[8]!=0&&numbers[8]!=1)return false;
            var candidate=new SpatialGamepadProfile
            {
                SteerAxis=numbers[0],ThrottleAxis=numbers[1],BrakeAxis=numbers[2],ClutchAxis=numbers[3],
                ReverseButton=numbers[4],StarterButton=numbers[5],UpButton=numbers[6],DownButton=numbers[7],
                InvertSteer=numbers[8]==1,ThrottleMode=(PedalMode)numbers[9],BrakeMode=(PedalMode)numbers[10],ClutchMode=(PedalMode)numbers[11]
            };
            if(!legacy&&(!int.TryParse(fields[16],NumberStyles.Integer,CultureInfo.InvariantCulture,out candidate.SteerDevice)||
                !int.TryParse(fields[17],NumberStyles.Integer,CultureInfo.InvariantCulture,out candidate.ThrottleDevice)||
                !int.TryParse(fields[18],NumberStyles.Integer,CultureInfo.InvariantCulture,out candidate.BrakeDevice)||
                !int.TryParse(fields[19],NumberStyles.Integer,CultureInfo.InvariantCulture,out candidate.ClutchDevice)||
                !int.TryParse(fields[20],NumberStyles.Integer,CultureInfo.InvariantCulture,out candidate.ButtonDevice)))return false;
            candidate.ShifterDevice=candidate.ExplicitDevices?candidate.ButtonDevice:0;
            if(version4)
            {
                if(fields[26]!="0"&&fields[26]!="1")return false;
                candidate.HPatternEnabled=fields[26]=="1";
                if(!int.TryParse(fields[27],NumberStyles.Integer,CultureInfo.InvariantCulture,out candidate.ShifterDevice))return false;
                var bindings=fields[28].Split(',');
                if(bindings.Length!=SpatialHPattern.PositionCount)return false;
                for(int i=0;i<bindings.Length;i++)
                    if(!int.TryParse(bindings[i],NumberStyles.Integer,CultureInfo.InvariantCulture,out candidate.GearButtons[i]))return false;
            }
            if(version3||version4)
            {
                if(!SpatialAxisCalibration.TryDecode(fields[21],true,out candidate.SteerCalibration)||
                    !SpatialAxisCalibration.TryDecode(fields[22],false,out candidate.ThrottleCalibration)||
                    !SpatialAxisCalibration.TryDecode(fields[23],false,out candidate.BrakeCalibration)||
                    !SpatialAxisCalibration.TryDecode(fields[24],false,out candidate.ClutchCalibration))return false;
                try{candidate.CalibrationIdentity=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(fields[25]));}
                catch(FormatException){return false;}
            }
            if(!float.TryParse(fields[13],NumberStyles.Float,CultureInfo.InvariantCulture,out candidate.PedalDeadzone)||
                !float.TryParse(fields[14],NumberStyles.Float,CultureInfo.InvariantCulture,out candidate.SteerDeadzone)||
                !float.TryParse(fields[15],NumberStyles.Float,CultureInfo.InvariantCulture,out candidate.SteerExponent)||!candidate.Valid)return false;
            profile=candidate;return true;
        }
    }
}
