#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Standalone research preview. Add to an empty GameObject in a test
    // scene; never attaches colliders, rigidbodies or the driving controller.
    [AddComponentMenu("Vector Lab/Research/Refined Skin Preview")]
    public sealed partial class RefinedSkinPreview : MonoBehaviour
    {
        public enum Impact { Front, Left, Right, Roof }
        [SerializeField] private Impact impact=Impact.Front;
        [SerializeField,Range(2.5f,3.5f)] private float speed=3f;
        [SerializeField] private Material skinMaterial;
        // Serialized references keep runtime-created materials available in a player build.
        [SerializeField] private Shader drivingSurfaceShader,drivingLineShader;
        public void ConfigureDrivingShaders(Shader surface,Shader line)
        {drivingSurfaceShader=surface;drivingLineShader=line;}
        [SerializeField] private TextAsset sedanSource;
        [SerializeField] private bool showSedan=true;
        public void SetSedanSource(TextAsset source){sedanSource=source;}
        public bool HasSedanSource=>sedanSource!=null;
        [SerializeField] private bool hideBrokenEdges=true;
        [SerializeField] private bool showBeams=true;
        [SerializeField] private bool autoRun;
        [SerializeField] private bool showControls=true;
        [SerializeField,Range(.1f,1f)] private float playbackRate=.25f;
        private const float Dt=1f/120;
        private const int Substeps=92, MaxTicksPerUpdate=2;
        [SerializeField] private bool drivingMode;
        [SerializeField] private Camera drivingCamera;
        private RefinedUnsprungSuspension drivingRig;
        private readonly RefinedDrivingPowertrain legacyPowertrain=new RefinedDrivingPowertrain();
        [SerializeField] private bool spatialDrivingMode;
        [SerializeField] private RefinedAxleDifferential.Mode spatialDifferential=RefinedAxleDifferential.Mode.Open;
        [SerializeField] private bool spatialBreakable;
        [SerializeField] private bool spatialManualTransmission,spatialAbs,spatialTcs,spatialPhysicalPowertrain,spatialIgnition,spatialAdvancedPowertrain;
        // Runtime-only experiment selector: 0 legacy, 1 advanced flat,
        // 2 advanced curb. Never silently change the shipped default.
        private int spatialTireMode;
        private bool spatialParkingBrake;
        // Explicit reset-time opt-in; J changes only the live assist policy.
        private bool spatialDriftLab;
        // Solid obstacles on a flat pad. Guides must be able to fail there.
        private enum SpatialMap { Pad, CrashArea, Runway, Meadow, City, Circuit, Seoul }
        private SpatialMap spatialMap;
        private bool SpatialFlatRoad=>SelectedRoad==SpatialDrivingRoadPreset.Mode.Legacy||SelectedRoad==SpatialDrivingRoadPreset.Mode.AdvancedFlat;
        private bool CrashAreaActive=>spatialMap==SpatialMap.CrashArea&&SpatialFlatRoad;
        private bool RunwayActive=>spatialMap==SpatialMap.Runway&&SpatialFlatRoad;
        private bool MeadowActive=>spatialMap==SpatialMap.Meadow&&SpatialFlatRoad;
        private bool CityActive=>(spatialMap==SpatialMap.City||spatialMap==SpatialMap.Seoul)&&SpatialFlatRoad;
        // Large maps use road handling and no pad speed limit.
        private bool OpenMapActive=>RunwayActive||MeadowActive||CityActive||CircuitActive;
        // The wide pad and the crash area too. Drift practice and the test roads keep the slow setup.
        private bool FreeSpeed(bool driftReady)=>OpenMapActive||CrashAreaActive||spatialMap==SpatialMap.Pad&&SpatialFlatRoad&&!driftReady;
        private bool MapActive=>CrashAreaActive||OpenMapActive;
        private void NextMap(){if(!SpatialFlatRoad)return;spatialMap=(SpatialMap)(((int)spatialMap+1)%Enum.GetValues(typeof(SpatialMap)).Length);ResetPreview();}
        private RefinedDrivingTrack.DriftCourse spatialDriftCourse;
        private SpatialDriftMetrics driftMetrics;
        private Mesh spatialRoadMesh;
        private Material spatialLowGripMaterial;
        private SpatialDrivingRoadPreset.Mode SelectedRoad=>(SpatialDrivingRoadPreset.Mode)spatialTireMode;
        private bool showRoadChoices;
        private SpatialAssistOptions spatialAssistOptions=SpatialAssistOptions.All;
        private bool showAssistPanel;
        private bool showTirePanel=true,showBrakePanel,showHydraulicPanel;
        private const float TireCurbStart=SpatialDrivingRoadPreset.TransitionZ,TireCurbHeight=SpatialDrivingRoadPreset.CurbHeight;
        private readonly Mesh[] individualWheelMeshes=new Mesh[4];
        private readonly Vector3[][] individualWheelVertices=new Vector3[4][];
        private readonly float[] renderedWheelRadius=new float[4];
        private Vector3[] originalWheelVertices;
        private readonly SpatialGearRequest gearRequest=new SpatialGearRequest();
        private int? scriptedGear;
        private float? scriptedClutchPedal;
        private bool scriptedStarter;
        private RefinedDrivingPowertrain.ShiftDecision displayedShiftDecision;
        private RefinedSpatialDrivingSession spatialSession;
        private RefinedDrivingPowertrain powertrain=>spatialSession==null?legacyPowertrain:spatialSession.Powertrain;
        private float SprungMass=>spatialSession!=null?spatialSession.Rig.SprungMass:drivingRig!=null?drivingRig.SprungMass:1;
        public bool IsSpatialDrivingMode=>drivingMode&&spatialDrivingMode;
        public int SpatialDetachedWheels=>spatialSession==null?0:spatialSession.Rig.DetachedWheelCount;
        public int SpatialBrokenGuides=>spatialSession==null?0:spatialSession.Rig.BrokenGuideCount;
        private readonly float[] drivingRoad=new float[4];
        private readonly RefinedTireDrive.Command[] drivingCommands=new RefinedTireDrive.Command[4];
        private readonly GameObject[] wheels=new GameObject[4];
        private RefinedSuspensionSupport drivingLayout;
        [SerializeField] private RefinedDrivingTrack.Mode drivingScenario;
        private RefinedDrivingTrack track;
        private GameObject roadObject,trackVisualRoot;
        private Material[] trackMarkMaterials;
        private bool outsideTrack;
        private bool showDrivingHud=true,showDrivingDiagnostics;
        private bool scriptedDrive;
        private float scriptedThrottle,scriptedReverse,scriptedBrake,scriptedSteer;
        // The menu check keeps to the road at a steady pace; straight on it met a tree sooner or later.
        private bool scriptedRoad;
        private bool gamepadEnabled,gamepadArmed,gamepadConnected;
        private const string PadProfileKey="VectorLab.GamepadProfile.v1";
        private SpatialGamepadProfile padProfile=new SpatialGamepadProfile(),padDraft;
        private bool padProfileLoaded,padCalibrationPage,padShifterPage,padDiscoveryPage;
        private SpatialFfbDiscovery.Result padDiscovery;
        private int padDiscoveryIndex;
        private SpatialFfbDiscovery.Preparation padFfbPlan;
        private float padFfbDryCommand;
        private readonly SpatialNativeVirtualFeedback nativeVirtual=new SpatialNativeVirtualFeedback();
        private SpatialFfbVirtualProfile virtualProfile,virtualProfileDraft;
        private const string FfbProfileKey="VectorLab.FfbVirtualProfiles.v1";
        private SpatialFfbProfileStore ffbProfiles=new SpatialFfbProfileStore(),ffbProfilesDraft;
        private bool ffbProfilesLoaded;
        private string ffbProfileMessage="";
        private void LoadFfbProfiles()
        {
            if(ffbProfilesLoaded)return;
            ffbProfilesLoaded=true;
            if(!SpatialFfbProfileStore.TryDecode(PlayerPrefs.GetString(FfbProfileKey,""),out ffbProfiles))
                ffbProfileMessage="Invalid saved FFB profiles; using empty defaults";
        }
        private ulong nativeArmTick;
        private bool nativeVirtualRequested;
        private static bool WindowsFfbPlatform=>
            (Application.platform==RuntimePlatform.WindowsPlayer||Application.platform==RuntimePlatform.WindowsEditor)&&IntPtr.Size==8;
        private readonly SpatialHPattern hPattern=new SpatialHPattern();
        private bool HPatternActive=>gamepadEnabled&&padProfile.HPatternEnabled&&spatialSession!=null&&powertrain.ManualTransmission;
        private int ReadShifterMask(SpatialGamepadProfile profile)
        {
            int mask=0;
            for(int i=0;i<SpatialHPattern.PositionCount;i++)
                if(PadButtonHeld(profile.ShifterDevice,profile.GearButtons[i]))mask|=1<<i;
            return mask;
        }
        private int padCaptureChannel=-1,padCaptureStage;
        private float padCaptureStart,padCaptureCenter;
        private string padCaptureIdentity,padCalibrationMessage="";
        private static readonly string[] CalibrationLabels={"Steering","Throttle","Brake","Clutch"};
        private string padDevice;
        private static readonly string[,] PadAxisNames=CreatePadAxisNames();
        private static string[,] CreatePadAxisNames()
        {
            var names=new string[SpatialGamepadProfile.DeviceCount+1,SpatialGamepadProfile.AxisCount];
            for(int slot=0;slot<names.GetLength(0);slot++)
                for(int axis=0;axis<names.GetLength(1);axis++)
                    names[slot,axis]=slot==0?"VL Pad Axis "+axis:"VL Pad "+slot+" Axis "+axis;
            return names;
        }
        // Gamepads come from Windows itself, wheels and other devices from Unity.
        private readonly XInputPads xinputPads=new XInputPads();
        private bool padDirect;
        private bool PadFocus=>Application.isFocused||xinputPads.Pretend.HasValue;
        private string padReported;
        private string PadIdentity(SpatialGamepadProfile profile,string[] names)=>xinputPads.Choose(profile,names);
        // Once a frame, before anything reads the gamepad.
        private void PollPads()
        {
            xinputPads.Poll(Time.realtimeSinceStartupAsDouble,PadFocus);
            LoadPadProfile();
            var names=Input.GetJoystickNames();
            string identity=PadIdentity(padDraft??padProfile,names);padDirect=identity==XInputPads.Identity;
            rumbleDevice.Preferred=padDirect?xinputPads.User:-1;
            string report=padDirect?"XInput "+(xinputPads.User+1)+" of "+xinputPads.Count:identity??"none";
            if(report==padReported)return;
            padReported=report;Debug.Log("VECTOR LAB GAMEPAD | "+report+" | Unity: "+string.Join(", ",names));
        }
        private float PadAxis(int slot,int index)=>slot==0&&padDirect?xinputPads.Axis(index):Input.GetAxisRaw(PadAxisNames[slot,index]);
        private bool PadButtonHeld(int slot,int index)=>slot==0&&padDirect?xinputPads.Held(index):Input.GetKey(PadButton(slot,index));
        private bool PadButtonDown(int slot,int index)=>slot==0&&padDirect?xinputPads.Pressed(index):Input.GetKeyDown(PadButton(slot,index));
        private static KeyCode PadButton(int slot,int index)=>(KeyCode)((int)KeyCode.JoystickButton0+slot*SpatialGamepadProfile.ButtonCount+index);
        private static bool PadSlotPresent(string[] names,int slot)=>slot>0&&slot<=names.Length&&!string.IsNullOrEmpty(names[slot-1]);
        private bool PadPreviewAvailable(SpatialGamepadProfile profile,string[] names,int slot)
            =>Application.isFocused&&(slot==0?PadIdentity(profile,names)!=null:PadSlotPresent(names,slot));
        private void LoadPadProfile()
        {
            if(padProfileLoaded)return;
            padProfileLoaded=true;
            SpatialGamepadProfile.TryDecode(PlayerPrefs.GetString(PadProfileKey,""),out padProfile);MenuPadProfile();
            float strength=PlayerPrefs.GetFloat(RumbleStrengthKey,(float)SpatialGamepadRumble.DefaultStrength);
            rumbleStrength=menu!=null?gameSettings.Rumble:strength>=0&&strength<=1?strength:(float)SpatialGamepadRumble.DefaultStrength;
        }
        private void OpenPadSettings()
        {
            LoadPadProfile();LoadFfbProfiles();PausePreview();padDraft=padProfile.Copy();rumbleStrengthDraft=rumbleStrength;
            ffbProfilesDraft=ffbProfiles.Copy();virtualProfileDraft=virtualProfile;padCalibrationPage=false;padShifterPage=false;padDiscoveryPage=false;padCaptureChannel=-1;padCalibrationMessage="";
        }
        private void ClosePadSettings(bool apply)
        {
            if(apply)
            {
                if(padDraft==null||!padDraft.Valid)return;
                padProfile=padDraft.Copy();
                if(ffbProfilesDraft!=null)
                {
                    ffbProfiles=ffbProfilesDraft.Copy();virtualProfile=virtualProfileDraft;
                    PlayerPrefs.SetString(FfbProfileKey,ffbProfiles.Encode());
                }
                rumbleStrength=rumbleStrengthDraft;PlayerPrefs.SetFloat(RumbleStrengthKey,rumbleStrength);gameSettings.Rumble=rumbleStrength;
                PlayerPrefs.SetString(PadProfileKey,padProfile.Encode());PlayerPrefs.Save();PadProfileChanged();
            }
            ffbProfilesDraft=null;virtualProfileDraft=default;
            padDraft=null;padCalibrationPage=false;padShifterPage=false;padDiscoveryPage=false;padCaptureChannel=-1;ClearGamepad();
            // Remain paused; P explicitly resumes. Never resume with held controls.
        }
        private float padThrottle,padBrake,padClutch,padSteer;
        private bool padReverse,padStarter;
        private float lastThrottle,lastBrake,lastReverse;
        private float feedbackPreviewGain=.5f;
        private readonly SpatialFeedbackOutput feedbackOutput=new SpatialFeedbackOutput();
        private SpatialVirtualFeedbackTransport virtualFeedback;
        private bool virtualFeedbackRequested;
        private static double FeedbackNow()=>System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
        private bool FeedbackPermitted=>spatialSession!=null&&running&&gamepadEnabled&&gamepadArmed&&Application.isFocused&&!failed&&!outsideTrack&&padDraft==null;
        // Gamepad motors. Same permission as steering feedback, but also valid
        // for the legacy driving model.
        private const string RumbleStrengthKey="VectorLab.GamepadRumble.v1";
        private float rumbleStrength=(float)SpatialGamepadRumble.DefaultStrength,rumbleStrengthDraft;
        private readonly SpatialGamepadRumble rumble=new SpatialGamepadRumble();
        private readonly XInputRumbleDevice rumbleDevice=new XInputRumbleDevice();
        private SpatialGamepadRumbleOutput rumbleOutput;
        private bool RumblePermitted=>drivingMode&&running&&!OnFoot&&gamepadEnabled&&gamepadArmed&&!scriptedDrive&&Application.isFocused&&!failed&&!outsideTrack&&padDraft==null;
        private void UpdateRumble()
        {
            if(rumbleOutput==null)rumbleOutput=new SpatialGamepadRumbleOutput(rumbleDevice);
            rumbleOutput.Update(FeedbackNow(),rumble.Current,rumbleStrength,RumblePermitted);
        }
        private void StopRumble(){rumble.Reset();rumbleOutput?.Stop();}
        private void StopVirtualFeedback(string reason)
        {
            StopRumble();
            feedbackOutput.Stop(reason);virtualFeedbackRequested=false;
            nativeVirtualRequested=false;if(nativeVirtual.Active)nativeVirtual.Close(reason);
        }
        private void UpdateNativeVirtualFeedback()
        {
            if(!nativeVirtualRequested)return;
            if(!FeedbackPermitted||!virtualProfile.Valid||
                !virtualProfile.TryCommand(spatialSession.LastForceFeedback.Filtered,out double command))
            {StopVirtualFeedback("Virtual permission lost");return;}
            if(!nativeVirtual.Active){nativeVirtualRequested=false;return;}
            ulong tick=(ulong)spatialSession.Ticks;
            if(tick<nativeArmTick){StopVirtualFeedback("Tick reset");return;}
            nativeVirtual.Update(tick-nativeArmTick,command);
            if(!nativeVirtual.Active||nativeVirtual.ClosePending)nativeVirtualRequested=false;
        }
        private void UpdateVirtualFeedback()
        {
            if(!virtualFeedbackRequested||!FeedbackPermitted){if(feedbackOutput.Status==SpatialFeedbackOutput.State.Armed)StopVirtualFeedback("Permission lost");return;}
            double now=FeedbackNow();
            if(feedbackOutput.Status==SpatialFeedbackOutput.State.Off)
            {
                virtualFeedback=new SpatialVirtualFeedbackTransport(FeedbackNow);
                if(!feedbackOutput.Arm(virtualFeedback,virtualFeedback.DeviceIdentity,now,spatialSession.Ticks))
                {virtualFeedbackRequested=false;return;}
            }
            feedbackOutput.Update(now,spatialSession.Ticks,spatialSession.LastForceFeedback.Filtered,
                Math.Min(feedbackPreviewGain,SpatialFeedbackOutput.MaximumGain),true);
            if(feedbackOutput.Status==SpatialFeedbackOutput.State.Fault)virtualFeedbackRequested=false;
        }
        private double FeedbackPreview=>spatialSession==null?0:spatialSession.LastForceFeedback.Preview(
            running&&gamepadEnabled&&gamepadArmed&&Application.isFocused&&!failed&&!outsideTrack&&padDraft==null,feedbackPreviewGain);
        private void ClearGamepad()
        {gamepadArmed=false;gamepadConnected=false;padDevice=null;padThrottle=padBrake=padClutch=padSteer=0;padReverse=padStarter=false;hPattern.Reset();spatialSession?.ResetForceFeedback();StopVirtualFeedback("Input cleared");}
        private void SampleGamepad()
        {
            if(!gamepadEnabled||!PadFocus){ClearGamepad();return;}
            LoadPadProfile();
            var profile=padProfile;
            string device=PadIdentity(profile,Input.GetJoystickNames());
            if(device==null||!profile.CalibrationMatches(device))
            {
                bool wasArmed=gamepadArmed;ClearGamepad();if(wasArmed&&running)PausePreview();return;
            }
            if(device!=padDevice)
            {
                bool wasArmed=gamepadArmed;ClearGamepad();
                if(wasArmed&&running){PausePreview();return;}
                padDevice=device;
            }
            gamepadConnected=true;
            float rawThrottle=PadAxis(profile.ThrottleDevice,profile.ThrottleAxis),rawBrake=PadAxis(profile.BrakeDevice,profile.BrakeAxis),
                rawClutch=PadAxis(profile.ClutchDevice,profile.ClutchAxis),rawSteer=PadAxis(profile.SteerDevice,profile.SteerAxis);
            if(!SpatialGamepadProfile.ValidRaw(rawThrottle)||!SpatialGamepadProfile.ValidRaw(rawBrake)||
                !SpatialGamepadProfile.ValidRaw(rawClutch)||!SpatialGamepadProfile.ValidRaw(rawSteer))
            {bool wasArmed=gamepadArmed;ClearGamepad();if(wasArmed&&running)PausePreview();return;}
            float throttle=profile.Pedal(rawThrottle,profile.ThrottleMode,profile.ThrottleCalibration),
                brake=profile.Pedal(rawBrake,profile.BrakeMode,profile.BrakeCalibration),
                clutch=profile.Pedal(rawClutch,profile.ClutchMode,profile.ClutchCalibration),steer=profile.Steer(rawSteer);
            bool reverse=PadButtonHeld(profile.ButtonDevice,profile.ReverseButton),starter=PadButtonHeld(profile.ButtonDevice,profile.StarterButton);
            bool direct=HPatternActive;
            int shifterMask=direct?ReadShifterMask(profile):0;
            bool up=!direct&&PadButtonHeld(profile.ButtonDevice,profile.UpButton),down=!direct&&PadButtonHeld(profile.ButtonDevice,profile.DownButton);
            if(!gamepadArmed)
            {
                gamepadArmed=throttle==0&&brake==0&&clutch==0&&steer==0&&!reverse&&!starter&&!up&&!down&&shifterMask==0;
                return;
            }
            padThrottle=throttle;padBrake=brake;padClutch=clutch;padSteer=steer;padReverse=reverse;padStarter=starter;
            if(running&&spatialSession!=null&&powertrain.ManualTransmission)
            {
                if(direct)hPattern.Observe(shifterMask);
                else
                {
                    bool upEdge=PadButtonDown(profile.ButtonDevice,profile.UpButton),downEdge=PadButtonDown(profile.ButtonDevice,profile.DownButton);
                    if(upEdge!=downEdge&&!wheelBusy)gearRequest.Request(Mathf.Clamp(powertrain.Gear+(upEdge?1:-1),-1,6));
                }
            }
            // An automatic has its lever on the same two buttons.
            else if(running&&!OnFoot&&!wheelBusy)
            {
                int step=(PadButtonDown(profile.ButtonDevice,profile.UpButton)?1:0)-(PadButtonDown(profile.ButtonDevice,profile.DownButton)?1:0);
                if(step!=0)PadGears(step,profile.ExplicitDevices);
            }
        }
        public bool IsDrivingMode=>drivingMode;
        public bool HasDrivingCamera=>drivingCamera!=null;
        public RefinedDrivingTrack.Mode DrivingScenario=>drivingScenario;
        public float DrivingForwardSpeed=>!drivingMode||solver==null?0:spatialSession!=null?spatialSession.ForwardSpeed:Vector3.Dot(solver.Momentum()/SprungMass,DriveForward());
        public int DrivingObstacleCount=>!drivingMode||solver==null?0:solver.BoxCount;
        public long DrivingBoxHits=>!drivingMode||solver==null?0:solver.BoxContactImpulseCount;
        public long DrivingGroundHits=>!drivingMode||solver==null?0:solver.PlaneContactImpulseCount;
        public Vector3 DrivingCenter=>!drivingMode||solver==null?Vector3.zero:(solver.Position(14)+solver.Position(15))*.5f;
        public Vector3 DrivingHeading=>!drivingMode||solver==null?Vector3.forward:DriveForward();
        public float DrivingSteering=>steering;
        public int DrivingGear=>powertrain.Gear;
        public bool DrivingOutsideTrack=>outsideTrack;
        // Smoke runner uses the same steering, powertrain and solver path as keyboard input.
        public void StepDrivingForSmoke(bool gas,bool reverse,bool brake,float steer,int? manualGear=null,float? clutchPedal=null,bool starter=false)
            =>StepDrivingAnalogForSmoke(gas?1f:0f,reverse?1f:0f,brake?1f:0f,steer,manualGear,clutchPedal,starter);
        public void StepDrivingAnalogForSmoke(float throttle,float reverse,float brake,float steer,int? manualGear=null,float? clutchPedal=null,bool starter=false)
        {
            if(!drivingMode||!Initialized||running||outsideTrack)throw new InvalidOperationException("Driving smoke requires initialized paused in-bounds mode");
            if(float.IsNaN(steer)||float.IsInfinity(steer))throw new ArgumentException("Nonfinite steering input");
            scriptedDrive=true;scriptedThrottle=throttle;scriptedReverse=reverse;scriptedBrake=brake;scriptedSteer=Mathf.Clamp(steer,-1,1);
            scriptedGear=manualGear;scriptedClutchPedal=clutchPedal;scriptedStarter=starter;
            try{StepPreview();}finally{scriptedDrive=false;scriptedGear=null;scriptedClutchPedal=null;scriptedStarter=false;}
        }
        public void ConfigureDrivingScenario(RefinedDrivingTrack.Mode mode)
        {
            if(!drivingMode||(int)mode<0||(int)mode>4)throw new ArgumentException("Invalid driving scenario");
            SelectTrack(mode);
        }
        private GUIStyle hudTitle,hudValue,hudSmall,hudText,hudButton;
        private static readonly string[] TrackButtons={"1  FREE","2  BRAKE","3  SLALOM","4  FRONT","5  OFFSET"};
        private Material roadMaterial,wheelMaterial,rimMaterial,rotorMaterial;
        private Mesh drivingWheelMesh;
        private int drivingSubsteps;
        // Allow up to 10 physics ticks (83 ms) per frame so game time stays real-time (1.0x) even during temporary FPS drops down to 12 FPS.
        private const int MaxDrivingTicksPerUpdate=10;
        private const double DrivingPhysicsBudgetMs=24;
        private long renderedTopology=-1;
        private bool renderedSedan,renderedHideBroken,beamGeometryDirty=true;
        private readonly int[] cachedPanelCounts=new int[5];
        private double framePhysicsMs;
        private float simulationRate;
        private float steering;
        private readonly float[] wheelAngles=new float[4];
        private Vector3 driveHeading=Vector3.forward;
        private RefinedDrivingHandling.CameraMode cameraMode;
        // Followed place and aim, before the player's own turn of the view.
        private bool cameraSnap=true;
        // Share of the way to the camera that no wall is in.
        private float cameraFree=1;
        private readonly CameraShake cameraShake=new CameraShake();
        private readonly CameraLead cameraLead=new CameraLead();
        private readonly CameraSwing cameraSwing=new CameraSwing();
        private float shakeMost;
        private RefinedDrivingAudio drivingAudio;
        private bool soundMuted;
        private float pendingImpact,tireSoundGain;
        private bool pendingShift;
        public void ConfigureDriving(Camera camera)
        {drivingMode=true;spatialDrivingMode=false;drivingCamera=camera;showBeams=false;autoRun=true;}
        public void ConfigureSpatialDriving(Camera camera)
        {
            ConfigureDriving(camera);spatialDrivingMode=true;drivingScenario=RefinedDrivingTrack.Mode.Free;
            // Holding the throttle through a fast corner spins the rear-drive car
            // without TCS. F8 and F10 still switch both off for drifting.
            spatialAbs=spatialTcs=true;
        }
        public Vector3 DrivingWheelPosition(int i)
        {
            if(i<0||i>=4||wheels[i]==null)throw new ArgumentException("Missing driving wheel");
            return wheels[i].transform.localPosition;
        }
        public Vector3 SpatialHubPosition(int i)
        {
            if(spatialSession==null||i<0||i>=4)throw new ArgumentException("Missing spatial hub");
            return spatialSession.Rig.HubPosition((RefinedSuspensionSupport.Corner)i);
        }
        private RefinedFrontChassis model;
        private NodeBeamSolver solver;
        private RefinedSkinBinding binding;
        private RefinedComponentGraph components;
        private RefinedSkinBinding.Panel releaseTarget;
        private int commandedCuts;
        private readonly Mesh[] meshes=new Mesh[5];
        private readonly GameObject[] panels=new GameObject[5];
        private readonly Vector3[] vertices=new Vector3[RefinedSkinBinding.VerticesPerPanel];
        private readonly int[] indices=new int[RefinedSkinBinding.IndicesPerPanel];
        private Material ownedMaterial,obstacleMaterial,beamMaterial;
        private GameObject obstacle,striker,beamObject;
        private Mesh beamMesh,sedanMesh;
        private GameObject sedanObject;
        private Material[] sedanMaterials;
        private RefinedSedanBinding sedanBinding;
        // An imported car in place of the sedan; null for the sedan.
        private CarView carView;
        private CarPanels carPanels;
        private CarScrapes carScrapes;
        private string carName=CarView.None;
        private Material TailLampMaterial=>carView!=null?carView.TailLamp:sedanMaterials[TailLampPanel];
        private Vector3[] sedanVertices;
        private RefinedSedanAsset sedanAsset;
        private int[][] sedanIndexBuffers;
        private int[] sedanIndexCounts;
        private RefinedCutSurface cutSurface;
        private GameObject cutObject;
        private Mesh cutMesh;
        private Material cutMaterial;
        [SerializeField] private bool showCutEdges=true;
        [SerializeField] private bool localSkinRotation;
        private int visibleSedanTriangles,visibleFallbackTriangles;
        private RefinedFragmentCoverage fragmentCoverage;
        private Vector3[] beamVertices;
        private int[] beamIndices;
        private int visibleTriangles,brokenBeams;
        private double lastStepMs,lastRefreshMs;
        private bool running,failed;
        private int completed,limit;
        private readonly FixedTickClock tickClock=new FixedTickClock(120);
        private bool spatialRenderDirty,spatialPoseInterpolated;
        private SpatialRenderSnapshots spatialSnapshots;
        private float spatialRenderAlpha;
        private Vector3 RenderNode(int i)=>spatialPoseInterpolated?spatialSnapshots.Node(i,spatialRenderAlpha):solver.Position(i);
        public int CompletedTicks=>completed;
        public bool Running=>running;
        public bool Failed=>failed;
        public int TickLimit=>limit;
        public int VisibleTriangles=>visibleTriangles;
        public int BrokenBeams=>brokenBeams;
        public int VisibleSedanTriangles=>visibleSedanTriangles;
        public int VisibleFallbackTriangles=>visibleFallbackTriangles;
        public int CutEdges=>cutSurface==null?0:cutSurface.CutEdges;
        public int DetachedNodes=>components==null?0:components.DetachedNodeCount;
        public bool Initialized=>solver!=null&&!failed;
        public void ConfigureImpact(Impact choice,float launchSpeed)
        {
            if((int)choice<0||(int)choice>3||float.IsNaN(launchSpeed)||float.IsInfinity(launchSpeed)||launchSpeed<2.5f||launchSpeed>3.5f)
                throw new ArgumentException("Invalid research impact");
            impact=choice;speed=launchSpeed;ResetPreview();
        }
        public int ReleasePanelPreview(RefinedSkinBinding.Panel panel)
        {
            if(!Initialized||running||!isActiveAndEnabled)return 0;
            try{int count=components.ReleasePanel(panel);commandedCuts+=count;Refresh();return count;}
            catch(Exception e){StopOnError(e);return 0;}
        }
        public double LastStepMs=>lastStepMs;
        public double LastRefreshMs=>lastRefreshMs;
        public double DroppedWallSeconds { get; private set; }

        private void OnEnable()
        {
            if(!Application.isPlaying)return;
            if(drivingMode){var last=GetComponent<LastOfFrame>();if(last==null)last=gameObject.AddComponent<LastOfFrame>();last.Then=LookAhead;}
            PrepareMenu();
            // With a menu the first scene is built behind the title, a little every frame.
            if(menu!=null){BeginGame();return;}
            try{Initialize();running=autoRun;}
            catch(Exception e){failed=true;running=false;Debug.LogException(e,this);if(drivingMode)SaveDrivingDiagnostic("initialization-failure",e);Release();}
        }
        private System.Collections.IEnumerator Start()
        {
            int aheadAt=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-ahead-check");
            if(aheadAt>=0&&drivingMode&&spatialDrivingMode){yield return CheckAhead(aheadAt+1<Environment.GetCommandLineArgs().Length&&int.TryParse(Environment.GetCommandLineArgs()[aheadAt+1],out int ticks)?ticks:1200);yield break;}
            if(drivingMode&&!Application.isBatchMode&&Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-seoul-perf-bench")>=0)
            {
                yield return RunSeoulPerfBench();
                yield break;
            }
            // Windowed render check through the normal player loop (needs a real
            // window; batch-mode Camera.Render does not exercise HDRP's frame loop).
            if(drivingMode&&!Application.isBatchMode&&(Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-render-png")>=0||
                Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-render-crash-film")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-render-tour")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-render-effects")>=0))
            {
                yield return RenderCheck();
                yield break;
            }
            // Explicit opt-in batch-only check; no physical acquisition, no
            // keyboard/focus bypass in normal gameplay.
            if(drivingMode&&spatialDrivingMode&&Application.isBatchMode&&
                Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-spatial-ffb-check")>=0)
            {
                PausePreview();yield return null;
                try
                {
                    RunSpatialFfbPlayerCheck();
                    Debug.Log("VECTOR LAB SPATIAL FFB PLAYER PASS | physics sample, native DLL, expiry, reopen, pause, prefs");
                    Application.Quit(0);
                }
                catch(Exception e)
                {
                    Debug.LogError("VECTOR LAB SPATIAL FFB PLAYER FAIL | "+e);
                    Application.Quit(1);
                }
                finally{StopVirtualFeedback("FFB smoke finished");}
                yield break;
            }
            // Exercise the actual packaged release executable, not the development smoke scene.
            bool fullSpatial=spatialDrivingMode&&Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-spatial-full-check")>=0;
            if(!drivingMode||!Application.isBatchMode||
                (!fullSpatial&&Array.IndexOf(Environment.GetCommandLineArgs(),spatialDrivingMode?"-vector-spatial-startup-check":"-vector-driving-startup-check")<0))yield break;
            PausePreview();
            yield return null; // allow deferred collider destruction
            try
            {
                if(!Initialized||!HasSedanSource||!HasDrivingCamera||!IsDrivingMode||
                    drivingSurfaceShader==null||drivingLineShader==null||CompletedTicks!=0)
                    throw new InvalidOperationException("Release scene initialization incomplete");
                int wheelCount=0,bodyCount=0;
                foreach(var filter in GetComponentsInChildren<MeshFilter>(true))
                {
                    if(!filter.gameObject.activeInHierarchy)continue;
                    if(filter.sharedMesh==null)throw new InvalidOperationException("Missing active mesh");
                    if(filter.name.StartsWith("Wheel ",StringComparison.Ordinal))wheelCount++;
                    if(filter.name==(carView!=null?"Car body":"Sedan cosmetic body"))bodyCount++;
                }
                if(wheelCount!=4||bodyCount!=1||GetComponentsInChildren<Collider>(true).Length!=0)
                    throw new InvalidOperationException("Release mesh hierarchy invalid");
                if(spatialDrivingMode&&!(spatialSession.Rig.ExperimentalAbs&&spatialSession.Rig.ExperimentalTcs))
                    throw new InvalidOperationException("Driving assists are not on by default");
                int ticks=spatialDrivingMode?72:12;
                for(int i=0;i<ticks;i++)
                {
                    StepDrivingForSmoke(true,false,false,0);
                    if(!Initialized||CompletedTicks!=i+1)throw new InvalidOperationException("Release motion tick "+i);
                    if(spatialDrivingMode)for(int w=0;w<4;w++)
                        if((DrivingWheelPosition(w)-SpatialHubPosition(w)).sqrMagnitude>1e-10f)
                            throw new InvalidOperationException("Spatial hub presentation mismatch");
                }
                if(!(DrivingForwardSpeed>0))throw new InvalidOperationException("Release vehicle did not move forward");
                if(fullSpatial)RunFullSpatialPlayerCheck();
                Debug.Log(spatialDrivingMode?"VECTOR LAB SPATIAL STARTUP PASS | 72 driven ticks, exact hub positions":"VECTOR LAB DRIVING RELEASE STARTUP PASS | 12 driven ticks, serialized scene, mesh hierarchy");
                Application.Quit(0);
            }
            catch(Exception e)
            {
                Debug.LogError((fullSpatial?"VECTOR LAB SPATIAL FULL FAIL | ":spatialDrivingMode?"VECTOR LAB SPATIAL STARTUP FAIL | ":"VECTOR LAB DRIVING RELEASE STARTUP FAIL | ")+e);
                Application.Quit(1);
            }
        }
        // Invoked only by the explicitly requested headless release check.
        // Use the same preview input/refresh path as the normal game.
        private void RunSpatialFfbPlayerCheck()
        {
            void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
            Require(WindowsFfbPlatform&&Initialized&&spatialSession!=null&&!Running&&CompletedTicks==0,"Spatial FFB initialization");
            Require(!SpatialFfbQualification.PhysicalOutputAvailable,"Physical output must remain blocked");
            // Sample real spatial physics before arming a short-lived worker;
            // slow headless physics must not artificially renew a lease.
            for(int i=0;i<12;i++)
            {
                StepDrivingAnalogForSmoke(.5f,0,0,i<6?0:.5f);
                Require(Initialized&&!Running&&spatialSession.Ticks==i+1&&CompletedTicks==i+1,"Analog physics tick "+i);
            }
            double torque=spatialSession.LastForceFeedback.Filtered;
            Require(!double.IsNaN(torque)&&!double.IsInfinity(torque)&&Math.Abs(torque)<=SpatialForceFeedback.MaximumTorque,"Physics FFB sample");
            var profile=new SpatialFfbVirtualProfile(Guid.NewGuid(),Guid.NewGuid(),true,.125);
            Require(profile.TryCommand(torque,out double normalized),"Physics command mapping");
            string key="VectorLab.FfbSmoke."+Guid.NewGuid().ToString("N");
            try
            {
                var store=new SpatialFfbProfileStore();
                Require(store.Set(profile),"Profile save");
                PlayerPrefs.SetString(key,store.Encode());PlayerPrefs.Save();
                Require(SpatialFfbProfileStore.TryDecode(PlayerPrefs.GetString(key,""),out var restored)&&
                    restored.TryGet(profile.Instance,profile.Product,out var saved)&&saved.Inverted&&saved.Gain==profile.Gain,"PlayerPrefs roundtrip");
            }
            finally{PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
            // The same C# wrapper used by N in gameplay. Wait on native
            // status only here, not in an interactive Unity frame.
            void Ready()
            {
                Require(nativeVirtual.Open(WindowsFfbPlatform),"Native DLL open: "+nativeVirtual.Message);
                double end=FeedbackNow()+2;
                while(nativeVirtual.Poll()&&nativeVirtual.Last.State!=SpatialNativeVirtualFeedback.State.Ready&&FeedbackNow()<end)
                    System.Threading.Thread.Sleep(1);
                Require(nativeVirtual.Active&&nativeVirtual.Last.State==SpatialNativeVirtualFeedback.State.Ready,"Native worker ready: "+nativeVirtual.Message);
            }
            void Written(ulong tick,double command)
            {
                nativeVirtual.Update(tick,command);
                double end=FeedbackNow()+2;
                while(nativeVirtual.Poll()&&nativeVirtual.Last.LastWritten<tick&&FeedbackNow()<end)
                    System.Threading.Thread.Sleep(1);
                Require(nativeVirtual.Active&&nativeVirtual.Last.LastWritten==tick&&nativeVirtual.Last.Normalized==command,"Native command mismatch: "+nativeVirtual.Message);
            }
            try
            {
                Ready();Written((ulong)spatialSession.Ticks,normalized);
                // Also test a known nonzero signed command independent of the
                // physics sample, which may legitimately be zero.
                Written((ulong)spatialSession.Ticks+1,-.125);
                double end=FeedbackNow()+2;
                while(nativeVirtual.Poll()&&FeedbackNow()<end)System.Threading.Thread.Sleep(1);
                Require(!nativeVirtual.Active&&nativeVirtual.Last.State==SpatialNativeVirtualFeedback.State.Fault&&
                    nativeVirtual.Last.Reason==4&&nativeVirtual.Last.Normalized==0,"Native expiry without frame commands");
                Ready();Written(1,.125);
                PausePreview();
                Require(!nativeVirtual.Active&&!nativeVirtual.ClosePending&&!Running,"Pause did not release native worker");
                Ready();ResetPreview();PausePreview();
                Require(!nativeVirtual.Active&&!nativeVirtual.ClosePending&&Initialized&&CompletedTicks==0,"Reset did not release native worker");
                Debug.Log(FormattableString.Invariant($"VECTOR LAB FFB PLAYER SAMPLE | torque_nm={torque:R} | normalized={normalized:R}"));
            }
            finally{StopVirtualFeedback("FFB player check cleanup");}
        }

        private void RunFullSpatialPlayerCheck()
        {
            void Require(bool ok,string message)
            {if(!ok)throw new InvalidOperationException(message);}
            void CheckVisuals()
            {
                int wheelCount=0,bodyCount=0;
                Mesh shared=null;
                foreach(var filter in GetComponentsInChildren<MeshFilter>(false))
                {
                    Require(filter.sharedMesh!=null,"Missing active spatial mesh");
                    if(filter.name.StartsWith("Wheel ",StringComparison.Ordinal))
                    {
                        wheelCount++;
                        Require(filter.sharedMesh.vertexCount==1040&&filter.sharedMesh.subMeshCount==3,"Spatial wheel mesh dimensions");
                        // Pressure mechanics deforms each tire, so those wheels own a mesh.
                        if(spatialSession.Rig.ExperimentalPressureMechanics)
                            Require(filter.sharedMesh!=drivingWheelMesh&&Array.IndexOf(individualWheelMeshes,filter.sharedMesh)==Array.IndexOf(wheels,filter.gameObject),"Pressure tire mesh not owned by its wheel");
                        else if(shared==null)shared=filter.sharedMesh;else Require(shared==filter.sharedMesh,"Spatial wheel mesh not shared");
                    }
                    if(filter.name=="Sedan cosmetic body")
                    {bodyCount++;Require(filter.sharedMesh.vertexCount==2008&&filter.sharedMesh.subMeshCount==8,"Spatial sedan mesh dimensions");}
                }
                Require(wheelCount==4&&bodyCount==1&&GetComponentsInChildren<Rigidbody>(false).Length==0,"Spatial visual hierarchy");
                // Unity destroys primitive colliders at end of frame; they must
                // be disabled immediately even during same-frame reset checks.
                foreach(var collider in GetComponentsInChildren<Collider>(false))
                    Require(!collider.enabled,"Unexpected enabled spatial collider");
                for(int i=0;i<4;i++)
                    Require((DrivingWheelPosition(i)-SpatialHubPosition(i)).sqrMagnitude<1e-10f,"Spatial hub visual mismatch "+i);
            }
            void ResetFor(RefinedAxleDifferential.Mode mode,bool breakable=false,bool manual=false,bool abs=false,bool tcs=false,bool physical=false,bool advanced=false)
            {
                spatialDifferential=mode;spatialBreakable=breakable;
                spatialManualTransmission=manual;spatialAbs=abs;spatialTcs=tcs;spatialPhysicalPowertrain=physical;spatialIgnition=false;spatialAdvancedPowertrain=advanced;ResetPreview();PausePreview();
                Require(Initialized&&CompletedTicks==0&&spatialSession!=null&&spatialSession.Ticks==0&&
                    spatialSession.Differential.Kind==mode&&spatialSession.Rig.Breakable==breakable&&
                    spatialSession.Powertrain.ManualTransmission==manual&&spatialSession.Rig.ExperimentalAbs==abs&&
                    spatialSession.Rig.ExperimentalTcs==tcs&&spatialSession.ExperimentalPhysicalPowertrain==physical&&
                    spatialSession.ExperimentalThermal==advanced&&spatialSession.ExperimentalDrivetrainLosses==advanced&&
                    spatialSession.ExperimentalThermalProtection==advanced&&spatialSession.ExperimentalCoolingCircuit==advanced&&
                    spatialSession.ExperimentalCoolingDamage==advanced&&spatialSession.ExperimentalPowertrainWear==advanced&&
                    spatialSession.ExperimentalStructuralPowertrain==advanced&&
                    SpatialBrokenGuides==0&&SpatialDetachedWheels==0&&Math.Abs(DrivingForwardSpeed)<.001f,"Spatial scene reset");
                CheckVisuals();
            }
            double maxResidual=0;
            void Step(bool gas=false,bool reverse=false,bool brake=false,float steer=0,int? manualGear=null,float? clutchPedal=null)
            {
                int expected=CompletedTicks+1;
                var before=spatialSession.Rig.Momentum();
                StepDrivingForSmoke(gas,reverse,brake,steer,manualGear,clutchPedal);
                Require(Initialized&&!Running&&!DrivingOutsideTrack&&CompletedTicks==expected&&spatialSession.Ticks==expected,"Spatial runtime tick "+expected);
                var t=spatialSession.LastTick;
                double residual=(spatialSession.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse-spatialSession.LastAirImpulse-spatialSession.LastLooseImpulse).magnitude;
                Require(!double.IsNaN(residual)&&!double.IsInfinity(residual)&&residual<2,"Spatial runtime momentum balance");
                maxResidual=Math.Max(maxResidual,residual);
                for(int i=0;i<4;i++)
                    Require((DrivingWheelPosition(i)-SpatialHubPosition(i)).sqrMagnitude<1e-10f,"Spatial moving hub mismatch "+i);
            }
            ResetFor(RefinedAxleDifferential.Mode.LimitedSlip);
            for(int i=0;i<72;i++)Step(gas:true);
            float launch=DrivingForwardSpeed;
            Require(launch>.15f&&DrivingGear>=1,"Spatial launch");
            for(int i=0;i<120;i++)Step(brake:true);
            float stopped=DrivingForwardSpeed;
            Require(Math.Abs(stopped)<launch,"Spatial brake");
            ResetFor(RefinedAxleDifferential.Mode.LimitedSlip);
            for(int i=0;i<84;i++)Step(reverse:true);
            Require(DrivingGear==-1&&DrivingForwardSpeed<-.1f,"Spatial reverse");
            ResetFor(RefinedAxleDifferential.Mode.LimitedSlip);
            var initialHeading=DrivingHeading;
            // Road handling turns the wheel at 45 degrees a second.
            for(int i=0;i<60;i++)Step(gas:true,steer:1);
            Require(DrivingSteering>20&&Math.Abs(Vector3.Cross(initialHeading,DrivingHeading).y)>.0001f,"Spatial steering");
            ResetFor(RefinedAxleDifferential.Mode.Locked);
            for(int i=0;i<12;i++)Step(gas:true);
            Require(Math.Abs(spatialSession.Rig.AngularSpeed(RefinedSuspensionSupport.Corner.RearLeft)-
                spatialSession.Rig.AngularSpeed(RefinedSuspensionSupport.Corner.RearRight))<1e-8,"Spatial locked axle");
            ResetFor(RefinedAxleDifferential.Mode.Open,true);
            var rear=RefinedSuspensionSupport.Corner.RearLeft;
            // Commanded release is not a collision; verify the presentation
            // and blocked torque independently of natural fracture thresholds.
            spatialSession.Rig.BreakGuide(rear,0);spatialSession.Rig.BreakGuide(rear,1);
            Step(gas:true);
            Require(SpatialBrokenGuides==2&&SpatialDetachedWheels==1&&
                spatialSession.LastTick.RearInputAngularImpulse==0&&spatialSession.LastTick.RejectedAxleAngularImpulse>0,
                "Spatial released hub and rejected axle drive");
            CheckVisuals();
            ResetFor(RefinedAxleDifferential.Mode.Open,manual:true,abs:true,tcs:true);
            Require(DrivingGear==0,"Manual neutral");
            Step(gas:true);Require(powertrain.WheelTorque==0,"Neutral no drive");
            Step(gas:true,manualGear:1);
            Require(DrivingGear==1&&powertrain.Shifting&&powertrain.WheelTorque==0,"Manual shift from preview");
            for(int i=0;i<48;i++)Step(gas:true);
            Require(!powertrain.Shifting&&DrivingForwardSpeed>.05f,"Manual launch");
            Step(brake:true);
            Debug.Log("VECTOR LAB SPATIAL ASSIST INPUT PASS | manual gear, ABS/TCS configuration, neutral, shift, launch");
            ResetFor(RefinedAxleDifferential.Mode.Open,manual:true,physical:true);
            Step(manualGear:1,clutchPedal:1);
            for(int i=0;i<30;i++)Step(gas:true,clutchPedal:1);
            Require(!powertrain.Shifting&&spatialSession.LastTick.PhysicalPowertrain&&powertrain.WheelTorque==0,"Physical clutch open");
            for(int i=0;i<24;i++)Step(gas:true,clutchPedal:.5f);
            Require(spatialSession.ClutchEngagementCommand==.5&&DrivingForwardSpeed>.01f,"Physical half clutch launch");
            Step(gas:true,clutchPedal:1);Require(powertrain.WheelTorque==0,"Physical clutch released torque");
            Debug.Log("VECTOR LAB SPATIAL CLUTCH INPUT PASS");
            ResetFor(RefinedAxleDifferential.Mode.Open);
            StepDrivingAnalogForSmoke(.8f,0,.25f,.4f);
            Require(CompletedTicks==1&&powertrain.BrakeTorque==225&&powertrain.WheelTorque==0&&DrivingSteering>0,"Spatial analog runtime brake priority");
            Debug.Log("VECTOR LAB SPATIAL ANALOG INPUT PASS");
            // Reads pad state through the player's native binding; starts no motor.
            int pads=XInputRumbleDevice.ConnectedCount(out _);
            Require(pads>=0&&(rumbleOutput==null||!rumbleOutput.Active),"XInput binding");
            Debug.Log("VECTOR LAB GAMEPAD RUMBLE BINDING PASS | connected="+pads);
            ResetFor(RefinedAxleDifferential.Mode.Open,breakable:true,physical:true,advanced:true);
            var coldHud=new SpatialPowertrainHudData(spatialSession);
            Require(coldHud.Warnings==SpatialPowertrainHudData.Warning.None&&coldHud.Fill==1,"Advanced HUD cold reset");
            for(int i=0;i<12;i++)Step(gas:true);
            var warmHud=new SpatialPowertrainHudData(spatialSession);
            Require(warmHud.EngineC>20&&spatialSession.LastThermalTick.CoolingCircuitEnabled,"Advanced runtime heat");
            for(int i=0;i<model.BeamCount;i++)
                if(SpatialPowertrainStructure.Classify(model.Beam(i))==SpatialPowertrainStructure.LinkKind.Coupling)solver.BreakBeam(i);
            Step(gas:true);
            var failedHud=new SpatialPowertrainHudData(spatialSession);
            Require(failedHud.Has(SpatialPowertrainHudData.Warning.TransferFailed)&&failedHud.Critical&&powertrain.WheelTorque==0,"Advanced HUD disconnected");
            Debug.Log("VECTOR LAB SPATIAL ADVANCED HUD PASS");
            ResetFor(RefinedAxleDifferential.Mode.Open);
            // Exercise the opt-in UI preset through actual player reset and
            // manual stepping; do not change the ordinary startup settings.
            spatialTireMode=1;ResetPreview();PausePreview();
            Require(Initialized&&spatialSession.Rig.ExperimentalPressureMechanics&&spatialSession.Rig.ExperimentalTireCondition,"Advanced tire preset");
            for(int i=0;i<4;i++)
                Require(individualWheelMeshes[i]!=null&&individualWheelMeshes[i]!=drivingWheelMesh&&
                    individualWheelMeshes[i].vertexCount==1040,"Independent tire presentation");
            for(int i=0;i<12;i++)Step(gas:true);
            double treadHeat=0;
            for(int i=0;i<4;i++)treadHeat+=spatialSession.Rig.TireCondition((RefinedSuspensionSupport.Corner)i).Heat;
            Require(treadHeat>0,"Advanced tire runtime heat");
            Require(spatialSession.Rig.ExperimentalBrakeThermal&&spatialSession.Rig.ExperimentalBrakeWear&&
                spatialSession.Rig.ExperimentalBrakeHydraulics&&spatialSession.Rig.ExperimentalBrakeFluid&&
                spatialSession.Rig.ExperimentalBrakePressure&&spatialSession.Rig.ExperimentalAbsValve==spatialAbs&&
                spatialSession.Rig.ExperimentalEbd==spatialAbs&&spatialSession.Rig.ExperimentalEsc==spatialAbs,"Advanced brake preset");
            for(int i=0;i<12;i++)Step(brake:true);
            double brakeHeat=0;
            for(int i=0;i<4;i++)brakeHeat+=spatialSession.Rig.BrakeThermal((RefinedSuspensionSupport.Corner)i).Heat;
            Require(brakeHeat>0&&spatialSession.Rig.BrakePressure(RefinedSuspensionSupport.Corner.FrontLeft).Fraction>0&&
                spatialSession.Rig.BrakeFluid(0).Heat>0,"Advanced brake runtime heat and pressure");
            // Exercise requested/effective option wiring with actual player resets.
            spatialAbs=true;spatialAssistOptions=SpatialAssistOptions.All;ResetPreview();PausePreview();
            Require(spatialSession.Rig.ExperimentalRscBrake&&spatialSession.Rig.ExperimentalAssistFailsafe,"All assist settings");
            spatialAssistOptions^=SpatialAssistOptions.Esc;ResetPreview();PausePreview();
            Require(spatialSession.Rig.ExperimentalEbd&&!spatialSession.Rig.ExperimentalEsc&&!spatialSession.Rig.ExperimentalRsc&&
                !spatialSession.Rig.ExperimentalRscBrake&&!spatialSession.Rig.ExperimentalAssistFailsafe,"Assist prerequisite reset");
            spatialAssistOptions=SpatialAssistOptions.All;ResetPreview();PausePreview();
            Require(spatialSession.Rig.ExperimentalRscBrake,"Restore requested assists");
            spatialTireMode=2;ResetPreview();PausePreview();
            Require(Initialized&&spatialSession.Road!=null&&spatialSession.Road.UseCurbCcd&&
                spatialSession.Road.UseBodyTerrainContact,"Curb experiment preset");
            for(int i=3;i<SpatialDrivingRoadPreset.Count;i++)
            {
                spatialTireMode=i;ResetPreview();PausePreview();
                Require(Initialized&&spatialSession.Road!=null&&spatialRoadMesh!=null&&spatialRoadMesh.vertexCount==51681&&
                    roadObject.GetComponent<Collider>()==null&&spatialLowGripMaterial!=null,"Mixed road player visual preset "+i);
                var vertices=spatialRoadMesh.vertices;
                Require((vertices[0]-spatialSession.Road.At(vertices[0]).Point).sqrMagnitude<1e-10f,"Road mesh height");
                Step(gas:true);
            }
            spatialTireMode=1;spatialDriftLab=true;spatialAssistOptions=SpatialAssistOptions.All;
            ResetFor(RefinedAxleDifferential.Mode.LimitedSlip,abs:true,tcs:true);
            Require(spatialSession.DriftModeAvailable&&!spatialSession.DriftModeActive,"Drift lab starts normal");
            Step(gas:true);
            var savedSession=spatialSession;var savedSolver=solver;int savedTicks=CompletedTicks;
            double savedHeat=spatialSession.Rig.LsdCondition.Heat;
            Require(ToggleDriftMode()&&spatialSession.DriftModeActive&&spatialSession==savedSession&&solver==savedSolver&&
                CompletedTicks==savedTicks&&spatialSession.Rig.LsdCondition.Heat==savedHeat,"Drift live toggle retains vehicle");
            Step(gas:true);
            Require(ToggleDriftMode()&&!spatialSession.DriftModeActive,"Drift normal return");
            ResetPreview();PausePreview();
            Require(spatialSession.DriftModeAvailable&&!spatialSession.DriftModeActive,"Drift lab reset starts normal");
            foreach(var course in new[]{RefinedDrivingTrack.DriftCourse.Skidpad,RefinedDrivingTrack.DriftCourse.FigureEight,RefinedDrivingTrack.DriftCourse.Slalom})
            {
                spatialDriftCourse=course;ResetPreview();PausePreview();
                Require(track.Course==course&&driftMetrics!=null&&track.Obstacles.Length==0&&track.CoursePointCount>0,"Drift course setup");
                Step(gas:true);
                Require(driftMetrics.Normal.Ticks==1&&driftMetrics.Drift.Ticks==0,"Normal course telemetry");
                Require(ToggleDriftMode(),"Course drift selection");Step(gas:true);
                Require(driftMetrics.Normal.Ticks==1&&driftMetrics.Drift.Ticks==1,"Drift course telemetry");
            }
            spatialDriftCourse=RefinedDrivingTrack.DriftCourse.None;
            spatialDriftLab=false;
            spatialTireMode=0;ResetFor(RefinedAxleDifferential.Mode.Open);
            Require(!spatialSession.Rig.ExperimentalDriftMode&&(spatialSession.RoadHandling?ToggleDriftMode()&&spatialSession.DriftModeActive&&ToggleDriftMode()&&!spatialSession.DriftModeActive:!ToggleDriftMode()),"Drift mode of a road car");
            Require(spatialRoadMesh==null&&spatialLowGripMaterial==null&&spatialSession.Road==null,"Road visual legacy reset");
            Require(!spatialSession.Rig.ExperimentalPressureMechanics&&individualWheelMeshes[0]==null,"Legacy tire reset");
            // Crash area through the player's own reset, input and drawing:
            // hit the wall, back off, steer away and drive on.
            foreach(int tires in new[]{0,1})
            {
                spatialTireMode=tires;spatialMap=SpatialMap.CrashArea;
                spatialDifferential=RefinedAxleDifferential.Mode.LimitedSlip;spatialBreakable=false;ResetPreview();PausePreview();
                Require(track.Scenario==RefinedDrivingTrack.Mode.CrashArea&&DrivingObstacleCount==track.Obstacles.Length&&
                    DrivingObstacleCount==6&&spatialSession.Rig.ObstacleCount==6&&spatialSession.Rig.Breakable&&driftMetrics==null,"Crash area setup");
                float impact=0;int guard=0;Vector3 struck=Vector3.zero;
                while(struck.sqrMagnitude==0&&guard++<1800)
                {
                    impact=DrivingForwardSpeed;Step(gas:impact<8);
                    struck=spatialSession.LastTick.ObstacleBodyImpulse+spatialSession.LastTick.ObstacleHubImpulse;
                }
                Require(struck.z<0&&impact>7,"Crash area wall reached");
                for(int i=0;i<120;i++)Step(brake:i>=60);
                Refresh();CheckVisuals();
                int broken=0;for(int i=0;i<solver.BeamCount;i++)if(solver.IsBroken(i))broken++;
                Require(broken>0,"Crash leaves damage");
                var origin=DrivingCenter;
                for(int i=0;i<480&&(DrivingCenter-origin).magnitude<7;i++)Step(reverse:true);
                for(int i=0;i<120&&Mathf.Abs(DrivingForwardSpeed)>.2f;i++)Step(brake:true);
                Require((DrivingCenter-origin).magnitude>5,"Back away from the wall");
                float distance=0,regained=0;var last=DrivingCenter;
                for(int i=0;i<900&&distance<24;i++)
                {
                    var heading=DrivingHeading;
                    float error=Mathf.Atan2(heading.z,heading.x);
                    Step(gas:true,steer:Mathf.Clamp(2.5f*error,-1,1));
                    regained=Mathf.Max(regained,DrivingForwardSpeed);distance+=(DrivingCenter-last).magnitude;last=DrivingCenter;
                }
                Refresh();CheckVisuals();
                Require(distance>=20&&regained>=5&&SpatialDetachedWheels==0,"Drive on after the crash "+distance+" "+regained);
                Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL CRASH AREA PASS | tires {tires} | impact {impact:F2} m/s | broken beams {broken} | regained {regained:F2} m/s | distance {distance:F1} m"));
            }
            // Runway: past the pad's speed limit and through an origin shift.
            spatialMap=SpatialMap.Runway;spatialTireMode=0;
            ResetFor(RefinedAxleDifferential.Mode.LimitedSlip,abs:true,tcs:true);
            Require(track.Scenario==RefinedDrivingTrack.Mode.Runway&&spatialSession.ObstacleField!=null&&mapMeshes.Count>=Enum.GetValues(typeof(SpatialRunwayScenery.Part)).Length+track.Strips.Length&&spatialSession.RoadHandling&&
                (drivingCamera==null||drivingCamera.farClipPlane==OpenFarClip),"Runway setup");
            for(int i=0;i<2400&&DrivingCenter.z<260;i++)Step(gas:true);
            Refresh();CheckVisuals();
            Require(DrivingForwardSpeed>25&&Mathf.Abs(DrivingCenter.x)<1&&solver.Origin.z>=128&&
                (drawnCenter()-DrivingCenter).magnitude<2,"Runway speed "+DrivingForwardSpeed+" at "+DrivingCenter);
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL RUNWAY PASS | {DrivingForwardSpeed:F1} m/s at {DrivingCenter.z:F0} m | origin {solver.Origin.z:F0} m"));
            // Meadow: along the dirt road into the hills.
            spatialMap=SpatialMap.Meadow;
            ResetFor(RefinedAxleDifferential.Mode.LimitedSlip,abs:true,tcs:true);
            Require(track.Scenario==RefinedDrivingTrack.Mode.Meadow&&spatialSession.Road?.Terrain!=null&&spatialSession.Road.Terrain.Hills&&
                spatialSession.RoadHandling&&mapMeshes.Count>150&&spatialSession.ObstacleField?.Count==SpatialMeadowScenery.Items.Count,"Meadow setup");
            for(int i=0;i<2400&&DrivingCenter.z<160;i++)
            {
                float ahead=(float)SpatialMeadow.RoadX(DrivingCenter.z+8,out _)-DrivingCenter.x;
                float error=Mathf.Atan2(ahead,8)-Mathf.Atan2(DrivingHeading.x,DrivingHeading.z);
                Step(gas:DrivingForwardSpeed<14,steer:Mathf.Clamp(6*error,-1,1));
            }
            Refresh();CheckVisuals();
            float ground=(float)SpatialMeadow.Height(DrivingCenter.x,DrivingCenter.z,out _,out _);
            Require(DrivingCenter.z>=160&&Mathf.Abs(DrivingCenter.y-ground-.35f)<.3f&&(drawnCenter()-DrivingCenter).magnitude<2&&
                SpatialDetachedWheels==0,"Meadow drive "+DrivingCenter+" ground "+ground);
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL MEADOW PASS | {DrivingForwardSpeed:F1} m/s at {DrivingCenter} | ground {ground:F2} m"));
            Require(meadowGrass!=null&&meadowGrass.Follow(DrivingCenter,false)>0&&meadowGrass.Follow(DrivingCenter,true)==0&&
                meadowGrass.Follow(DrivingCenter,false)==0,"Grass around the car");
            Vector3 drawnCenter()
            {
                // Average of the drawn wheels, in the same space as the track.
                Vector3 sum=Vector3.zero;for(int i=0;i<4;i++)sum+=DrivingWheelPosition(i);return sum/4;
            }
            Require(RefinedSpatialDrivingSession.DefaultAxialForceKernel!=null&&solver.AxialForceKernelPasses>0,"Axial force kernel installed");
            Require(RefinedSpatialDrivingSession.DefaultBendForceKernel!=null&&solver.BendForceKernelPasses>0,"Bend force kernel installed");
            AxialForceChecks.Run(RefinedSpatialDrivingSession.DefaultAxialForceKernel,RefinedSpatialDrivingSession.DefaultAxialForceKernel.GetType().Name,RefinedSpatialDrivingSession.DefaultBendForceKernel);
            // Time of day survives a reset and gives the daylight back.
            Require(DaytimeRenderer!=null,"Time of day renderer installed");
            SetTimeOfDay(SpatialDaytime.Time.Night);ResetFor(RefinedAxleDifferential.Mode.Open);PlaceHeadlights(DrivingCenter,DrivingHeading);
            Require(TimeOfDay==SpatialDaytime.Time.Night&&HeadlightsOn&&headlights[0].enabled&&
                headlights[1].transform.localPosition.x-headlights[0].transform.localPosition.x>1&&
                headlights[0].transform.localPosition.z>DrivingCenter.z+2,"Night headlights");
            // Materials have no glow without a graphics device; the render capture checks those.
            UpdateLamps();float tail=TailGlow;lastBrake=1;UpdateLamps();float braking=TailGlow;lastBrake=0;
            Require(tail>0&&braking>tail*2,"Tail and brake lamps");
            SetTimeOfDay(SpatialDaytime.Next(TimeOfDay));Require(TailGlow==0,"Lamps off by day");Require(TimeOfDay==SpatialDaytime.Time.Day&&!headlights[0].enabled,"Back to day");
            SkySmoke();
            spatialMap=SpatialMap.Pad;spatialTireMode=0;ResetFor(RefinedAxleDifferential.Mode.Open);
            Require(spatialSession.RoadHandling&&spatialSession.Powertrain.ForwardSpeedLimit==RunwaySpeedLimit,"Pad without a speed limit");
            Require(DrivingObstacleCount==0&&track.Scenario==RefinedDrivingTrack.Mode.Free,"Crash area off");
            Debug.Log("VECTOR LAB SPATIAL TIRE UI PASS | preset, independent mesh, runtime heat, curb, legacy reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL FULL PASS | launch {launch:F4} m/s | brake {stopped:F4} m/s | reverse | steering | locked axle | detached wheel | reset | residual {maxResidual:F6} Ns"));
        }
        private static readonly Unity.Profiling.ProfilerMarker LoadGroundMark=new Unity.Profiling.ProfilerMarker("VectorLab.Load.Ground");
        private static readonly Unity.Profiling.ProfilerMarker LoadCarMark=new Unity.Profiling.ProfilerMarker("VectorLab.Load.Car");
        private static readonly Unity.Profiling.ProfilerMarker LoadSceneryMark=new Unity.Profiling.ProfilerMarker("VectorLab.Load.Scenery");
        private static readonly Unity.Profiling.ProfilerMarker LoadLifeMark=new Unity.Profiling.ProfilerMarker("VectorLab.Load.Life");
        private static readonly Unity.Profiling.ProfilerMarker LoadFinishMark=new Unity.Profiling.ProfilerMarker("VectorLab.Load.Finish");
        private void Initialize(){var steps=Build(false);while(steps.MoveNext()){}}
        // The same work in pieces. Staged, what needs no Unity is done beside the game.
        private System.Collections.Generic.IEnumerator<Loading> Build(bool staged)
        {
            Release();
            yield return new Loading("Ground",0);
            if(float.IsNaN(speed)||float.IsInfinity(speed)||speed<2.5f||speed>3.5f)
                throw new InvalidOperationException("Preview speed outside research range");
            if((int)impact<0||(int)impact>3)throw new InvalidOperationException("Unknown impact");
            bool roof=!drivingMode&&impact==Impact.Roof;
            if(drivingMode)
            {
                if(spatialDrivingMode)
                {
                    var swGround=System.Diagnostics.Stopwatch.StartNew();
                    var targetTown=spatialMap==SpatialMap.Seoul?SpatialCity.Plan.Seoul:SpatialCity.Plan.Town;
                    if(CityActive)PrepareTownCleanup(targetTown);
                    double chooseTownMs=swGround.Elapsed.TotalMilliseconds;swGround.Restart();
                    drivingScenario=CrashAreaActive?RefinedDrivingTrack.Mode.CrashArea:
                        RunwayActive?RefinedDrivingTrack.Mode.Runway:MeadowActive?RefinedDrivingTrack.Mode.Meadow:CityActive?RefinedDrivingTrack.Mode.City:CircuitActive?RefinedDrivingTrack.Mode.Circuit:RefinedDrivingTrack.Mode.Free;
                    bool advancedTires=spatialTireMode!=0;
                    var assists=new SpatialAssistSettings(advancedTires,spatialAbs,spatialAssistOptions);
                    bool driftReady=(!OpenMapActive||FromProving)&&spatialDriftLab&&advancedTires&&spatialDifferential==RefinedAxleDifferential.Mode.LimitedSlip&&
                        spatialTcs&&assists.Has(SpatialAssistOptions.Esc);
                    int townBodies=TownBodies;
                    if(CityActive)StreetThings.Preload();
                    var rawCarBytes=staged?CarView.ReadRawBytes(carName):null;
                    double preloadThingsMs=swGround.Elapsed.TotalMilliseconds;
                    double useTownMs=0,fieldMs=0,sessionMs=0,cityLifeMs=0;
                    var making=Beside(staged,()=>
                    {
                    var swBg=System.Diagnostics.Stopwatch.StartNew();
                    if(CityActive)SpatialCity.Use(targetTown);
                    if(rawCarBytes!=null)CarView.ParseRawBytes(carName,rawCarBytes);
                    useTownMs=swBg.Elapsed.TotalMilliseconds;swBg.Restart();
                    if(CityActive)
                    {
                        SpatialCityScenery.EnsureLaid();
                        if(townPieces==null||townPlan!=SpatialCity.Current)
                            townPreload=System.Threading.Tasks.Task.Run(()=>SpatialCityScenery.CreateMeshes());
                    }
                    SpatialObstacleField cityField=CityActive?SpatialCityScenery.CreateField():null;
                    fieldMs=swBg.Elapsed.TotalMilliseconds;swBg.Restart();
                    var tireRoad=SpatialDrivingRoadPreset.Create(SelectedRoad);
                    spatialSession=new RefinedSpatialDrivingSession(spatialDifferential,car:CarSpec.For(carName),road:tireRoad??(MapActive?new RefinedDrivingTrack(drivingScenario).CreateRoad():null),breakable:spatialBreakable||CrashAreaActive,
                        obstacles:CrashAreaActive?new RefinedDrivingTrack(drivingScenario).Obstacles:null,
                        obstacleField:MeadowActive?SpatialMeadowScenery.CreateField():RunwayActive?SpatialRunwayScenery.CreateField():CityActive?cityField:CircuitActive?CircuitScenery.CreateField():null,movingSlots:CityActive?6:0,
                        experimentalHillHold:advancedTires,
                        alignInitialRoad:tireRoad!=null&&tireRoad.Shape!=RefinedSpatialRoad.Profile.Flat&&tireRoad.Shape!=RefinedSpatialRoad.Profile.Curb,
                        settleInitialRoad:tireRoad!=null&&tireRoad.Shape!=RefinedSpatialRoad.Profile.Flat&&tireRoad.Shape!=RefinedSpatialRoad.Profile.Curb,
                        experimentalCamberTraction:advancedTires,experimentalLoadSensitivity:advancedTires,
                        experimentalTireRelaxation:advancedTires,experimentalTireCondition:advancedTires,experimentalLowSpeedTraction:advancedTires,experimentalLowSpeedBrakeCoupling:advancedTires,experimentalMechanicalParking:advancedTires,
                        experimentalTirePressure:advancedTires,experimentalPressureMechanics:advancedTires,
                        experimentalBrakeThermal:advancedTires,experimentalBrakeWear:advancedTires,
                        experimentalBrakeHydraulics:advancedTires,experimentalBrakeFluid:advancedTires,
                        experimentalBrakePressure:advancedTires,experimentalAbsValve:advancedTires&&spatialAbs,
                        experimentalEbd:assists.Has(SpatialAssistOptions.Ebd),experimentalEsc:assists.Has(SpatialAssistOptions.Esc),experimentalRsc:assists.Has(SpatialAssistOptions.Rsc),experimentalRscBrake:assists.Has(SpatialAssistOptions.RscBrake),experimentalAssistStabilization:assists.Has(SpatialAssistOptions.Esc),experimentalAssistFailsafe:assists.Has(SpatialAssistOptions.Esc),experimentalRscRoadFrame:assists.Has(SpatialAssistOptions.Rsc),experimentalEscRoadFrame:assists.Has(SpatialAssistOptions.Esc),
                        manualTransmission:spatialManualTransmission,experimentalAbs:spatialAbs,experimentalTcs:spatialTcs,
                        experimentalPhysicalPowertrain:spatialPhysicalPowertrain,experimentalIgnition:spatialPhysicalPowertrain&&spatialIgnition,
                        experimentalDrivetrainLosses:spatialPhysicalPowertrain&&spatialAdvancedPowertrain,
                        experimentalThermal:spatialPhysicalPowertrain&&spatialAdvancedPowertrain,
                        experimentalThermalProtection:spatialPhysicalPowertrain&&spatialAdvancedPowertrain,
                        experimentalCoolingCircuit:spatialPhysicalPowertrain&&spatialAdvancedPowertrain,
                        experimentalCoolingDamage:spatialPhysicalPowertrain&&spatialAdvancedPowertrain,
                        experimentalPowertrainWear:spatialPhysicalPowertrain&&spatialAdvancedPowertrain,
                        experimentalStructuralPowertrain:spatialPhysicalPowertrain&&spatialAdvancedPowertrain,
                        experimentalSlidingGrip:driftReady,experimentalSlidingGripAssist:driftReady,
                        experimentalTorqueSensitiveLsd:driftReady,experimentalAsymmetricLsd:driftReady,experimentalLsdCondition:driftReady,
                        experimentalDriftMode:driftReady,startInDriftMode:false);
                    spatialSession.Rig.Solver.TrackProjectionEnergy=false;
                    sessionMs=swBg.Elapsed.TotalMilliseconds;swBg.Restart();
                    if(CityActive)
                    {
                        cityLife=new CityLife();cityLife.PlayerDrives(CarCatalog.Index(carName));cityLife.GiveBodies(spatialSession.Road,spatialSession.ObstacleField,townBodies);
                        cityLifeMs=swBg.Elapsed.TotalMilliseconds;
                    }
                    });
                    while(!making.IsCompleted)yield return new Loading("Ground",.04f,true);
                    making.GetAwaiter().GetResult();
                    if(CityActive)Debug.Log(FormattableString.Invariant($"VECTOR LAB GROUND PROFILE | chooseTown={chooseTownMs:F0}ms preloadThings={preloadThingsMs:F0}ms useTown={useTownMs:F0}ms field={fieldMs:F0}ms session={sessionMs:F0}ms cityLife={cityLifeMs:F0}ms"));
                    spatialSession.Rig.SteadyBody=spatialSession.Rig.HubsBend=true;spatialSession.Harm=new EngineHarm();spatialSession.CrashStop=new SpatialCrashStop();
                    spatialSession.Powertrain.RoadManners=true;spatialSession.Powertrain.PedalLever=gameSettings==null||gameSettings.Gears==GearMode.Automatic;
                    if(FreeSpeed(driftReady)){spatialSession.Powertrain.ReverseLimit=8;spatialSession.RoadHandling=true;spatialSession.Powertrain.ForwardSpeedLimit=RunwaySpeedLimit;}
                    // As the player left it: a new car after a spin still slides.
                    if(driftKept&&!spatialSession.Rig.ExperimentalDriftMode)spatialSession.SetDriftMode(true);
                    StandAtStart();
                    model=spatialSession.Rig.Model;solver=spatialSession.Rig.Solver;
                    spatialSnapshots=new SpatialRenderSnapshots(solver.NodeCount);
                    drivingSubsteps=spatialSession.Substeps;
                }
                else
                {
                    model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale);
                    drivingRig=new RefinedUnsprungSuspension(model,new RefinedDrivingTrack(drivingScenario).Obstacles,drivingGround:true);
                    solver=drivingRig.Solver;
                    int minimum=drivingRig.MinimumSubsteps(Dt);
                    if(minimum==0)throw new InvalidOperationException("Driving material step guard");
                    drivingSubsteps=Math.Max(112,minimum);
                }
                drivingLayout=new RefinedSuspensionSupport(model);
                // The legacy and advanced flat presets have no road object.
                var course=spatialSession!=null&&spatialSession.Rig.ExperimentalDriftMode&&!MapActive&&
                    (spatialSession.Road==null||spatialSession.Road.Shape==RefinedSpatialRoad.Profile.Flat)?spatialDriftCourse:RefinedDrivingTrack.DriftCourse.None;
                // Test roads with a shape of their own end with their small pad.
                track=new RefinedDrivingTrack(drivingScenario,course,spatialSession!=null&&!OpenMapActive&&(spatialSession.Road==null||spatialSession.Road.Terrain!=null));
                driftMetrics=course!=RefinedDrivingTrack.DriftCourse.None?new SpatialDriftMetrics():null;
                if(worldCourse!=null)driftMetrics=new SpatialDriftMetrics();
                RestartLap();driftPractice.Restart();drivingAlerts.Clear();cameraLead.Reset();cameraSwing.Reset();departed=false;
                outsideTrack=false;
                powertrain.Reset();steering=0;driveHeading=InWorld?spatialSession.Heading:Vector3.forward;cameraSnap=true;Array.Clear(wheelAngles,0,4);
            }
            else
            {
                model=new RefinedFrontChassis(refineCabinSkin:true);
                solver=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,
                    frontalWall:impact==Impact.Front,sideObstacle:impact==Impact.Left?-1:impact==Impact.Right?1:0,roofStriker:roof);
                if(solver.MinimumMaterialSubsteps(Dt)>Substeps||solver.MinimumMaterialSubsteps(Dt)==0)
                    throw new InvalidOperationException("Preview material step guard");
            }
            binding=new RefinedSkinBinding(model,solver);
            components=new RefinedComponentGraph(model,solver);commandedCuts=0;
            Material material=skinMaterial;
            if(material==null)
            {
                var shader=drivingMode&&drivingSurfaceShader!=null?drivingSurfaceShader:RenderMaterials.Surface();
                if(shader==null)shader=RenderMaterials.Unlit();
                if(shader==null)throw new InvalidOperationException("Assign a preview material");
                ownedMaterial=new Material(shader){name="Research skin (runtime)"};
                material=ownedMaterial;
            }
            for(int p=0;p<5;p++)
            {
                var child=new GameObject(((RefinedSkinBinding.Panel)p).ToString());
                panels[p]=child;child.transform.SetParent(transform,false);
                var mesh=new Mesh{name="Research "+child.name};
                meshes[p]=mesh;mesh.MarkDynamic();
                child.AddComponent<MeshFilter>().sharedMesh=mesh;
                child.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            CreateResearchVisuals();
            yield return new Loading("Car",.25f);
            var car=spatialSession!=null?CarView.Load(carName):null;
            if(car!=null)
            {
                if(staged)
                {
                    var carSteps=CarView.CreateStaged(car,model,transform,(name,color)=>MakeMaterial(name,color),v=>carView=v);
                    while(carSteps.MoveNext())yield return new Loading("Car",.25f+.09f*carSteps.Current,true);
                }
                else carView=new CarView(car,model,transform,(name,color)=>MakeMaterial(name,color));
                if(drivingMode){carView.Panels=carPanels=new CarPanels(car,spatialSession);carView.Scrapes=carScrapes=new CarScrapes(spatialSession);}
                foreach(var panel in panels)panel.SetActive(false);
            }
            else if(sedanSource!=null)CreateSedan();
            if(drivingMode)
            {
                yield return new Loading("Scenery",.35f);
                var visuals=DrivingVisuals(staged);while(visuals.MoveNext())yield return visuals.Current;
                yield return new Loading("Finish",.95f);
                CreateDrivingAudio();
            }
            // A real automatic waits in P.
            if(menu!=null&&spatialSession!=null&&gameSettings.Gears==GearMode.Lever)powertrain.Select(RefinedDrivingPowertrain.GearLever.Park,0);
            DaytimeRenderer?.Streets(drivingMode&&CityActive);
            yield return new Loading("Finish",.97f);
            DrivingEffectsSlot.Current?.Begin(spatialSession,sedanAsset,carView?.Model,transform);
            SoakAnew();
            limit=drivingMode?int.MaxValue:roof?30:24;completed=0;tickClock.Reset();spatialRenderDirty=false;DroppedWallSeconds=0;failed=false;lastStepMs=lastRefreshMs=0;
            if(drivingMode)running=true;
            else if(roof)solver.ApplyImpulse(model.NodeCount,Vector3.down*(speed*PanelCoupon.StrikerMass));
            else
            {
                var direction=impact==Impact.Left?Vector3.left:impact==Impact.Right?Vector3.right:Vector3.forward;
                for(int i=0;i<model.NodeCount;i++)solver.ApplyImpulse(i,direction*(speed*model.Node(i).Mass));
            }
            Refresh();
        }
        [ContextMenu("Research/Reset (Play Mode)")]
        public void ResetPreview()
        {
            if(!Application.isPlaying||!isActiveAndEnabled)return;
            running=false;
            try{Initialize();}
            catch(Exception e){failed=true;Debug.LogException(e,this);if(drivingMode)SaveDrivingDiagnostic("reset-failure",e);Release();}
        }
        [ContextMenu("Research/Run")]
        public void RunPreview(){if(padDraft==null&&solver!=null&&!failed&&!outsideTrack&&completed<limit)running=true;}
        [ContextMenu("Research/Pause")]
        public void PausePreview()
        {
            running=false;SettleAhead();gearRequest.Clear();ClearGamepad();tickClock.Reset();spatialSnapshots?.Invalidate();
            spatialRenderDirty=spatialSession!=null&&!failed;spatialPoseInterpolated=false;
            drivingAudio?.Stop();ResetSounds();
        }
        [ContextMenu("Research/Step One Tick")]
        public void StepPreview()
        {
            PausePreview();
            if(solver==null||failed||outsideTrack||completed>=limit)return;
            try{Tick();Refresh();CheckDrivingBoundary();}
            catch(Exception e){StopOnError(e);}
        }
        private void Update()
        {
            JoinAhead();frameFrom=System.Diagnostics.Stopwatch.GetTimestamp();
            StepCitizenDebugInput();
            if(drivingMode)
            {
                PollPads();FrameMarkers.Took("pads");
                if(WorkScenes())return;FrameMarkers.Took("scenes");
                // Over the large map everything goes on, only without hands.
                bool overMap=UpdateMenu();FrameMarkers.Took("menu");if(overMap){if(!MapRuns)return;RestHands();goto drive;}
                if(padDraft!=null)
                {
                    if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.F1))
                    {
                        if(padCalibrationPage||padShifterPage||padDiscoveryPage){padCalibrationPage=false;padShifterPage=false;padDiscoveryPage=false;padCaptureChannel=-1;}
                        else ClosePadSettings(false);
                    }
                    return;
                }
                if(Input.GetKeyDown(KeyCode.F1)){OpenPadSettings();return;}
                for(int i=0;!spatialDrivingMode&&i<5;i++)
                {
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))||Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1+i)))
                    {SelectTrack((RefinedDrivingTrack.Mode)i);return;}
                }
                if(DevelopmentKeys&&Input.GetKeyDown(KeyCode.F2)){gamepadEnabled=!gamepadEnabled;gearRequest.Clear();ClearGamepad();}
                // V toggles the virtual sink only; never opens a physical device.
                if(DevelopmentKeys&&Input.GetKeyDown(KeyCode.N))
                {
                    if(nativeVirtualRequested)StopVirtualFeedback("User stop");
                    else if(FeedbackPermitted&&virtualProfile.Valid)
                    {
                        StopVirtualFeedback("Switch virtual backend");
                        nativeArmTick=(ulong)spatialSession.Ticks;
                        nativeVirtualRequested=nativeVirtual.Open(WindowsFfbPlatform);
                    }
                }
                if(DevelopmentKeys&&Input.GetKeyDown(KeyCode.V))
                {
                    if(feedbackOutput.Status==SpatialFeedbackOutput.State.Fault)feedbackOutput.AcknowledgeFault();
                    else if(virtualFeedbackRequested)StopVirtualFeedback("User stop");
                    else if(FeedbackPermitted){StopVirtualFeedback("Switch virtual backend");virtualFeedbackRequested=true;}
                }
                SampleGamepad();
                if(!ShopUiOpen&&KeyPressed(DriveKey.Reset)){AskReset();return;}
                if(spatialDrivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.F5)){spatialDifferential=(RefinedAxleDifferential.Mode)(((int)spatialDifferential+1)%3);ResetPreview();return;}
                if(spatialDrivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.F6)){spatialBreakable=!spatialBreakable;ResetPreview();return;}
                if(spatialDrivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.F12)&&spatialPhysicalPowertrain){ToggleSpatialOption(5);return;}
                if(spatialDrivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.F11)&&spatialPhysicalPowertrain){ToggleSpatialOption(4);return;}
                if(spatialDrivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.F4)){ToggleSpatialOption(3);return;}
                if(spatialDrivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.F7)){ToggleSpatialOption(0);return;}
                if(spatialDrivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.F8)){ToggleSpatialOption(1);return;}
                if(spatialDrivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.F10)){ToggleSpatialOption(2);return;}
                if(running&&!OnFoot&&spatialSession!=null&&powertrain.ManualTransmission&&!HPatternActive)
                {
                    if(Input.GetKeyDown(KeyCode.Minus)||Input.GetKeyDown(KeyCode.KeypadMinus))gearRequest.Request(-1);
                    for(int i=0;i<=6;i++)
                        if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i))||Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0+i)))
                            gearRequest.Request(i);
                }
                if(spatialSession!=null&&!OnFoot&&KeyPressed(DriveKey.ParkingBrake)){spatialParkingBrake=!spatialParkingBrake;handBrake.Reset();}
                FrameMarkers.Took("keys");ReadControls();FrameMarkers.Took("controls");bool counter=ShopUiOpen;UpdateFoot();StepAutopilot();FrameMarkers.Took("foot");
                // At a till the keys belong to it: T chooses to take the food away there, and is not the way to the next map.
                if(counter||ShopUiOpen)goto drive;
                if(!OnFoot&&KeyPressed(DriveKey.Drift))ToggleDriftMode();
                if(spatialDrivingMode&&KeyPressed(DriveKey.Map)){AskNextMap();return;}
                if(spatialDrivingMode&&KeyPressed(DriveKey.TimeOfDay))SetTimeOfDay(SpatialDaytime.Next(TimeOfDay));
                if(KeyPressed(DriveKey.Hud))showDrivingHud=!showDrivingHud;
                if(KeyPressed(DriveKey.Camera))CycleDrivingCamera();
                if(menu==null&&!Application.isEditor&&Input.GetKeyDown(KeyCode.Escape)){StopVirtualFeedback("Quit");Application.Quit();return;}
                if(KeyPressed(DriveKey.Mute)){soundMuted=!soundMuted;if(soundMuted)drivingAudio?.Stop();}
                if((menu==null||!spatialDrivingMode)&&Input.GetKeyDown(KeyCode.F3))CycleDevelopmentHud();
                if(Input.GetKeyDown(KeyCode.F9))SaveDrivingDiagnostic("manual",null);
                if(KeyPressed(DriveKey.Pause))ToggleDrivingPause();
            }
            if(drivingMode&&DevelopmentKeys&&Input.GetKeyDown(KeyCode.B)){showBeams=!showBeams;if(beamObject!=null){beamGeometryDirty=true;beamObject.SetActive(false);}if(!running&&solver!=null&&!failed){try{Refresh();}catch(Exception e){StopOnError(e);}}}
            drive:
            if(!running||solver==null||failed)return;
            try
            {
                float rate=drivingMode?1f:Mathf.Clamp(playbackRate,.1f,1f);
                int maxTicks=drivingMode?MaxDrivingTicksPerUpdate:MaxTicksPerUpdate;
                DroppedWallSeconds+=tickClock.Advance(Time.unscaledDeltaTime,rate,maxTicks);
                int ticks=0;
                long frameStart=System.Diagnostics.Stopwatch.GetTimestamp();
                while(tickClock.HasTick&&ticks<maxTicks&&completed<limit)
                {
                    // The 40 Hz city step is the expensive third 120 Hz tick.
                    // When it is the last due tick, give it to the existing LateUpdate
                    // worker alongside rendering. Keep the debt until NextTick joins
                    // it. Always make progress and drain larger backlogs normally.
                    if(ticks>0 && !ahead && aheadOn && !aheadInline && drivingMode &&
                        spatialSession!=null && cityLife!=null &&
                        cityLife.Tick==CityLife.TicksPerStep-1 &&
                        tickClock.PendingSeconds<2*tickClock.TickSeconds && !BuildingScene &&
                        padDraft==null && (menu==null||!menu.Open) && Time.timeScale>0)break;
                    NextTick();tickClock.ConsumeTick();ticks++;
                    if(spatialSession!=null)spatialRenderDirty=true;
                    if(drivingMode&&(System.Diagnostics.Stopwatch.GetTimestamp()-frameStart)*1000.0/System.Diagnostics.Stopwatch.Frequency>=DrivingPhysicsBudgetMs)break;
                }
                framePhysicsMs=(System.Diagnostics.Stopwatch.GetTimestamp()-frameStart)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                if(drivingMode&&Time.unscaledDeltaTime>0)
                    simulationRate=Mathf.Lerp(simulationRate,ticks*Dt/Time.unscaledDeltaTime,1-Mathf.Exp(-3*Time.unscaledDeltaTime));
                if(ticks>0||(drivingMode&&beamGeometryDirty&&showBeams))
                {
                    if(spatialSession!=null)spatialRenderDirty=true;
                    else Refresh();
                }
                CheckDrivingBoundary();
                if(completed>=limit)PausePreview();
                UpdateVirtualFeedback();UpdateNativeVirtualFeedback();UpdateRumble();
            }
            catch(Exception e){StopOnError(e);}
        }
        private void CheckDrivingBoundary()
        {
            if(drivingMode&&!OnFoot&&track!=null&&!track.Contains(DrivingCenter))
            {outsideTrack=true;PausePreview();}
        }
        // For -vector-markers and the profiler: the player's own car, the town around it, and what else a tick does.
        private static readonly Unity.Profiling.ProfilerMarker TickMark=new Unity.Profiling.ProfilerMarker("VectorLab.Tick"),CarMark=new Unity.Profiling.ProfilerMarker("VectorLab.Tick.Car"),TownMark=new Unity.Profiling.ProfilerMarker("VectorLab.Tick.Town"),TownDrawMark=new Unity.Profiling.ProfilerMarker("VectorLab.Draw.Town");
        private void Tick(){using var marked=TickMark.Auto();TickFirst();TickCar();FrameMarkers.Took("car");TickTown();FrameMarkers.Took("town");TickRest();}
        // Work alone, without the time a tick waits between its parts.
        private double tickMs,carTicksMs;
        private double SinceTick=>(System.Diagnostics.Stopwatch.GetTimestamp()-tickStart)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        // Kept from the first part of a tick to the last; see LookAhead.
        private long tickStart,tickHits;
        private float tickSigned,tickDesired,tickReverse,tickBrake;
        private int tickGearBefore;
        private Vector3 tickImpulse,tickGround;
        private int? tickGear;
        private RefinedSpatialDrivingSession.Input tickInput;
        private RefinedSpatialSuspension.Tick tickResult;
        private void TickFirst()
        {
            tickAsked=frameFrom;
            tickStart=System.Diagnostics.Stopwatch.GetTimestamp();
            if(drivingMode)
            {
                if(aheadCheck)AheadScript();
                bool forwardKey=KeyHeld(DriveKey.Forward);
                bool reverseKey=KeyHeld(DriveKey.Reverse);
                bool rightKey=KeyHeld(DriveKey.Right),leftKey=KeyHeld(DriveKey.Left);
                float gas=scriptedDrive?scriptedThrottle:Mathf.Max(forwardKey?1:0,padReverse?0:PadGas);
                float reverse=scriptedDrive?scriptedReverse:Mathf.Max(reverseKey?1:0,padReverse?PadGas:0);
                float desired=scriptedDrive?scriptedSteer:(rightKey||leftKey?(rightKey?1:0)-(leftKey?1:0):PadSteer);
                if(scriptedDrive&&scriptedRoad&&MeadowActive)
                {
                    float aside=(float)SpatialMeadow.RoadX(DrivingCenter.z+8,out _)-DrivingCenter.x;desired=Mathf.Clamp(6*(Mathf.Atan2(aside,8)-Mathf.Atan2(DrivingHeading.x,DrivingHeading.z)),-1,1);
                    if(DrivingForwardSpeed>14)gas=0;
                }
                bool steers=rightKey||leftKey||Mathf.Abs(desired)>.22f;if(!scriptedDrive)desired=MenuSteering(desired,rightKey||leftKey);
                float signed=DrivingForwardSpeed;
                float brake=scriptedDrive?scriptedBrake:Mathf.Max(KeyHeld(DriveKey.Brake)?1:0,PadStop);
                if(!scriptedDrive&&PadBacks(gas,signed)){reverse=Mathf.Max(reverse,PadStop);brake=KeyHeld(DriveKey.Brake)?1:0;}
                if(OnFoot)gas=reverse=brake=desired=0;
                // Whoever orders from the car stands still.
                else if(InShop){gas=reverse=desired=0;brake=1;}
                PilotDrives(ref gas,ref reverse,ref brake,ref desired,steers);
                if(!scriptedDrive||scriptedHelps)DriveAway(Mathf.Max(gas,reverse),signed);
                lastThrottle=gas;lastReverse=reverse;lastBrake=brake;
                if(powertrain.PedalsOnly){lastBrake=Mathf.Max(brake,reverse);lastReverse=0;}
                if(EngineDead&&controls.EngineOn)controls.SwitchOff();
                powertrain.EngineOn=controls.EngineOn;powertrain.Cranking=controls.Cranking;
                tickSigned=signed;tickDesired=desired;tickReverse=reverse;tickBrake=brake;
                tickGearBefore=powertrain.Gear;
                tickHits=solver.BoxContactImpulseCount;
                tickImpulse=solver.BoxContactImpulse;
                tickGround=solver.PlaneContactImpulse;
                if(spatialSession!=null)
                {
                    if(!spatialSnapshots.HasCurrent)spatialSnapshots.Capture(spatialSession,wheelAngles);
                    int? gear=scriptedDrive?scriptedGear:HPatternActive?
                        (gamepadArmed?hPattern.Take(powertrain.Gear,powertrain.Shifting):null):gearRequest.Consume();
                    if(Piloted&&powertrain.ManualTransmission)gear=gearRequest.Consume();if(!scriptedDrive&&HPatternActive)gearRequest.Clear();
                    float? pedal=scriptedDrive?scriptedClutchPedal:null;
                    if(!scriptedDrive&&!OnFoot&&spatialSession.ExperimentalPhysicalPowertrain&&powertrain.ManualTransmission)
                    {
                        // Keyboard clutch takes precedence only by greater pressure.
                        pedal=Mathf.Max(padClutch,Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)?1f:
                            Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)?.5f:0f);
                    }
                    FrameMarkers.Took("tick");TownMark.Begin();cityLife?.Before(spatialSession);TownMark.End();FrameMarkers.Took("town");
                    tickGear=gear;tickInput=new RefinedSpatialDrivingSession.Input(gas,reverse,brake,desired,gear,pedal,
                        spatialSession.ExperimentalIgnition&&!OnFoot&&(scriptedDrive?scriptedStarter:KeyHeld(DriveKey.Starter)||padStarter),!scriptedDrive&&spatialParkingBrake);
                }
            }
            tickMs=SinceTick;
        }
        // On another thread while the picture is drawn: the session alone, nothing of the engine.
        private CarWorker peopleWorker;
        private bool preparedPeople;
        private Action preparePeople;
        private void TickCar()
        {
            if(!drivingMode||spatialSession==null)return;
            preparedPeople=aheadOn&&!aheadInline&&cityLife!=null&&cityLife.Threads&&
                cityLife.Tick==CityLife.TicksPerStep-1&&cityLife.People.Count>=1024;
            if(preparedPeople)
            {
                peopleWorker??=new CarWorker("Citizen snapshots");
                peopleWorker.Begin(preparePeople??=()=>cityLife.PreparePeople());
            }
            tickStart=System.Diagnostics.Stopwatch.GetTimestamp();
            CarMark.Begin();
            try{tickResult=spatialSession.Step(tickInput);}
            finally
            {
                CarMark.End();tickMs+=SinceTick;carTicksMs+=SinceTick;
                if(preparedPeople)peopleWorker.Finish();
            }
        }
        // What the town makes of that tick; on the same thread as the car and right after it. Nothing of the engine either.
        private void TickTown()
        {
            if(!drivingMode||spatialSession==null||cityLife==null)return;
            tickStart=System.Diagnostics.Stopwatch.GetTimestamp();TownMark.Begin();try{cityLife.After(spatialSession,preparedPeople);}finally{TownMark.End();tickMs+=SinceTick;}
        }
        private void TickRest()
        {
            tickStart=System.Diagnostics.Stopwatch.GetTimestamp();
            if(drivingMode)
            {
                float gas=lastThrottle,reverse=tickReverse,brake=tickBrake,desired=tickDesired,signed=tickSigned;int previousGear=tickGearBefore;long previousHits=tickHits;
                Vector3 previousImpulse=tickImpulse,previousGroundImpulse=tickGround;
                float wheelHit=0;var hubHit=Vector3.zero;
                double tireLoss,frontLoad=0,rearLoad=0,curbImpulse=0;bool absActive=false;
                if(spatialSession!=null)
                {
                    var tick=tickResult;StepWorld();StepLap();StepFoot();StepFuel();soundEvents.Step(spatialSession);
                    if(tickGear.HasValue)NoteShift();
                    steering=spatialSession.Steering;tireLoss=tick.TireLoss;
                    hubHit=tick.ObstacleHubImpulse;wheelHit=hubHit.magnitude;frontLoad=tick.MeanLoads.Front;rearLoad=tick.MeanLoads.Rear;
                    curbImpulse=tick.FrontLeftCurbImpulse+tick.FrontRightCurbImpulse;absActive=tick.AbsWheelMask!=0;
                    if(driftMetrics!=null)
                    {
                        var rig=spatialSession.Rig;var heading=spatialSession.Heading;
                        var v=rig.Solver.Momentum()/rig.SprungMass;
                        driftMetrics.Sample(Dt,spatialSession.DriftModeActive,Vector3.Dot(v,heading),
                            Vector3.Dot(v,Vector3.Cross(Vector3.up,heading)),worldCourse!=null?worldCourse.CourseDistance(spatialSession.Center-worldCourseAt):track.CourseDistance(spatialSession.Center),
                            rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(spatialSession.Center));
                        driftPractice.Sample(Dt,(worldCourse??track).Course,spatialSession.DriftModeActive,driftMetrics.LastQualified);
                    }
                }
                else
                {
                    steering=RefinedDrivingHandling.SteeringStep(steering,desired,signed,Dt);
                    powertrain.Step(Dt,signed,
                        drivingRig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearLeft),
                        drivingRig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearRight),
                        gas,reverse,brake,steering,drivingCommands);
                    tireLoss=drivingRig.StepDriven(Dt,drivingSubsteps,drivingRoad,drivingCommands).TireLoss;
                }
                tireSoundGain=RefinedDrivingSound.TireGain(tireLoss,Dt,signed);
                if(RumblePermitted)
                {
                    double boxHit=(solver.BoxContactImpulse-previousImpulse).magnitude,groundHit=(solver.PlaneContactImpulse-previousGroundImpulse).magnitude;
                    // Same resting-support threshold as the impact sound.
                    rumble.Step(Dt,new SpatialGamepadRumble.Input(signed,tireSoundGain,Math.Max(boxHit+wheelHit,groundHit>180?groundHit:0),
                        frontLoad,rearLoad,curbImpulse,absActive,spatialSession!=null?TickBlow:0));
                }
                HearTick(previousGear,previousHits,previousImpulse,previousGroundImpulse,hubHit);
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    double angular=spatialSession!=null?spatialSession.Rig.AngularSpeed(c):drivingRig.Drive.AngularSpeed(c);
                    wheelAngles[i]=(wheelAngles[i]+(float)(angular*Dt*Mathf.Rad2Deg))%360f;
                }
                if(spatialSession!=null){spatialSnapshots.Capture(spatialSession,wheelAngles);var going=(solver.Velocity(14)+solver.Velocity(15))*.5f;var ahead=DriveForward();cameraShake.Step(going,ahead,Dt);
                    cameraLead.Step(Vector3.Dot(going,ahead),Vector3.Dot(going,Vector3.Cross(Vector3.up,ahead)),Dt);cameraSwing.Step(ahead.x,ahead.z,Dt);}
                DrivingEffectsSlot.Current?.Step();
                carScrapes?.Step();
                if(carPanels!=null){carPanels.Step(components);if(carPanels.Knock>0)pendingImpact=Mathf.Max(pendingImpact,carPanels.Knock*.6f);}
            }
            else solver.Step(Dt,Substeps,Vector3.zero);
            completed++;if(aheadCheck)AheadSum();
            lastStepMs=tickMs+SinceTick;if(aheadCompare)NoteAge();
        }
        private int runtimeRecoveries;
        private void StopOnError(Exception e)
        {
            Debug.LogException(e,this);
            if(drivingMode&&!Application.isBatchMode)SaveDrivingDiagnostic("runtime-failure",e);
            // In live interactive play, attempt bounded safe recovery instead of permanently bricking the session.
            if(drivingMode&&!menuCheck&&!Application.isBatchMode&&!scriptedDrive&&spatialSession!=null&&runtimeRecoveries<3)
            {
                runtimeRecoveries++;
                DropAhead();
                try
                {
                    ResetCar();
                    Toast(UiIcon.Warning,PlayerKorean?"극한 충돌로 차량을 안전 복구했습니다":"Vehicle safely recovered after extreme impact");
                    return;
                }
                catch(Exception){}
            }
            failed=true;PausePreview();
        }
        private void SaveDrivingDiagnostic(string reason,Exception error)
        {
            if(!drivingMode||Application.isBatchMode)return;
            try
            {
                var lines=new System.Collections.Generic.List<string>();
                lines.Add("VECTOR LAB / DRIVING ALPHA DIAGNOSTIC");
                lines.Add("utc="+DateTime.UtcNow.ToString("O"));
                lines.Add("reason="+reason);
                lines.Add("version="+Application.version+" | unity="+Application.unityVersion);
                lines.Add("scenario="+drivingScenario+" | camera="+cameraMode);
                lines.Add("initialized="+Initialized+" | running="+running+" | failed="+failed+" | outside="+outsideTrack);
                lines.Add("ticks="+completed+" | substeps="+drivingSubsteps);
                lines.Add("spatial="+spatialDrivingMode+" | differential="+spatialDifferential+" | breakable="+spatialBreakable+" | broken_guides="+SpatialBrokenGuides+" | detached_wheels="+SpatialDetachedWheels);
                if(spatialSession!=null)
                {
                    var t=spatialSession.LastTick;
                    var feedback=spatialSession.LastForceFeedback;
                    lines.Add(FormattableString.Invariant($"ffb_model_only=true | front_aligning_impulse_nms={t.FrontAligningImpulse:R} | ffb_aligning_nm={feedback.Aligning:R} | ffb_damping_nm={feedback.Damping:R} | ffb_road_nm={feedback.Road:R} | ffb_filtered_nm={feedback.Filtered:R} | ffb_preview_nm={FeedbackPreview:R}"));
                    lines.Add(FormattableString.Invariant($"ffb_transport=virtual_only | ffb_output_state={feedbackOutput.Status} | ffb_output_reason={feedbackOutput.Reason} | ffb_virtual_normalized={(virtualFeedback?.Current??0):R}"));
                    lines.Add(FormattableString.Invariant($"ffb_native_virtual={nativeVirtual.Active} | state={nativeVirtual.Last.State} | reason={nativeVirtual.Message} | last_tick={nativeVirtual.Last.LastWritten} | normalized={(nativeVirtual.Active?nativeVirtual.Last.Normalized:0):R}"));
                    lines.Add("manual="+powertrain.ManualTransmission+" | abs="+spatialSession.Rig.ExperimentalAbs+
                        " | tcs="+spatialSession.Rig.ExperimentalTcs+" | physical_engine="+spatialSession.ExperimentalPhysicalPowertrain+
                        " | pedal="+(spatialSession.LastClutchPedal?.ToString("R",System.Globalization.CultureInfo.InvariantCulture)??"auto")+
                        " | clutch_command="+spatialSession.ClutchEngagementCommand.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+
                        " | shift="+displayedShiftDecision+
                        " | abs_mask="+t.AbsWheelMask+" | tcs_mask="+t.TcsWheelMask);
                    if(spatialSession.Rig.ExperimentalTireCondition)
                    {
                        lines.Add(FormattableString.Invariant($"tire_mode={spatialTireMode} | rolling_loss_j={t.PressureRollingLoss:R} | pressure_elastic_release_j={t.PressureElasticRelease:R}"));
                        for(int i=0;i<4;i++)
                        {
                            var c=(RefinedSuspensionSupport.Corner)i;
                            var condition=spatialSession.Rig.TireCondition(c);var pressure=spatialSession.Rig.TirePressure(c);
                            lines.Add(FormattableString.Invariant($"tire={c} | temp_c={condition.TemperatureC:R} | wear={condition.Wear:R} | pressure_kpa={pressure.GaugeKPa:R} | damage={pressure.Damage:R} | radius_m={spatialSession.Rig.EffectiveTireRadius(c):R}"));
                        }
                    }
                    if(spatialSession.Rig.ExperimentalBrakeThermal)
                        for(int i=0;i<4;i++)
                        {
                            var c=(RefinedSuspensionSupport.Corner)i;
                            var brake=spatialSession.Rig.BrakeThermal(c);var wear=spatialSession.Rig.BrakeWear(c);
                            lines.Add(FormattableString.Invariant($"brake={c} | temp_c={brake.TemperatureC:R} | pad_wear={wear.Wear:R} | heat_damage={wear.HeatDamage:R} | impact_damage={wear.ImpactDamage:R} | capacity={spatialSession.Rig.EffectiveBrakeFactor(c):R} | input_j={spatialSession.Rig.LastBrakeThermal(c).Input:R}"));
                        }
                    if(driftMetrics!=null)
                    {
                        lines.Add(FormattableString.Invariant($"drift_course={track.Course} | course_distance_m={driftMetrics.LastDistance:R} | slip_valid={driftMetrics.LastValid} | slip_deg={driftMetrics.LastSlip:R} | qualified={driftMetrics.LastQualified}"));
                        for(int mode=0;mode<2;mode++)
                        {
                            var metrics=mode==0?driftMetrics.Normal:driftMetrics.Drift;
                            lines.Add(FormattableString.Invariant($"course_mode={(mode==0?"normal":"drift")} | ticks={metrics.Ticks} | time_s={metrics.Seconds:R} | valid_s={metrics.ValidSeconds:R} | on_course_s={metrics.OnCourseSeconds:R} | drift_s={metrics.DriftSeconds:R} | longest_s={metrics.LongestDriftSeconds:R} | peak_slip_deg={metrics.PeakSlip:R} | mean_abs_slip_deg={metrics.MeanAbsSlip:R}"));
                        }
                    }
                    lines.Add(FormattableString.Invariant($"drift_lab={spatialDriftLab} | drift_available={spatialSession.DriftModeAvailable} | drift_active={spatialSession.DriftModeActive} | drift_allowance={spatialSession.Rig.LastDriftAllowance:R} | lsd_temp_c={spatialSession.Rig.LsdCondition.TemperatureC:R} | lsd_wear={spatialSession.Rig.LsdCondition.Wear:R}"));
                    lines.Add(FormattableString.Invariant($"parking={spatialSession.LastParkingBrake} | hill_state={spatialSession.HillHoldState} | hill_remaining_s={spatialSession.HillHoldRemaining:R} | hill_brake_request_nm={spatialSession.LastHillBrakeRequest:R} | slope={spatialSession.LastRoadSlope:R}"));
                    lines.Add(FormattableString.Invariant($"low_speed_traction={spatialSession.Rig.ExperimentalLowSpeedTraction} | low_speed_contacts={spatialSession.Rig.LastLowSpeedContacts} | low_speed_saturated={spatialSession.Rig.LastLowSpeedSaturated} | low_speed_peak_weight={spatialSession.Rig.LastLowSpeedPeakWeight:R} | coupled_brake_contacts={spatialSession.Rig.LastCoupledBrakeContacts} | coupled_passes={spatialSession.Rig.LastCoupledBrakePasses} | coupled_contact_evals={spatialSession.Rig.LastCoupledBrakeContactEvaluations} | coupled_brake_evals={spatialSession.Rig.LastCoupledBrakeEvaluations} | coupled_fixed_points={spatialSession.Rig.LastCoupledBrakeFixedPoints} | coupled_budget_stops={spatialSession.Rig.LastCoupledBrakeBudgetStops} | coupled_peak_slip_m_s={spatialSession.Rig.LastCoupledBrakePeakSlip:R}"));
                    if(spatialSession.Rig.ExperimentalMechanicalParking)
                    {
                        lines.Add(FormattableString.Invariant($"mechanical_parking={spatialSession.Rig.MechanicalParkingRequested} | parking_loss_j={spatialSession.Rig.LastMechanicalParkingLoss:R}"));
                        for(int w=2;w<4;w++)
                        {
                            var c=(RefinedSuspensionSupport.Corner)w;var rig=spatialSession.Rig;
                            lines.Add(FormattableString.Invariant($"parking_wheel={c} | cable_damage={rig.ParkingCable(c).CableDamage:R} | torque_nm={rig.LastMechanicalParkingTorque(c):R} | impulse_nms={rig.LastMechanicalParkingImpulse(c):R} | loss_j={rig.LastMechanicalParkingLossAt(c):R}"));
                        }
                    }
                    if(spatialSession.Road!=null)
                    {
                        lines.Add("road_preset="+SelectedRoad+" | road_shape="+spatialSession.Road.Shape+" | grip_layout="+spatialSession.Road.SurfaceLayout);
                        var settlement=spatialSession.Rig.InitialRoadEquilibrium;
                        if(settlement.Attempted)lines.Add(FormattableString.Invariant($"road_settled={settlement.Accepted} | initial_residual_n_equiv={settlement.InitialResidual:R} | final_residual_n_equiv={settlement.FinalResidual:R} | iterations={settlement.Iterations} | roll={settlement.Pose.Roll:R} | pitch={settlement.Pose.Pitch:R} | lift={settlement.Pose.Lift:R}"));
                        for(int i=0;i<4;i++)
                        {
                            var c=(RefinedSuspensionSupport.Corner)i;var contact=spatialSession.Rig.EvaluateRoad(c,spatialSession.Road);
                            lines.Add(FormattableString.Invariant($"road_wheel={c} | surface_grip={contact.SurfaceGrip:R} | normal_y={contact.GroundNormal.y:R} | normal_load_n={contact.GroundForce:R}"));
                        }
                    }
                    if(spatialSession.Rig.ExperimentalBrakeHydraulics)
                    {
                        for(int j=0;j<2;j++)
                        {
                            var circuit=spatialSession.Rig.BrakeCircuit(j);var fluid=spatialSession.Rig.BrakeFluid(j);
                            lines.Add(FormattableString.Invariant($"brake_circuit={j} | fill={circuit.Fill:R} | damage={circuit.Damage:R} | fluid_c={fluid.TemperatureC:R} | vapor={fluid.VaporFraction:R} | fluid_cooled_j={spatialSession.Rig.LastBrakeFluid(j).Cooled:R}"));
                        }
                        for(int i=0;i<4;i++)
                        {
                            var c=(RefinedSuspensionSupport.Corner)i;
                            lines.Add(FormattableString.Invariant($"caliper={c} | pressure_fraction={spatialSession.Rig.BrakePressure(c).Fraction:R} | abs_valve={spatialSession.Rig.AbsValveMode(c)} | ebd_cut_nm={spatialSession.Rig.LastEbdCutTorque(c):R} | esc_added_nm={spatialSession.Rig.LastEscAddedTorque(c):R} | rsc_added_nm={spatialSession.Rig.LastRscAddedTorque(c):R}"));
                        }
                    }
                    if(spatialSession.Rig.ExperimentalEsc)
                    {
                        var esc=spatialSession.Rig.LastEsc;
                        if(spatialSession.Rig.ExperimentalEscRoadFrame)
                        {
                            var frame=spatialSession.Rig.LastEscRoadFrame;
                            lines.Add(FormattableString.Invariant($"esc_road_frame={frame.State} | forward_m_s={frame.Speed:R} | lateral_m_s={frame.LateralSpeed:R} | yaw_rad_s={frame.Yaw:R} | lateral_gravity_m_s2={frame.LateralGravity:R} | normal_gravity_m_s2={frame.NormalGravity:R}"));
                        }
                        lines.Add(FormattableString.Invariant($"esc_mask={esc.WheelMask} | desired_yaw_rad_s={esc.DesiredYaw:R} | actual_yaw_rad_s={esc.ActualYaw:R} | request_nm={esc.Request:R} | sideslip_rad={esc.SideslipRadians:R} | engine_factor_requested={esc.EngineFactor:R} | engine_factor_applied_min={spatialSession.Rig.LastEscAppliedEngineFactor:R} | external_axle_request_cut_nms={spatialSession.Rig.LastEscRejectedAxleAngularImpulse:R}"));
                    }
                    if(spatialSession.Rig.ExperimentalRsc)
                    {
                        var rsc=spatialSession.Rig.LastRsc;
                        if(spatialSession.Rig.ExperimentalRscRoadFrame)
                        {
                            var frame=spatialSession.Rig.LastRscRoadFrame;
                            lines.Add(FormattableString.Invariant($"rsc_road_frame={frame.State} | world_roll_deg={frame.WorldRoll:R} | relative_roll_deg={frame.RelativeRoll:R} | road_bank_deg={frame.Bank:R} | bank_rate_deg_s={frame.BankRate:R} | relative_rate_deg_s={frame.RelativeRate:R}"));
                        }
                        lines.Add(FormattableString.Invariant($"rsc_risk={rsc.Risk:R} | roll_deg={rsc.RollDegrees:R} | roll_rate_deg_s={rsc.RollRateDegrees:R} | load_transfer={rsc.LoadTransfer:R} | predicted_roll_deg={rsc.PredictedRollDegrees:R} | engine_factor={rsc.EngineFactor:R} | applied_factor_min={spatialSession.Rig.LastRscAppliedEngineFactor:R} | additional_axle_cut_nms={spatialSession.Rig.LastRscRejectedAxleAngularImpulse:R} | rsc_brake_mask={spatialSession.Rig.LastRscBrake.WheelMask} | unloaded_mask={spatialSession.Rig.LastRscBrake.UnloadedMask} | rsc_brake_request_nm={spatialSession.Rig.LastRscBrake.Request:R} | esc_suppressed={spatialSession.Rig.LastRscSuppressedEsc}"));
                    }
                    var assistHud=new SpatialAssistHudData(spatialSession);
                    lines.Add(FormattableString.Invariant($"assist_requested={spatialAssistOptions} | abs_lamp={assistHud.Abs} | tcs_lamp={assistHud.Tcs} | ebd_lamp={assistHud.Ebd} | esc_lamp={assistHud.Esc} | rsc_lamp={assistHud.Rsc} | assist_summary={assistHud.Summary}"));
                    if(spatialSession.Rig.ExperimentalAssistFailsafe)
                    {
                        var assist=spatialSession.Rig.LastAssistStatus;
                        lines.Add(FormattableString.Invariant($"assist_faults={spatialSession.Rig.LastAssistFaults} | final_faults={assist.Faults} | support_mask={assist.SupportedMask} | brake_mask={assist.BrakeMask} | available_mask={assist.AvailableMask} | esc_allowed={assist.EscAllowed} | rsc_allowed={assist.RscAllowed}"));
                    }
                    if(spatialSession.Rig.ExperimentalAssistStabilization)
                        lines.Add(FormattableString.Invariant($"assist_release=true | esc_filtered={spatialSession.Rig.EscFilteredFactor:R} | rsc_filtered={spatialSession.Rig.RscFilteredFactor:R} | esc_hold_s={spatialSession.Rig.EscReleaseHold:R} | rsc_hold_s={spatialSession.Rig.RscReleaseHold:R}"));
                    if(spatialSession.ExperimentalThermal)
                    {
                        var status=new SpatialPowertrainHudData(spatialSession);var thermal=spatialSession.LastThermalTick;
                        lines.Add(FormattableString.Invariant($"advanced=true | engine_c={status.EngineC:R} | clutch_c={status.ClutchC:R} | gearbox_c={status.GearboxC:R} | final_c={status.FinalDriveC:R}"));
                        lines.Add(FormattableString.Invariant($"coolant_fill={status.Fill:R} | coolant_c={(status.Fill>0?status.CoolantC.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"dry")} | radiator_c={status.RadiatorC:R} | radiator_damage={status.RadiatorDamage:R} | fan={status.Fan}"));
                        lines.Add(FormattableString.Invariant($"engine_wear={status.EngineDamage:R} | clutch_wear={status.ClutchDamage:R} | structure_engine={status.EngineFactor:R} | structure_transfer={status.TransferFactor:R} | warnings={status.Warnings}"));
                        lines.Add(FormattableString.Invariant($"thermal_residual_j={thermal.Residual:R} | leaked_heat_j={thermal.Cooling.LeakedHeat:R} | engine_residual_j={t.EngineEnergyResidual:R}"));
                    }
                }
                lines.Add("broken_beams="+brokenBeams+" | detached_nodes="+DetachedNodes+" | box_hits="+DrivingBoxHits+" | chassis_ground_hits="+DrivingGroundHits);
                lines.Add(FormattableString.Invariant($"speed_mps={DrivingForwardSpeed:R} | gear={powertrain.Gear} | rpm={powertrain.EngineRpm:R} | steer={steering:R}"));
                lines.Add(FormattableString.Invariant($"physics_ms={framePhysicsMs:F3} | last_step_ms={lastStepMs:F3} | mesh_ms={lastRefreshMs:F3} | realtime={simulationRate:F4} | dropped_seconds={DroppedWallSeconds:F4}"));
                var center=DrivingCenter;
                lines.Add(FormattableString.Invariant($"center_m={center.x:R},{center.y:R},{center.z:R}"));
                lines.Add("resolution="+Screen.width+"x"+Screen.height+" | sound_muted="+soundMuted);
                if(error!=null)lines.Add("exception="+error);
                string folder=System.IO.Path.Combine(Application.persistentDataPath,"DrivingDiagnostics");
                System.IO.Directory.CreateDirectory(folder);
                string path=System.IO.Path.Combine(folder,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".txt");
                System.IO.File.WriteAllLines(path,lines);
                Debug.Log("VECTOR LAB DRIVING DIAGNOSTIC SAVED | "+path,this);
            }
            catch(Exception e){Debug.LogWarning("Could not save driving diagnostic: "+e.Message,this);}
        }
        private void Refresh(bool interpolate=false)
        {
            spatialRenderDirty=false;
            spatialPoseInterpolated=interpolate&&running&&spatialSnapshots!=null&&spatialSnapshots.HasPair;
            spatialRenderAlpha=spatialPoseInterpolated?(float)tickClock.Alpha:1;
            Func<int,Vector3> pose=RenderNode;
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            components.Refresh();
            // Cosmetic skin uses component-aware weights and removes triangles
            // spanning separated structures. Research patches remain selectable.
            bool sedanVisible=showSedan&&sedanObject!=null;
            bool topologyChanged=!drivingMode||renderedTopology!=solver.TopologyRevision||renderedSedan!=sedanVisible||renderedHideBroken!=hideBrokenEdges;
            if(topologyChanged){visibleTriangles=0;visibleFallbackTriangles=0;}
            if(sedanObject!=null)
            {
                sedanObject.SetActive(sedanVisible);
                cutObject.SetActive(sedanVisible&&showCutEdges);
                if(sedanVisible)
                {
                    sedanBinding.LocalRotationAware=localSkinRotation;
                    sedanBinding.CopyVertices(pose,sedanVertices,components);
                    DrivingEffectsSlot.Current?.Body(sedanVertices);
                    sedanMesh.vertices=sedanVertices;
                    if(topologyChanged)
                    {
                        visibleSedanTriangles=0;
                        for(int p=0;p<sedanAsset.panels.Length;p++)
                        {
                            int count=sedanBinding.CopyTriangles(sedanAsset.panels[p].indices,sedanIndexBuffers[p]);
                            sedanIndexCounts[p]=count;
                            sedanMesh.SetTriangles(sedanIndexBuffers[p],0,count,p,false);visibleSedanTriangles+=count/3;
                        }
                        fragmentCoverage.Refresh(sedanAsset,sedanBinding);
                    }
                    sedanMesh.RecalculateNormals();sedanMesh.RecalculateBounds();
                    // Before any triangle is removed there cannot be a cut edge.
                    // Keep updating the cut pose once topology has lost triangles.
                    bool missing=false;
                    for(int p=0;p<sedanIndexCounts.Length;p++)if(sedanIndexCounts[p]!=sedanAsset.panels[p].indices.Length){missing=true;break;}
                    if(!drivingMode||missing||topologyChanged)
                    {
                        cutSurface.Refresh(sedanVertices,sedanIndexBuffers,sedanIndexCounts);
                        cutMesh.Clear();cutMesh.SetVertices(cutSurface.Vertices);cutMesh.SetTriangles(cutSurface.Indices,0);
                        cutMesh.RecalculateNormals();cutMesh.RecalculateBounds();
                    }
                }
            }
            carView?.Pose(pose,components,spatialRenderAlpha);
            for(int p=0;p<5&&carView==null;p++)
            {
                var panel=(RefinedSkinBinding.Panel)p;
                var mesh=meshes[p];
                if(topologyChanged)
                {
                    int count;
                    if(sedanVisible)
                    {
                        visibleTriangles+=binding.CopyTriangles(panel,indices,hideBrokenEdges)/3;
                        count=fragmentCoverage.CopyFallbackTriangles(binding,components,panel,indices);
                        visibleFallbackTriangles+=count/3;
                    }
                    else{count=binding.CopyTriangles(panel,indices,hideBrokenEdges);visibleTriangles+=count/3;}
                    cachedPanelCounts[p]=count;
                    panels[p].SetActive(!sedanVisible||count>0);
                    // Assign vertices before the first index upload.
                    binding.CopyVertices(panel,vertices,pose);mesh.vertices=vertices;
                    mesh.SetTriangles(indices,0,count,0,false);
                }
                else if(!sedanVisible||cachedPanelCounts[p]>0)
                {binding.CopyVertices(panel,vertices,pose);mesh.vertices=vertices;}
                if(!sedanVisible||cachedPanelCounts[p]>0){mesh.RecalculateNormals();mesh.RecalculateBounds();}
            }
            if(topologyChanged)
            {
                brokenBeams=0;
                for(int i=0;i<model.BeamCount;i++)if(solver.IsBroken(i))brokenBeams++;
                beamGeometryDirty=true;
            }
            if(!drivingMode||showBeams)
            {
                for(int i=0;i<model.NodeCount;i++)beamVertices[i]=pose(i);
                beamMesh.vertices=beamVertices;
                if(beamGeometryDirty)
                {
                    int indexCount=0;
                    for(int i=0;i<model.BeamCount;i++)
                    {
                        if(solver.IsBroken(i))continue;
                        var b=model.Beam(i);beamIndices[indexCount++]=b.A;beamIndices[indexCount++]=b.B;
                    }
                    beamMesh.SetIndices(beamIndices,0,indexCount,MeshTopology.Lines,0,false);
                    beamGeometryDirty=false;
                }
                beamMesh.RecalculateBounds();
            }
            beamObject.SetActive(showBeams);
            renderedTopology=solver.TopologyRevision;renderedSedan=sedanVisible;renderedHideBroken=hideBrokenEdges;
            if(striker!=null)striker.transform.localPosition=solver.Position(model.NodeCount);
            if(drivingMode)RefreshDrivingVisuals();
            lastRefreshMs=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        private void CreateSedan()
        {
            var asset=RefinedSedanAsset.Parse(sedanSource.text);sedanAsset=asset;
            if(drivingMode)for(int i=0;i<asset.vertices.Length;i++)asset.vertices[i]=RefinedDrivingVisualGeometry.AlignBodyVertex(asset.vertices[i]);
            sedanIndexBuffers=new int[asset.panels.Length][];
            sedanIndexCounts=new int[asset.panels.Length];
            var sourceGroups=new int[asset.panels.Length][];
            for(int p=0;p<sourceGroups.Length;p++)sourceGroups[p]=asset.panels[p].indices;
            cutSurface=new RefinedCutSurface(asset.vertices,sourceGroups);
            fragmentCoverage=new RefinedFragmentCoverage(model);
            sedanBinding=new RefinedSedanBinding(model,asset.vertices,rotationAware:true);
            sedanVertices=new Vector3[sedanBinding.VertexCount];
            sedanBinding.CopyVertices(solver,sedanVertices);
            sedanObject=new GameObject("Sedan cosmetic body");sedanObject.transform.SetParent(transform,false);
            sedanMesh=new Mesh{name="Research sedan body"};sedanMesh.MarkDynamic();
            if(sedanVertices.Length>65535)sedanMesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            sedanMesh.vertices=sedanVertices;sedanMesh.subMeshCount=asset.panels.Length;
            sedanMaterials=new Material[asset.panels.Length];
            for(int i=0;i<asset.panels.Length;i++)
            {
                var p=asset.panels[i];sedanIndexBuffers[i]=new int[p.indices.Length];sedanMesh.SetTriangles(p.indices,i,false);
                sedanMaterials[i]=MakeMaterial("Sedan research paint "+i,new Color(p.color.r,p.color.g,p.color.b,p.color.a));
                if(drivingMode)
                {
                    // The eight source material groups are retained, including lamps.
                    var paint=sedanMaterials[i];
                    float metallic=i==0?.55f:i==4||i==7?.7f:0;
                    float gloss=i==0?.72f:i==3?.92f:i==5||i==6?.85f:.4f;
                    if(paint.HasProperty("_Metallic"))paint.SetFloat("_Metallic",metallic);
                    if(paint.HasProperty("_Glossiness"))paint.SetFloat("_Glossiness",gloss);
                    if(paint.HasProperty("_Smoothness"))paint.SetFloat("_Smoothness",gloss);
                }
            }
            sedanMesh.RecalculateNormals();sedanMesh.RecalculateBounds();
            sedanObject.AddComponent<MeshFilter>().sharedMesh=sedanMesh;
            var sedanRenderer=sedanObject.AddComponent<MeshRenderer>();sedanRenderer.sharedMaterials=sedanMaterials;
            sedanRenderer.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry;
            cutObject=new GameObject("Cosmetic cut sheet edges");cutObject.transform.SetParent(transform,false);
            cutMesh=new Mesh{name="Research cut sheet edges"};cutMesh.MarkDynamic();
            cutMesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            cutMaterial=MakeMaterial("Exposed sheet edge",new Color(.55f,.57f,.60f));
            cutObject.AddComponent<MeshFilter>().sharedMesh=cutMesh;
            cutObject.AddComponent<MeshRenderer>().sharedMaterial=cutMaterial;
        }
        private Material MakeMaterial(string name,Color color,bool lines=false)
        {
            var shader=drivingMode?(lines?drivingLineShader:drivingSurfaceShader):null;
            if(shader==null)shader=lines?RenderMaterials.Unlit():RenderMaterials.Surface();
            if(shader==null)throw new InvalidOperationException("Research visualization shader unavailable");
            return RenderMaterials.Create(shader,name,color);
        }
        // A pictured surface where the game assembly brings one, else a plain colour.
        private static readonly int[] StreetTextureSlots={
            Shader.PropertyToID("_BaseColorMap"),Shader.PropertyToID("_NormalMap"),
            Shader.PropertyToID("_MaskMap"),Shader.PropertyToID("_DetailMap")};
        private Material MapMaterial(string surface,string name,Color plain,Color? tint=null)
        {
            var saved=RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/"+surface):null;
            if(saved==null)return MakeMaterial(name,plain);
            var material=RenderMaterials.AdoptFade(new Material(saved){name=name});
            // Blend adjacent mip levels for oblique street views, including normal and detail maps.
            if(material.shader.name=="VectorLab/Town"||surface=="Tactile"||surface=="Sprays")
            {
                foreach(var id in StreetTextureSlots)
                    if(material.HasProperty(id)&&material.GetTexture(id) is Texture2D t&&t.mipmapCount>1&&t.filterMode==FilterMode.Bilinear)
                        t.filterMode=FilterMode.Trilinear;
            }
            if(material.shader.name=="VectorLab/Foliage"||material.shader.name=="VectorLab/Grass")
                material.SetShaderPassEnabled("MotionVectors",true);
            if(tint.HasValue)RenderMaterials.SetColor(material,tint.Value);
            return material;
        }
        private GameObject Primitive(string name,PrimitiveType type,Vector3 center,Vector3 size)
        {
            var obj=GameObject.CreatePrimitive(type);obj.name=name;obj.transform.SetParent(transform,false);
            obj.transform.localPosition=center;obj.transform.localScale=size;
            var collider=obj.GetComponent<Collider>();if(collider!=null){collider.enabled=false;Destroy(collider);}
            obj.GetComponent<Renderer>().sharedMaterial=obstacleMaterial;
            return obj;
        }
        private void CreateResearchVisuals()
        {
            obstacleMaterial=MakeMaterial("Research obstacle",new Color(.82f,.42f,.12f));
            beamMaterial=MakeMaterial("Research beams",new Color(.10f,.85f,.95f),true);
            if(!drivingMode&&solver.PlaneCount==1)
            {
                var plane=solver.PlaneGeometry(0);
                // Only the front-wall scenario uses a plane; the slab is a finite display of the infinite plane.
                obstacle=Primitive("Front wall (visual only)",PrimitiveType.Cube,
                    plane.Normal*(plane.Offset-.12f)+Vector3.up*.95f,new Vector3(3.6f,2.4f,.24f));
            }
            else if(!drivingMode&&solver.BoxCount==1)
            {
                var box=solver.BoxGeometry(0);
                obstacle=Primitive("Side obstacle (visual only)",PrimitiveType.Cube,(box.Min+box.Max)*.5f,box.Max-box.Min);
            }
            if(solver.NodeCount>model.NodeCount)
                striker=Primitive("Roof striker (visual only)",PrimitiveType.Sphere,solver.Position(model.NodeCount),Vector3.one*(2*PanelCoupon.StrikerRadius));
            beamObject=new GameObject("Structural beams");beamObject.transform.SetParent(transform,false);
            beamMesh=new Mesh{name="Research beam lines"};beamMesh.MarkDynamic();
            beamObject.AddComponent<MeshFilter>().sharedMesh=beamMesh;
            beamObject.AddComponent<MeshRenderer>().sharedMaterial=beamMaterial;
            beamVertices=new Vector3[model.NodeCount];beamIndices=new int[model.BeamCount*2];
        }
        private Vector3 DriveForward()
        {
            if(spatialSession!=null)return spatialSession.Heading;
            Vector3 heading=(solver.Position(28)+solver.Position(29)-solver.Position(0)-solver.Position(1))*.5f;
            heading.y=0;
            if(heading.sqrMagnitude>.0001f)driveHeading=heading.normalized;
            return driveHeading;
        }
        private const float OpenFarClip=6000;
        private readonly System.Collections.Generic.List<Material> mapMaterials=new System.Collections.Generic.List<Material>();
        // The shapes of the town last built and what the card holds of them. CPU-side SurfaceMesh buffers are released right after GPU upload.
        private sealed class KeptTownPiece{public SpatialCityScenery.Part Part;public Mesh Mesh;public System.Collections.Generic.List<SpatialCityScenery.Share> Shares;public Vector3 Center;public float Reach,Cast;public bool Flat,House,Outer;}
        private System.Collections.Generic.List<KeptTownPiece> townPieces;
        private System.Threading.Tasks.Task<System.Collections.Generic.List<SpatialCityScenery.Piece>> townPreload;private SpatialCity.Plan townPlan;
        private void ForgetTown(){if(townPieces!=null)foreach(var p in townPieces)if(p.Mesh!=null)Destroy(p.Mesh);townPieces=null;}
        private readonly System.Collections.Generic.List<Mesh> mapMeshes=new System.Collections.Generic.List<Mesh>();
        private SpatialMeadowGrassView meadowGrass;
        private const double RunwaySpeedLimit=70;
        private float padFarClip;
        private System.Collections.Generic.IEnumerator<Loading> DrivingVisuals(bool staged)
        {
            if(!CityActive)ForgetTown();
            roadMaterial=MapMaterial("Asphalt","Driving asphalt",new Color(.19f,.21f,.23f));
            wheelMaterial=MakeMaterial("Driving tires",new Color(.055f,.055f,.06f));
            rimMaterial=MakeMaterial("Driving alloy rims",new Color(.62f,.66f,.70f));
            rotorMaterial=MakeMaterial("Driving brake rotors",new Color(.22f,.23f,.25f));
            if(rimMaterial.HasProperty("_Metallic"))rimMaterial.SetFloat("_Metallic",.8f);
            if(rimMaterial.HasProperty("_Glossiness"))rimMaterial.SetFloat("_Glossiness",.66f);
            if(rimMaterial.HasProperty("_Smoothness"))rimMaterial.SetFloat("_Smoothness",.66f);
            if(drivingCamera!=null)
            {
                if(padFarClip<=0)padFarClip=drivingCamera.farClipPlane;
                drivingCamera.farClipPlane=drivingMode?OpenFarClip:padFarClip;
            }
            // One mesh of the map under the current road object.
            Renderer Piece(string name,SpatialDrivingRoadPreset.SurfaceMesh data,Material material,Transform under=null)
            {
                var mesh=new Mesh{name=name,indexFormat=data.Vertices.Length>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
                MapMesh.Fill(mesh,data);mesh.UploadMeshData(true);mapMeshes.Add(mesh);
                var piece=new GameObject(name);piece.transform.SetParent(under!=null?under:roadObject.transform,false);
                piece.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=piece.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
                return renderer;
            }
            var road=spatialSession?.Road;
            bool custom=road!=null&&road.Shape!=RefinedSpatialRoad.Profile.Curb&&road.Shape!=RefinedSpatialRoad.Profile.Terrain;
            if(custom)
            {
                var geometryRoad=SpatialDrivingRoadPreset.CreateMesh(road);
                spatialRoadMesh=new Mesh{name="Analytic road surface (visual only)"};
                spatialRoadMesh.vertices=geometryRoad.Vertices;spatialRoadMesh.normals=geometryRoad.Normals;MapMesh.Dress(spatialRoadMesh,geometryRoad.Vertices,geometryRoad.Normals);
                spatialRoadMesh.subMeshCount=2;
                spatialRoadMesh.SetTriangles(geometryRoad.High,0);spatialRoadMesh.SetTriangles(geometryRoad.Low,1);
                spatialRoadMesh.RecalculateBounds();
                spatialLowGripMaterial=MapMaterial("Concrete","Low grip road",new Color(.35f,.56f,.69f),new Color(.80f,.95f,1f));
                roadObject=new GameObject("Analytic road surface (visual only)");
                roadObject.transform.SetParent(transform,false);
                roadObject.AddComponent<MeshFilter>().sharedMesh=spatialRoadMesh;
                roadObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{roadMaterial,spatialLowGripMaterial};
            }
            else if(road?.Terrain!=null&&road.Terrain.Hills)
            {
                roadObject=new GameObject("Meadow (visual only)");
                roadObject.transform.SetParent(transform,false);
                spatialLowGripMaterial=MapMaterial("Grass","Meadow grass",new Color(.23f,.33f,.13f));
                Destroy(roadMaterial);roadMaterial=MapMaterial("DirtRoad","Dirt road",new Color(.42f,.33f,.22f));
                const int tiles=SpatialDrivingRoadPreset.MeadowTiles;
                for(int z=-tiles;z<tiles;z++)for(int x=-tiles;x<tiles;x++)
                    {NearAndFar(roadObject.transform,Piece("Grass near",SpatialDrivingRoadPreset.CreateMeadowTile(x,z),spatialLowGripMaterial),Piece("Grass far",SpatialDrivingRoadPreset.CreateFarMeadowTile(x,z),spatialLowGripMaterial));yield return new Loading("Scenery",.35f+.25f*(z+tiles)/(tiles*2));}
                // In the order of SpatialMeadowScenery.Part.
                var scenery=new[]{MapMaterial("Bark","Tree trunks",new Color(.36f,.26f,.18f)),MapMaterial("FirBranch","Needles",new Color(.13f,.26f,.12f)),
                    MapMaterial("LeafClump","Leaves",new Color(.17f,.34f,.14f)),MapMaterial("Rock","Rocks",new Color(.50f,.49f,.46f))};
                mapMaterials.AddRange(scenery);
                for(int z=-tiles;z<tiles;z++)for(int x=-tiles;x<tiles;x++)
                    foreach(SpatialMeadowScenery.Part part in Enum.GetValues(typeof(SpatialMeadowScenery.Part)))
                    {
                        var data=SpatialMeadowScenery.CreateTile(x,z,part);
                        if(data.High.Length>0)Piece(part.ToString(),data,scenery[(int)part]);
                        yield return new Loading("Scenery",.6f+.3f*(z+tiles)/(tiles*2));
                    }
                Piece("Dirt road",SpatialDrivingRoadPreset.CreateMeadowRoad(),roadMaterial);
                var blades=MapMaterial("Blade","Grass blades",new Color(.27f,.38f,.14f));mapMaterials.Add(blades);
                meadowGrass=new SpatialMeadowGrassView(roadObject.transform,blades,GrassReach);
            }
            else if(CityActive&&cityLife!=null)
            {
                roadObject=new GameObject("Town (visual only)");roadObject.transform.SetParent(transform,false);
                var town=CreateCity(Piece,staged);while(town.MoveNext())yield return town.Current;
                if(staged)yield return new Loading("Finish",.92f);
            }
            else if(CircuitActive&&road?.Terrain!=null){var circuit=CreateCircuit(Piece,staged);while(circuit.MoveNext())yield return circuit.Current;}
            else if(track.Strips.Length>0)
            {
                roadObject=new GameObject("Runway surfaces (visual only)");
                roadObject.transform.SetParent(transform,false);
                spatialLowGripMaterial=MapMaterial("Grass","Airfield grass",new Color(.20f,.29f,.13f));
                foreach(var strip in track.Strips)
                    Piece(strip.Grass?"Grass":"Asphalt",MapMesh.Boxes(new[]{new MapMesh.Box(strip.Center,strip.Size)}),strip.Grass?spatialLowGripMaterial:roadMaterial);
                // Tyre rubber where aircraft touch down, from both ends.
                var rubber=MapMaterial("Rubber","Tyre rubber",new Color(.16f,.17f,.18f));mapMaterials.Add(rubber);
                if(rubber.HasProperty("_BaseColorMap")&&rubber.GetTexture("_BaseColorMap")!=null)
                    Piece("Tyre rubber",MapMesh.Sheets(SpatialRunwayScenery.Rubber),rubber).shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                Color[] colors={new Color(.62f,.63f,.62f),new Color(.24f,.29f,.34f),new Color(.09f,.16f,.21f),new Color(.36f,.42f,.47f),
                    new Color(.52f,.51f,.48f),new Color(1,.95f,.8f),new Color(.1f,1,.3f),new Color(1,.1f,.08f),new Color(1,.88f,.66f)};
                foreach(SpatialRunwayScenery.Part part in Enum.GetValues(typeof(SpatialRunwayScenery.Part)))
                {
                    var plain=colors[(int)part];string surface=part==SpatialRunwayScenery.Part.Concrete?"Concrete":
                        part==SpatialRunwayScenery.Part.Wall||part==SpatialRunwayScenery.Part.Roof||part==SpatialRunwayScenery.Part.Door?"Cladding":null;
                    var material=surface!=null?MapMaterial(surface,"Airport "+part,plain,part==SpatialRunwayScenery.Part.Concrete?Color.white:new Color(plain.r*1.2f,plain.g*1.2f,plain.b*1.2f)):
                        MakeMaterial("Airport "+part,plain,part>=SpatialRunwayScenery.Part.WhiteLight);
                    if(part==SpatialRunwayScenery.Part.Glass)windowMaterial=material;
                    mapMaterials.Add(material);Piece(part.ToString(),SpatialRunwayScenery.CreateMesh(part),material);
                }
                CreateMapLights(colors);
            }
            else
            {
                roadObject=new GameObject("Flat driving surface (visual only)");
                roadObject.transform.SetParent(transform,false);
                Piece("Asphalt",MapMesh.Boxes(new[]{new MapMesh.Box(new Vector3(0,-.08f,(track.BoundMinZ+track.BoundMaxZ)*.5f),
                    new Vector3(track.BoundHalfWidth*2,.16f,track.BoundMaxZ-track.BoundMinZ))}),roadMaterial);
            }
            if(drivingMode&&(!CityActive||SpatialCity.Seoul))
            {
                // Hills and forest out to the horizon.
                var horizon=MapHorizon.For(track);
                // Around the city all of it is wood, as on its own hills.
                var land=MapMaterial(CityActive?"Forest":"Grass","Far land",new Color(.21f,.30f,.13f));var forest=MapMaterial("TreeLine","Far forest",new Color(.12f,.19f,.09f));
                mapMaterials.Add(land);mapMaterials.Add(forest);
                Piece("Far land",horizon.CreateGround(),land).shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                if(!CityActive)Piece("Far forest",horizon.CreateForest(),forest).shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                if(staged)yield return new Loading("Finish",.93f);
            }
            if(road?.Terrain!=null&&road.Terrain.RampCount>0)
            {
                var geometryRamps=SpatialDrivingRoadPreset.CreateRampMesh(road);
                spatialRoadMesh=new Mesh{name="Ramps (visual only)"};
                spatialRoadMesh.vertices=geometryRamps.Vertices;spatialRoadMesh.normals=geometryRamps.Normals;MapMesh.Dress(spatialRoadMesh,geometryRamps.Vertices,geometryRamps.Normals);
                spatialRoadMesh.SetTriangles(geometryRamps.High,0);spatialRoadMesh.RecalculateBounds();
                spatialLowGripMaterial=MapMaterial("Concrete","Ramp concrete",new Color(.55f,.50f,.42f));
                var ramps=new GameObject("Ramps (visual only)");
                ramps.transform.SetParent(roadObject.transform,false);
                ramps.AddComponent<MeshFilter>().sharedMesh=spatialRoadMesh;
                ramps.AddComponent<MeshRenderer>().sharedMaterial=spatialLowGripMaterial;
            }
            trackVisualRoot=new GameObject("Driving track visual geometry");
            trackVisualRoot.transform.SetParent(transform,false);
            trackMarkMaterials=new[]{
                Paint("White markings",new Color(.74f,.75f,.74f)),
                Paint("Yellow markings",new Color(.74f,.55f,.13f)),
                Paint("Orange markings",new Color(.98f,.35f,.06f)),
                Paint("Blue start marker",new Color(.18f,.55f,.92f))};
            Material Paint(string name,Color color)=>MapMaterial("Paint",name,color,color);
            // Avoid floating flat markings on nonflat analytic roads.
            if(!custom||road.Shape==RefinedSpatialRoad.Profile.Flat)
            CreateSigns(Piece);
            if(staged)yield return new Loading("Finish",.94f);
            for(int kind=0;kind<trackMarkMaterials.Length;kind++)
            {
                var paint=new System.Collections.Generic.List<MapMesh.Box>();
                foreach(var mark in track.Markings)if((int)mark.Kind==kind)paint.Add(new MapMesh.Box(mark.Center,mark.Size,mark.Yaw));
                if(paint.Count>0)Piece("Painted "+(RefinedDrivingTrack.MarkKind)kind,MapMesh.Boxes(paint),trackMarkMaterials[kind],trackVisualRoot.transform).shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                if(staged&&paint.Count>0)yield return new Loading("Finish",.94f+.002f*kind);
            }
            // Map scenery draws its own solids.
            var solids=new System.Collections.Generic.List<MapMesh.Box>();
            for(int i=0;i<(spatialSession?.ObstacleField!=null?0:solver.BoxCount);i++)
            {var box=solver.BoxGeometry(i);solids.Add(new MapMesh.Box((box.Min+box.Max)*.5f,box.Max-box.Min));}
            if(solids.Count>0)
            {
                var barrier=Paint("Painted barriers",new Color(.82f,.42f,.12f));mapMaterials.Add(barrier);
                Piece("Solid collision barriers",MapMesh.Boxes(solids),barrier,trackVisualRoot.transform);
            }
            if(spatialSession!=null&&spatialTireMode==2)
            {
                float length=RefinedDrivingTrack.MaxZ-TireCurbStart;
                var curb=Primitive("Raised curb test surface (visual only)",PrimitiveType.Cube,
                    new Vector3(0,TireCurbHeight*.5f,TireCurbStart+length*.5f),
                    new Vector3(RefinedDrivingTrack.HalfWidth*2,TireCurbHeight,length));
                curb.transform.SetParent(trackVisualRoot.transform,false);
                curb.GetComponent<Renderer>().sharedMaterial=roadMaterial;
            }
            var geometry=RefinedDrivingVisualGeometry.CreateWheel();
            originalWheelVertices=geometry.Vertices;
            drivingWheelMesh=new Mesh{name="Driving shared tire and alloy wheel"};
            drivingWheelMesh.vertices=geometry.Vertices;
            drivingWheelMesh.subMeshCount=geometry.Groups.Length;
            for(int i=0;i<geometry.Groups.Length;i++)drivingWheelMesh.SetTriangles(geometry.Groups[i],i,false);
            drivingWheelMesh.RecalculateNormals();drivingWheelMesh.RecalculateBounds();
            var materials=new[]{wheelMaterial,rimMaterial,rotorMaterial};
            for(int i=0;i<4;i++)
            {
                wheels[i]=new GameObject("Wheel "+((RefinedSuspensionSupport.Corner)i));
                wheels[i].transform.SetParent(transform,false);
                if(carView!=null){wheels[i].name="Hub "+i;carView.AddWheel(i,wheels[i]);if(staged)yield return new Loading("Finish",.948f+.0005f*i);continue;}
                var filter=wheels[i].AddComponent<MeshFilter>();
                filter.sharedMesh=drivingWheelMesh;
                if(spatialSession!=null&&spatialSession.Rig.ExperimentalPressureMechanics)
                {
                    individualWheelMeshes[i]=Instantiate(drivingWheelMesh);
                    individualWheelMeshes[i].name="Pressure tire "+i;
                    individualWheelMeshes[i].MarkDynamic();
                    individualWheelVertices[i]=new Vector3[geometry.Vertices.Length];
                    renderedWheelRadius[i]=RefinedUnsprungSuspension.Radius;
                    filter.sharedMesh=individualWheelMeshes[i];
                }
                wheels[i].AddComponent<MeshRenderer>().sharedMaterials=materials;
            }
        }
        private void RefreshDrivingVisuals()
        {
            Vector3 forward=DriveForward();
            for(int i=0;i<4;i++)
            {
                var corner=(RefinedSuspensionSupport.Corner)i;
                if(spatialSession!=null)
                {
                    var rig=spatialSession.Rig;
                    wheels[i].SetActive(true);
                    wheels[i].transform.localPosition=spatialPoseInterpolated?spatialSnapshots.Hub(i,spatialRenderAlpha):rig.HubPosition(corner);
                    float steer=i<2&&!rig.IsWheelDetached(corner)?(spatialPoseInterpolated?spatialSnapshots.Steering(spatialRenderAlpha):steering):0;
                    var pose=spatialPoseInterpolated?spatialSnapshots.WheelPose(i,spatialRenderAlpha):rig.WheelPose(corner);
                    float spin=spatialPoseInterpolated?spatialSnapshots.WheelSpin(i,spatialRenderAlpha):wheelAngles[i];
                    var steered=Quaternion.LookRotation(pose.Forward,pose.Up)*Quaternion.Euler(0,steer,0);
                    wheels[i].transform.localRotation=steered*Quaternion.Euler(spin,0,0);
                    carView?.PoseWheel(i,wheels[i].transform.localPosition,steered,!rig.IsWheelDetached(corner),
                        !rig.ExperimentalPressureMechanics?RefinedUnsprungSuspension.Radius:spatialPoseInterpolated?spatialSnapshots.WheelRadius(i,spatialRenderAlpha):rig.EffectiveTireRadius(corner));
                    if(individualWheelMeshes[i]!=null)
                    {
                        float radius=spatialPoseInterpolated?spatialSnapshots.WheelRadius(i,spatialRenderAlpha):rig.EffectiveTireRadius(corner);
                        if(radius!=renderedWheelRadius[i])
                        {
                            RefinedDrivingVisualGeometry.DeformTire(originalWheelVertices,individualWheelVertices[i],radius);
                            individualWheelMeshes[i].vertices=individualWheelVertices[i];
                            individualWheelMeshes[i].RecalculateNormals();individualWheelMeshes[i].RecalculateBounds();
                            renderedWheelRadius[i]=radius;
                        }
                    }
                    continue;
                }
                var sample=drivingRig.Evaluate(corner,0);
                var a=solver.Position(drivingLayout.MountNode(corner,0));
                var b=solver.Position(drivingLayout.MountNode(corner,1));
                var p=(a+b)*.5f;
                // Same local rail convention as RefinedTireDrive.
                var rail=i<2?b-a:a-b;rail.y=0;
                rail=rail.sqrMagnitude>1e-6f?rail.normalized:forward;
                var right=Vector3.Cross(Vector3.up,rail);
                p+=right*((i%2==0?-1:1)*RefinedDrivingVisualGeometry.VisualTrackOffset);
                p.y=sample.Height;
                wheels[i].SetActive(sample.Attached);
                wheels[i].transform.localPosition=p;
                // Geometry is already aligned to the X axle, so only steer and spin.
                wheels[i].transform.localRotation=Quaternion.LookRotation(rail)*Quaternion.Euler(0,i<2?steering:0,0)*Quaternion.Euler(wheelAngles[i],0,0);
            }
        }
        // Only while a check records the sound.
        private DrivingSoundRecorder soundRecorder;
        private void SaveSound(string path)
        {
            if(soundRecorder==null||soundRecorder.Samples==0)throw new InvalidOperationException("No sound reached the listener");
            soundRecorder.Save(path);
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SOUND | {path} | {soundRecorder.Samples/soundRecorder.Channels/(float)soundRecorder.Rate:F1} s at {soundRecorder.Rate} Hz | peak {soundRecorder.Peak():F2} | {drivingAudio?.Cost()??0:F2} % of one core"));
        }
        private void CreateDrivingAudio()
        {
            // Headless checks deliberately do not require an audio device.
            if(Application.isBatchMode||drivingCamera==null)return;
            try
            {
                if(drivingCamera.GetComponent<AudioListener>()==null&&UnityEngine.Object.FindFirstObjectByType<AudioListener>()==null)
                    drivingCamera.gameObject.AddComponent<AudioListener>();
                // The saloon has a six cylinder engine, the plain sedan a four.
                drivingAudio=new RefinedDrivingAudio(transform,spatialSession!=null?spatialSession.Car.Cylinders:4,CarCatalog.Style(carName));
            }
            catch(Exception e){Debug.LogWarning("Driving audio unavailable: "+e.Message,this);}
        }
        private void CycleDrivingCamera()
        {
            if(OnFoot){footCamera.Next();return;}
            // Only a car with an inside has a driver's seat.
            ShowView((RefinedDrivingHandling.CameraMode)(((int)cameraMode+1)%(carView!=null?4:3)));
        }
        // Set by the pipeline's own assembly; without one there is only day.
        public static IDaytimeRenderer DaytimeRenderer { get; set; }
        private readonly Light[] headlights=new Light[4];
        public bool HeadlightsOn=>controls.Shining!=CarControls.Beam.Off;
        private readonly Light[] tailLights=new Light[2];
        private HeadlightDamage headlightDamage;
        // Destroyed together with the ground they belong to.
        private readonly System.Collections.Generic.List<Light> mapLights=new System.Collections.Generic.List<Light>();
        private Vector3 cityEye,cityAim;
        private bool cityFixed;
        private CityLife cityLife;
        private CityView cityView;
        private System.Collections.Generic.IEnumerator<Loading> CreateCity(Func<string,SpatialDrivingRoadPreset.SurfaceMesh,Material,Transform,Renderer> piece,bool staged)
        {
            var look=new System.Collections.Generic.Dictionary<SpatialCityScenery.Part,Material>();
            void Add(SpatialCityScenery.Part part,string surface,Color plain,Color? tint=null,float smooth=-1,float metallic=0)
            {
                var material=surface!=null?MapMaterial(surface,"Town "+part,plain,tint):MakeMaterial("Town "+part,plain);
                if(smooth>=0)foreach(string slot in new[]{"_Smoothness","_Glossiness"})if(material.HasProperty(slot))material.SetFloat(slot,smooth);
                if(metallic>0&&material.HasProperty("_Metallic"))material.SetFloat("_Metallic",metallic);
                mapMaterials.Add(material);look.Add(part,material);
            }
            var stone=new Color(.56f,.55f,.52f);
            Add(SpatialCityScenery.Part.Pavement,"Pavers",stone);Add(SpatialCityScenery.Part.Curb,"Concrete",stone,new Color(1.05f,1.04f,1.02f));Add(SpatialCityScenery.Part.Yard,"Concrete",stone,new Color(.62f,.62f,.62f));
            Add(SpatialCityScenery.Part.Grass,"Grass",new Color(.23f,.33f,.13f));Add(SpatialCityScenery.Part.Tactile,"Tactile",new Color(.72f,.54f,.13f));
            foreach(var part in new[]{SpatialCityScenery.Part.Office,SpatialCityScenery.Part.Brick,SpatialCityScenery.Part.Tile,SpatialCityScenery.Part.Glass,SpatialCityScenery.Part.Apartment})Add(part,part.ToString(),stone,part==SpatialCityScenery.Part.Office?new Color(.79f,.78f,.755f):part==SpatialCityScenery.Part.Apartment?new Color(.86f,.85f,.83f):(Color?)null);
            Add(SpatialCityScenery.Part.OfficeTwo,"Office",stone,new Color(.86f,.82f,.76f));Add(SpatialCityScenery.Part.BrickTwo,"Brick",stone,new Color(.78f,.86f,.95f));Add(SpatialCityScenery.Part.TileTwo,"Tile",stone,new Color(.84f,.73f,.61f));
            // A continuous pane behind the tower fins and lift, without the tiled office windows.
            Add(SpatialCityScenery.Part.TowerGlazing,null,new Color(.115f,.22f,.26f),null,.87f,.34f);Add(SpatialCityScenery.Part.LitGlass,null,new Color(.115f,.22f,.26f),null,.87f,.34f);windowMaterial=look[SpatialCityScenery.Part.LitGlass];
            Add(SpatialCityScenery.Part.GlassTwo,"Glass",stone,new Color(1.12f,1.06f,.98f));Add(SpatialCityScenery.Part.ApartmentTwo,"Apartment",stone,new Color(.97f,.93f,.86f));
            Add(SpatialCityScenery.Part.Wall,"Concrete",stone,new Color(.95f,.92f,.86f));Add(SpatialCityScenery.Part.Trim,"Concrete",new Color(.55f,.54f,.51f),new Color(1.12f,1.10f,1.05f));Add(SpatialCityScenery.Part.Dark,null,new Color(.10f,.105f,.11f),null,.45f);
            Add(SpatialCityScenery.Part.Shop,"Shop",new Color(.4f,.38f,.33f),new Color(.12f,.12f,.12f));Add(SpatialCityScenery.Part.Storefront,"Storefront",new Color(.4f,.4f,.4f),new Color(.90f,.90f,.89f));Add(SpatialCityScenery.Part.Letters,"Letters",new Color(.7f,.7f,.7f));Add(SpatialCityScenery.Part.WindowText,"WindowText",new Color(.7f,.7f,.7f));Add(SpatialCityScenery.Part.Sign,"Sign",new Color(.7f,.7f,.7f));Add(SpatialCityScenery.Part.Banner,"Banner",new Color(.7f,.7f,.7f));Add(SpatialCityScenery.Part.VenueSign,"VenueSign",new Color(.7f,.7f,.7f));
            Add(SpatialCityScenery.Part.Metal,null,new Color(.40f,.42f,.43f),null,.5f,.6f);Add(SpatialCityScenery.Part.Lamp,null,new Color(.9f,.88f,.8f));Add(SpatialCityScenery.Part.Bark,"Bark",new Color(.36f,.26f,.18f));Add(SpatialCityScenery.Part.Leaves,"Sprays",new Color(.17f,.34f,.14f));
            Add(SpatialCityScenery.Part.Awning,"Awning",new Color(.5f,.12f,.1f));Add(SpatialCityScenery.Part.SignalBox,null,new Color(.035f,.04f,.04f),null,.35f);
            Add(SpatialCityScenery.Part.RoofGreen,"Concrete",new Color(.13f,.33f,.22f),new Color(.24f,.56f,.38f));Add(SpatialCityScenery.Part.RoofTile,"Cladding",new Color(.17f,.19f,.22f),new Color(.22f,.25f,.30f));Add(SpatialCityScenery.Part.RoofRed,"Cladding",new Color(.40f,.17f,.12f),new Color(.52f,.22f,.15f));
            Add(SpatialCityScenery.Part.Sand,"Sand",new Color(.55f,.44f,.31f));Add(SpatialCityScenery.Part.Soil,"Sand",new Color(.17f,.13f,.10f),new Color(.36f,.32f,.29f));Add(SpatialCityScenery.Part.Water,null,new Color(.045f,.08f,.085f),null,.95f);Add(SpatialCityScenery.Part.Cable,null,new Color(.03f,.03f,.032f),null,.3f);
            Add(SpatialCityScenery.Part.RoadSign,"RoadSign",new Color(.6f,.6f,.6f));Add(SpatialCityScenery.Part.Panel,null,new Color(.44f,.57f,.58f),null,.7f);Add(SpatialCityScenery.Part.LineWhite,"Paint",stone,new Color(.86f,.87f,.86f),0,.08f);Add(SpatialCityScenery.Part.LineYellow,"Paint",stone,new Color(.90f,.66f,.14f),0,.08f);
            Add(SpatialCityScenery.Part.GuideSign,"GuideSign",new Color(.05f,.4f,.27f));Add(SpatialCityScenery.Part.CitySign,"CitySign",new Color(.2f,.2f,.2f));Add(SpatialCityScenery.Part.Lacquer,null,new Color(.27f,.062f,.042f),null,.35f);
            Add(SpatialCityScenery.Part.Ashlar,"Ashlar",stone,new Color(.74f,.735f,.72f));Add(SpatialCityScenery.Part.Giwa,"Giwa",new Color(.24f,.25f,.27f));Add(SpatialCityScenery.Part.Plaza,"Plaza",stone,new Color(.70f,.70f,.70f));Add(SpatialCityScenery.Part.Court,"Court",stone,new Color(.66f,.655f,.64f));Add(SpatialCityScenery.Part.Dancheong,"Dancheong",new Color(.22f,.36f,.28f));Add(SpatialCityScenery.Part.Boards,"Boards",new Color(.5f,.5f,.5f));
            Add(SpatialCityScenery.Part.Rooms,"Boards",new Color(.1f,.12f,.13f),new Color(.115f,.20f,.255f));Add(SpatialCityScenery.Part.Statue,"Concrete",stone,new Color(.90f,.885f,.84f));Add(SpatialCityScenery.Part.Bronze,null,new Color(.115f,.125f,.095f),null,.46f,.62f);Add(SpatialCityScenery.Part.Gold,null,new Color(.52f,.375f,.15f),null,.52f,.72f);
            Add(SpatialCityScenery.Part.Forest,"Forest",new Color(.13f,.20f,.09f));Add(SpatialCityScenery.Part.TreeLine,"TreeLine",new Color(.12f,.19f,.09f));
            Add(SpatialCityScenery.Part.Wear,"Wear",new Color(.3f,.3f,.3f));Add(SpatialCityScenery.Part.Cobbles,"Cobbles",stone);Add(SpatialCityScenery.Part.Gutter,"Gutter",new Color(.46f,.45f,.43f));Add(SpatialCityScenery.Part.Street,"Street",new Color(.45f,.42f,.40f));Add(SpatialCityScenery.Part.Red,null,new Color(.55f,.06f,.04f),null,.55f);Add(SpatialCityScenery.Part.Wood,"Wood",new Color(.50f,.34f,.21f));
            Add(SpatialCityScenery.Part.WallLongTile,"SeoulLongTile",stone);Add(SpatialCityScenery.Part.WallSquareTile,"SeoulSquareTile",stone);Add(SpatialCityScenery.Part.WallRedBrick,"SeoulRedBrick",stone);
            Add(SpatialCityScenery.Part.WallStucco,"SeoulStucco",stone,new Color(.60f,.58f,.54f));Add(SpatialCityScenery.Part.WallPlaster,"SeoulPlaster",stone,new Color(.86f,.85f,.83f));Add(SpatialCityScenery.Part.WallGranite,"SeoulGranite",stone,new Color(.86f,.86f,.86f));
            // The same walls in other colours.
            Add(SpatialCityScenery.Part.WallDarkBrick,"SeoulRedBrick",stone,new Color(.84f,.77f,.75f));Add(SpatialCityScenery.Part.WallBrownTile,"SeoulLongTile",stone,new Color(.62f,.46f,.36f));Add(SpatialCityScenery.Part.WallWhiteTile,"SeoulSquareTile",stone,new Color(.70f,.71f,.70f));
            // The land outside.
            Add(SpatialCityScenery.Part.Crop,"Grass",new Color(.24f,.42f,.12f),new Color(.80f,.98f,.62f));Add(SpatialCityScenery.Part.Ripe,"Grass",new Color(.55f,.46f,.17f),new Color(1.55f,1.18f,.66f));Add(SpatialCityScenery.Part.Sea,null,new Color(.028f,.062f,.072f),null,.90f);
            Add(SpatialCityScenery.Part.White,null,new Color(.78f,.79f,.80f),null,.55f);Add(SpatialCityScenery.Part.Orange,"Paint",new Color(.80f,.27f,.05f),new Color(.88f,.30f,.06f));Add(SpatialCityScenery.Part.Cladding,"Cladding",new Color(.66f,.67f,.68f),new Color(.80f,.81f,.82f));
            Add(SpatialCityScenery.Part.Blue,null,new Color(.05f,.16f,.42f),null,.4f);Add(SpatialCityScenery.Part.Clump,"LeafClump",new Color(.17f,.34f,.14f));
            var pane=Resources.Load<Shader>("VectorLabShopGlass");var panes=pane!=null&&pane.isSupported?new Material(pane){name="Town ShopGlass"}:null;
            if(panes!=null){mapMaterials.Add(panes);look.Add(SpatialCityScenery.Part.ShopGlass,panes);}
            var spray=Resources.Load<Shader>("VectorLabFountain");if(spray!=null&&spray.isSupported){var water=new Material(spray){name="Town Spray"};mapMaterials.Add(water);look.Add(SpatialCityScenery.Part.Spray,water);}
            var swCity=System.Diagnostics.Stopwatch.StartNew();
            double CityMark(){double ms=swCity.Elapsed.TotalMilliseconds;swCity.Restart();return ms;}
            var owned=new System.Collections.Generic.List<(Renderer Drawn,KeptTownPiece Piece)>();
            double matCityMs=CityMark(),waitMeshMs=0,uploadMeshMs=0,instMs=0;
            // The same town again, as after a reset, stands already: only its owner is new.
            if(townPieces==null||townPlan!=SpatialCity.Current)
            {
                ForgetTown();
                StreetThings.Preload();
                System.Collections.Generic.List<SpatialCityScenery.Piece> meshes=null;
                var making=townPreload??Beside(staged,()=>meshes=SpatialCityScenery.CreateMeshes());
                townPreload=null;
                while(!making.IsCompleted)yield return new Loading("Scenery",.4f,true);
                if(making is System.Threading.Tasks.Task<System.Collections.Generic.List<SpatialCityScenery.Piece>> typed)meshes=typed.GetAwaiter().GetResult();
                else making.GetAwaiter().GetResult();
                waitMeshMs=CityMark();
                var kept=new System.Collections.Generic.List<KeptTownPiece>(meshes.Count);
                var swSlice=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<meshes.Count;i++)
                {
                    if(staged&&swSlice.ElapsedMilliseconds>=20){yield return new Loading("Scenery",.55f+.2f*i/Math.Max(1,meshes.Count));swSlice.Restart();}
                    var p=meshes[i];meshes[i]=null;
                    if(p.Part==SpatialCityScenery.Part.ShopGlass&&panes==null||p.Part==SpatialCityScenery.Part.Wear&&!RenderMaterials.IsHdrp)continue;
                    var data=p.Mesh;var mesh=new Mesh{name="Town "+p.Part,indexFormat=data.Vertices.Length>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
                    if(p.Packed!=null){MapMesh.ApplyPacked(mesh,p.Packed);p.Packed=null;}
                    else MapMesh.Fill(mesh,data);
                    if(p.Shares==null||p.Shares.Count==0)mesh.UploadMeshData(true);
                    kept.Add(new KeptTownPiece{Part=p.Part,Mesh=mesh,Shares=p.Shares,Center=p.Center,Reach=p.Reach,Cast=p.Cast,Flat=p.Flat,House=p.House,Outer=p.Outer});
                }
                townPieces=kept;townPlan=SpatialCity.Current;
                uploadMeshMs=CityMark();
            }
            else townPreload=null;
            var swInst=System.Diagnostics.Stopwatch.StartNew();
            for(int pi=0;pi<townPieces.Count;pi++)
            {
                var p=townPieces[pi];
                if(p.Part==SpatialCityScenery.Part.Spray&&!look.ContainsKey(p.Part))continue;
                if(p.Part==SpatialCityScenery.Part.ShopGlass&&panes==null||p.Part==SpatialCityScenery.Part.Wear&&!RenderMaterials.IsHdrp)continue;
                if(staged&&swInst.ElapsedMilliseconds>=20){yield return new Loading("Scenery",.75f+.01f*pi/Math.Max(1,townPieces.Count));swInst.Restart();}
                var go=new GameObject("Town "+p.Part);go.transform.SetParent(roadObject.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=p.Mesh;var drawn=go.AddComponent<MeshRenderer>();drawn.sharedMaterial=p.Part==SpatialCityScenery.Part.Road?roadMaterial:look[p.Part];
                owned.Add((drawn,p));
                // Flat things and the far skyline cast nothing anybody could see.
                if(p.Flat)drawn.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                // Plain roofs are made like yards and cast nothing: the walls stop the light from inside as well, or it would fall through the house.
                else if(p.House)drawn.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            }
            instMs=CityMark();
            yield return new Loading("Life",.76f);
            swCity.Restart();
            if(staged)
            {
                var cvSteps=CityView.CreateStaged(cityLife,roadObject.transform,(name,color)=>MakeMaterial(name,color),DaytimeRenderer,look,v=>cityView=v);
                while(cvSteps.MoveNext())yield return new Loading("Life",.76f+.13f*cvSteps.Current);
            }
            else cityView=new CityView(cityLife,roadObject.transform,(name,color)=>MakeMaterial(name,color),DaytimeRenderer,look);
            double cvMs=CityMark();
            var swOwn=System.Diagnostics.Stopwatch.StartNew();
            for(int oi=0;oi<owned.Count;oi++)
            {
                var o=owned[oi];
                cityView.Own(o.Drawn,o.Piece.Shares);cityView.Limit(o.Drawn,o.Piece.Center,OuterLand.Here&&!o.Piece.Outer&&float.IsInfinity(o.Piece.Reach)?4000:o.Piece.Reach,o.Piece.Cast,o.Piece.House&&!o.Piece.Outer);
                if(staged&&swOwn.ElapsedMilliseconds>=20){yield return new Loading("Life",.89f+.03f*oi/Math.Max(1,owned.Count));swOwn.Restart();}
            }
            double ownMs=CityMark();
            Debug.Log(FormattableString.Invariant($"VECTOR LAB CREATECITY PROFILE | mat={matCityMs:F0}ms waitMesh={waitMeshMs:F0}ms uploadMesh={uploadMeshMs:F0}ms({townPieces.Count}) inst={instMs:F0}ms({owned.Count}) cityView={cvMs:F0}ms ownReg={ownMs:F0}ms"));
        }
        private void CreateMapLights(Color[] colors)
        {
            mapLights.Clear();mapLightFull.Clear();
            if(DaytimeRenderer==null)return;
            foreach(var lamp in SpatialRunwayScenery.FloodLights)
                mapLights.Add(DaytimeRenderer.CreateFloodLight(roadObject.transform,lamp.Position,lamp.Direction,true));
            foreach(var piece in SpatialRunwayScenery.Pieces)
                if(piece.Kind>=SpatialRunwayScenery.Part.WhiteLight&&piece.Kind<=SpatialRunwayScenery.Part.RedLight)
                    mapLights.Add(DaytimeRenderer.CreateMarkerLight(roadObject.transform,(piece.Min+piece.Max)*.5f+Vector3.up*.5f,colors[(int)piece.Kind]));
            ShowMapLights();
        }
        // As many real cars around the player as this computer can work out beside everything else.
        private static int TownBodies=>Mathf.Clamp(SystemInfo.processorCount/2-3,1,6);
        private float HeadlightGlow=>!HeadlightsOn?0:1.45f*(controls.Shining==CarControls.Beam.High?1.5f:1);
        private void SetHeadlights(bool on)
        {
            if(DaytimeRenderer==null)return;
            controls.Lamps=!on?CarControls.Beam.Off:controls.Lamps==CarControls.Beam.Off?CarControls.Beam.Low:controls.Lamps;
            // Left and right, first the two near lights and then the far beams.
            for(int i=0;i<4;i++)
            {
                if(on)NeedHeadlight(i);
                if(headlights[i]!=null)headlights[i].enabled=on;
            }
        }
        private void NeedHeadlight(int i)
        {if(headlights[i]==null)headlights[i]=DaytimeRenderer.CreateHeadlight(transform,i%2==0?"Left headlight":"Right headlight",i>=2);}
        // Material groups of the source sedan.
        private const int TailLampPanel=5,HeadLampPanel=6;
        private Material windowMaterial;
        private float TailGlow=>lastBrake>.02f||powertrain.BrakeTorque>1?RenderMaterials.BrakeLamp:HeadlightsOn?RenderMaterials.RunningLamp:0;
        // What the lamps of this picture were given. The next tick, begun beside the drawing, may already want something else.
        private float tailShown;
        private void UpdateLamps()
        {
            tailShown=TailGlow;carView?.Lamps(tailShown,HeadlightGlow,lampWorks);carView?.Backlight(HeadlightsOn?1:0);
            if(sedanMaterials!=null&&sedanMaterials.Length>HeadLampPanel)
            {
                float tail=tailShown*Mathf.Max(lampWorks[2],lampWorks[3]);
                RenderMaterials.SetGlow(sedanMaterials[TailLampPanel],RenderMaterials.RearLamp(tail));
                float head=HeadlightGlow*(lampWorks[0]+lampWorks[1])*.5f;
                RenderMaterials.SetGlow(sedanMaterials[HeadLampPanel],new Color(head,head*.95f,head*.86f));
            }
            RenderMaterials.SetGlow(windowMaterial,WindowGlow);
        }
        private void PlaceHeadlights(Vector3 center,Vector3 heading)
        {
            if(DaytimeRenderer==null||spatialSession==null)return;
            Vector3 up=Vector3.up,forward=heading;
            try{var pose=spatialSession.Rig.Attitude();up=pose.Up;forward=pose.Forward;}catch(ArgumentException){}
            // The lamps stay broken until the car is built anew.
            if(headlightDamage?.Model!=model)headlightDamage=new HeadlightDamage(model);
            headlightDamage.Follow(solver.Position,DrivingCenter,up,forward);
            float tail=TailGlow/RenderMaterials.BrakeLamp;
            var right=Vector3.Cross(up,forward).normalized;
            for(int i=0;i<2;i++)
            {
                if(tail>0&&tailLights[i]==null)tailLights[i]=DaytimeRenderer.CreateTailLight(transform);
                if(tailLights[i]==null)continue;
                tailLights[i].enabled=tail*lampWorks[2+i]>0;DaytimeRenderer.SetTailLight(tailLights[i],tail*lampWorks[2+i]);
                tailLights[i].transform.localPosition=center-forward*2.5f+up*.45f+right*(i==0?-.7f:.7f);
                tailLights[i].transform.localRotation=Quaternion.LookRotation(-forward-up*.1f,up);
            }
            for(int i=0;i<4;i++)
            {
                if(HeadlightsOn)NeedHeadlight(i);
                if(headlights[i]==null)continue;
                bool high=controls.Shining==CarControls.Beam.High;if(i>=2)DaytimeRenderer.SetBeam(headlights[i],high);
                headlights[i].enabled=HeadlightsOn&&!headlightDamage.Broken(i%2)&&lampWorks[i%2]>.5f;
                headlights[i].transform.localPosition=center+forward*headlightDamage.Reach(i%2)+up*HeadlightDamage.Up+right*(i%2==0?-HeadlightDamage.Side:HeadlightDamage.Side);
                headlights[i].transform.localRotation=Quaternion.LookRotation(forward-up*(i<2?.13f:high?.012f:.038f),up);
            }
        }
        private void OnDestroy(){carWorker?.Dispose();carWorker=null;peopleWorker?.Dispose();peopleWorker=null;ForgetTown();radio.Dispose();ReleaseTv();CloseEyes();ReleaseMenu();if(!menuCheck&&wallet!=null)SaveCareer();ReleaseFootSounds();ReleaseDispatch();ReleasePhone();DaytimeRenderer?.Release();}
        private void LateUpdate()
        {
            FrameMarkers.Took("update");VideoMemory.Spare();MemoryPace.Step(drivingMode&&running&&!failed&&!BuildingScene&&Time.timeScale>0&&(menu==null||!menu.Open),Mathf.Abs(DrivingForwardSpeed)+(OnFoot?1:0),Time.unscaledDeltaTime);
            if(!drivingMode||BuildingScene)return;
            StepSky();
            // Fractional alpha can change even on a frame with zero ticks.
            // Only one interpolated mesh upload per normal spatial frame.
            bool blend=running&&spatialSnapshots!=null&&spatialSnapshots.HasPair;
            if((spatialRenderDirty||blend)&&solver!=null&&!failed)
            {
                try{Refresh(blend);}
                catch(Exception e){StopOnError(e);return;}
            }
            FrameMarkers.Took("mesh");UpdateDrivingAudio();FrameMarkers.Took("audio");
            ShelterFromRain();DrivingEffectsSlot.Current?.Draw(SkyWhite,RainSeen,drivingCamera);
            carView?.Glass(DrivingEffectsSlot.Current,TimeOfDay);LightGlass();WorkControls();
            if(solver==null)return;
            var center=spatialPoseInterpolated?spatialSnapshots.Center(spatialRenderAlpha):DrivingCenter;
            var heading=spatialPoseInterpolated?spatialSnapshots.Heading(spatialRenderAlpha):DriveForward();
            PlaceHeadlights(center,heading);UpdateLamps();
            FrameMarkers.Took("effects");using(TownDrawMark.Auto())cityView?.Draw(spatialPoseInterpolated?spatialRenderAlpha:1,drivingCamera!=null?transform.InverseTransformPoint(drivingCamera.transform.position):center,skyLook,Time.timeScale>0&&running?Time.deltaTime:0,weather.Rain);
            if(drivingCamera==null)return;
            FrameMarkers.Took("town drawn");TownHorns();UpdateGuide(running?Mathf.Min(Time.unscaledDeltaTime,.1f):0);WishGuide();
            DrawFootFigures();meadowGrass?.Follow(FootPlace(center),cameraSnap&&!OnFoot);
            FrameMarkers.Took("guide");filmWho?.Invoke();
            if(cityFixed){drivingCamera.transform.position=transform.TransformPoint(cityEye);drivingCamera.transform.LookAt(transform.TransformPoint(cityAim));drivingCamera.fieldOfView=60;return;}
            if(MenuCamera(center,heading)){LeaveSeat();return;}
            if(PlaceFootCamera()){carView?.Mirrors(drivingCamera,false,false,false,null,null,0);return;}
            float speed=spatialPoseInterpolated?spatialSnapshots.Speed(spatialRenderAlpha):DrivingForwardSpeed;
            if(DriverCamera(speed)){BlendView();return;}
            // Round the car a little later than it turns, and towards where it slides to.
            if(cameraMode!=RefinedDrivingHandling.CameraMode.Overhead)
            {
                float share=spatialPoseInterpolated?spatialRenderAlpha:1;
                heading=Quaternion.AngleAxis(cameraSwing.At(share)+(gameSettings==null||gameSettings.SlideView?cameraLead.At(share):0),Vector3.up)*heading;
            }
            var pose=RefinedDrivingHandling.CameraTarget(center,heading,speed,cameraMode);
            float calm=RefinedDrivingHandling.CameraTarget(center,heading,0,cameraMode).Fov;
            pose=new RefinedDrivingHandling.CameraPose(pose.Position,pose.Look,calm+(pose.Fov-calm)*(gameSettings?.SpeedView??1));
            var activeRoad=spatialSession?.Road;
            pose=RefinedDrivingHandling.ConstrainCamera(pose,activeRoad);
            // Always as far from the car: along the road nothing trails behind it or catches up.
            if(cameraSnap)cameraFree=0;
            cameraSnap=false;cameraOrbit.Step(Time.unscaledDeltaTime,speed);drivingCamera.fieldOfView=pose.Fov;
            var view=cameraOrbit.Apply(pose,center);
            // Turning can cross terrain even if both target poses are valid.
            if(activeRoad!=null)view=RefinedDrivingHandling.ConstrainCamera(view,activeRoad);
            view=MoveView(view,center,heading);
            // Houses stop the camera, so that no wall comes between it and the car.
            if(cityLife!=null)
            {
                var head=center+Vector3.up*.9f;float free=Mathf.Min(SpatialCityScenery.Sight(head,view.Position),SpatialCityParking.Sight(head,view.Position,.2f));
                // In at once, out again gently when the wall is past.
                cameraFree=free<cameraFree||cameraFree<=0?free:Mathf.Min(free,cameraFree+Mathf.Min(Time.unscaledDeltaTime,.05f)*1.5f);free=cameraFree;
                // What it looks at comes nearer by the same measure, so the car keeps its place in the picture.
                // Keep camera outside the opaque car body shell (>= 0.32) so orbiting backward never clips inside the cabin and flashes black.
                if(free<1){free=Mathf.Max(.32f,free);view=new RefinedDrivingHandling.CameraPose(head+(view.Position-head)*free,head+(view.Look-head)*free,view.Fov);}
            }
            var prevForward=drivingCamera.transform.forward;
            var eye=transform.TransformPoint(view.Position);var aim=transform.TransformPoint(view.Look);
            drivingCamera.transform.position=eye;
            if((aim-eye).sqrMagnitude>1e-6f)drivingCamera.transform.LookAt(aim);
            var shake=ShakeNow(true);drivingCamera.transform.position+=drivingCamera.transform.rotation*shake.Shift;drivingCamera.transform.rotation*=Quaternion.Euler(shake.Turn);BlendView();
            if(Vector3.Dot(prevForward,drivingCamera.transform.forward)<.85f)GraphicsRenderer?.ResetHistory(drivingCamera);
        }
        private CameraShake.Pose ShakeNow(bool behind)
        {
            float share=spatialPoseInterpolated?spatialRenderAlpha:1,strength=gameSettings?.CameraShake??1;var p=behind?cameraShake.Behind(share,strength):cameraShake.At(share,strength);shakeMost=Mathf.Max(shakeMost,p.Shift.magnitude);return p;
        }
        // Real frames of an ordinary drive, without the display's limit.
        // The car follows the meadow road, or goes straight elsewhere.
        private System.Collections.IEnumerator MeasureFrames(float seconds)
        {
            int vsync=QualitySettings.vSyncCount;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            var frames=new System.Collections.Generic.List<float>();double physics=0,mesh=0,gpu=0;float time=0,top=0;int gpuFrames=0;
            scriptedDrive=true;scriptedBrake=0;scriptedReverse=0;
            var arguments=Environment.GetCommandLineArgs();int wave=Array.IndexOf(arguments,"-vector-sound-wav");
            if(wave>=0&&wave+1<arguments.Length)
            {
                var ears=UnityEngine.Object.FindFirstObjectByType<AudioListener>();if(ears==null)throw new InvalidOperationException("No listener to record");
                soundRecorder=ears.gameObject.AddComponent<DrivingSoundRecorder>();soundRecorder.Begin(seconds+2);drivingAudio?.Cost();
            }
            yield return null;
            int pauses=0,collections=GC.CollectionCount(0);int firstCollections=collections;long heap=GC.GetTotalMemory(false);double allocated=0;var slow=new System.Text.StringBuilder();int slowCount=0;
            // The game thread's own time tells our work from waiting on the display or other programs.
            var watch=new System.Diagnostics.Stopwatch();double updateMs=0;var markers=FrameMarkers.FromCommandLine();
            while(time<seconds&&!failed&&!outsideTrack)
            {
                // Losing window focus pauses the game.
                if(!running){pauses++;RunPreview();}
                // A recording also wants high revs and a hard stop at the end.
                bool full=soundRecorder!=null&&RunwayActive;
                scriptedThrottle=full?(time<seconds-3?1:0):DrivingForwardSpeed<14?1:0;scriptedBrake=full&&time>=seconds-2.5f?1:0;
                if(MeadowActive)
                {
                    float ahead=(float)SpatialMeadow.RoadX(DrivingCenter.z+8,out _)-DrivingCenter.x;
                    scriptedSteer=Mathf.Clamp(6*(Mathf.Atan2(ahead,8)-Mathf.Atan2(DrivingHeading.x,DrivingHeading.z)),-1,1);
                }
                if(CircuitActive)FollowCircuit(40);
                if(CityActive)
                {
                    // Along the avenue in the own lane, behind whoever is ahead and stopping at red.
                    scriptedSteer=Mathf.Clamp(6*(Mathf.Atan2(KerbAim(time)-DrivingCenter.x,10)-Mathf.Atan2(DrivingHeading.x,DrivingHeading.z)),-1,1);
                    float room=cityLife.RoomAhead(),pace=Mathf.Min(13,Mathf.Sqrt(Mathf.Max(0,2*3*(room-2))));
                    scriptedThrottle=DrivingForwardSpeed<pace-.5f?.6f:0;scriptedBrake=DrivingForwardSpeed>pace+1?.45f:room<2.5f?.4f:0;
                }
                double ticks=framePhysicsMs;watch.Restart();yield return new WaitForEndOfFrame();updateMs=watch.Elapsed.TotalMilliseconds;
                yield return null;
                float dt=Time.unscaledDeltaTime;time+=dt;CompareAhead(time,dt*1000);
                int now=GC.CollectionCount(0);
                if(dt>.015f&&slowCount<8||dt>.04f&&slowCount<30)
                {
                    slowCount++;
                    slow.Append(FormattableString.Invariant($" [{time:F2} s: {dt*1000:F1} ms, script and render submit {updateMs:F1}, physics {ticks:F1}, mesh {lastRefreshMs:F1}, GC {now-collections}, focus {Application.isFocused}]"));
                }
                markers?.Frame();collections=now;{long held=GC.GetTotalMemory(false);if(held>heap)allocated+=held-heap;heap=held;}frames.Add(dt*1000);if(gpuMs>0){gpu+=gpuMs;gpuFrames++;}physics+=framePhysicsMs;mesh+=lastRefreshMs;top=Mathf.Max(top,DrivingForwardSpeed);
            }
            scriptedThrottle=scriptedSteer=scriptedBrake=0;QualitySettings.vSyncCount=vsync;
            if(soundRecorder!=null){try{SaveSound(arguments[wave+1]);}finally{Destroy(soundRecorder);soundRecorder=null;}}
            if(aheadCompare)Debug.Log(AheadReport());Debug.Log("VECTOR LAB MEMORY PACE | "+MemoryPace.Report());if(markers!=null){Debug.Log(markers.Report());markers.Dispose();}if(GraphicsMemory.Wanted)Debug.Log(GraphicsMemory.Report());
            if(frames.Count==0)yield break;
            float P(float part)=>frames[Mathf.Min(frames.Count-1,(int)(frames.Count*part))];
            frames.Sort();
            Debug.Log(FormattableString.Invariant($"VECTOR LAB FRAMES | {(CityActive?"city":CircuitActive?"circuit":MeadowActive?"meadow":RunwayActive?"runway":"other")} {TimeOfDay} | {time:F1} s, {frames.Count} frames, {pauses} pauses, shake {shakeMost*1000:F0} mm, top {top:F1} m/s, end {DrivingCenter} | frame ms mean {time*1000/frames.Count:F2} p50 {P(.5f):F2} p95 {P(.95f):F2} p99 {P(.99f):F2} max {frames[frames.Count-1]:F2} | physics {physics/frames.Count:F2} mesh {mesh/frames.Count:F2} gpu {gpu/Math.Max(1,gpuFrames):F2} alloc KB {allocated/1024/frames.Count:F2} collections {collections-firstCollections} | {gameSettings.Graphics}, scale {(gameSettings.Picture.AutoScale?autoScale.Scale:gameSettings.Picture.Scale):F2}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}, {SystemInfo.processorCount} threads, {Screen.width}x{Screen.height} | slow frames{slow}"));
        }
        // What a crash costs afterwards, in the town: standing before it, during it, standing after it, and driving on.
        //   -vector-render-city 1 [-vector-render-seoul] -vector-crash-frames <m/s> <crashes> [-vector-markers]
        private System.Collections.IEnumerator CrashFrames(float speed,int crashes)
        {
            int vsync=QualitySettings.vSyncCount;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;scriptedDrive=true;yield return null;
            System.Collections.IEnumerator Part(string name,float seconds,float gas,float back,float brake)
            {
                var frames=new System.Collections.Generic.List<float>();double physics=0,mesh=0,gpu=0,town=0;int gpuFrames=0,ticks=0,from=allTicks,longFrames=0;float time=0;var markers=FrameMarkers.FromCommandLine();
                scriptedThrottle=gas;scriptedReverse=back;scriptedBrake=brake;double own=carTicksMs,waits=cityLife.BodiesWaitedMs,rigs=0,slowest=0;
                while(time<seconds&&!failed)
                {
                    if(!running)RunPreview();yield return null;float dt=Time.unscaledDeltaTime;time+=dt;frames.Add(dt*1000);physics+=framePhysicsMs;mesh+=lastRefreshMs;town+=lastStepMs;double worst=0;foreach(var rig in cityLife.Bodies){rigs+=rig.StepMs;worst=Math.Max(worst,rig.StepMs);}slowest+=worst;
                    if(dt>.06f&&frames.Count>1&&time>.3f&&longFrames++<12)Debug.Log(FormattableString.Invariant($"VECTOR LAB CRASH FRAMES | long frame {dt*1000:F0} ms at {time:F2} s of {name}: physics {framePhysicsMs:F1}, body {lastRefreshMs:F1}, collections {GC.CollectionCount(0)}"));if(gpuMs>0){gpu+=gpuMs;gpuFrames++;}markers?.Frame();
                }
                ticks=allTicks-from;frames.Sort();int n=Math.Max(1,frames.Count);float P(float part)=>frames.Count==0?0:frames[Mathf.Min(frames.Count-1,(int)(frames.Count*part))];
                Debug.Log(FormattableString.Invariant($"VECTOR LAB CRASH FRAMES | {name} | {n} frames, ms mean {time*1000/n:F2} p50 {P(.5f):F2} p95 {P(.95f):F2} p99 {P(.99f):F2} longest {P(1):F1} | gpu {gpu/Math.Max(1,gpuFrames):F2} physics a frame {physics/n:F2}, last tick {town/n:F2}, waited {aheadWaited/Math.Max(1,ticks):F2}; a tick: own car {(carTicksMs-own)/Math.Max(1,ticks):F2}, waiting for the others {(cityLife.BodiesWaitedMs-waits)/Math.Max(1,ticks):F2}, slowest other {slowest/n:F2}, all others {rigs/n:F2}, now{Bodies()} | body {mesh/n:F2} | {ticks} ticks, speed {DrivingForwardSpeed:F1} | topology {solver.TopologyRevision}, contacts {solver.BoxContactImpulseCount}, loose cars {cityLife?.Cars.FindAll(c=>c.Loose).Count}"));
                aheadWaited=0;if(markers!=null){Debug.Log(markers.Report());markers.Dispose();}
            }
            void Push(float to)
            {
                long touched=solver.BoxContactImpulseCount;
                while(DrivingForwardSpeed<to&&!failed)
                {
                    var push=DriveForward()*Mathf.Min(.25f,to-DrivingForwardSpeed);PausePreview();
                    for(int i=0;i<model.NodeCount;i++)solver.ApplyImpulse(i,push*model.Node(i).Mass);for(int i=0;i<4;i++)spatialSession.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,push*RefinedSpatialSuspension.WheelMass);
                    StepDrivingForSmoke(true,false,false,0,null,null);if(solver.BoxContactImpulseCount>touched&&DrivingForwardSpeed<to*.5f)break;
                }
            }
            string Bodies(){string t="";foreach(var rig in cityLife.Bodies)t+=FormattableString.Invariant($" {rig.StepMs:F1}{(rig.Car.Parked?"p":rig.Car.Loose?"l":"")}{(rig.Bent?"b":"")}{(rig.Velocity.magnitude>.05f?"m":"")}");return t;}
            yield return Part("warm",2,0,0,1);
            // No crash at all: straight on at that speed, and the picture is taken on the way.
            if(crashes==0)
            {
                foreach(var car in new System.Collections.Generic.List<CityLife.Car>(cityLife.Cars))if(!car.Parked){var off=new Vector3((float)car.Body.Position.X,0,(float)car.Body.Position.Z)-DrivingCenter;off.y=0;if(off.magnitude<140&&Vector3.Angle(off,DriveForward())<12&&car.Rig==null)car.Body.Speed=0;}
                Push(speed);RunPreview();yield return Part("driving",1.6f,.35f,0,0);QualitySettings.vSyncCount=vsync;yield break;
            }
            yield return Part("standing before",5,0,0,1);
            for(int k=1;k<=crashes&&!failed;k++)
            {
                var ahead=DriveForward();ahead.y=0;ahead=ahead.normalized;int struck=0,skip=k;while(struck<cityLife.Cars.Count-1&&(cityLife.Cars[struck].Kind!=CityLife.Kind.Saloon||--skip>0))struck++;
                var at=DrivingCenter+ahead*18;cityLife.Stand(struck,at.x+.4,at.z,Math.Atan2(ahead.z,ahead.x)+.35);
                // Pushed to that speed the short way, too gently each tick for the glass to take it for a knock.
                Push(speed);
                RunPreview();
                yield return Part("crash "+k,2.5f,.3f,0,0);yield return Part("standing just after "+k,4,0,0,1);yield return Part("standing later "+k,5,0,0,1);yield return Part("backing off "+k,4,0,.7f,0);yield return Part("driving on "+k,4,.6f,0,0);yield return Part("standing again "+k,4,0,0,1);
            }
            scriptedThrottle=scriptedReverse=scriptedBrake=0;QualitySettings.vSyncCount=vsync;
        }
        // Pictures of a frontal crash from the side, a fixed number of ticks
        // apart, to see how the car folds and whether it keeps its shape.
        private System.Collections.IEnumerator CrashFilm(string prefix,float speed)
        {
            spatialMap=SpatialMap.CrashArea;showDrivingHud=false;ResetPreview();PausePreview();
            var camera=drivingCamera;drivingCamera=null;float before=0;int ticks=0;
            // The run up is too short for high speeds. A push helps, too gentle
            // each tick for the glass to take it for a knock.
            while(ticks++<240&&DrivingForwardSpeed<speed)
            {
                var push=DriveForward()*Mathf.Min(.25f,speed-DrivingForwardSpeed);
                for(int i=0;i<model.NodeCount;i++)solver.ApplyImpulse(i,push*model.Node(i).Mass);
                for(int i=0;i<4;i++)spatialSession.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,push*RefinedSpatialSuspension.WheelMass);
                StepDrivingForSmoke(true,false,false,0,null,null);
            }
            while(ticks++<2400&&before-DrivingForwardSpeed<.4f)
            {before=DrivingForwardSpeed;StepDrivingForSmoke(before<speed,false,false,0,null,null);}
            var center=transform.TransformPoint(DrivingCenter);
            // From the near side of the wall, which would hide the front.
            camera.transform.position=center+new Vector3(4.6f,1.7f,.9f);camera.transform.LookAt(center+new Vector3(0,.1f,1.1f));camera.fieldOfView=50;
            Debug.Log(FormattableString.Invariant($"VECTOR LAB CRASH FILM | hit at {before:F1} m/s, tick {ticks}"));
            int now=0;Refresh();
            for(int i=0;i<120;i++)yield return null;
            // The last picture shows the front after backing away from the wall.
            foreach(int tick in new[]{0,3,6,9,12,18,24,36,60,120,480})
            {
                bool back=tick==480;
                for(;now<tick;now++)StepDrivingForSmoke(false,back,false,0,null,null);
                if(back)
                {
                    center=transform.TransformPoint(DrivingCenter);
                    camera.transform.position=center+new Vector3(3.2f,1.7f,4.4f);camera.transform.LookAt(center+new Vector3(0,0,.8f));
                }
                Refresh();for(int i=0;i<4;i++)yield return null;
                yield return new WaitForEndOfFrame();
                var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);frame.Apply();
                RenderCapture.Save(frame,prefix+"-"+tick.ToString("000")+".png");Destroy(frame);
            }
            drivingCamera=camera;Application.Quit(0);
        }
        private System.Collections.IEnumerator RenderCheck()
        {
            var args=Environment.GetCommandLineArgs();
            int film=Array.IndexOf(args,"-vector-render-crash-film");
            if(film>=0)
            {
                Application.runInBackground=true;yield return null;
                yield return CrashFilm(args[film+1],float.Parse(args[film+2],System.Globalization.CultureInfo.InvariantCulture));yield break;
            }
            int effects=Array.IndexOf(args,"-vector-render-effects");
            if(effects>=0)
            {
                Application.runInBackground=true;yield return null;showDrivingHud=false;var view=drivingCamera;
                yield return DrivingEffectsSlot.Current.Film(args[effects+1],view,this,name=>
                {
                    if(Enum.TryParse(name,out SpatialDaytime.Time light)){SetTimeOfDay(light);return;}
                    spatialMap=(SpatialMap)Enum.Parse(typeof(SpatialMap),name);spatialAbs=spatialTcs=false;
                    drivingCamera=view;ResetPreview();PausePreview();drivingCamera=null;
                });
                yield break;
            }
            // Without focus the player pauses and the frame never comes.
            Application.runInBackground=true;
            LabFromCommandLine(args);
            int tour=Array.IndexOf(args,"-vector-render-tour");
            if(tour>=0){yield return null;yield return Tour(args[tour+1],tour+2<args.Length&&args[tour+2][0]!='-'?args[tour+2]:null);yield break;}
            int index=Array.IndexOf(args,"-vector-render-png");
            string path=index+1<args.Length?args[index+1]:null;
            if(Array.IndexOf(args,"-vector-render-runway")>=0)
            {
                spatialMap=SpatialMap.Runway;ResetPreview();PausePreview();
                for(int i=0;i<1500;i++)StepDrivingForSmoke(true,false,false,0,null,null);
                cameraSnap=true;RunPreview();
            }
            // Just after the start, with the airport buildings ahead.
            if(Array.IndexOf(args,"-vector-render-airport")>=0)
            {
                spatialMap=SpatialMap.Runway;showDrivingHud=false;ResetPreview();PausePreview();
                for(int i=0;i<300;i++)StepDrivingForSmoke(true,false,false,0,null,null);
                cameraSnap=true;RunPreview();
            }
            if(Array.IndexOf(args,"-vector-render-meadow")>=0)
            {spatialMap=SpatialMap.Meadow;showDrivingHud=false;ResetPreview();}
            if(Array.IndexOf(args,"-vector-render-crash-area")>=0)
            {spatialMap=SpatialMap.CrashArea;showDrivingHud=false;ResetPreview();}
            CircuitFromCommandLine(args);
            int town=Array.IndexOf(args,"-vector-render-city");
            if(town>=0)
            {
                spatialMap=Array.IndexOf(args,"-vector-render-seoul")>=0?SpatialMap.Seoul:SpatialMap.City;showDrivingHud=false;ResetPreview();
                // Some time passes before the picture: -vector-render-city <seconds> [x y z, looking at x y z]
                float Number(int i)=>float.Parse(args[town+i],System.Globalization.CultureInfo.InvariantCulture);
                PausePreview();bool said(int i)=>town+i<args.Length&&float.TryParse(args[town+i],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out _);
                float wait=said(1)?Number(1):0;for(int i=0;i<wait*120;i++)StepDrivingForSmoke(false,false,false,0,null,null);
                if(Array.IndexOf(args,"-vector-render-city-crash")>=0)
                {
                    int struck=0;while(struck<cityLife.Cars.Count-1&&cityLife.Cars[struck].Kind!=CityLife.Kind.Saloon)struck++;
                    cityLife.Stand(struck,DrivingCenter.x+.5,DrivingCenter.z+32,Math.PI*.5+.35);
                    for(int i=0;i<900&&cityLife.Knocks==0;i++)StepDrivingForSmoke(DrivingForwardSpeed<15,false,false,0,null,null);
                    for(int i=0;i<240;i++)StepDrivingForSmoke(false,false,true,0,null,null);
                    var spot=cityLife.Cars[struck].Body.Position;Refresh();cameraSnap=true;RunPreview();
                    cityEye=new Vector3((float)spot.X-5,2.3f,(float)spot.Z-6.5f);cityAim=new Vector3((float)spot.X,.5f,(float)spot.Z-2.4f);cityFixed=true;
                }
                // Somebody falling over and getting up again, all stages side by side.
                bool falls=Array.IndexOf(args,"-vector-render-city-fall")>=0;
                if(falls)
                {
                    for(int i=0;i<8;i++)
                    {
                        var p=cityLife.People[i];p.Position=p.Before=new Game.Traffic.TrafficVector(-6+i*1.5,52);p.Heading=p.HeadingBefore=Math.PI*.5;p.Velocity=default;
                        p.Doing=i<4?CityLife.Doing.Down:CityLife.Doing.Rise;p.Lying=i<4?(i+1)/4.0:1-(i-3)/5.0;
                    }
                    Refresh();
                }
                // The poles around a point pushed over, as they are so many seconds later: x z seconds
                int poles=Array.IndexOf(args,"-vector-render-city-poles");
                if(poles>=0)
                {
                    float At(int i)=>float.Parse(args[poles+i],System.Globalization.CultureInfo.InvariantCulture);
                    var stands=SpatialCityScenery.Stands;for(int i=0;i<stands.Count;i++)
                    {
                        var foot=stands[i].Foot;if((foot-new Vector3(At(1),foot.y,At(2))).magnitude<14)cityLife.Poles.Break(i,new Vector3(i%2==0?-300:120,0,i%3==0?-400:260),spatialSession.ObstacleField);
                    }
                    for(int i=0;i<At(3)*120;i++)StepDrivingForSmoke(false,false,true,0,null,null);
                    Refresh();falls=true;
                }
                // Drives into one pole and brakes, seen so many seconds after the blow: number speed seconds
                int ram=Array.IndexOf(args,"-vector-render-city-ram");
                if(ram>=0)
                {
                    float At(int i)=>float.Parse(args[ram+i],System.Globalization.CultureInfo.InvariantCulture);
                    int number=(int)At(1);var foot=SpatialCityScenery.Stands[number].Foot;var gate=new Vector3(foot.x-Mathf.Sign(foot.x)*3.5f,0,foot.z-34);
                    for(int i=0;i<120*40&&!cityLife.Poles.IsBroken(number);i++)
                    {
                        var to=(gate-DrivingCenter).z>1?gate-DrivingCenter:foot-DrivingCenter;var h=spatialSession.Heading;to.y=h.y=0;
                        StepDrivingForSmoke(DrivingForwardSpeed<At(2),false,false,Mathf.Clamp(Vector3.SignedAngle(h,to,Vector3.up)*Mathf.Deg2Rad*2.2f,-1,1),null,null);
                    }
                    for(int i=0;i<At(3)*120;i++)StepDrivingForSmoke(false,false,true,0,null,null);
                    Refresh();cameraSnap=true;falls=true;
                    cityEye=new Vector3(foot.x-Mathf.Sign(foot.x)*7.5f,2.2f,foot.z-5);cityAim=new Vector3(foot.x,1,foot.z+2.5f);cityFixed=true;
                }
                cameraSnap=true;if(!falls)RunPreview();
                // A whole visit to the petrol station, with pictures into a folder.
                int visit=Array.IndexOf(args,"-vector-render-city-fuel");if(visit>=0)yield return FuelCheck(args[visit+1]);
                visit=Array.IndexOf(args,"-vector-render-city-places");if(visit>=0)yield return PlacesCheck(args[visit+1]);
                visit=Array.IndexOf(args,"-vector-render-city-venues");if(visit>=0)yield return VenuesCheck(args[visit+1],args[visit+2]);
                visit=Array.IndexOf(args,"-vector-render-city-people");if(visit>=0)yield return PeopleCheck(args[visit+1],args[visit+2],visit+3<args.Length&&double.TryParse(args[visit+3],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out double at)?at:15);
                visit=Array.IndexOf(args,"-vector-render-city-drivers");if(visit>=0)yield return DriversCheck(args[visit+1]);
                visit=Array.IndexOf(args,"-vector-render-city-phone");if(visit>=0){soundMuted=true;AudioListener.volume=0;QualitySettings.vSyncCount=0;menuCheck=true;motion.Still=false;RunPreview();yield return PhoneCheck(args[visit+1]);if(menuCheckError!=null)Debug.LogError("VECTOR LAB PHONE CHECK FAIL | "+menuCheckError);Application.Quit(failed||menuCheckError!=null?1:0);yield break;}
                if(said(1)&&said(2)&&said(7))
                {cityEye=new Vector3(Number(2),Number(3),Number(4));cityAim=new Vector3(Number(5),Number(6),Number(7));cityFixed=true;}
            }
            SkyFromCommandLine(args);
            ControlsFromCommandLine(args);FootFromCommandLine(args);
            if(Array.IndexOf(args,"-vector-render-brake")>=0){scriptedDrive=true;scriptedBrake=1;}
            // Let the vehicle settle and the pipeline build sky, exposure and shadow history.
            for(int i=0;i<180;i++)yield return null;
            int skies=Array.IndexOf(args,"-vector-render-sky");if(skies>=0){yield return SkySeries(args,skies);yield break;}
            int compare=Array.IndexOf(args,"-vector-render-compare");if(compare>=0){yield return CompareWeather(args[compare+1]);yield break;}
            int frames=Array.IndexOf(args,"-vector-render-frames");
            int knocks=Array.IndexOf(args,"-vector-crash-frames");
            if(knocks>=0)yield return CrashFrames(float.Parse(args[knocks+1],System.Globalization.CultureInfo.InvariantCulture),int.Parse(args[knocks+2]));
            if(frames>=0)yield return MeasureFrames(float.Parse(args[frames+1],System.Globalization.CultureInfo.InvariantCulture));
            yield return new WaitForEndOfFrame();
            Texture2D frame=null;
            try
            {
                if(string.IsNullOrEmpty(path))throw new InvalidOperationException("Missing -vector-render-png path");
                if(!Initialized)throw new InvalidOperationException("Driving scene did not initialize");
                // Back buffer read at end of frame: what the player actually displayed.
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);frame.Apply();
                var result=RenderCapture.Save(frame,path);
                if(RenderMaterials.IsHdrp&&Mathf.Abs(TailLampMaterial.GetColor("_EmissiveColor").r-tailShown)>.01f)
                    throw new InvalidOperationException("Tail lamp material does not glow");
                string pipeline=RenderMaterials.IsHdrp?"HDRP":RenderMaterials.IsUrp?"URP":"Built-in";
                string summary=FormattableString.Invariant($"{path} | {frame.width}x{frame.height} | luminance {result.MeanLuminance:F1} | scene {result.SceneLuminance:F1} | {result.Look} | pipeline {pipeline} | eye {eyes.Offset:F2} EV on {seenBrightness:F3}");
                // Away from the lights a night is darker than any good day picture.
                string fault=result.Look.Fault(TimeOfDay==SpatialDaytime.Time.Night);if(fault!=null)throw new InvalidOperationException("Rendered frame implausible, "+fault+": "+summary);
                Debug.Log("VECTOR LAB RENDER CAPTURE PASS | "+summary);
                Application.Quit(0);
            }
            catch(Exception e)
            {
                Debug.LogError("VECTOR LAB RENDER CAPTURE FAIL | "+e);
                Application.Quit(1);
            }
            finally{if(frame!=null)Destroy(frame);}
        }
        private void SelectTrack(RefinedDrivingTrack.Mode mode)
        {
            if(spatialDrivingMode&&mode!=RefinedDrivingTrack.Mode.Free)return;
            drivingScenario=mode;ResetPreview();
        }
        private void ToggleDrivingPause()
        {
            if(failed||outsideTrack||solver==null)return;
            if(running)PausePreview();else RunPreview();
        }
        private bool driftKept;
        private bool ToggleDriftMode()
        {
            if(spatialSession==null||failed||outsideTrack||padDraft!=null)return false;
            if(!spatialSession.DriftModeAvailable){Toast(UiIcon.Drift,PlayerText("Drift.NotHere"));return false;}
            bool on=!spatialSession.DriftModeActive;if(!spatialSession.SetDriftMode(on))return false;
            if(!spatialSession.Rig.ExperimentalDriftMode)driftKept=on;return true;
        }
        private void ToggleSpatialOption(int option)
        {
            if(!IsSpatialDrivingMode)return;
            if(option==0)spatialManualTransmission=!spatialManualTransmission;
            else if(option==1)spatialAbs=!spatialAbs;
            else if(option==2)spatialTcs=!spatialTcs;
            else if(option==3)
            {spatialPhysicalPowertrain=!spatialPhysicalPowertrain;if(!spatialPhysicalPowertrain){spatialIgnition=false;spatialAdvancedPowertrain=false;}}
            else if(option==4&&spatialPhysicalPowertrain)spatialIgnition=!spatialIgnition;
            else if(option==5&&spatialPhysicalPowertrain)spatialAdvancedPowertrain=!spatialAdvancedPowertrain;
            else throw new ArgumentOutOfRangeException(nameof(option));
            ResetPreview();
        }
        private static readonly Color HudPanel=new Color(.045f,.065f,.085f,.94f);
        private static readonly Color HudTrack=new Color(.15f,.20f,.25f,1);
        private static readonly Color HudAccent=new Color(.28f,.88f,.83f);
        private static readonly Color HudWarning=new Color(1,.68f,.28f);
        private static readonly Color HudDanger=new Color(1,.34f,.32f);
        private static void HudFill(Rect rect,Color color)
        {
            var old=GUI.color;GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        }
        private void PrepareHud()
        {
            if(hudTitle!=null)return;
            hudTitle=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold};
            hudValue=new GUIStyle(GUI.skin.label){fontSize=54,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            hudSmall=new GUIStyle(GUI.skin.label){fontSize=12};
            hudText=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};
            hudButton=new GUIStyle(GUI.skin.button){fontSize=12,fontStyle=FontStyle.Bold};
            foreach(var style in new[]{hudTitle,hudValue,hudSmall,hudText})style.normal.textColor=Color.white;
        }
        private static void HudLabel(Rect rect,string text,GUIStyle style,Color color)
        {
            var old=GUI.contentColor;GUI.contentColor=color;GUI.Label(rect,text,style);GUI.contentColor=old;
        }
        private Color AssistLampColor(SpatialAssistHudData.Lamp lamp,Color muted)
        {
            switch(lamp)
            {
                case SpatialAssistHudData.Lamp.Active:return HudAccent;
                case SpatialAssistHudData.Lamp.Limited:return HudWarning;
                case SpatialAssistHudData.Lamp.Fault:return HudDanger;
                default:return muted;
            }
        }
        private void DrawAssistLamps(float x,float y,SpatialAssistHudData data,Color muted)
        {
            var lamps=new[]{data.Abs,data.Tcs,data.Ebd,data.Esc,data.Rsc};
            string[] names={"ABS","TCS","EBD","ESC","RSC"};
            for(int i=0;i<5;i++)
            {
                var lamp=lamps[i];float left=x+i*62;
                HudFill(new Rect(left,y,58,35),HudTrack);
                Color color=AssistLampColor(lamp,muted);
                HudLabel(new Rect(left+4,y,54,17),names[i],hudSmall,color);
                HudLabel(new Rect(left+4,y+15,54,18),lamp.ToString().ToUpperInvariant(),hudSmall,color);
            }
        }
        private void DrawAssistPanel(float top,Color muted)
        {
            var rig=spatialSession.Rig;
            var state=new SpatialAssistHudData(spatialSession);
            var settings=new SpatialAssistSettings(spatialTireMode!=0,spatialAbs,spatialAssistOptions);
            HudLabel(new Rect(top+12,23,310,22),"DRIVING ASSISTS / EXPERIMENTAL",hudTitle,HudAccent);
            if(GUI.Button(new Rect(top+12,50,153,29),"ABS "+(spatialAbs?"ON":"OFF"),hudButton)){ToggleSpatialOption(1);return;}
            if(GUI.Button(new Rect(top+169,50,153,29),"TCS "+(spatialTcs?"ON":"OFF"),hudButton)){ToggleSpatialOption(2);return;}
            var options=new[]{SpatialAssistOptions.Ebd,SpatialAssistOptions.Esc,SpatialAssistOptions.Rsc,SpatialAssistOptions.RscBrake};
            string[] names={"EBD","ESC","RSC power","RSC brake"};
            for(int i=0;i<4;i++)
            {
                if(GUI.Button(new Rect(top+12+(i%2)*157,84+(i/2)*33,153,29),names[i]+" "+settings.Label(options[i]),hudButton))
                {spatialAssistOptions^=options[i];ResetPreview();return;}
            }
            HudLabel(new Rect(top+12,150,310,19),"WAIT = prerequisite off | changes reset car",hudSmall,muted);
            DrawAssistLamps(top+12,171,state,muted);
            HudLabel(new Rect(top+12,209,310,20),state.Summary,hudSmall,state.BrakeFailed?HudDanger:
                state.BrakeDegraded||state.Faults!=SpatialAssistFault.None?HudWarning:muted);
            HudLabel(new Rect(top+12,230,310,20),$"Brake {state.BrakeMask:X1} | Support {state.SupportMask:X1} | Available {state.AvailableMask:X1}",hudSmall,muted);
            HudLabel(new Rect(top+12,249,310,19),"F9 report: detailed flags / masks",hudSmall,muted);
            if(GUI.Button(new Rect(top+12,270,310,29),"Back to vehicle options",hudButton))showAssistPanel=false;
        }
        private void DrawTireHud(Color muted)
        {
            if(showBrakePanel&&showHydraulicPanel&&spatialSession.Rig.ExperimentalBrakeHydraulics)
            {
                HudFill(new Rect(16,170,390,202),HudPanel);
                HudLabel(new Rect(30,176,360,22),"HYDRAULICS  /  EXPERIMENTAL",hudTitle,HudAccent);
                for(int j=0;j<2;j++)
                {
                    var circuit=spatialSession.Rig.BrakeCircuit(j);var fluid=spatialSession.Rig.BrakeFluid(j);
                    HudLabel(new Rect(30,200+j*23,360,22),FormattableString.Invariant(
                        $"{(j==0?"A FL/RR":"B FR/RL")}  Fill {circuit.Fill:P0}  {fluid.TemperatureC:F0} C  Vapor {fluid.VaporFraction:P0}"),
                        hudSmall,circuit.PressureFactor==0?HudDanger:circuit.Damage>0||fluid.VaporFraction>0?HudWarning:Color.white);
                }
                HudLabel(new Rect(30,247,360,18),"Caliper fraction of max torque / ABS valve",hudSmall,muted);
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    HudLabel(new Rect(30+(i%2)*180,267+(i/2)*22,175,22),FormattableString.Invariant(
                        $"{(i==0?"FL":i==1?"FR":i==2?"RL":"RR")}  {spatialSession.Rig.BrakePressure(c).Fraction:P1}  {spatialSession.Rig.AbsValveMode(c)}"),hudSmall,Color.white);
                }
                double cut=0;
                for(int i=0;i<4;i++)cut+=spatialSession.Rig.LastEbdCutTorque((RefinedSuspensionSupport.Corner)i);
                var esc=spatialSession.Rig.LastEsc;
                HudLabel(new Rect(30,316,360,20),spatialSession.Rig.ExperimentalEbd?
                    $"EBD {cut:F0} | ESC {esc.Request:F0} Nm | slip {esc.SideslipRadians*180/Math.PI:F0}° | RSC {spatialSession.Rig.LastRsc.Risk:P0}/{spatialSession.Rig.LastRscBrake.Request:F0}Nm":"Valve / EBD / ESC / RSC require ABS",hudSmall,cut>0||esc.Active||esc.TorqueIntervention||spatialSession.Rig.LastRsc.Active?HudWarning:muted);
                if(GUI.Button(new Rect(30,339,360,26),"Show brake status",hudButton))showHydraulicPanel=false;
                return;
            }
            if(showBrakePanel&&spatialSession.Rig.ExperimentalBrakeThermal)
            {
                HudFill(new Rect(16,170,390,202),HudPanel);
                HudLabel(new Rect(30,176,360,22),"BRAKE STATUS  /  EXPERIMENTAL",hudTitle,HudAccent);
                HudLabel(new Rect(30,200,360,20),"Wheel     Temp C     Wear     Heat/Hit     Capacity",hudSmall,muted);
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    var brake=spatialSession.Rig.BrakeThermal(c);var wear=spatialSession.Rig.BrakeWear(c);
                    double capacity=spatialSession.Rig.EffectiveBrakeFactor(c);
                    string label=i==0?"FL":i==1?"FR":i==2?"RL":"RR";
                    HudLabel(new Rect(30,223+i*23,360,22),FormattableString.Invariant(
                        $"{label,-4}        {brake.TemperatureC,5:F0}      {wear.Wear,5:P0}      {wear.HeatDamage:P0}/{wear.ImpactDamage:P0}      {capacity,5:P0}"),
                        hudSmall,capacity==0?HudDanger:capacity<.9?HudWarning:Color.white);
                }
                HudLabel(new Rect(30,316,360,20),"Capacity before ABS / tire grip limit",hudSmall,muted);
                if(GUI.Button(new Rect(30,339,175,26),"Tire status",hudButton))showBrakePanel=false;
                if(spatialSession.Rig.ExperimentalBrakeHydraulics&&GUI.Button(new Rect(215,339,175,26),"Hydraulics",hudButton))showHydraulicPanel=true;
                return;
            }
            HudFill(new Rect(16,170,390,202),HudPanel);
            HudLabel(new Rect(30,176,360,22),"TIRE STATUS  /  EXPERIMENTAL",hudTitle,HudAccent);
            HudLabel(new Rect(30,200,360,20),"Wheel      Temp C      kPa      Wear       Damage",hudSmall,muted);
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                var condition=spatialSession.Rig.TireCondition(c);var pressure=spatialSession.Rig.TirePressure(c);
                string label=i==0?"FL":i==1?"FR":i==2?"RL":"RR";
                Color color=pressure.Flat||spatialSession.Rig.IsWheelDetached(c)?HudDanger:
                    pressure.Damage>0||condition.TemperatureC>95?HudWarning:Color.white;
                HudLabel(new Rect(30,223+i*23,360,22),FormattableString.Invariant(
                    $"{label,-4}          {condition.TemperatureC,5:F1}      {pressure.GaugeKPa,5:F0}      {condition.Wear,6:P1}      {pressure.Damage,6:P0}"),hudSmall,color);
            }
            HudLabel(new Rect(30,316,360,20),$"Rolling loss {spatialSession.LastTick.PressureRollingLoss:F2} J / tick",hudSmall,muted);
            if(spatialSession.Rig.ExperimentalBrakeThermal&&GUI.Button(new Rect(30,339,175,26),"Brake status",hudButton))showBrakePanel=true;
            if(spatialSession.ExperimentalThermal&&GUI.Button(new Rect(215,339,175,26),"Powertrain status",hudButton))showTirePanel=false;
        }
        private void DrawPowertrainHud(SpatialPowertrainHudData state,Color muted)
        {
            HudFill(new Rect(16,170,390,226),HudPanel);
            HudLabel(new Rect(30,176,360,22),"POWERTRAIN STATUS  /  F3 DATA",hudTitle,HudAccent);
            HudLabel(new Rect(30,201,360,20),state.Summary,hudSmall,
                state.Critical?HudDanger:state.Warnings!=SpatialPowertrainHudData.Warning.None?HudWarning:muted);
            HudLabel(new Rect(30,224,360,20),$"Engine {state.EngineC:F1} C  |  Clutch {state.ClutchC:F1} C",hudText,
                state.Has(SpatialPowertrainHudData.Warning.EngineHot|SpatialPowertrainHudData.Warning.ClutchHot)?HudWarning:Color.white);
            HudLabel(new Rect(30,246,360,20),$"Gearbox {state.GearboxC:F1} C  |  Final drive {state.FinalDriveC:F1} C",hudSmall,muted);
            string coolant=state.Fill>0?state.CoolantC.ToString("F1")+" C":"DRY";
            HudLabel(new Rect(30,268,360,20),"Coolant "+coolant+$"  |  Radiator {state.RadiatorC:F1} C  |  Fan "+(state.Fan?"ON":"OFF"),hudSmall,
                state.Has(SpatialPowertrainHudData.Warning.LowCoolant|SpatialPowertrainHudData.Warning.Leak)?HudWarning:Color.white);
            HudLabel(new Rect(30,290,360,20),$"Coolant {state.Fill:P1}  |  Radiator damage {state.RadiatorDamage:P1}",hudSmall,
                state.Fill==0?HudDanger:state.RadiatorDamage>0?HudWarning:muted);
            HudFill(new Rect(30,311,360,6),HudTrack);
            HudFill(new Rect(30,311,360*(float)state.Fill,6),state.Fill<.25?HudDanger:HudAccent);
            HudLabel(new Rect(30,322,360,20),$"Wear: engine {state.EngineDamage:P1}  |  clutch {state.ClutchDamage:P1}",hudSmall,muted);
            HudLabel(new Rect(30,344,360,20),$"Structure: engine {state.EngineFactor:P0}  |  transfer {state.TransferFactor:P0}",hudSmall,
                state.Has(SpatialPowertrainHudData.Warning.Structure)?HudWarning:muted);
            HudLabel(new Rect(30,366,360,20),$"Heat/wear limits: engine {state.AppliedEngineFactor:P0}  |  clutch {state.AppliedClutchFactor:P0}",hudSmall,muted);
        }
        private int DrawPadNumber(float x,float y,int value,int limit,int displayOffset=0)
        {
            if(GUI.Button(new Rect(x,y,30,24),"-",hudButton))value=(value+limit-1)%limit;
            HudLabel(new Rect(x+37,y+2,40,22),(value+displayOffset).ToString(),hudText,Color.white);
            if(GUI.Button(new Rect(x+72,y,30,24),"+",hudButton))value=(value+1)%limit;
            return value;
        }
        private void DrawPadAxis(float x,float y,string label,ref int slot,ref int axis,ref SpatialGamepadProfile.PedalMode mode,SpatialGamepadProfile draft,string[] names,SpatialAxisCalibration calibration)
        {
            HudLabel(new Rect(x,y+3,126,22),label,hudText,Color.white);
            axis=DrawPadNumber(x+130,y,axis,SpatialGamepadProfile.AxisCount);
            if(GUI.Button(new Rect(x+240,y,135,24),mode.ToString(),hudButton))
                mode=(SpatialGamepadProfile.PedalMode)(((int)mode+1)%4);
            if(draft.ExplicitDevices)slot=DrawPadNumber(x+605,y,slot-1,SpatialGamepadProfile.DeviceCount,1)+1;
            bool connected=PadPreviewAvailable(draft,names,slot);
            float raw=connected?PadAxis(slot,axis):0;
            HudLabel(new Rect(x+387,y+3,190,22),connected?$"{raw:+0.00;-0.00;0.00}   /   {draft.Pedal(raw,mode,calibration):P0}":"--",hudSmall,Color.white);
        }
        private int DrawPadBinding(float x,float y,string label,int value,int slot,bool connected)
        {
            HudLabel(new Rect(x,y+3,126,22),label,hudText,Color.white);
            value=DrawPadNumber(x+130,y,value,SpatialGamepadProfile.ButtonCount);
            HudLabel(new Rect(x+240,y+3,135,22),connected&&PadButtonHeld(slot,value)?"PRESSED":"--",hudSmall,Color.white);
            return value;
        }
        private float DrawPadSlider(float x,float y,string label,float value,float min,float max)
        {
            HudLabel(new Rect(x,y,185,22),label,hudText,Color.white);
            value=GUI.HorizontalSlider(new Rect(x+190,y+6,240,20),value,min,max);
            HudLabel(new Rect(x+445,y,95,22),value.ToString("F2"),hudText,Color.white);
            return value;
        }
        private static void CalibrationBinding(SpatialGamepadProfile profile,int channel,out int slot,out int axis)
        {
            switch(channel)
            {
                case 0:slot=profile.SteerDevice;axis=profile.SteerAxis;break;
                case 1:slot=profile.ThrottleDevice;axis=profile.ThrottleAxis;break;
                case 2:slot=profile.BrakeDevice;axis=profile.BrakeAxis;break;
                default:slot=profile.ClutchDevice;axis=profile.ClutchAxis;break;
            }
        }
        private void DrawPadCalibration(float w,float h)
        {
            var draft=padDraft;float x=(w-850)*.5f,y=(h-540)*.5f;
            HudFill(new Rect(0,0,w,h),new Color(.025f,.04f,.06f,.94f));
            HudFill(new Rect(x,y,850,540),HudPanel);x+=20;y+=14;
            string identity=PadIdentity(draft,Input.GetJoystickNames());
            bool available=Application.isFocused&&identity!=null;
            if(padCaptureChannel>=0&&(!available||identity!=padCaptureIdentity))
            {padCaptureChannel=-1;padCalibrationMessage="Device changed. Capture canceled; start again.";}
            HudLabel(new Rect(x,y,810,25),"AXIS CALIBRATION  /  PAUSED",hudTitle,HudAccent);
            HudLabel(new Rect(x,y+30,810,22),"Capture actual endpoints. Hold each position while clicking Capture point.",hudSmall,Color.white);
            HudLabel(new Rect(x,y+56,810,22),available?(draft.CalibrationMatches(identity)?"Selected devices ready":"Saved calibration belongs to another device; recapture or clear."):"Connect all selected devices and resolve duplicate bindings.",hudSmall,available&&draft.CalibrationMatches(identity)?Color.white:HudWarning);
            for(int i=0;i<4;i++)
            {
                float row=y+88+i*54;
                CalibrationBinding(draft,i,out int slot,out int axis);
                float raw=available?PadAxis(slot,axis):0;
                var calibration=draft.GetCalibration(i);
                HudLabel(new Rect(x,row,145,24),CalibrationLabels[i],hudText,Color.white);
                string points=calibration.Enabled?(i==0?$"{calibration.Start:F2} / {calibration.Center:F2} / {calibration.End:F2}":$"{calibration.Start:F2} / {calibration.End:F2}"):"DEFAULT";
                HudLabel(new Rect(x+150,row,300,24),points,hudText,Color.white);
                HudLabel(new Rect(x+150,row+23,300,20),available?$"Raw {raw:F3}":"Raw --",hudSmall,Color.white);
                bool enabled=GUI.enabled;GUI.enabled=enabled&&available&&padCaptureChannel<0;
                bool start=GUI.Button(new Rect(x+465,row,150,30),"Start capture",hudButton);GUI.enabled=enabled;
                if(start){padCaptureChannel=i;padCaptureStage=0;padCaptureIdentity=identity;padCalibrationMessage="";}
                GUI.enabled=enabled&&padCaptureChannel<0&&calibration.Enabled;
                bool clear=GUI.Button(new Rect(x+635,row,150,30),"Clear",hudButton);GUI.enabled=enabled;
                if(clear)draft.SetCalibration(i,default,"");
            }
            if(padCaptureChannel>=0)
            {
                int channel=padCaptureChannel;
                CalibrationBinding(draft,channel,out int slot,out int axis);
                float raw=available?PadAxis(slot,axis):float.NaN;
                string position=channel==0?(padCaptureStage==0?"FULL LEFT":padCaptureStage==1?"CENTER":"FULL RIGHT"):(padCaptureStage==0?"RELEASED":"FULLY PRESSED");
                HudLabel(new Rect(x,y+316,810,24),CalibrationLabels[channel]+": "+position+"   raw "+raw.ToString("F3"),hudTitle,HudAccent);
                bool enabled=GUI.enabled;GUI.enabled=enabled&&available&&SpatialGamepadProfile.ValidRaw(raw);
                bool capture=GUI.Button(new Rect(x,y+348,240,34),"Capture point",hudButton);GUI.enabled=enabled;
                if(capture)
                {
                    if(padCaptureStage==0){padCaptureStart=raw;padCaptureStage=1;}
                    else if(channel==0&&padCaptureStage==1){padCaptureCenter=raw;padCaptureStage=2;}
                    else
                    {
                        var calibration=new SpatialAxisCalibration(padCaptureStart,channel==0?padCaptureCenter:padCaptureStart,raw);
                        if(calibration.Valid(channel==0))
                        {
                            draft.SetCalibration(channel,calibration,identity);
                            if(channel==0)draft.InvertSteer=false;
                            padCalibrationMessage="Capture accepted. Apply & save in settings.";
                        }
                        else padCalibrationMessage="Range too small or non-monotonic. Capture again.";
                        padCaptureChannel=-1;
                    }
                }
                if(GUI.Button(new Rect(x+260,y+348,200,34),"Cancel capture",hudButton))padCaptureChannel=-1;
            }
            HudLabel(new Rect(x,y+398,810,24),padCalibrationMessage,hudSmall,Color.white);
            if(GUI.Button(new Rect(x,y+442,220,34),"Back to settings",hudButton)){padCalibrationPage=false;padShifterPage=false;padDiscoveryPage=false;padCaptureChannel=-1;}
            bool clearEnabled=GUI.enabled;GUI.enabled=clearEnabled&&padCaptureChannel<0;
            if(GUI.Button(new Rect(x+240,y+442,220,34),"Clear all calibration",hudButton))draft.ClearCalibrations();
            GUI.enabled=clearEnabled;
        }
        private void DrawPadShifter(float w,float h)
        {
            var draft=padDraft;float x=(w-760)*.5f,y=(h-510)*.5f;
            HudFill(new Rect(0,0,w,h),new Color(.025f,.04f,.06f,.94f));
            HudFill(new Rect(x,y,760,510),HudPanel);x+=20;y+=14;
            HudLabel(new Rect(x,y,490,25),"H-PATTERN SHIFTER  /  PAUSED",hudTitle,HudAccent);
            if(GUI.Button(new Rect(x+510,y,205,28),draft.HPatternEnabled?"Direct H-pattern ON":"Sequential mode",hudButton))
            {draft.HPatternEnabled=!draft.HPatternEnabled;draft.ClearCalibrations();}
            HudLabel(new Rect(x,y+37,710,22),"Maintained gear contacts. All released = neutral. Manual transmission only.",hudSmall,Color.white);
            if(draft.ExplicitDevices)
            {
                HudLabel(new Rect(x,y+70,200,22),"Shifter device slot",hudText,Color.white);
                int slot=DrawPadNumber(x+220,y+67,draft.ShifterDevice-1,SpatialGamepadProfile.DeviceCount,1)+1;
                if(slot!=draft.ShifterDevice){draft.ShifterDevice=slot;draft.ClearCalibrations();}
            }
            var names=Input.GetJoystickNames();bool connected=PadPreviewAvailable(draft,names,draft.ShifterDevice);
            for(int i=0;i<SpatialHPattern.PositionCount;i++)
            {
                float row=y+105+i*36;
                string label=i==0?"Reverse":"Gear "+i;
                draft.GearButtons[i]=DrawPadBinding(x,row,label,draft.GearButtons[i],draft.ShifterDevice,connected);
            }
            int? selected=connected?SpatialHPattern.DecodeMask(ReadShifterMask(draft)):null;
            string state=!connected?"Device unavailable":!selected.HasValue?"CONFLICT - multiple contacts":selected.Value==0?"NEUTRAL":selected.Value<0?"REVERSE":"GEAR "+selected.Value;
            HudLabel(new Rect(x,y+365,710,24),state,hudTitle,connected&&selected.HasValue?HudAccent:HudWarning);
            HudLabel(new Rect(x,y+395,710,24),draft.ValidHPattern?"F2 enables input; neutral and released controls required.":"Duplicate gear buttons or overlap with reverse/starter.",hudSmall,draft.ValidHPattern?Color.white:HudWarning);
            if(GUI.Button(new Rect(x,y+435,230,34),"Back to settings",hudButton))padShifterPage=false;
        }
        private void DrawFfbDiscovery(float w,float h)
        {
            float x=(w-850)*.5f,y=(h-670)*.5f;
            HudFill(new Rect(0,0,w,h),new Color(.025f,.04f,.06f,.94f));HudFill(new Rect(x,y,850,670),HudPanel);
            x+=20;y+=14;
            HudLabel(new Rect(x,y,810,25),"DIRECTINPUT FFB DISCOVERY / READ ONLY",hudTitle,HudAccent);
            if(GUI.Button(new Rect(x,y+38,200,30),"Scan attached devices",hudButton))
            {
                padDiscovery=SpatialFfbDiscovery.Scan(WindowsFfbPlatform);padDiscoveryIndex=0;padFfbPlan=null;padFfbDryCommand=0;
            }
            HudLabel(new Rect(x+220,y+42,590,24),padDiscovery?.Status??"Press Scan. No motors are activated.",hudText,Color.white);
            if(padDiscovery!=null&&padDiscovery.Devices.Length>0)
            {
                int previous=padDiscoveryIndex;
                padDiscoveryIndex=DrawPadNumber(x,y+82,padDiscoveryIndex,padDiscovery.Devices.Length,1);
                if(previous!=padDiscoveryIndex){padFfbPlan=null;padFfbDryCommand=0;}
                var device=padDiscovery.Devices[padDiscoveryIndex];
                HudLabel(new Rect(x+130,y+85,680,24),device.Name+" / "+device.ProductName,hudTitle,Color.white);
                HudLabel(new Rect(x,y+125,810,24),"Instance: "+device.Instance,hudText,Color.white);
                HudLabel(new Rect(x,y+155,810,24),"Product: "+device.Product,hudText,Color.white);
                HudLabel(new Rect(x,y+185,810,24),$"Axes {device.Axes} | Buttons {device.Buttons} | Actuators {device.Actuators} | Effects {device.Effects}",hudText,Color.white);
                HudLabel(new Rect(x,y+215,810,24),$"FFB {device.ForceFeedback} | Constant force {device.ConstantForce} | Effect flags 0x{device.EffectMask:X}",hudText,Color.white);
                HudLabel(new Rect(x,y+245,810,24),device.Complete?"Capability queries complete":"Partial query failure; unknown capability is not unsupported.",hudSmall,device.Complete?Color.white:HudWarning);
                float previousCommand=padFfbDryCommand;
                padFfbDryCommand=DrawPadSlider(x,y+278,"Dry-run normalized",padFfbDryCommand,-.25f,.25f);
                if(previousCommand!=padFfbDryCommand)padFfbPlan=null;
                bool eligible=SpatialFfbDiscovery.TrySelect(padDiscovery,device.Instance,device.Product,out _);
                bool enabled=GUI.enabled;GUI.enabled=enabled&&eligible&&Application.isFocused;
                bool prepare=GUI.Button(new Rect(x,y+312,230,32),"Prepare dry run (100 ms)",hudButton);
                GUI.enabled=enabled;
                if(prepare)padFfbPlan=SpatialFfbDiscovery.Prepare(WindowsFfbPlatform,padDiscovery,device.Instance,device.Product,padFfbDryCommand,100);
                HudLabel(new Rect(x+245,y+318,565,22),eligible?"One actuator / standard constant force":"Requires complete, unique GUID and one actuator",hudSmall,eligible?Color.white:HudWarning);
                if(padFfbPlan!=null)
                {
                    var plan=padFfbPlan.Command;
                    HudLabel(new Rect(x,y+358,810,22),padFfbPlan.Status,hudSmall,padFfbPlan.Success?HudAccent:HudWarning);
                    if(padFfbPlan.Success)HudLabel(new Rect(x,y+383,810,22),$"Axis 0x{plan.AxisId:X} | magnitude {plan.Magnitude} | {plan.DurationUs} us",hudText,Color.white);
                }
                bool saved=ffbProfilesDraft.TryGet(device.Instance,device.Product,out var profile);
                bool invert=saved&&profile.Inverted;
                float gain=saved?(float)profile.Gain:.1f;
                bool editEnabled=GUI.enabled;GUI.enabled=editEnabled&&eligible;
                if(GUI.Button(new Rect(x,y+425,230,30),invert?"Virtual polarity: reversed":"Virtual polarity: normal",hudButton))invert=!invert;
                float changedGain=DrawPadSlider(x,y+463,"Virtual gain",gain,0,.25f);
                bool choose=GUI.Button(new Rect(x,y+501,230,30),"Select / save profile",hudButton);
                if(eligible&&(choose||changedGain!=gain||invert!=(saved&&profile.Inverted)))
                {
                    var edited=new SpatialFfbVirtualProfile(device.Instance,device.Product,invert,changedGain);
                    if(ffbProfilesDraft.Set(edited))
                    {virtualProfileDraft=edited;ffbProfileMessage="Draft updated; Apply & save to commit";}
                    else ffbProfileMessage="Profile limit reached; remove an old profile";
                }
                GUI.enabled=editEnabled&&saved;
                if(GUI.Button(new Rect(x+245,y+501,155,30),"Forget profile",hudButton))
                {
                    ffbProfilesDraft.Remove(device.Instance,device.Product);
                    if(virtualProfileDraft.Matches(device.Instance,device.Product))virtualProfileDraft=default;
                    ffbProfileMessage="Profile removed in draft";
                }
                GUI.enabled=editEnabled;
                if(GUI.Button(new Rect(x+420,y+501,200,30),"Copy qualification report",hudButton))
                {
                    GUIUtility.systemCopyBuffer=SpatialFfbQualification.Report(padDiscovery,device.Instance,device.Product,padFfbPlan);
                    ffbProfileMessage="Diagnostic report copied; physical output blocked";
                }
                HudLabel(new Rect(x,y+535,810,22),virtualProfileDraft.Matches(device.Instance,device.Product)?"Selected in draft / virtual only":saved?"Saved profile / not selected":"No stored profile",hudSmall,Color.white);
            }
            HudLabel(new Rect(x,y+557,810,22),ffbProfileMessage,hudSmall,Color.white);
            HudLabel(new Rect(x,y+578,810,22),"Apply & save commits preferences. N starts virtual output only after explicit selection.",hudSmall,Color.white);
            if(GUI.Button(new Rect(x,y+602,230,28),"Back to settings",hudButton)){padDiscoveryPage=false;padFfbPlan=null;}
            if(GUI.Button(new Rect(x+250,y+602,230,28),"Clear all saved profiles (draft)",hudButton))
            {ffbProfilesDraft=new SpatialFfbProfileStore();virtualProfileDraft=default;ffbProfileMessage="All profiles removed in draft";}
        }
        private void DrawPadSettings(float w,float h)
        {
            if(padDiscoveryPage){DrawFfbDiscovery(w,h);return;}
            if(padShifterPage){DrawPadShifter(w,h);return;}
            if(padCalibrationPage){DrawPadCalibration(w,h);return;}
            var draft=padDraft;string previousBinding=draft.AxisBindingKey;
            float x=(w-850)*.5f,y=(h-580)*.5f;
            HudFill(new Rect(0,0,w,h),new Color(.025f,.04f,.06f,.94f));
            HudFill(new Rect(x,y,850,580),HudPanel);
            x+=20;y+=14;
            var names=Input.GetJoystickNames();
            HudLabel(new Rect(x,y,610,25),"CONTROLLER / WHEEL SETTINGS  /  PAUSED",hudTitle,HudAccent);
            if(GUI.Button(new Rect(x+610,y,200,25),draft.ExplicitDevices?"Multi-device slots":"Single device (auto)",hudButton))
                draft.SetExplicitDevices(!draft.ExplicitDevices);
            string devices="";
            for(int i=0;i<Math.Min(names.Length,SpatialGamepadProfile.DeviceCount);i++)
                if(!string.IsNullOrEmpty(names[i]))devices+=(devices.Length>0?" | ":"")+(i+1)+": "+names[i];
            if(padDirect)devices="Gamepad "+(xinputPads.User+1)+" (XInput)"+(devices.Length>0?" | "+devices:"");
            HudLabel(new Rect(x,y+27,810,22),devices.Length>0?devices:"No controller detected",hudSmall,Color.white);
            HudLabel(new Rect(x,y+51,810,22),"Axis (0-based)   /   polarity or range   /   raw and normalized                         Device slot (1-8)",hudSmall,Color.white);
            HudLabel(new Rect(x,y+76,126,22),"Steering",hudText,Color.white);
            draft.SteerAxis=DrawPadNumber(x+130,y+73,draft.SteerAxis,SpatialGamepadProfile.AxisCount);
            if(GUI.Button(new Rect(x+240,y+73,135,24),draft.InvertSteer?"Inverted":"Normal",hudButton))draft.InvertSteer=!draft.InvertSteer;
            if(draft.ExplicitDevices)draft.SteerDevice=DrawPadNumber(x+605,y+73,draft.SteerDevice-1,SpatialGamepadProfile.DeviceCount,1)+1;
            bool steerConnected=PadPreviewAvailable(draft,names,draft.SteerDevice);
            float raw=steerConnected?PadAxis(draft.SteerDevice,draft.SteerAxis):0;
            HudLabel(new Rect(x+387,y+76,190,22),steerConnected?$"{raw:+0.00;-0.00;0.00}   /   {draft.Steer(raw):P0}":"--",hudSmall,Color.white);
            DrawPadAxis(x,y+103,"Throttle",ref draft.ThrottleDevice,ref draft.ThrottleAxis,ref draft.ThrottleMode,draft,names,draft.ThrottleCalibration);
            DrawPadAxis(x,y+133,"Brake",ref draft.BrakeDevice,ref draft.BrakeAxis,ref draft.BrakeMode,draft,names,draft.BrakeCalibration);
            DrawPadAxis(x,y+163,"Clutch",ref draft.ClutchDevice,ref draft.ClutchAxis,ref draft.ClutchMode,draft,names,draft.ClutchCalibration);
            if(draft.ExplicitDevices)
            {
                HudLabel(new Rect(x+385,y+199,215,22),"Button device",hudSmall,Color.white);
                draft.ButtonDevice=DrawPadNumber(x+605,y+199,draft.ButtonDevice-1,SpatialGamepadProfile.DeviceCount,1)+1;
            }
            bool buttonConnected=PadPreviewAvailable(draft,names,draft.ButtonDevice);
            draft.ReverseButton=DrawPadBinding(x,y+199,"Reverse modifier",draft.ReverseButton,draft.ButtonDevice,buttonConnected);
            draft.StarterButton=DrawPadBinding(x,y+229,"Starter",draft.StarterButton,draft.ButtonDevice,buttonConnected);
            draft.UpButton=DrawPadBinding(x,y+259,"Shift up",draft.UpButton,draft.ButtonDevice,buttonConnected);
            draft.DownButton=DrawPadBinding(x,y+289,"Shift down",draft.DownButton,draft.ButtonDevice,buttonConnected);
            if(previousBinding!=draft.AxisBindingKey)draft.ClearCalibrations();
            draft.PedalDeadzone=DrawPadSlider(x,y+324,"Pedal deadzone",draft.PedalDeadzone,0,.4f);
            draft.SteerDeadzone=DrawPadSlider(x,y+352,"Steering deadzone",draft.SteerDeadzone,0,.4f);
            draft.SteerExponent=DrawPadSlider(x,y+380,"Steer response exponent",draft.SteerExponent,.5f,3f);
            HudLabel(new Rect(x,y+410,610,22),draft.Valid?(PadIdentity(draft,names)!=null?"Release all controls before driving. P resumes.":"Selected devices missing; input will remain disabled."):"Duplicate device/axis pairs or invalid buttons.",hudSmall,draft.Valid?Color.white:HudWarning);
            HudLabel(new Rect(x+625,y+376,185,19),"Vibration "+rumbleStrengthDraft.ToString("P0")+" | "+rumbleDevice.Status,hudSmall,Color.white);
            rumbleStrengthDraft=GUI.HorizontalSlider(new Rect(x+625,y+396,180,16),rumbleStrengthDraft,0,1);
            string identity=PadIdentity(draft,names);
            HudLabel(new Rect(x,y+433,810,22),draft.CalibrationMatches(identity)?"Slots follow Unity device order. Verify live values after reconnect. F2 enables input.":"Calibration device mismatch. Recalibrate or clear before driving.",hudSmall,draft.CalibrationMatches(identity)?Color.white:HudWarning);
            if(GUI.Button(new Rect(x,y+466,180,32),"Defaults",hudButton)){padDraft=new SpatialGamepadProfile();rumbleStrengthDraft=(float)SpatialGamepadRumble.DefaultStrength;}
            if(GUI.Button(new Rect(x+215,y+466,180,32),"Cancel / F1",hudButton)){ClosePadSettings(false);return;}
            bool enabled=GUI.enabled;GUI.enabled=enabled&&draft.Valid;
            bool apply=GUI.Button(new Rect(x+430,y+466,180,32),"Apply & save",hudButton);
            GUI.enabled=enabled;
            if(apply){ClosePadSettings(true);return;}
            if(GUI.Button(new Rect(x,y+506,300,32),"Axis calibration ("+(draft.HasCalibration?"CUSTOM":"DEFAULT")+")",hudButton))
            {padCalibrationPage=true;padCaptureChannel=-1;padCalibrationMessage="";}
            if(GUI.Button(new Rect(x+320,y+506,300,32),"H-pattern ("+(draft.HPatternEnabled?"ON":"OFF")+")",hudButton))padShifterPage=true;
            HudLabel(new Rect(x+625,y+506,185,19),"FFB preview "+feedbackPreviewGain.ToString("P0"),hudSmall,Color.white);
            feedbackPreviewGain=GUI.HorizontalSlider(new Rect(x+625,y+526,180,16),feedbackPreviewGain,0,1);
            if(GUI.Button(new Rect(x+625,y+466,185,32),"FFB device scan",hudButton))
            {padDiscoveryPage=true;padDiscovery=null;padDiscoveryIndex=0;padFfbPlan=null;padFfbDryCommand=0;}
        }
        private void DrivingGui()
        {
            PrepareHud();
            var previous=GUI.matrix;
            var previousColor=GUI.color;
            var previousContent=GUI.contentColor;
            try
            {
                // At low resolution, scale all instrument groups together.
                float scale=Mathf.Min(1.5f,Mathf.Min(Screen.width/1000f,Screen.height/600f));
                if(scale<=0)return;
                GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
                float w=Screen.width/scale,h=Screen.height/scale;
                GUI.color=Color.white;GUI.contentColor=Color.white;
                if(padDraft!=null){DrawPadSettings(w,h);return;}
                if(!showDrivingHud)
                {
                    HudFill(new Rect(12,12,155,30),HudPanel);
                    if(GUI.Button(new Rect(16,15,147,24),"H  Show HUD",hudButton))showDrivingHud=true;
                    if(failed||outsideTrack)HudLabel(new Rect(180,12,600,30),failed?"FAILED - R reset":"OUTSIDE TRACK - R reset",hudTitle,HudWarning);
                    return;
                }
                var muted=new Color(.67f,.75f,.81f);
                HudFill(new Rect(16,16,390,142),HudPanel);
                HudLabel(new Rect(30,25,350,24),spatialDrivingMode?"VECTOR LAB   /   SPATIAL EXPERIMENT":"VECTOR LAB   /   DRIVING ALPHA",hudTitle,HudAccent);
                HudLabel(new Rect(30,51,350,23),track==null?"Track unavailable":track.Name+"  /  "+cameraMode+(soundMuted?"  /  MUTED":""),hudTitle,Color.white);
                if(spatialDrivingMode)
                {
                    HudLabel(new Rect(30,78,355,39),MapActive&&track!=null?track.Instruction:SpatialDrivingRoadPreset.Instruction(SelectedRoad),hudSmall,muted);
                    if(GUI.Button(new Rect(30,119,350,28),"Road / tires: "+SpatialDrivingRoadPreset.Name(SelectedRoad),hudButton))
                        showRoadChoices=!showRoadChoices;
                }
                else HudLabel(new Rect(30,78,355,66),track==null?"":track.Instruction,hudText,muted);
                float top=w-354;
                HudFill(new Rect(top,16,338,spatialDrivingMode?((showRoadChoices||showAssistPanel)?304:390):126),HudPanel);
                HudLabel(new Rect(top+12,23,310,22),spatialDrivingMode?"SPATIAL PHYSICS / "+SpatialDrivingRoadPreset.Name(SelectedRoad):"TEST FACILITY   /   SELECT MODE",hudTitle,muted);
                if(spatialDrivingMode&&showRoadChoices)
                {
                    HudLabel(new Rect(top+12,23,310,22),"SELECT ROAD / VEHICLE RESET",hudTitle,HudAccent);
                    for(int i=0;i<SpatialDrivingRoadPreset.Count;i++)
                    {
                        var option=(SpatialDrivingRoadPreset.Mode)i;
                        bool selected=i==spatialTireMode;
                        var old=GUI.backgroundColor;GUI.backgroundColor=selected?HudAccent:Color.white;
                        bool click=GUI.Button(new Rect(top+12+(i%2)*157,50+(i/2)*34,153,29),
                            SpatialDrivingRoadPreset.Name(option),hudButton);
                        GUI.backgroundColor=old;
                        if(click)
                        {
                            showRoadChoices=false;
                            if(!selected)
                            {
                                spatialTireMode=i;showTirePanel=true;showBrakePanel=false;showHydraulicPanel=false;
                                ResetPreview();return;
                            }
                        }
                    }
                    HudLabel(new Rect(top+12,225,310,19),"Blue surface = low grip. Changes reset car.",hudSmall,muted);
                    if(GUI.Button(new Rect(top+12,270,310,29),"Cancel",hudButton))showRoadChoices=false;
                }
                else if(spatialDrivingMode&&showAssistPanel&&spatialSession!=null)DrawAssistPanel(top,muted);
                else if(spatialDrivingMode)
                {
                    if(GUI.Button(new Rect(top+12,50,310,29),"F5  Differential: "+spatialDifferential,hudButton)){spatialDifferential=(RefinedAxleDifferential.Mode)(((int)spatialDifferential+1)%3);ResetPreview();}
                    if(GUI.Button(new Rect(top+12,84,310,29),"F6  Guide failure: "+(CrashAreaActive?"ON (crash area)":spatialBreakable?"ON":"OFF"),hudButton)){spatialBreakable=!spatialBreakable;ResetPreview();return;}
                    if(GUI.Button(new Rect(top+12,118,310,29),"F7  Transmission: "+(spatialManualTransmission?"MANUAL":"AUTO")+" (reset)",hudButton)){ToggleSpatialOption(0);return;}
                    if(GUI.Button(new Rect(top+12,152,153,29),"F8 ABS "+(spatialAbs?"ON":"OFF"),hudButton)){ToggleSpatialOption(1);return;}
                    if(GUI.Button(new Rect(top+169,152,153,29),"F10 TCS "+(spatialTcs?"ON":"OFF"),hudButton)){ToggleSpatialOption(2);return;}
                    if(GUI.Button(new Rect(top+12,184,310,24),"Assist settings / warnings (reset)",hudButton))showAssistPanel=true;
                    if(spatialSession!=null)
                    {
                        var state=new SpatialAssistHudData(spatialSession);
                        HudLabel(new Rect(top+12,210,310,20),state.Summary,hudSmall,state.BrakeFailed?HudDanger:
                            state.BrakeDegraded||state.Faults!=SpatialAssistFault.None?HudWarning:muted);
                    }
                    if(GUI.Button(new Rect(top+12,235,310,29),"F4  Engine: "+(spatialPhysicalPowertrain?"PHYSICAL":"LEGACY")+" (reset)",hudButton)){ToggleSpatialOption(3);return;}
                    if(spatialPhysicalPowertrain)
                    {
                        if(GUI.Button(new Rect(top+12,269,153,29),"F11 Stall "+(spatialIgnition?"ON":"OFF"),hudButton)){ToggleSpatialOption(4);return;}
                        if(GUI.Button(new Rect(top+169,269,153,29),"F12 Advanced "+(spatialAdvancedPowertrain?"ON":"OFF"),hudButton)){ToggleSpatialOption(5);return;}
                    }
                    if(GUI.Button(new Rect(top+12,302,153,26),"Drift lab "+(spatialDriftLab?"ON":"OFF")+" (reset)",hudButton))
                    {spatialDriftLab=!spatialDriftLab;ResetPreview();return;}
                    bool ready=spatialSession!=null&&spatialSession.DriftModeAvailable;
                    bool active=ready&&spatialSession.DriftModeActive;
                    var enabled=GUI.enabled;GUI.enabled=enabled&&ready&&!failed&&!outsideTrack;
                    if(GUI.Button(new Rect(top+169,302,153,26),"J "+(active?"DRIFT":"NORMAL"),hudButton))ToggleDriftMode();
                    GUI.enabled=enabled;
                    HudLabel(new Rect(top+12,331,310,20),ready?$"Relaxation {spatialSession.Rig.LastDriftAllowance:P0} | LSD {spatialSession.Rig.LsdCondition.TemperatureC:F0} C":spatialDriftLab?"Missing: "+PracticeLacks():"Drift lab disabled (experimental)",hudSmall,active?HudAccent:muted);
                    GUI.enabled=enabled&&SpatialFlatRoad;
                    bool crashClick=GUI.Button(new Rect(top+12,353,153,26),"T  Map: "+(CrashAreaActive?"crash area":RunwayActive?"runway":MeadowActive?"meadow":CircuitActive?"circuit":CityActive?"city":"test pad"),hudButton);
                    GUI.enabled=enabled;
                    if(crashClick){NextMap();return;}
                    GUI.enabled=enabled&&ready&&!MapActive&&(spatialSession.Road==null||spatialSession.Road.Shape==RefinedSpatialRoad.Profile.Flat);
                    bool courseClick=GUI.Button(new Rect(top+169,353,153,26),"Course "+(track==null?RefinedDrivingTrack.DriftCourse.None:track.Course),hudButton);
                    GUI.enabled=enabled;
                    if(courseClick){spatialDriftCourse=(RefinedDrivingTrack.DriftCourse)(((int)spatialDriftCourse+1)%4);ResetPreview();return;}
                    if(driftMetrics!=null)
                        HudLabel(new Rect(top+12,382,310,20),FormattableString.Invariant($"Qualified slide N {driftMetrics.Normal.DriftSeconds:F1}s | D {driftMetrics.Drift.DriftSeconds:F1}s"),hudSmall,HudAccent);
                    else HudLabel(new Rect(top+12,382,310,20),"Course requires flat drift-lab road",hudSmall,muted);
                }
                for(int i=0;!spatialDrivingMode&&i<5;i++)
                {
                    int column=i%3,row=i/3;
                    Rect button=new Rect(top+12+column*105,50+row*34,101,29);
                    bool selected=(int)drivingScenario==i;
                    var old=GUI.backgroundColor;GUI.backgroundColor=selected?HudAccent:Color.white;
                    bool click=GUI.Button(button,TrackButtons[i],hudButton);
                    GUI.backgroundColor=old;
                    if(click&&!selected)SelectTrack((RefinedDrivingTrack.Mode)i);
                }
                var v=solver==null?Vector3.zero:solver.Momentum()/SprungMass;
                var data=new RefinedDrivingHudData(new Vector3(v.x,0,v.z).magnitude,
                    powertrain.EngineRpm,powertrain.Gear,solver==null?0:brokenBeams,model==null?0:model.BeamCount,
                    DetachedNodes,steering,simulationRate);
                float x=w-392,y=h-194;
                HudFill(new Rect(x,y,376,154),HudPanel);
                HudLabel(new Rect(x+14,y+6,190,20),"SPEED  /  "+SpeedUnit,hudSmall,muted);
                HudLabel(new Rect(x+12,y+23,210,65),ShownSpeed(new Vector3(v.x,0,v.z).magnitude,data.SpeedKmh).ToString("D2"),hudValue,Color.white);
                HudLabel(new Rect(x+231,y+6,120,20),powertrain.Shifting?"SHIFTING":powertrain.ManualTransmission?"MANUAL GEAR":"GEAR",hudSmall,powertrain.Shifting?HudWarning:muted);
                HudLabel(new Rect(x+228,y+23,100,65),powertrain.ManualTransmission&&powertrain.Gear==0?"N":data.Gear,hudValue,HudAccent);
                HudLabel(new Rect(x+14,y+88,220,22),$"ENGINE   {data.Rpm:N0} RPM",hudText,Color.white);
                if(spatialSession?.Rig.StructuralPowertrain?.EngineAvailable==false)
                    HudLabel(new Rect(x+235,y+88,130,22),"ENGINE FAILED",hudSmall,HudDanger);
                else if(spatialSession!=null&&spatialSession.ExperimentalIgnition&&!spatialSession.Rig.PhysicalEngineRunning)
                    HudLabel(new Rect(x+235,y+88,130,22),spatialSession.StarterAllowed?"HOLD I TO START":"STALL: N / CLUTCH",hudSmall,HudWarning);
                HudFill(new Rect(x+14,y+114,348,12),HudTrack);
                HudFill(new Rect(x+14,y+114,348*(float)data.RpmFraction,12),data.RpmFraction>.9?HudDanger:HudAccent);
                for(int i=1;i<7;i++)HudFill(new Rect(x+14+348*i/7f,y+114,1,12),HudPanel);
                HudLabel(new Rect(x+14,y+129,270,19),"0                          3,500                   6,500",hudSmall,muted);
                float dy=h-194;
                HudFill(new Rect(16,dy,306,154),HudPanel);
                HudLabel(new Rect(30,dy+9,270,22),"STRUCTURAL DAMAGE",hudTitle,muted);
                HudLabel(new Rect(30,dy+36,272,24),$"Broken beams  {data.Broken} / {data.TotalBeams}",hudText,data.Broken>0?HudWarning:Color.white);
                HudFill(new Rect(30,dy+63,278,7),HudTrack);
                HudFill(new Rect(30,dy+63,278*(float)data.BrokenFraction,7),HudDanger);
                HudLabel(new Rect(30,dy+76,270,20),spatialDrivingMode?$"Guides {SpatialBrokenGuides}/8  |  Wheels {SpatialDetachedWheels}/4":$"Detached nodes  {data.Detached}",hudText,data.Detached>0?HudDanger:muted);
                HudLabel(new Rect(30,dy+93,270,18),$"GAS {lastThrottle:P0}  REV {lastReverse:P0}  BRAKE {lastBrake:P0}",hudSmall,muted);
                if(spatialSession!=null)
                    HudLabel(new Rect(30,dy+117,300,18),"K PARK "+(spatialParkingBrake?"ON":"OFF")+" / HILL "+spatialSession.HillHoldState,hudSmall,spatialParkingBrake?HudWarning:muted);
                HudLabel(new Rect(30,dy+105,270,18),$"STEER {steering:+0;-0;0} deg  |  F1 CFG  F2 PAD "+(!gamepadEnabled?"OFF":gamepadArmed?"ON":gamepadConnected?"NEUTRAL":"CONNECT"),hudSmall,muted);
                if(spatialSession!=null&&showDrivingDiagnostics)
                    HudLabel(new Rect(30,dy-21,290,20),$"FFB | V managed {feedbackOutput.Status} / N {nativeVirtual.Message}",hudSmall,muted);
                HudFill(new Rect(30,dy+137,278,5),HudTrack);
                HudFill(new Rect(168,dy+133,2,13),muted);
                HudFill(new Rect(168+136*(float)data.SteeringFraction-3,dy+131,6,17),HudAccent);
                if(spatialDrivingMode&&spatialManualTransmission)
                {
                    bool physical=spatialSession!=null&&spatialSession.ExperimentalPhysicalPowertrain;
                    float offset=physical?88:48;
                    HudFill(new Rect(x,y-offset,376,offset-6),HudPanel);
                    HudLabel(new Rect(x+10,y-offset+3,356,19),"1-6 gears  |  0 neutral  |  - reverse  |  W throttle",hudSmall,Color.white);
                    HudLabel(new Rect(x+10,y-offset+23,356,19),"Shift: "+displayedShiftDecision+(HPatternActive?" | H "+(hPattern.Conflict?"CONFLICT":hPattern.StableGear?.ToString()??"WAIT"):"  |  S/SPACE brake"),hudSmall,
                        displayedShiftDecision==RefinedDrivingPowertrain.ShiftDecision.DirectionInterlock||
                        displayedShiftDecision==RefinedDrivingPowertrain.ShiftDecision.OverRev||
                        displayedShiftDecision==RefinedDrivingPowertrain.ShiftDecision.Busy?HudWarning:muted);
                    if(physical)
                    {
                        HudLabel(new Rect(x+10,y-43,356,19),"SHIFT full clutch  |  CTRL half clutch",hudSmall,muted);
                        string pedal=spatialSession.LastClutchPedal.HasValue?spatialSession.LastClutchPedal.Value.ToString("P0"):"AUTO";
                        HudLabel(new Rect(x+10,y-23,356,19),"Pedal "+pedal+"  |  Capacity command "+spatialSession.ClutchEngagementCommand.ToString("P0"),hudSmall,HudAccent);
                    }
                }
                HudFill(new Rect(16,h-32,w-32,24),HudPanel);
                HudLabel(new Rect(26,h-30,w-220,22),DrivingHelp(),hudSmall,muted);
                if(GUI.Button(new Rect(w-178,h-31,74,22),running?"Pause":"Resume",hudButton))ToggleDrivingPause();
                if(GUI.Button(new Rect(w-98,h-31,79,22),"Reset",hudButton))ResetPreview();
                bool tireStatus=spatialSession!=null&&spatialSession.Rig.ExperimentalTireCondition;
                if(tireStatus&&!showDrivingDiagnostics&&(showTirePanel||!spatialSession.ExperimentalThermal))DrawTireHud(muted);
                else if(spatialSession!=null&&spatialSession.ExperimentalThermal)
                {
                    var state=new SpatialPowertrainHudData(spatialSession);
                    if(!showDrivingDiagnostics)
                    {
                        DrawPowertrainHud(state,muted);
                        if(tireStatus&&GUI.Button(new Rect(255,176,135,23),"Tire status",hudButton))showTirePanel=true;
                    }
                    else HudLabel(new Rect(30,288,360,22),state.Summary+"  |  F3 thermal",hudSmall,
                        state.Critical?HudDanger:state.Warnings!=SpatialPowertrainHudData.Warning.None?HudWarning:muted);
                }
                if(showDrivingDiagnostics)
                {
                    HudFill(new Rect(16,170,390,116),HudPanel);
                    HudLabel(new Rect(30,176,360,23),"PHYSICS TELEMETRY",hudTitle,HudAccent);
                    HudLabel(new Rect(30,202,360,20),$"Physics {framePhysicsMs:F1} ms/frame  |  Mesh {lastRefreshMs:F1} ms",hudSmall,Color.white);
                    HudLabel(new Rect(30,224,360,20),$"Simulation {data.SimulationRate:P0} realtime  |  Dropped {DroppedWallSeconds:F1} s",hudSmall,Color.white);
                    HudLabel(new Rect(30,246,360,20),$"Torque {powertrain.WheelTorque:F0} Nm | Steps {drivingSubsteps} | Ground hits {DrivingGroundHits}",hudSmall,muted);
                }
                if(failed||outsideTrack||!running)
                {
                    float bx=(w-340)*.5f,by=h*.5f;
                    HudFill(new Rect(bx,by,340,65),HudPanel);
                    HudLabel(new Rect(bx+12,by+7,316,26),failed?"SIMULATION FAILED":outsideTrack?"OUTSIDE TEST PAD":"PAUSED",hudTitle,HudWarning);
                    HudLabel(new Rect(bx+12,by+34,316,22),failed?"Check Console / R reset":outsideTrack?"R to restart":"P to resume",hudSmall,Color.white);
                }
            }
            finally{GUI.matrix=previous;GUI.color=previousColor;GUI.contentColor=previousContent;}
        }
        private void OnGUI()
        {
            JoinAhead();
            if(drivingMode&&Application.isPlaying){FrameMarkers.Took("cameras and rendering");StepMotion();if(!BuildingScene||menu!=null&&menu.Open){if(!DrawMenu()){if(PlayerInstruments)DrawInstruments();else DrivingGui();DrawWheels();if(mapMove>0){PrepareUiPictures();DrawMapMove(UiHeight);}}}DrawScenes();DrawFrameCounter();DrawCitizenDebugOverlay();FrameMarkers.Took("interface");return;}
            if(!showControls||!Application.isPlaying)return;
            GUILayout.BeginArea(new Rect(12,12,365,700),GUI.skin.box);
            GUILayout.Label("VECTOR LAB / SOFTBODY RESEARCH");
            GUILayout.Label(failed?"FAILED - check Console":solver==null?"Not initialized":$"{impact} | {completed}/{limit} ticks | {speed:F1} m/s");
            GUILayout.BeginHorizontal();
            foreach(Impact choice in new[]{Impact.Front,Impact.Left,Impact.Right,Impact.Roof})
                if(GUILayout.Button(choice.ToString())){impact=choice;ResetPreview();}
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            foreach(float value in new[]{2.5f,3f,3.5f})
                if(GUILayout.Button(value.ToString("F1")+" m/s")){speed=value;ResetPreview();}
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(running?"Pause":"Run")){if(running)PausePreview();else RunPreview();}
            if(GUILayout.Button("Step"))StepPreview();if(GUILayout.Button("Reset"))ResetPreview();
            GUILayout.EndHorizontal();
            bool sedan=sedanObject!=null&&GUILayout.Toggle(showSedan,"Sedan cosmetic body (component cuts)");
            bool beams=GUILayout.Toggle(showBeams,"Structural beams");
            bool tears=GUILayout.Toggle(hideBrokenEdges,"Hide broken-edge triangles");
            bool cuts=GUILayout.Toggle(showCutEdges,"Cosmetic sheet cut edges");
            bool local=GUILayout.Toggle(localSkinRotation,"Experimental local skin rotation");
            if(beams!=showBeams||tears!=hideBrokenEdges||cuts!=showCutEdges||local!=localSkinRotation||(sedanObject!=null&&sedan!=showSedan))
            {showBeams=beams;hideBrokenEdges=tears;showCutEdges=cuts;localSkinRotation=local;if(sedanObject!=null)showSedan=sedan;if(solver!=null&&!failed){try{Refresh();}catch(Exception e){StopOnError(e);}}}
            GUILayout.Label($"Playback {playbackRate:P0} (visual replay)");
            playbackRate=GUILayout.HorizontalSlider(playbackRate,.1f,1f);
            GUILayout.Label($"Research patch triangles {visibleTriangles}/160 | broken beams {brokenBeams}");
            if(showSedan&&sedanBinding!=null)
            {
                GUILayout.Label($"Sedan triangles {visibleSedanTriangles}/1010 | fallback {visibleFallbackTriangles}");
                GUILayout.Label(sedanBinding.RotationFrameValid?"Main body rotation correction active":"Body frame unavailable: displacement fallback");
                GUILayout.Label($"Detached rotation frames: {sedanBinding.DetachedRotationFrames}");
                GUILayout.Label($"New sheet cut edges: {cutSurface.CutEdges}");
                if(localSkinRotation)GUILayout.Label($"Valid local frames: {sedanBinding.LocalRotationVertices}/{sedanBinding.VertexCount}");
            }
            GUILayout.Label($"Last step {lastStepMs:F2} ms | mesh {lastRefreshMs:F2} ms");
            GUILayout.Label($"Dropped wall time {DroppedWallSeconds:F3} s");
            if(components!=null)
            {
                GUILayout.Label($"Components {components.ComponentCount} | detached nodes {components.DetachedNodeCount}");
                for(int p=0;p<5;p++)
                {
                    var panel=(RefinedSkinBinding.Panel)p;
                    GUILayout.Label($"{panel}: {components.PanelAttachment(panel)} ({components.PanelAttachedNodes(panel)}/25)");
                }
                GUILayout.Label($"Engine {components.EngineAttachment} | transmission {components.TransmissionAttachment}");
                if(components.DetachedNodeCount>0&&showSedan)GUILayout.Label("Component cuts: cosmetic open surfaces");
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("<"))releaseTarget=(RefinedSkinBinding.Panel)(((int)releaseTarget+4)%5);
                GUILayout.Label(releaseTarget.ToString());
                if(GUILayout.Button(">"))releaseTarget=(RefinedSkinBinding.Panel)(((int)releaseTarget+1)%5);
                GUILayout.EndHorizontal();
                bool enabled=GUI.enabled;GUI.enabled=enabled&&!running&&!failed;
                if(GUILayout.Button("Commanded release (research only)"))
                {
                    ReleasePanelPreview(releaseTarget);
                }
                GUI.enabled=enabled;
                GUILayout.Label($"Commanded boundary cuts: {commandedCuts}");
            }
            GUILayout.Label("Synthetic model / no PhysX coupling");
            GUILayout.EndArea();
        }
        private void OnDrawGizmos()
        {
            if(!showBeams||solver==null||model==null||failed)return;
            for(int i=0;i<model.BeamCount;i++)
            {
                if(solver.IsBroken(i))continue;
                var b=model.Beam(i);
                Gizmos.color=Color.cyan;
                Gizmos.DrawLine(transform.TransformPoint(solver.Position(b.A)),transform.TransformPoint(solver.Position(b.B)));
            }
            if(solver.NodeCount>model.NodeCount)
            {
                Gizmos.color=Color.yellow;
                Gizmos.DrawWireSphere(transform.TransformPoint(solver.Position(model.NodeCount)),PanelCoupon.StrikerRadius);
            }
        }
        private void OnApplicationFocus(bool focused)
        {
            if(!focused)
            {
                StopVirtualFeedback("Focus lost");
                // A scripted run goes on behind other windows.
                if(drivingMode&&!scriptedDrive&&!footScript.HasValue&&Application.isPlaying&&!Application.isBatchMode&&Initialized)PausePreview();
            }
        }
        private void OnApplicationPause(bool paused)
        {
            if(paused){StopVirtualFeedback("Application paused");if(drivingMode&&Initialized)PausePreview();}
        }
        private void OnApplicationQuit(){StopVirtualFeedback("Quit");}
        private void OnDisable(){running=false;padDraft=null;ffbProfilesDraft=null;virtualProfileDraft=default;StopVirtualFeedback("Disabled");carWorker?.Drop();Release();hudTitle=hudValue=hudSmall=hudText=hudButton=null;}
        private void Release()
        {
            DropAhead();
            gearRequest.Clear();ClearGamepad();lastThrottle=lastBrake=lastReverse=0;displayedShiftDecision=RefinedDrivingPowertrain.ShiftDecision.None;spatialParkingBrake=false;ResetControls();ReleaseFoot();ReleaseWounds();ReleaseTownHorns();ReleasePlaceThings();ReleaseFuel();ResetFuel();
            DrivingEffectsSlot.Current?.End();
            drivingAudio?.Dispose();drivingAudio=null;ResetSounds();
            binding=null;components=null;solver=null;model=null;drivingRig=null;spatialSession=null;drivingLayout=null;
            tickClock.Reset();spatialRenderDirty=false;spatialPoseInterpolated=false;spatialSnapshots=null;
            renderedTopology=-1;beamGeometryDirty=true;framePhysicsMs=0;simulationRate=0;Array.Clear(cachedPanelCounts,0,5);
            if(roadObject!=null){roadObject.SetActive(false);Destroy(roadObject);}roadObject=null;
            if(trackVisualRoot!=null){trackVisualRoot.SetActive(false);Destroy(trackVisualRoot);}trackVisualRoot=null;
            if(trackMarkMaterials!=null)foreach(var material in trackMarkMaterials)if(material!=null)Destroy(material);
            trackMarkMaterials=null;track=null;driftMetrics=null;outsideTrack=false;
            for(int i=0;i<4;i++){if(wheels[i]!=null){wheels[i].SetActive(false);Destroy(wheels[i]);}wheels[i]=null;}
            meadowGrass?.Release();meadowGrass=null;cityView?.Release();cityView=null;cityLife?.StopBackgroundWork();cityLife=null;ForgetServices();
            foreach(var mesh in mapMeshes)if(mesh!=null)Destroy(mesh);mapMeshes.Clear();
            foreach(var material in mapMaterials)if(material!=null)Destroy(material);mapMaterials.Clear();
            if(spatialRoadMesh!=null)Destroy(spatialRoadMesh);spatialRoadMesh=null;
            if(spatialLowGripMaterial!=null)Destroy(spatialLowGripMaterial);spatialLowGripMaterial=null;
            if(roadMaterial!=null)Destroy(roadMaterial);roadMaterial=null;
            if(wheelMaterial!=null)Destroy(wheelMaterial);wheelMaterial=null;
            if(rimMaterial!=null)Destroy(rimMaterial);rimMaterial=null;
            if(rotorMaterial!=null)Destroy(rotorMaterial);rotorMaterial=null;
            for(int i=0;i<4;i++)
            {
                if(individualWheelMeshes[i]!=null)Destroy(individualWheelMeshes[i]);
                individualWheelMeshes[i]=null;individualWheelVertices[i]=null;renderedWheelRadius[i]=0;
            }
            originalWheelVertices=null;
            if(drivingWheelMesh!=null)Destroy(drivingWheelMesh);drivingWheelMesh=null;
            for(int p=0;p<5;p++)
            {
                if(panels[p]!=null){panels[p].SetActive(false);Destroy(panels[p]);}
                if(meshes[p]!=null)Destroy(meshes[p]);
                panels[p]=null;meshes[p]=null;
            }
            if(ownedMaterial!=null)Destroy(ownedMaterial);
            ownedMaterial=null;
            foreach(var obj in new[]{obstacle,striker,beamObject})if(obj!=null){obj.SetActive(false);Destroy(obj);}
            obstacle=striker=beamObject=null;
            if(beamMesh!=null)Destroy(beamMesh);beamMesh=null;
            if(obstacleMaterial!=null)Destroy(obstacleMaterial);obstacleMaterial=null;
            if(beamMaterial!=null)Destroy(beamMaterial);beamMaterial=null;
            beamVertices=null;beamIndices=null;
            carView?.Release();carView=null;carPanels=null;carScrapes=null;
            if(sedanObject!=null){sedanObject.SetActive(false);Destroy(sedanObject);}sedanObject=null;
            if(sedanMesh!=null)Destroy(sedanMesh);sedanMesh=null;
            if(sedanMaterials!=null)foreach(var mat in sedanMaterials)if(mat!=null)Destroy(mat);
            sedanMaterials=null;sedanBinding=null;sedanVertices=null;sedanAsset=null;sedanIndexBuffers=null;sedanIndexCounts=null;fragmentCoverage=null;
            if(cutObject!=null){cutObject.SetActive(false);Destroy(cutObject);}cutObject=null;
            if(cutMesh!=null)Destroy(cutMesh);cutMesh=null;
            if(cutMaterial!=null)Destroy(cutMaterial);cutMaterial=null;cutSurface=null;visibleSedanTriangles=visibleFallbackTriangles=0;
        }
    }
}
#endif
