using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using VectorLab;
using VectorLab.Research;

internal static class Program
{
    private static int failures;
    // One ordered registry for both full CI and explicitly focused runs.
    private static System.Collections.Generic.IEnumerable<(string Name,Action Run)> ResearchChecks()
    {
        yield return ("spatial-benchmark-plan",SpatialBenchmarkPlanChecks);
        yield return ("fixed-tick-clock",FixedTickClockChecks);
        yield return ("spatial-render-snapshots",SpatialRenderSnapshotChecks);
        yield return ("spatial-tire-visual",SpatialTireVisualChecks);
        yield return ("spatial-wheel-pose",SpatialWheelPoseChecks);
        yield return ("spatial-camber-traction",SpatialCamberTractionChecks);
        yield return ("spatial-tire-load-sensitivity",SpatialTireLoadSensitivityChecks);
        yield return ("spatial-tire-relaxation",SpatialTireRelaxationChecks);
        yield return ("spatial-sliding-grip",SpatialSlidingGripChecks);
        yield return ("spatial-sliding-grip-assist",SpatialSlidingGripAssistChecks);
        yield return ("spatial-tire-condition",SpatialTireConditionChecks);
        yield return ("spatial-tire-pressure",SpatialTirePressureChecks);
        yield return ("spatial-pressure-mechanics",SpatialPressureMechanicsChecks);
        yield return ("spatial-tire-integration",SpatialTireIntegrationChecks);
        yield return ("spatial-brake-thermal",SpatialBrakeThermalChecks);
        yield return ("spatial-brake-wear",SpatialBrakeWearChecks);
        yield return ("spatial-brake-hydraulics",SpatialBrakeHydraulicsChecks);
        yield return ("spatial-brake-fluid",SpatialBrakeFluidChecks);
        yield return ("spatial-brake-pressure",SpatialBrakePressureChecks);
        yield return ("spatial-abs-valve",SpatialAbsValveChecks);
        yield return ("spatial-ebd",SpatialEbdChecks);
        yield return ("spatial-esc",SpatialEscChecks);
        yield return ("spatial-esc-road-frame",SpatialEscRoadFrameChecks);
        yield return ("spatial-rsc",SpatialRscChecks);
        yield return ("spatial-rsc-road-frame",SpatialRscRoadFrameChecks);
        yield return ("spatial-rsc-brake",SpatialRscBrakeChecks);
        yield return ("spatial-rsc-comparison",()=>SpatialRscComparison(false));
        yield return ("spatial-assist-release",SpatialAssistReleaseChecks);
        yield return ("spatial-assist-failsafe",SpatialAssistFailsafeChecks);
        yield return ("spatial-assist-hud",SpatialAssistHudChecks);
        yield return ("spatial-assist-performance",()=>SpatialAssistPerformance(false));
        yield return ("spatial-assist-endurance",()=>SpatialAssistEndurance(false));
        yield return ("spatial-endurance-drive",()=>SpatialEnduranceDriveChecks.Run(false));
        yield return ("spatial-stability-comparison",()=>SpatialStabilityComparison(false));
        yield return ("spatial-road-projection",SpatialRoadProjectionChecks);
        yield return ("spatial-road-presets",SpatialRoadPresetChecks);
        yield return ("spatial-road-spawn-camera",SpatialRoadSpawnCameraChecks);
        yield return ("spatial-road-equilibrium",SpatialRoadEquilibriumChecks);
        yield return ("spatial-hill-hold",SpatialHillHoldChecks);
        yield return ("spatial-low-speed-traction",SpatialLowSpeedTractionChecks);
        yield return ("spatial-low-speed-brake-coupling",SpatialLowSpeedBrakeCouplingChecks);
        yield return ("spatial-low-speed-brake-performance",SpatialLowSpeedBrakePerformanceChecks);
        yield return ("spatial-low-speed-endurance",()=>SpatialLowSpeedEndurance(false));
        yield return ("spatial-mechanical-parking",SpatialMechanicalParkingChecks);
        yield return ("spatial-parking-drift",SpatialParkingDriftChecks);
        yield return ("spatial-parking-recovery",()=>SpatialParkingRecoveryChecks(false));
        yield return ("spatial-adaptive-countersteer",()=>SpatialAdaptiveCountersteerChecks(false));
        yield return ("spatial-drift-differential",SpatialDriftDifferentialChecks);
        yield return ("spatial-lsd-condition",SpatialLsdConditionChecks);
        yield return ("spatial-lsd-endurance",()=>SpatialLsdEnduranceChecks(false));
        yield return ("spatial-drift-mode",SpatialDriftModeChecks);
        yield return ("spatial-drift-switch",SpatialDriftSwitchChecks);
        yield return ("spatial-drift-course",SpatialDriftCourseChecks);
        yield return ("spatial-course-driver",()=>SpatialCourseDriverChecks(false));
        yield return ("spatial-course-adaptive",()=>SpatialAdaptiveCourseChecks(false));
        yield return ("spatial-drift-feedback",()=>SpatialDriftFeedbackChecks(false));
        yield return ("spatial-drift-entry",()=>SpatialDriftEntryChecks(false));
        yield return ("spatial-drift-entry-tuning",()=>SpatialDriftEntryTuningChecks(false));
        yield return ("spatial-power-drift",SpatialPowerDriftChecks.Run);
        yield return ("spatial-mixed-grip",()=>SpatialMixedGripChecks(false));
        yield return ("spatial-curb-contact",SpatialCurbContactChecks);
        yield return ("spatial-curb-ccd",SpatialCurbCcdChecks);
        yield return ("spatial-body-terrain",SpatialBodyTerrainChecks);
        yield return ("spatial-body-terrain-friction",SpatialBodyTerrainFrictionChecks);
        yield return ("spatial-body-terrain-energy",SpatialBodyTerrainEnergyChecks);
        yield return ("spatial-abs",SpatialAbsChecks);
        yield return ("spatial-tcs",SpatialTcsChecks);
        yield return ("spatial-tcs-launch-compensation",SpatialTcsLaunchCompensationChecks);
        yield return ("spatial-assist-comparison",()=>SpatialAssistComparison(false));
        yield return ("spatial-manual-transmission",SpatialManualTransmissionChecks);
        yield return ("spatial-gear-request",SpatialGearRequestChecks);
        yield return ("spatial-engine-clutch",SpatialEngineClutchChecks);
        yield return ("spatial-engine-clutch-integration",SpatialEngineClutchIntegrationChecks);
        yield return ("spatial-clutch-pedal",SpatialClutchPedalChecks);
        yield return ("spatial-engine-ignition",SpatialEngineIgnitionChecks);
        yield return ("spatial-drivetrain-losses",SpatialDrivetrainLossChecks);
        yield return ("spatial-powertrain-thermal",SpatialPowertrainThermalChecks);
        yield return ("spatial-thermal-protection",SpatialThermalProtectionChecks);
        yield return ("spatial-cooling-circuit",SpatialCoolingCircuitChecks);
        yield return ("spatial-powertrain-wear",SpatialPowertrainWearChecks);
        yield return ("spatial-cooling-damage",SpatialCoolingDamageChecks);
        yield return ("spatial-structural-powertrain",SpatialStructuralPowertrainChecks);
        yield return ("spatial-crash-drive",VectorLab.SpatialCrashDriveChecks.Run);
        yield return ("spatial-cornering",VectorLab.SpatialCorneringChecks.Run);
        yield return ("spatial-far-drive",VectorLab.SpatialFarDriveChecks.Run);
        yield return ("spatial-high-speed",VectorLab.SpatialHighSpeedChecks.Run);
        yield return ("car-specs",VectorLab.CarSpecChecks.Run);
        yield return ("car-performance",VectorLab.CarPerformanceChecks.Run);
        yield return ("car-list",VectorLab.CarCatalogChecks.Run);
        yield return ("car-lids",VectorLab.CarLidChecks.Run);
        yield return ("car-trunk",VectorLab.CarTrunkChecks.Run);
        yield return ("car-styles",VectorLab.CarStyleChecks.Run);
        yield return ("spatial-runway",VectorLab.SpatialRunwayChecks.Run);
        yield return ("spatial-runway-scenery",VectorLab.SpatialRunwaySceneryChecks.Run);
        yield return ("spatial-meadow-grass",VectorLab.SpatialMeadowGrassChecks.Run);
        yield return ("spatial-crash-settle",VectorLab.SpatialCrashSettleChecks.Run);
        yield return ("spatial-crash-cost",VectorLab.SpatialCrashCostChecks.Run);
        yield return ("car-model-file",VectorLab.CarModelChecks.RunFile);
        yield return ("car-model-skin",VectorLab.CarModelChecks.RunSkin);
        yield return ("car-model-glass",VectorLab.DrivingEffectsChecks.CarGlass);
        yield return ("car-panels",VectorLab.CarPanelChecks.Run);
        yield return ("spatial-wheel-cabin",VectorLab.SpatialWheelCabinChecks.Run);
        yield return ("effects-marks",VectorLab.DrivingEffectsChecks.Marks);
        yield return ("effects-sparks",VectorLab.DrivingEffectsChecks.Sparks);
        yield return ("effects-glass",VectorLab.DrivingEffectsChecks.Glass);
        yield return ("effects-parity",VectorLab.DrivingEffectsChecks.Parity);
        yield return ("effects-recenter",VectorLab.DrivingEffectsChecks.Recenter);
        yield return ("spatial-terrain",VectorLab.SpatialTerrainChecks.Run);
        yield return ("spatial-meadow",VectorLab.SpatialMeadowChecks.Run);
        yield return ("spatial-obstacle-field",VectorLab.SpatialObstacleFieldChecks.Run);
        yield return ("spatial-crash-rebound",VectorLab.SpatialCrashReboundChecks.Run);
        yield return ("axial-force-kernel",()=>VectorLab.Research.AxialForceChecks.Run(VectorLab.Research.ManagedAxialForceKernel.Instance,"managed"));
        yield return ("spatial-powertrain-hud",SpatialPowertrainHudChecks);
        yield return ("spatial-analog-input",SpatialAnalogInputChecks);
        yield return ("spatial-gamepad-profile",SpatialGamepadProfileChecks);
        yield return ("spatial-multi-device-input",SpatialMultiDeviceInputChecks);
        yield return ("spatial-axis-calibration",SpatialAxisCalibrationChecks);
        yield return ("spatial-h-pattern",SpatialHPatternChecks);
        yield return ("spatial-force-feedback",SpatialForceFeedbackChecks);
        yield return ("spatial-gamepad-rumble",SpatialGamepadRumbleChecks.Run);
        yield return ("xinput-pads",XInputPadsChecks.Run);
        yield return ("menu-settings-format",VectorLab.GameMenuChecks.Format);
        yield return ("menu-settings-files",VectorLab.GameMenuChecks.Files);
        yield return ("menu-bindings",VectorLab.GameMenuChecks.Bindings);
        yield return ("menu-input",VectorLab.GameMenuChecks.Input);
        yield return ("pad-feel",VectorLab.PadFeelChecks.Run);
        yield return ("menu-camera",VectorLab.GameMenuChecks.Camera);
        yield return ("menu-picture",VectorLab.GameMenuChecks.Picture);
        yield return ("menu-navigation",VectorLab.GameMenuChecks.Navigation);
        yield return ("menu-sounds",VectorLab.GameMenuChecks.Sounds);
        yield return ("driving-synth",VectorLab.DrivingSynthChecks.Run);
        yield return ("cabin-balance",VectorLab.DrivingSynthChecks.Cabin);
        yield return ("driving-one-side-kerb",VectorLab.DrivingSoundEventChecks.Kerb);
        yield return ("driving-sound-places",VectorLab.DrivingPlaceChecks.Run);
        yield return ("sound-relay",VectorLab.DrivingPlaceChecks.Relay);
        yield return ("sound-captions",VectorLab.DrivingSoundEventChecks.Captions);
        yield return ("map-horizon",VectorLab.MapHorizonChecks.Run);
        yield return ("headlight-damage",VectorLab.DrivingEffectsChecks.Headlights);
        yield return ("menu-notices",VectorLab.GameMenuChecks.Notices);
        yield return ("menu-text",VectorLab.GameMenuChecks.Text);
        yield return ("spatial-feedback-output",SpatialFeedbackOutputChecks);
        yield return ("spatial-ffb-discovery-abi",SpatialFfbDiscoveryChecks);
        yield return ("spatial-native-virtual-profile",SpatialNativeVirtualProfileChecks);
        yield return ("spatial-ffb-profile-store",SpatialFfbProfileStoreChecks);
        yield return ("longitudinal-strict",LongitudinalPowertrainChecks.RunStrict);
        yield return ("integrated-workload-baseline",IntegratedWorkloadBaseline);
        yield return ("bounds-predicate",BoundsPredicateChecks);
        yield return ("integrated-bounds-equivalence",()=>IntegratedBoundsEquivalence(false));
        yield return ("integrated-local-energy-equivalence",()=>IntegratedBoundsEquivalence(true));
        yield return ("integrated-local-all-energy-equivalence",()=>IntegratedBoundsEquivalence(true,true));
        yield return ("integrated-travel-cache-equivalence",()=>IntegratedBoundsEquivalence(true,true,true));
        yield return ("integrated-bounds-cache-equivalence",()=>IntegratedBoundsEquivalence(true,true,true,true));
        yield return ("panel-density-scaling",PanelDensityScaling);
        yield return ("refined-front-topology",RefinedFrontTopology);
        yield return ("refined-front-response",()=>RefinedFrontResponse());
        yield return ("refined-front-bend-sensitivity",()=>RefinedFrontResponse(true));
        yield return ("front-panel-elastic-assay",FrontPanelElasticAssay);
        yield return ("refined-front-elastic-matched-response",()=>RefinedFrontResponse(false,true));
        yield return ("refined-cabin-topology",RefinedCabinTopology);
        foreach(int side in new[]{0,-1,1})yield return ($"refined-cabin-impact-{side}",()=>RefinedCabinImpact(side));
        yield return ("refined-roof-impact",()=>RefinedRoofImpact());
        yield return ("refined-workload",RefinedWorkload);
        yield return ("refined-preset-contract",RefinedPresetContract);
        yield return ("refined-substep-envelope",()=>RefinedSubstepEnvelope());
        yield return ("refined-independent-substep-envelope",()=>RefinedSubstepEnvelope(true));
        yield return ("refined-static-bounds-envelope",()=>RefinedSubstepEnvelope(false,true));
        yield return ("refined-independent-static-bounds-envelope",()=>RefinedSubstepEnvelope(true,true));
        yield return ("refined-bend-reuse-envelope",()=>RefinedSubstepEnvelope(false,true,true));
        yield return ("refined-independent-bend-reuse-envelope",()=>RefinedSubstepEnvelope(true,true,true));
        yield return ("refined-operating-point",RefinedOperatingPointChecks.Run);
        yield return ("refined-skin-workload",RefinedSkinWorkloadChecks.Run);
        yield return ("refined-material-guard",RefinedMaterialGuard);
        yield return ("refined-stage-profile",()=>RefinedStageProfile());
        yield return ("refined-static-bounds-stage-profile",()=>RefinedStageProfile(true));
        yield return ("bend-geometry-reuse-guards",BendGeometryReuseGuards);
        yield return ("refined-bend-geometry-workload",()=>RefinedStageProfile(true,true));
        yield return ("static-box-bounds-guards",StaticBoxBoundsGuards);
        yield return ("refined-static-box-workload",()=>RefinedStaticBoxWorkload());
        yield return ("static-plane-separated-guards",StaticPlaneSeparatedGuards);
        yield return ("refined-static-plane-workload",()=>RefinedStaticBoxWorkload(true));
        yield return ("parallel-axial-geometry",ParallelAxialGeometry);
        yield return ("pristine-axial-strain-parity",PristineAxialStrainParity);
        yield return ("axial-geometry-kernel",()=>AxialGeometryChecks.Run(ManagedAxialGeometryKernel.Instance));
        yield return ("shared-patch-guards",()=>SharedPatchGuards());
        yield return ("direct-patch-guards",()=>SharedPatchGuards(true));
        yield return ("grouped-travel-guards",GroupedTravelGuards);
        yield return ("town-map",VectorLab.CityChecks.Map);
        yield return ("town-shapes",VectorLab.CityChecks.Shapes);
        yield return ("town-switch",VectorLab.CityChecks.Switch);
        yield return ("town-rebuilt",VectorLab.RebuiltStreetChecks.Run);
        yield return ("town-seoul-map",VectorLab.CityChecks.SeoulMap);
        yield return ("town-seoul-layout",VectorLab.CityChecks.SeoulLayout);
        yield return ("town-seoul-traffic",VectorLab.CityChecks.SeoulTraffic);
        yield return ("town-seoul-ring",VectorLab.CityChecks.SeoulRing);
        yield return ("town-seoul-errands",VectorLab.CityChecks.SeoulErrands);
        yield return ("outer-shape",VectorLab.OuterLandChecks.Shape);yield return ("outer-slopes",VectorLab.OuterLandChecks.Slopes);yield return ("outer-lanes",VectorLab.OuterLandChecks.Lanes);yield return ("outer-starts",VectorLab.OuterLandChecks.Stands);yield return ("outer-guides",VectorLab.OuterLandChecks.Guides);yield return ("outer-scenery",VectorLab.OuterSceneryChecks.Run);
        yield return ("town-kerb",VectorLab.CityChecks.Kerb);
        yield return ("town-traffic",VectorLab.CityChecks.Traffic);
        yield return ("town-ring",VectorLab.CityChecks.Ring);
        yield return ("town-crash",VectorLab.CityChecks.Crash);
        yield return ("town-poles",VectorLab.CityChecks.Poles);
        yield return ("town-pole-rest",VectorLab.CityChecks.PolesRest);
        yield return ("car-chimes",VectorLab.CarChimeChecks.Run);
        yield return ("car-radio",VectorLab.CarRadioChecks.Run);
        yield return ("town-parking",VectorLab.CityChecks.Parking);
        yield return ("street-hidden",VectorLab.StreetLifeChecks.Hidden);
        yield return ("street-player",VectorLab.StreetLifeChecks.PlayerYields);
        yield return ("street-standoff",VectorLab.StreetLifeChecks.Standoff);
        yield return ("street-foot",VectorLab.StreetLifeChecks.OnFoot);
        yield return ("street-people",VectorLab.StreetLifeChecks.People);
        yield return ("street-unseen",VectorLab.StreetLifeChecks.Unseen);
        yield return ("day-noon",VectorLab.DayChecks.Noon);
        yield return ("day-night",VectorLab.DayChecks.Night);
        yield return ("day-driveway",VectorLab.DayChecks.Driveway);
        yield return ("day-same",VectorLab.DayChecks.Same);
        yield return ("day-city",VectorLab.DayChecks.City);
        yield return ("day-slow",VectorLab.DayChecks.Slow);
        yield return ("day-looks",VectorLab.DayChecks.Looks);
        yield return ("street-pavement",VectorLab.PavementChecks.Run);
        yield return ("door-push",VectorLab.DoorPushChecks.Run);
        yield return ("things-held",VectorLab.HeldChecks.Run);
        yield return ("driveways-clear",VectorLab.DrivewayChecks.Run);
        yield return ("purpose-town",VectorLab.PurposeChecks.Town);
        yield return ("purpose-seoul",VectorLab.PurposeChecks.Seoul);
        yield return ("citizens-town",VectorLab.CitizenChecks.Town);
        yield return ("seoul-underpasses",VectorLab.CitizenChecks.Underpasses);
        yield return ("citizens-fallen",VectorLab.CitizenCareChecks.Fallen);
        yield return ("citizens-player",VectorLab.CitizenCareChecks.Player);
        yield return ("citizens-rain",VectorLab.CitizenCareChecks.Rain);
        yield return ("citizens-doors",VectorLab.CitizenCareChecks.Doors);
        yield return ("citizens-share",VectorLab.CitizenHoursChecks.Share);
        yield return ("citizens-commute",VectorLab.CitizenHoursChecks.Commute);
        yield return ("citizens-seoul",VectorLab.CitizenChecks.Seoul);
        yield return ("foot-bridges",VectorLab.FootChecks.Bridges);
        yield return ("foot-walk",VectorLab.FootChecks.Walk);
        yield return ("foot-jump",VectorLab.FootChecks.Jump);
        yield return ("bag",VectorLab.BagChecks.Run);
        yield return ("foot-body",VectorLab.FootChecks.Body);
        yield return ("living-body",VectorLab.LivingBodyChecks.Body);
        yield return ("living-body-pinned",VectorLab.LivingBodyChecks.Pinned);
        yield return ("living-body-foot",VectorLab.LivingBodyChecks.Foot);
        yield return ("living-body-town",VectorLab.LivingBodyChecks.Town);
        yield return ("foot-doors",VectorLab.FootChecks.Doors);
        yield return ("foot-town",VectorLab.FootChecks.Town);
        yield return ("foot-traffic",VectorLab.FootChecks.Traffic);
        yield return ("foot-parking",VectorLab.FootChecks.Parking);
        yield return ("foot-hill",VectorLab.FootChecks.Hill);
        yield return ("rain-road",VectorLab.WeatherChecks.Road);
        yield return ("rain-sound",VectorLab.WeatherChecks.Sound);
        yield return ("sky-clock",VectorLab.SkyChecks.Clock);
        yield return ("sky-weather",VectorLab.SkyChecks.Front);
        yield return ("sky-grip",VectorLab.SkyChecks.Grip);
        yield return ("sky-settings",VectorLab.SkyChecks.Settings);
        yield return ("ground-water",VectorLab.WeatherLookChecks.Water);
        yield return ("puddle-braking",VectorLab.WeatherLookChecks.PuddleBraking);
        yield return ("cabin-mist",VectorLab.WeatherLookChecks.Mist);
        yield return ("eye-adaptation",VectorLab.WeatherLookChecks.Eyes);
        yield return ("true-sizes",VectorLab.WeatherLookChecks.Sizes);
        yield return ("wiped-area",VectorLab.WeatherLookChecks.Wiped);
        yield return ("gear-lever",VectorLab.ControlsChecks.Lever);
        yield return ("car-switches",VectorLab.ControlsChecks.Switches);
        yield return ("car-wipers",VectorLab.ControlsChecks.Blades);
        yield return ("car-horn",VectorLab.ControlsChecks.Horn);
        yield return ("car-mirrors",VectorLab.ControlsChecks.Mirrors);
        yield return ("car-glass-drops",VectorLab.ControlsChecks.Drops);
        yield return ("car-cabin",VectorLab.ControlsChecks.Cabin);
        yield return ("cabin-trim",VectorLab.CabinTrimChecks.Run);
        yield return ("driver-seat",VectorLab.CockpitChecks.Seat);
        yield return ("mirror-fields",VectorLab.CockpitChecks.Fields);
        yield return ("overtaking-view",VectorLab.CockpitChecks.Overtaking);
        yield return ("car-power",VectorLab.CockpitChecks.Current);
        yield return ("car-windows",VectorLab.CockpitChecks.Openings);
        yield return ("driving-alerts",VectorLab.DrivingUxChecks.Alerts);
        yield return ("drift-practice",VectorLab.DrivingUxChecks.Practice);
        yield return ("camera-lead",VectorLab.DrivingUxChecks.Lead);
        yield return ("surface-marks",VectorLab.DrivingUxChecks.Surfaces);
        yield return ("body-wobble-probe",VectorLab.BodyWobbleChecks.Probe);
        yield return ("wheel-loss-probe",VectorLab.WheelLossChecks.Probe);
        yield return ("dent-probe",VectorLab.BodyWobbleChecks.DentProbe);
        yield return ("town-body",VectorLab.TownBodyChecks.Alone);
        yield return ("town-kinds",VectorLab.TownKindsChecks.Run);
        yield return ("town-weights",VectorLab.TownWeightChecks.Run);
        yield return ("town-body-cost",VectorLab.TownBodyChecks.Cost);
        yield return ("town-body-traffic",VectorLab.TownBodyChecks.Traffic);
        yield return ("town-body-crash",VectorLab.TownBodyChecks.Crash);
        yield return ("town-drivers",VectorLab.TownDriverChecks.Trips);
        yield return ("car-parks",VectorLab.CarParkChecks.Ways);
        yield return ("car-park-drive",VectorLab.CarParkChecks.Drive);
        yield return ("car-electrics",VectorLab.CarElectricsChecks.Run);
        yield return ("car-engine-harm",VectorLab.EngineHarmChecks.Run);
        yield return ("body-wobble",VectorLab.BodyWobbleChecks.Run);
        yield return ("wheel-loss",VectorLab.WheelLossChecks.Run);
        yield return ("road-drift",VectorLab.RoadDriftChecks.Run);
        yield return ("road-drift-probe",VectorLab.RoadDriftChecks.Probe);
        yield return ("landing-probe",VectorLab.LandingChecks.Probe);
        yield return ("shop-rooms-clear",VectorLab.TownEdgeChecks.Rooms);
        yield return ("rain-shelter",VectorLab.RainShelterChecks.Run);yield return ("town-hill",VectorLab.HillChecks.Run);yield return ("town-schools",VectorLab.DowntownChecks.Schools);yield return ("town-landmarks",VectorLab.DowntownChecks.Landmarks);yield return ("town-yards",VectorLab.DowntownChecks.Yards);yield return ("town-centre",VectorLab.DowntownChecks.Centre);yield return ("metro-designs",VectorLab.MetroChecks.Designs);yield return ("faces-rule",VectorLab.FaceLayerChecks.Rule);yield return ("faces-town",VectorLab.FaceLayerChecks.Town);yield return ("faces-seoul",VectorLab.FaceLayerChecks.Seoul);yield return ("room-view",VectorLab.RoomViewChecks.Town);yield return ("room-view-seoul",VectorLab.RoomViewChecks.Seoul);
        yield return ("tower-visitors",VectorLab.HillChecks.Visitors);yield return ("taxi-outside",VectorLab.DispatchChecks.TaxiOutside);yield return ("taxi-rides",VectorLab.TaxiChecks.Run);yield return ("taxi-rides-other",VectorLab.TaxiChecks.Other);
        yield return ("taxi-stands",VectorLab.StandChecks.Places);yield return ("taxi-stands-rows",VectorLab.StandChecks.Rows);yield return ("taxi-stands-player",VectorLab.StandChecks.Player);yield return ("taxi-stands-tower",VectorLab.StandChecks.Tower);
        yield return ("town-hill-drive",VectorLab.HillChecks.Drive);
        yield return ("town-tower",VectorLab.TowerChecks.Run);
        yield return ("far-town",VectorLab.TownEdgeChecks.Beyond);
        yield return ("foot-arms",VectorLab.ArmRoomChecks.Run);
        yield return ("car-filler",VectorLab.FuelFillerChecks.Run);
        yield return ("car-fuel-hold",VectorLab.FuelHoldChecks.Run);
        yield return ("landing",VectorLab.LandingChecks.Run);
        yield return ("rolled-car",VectorLab.RolledCarChecks.Run);
        yield return ("wreck-rest",VectorLab.WreckRestChecks.Run);
        yield return ("brake-trigger",VectorLab.BrakeTriggerChecks.Run);
        yield return ("steer-speed",VectorLab.SteerSpeedChecks.Run);
        yield return ("foot-slip",VectorLab.FootSlipChecks.Run);
        yield return ("foot-steps",VectorLab.FootStepsChecks.Run);
        yield return ("foot-townspeople",VectorLab.WalkerMotionChecks.Run);
        yield return ("car-boarding",VectorLab.CarBoardingChecks.Run);
        yield return ("circuit-shape",VectorLab.CircuitChecks.Shape);
        yield return ("circuit-ground",VectorLab.CircuitChecks.Ground);
        yield return ("circuit-scenery",VectorLab.CircuitChecks.Scenery);
        yield return ("circuit-clock",VectorLab.CircuitChecks.Clock);
        yield return ("circuit-lap",VectorLab.CircuitChecks.Lap);
        yield return ("circuit-edge",VectorLab.CircuitChecks.Edge);
        yield return ("fuel",VectorLab.FuelChecks.Run);
        yield return ("fuel-drive",VectorLab.FuelChecks.Drive);
        yield return ("fuel-station",VectorLab.FuelChecks.Station);
        yield return ("coasting",VectorLab.CoastingChecks.Run);
        yield return ("coasting-probe",VectorLab.CoastingChecks.Probe);
        yield return ("crash-roll",VectorLab.CrashRollChecks.Run);
        yield return ("car-worker",VectorLab.CarWorkerChecks.Run);
        yield return ("crash-roll-probe",VectorLab.CrashRollChecks.Probe);
        yield return ("road-car",VectorLab.RoadCarChecks.Run);
        yield return ("picture-rates",VectorLab.RoadCarChecks.PictureRates);
        yield return ("course-signs",VectorLab.DrivingUxChecks.Signs);
        yield return ("camera-follow",VectorLab.ControlsChecks.Follow);
        yield return ("camera-shake",VectorLab.ControlsChecks.Shake);
        yield return ("screen-motion",VectorLab.ScreenMotionChecks.Run);
        yield return ("control-settings",VectorLab.ControlsChecks.Settings);
        yield return ("rain-traffic",VectorLab.WeatherChecks.Traffic);
        yield return ("traffic-network",VectorLab.TrafficChecks.Network);
        yield return ("traffic-route",VectorLab.TrafficChecks.Route);
        yield return ("traffic-spatial-hash",VectorLab.TrafficChecks.SpatialHash);
        yield return ("traffic-bends",VectorLab.TrafficChecks.Bends);
        yield return ("traffic-overtake",VectorLab.TrafficChecks.Overtake);
        yield return ("traffic-deadlock",VectorLab.TrafficChecks.Deadlock);
        yield return ("traffic-cut-in",VectorLab.TrafficChecks.CutIns);
        yield return ("traffic-simulation",VectorLab.TrafficChecks.TenMinutes);
        yield return ("traffic-dense",VectorLab.TrafficChecks.Dense);
        yield return ("traffic-flow",VectorLab.TrafficFlowChecks.Flow);yield return ("traffic-player-blocks",VectorLab.TrafficFlowChecks.Player);yield return ("traffic-person-stands",VectorLab.TrafficFlowChecks.Person);
        yield return ("traffic-blocked",VectorLab.TrafficMannersChecks.Blocked);
        yield return ("town-places",VectorLab.TownPeopleChecks.Places);
        yield return ("town-venues",VectorLab.VenueChecks.Places);
        yield return ("town-shops-inside",VectorLab.VenueChecks.Shops);
        yield return ("town-trade",VectorLab.VenueChecks.Trade);
        yield return ("town-staff",VectorLab.VenueChecks.StaffAgents);
        yield return ("town-drive-thru",VectorLab.VenueChecks.Lanes);
        yield return ("town-stairs",VectorLab.VenueChecks.Stairs);
        yield return ("town-entrances",VectorLab.VenueChecks.Entrances);
        yield return ("metro-train",VectorLab.MetroChecks.Train);
        yield return ("metro-walk",VectorLab.MetroChecks.Walk);
        yield return ("metro-view",VectorLab.MetroChecks.View);
        yield return ("metro-people",VectorLab.MetroChecks.People);
        yield return ("metro-sounds",VectorLab.MetroChecks.Sounds);
        yield return ("guide-words",VectorLab.TownGuideChecks.Words);
        yield return ("phone-os",VectorLab.PhoneChecks.Run);
        yield return ("dispatch-gather",VectorLab.DispatchChecks.Gather);yield return ("dispatch-settles",VectorLab.DispatchChecks.Settles);yield return ("dispatch-refuses",VectorLab.DispatchChecks.Refuses);yield return ("dispatch-nothing",VectorLab.DispatchChecks.Nothing);yield return ("dispatch-assault",VectorLab.DispatchChecks.Assault);yield return ("dispatch-crash",VectorLab.DispatchChecks.Crash);yield return ("rides-taxi",RideQualityChecks.Taxis);yield return ("rides-taxi-too",RideQualityChecks.TaxisToo);yield return ("rides-buses",RideQualityChecks.Buses);yield return ("sorry-stops",SorryChecks.Stops);yield return ("sorry-ward",SorryChecks.Ward);yield return ("sorry-flees",SorryChecks.Flees);yield return ("sorry-twice",SorryChecks.Twice);yield return ("sorry-dented",SorryChecks.Dented);yield return ("dispatch-taxi",VectorLab.DispatchChecks.Taxi);yield return ("dispatch-taxi-turns",VectorLab.DispatchChecks.TaxiTurns);yield return ("dispatch-taxi-town",VectorLab.DispatchChecks.TaxiTown);yield return ("dispatch-valet",VectorLab.DispatchChecks.Valet);yield return ("dispatch-tow",VectorLab.DispatchChecks.Tow);yield return ("dispatch-tow-parked",VectorLab.DispatchChecks.TowParked);yield return ("dispatch-tow-parked-wrong",VectorLab.DispatchChecks.TowParkedWrong);yield return ("dispatch-tow-askew",VectorLab.DispatchChecks.TowAskew);yield return ("dispatch-tow-across",VectorLab.DispatchChecks.TowAcross);yield return ("dispatch-tow-wrong-way",VectorLab.DispatchChecks.TowWrongWay);yield return ("dispatch-tow-wall",VectorLab.DispatchChecks.TowWall);yield return ("dispatch-tow-beside",VectorLab.DispatchChecks.TowBeside);yield return ("dispatch-lights",VectorLab.DispatchChecks.Lights);yield return ("dispatch-skips",VectorLab.DispatchChecks.Skips);yield return ("dispatch-waits",VectorLab.DispatchChecks.Waits);yield return ("dispatch-waits-too",VectorLab.DispatchChecks.WaitsToo);yield return ("dispatch-brought",VectorLab.DispatchChecks.Brought);yield return ("dispatch-brought-too",VectorLab.DispatchChecks.BroughtToo);yield return ("dispatch-east",VectorLab.DispatchChecks.EastHelp);yield return ("dispatch-east-rides",VectorLab.DispatchChecks.EastRides);
        yield return ("town-guide",VectorLab.TownGuideChecks.Ways);yield return ("bus-lines",VectorLab.BusChecks.Lines);yield return ("bus-rides",VectorLab.BusChecks.Rides);yield return ("bus-runs",VectorLab.BusChecks.Runs);yield return ("bus-nights",VectorLab.BusChecks.Nights);yield return ("bus-size",VectorLab.BusChecks.Size);
            yield return ("autopilot-country",VectorLab.AutopilotChecks.Country);yield return ("autopilot-airport",VectorLab.AutopilotChecks.Airport);yield return ("autopilot-village",VectorLab.AutopilotChecks.Village);yield return ("autopilot-car-park",VectorLab.AutopilotChecks.CarPark);yield return ("autopilot-road",VectorLab.AutopilotChecks.Along);yield return ("autopilot-road-others",VectorLab.AutopilotChecks.AlongOthers);yield return ("autopilot-places",VectorLab.AutopilotChecks.To);yield return ("autopilot-places-others",VectorLab.AutopilotChecks.ToOthers);yield return ("autopilot-changes",VectorLab.AutopilotChecks.Changes);yield return ("autopilot-speeds",VectorLab.AutopilotChecks.Speeds);yield return ("autopilot-kerb",VectorLab.AutopilotChecks.Kerb);yield return ("foot-ways",VectorLab.BusChecks.Ways);
        yield return ("town-picture",VectorLab.TownGuideChecks.Picture);
        yield return ("town-facing",VectorLab.TownGuideChecks.Facing);
        yield return ("town-people",VectorLab.TownPeopleChecks.Life);
        yield return ("frame-look",VectorLab.FrameLookChecks.Run);
        yield return ("traffic-errands",VectorLab.TrafficMannersChecks.Errands);
        foreach(int side in new[]{0,-1,1})yield return ($"refined-combined-impact-{side}",()=>RefinedCabinImpact(side,true));
        yield return ("refined-combined-roof",()=>RefinedRoofImpact(true));
    }
    // Independent launch and brake trials. This is a numerical research
    // benchmark, not a calibrated tire test or a Unity frame-time benchmark.
    private static void SpatialAssistComparison(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        const float dt=RefinedSpatialDrivingSession.Dt;
        int launchLimit=extended?360:24,brakeLimit=extended?600:24,settle=24;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-assist-"+(extended?"extended":"ci");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var samples=new StreamWriter(prefix+"-ticks.csv");
        summary.WriteLine("grip,phase,abs,tcs,initial_forward_m_s,initial_horizontal_m_s,ticks,seconds,path_m,final_forward_m_s,final_horizontal_m_s,stop_confirmed,peak_slip,mean_slip,slip_samples,locked_wheel_samples,peak_abs_roll_deg,peak_abs_pitch_deg,peak_lateral_m,abs_interventions,tcs_interventions,drive_work_j,brake_loss_j,tire_loss_j,peak_momentum_residual_ns");
        samples.WriteLine("grip,phase,abs,tcs,tick,seconds,forward_m_s,horizontal_m_s,path_m,lateral_m,roll_deg,pitch_deg,peak_slip,slip_sum,slip_samples,locked_wheels,abs_interventions,tcs_interventions,drive_work_j,brake_loss_j,tire_loss_j,momentum_residual_ns");
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double a?a.ToString("R",CultureInfo.InvariantCulture):
            x is float b?b.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        double HorizontalSpeed(RefinedSpatialDrivingSession s)
        {
            var v=s.Rig.Solver.Momentum()/s.Rig.SprungMass;
            return Math.Sqrt((double)v.x*v.x+(double)v.z*v.z);
        }
        int rows=0,absTotal=0,tcsTotal=0;
        foreach(float grip in new[]{1f,.15f})
        foreach(bool braking in new[]{false,true})
        {
            RefinedSpatialDrivingSession reference=null;
            foreach(int mode in new[]{0,1,2,3})
            {
                bool abs=(mode&1)!=0,tcs=(mode&2)!=0;
                // Flat, wheel-only analytic surface; avoid mixing the
                // independent experimental body terrain response into results.
                var road=new RefinedSpatialRoad(grip:grip);
                var session=new RefinedSpatialDrivingSession(road:road,experimentalAbs:abs,experimentalTcs:tcs);
                if(braking)
                {
                    // Same 8 m/s translational seed with initially zero spin,
                    // then identical unpowered coast to let tire spin build.
                    for(int i=0;i<session.Rig.Model.NodeCount;i++)
                    {
                        var n=session.Rig.Model.Node(i);
                        if(!n.Fixed)session.Rig.Solver.ApplyImpulse(i,Vector3.forward*(n.Mass*8));
                    }
                    for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,
                        Vector3.forward*(RefinedSpatialSuspension.WheelMass*8));
                    for(int i=0;i<settle;i++)session.Step(default);
                }
                // Reference is never advanced, to compare the complete
                // starting state across all four modes.
                if(reference==null)
                {
                    reference=new RefinedSpatialDrivingSession(road:road);
                    if(braking)
                    {
                        for(int i=0;i<reference.Rig.Model.NodeCount;i++)
                        {
                            var n=reference.Rig.Model.Node(i);
                            if(!n.Fixed)reference.Rig.Solver.ApplyImpulse(i,Vector3.forward*(n.Mass*8));
                        }
                        for(int i=0;i<4;i++)reference.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,
                            Vector3.forward*(RefinedSpatialSuspension.WheelMass*8));
                        for(int i=0;i<settle;i++)reference.Step(default);
                    }
                }
                SpatialBenchmarkPlan.RequireAxialParity(reference,session);
                double startForward=session.ForwardSpeed,startHorizontal=HorizontalSpeed(session);
                Require(!braking||startForward>2,"Matched moving brake seed");
                var initial=session.Center;var previous=initial;
                string phase=braking?"brake":"launch";
                int count=0,slow=0,slipSamples=0,locked=0,absCount=0,tcsCount=0;
                double path=0,peakSlip=0,slipSum=0,peakRoll=0,peakPitch=0,peakLateral=0,drive=0,brake=0,tire=0,peakResidual=0;
                bool stopped=false;
                int horizon=braking?brakeLimit:launchLimit;
                for(int k=0;k<horizon;k++)
                {
                    var before=session.Rig.Momentum();
                    var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:!braking,brake:braking));
                    var residual=session.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
                    double error=residual.magnitude;
                    Require(Finite(error)&&error<.2&&tick.TireLoss>=-1e-7&&tick.BrakeLoss>=-1e-7&&
                        tick.MaxAngularResidual<1e-6&&tick.DifferentialLoss>=-1e-7&&tick.MaxDifferentialResidual<1e-6,"Assist benchmark physics audit");
                    Require((abs&&braking||tick.AbsInterventions==0)&&(tcs&&!braking||tick.TcsInterventions==0),"Assist phase/option isolation");
                    var center=session.Center;var travel=center-previous;previous=center;
                    path+=Math.Sqrt((double)travel.x*travel.x+(double)travel.z*travel.z);
                    double lateral=center.x-initial.x,horizontal=HorizontalSpeed(session),forward=session.ForwardSpeed;
                    var attitude=session.Rig.Attitude();
                    Require(Finite(path)&&Finite(horizontal)&&Finite(forward)&&Finite(lateral)&&
                        Finite(attitude.RollDegrees)&&Finite(attitude.PitchDegrees),"Finite assist motion");
                    double tickPeak=0,tickSum=0;int tickSamples=0,tickLocked=0;
                    for(int i=braking?0:2;i<4;i++)
                    {
                        var corner=(RefinedSuspensionSupport.Corner)i;
                        var contact=session.Rig.EvaluateRoad(corner,road);
                        if(!contact.Attached||contact.GroundForce<=0)continue;
                        // Flat road, zero steer: WheelHeading matches the
                        // horizontal tire rail direction. End-of-tick samples,
                        // not maxima of the internal 480 Hz coupling slices.
                        double u=Vector3.Dot(session.Rig.HubVelocity(corner),session.Rig.WheelHeading(corner));
                        double rim=RefinedUnsprungSuspension.Radius*session.Rig.AngularSpeed(corner);
                        double scale=Math.Max(RefinedTireFriction.SpeedFloor,Math.Max(Math.Abs(u),Math.Abs(rim)));
                        if(Math.Max(Math.Abs(u),Math.Abs(rim))<RefinedTireFriction.SpeedFloor)continue;
                        double slip=Math.Abs(rim-u)/scale;
                        Require(Finite(slip)&&slip<=2+1e-9,"Finite normalized slip");
                        tickPeak=Math.Max(tickPeak,slip);tickSum+=slip;tickSamples++;
                        if(braking&&Math.Abs(u)>=2&&Math.Abs(rim)<=.1*Math.Abs(u))tickLocked++;
                    }
                    count++;peakSlip=Math.Max(peakSlip,tickPeak);slipSum+=tickSum;slipSamples+=tickSamples;locked+=tickLocked;
                    peakRoll=Math.Max(peakRoll,Math.Abs(attitude.RollDegrees));peakPitch=Math.Max(peakPitch,Math.Abs(attitude.PitchDegrees));
                    peakLateral=Math.Max(peakLateral,Math.Abs(lateral));peakResidual=Math.Max(peakResidual,error);
                    absCount+=tick.AbsInterventions;tcsCount+=tick.TcsInterventions;
                    drive+=tick.DriveWork;brake+=tick.BrakeLoss;tire+=tick.TireLoss;
                    samples.WriteLine(Csv(grip,phase,abs?1:0,tcs?1:0,count,count*(double)dt,forward,horizontal,path,lateral,
                        attitude.RollDegrees,attitude.PitchDegrees,tickPeak,tickSum,tickSamples,tickLocked,tick.AbsInterventions,tick.TcsInterventions,
                        tick.DriveWork,tick.BrakeLoss,tick.TireLoss,error));
                    // Count a stop only after 12 consecutive ticks below
                    // 0.5 m/s horizontal sprung-body speed, not a sign flip.
                    if(braking)
                    {
                        slow=horizontal<=.5?slow+1:0;
                        if(slow>=12){stopped=true;break;}
                    }
                }
                Require(count>0&&count<=horizon&&(!stopped||braking)&&Finite(drive)&&Finite(brake)&&Finite(tire),"Assist trial completeness");
                summary.WriteLine(Csv(grip,phase,abs?1:0,tcs?1:0,startForward,startHorizontal,count,count*(double)dt,path,
                    session.ForwardSpeed,HorizontalSpeed(session),stopped?1:0,peakSlip,slipSamples==0?0:slipSum/slipSamples,
                    slipSamples,locked,peakRoll,peakPitch,peakLateral,absCount,tcsCount,drive,brake,tire,peakResidual));
                summary.Flush();samples.Flush();rows++;absTotal+=absCount;tcsTotal+=tcsCount;
                Console.WriteLine(Csv("VECTOR LAB ASSIST TRIAL",grip,phase,abs?1:0,tcs?1:0,count,path,session.ForwardSpeed,stopped?1:0,absCount,tcsCount));
            }
        }
        Require(rows==16&&absTotal>0&&tcsTotal>0,"Assist matrix and intervention coverage");
        Console.WriteLine("VECTOR LAB SPATIAL ASSIST COMPARISON PASS | "+rows+" trials; "+prefix+"-summary.csv");
    }

    private sealed class FeedbackTestTransport : ISpatialFeedbackTransport
    {
        public string DeviceIdentity {get;set;}="wheel";
        public bool Connected {get;set;}=true;
        public bool SupportsIndependentLease {get;set;}=true;
        public bool RejectWrite,ThrowWrite,RejectStop;
        public int Writes,Stops;
        public bool TryStart(double leaseSeconds)=>true;
        public bool TryWrite(double normalizedTorque,double leaseSeconds)
        {Writes++;if(ThrowWrite)throw new InvalidOperationException("write");return !RejectWrite;}
        public bool TryStop(){Stops++;return !RejectStop;}
    }
    private static void SpatialFfbProfileStoreChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var instance=Guid.NewGuid();var product=Guid.NewGuid();
        var profile=new SpatialFfbVirtualProfile(instance,product,true,.125);
        var store=new SpatialFfbProfileStore();
        Require(store.Set(profile)&&store.Count==1,"Store");
        Require(SpatialFfbProfileStore.TryDecode(store.Encode(),out var restored)&&restored.TryGet(instance,product,out var p)&&p.Inverted&&p.Gain==.125,"Round trip");
        Require(!restored.TryGet(instance,Guid.NewGuid(),out _),"Exact GUID pair");
        var draft=restored.Copy();Require(draft.Remove(instance,product)&&restored.Count==1,"Draft isolation");
        Require(!SpatialFfbProfileStore.TryDecode(store.Encode()+"|"+store.Encode().Substring(2),out var invalid)&&invalid.Count==0,"Duplicate rejected");
        Require(!SpatialFfbProfileStore.TryDecode(store.Encode().Replace("0.125","NaN"),out invalid)&&invalid.Count==0,"NaN rejected");
        Require(!SpatialFfbProfileStore.TryDecode("2",out invalid)&&invalid.Count==0,"Future version rejected");
        for(int i=1;i<SpatialFfbProfileStore.Capacity;i++)Require(store.Set(new SpatialFfbVirtualProfile(Guid.NewGuid(),product,false,.1)),"Capacity");
        Require(!store.Set(new SpatialFfbVirtualProfile(Guid.NewGuid(),product,false,.1))&&store.Count==16,"No silent eviction");
        Require(store.Set(new SpatialFfbVirtualProfile(instance,product,false,.2))&&store.Count==16,"Existing update at capacity");
        Require(!SpatialFfbQualification.PhysicalOutputAvailable&&SpatialFfbQualification.Report(null,instance,product,null).Contains("NOT VERIFIED"),"Physical gate");
        var device=new SpatialFfbDiscovery.Device{Instance=instance,Product=product,Flags=0x100,EffectMask=1,Actuators=1};
        var scan=new SpatialFfbDiscovery.Result(new[]{device},"test",true);
        string report=SpatialFfbQualification.Report(scan,instance,product,new SpatialFfbDiscovery.Preparation("test",true));
        Require(report.Contains("PASS (software only)")&&report.Contains("PHYSICAL OUTPUT BLOCKED")&&report.Contains("NOT VERIFIED"),"Software evidence cannot qualify hardware");
        Console.WriteLine("VECTOR LAB FFB PROFILE STORE PASS");
    }
    private static void SpatialNativeVirtualProfileChecks()
    {
        var instance=Guid.NewGuid();var product=Guid.NewGuid();
        var profile=new SpatialFfbVirtualProfile(instance,product,true,.25);
        if(!profile.Matches(instance,product)||profile.Matches(Guid.NewGuid(),product)||
            !profile.TryCommand(30,out double command)||command!=-.25||
            !profile.TryCommand(-3,out command)||command!=.25||
            profile.TryCommand(double.NaN,out _)||new SpatialFfbVirtualProfile(instance,product,false,.26).Valid||
            System.Runtime.InteropServices.Marshal.SizeOf(typeof(SpatialNativeVirtualFeedback.Status))!=SpatialNativeVirtualFeedback.Size)
            throw new InvalidOperationException("Virtual profile and ABI");
        using(var bridge=new SpatialNativeVirtualFeedback())
            if(bridge.Open(false)||bridge.Active)throw new InvalidOperationException("Platform guard");
        Console.WriteLine("VECTOR LAB NATIVE VIRTUAL PROFILE PASS");
    }
    private static void SpatialFfbDiscoveryChecks()
    {
        if(System.Runtime.InteropServices.Marshal.SizeOf(typeof(SpatialFfbDiscovery.Device))!=SpatialFfbDiscovery.RecordSize)
            throw new InvalidOperationException("Discovery ABI size mismatch");
        var unsupported=SpatialFfbDiscovery.Scan(false);
        if(unsupported.Success||unsupported.Devices.Length!=0)throw new InvalidOperationException("Unsupported platform gate");
        var device=new SpatialFfbDiscovery.Device{Flags=0x100,EffectMask=1,CapabilityResult=0,EffectResult=0,ObjectResult=-1};
        if(!device.ForceFeedback||!device.ConstantForce||device.Complete)throw new InvalidOperationException("Partial capability flags");
        device.EffectResult=-1;
        if(device.ConstantForce)throw new InvalidOperationException("Failed effect query must not advertise support");
        if(System.Runtime.InteropServices.Marshal.SizeOf(typeof(SpatialFfbDiscovery.Plan))!=SpatialFfbDiscovery.PlanSize)
            throw new InvalidOperationException("Plan ABI mismatch");
        device.Instance=Guid.NewGuid();device.Product=Guid.NewGuid();device.ObjectResult=0;device.EffectResult=0;device.Actuators=1;
        var scan=new SpatialFfbDiscovery.Result(new[]{device},"test",true);
        if(!SpatialFfbDiscovery.TrySelect(scan,device.Instance,device.Product,out _)||
            SpatialFfbDiscovery.TrySelect(scan,device.Instance,Guid.NewGuid(),out _)||
            SpatialFfbDiscovery.TrySelect(new SpatialFfbDiscovery.Result(new[]{device,device},"duplicate",true),device.Instance,device.Product,out _)||
            SpatialFfbDiscovery.TrySelect(new SpatialFfbDiscovery.Result(new[]{device},"truncated",true,true),device.Instance,device.Product,out _))
            throw new InvalidOperationException("Exact GUID selection");
        device.Actuators=2;
        if(SpatialFfbDiscovery.TrySelect(new SpatialFfbDiscovery.Result(new[]{device},"multi",true),device.Instance,device.Product,out _))
            throw new InvalidOperationException("Ambiguous actuator");
        var plan=new SpatialFfbDiscovery.Plan{AxisId=2,DurationUs=100000,Magnitude=-2500,Direction=10000};
        if(!SpatialFfbDiscovery.ValidPlan(plan,-.25,100)||SpatialFfbDiscovery.ValidPlan(plan,-.26,100)||
            SpatialFfbDiscovery.ValidPlan(plan,-.25,101)||SpatialFfbDiscovery.ValidCommand(double.NaN,100)||
            SpatialFfbDiscovery.Prepare(false,scan,device.Instance,device.Product,0,100).Success)
            throw new InvalidOperationException("Dry-run command validation");
        Console.WriteLine("VECTOR LAB SPATIAL FFB DISCOVERY ABI PASS");
    }
    private static void SpatialFeedbackOutputChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        double now=0;var sink=new SpatialVirtualFeedbackTransport(()=>now);var output=new SpatialFeedbackOutput();
        Require(output.Arm(sink,sink.DeviceIdentity,now,0)&&sink.Current==0,"Explicit arm starts at zero");
        now=.01;output.Update(now,1,9,.25,true);Require(sink.Current==.25,"Clamp and low gain");
        now=.05;output.Update(now,1,9,.25,true);Require(sink.Current==.25,"No stale refresh");
        now=.12;Require(sink.Current==0,"Virtual lease expires without game update");
        output.Update(now,2,1,.25,true);Require(output.Status==SpatialFeedbackOutput.State.Fault,"Watchdog fault");
        Require(!output.Arm(sink,sink.DeviceIdentity,now,2),"Sticky fault");
        output.AcknowledgeFault();Require(output.Arm(sink,sink.DeviceIdentity,now,2),"Explicit rearm");
        now=.13;output.Update(now,3,-3,.25,true);Require(sink.Current==-.25,"Signed command");
        output.Update(now,3,0,.25,false);Require(sink.Current==0&&output.Status==SpatialFeedbackOutput.State.Off,"Permission loss stops");
        var backend=new FeedbackTestTransport{SupportsIndependentLease=false};
        Require(!output.Arm(backend,"wheel",now,3)&&backend.Stops==1,"Reject unsafe transport");
        output.AcknowledgeFault();backend.SupportsIndependentLease=true;
        Require(output.Arm(backend,"wheel",now,3),"Arm test transport");
        backend.DeviceIdentity="other";output.Update(.14,4,1,.25,true);
        Require(output.Status==SpatialFeedbackOutput.State.Fault&&backend.Writes==0,"Identity change before write");
        output.AcknowledgeFault();backend.DeviceIdentity="wheel";
        Require(output.Arm(backend,"wheel",.14,4),"Rearm");backend.ThrowWrite=true;
        output.Update(.15,5,1,.25,true);Require(output.Status==SpatialFeedbackOutput.State.Fault&&backend.Stops==3,"Exception stops");
        output.AcknowledgeFault();backend.ThrowWrite=false;backend.RejectStop=true;
        Require(output.Arm(backend,"wheel",.15,5),"Rearm after exception");output.Stop();
        Require(output.Status==SpatialFeedbackOutput.State.Fault&&output.Reason=="Stop failed","Stop failure visible");
        output.AcknowledgeFault();backend.RejectStop=false;Require(output.Arm(backend,"wheel",.16,6),"Arm again");
        output.Update(.17,7,double.NaN,.25,true);Require(output.Status==SpatialFeedbackOutput.State.Fault,"Nonfinite command");
        output.AcknowledgeFault();Require(output.Arm(sink,sink.DeviceIdentity,now,7),"Virtual rearm");
        sink.Disconnect();output.Update(now,8,1,.25,true);
        Require(sink.Current==0&&output.Status==SpatialFeedbackOutput.State.Fault,"Disconnect");
        Console.WriteLine("VECTOR LAB SPATIAL FEEDBACK OUTPUT PASS");
    }
    private static void SpatialForceFeedbackChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Near(double a,double b)=>Math.Abs(a-b)<1e-8;
        double align=SpatialForceFeedback.AligningImpulse(10,10,0);
        Require(align<0&&Near(align,-SpatialForceFeedback.AligningImpulse(-10,10,0))&&
            Math.Abs(SpatialForceFeedback.AligningImpulse(10,10,10))<Math.Abs(align),"Trail sign and slip reduction");
        var model=new SpatialForceFeedback();
        var first=model.Step(.01,10,0,align,3000,3000,0,0);
        Require(first.Aligning<0&&first.Filtered<0&&Math.Abs(first.Filtered)<=.2&&first.Road==0,"Filter and slew");
        var next=model.Step(.01,10,50,0,3000,4000,0,10);
        Require(next.Damping<0&&next.Road>0&&next.Road<=.7,"Damping and side kick");
        Require(next.Preview(false,1)==0&&next.Preview(true,double.NaN)==0&&Near(next.Preview(true,.5),next.Filtered*.5),"Output gate and gain");
        for(int i=0;i<100;i++)next=model.Step(.01,10,0,-1000,3000,3000,0,0);
        Require(Math.Abs(next.Filtered)<=SpatialForceFeedback.MaximumTorque&&next.Filtered< -2.9,"Bounded saturation");
        Require(model.Step(.01,10,0,align,0,0,0,0).Filtered==0,"Airborne reset");
        Require(model.Step(.01,0,0,align,3000,3000,0,0).Filtered==0,"Stationary contact fade");
        Require(model.Step(.01,10,double.NaN,align,3000,3000,0,0).Filtered==0,"Invalid input reset");
        model.Reset();Require(model.Step(.01,10,0,0,1000,5000,0,0).Road==0,"No first-sample load spike");
        var session=new RefinedSpatialDrivingSession();
        for(int i=0;i<6;i++)session.Step(new RefinedSpatialDrivingSession.Input(true,false,false,.3f));
        Require(!double.IsNaN(session.LastTick.FrontAligningImpulse)&&Math.Abs(session.LastForceFeedback.Filtered)<=SpatialForceFeedback.MaximumTorque,"Session telemetry");
        session.Reset();Require(session.LastForceFeedback.Filtered==0&&session.LastTick.FrontAligningImpulse==0,"Session reset");
        Console.WriteLine("VECTOR LAB SPATIAL FORCE FEEDBACK PASS");
    }
    private static void SpatialHPatternChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        Require(SpatialHPattern.DecodeMask(0)==0&&SpatialHPattern.DecodeMask(1)==-1&&SpatialHPattern.DecodeMask(64)==6&&
            !SpatialHPattern.DecodeMask(3).HasValue&&!SpatialHPattern.DecodeMask(128).HasValue,"Contact decoding");
        var h=new SpatialHPattern();
        h.Observe(2);Require(!h.Take(0,false).HasValue,"Debounce");
        h.Observe(2);Require(!h.Take(0,true).HasValue&&h.Take(0,false)==1,"Wait for shift timer");
        h.Observe(2);Require(!h.Take(0,false).HasValue,"Held rejected request not repeated");
        h.Observe(0);h.Observe(0);Require(h.Take(1,false)==0,"Neutral contact release");
        h.Observe(4);h.Observe(4);Require(h.Take(0,false)==2,"Direct second");
        h.Observe(6);Require(h.Conflict&&h.Take(2,false)==0,"Conflict requests neutral");
        h.Observe(4);h.Observe(4);Require(!h.Take(0,false).HasValue,"Conflict requires neutral");
        h.Observe(0);h.Observe(0);h.Observe(1);h.Observe(1);Require(!h.Conflict&&h.Take(0,false)==-1,"Neutral recovery");
        h.Reset();Require(!h.Take(0,false).HasValue&&!h.StableGear.HasValue,"Reset clears pending");
        var p=new SpatialGamepadProfile();p.SetExplicitDevices(true);p.HPatternEnabled=true;p.ShifterDevice=2;
        Require(p.Valid&&p.DeviceIdentity(new[]{"Wheel"})==null&&p.DeviceIdentity(new[]{"Wheel","Shifter"})!=null,"Separate device required");
        var copy=p.Copy();copy.GearButtons[1]=copy.GearButtons[0];Require(p.Valid&&!copy.Valid,"Deep copy and duplicate validation");
        copy=p.Copy();copy.ShifterDevice=copy.ButtonDevice;copy.GearButtons[0]=copy.StarterButton;Require(!copy.Valid,"Starter collision");
        Require(SpatialGamepadProfile.TryDecode(p.Encode(),out var restored)&&restored.Encode()==p.Encode(),"v4 roundtrip");
        const string v3="3|0|9|8|4|1|3|5|4|0|0|0|0|0.05|0.12|1|1|1|1|1|1|-|-|-|-|";
        Require(SpatialGamepadProfile.TryDecode(v3,out var old)&&old.Valid&&!old.HPatternEnabled&&old.ShifterDevice==1,"v3 migration");
        Console.WriteLine("VECTOR LAB SPATIAL H PATTERN PASS");
    }
    private static void SpatialAxisCalibrationChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Near(float a,float b)=>Math.Abs(a-b)<1e-6;
        var pedal=new SpatialAxisCalibration(.9f,.9f,-.7f);
        Require(pedal.Valid(false)&&Near(pedal.Normalize(.1f,false),.5f)&&pedal.Normalize(-1,false)==1&&pedal.Normalize(1,false)==0,"Inverted pedal and clamp");
        var steer=new SpatialAxisCalibration(-.8f,.2f,.7f);
        Require(steer.Valid(true)&&Near(steer.Normalize(-.3f,true),-.5f)&&Near(steer.Normalize(.45f,true),.5f)&&steer.Normalize(.2f,true)==0,"Asymmetric steering center");
        var reversed=new SpatialAxisCalibration(.8f,.1f,-.5f);
        Require(reversed.Valid(true)&&Near(reversed.Normalize(.8f,true),-1)&&Near(reversed.Normalize(-.5f,true),1),"Reverse axis steering");
        Require(!new SpatialAxisCalibration(0,0,.01f).Valid(false)&&!new SpatialAxisCalibration(-.5f,.7f,.2f).Valid(true)&&
            !new SpatialAxisCalibration(0,0,float.NaN).Valid(false),"Reject insufficient/nonmonotonic/invalid capture");
        var p=new SpatialGamepadProfile();string identity=p.DeviceIdentity(new[]{"Wheel"});
        p.SetCalibration(0,steer,identity);p.SetCalibration(1,pedal,identity);
        Require(p.Valid&&p.HasCalibration&&p.CalibrationMatches(identity)&&!p.CalibrationMatches(p.DeviceIdentity(new[]{"Other"})),"Device-bound calibration");
        Require(Near(p.Steer(.2f),0)&&p.Pedal(-.7f,SpatialGamepadProfile.PedalMode.Positive,p.ThrottleCalibration)==1,"Profile normalization");
        Require(SpatialGamepadProfile.TryDecode(p.Encode(),out var restored)&&restored.Encode()==p.Encode(),"v3 roundtrip");
        const string v2="2|0|9|8|4|1|3|5|4|0|0|0|0|0.05|0.12|1|0|0|0|0|0";
        Require(SpatialGamepadProfile.TryDecode(v2,out var old)&&!old.HasCalibration&&old.Valid,"v2 migration");
        p.SetCalibration(2,pedal,"different");Require(!p.SteerCalibration.Enabled&&!p.ThrottleCalibration.Enabled&&p.BrakeCalibration.Enabled,"New device invalidates old captures");
        p.SetExplicitDevices(true);Require(!p.HasCalibration&&p.Valid,"Mode change resets calibration");
        Console.WriteLine("VECTOR LAB SPATIAL AXIS CALIBRATION PASS");
    }
    private static void SpatialMultiDeviceInputChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var p=new SpatialGamepadProfile();
        Require(p.DeviceIdentity(new[]{"Pad"})!=null&&p.DeviceIdentity(new[]{"Pad","Pedals"})==null,"Single auto isolation");
        const string legacy="1|0|9|8|4|1|3|5|4|0|0|0|0|0.05|0.12|1";
        Require(SpatialGamepadProfile.TryDecode(legacy,out var old)&&old.Valid&&!old.ExplicitDevices,"Migrate v1");
        p.SetExplicitDevices(true);p.ThrottleDevice=2;p.BrakeDevice=2;p.ClutchDevice=3;
        p.SteerAxis=0;p.ThrottleAxis=0;p.BrakeAxis=1;p.ClutchAxis=0;
        Require(p.Valid,"Same axis number on different devices");
        var names=new[]{"Wheel","Pedals","Clutch","Unused"};
        string identity=p.DeviceIdentity(names);
        Require(identity!=null&&p.DeviceIdentity(new[]{"Wheel","Pedals","Clutch","Other"})==identity,"Ignore unused device");
        Require(p.DeviceIdentity(new[]{"Wheel","","Clutch"})==null&&p.DeviceIdentity(new[]{"Wheel","Pedals"})==null,"Missing selected device");
        Require(p.DeviceIdentity(new[]{"Wheel","New pedals","Clutch"})!=identity,"Device change");
        Require(SpatialGamepadProfile.TryDecode(p.Encode(),out var restored)&&restored.Encode()==p.Encode(),"Multi-device persistence");
        p.BrakeAxis=0;Require(!p.Valid,"Same slot and axis collision");
        p.BrakeAxis=1;p.ButtonDevice=0;Require(!p.Valid,"Mixed automatic/explicit rejection");
        p.ButtonDevice=9;Require(!p.Valid,"Slot bound");
        p.SetExplicitDevices(false);Require(!p.Valid,"Auto mode prevents overlapping axes");
        Console.WriteLine("VECTOR LAB SPATIAL MULTI DEVICE INPUT PASS");
    }
    private static void SpatialGamepadProfileChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var p=new SpatialGamepadProfile();
        Require(p.Valid&&p.ThrottleAxis==9&&p.BrakeAxis==8&&p.SteerAxis==0&&p.ClutchAxis==4,"Default mapping");
        Require(p.Pedal(0,SpatialGamepadProfile.PedalMode.Positive)==0&&p.Pedal(-1,SpatialGamepadProfile.PedalMode.Negative)==1&&
            p.Pedal(-1,SpatialGamepadProfile.PedalMode.SignedPositive)==0&&p.Pedal(1,SpatialGamepadProfile.PedalMode.SignedNegative)==0&&
            p.Pedal(1,SpatialGamepadProfile.PedalMode.SignedPositive)==1&&p.Pedal(-1,SpatialGamepadProfile.PedalMode.SignedNegative)==1,"Pedal ranges");
        Require(!SpatialGamepadProfile.ValidRaw(float.NaN)&&!SpatialGamepadProfile.ValidRaw(float.PositiveInfinity)&&!SpatialGamepadProfile.ValidRaw(1.01f),"Reject invalid device samples");
        p.PedalDeadzone=.1f;p.SteerDeadzone=.2f;p.SteerExponent=2;p.InvertSteer=true;
        p.ThrottleAxis=11;p.ReverseButton=8;p.ThrottleMode=SpatialGamepadProfile.PedalMode.SignedNegative;
        Require(Math.Abs(p.Steer(.6f)+.25f)<1e-6&&p.Steer(.1f)==0&&Math.Abs(p.Pedal(.55f,SpatialGamepadProfile.PedalMode.Positive)-.5f)<1e-6,"Response and deadzones");
        string encoded=p.Encode();
        Require(SpatialGamepadProfile.TryDecode(encoded,out var restored)&&restored.Encode()==encoded,"Profile roundtrip");
        var copy=p.Copy();copy.ThrottleAxis=copy.BrakeAxis;
        Require(!copy.Valid&&p.Valid&&!SpatialGamepadProfile.TryDecode(copy.Encode(),out var fallback)&&fallback.Valid&&fallback.ThrottleAxis==9,"Duplicate axes rejected and defaults restored");
        copy=p.Copy();copy.UpButton=copy.DownButton;Require(!copy.Valid,"Duplicate buttons rejected");
        copy=p.Copy();copy.SteerExponent=float.NaN;Require(!SpatialGamepadProfile.TryDecode(copy.Encode(),out _),"Invalid response rejected");
        Require(!SpatialGamepadProfile.TryDecode("2|unknown",out _)&&!SpatialGamepadProfile.TryDecode("1|broken",out _),"Version and malformed data rejection");
        Console.WriteLine("VECTOR LAB SPATIAL GAMEPAD PROFILE PASS");
    }
    private static void SpatialAnalogInputChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        Require(SpatialAnalogInput.Pedal(0)==0&&SpatialAnalogInput.Pedal(-1)==0&&SpatialAnalogInput.Pedal(float.NaN)==0&&
            SpatialAnalogInput.Pedal(1)==1&&SpatialAnalogInput.Pedal(2)==1&&Math.Abs(SpatialAnalogInput.Pedal(.525f)-.5f)<1e-6,"Pedal normalization");
        Require(SpatialAnalogInput.Steer(.1f)==0&&SpatialAnalogInput.Steer(float.PositiveInfinity)==0&&
            SpatialAnalogInput.Steer(-1)==-1&&Math.Abs(SpatialAnalogInput.Steer(.56f)-.5f)<1e-6,"Steering normalization");
        var a=new RefinedDrivingPowertrain();var b=new RefinedDrivingPowertrain();
        var cmds=new RefinedTireDrive.Command[4];var other=new RefinedTireDrive.Command[4];
        a.Step(1d/120,0,0,0,true,false,false,0,cmds);
        b.Step(1d/120,0,0,0,1d,0d,0d,0,other);
        Require(a.WheelTorque==b.WheelTorque&&a.EngineRpm==b.EngineRpm&&a.BrakeTorque==b.BrakeTorque,"Digital parity");
        b.Reset();b.Step(1d/120,0,0,0,.5,0,0,0,other);
        Require(b.WheelTorque>0&&b.WheelTorque<a.WheelTorque,"Partial throttle");
        b.Step(1d/120,0,0,0,1d,0d,.25,0,other);
        Require(b.BrakeTorque==225&&b.WheelTorque==0,"Brake priority");
        b.Step(1d/120,2,0,0,0d,.2,0d,0,other);
        Require(b.BrakeTorque==900&&b.WheelTorque==0,"Direction interlock");
        var session=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,manualTransmission:true);
        session.Step(new RefinedSpatialDrivingSession.Input(.8f,0,.25f,.4f,clutchPedal:.25f));
        Require(session.Powertrain.BrakeTorque==225&&session.Powertrain.WheelTorque==0&&session.LastClutchPedal==.25f&&session.Steering>0,"Physical pedal path");
        var half=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,manualTransmission:true);
        var full=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,manualTransmission:true);
        half.Step(new RefinedSpatialDrivingSession.Input(.5f,0,0));
        full.Step(new RefinedSpatialDrivingSession.Input(1f,0,0));
        Require(half.Powertrain.EngineRpm<full.Powertrain.EngineRpm,"Analog combustion input");
        int ticks=session.Ticks;bool rejected=false;
        try{session.Step(new RefinedSpatialDrivingSession.Input(float.NaN,0,0));}catch(ArgumentException){rejected=true;}
        Require(rejected&&session.Ticks==ticks,"Invalid pedal rejected before tick");
        Console.WriteLine("VECTOR LAB SPATIAL ANALOG INPUT PASS");
    }
    private static void SpatialPowertrainHudChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var legacy=new SpatialPowertrainHudData(new RefinedSpatialDrivingSession());
        Require(!legacy.ThermalEnabled&&!legacy.CoolingEnabled&&!legacy.WearEnabled&&!legacy.StructureEnabled&&legacy.Warnings==SpatialPowertrainHudData.Warning.None,"Legacy flags");
        var s=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalDrivetrainLosses:true,
            experimentalThermal:true,experimentalThermalProtection:true,experimentalCoolingCircuit:true,experimentalCoolingDamage:true,
            experimentalPowertrainWear:true,experimentalStructuralPowertrain:true);
        var cold=new SpatialPowertrainHudData(s);
        Require(cold.ThermalEnabled&&cold.CoolingEnabled&&cold.WearEnabled&&cold.StructureEnabled&&cold.Fill==1&&
            cold.EngineC==20&&cold.Warnings==SpatialPowertrainHudData.Warning.None,"Advanced cold snapshot");
        s.Step(new RefinedSpatialDrivingSession.Input(gas:true));
        var warm=new SpatialPowertrainHudData(s);
        Require(warm.EngineC>20&&s.Ticks==1&&cold.EngineC==20,"Snapshot is immutable");
        var hot=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalThermal:true,
            experimentalCoolingCircuit:true,experimentalCoolingDamage:true,experimentalPowertrainWear:true,
            initialHeat:new SpatialPowertrainThermal.Heat(100*SpatialPowertrainThermal.EngineCapacity,250*SpatialPowertrainThermal.ClutchCapacity,0,0),
            initialCoolant:new SpatialCoolingCircuit.State(0,0,lostFraction:.9,damage:.5),
            initialWear:new SpatialPowertrainWear.State(.2,.3));
        var status=new SpatialPowertrainHudData(hot);
        Require(status.Has(SpatialPowertrainHudData.Warning.EngineHot)&&status.Has(SpatialPowertrainHudData.Warning.ClutchHot)&&
            status.Has(SpatialPowertrainHudData.Warning.LowCoolant)&&status.Has(SpatialPowertrainHudData.Warning.Leak)&&
            status.Has(SpatialPowertrainHudData.Warning.Wear)&&!status.Critical&&status.Summary=="ENGINE OVERHEAT","Warning priority");
        var dry=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalThermal:true,experimentalCoolingCircuit:true,
            experimentalCoolingDamage:true,initialCoolant:new SpatialCoolingCircuit.State(0,0,lostFraction:1,damage:1));
        var empty=new SpatialPowertrainHudData(dry);
        Require(empty.Critical&&empty.Summary=="COOLANT EMPTY"&&!empty.Has(SpatialPowertrainHudData.Warning.Leak),"Dry warning");
        for(int i=0;i<s.Rig.Model.BeamCount;i++)
            if(SpatialPowertrainStructure.Classify(s.Rig.Model.Beam(i))==SpatialPowertrainStructure.LinkKind.Coupling)s.Rig.Solver.BreakBeam(i);
        var failed=new SpatialPowertrainHudData(s);
        Require(failed.Critical&&failed.Summary=="DRIVETRAIN DISCONNECTED"&&failed.TransferFactor==0,"Fracture warning");
        s.Reset();Require(new SpatialPowertrainHudData(s).Warnings==SpatialPowertrainHudData.Warning.None,"HUD reset");
        Console.WriteLine("VECTOR LAB SPATIAL POWERTRAIN HUD PASS");
    }

    private static void SpatialStructuralPowertrainChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        RefinedSpatialDrivingSession Create(bool structural=true,bool ignition=false)=>
            new RefinedSpatialDrivingSession(manualTransmission:true,breakable:true,experimentalPhysicalPowertrain:true,
                experimentalStructuralPowertrain:structural,experimentalIgnition:ignition);
        int Cut(RefinedSpatialDrivingSession s,SpatialPowertrainStructure.LinkKind kind,bool firstOnly=false)
        {
            int count=0;
            for(int i=0;i<s.Rig.Model.BeamCount;i++)
                if(SpatialPowertrainStructure.Classify(s.Rig.Model.Beam(i))==kind&&s.Rig.Solver.BreakBeam(i))
                {count++;if(firstOnly)break;}
            return count;
        }
        var a=Create(false);var b=Create();
        for(int i=0;i<8;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var healthy=b.Rig.StructuralPowertrain.Value;
            Require(healthy.EngineFactor==1&&healthy.TransferFactor==1&&a.Rig.PhysicalEngineOmega==b.Rig.PhysicalEngineOmega,"Intact parity");
        }
        var partial=Create();
        Require(Cut(partial,SpatialPowertrainStructure.LinkKind.EngineMount,true)==1,"Partial mount fracture");
        var status=partial.Rig.StructuralPowertrain.Value;
        Require(status.EngineAvailable&&status.EngineFactor>0&&status.EngineFactor<1&&status.TransferFactor==1,"Partial mount derating");
        var normal=Create();
        var healthyTick=normal.Step(new RefinedSpatialDrivingSession.Input(gas:true));
        var partialTick=partial.Step(new RefinedSpatialDrivingSession.Input(gas:true));
        Require(partialTick.EngineCombustionWork<healthyTick.EngineCombustionWork&&Math.Abs(partialTick.EngineEnergyResidual)<1e-5,"Partial mount physical effect");
        var disconnected=Create();
        disconnected.Step(new RefinedSpatialDrivingSession.Input(manualGear:1,clutchPedal:1));
        for(int i=0;i<30;i++)disconnected.Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:1));
        Require(Cut(disconnected,SpatialPowertrainStructure.LinkKind.Coupling)>0,"Coupling fracture");
        var separated=disconnected.Rig.StructuralPowertrain.Value;
        Require(separated.EngineAvailable&&!separated.TransmissionAvailable&&separated.TransferFactor==0,"Transmission disconnected");
        var noDrive=disconnected.Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:0));
        Require(noDrive.RearInputAngularImpulse==0&&noDrive.DriveWork==0&&noDrive.EngineClutchLoss==0&&
            noDrive.EngineCombustionWork>0&&Math.Abs(noDrive.EngineEnergyResidual)<1e-5,"No ghost drive after separation");
        var failed=Create(ignition:true);
        Require(Cut(failed,SpatialPowertrainStructure.LinkKind.EngineMount)>0,"Engine mount fracture");
        Require(!failed.Rig.StructuralPowertrain.Value.EngineAvailable,"Engine unavailable");
        double omega=failed.Rig.PhysicalEngineOmega;
        var off=failed.Step(new RefinedSpatialDrivingSession.Input(gas:true,starter:true));
        Require(!failed.StarterAllowed&&!failed.Rig.PhysicalEngineRunning&&off.EngineCombustionWork==0&&off.EngineStarterWork==0&&
            off.RearInputAngularImpulse==0&&failed.Rig.PhysicalEngineOmega<omega&&failed.Rig.PhysicalEngineOmega>0&&
            Math.Abs(off.EngineEnergyResidual)<1e-5,"Failed engine spin-down without energy deletion");
        failed.Reset();Require(failed.Rig.StructuralPowertrain.Value.EngineFactor==1&&failed.Rig.StructuralPowertrain.Value.TransferFactor==1&&
            failed.Rig.PhysicalEngineRunning,"Structural reset");
        // Native frontal crash coupon: compare measured broken-link
        // fractions against the solver's committed fracture flags.
        var model=new RefinedFrontChassis(refineCabinSkin:true,drivingSupports:true);
        var solver=model.CreateSolver(true,true);
        var graph=new RefinedComponentGraph(model,solver);
        var monitor=new SpatialPowertrainStructure(model,solver,graph);
        for(int i=0;i<solver.NodeCount;i++)solver.ApplyImpulse(i,Vector3.forward*(4*model.Node(i).Mass));
        for(int i=0;i<36;i++)solver.Step(1f/120,256,Vector3.zero);
        var crash=monitor.Read();
        double Expected(SpatialPowertrainStructure.LinkKind kind)
        {
            int count=0,intact=0;
            for(int i=0;i<model.BeamCount;i++)if(SpatialPowertrainStructure.Classify(model.Beam(i))==kind)
            {count++;if(!solver.IsBroken(i))intact++;}
            return (double)intact/count;
        }
        Require(crash.EngineMountFraction==Expected(SpatialPowertrainStructure.LinkKind.EngineMount)&&
            crash.TransmissionMountFraction==Expected(SpatialPowertrainStructure.LinkKind.TransmissionMount)&&
            crash.CouplingFraction==Expected(SpatialPowertrainStructure.LinkKind.Coupling),"Native crash flags mapped");
        Console.WriteLine("VECTOR LAB SPATIAL STRUCTURAL POWERTRAIN PASS | partial engine factor="+status.EngineFactor+
            " detached transfer="+separated.TransferFactor+" crank after cutoff="+failed.Rig.PhysicalEngineOmega+
            " crash mount fractions="+crash.EngineMountFraction+"/"+crash.TransmissionMountFraction+
            " coupling="+crash.CouplingFraction);
    }

    private static void SpatialCoolingDamageChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        double Engine(double c)=>(c-20)*SpatialPowertrainThermal.EngineCapacity;
        SpatialCoolingCircuit.State Loop(double c,double r,double damage=0)=>new SpatialCoolingCircuit.State(
            (c-20)*SpatialCoolingCircuit.CoolantCapacity,(r-20)*SpatialCoolingCircuit.RadiatorCapacity,damage:damage);
        Require(SpatialCoolingCircuit.RadiatorDamage(.02)==0&&SpatialCoolingCircuit.RadiatorDamage(.30)==1&&
            Math.Abs(SpatialCoolingCircuit.RadiatorDamage(.165)-.5)<1e-12,"Front crush mapping");
        var initial=Loop(100,90);
        var intact=SpatialCoolingCircuit.Step(Engine(110),initial,3000,0,1);
        var hit=SpatialCoolingCircuit.Step(Engine(110),initial,3000,0,1,1);
        Require(intact.LeakedHeat==0&&hit.Stored.Damage==1&&Math.Abs(hit.Stored.Fill-.96)<1e-12&&
            Math.Abs(hit.LeakedHeat-initial.Coolant*.04)<1e-8&&hit.PumpFraction<intact.PumpFraction&&
            hit.EngineToCoolant<intact.EngineToCoolant&&Math.Abs(hit.Residual)<1e-6,"Damage leak and heat");
        double engine=hit.EngineHeat,removed=hit.LeakedHeat+hit.RadiatorToAir;
        var loop=hit.Stored;
        for(int i=0;i<30;i++)
        {
            var t=SpatialCoolingCircuit.Step(engine,loop,3000,10,1);
            Require(t.Stored.Fill<=loop.Fill&&t.Stored.Damage==1&&t.LeakedHeat>=0&&Math.Abs(t.Residual)<1e-6,"Persistent leak");
            engine=t.EngineHeat;loop=t.Stored;removed+=t.LeakedHeat+t.RadiatorToAir;
        }
        Require(loop.Fill==0&&loop.Coolant==0&&Math.Abs(engine+loop.Total-Engine(110)-initial.Total+removed)<1e-5,"Dry loop ledger");
        var dry=SpatialCoolingCircuit.Step(engine,loop,3000,10,1);
        Require(dry.EngineToCoolant==0&&dry.CoolantToRadiator==0&&dry.PumpFraction==0&&!dry.Stored.Fan,"Dry loop disconnected");
        var a=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalThermal:true,experimentalCoolingCircuit:true);
        var b=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalThermal:true,experimentalCoolingCircuit:true,experimentalCoolingDamage:true);
        for(int i=0;i<8;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            Require(a.TotalThermalEnergy==b.TotalThermalEnergy&&b.CoolingState.Fill==1&&b.CoolingState.Damage==0,"Uncrushed exact parity");
        }
        // Existing committed front-crush solver is exercised independently
        // with a frontal wall, rather than fabricating a damage input.
        var model=new RefinedFrontChassis(1);
        var solver=model.CreateSolver(true,true);
        for(int i=0;i<solver.NodeCount;i++)solver.ApplyImpulse(i,Vector3.forward*(4*model.Node(i).Mass));
        for(int i=0;i<36;i++)solver.Step(1f/120,256,Vector3.zero);
        double crush=SpatialCoolingCircuit.MeasureFrontCrush(model,solver);
        Require(crush>SpatialCoolingCircuit.FrontCrushLeakStart,"Front collision permanent crush measured");
        var mapped=SpatialCoolingCircuit.Step(Engine(110),initial,850,0,1,SpatialCoolingCircuit.RadiatorDamage(crush));
        Require(mapped.Stored.Damage>0&&mapped.LeakedFraction>0,"Collision to coolant leak");
        // Hot pre-damaged integrated vehicle: exercise the combined
        // six-mass ledger and prior-tick protection without an unstable crash.
        var heat=new SpatialPowertrainThermal.Heat(Engine(130),0,0,0);
        var damagedLoop=Loop(105,90,1);
        var s=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalThermal:true,
            experimentalCoolingCircuit:true,experimentalCoolingDamage:true,experimentalThermalProtection:true,
            initialHeat:heat,initialCoolant:damagedLoop);
        double inputHeat=0,rejected=0,leaked=0;
        for(int i=0;i<64;i++)
        {
            s.Step(new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48));
            var t=s.LastThermalTick;inputHeat+=t.Input.Total;rejected+=t.TotalRejected;leaked+=t.Cooling.LeakedHeat;
            Require(Math.Abs(t.Residual)<1e-6&&Math.Abs(s.LastTick.EngineEnergyResidual)<1e-5,"Leak integrated energy");
        }
        Require(s.CoolingState.Fill<1&&leaked>0&&Math.Abs(s.TotalThermalEnergy-heat.Total-damagedLoop.Total-inputHeat+rejected)<1e-5,"Integrated leak balance");
        Console.WriteLine("VECTOR LAB SPATIAL COOLING DAMAGE PASS | front crush="+crush+" m damage="+mapped.Stored.Damage+
            " fill="+s.CoolingState.Fill+" leaked heat="+leaked+" J");
        s.Reset();Require(s.CoolingState.Fill==1&&s.CoolingState.Damage==1&&s.FrontPermanentCrush==0,"Damage scenario reset");
    }

    private static void SpatialPowertrainWearChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        SpatialPowertrainThermal.Heat Heat(double engine,double clutch)=>new SpatialPowertrainThermal.Heat(
            (engine-20)*SpatialPowertrainThermal.EngineCapacity,(clutch-20)*SpatialPowertrainThermal.ClutchCapacity,0,0);
        var cold=SpatialPowertrainWear.Step(default,default,default,0,1);
        Require(cold.Stored.EngineDamage==0&&cold.Stored.ClutchDamage==0,"Cold no wear");
        var slip=SpatialPowertrainWear.Step(default,default,default,15000,1);
        Require(slip.Stored.EngineDamage==0&&Math.Abs(slip.Stored.ClutchDamage-.001)<1e-12,"Cold slip work dose");
        var hot=Heat(180,450);var state=default(SpatialPowertrainWear.State);
        for(int i=0;i<60;i++)
        {
            var t=SpatialPowertrainWear.Step(state,hot,hot,0,1);
            Require(t.Stored.EngineDamage>=state.EngineDamage&&t.Stored.ClutchDamage>=state.ClutchDamage,"Monotonic hot damage");
            state=t.Stored;
        }
        Require(Math.Abs(state.EngineDamage-1.0/3)<1e-12&&Math.Abs(state.ClutchDamage-.5)<1e-12,"Known thermal dose");
        var cooled=SpatialPowertrainWear.Step(state,default,default,0,1);
        Require(cooled.Stored.EngineDamage==state.EngineDamage&&cooled.Stored.ClutchDamage==state.ClutchDamage,"Cooling cannot repair");
        var saturated=state;
        for(int i=0;i<300;i++)saturated=SpatialPowertrainWear.Step(saturated,hot,hot,100000,1).Stored;
        Require(saturated.EngineDamage==1&&saturated.ClutchDamage==1&&saturated.EngineFactor==0&&saturated.ClutchFactor==0,"Damage saturation");
        var partition=default(SpatialPowertrainWear.State);
        for(int i=0;i<120;i++)partition=SpatialPowertrainWear.Step(partition,hot,hot,15000.0/120,1.0/120).Stored;
        var single=SpatialPowertrainWear.Step(default,hot,hot,15000,1).Stored;
        Require(Math.Abs(partition.EngineDamage-single.EngineDamage)<1e-12&&Math.Abs(partition.ClutchDamage-single.ClutchDamage)<1e-12,"Held dose partition");
        RefinedSpatialDrivingSession Create(bool wear,SpatialPowertrainWear.State damage=default,SpatialPowertrainThermal.Heat heat=default,bool protect=false)=>
            new RefinedSpatialDrivingSession(manualTransmission:true,experimentalPhysicalPowertrain:true,experimentalThermal:true,
                experimentalPowertrainWear:wear,initialWear:damage,initialHeat:heat,experimentalThermalProtection:protect,
                experimentalDrivetrainLosses:true,experimentalTcs:true);
        var a=Create(false);var b=Create(true);
        for(int i=0;i<8;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            Require(a.Rig.PhysicalEngineOmega==b.Rig.PhysicalEngineOmega&&b.WearState.EngineDamage==0&&b.WearState.ClutchDamage==0,"Healthy neutral parity");
        }
        var healthy=Create(false);var damaged=Create(true,new SpatialPowertrainWear.State(.6,0));
        double healthyWork=healthy.Step(new RefinedSpatialDrivingSession.Input(gas:true)).EngineCombustionWork;
        double damagedWork=damaged.Step(new RefinedSpatialDrivingSession.Input(gas:true)).EngineCombustionWork;
        Require(damagedWork<healthyWork&&damaged.AppliedEngineFactor==.4&&damaged.ThermalState.EngineC<125,"Cold permanent engine loss");
        var c=Create(false);var e=Create(true,new SpatialPowertrainWear.State(0,.9));
        for(int i=0;i<32;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true,manualGear:i==0?1:(int?)null,clutchPedal:1);
            c.Step(input);e.Step(input);SpatialBenchmarkPlan.RequireAxialParity(c,e);
        }
        var launch=new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:0);
        var full=c.Step(launch);var worn=e.Step(launch);
        Require(worn.RearInputAngularImpulse>0&&worn.RearInputAngularImpulse<full.RearInputAngularImpulse&&
            Math.Abs(e.AppliedClutchFactor-.1)<1e-12,"Cold permanent clutch loss");
        var initial=new SpatialPowertrainWear.State(.1,.1);
        var s=Create(true,initial,hot,true);
        double heatInput=0,rejected=0;
        for(int i=0;i<64;i++)
        {
            var previous=s.WearState;var oldHeat=s.ThermalState;
            var t=s.Step(new RefinedSpatialDrivingSession.Input(gas:i<56,brake:i>=56,manualGear:i==0?1:(int?)null,clutchPedal:0));
            var expected=SpatialPowertrainWear.Step(previous,oldHeat,s.ThermalState,t.EngineClutchLoss,RefinedSpatialDrivingSession.Dt);
            Require(s.WearState.EngineDamage==expected.Stored.EngineDamage&&s.WearState.ClutchDamage==expected.Stored.ClutchDamage&&
                Math.Abs(t.EngineEnergyResidual)<1e-5&&Math.Abs(s.LastThermalTick.Residual)<1e-6,"Committed hot wear and energy");
            heatInput+=s.LastThermalTick.Input.Total;rejected+=s.LastThermalTick.TotalRejected;
        }
        Require(s.WearState.EngineDamage>initial.EngineDamage&&s.WearState.ClutchDamage>initial.ClutchDamage&&
            Math.Abs(s.TotalThermalEnergy-hot.Total-heatInput+rejected)<1e-5,"Integrated accumulation");
        Console.WriteLine("VECTOR LAB SPATIAL POWERTRAIN WEAR PASS | engine damage="+s.WearState.EngineDamage+
            " clutch damage="+s.WearState.ClutchDamage+" cold combustion off/on="+healthyWork+"/"+damagedWork+
            " clutch impulse off/on="+full.RearInputAngularImpulse+"/"+worn.RearInputAngularImpulse);
        s.Reset();Require(s.WearState.EngineDamage==initial.EngineDamage&&s.WearState.ClutchDamage==initial.ClutchDamage&&
            s.LastWearTick.EngineIncrement==0,"Scenario reset");
        bool invalid=false;try{new SpatialPowertrainWear.State(-.1,0);}catch(ArgumentException){invalid=true;}
        Require(invalid,"Invalid wear rejected");
    }

    private static void SpatialCoolingCircuitChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        double Ambient=SpatialPowertrainThermal.AmbientC,ce=SpatialPowertrainThermal.EngineCapacity;
        double Engine(double c)=>(c-Ambient)*ce;
        SpatialCoolingCircuit.State Loop(double c,double r,bool fan=false)=>new SpatialCoolingCircuit.State(
            (c-Ambient)*SpatialCoolingCircuit.CoolantCapacity,(r-Ambient)*SpatialCoolingCircuit.RadiatorCapacity,fan);
        var cold=SpatialCoolingCircuit.Step(0,default,850,0,1);
        Require(cold.Stored.Total==0&&cold.EngineHeat==0&&cold.ThermostatOpening==0&&!cold.Stored.Fan,"Cold equilibrium");
        var warm=SpatialCoolingCircuit.Step(Engine(60),Loop(40,20),2000,0,1);
        Require(warm.EngineToCoolant>0&&warm.CoolantToRadiator==0&&warm.Stored.Radiator==0,"Cold thermostat bypass");
        var back=SpatialCoolingCircuit.Step(Engine(40),Loop(60,20),2000,0,1);
        Require(back.EngineToCoolant<0&&back.EngineHeat>Engine(40),"Passive reverse jacket exchange");
        var idle=SpatialCoolingCircuit.Step(Engine(110),Loop(100,90),0,0,1);
        var moving=SpatialCoolingCircuit.Step(Engine(110),Loop(100,90),3000,20,1);
        Require(moving.EngineToCoolant>idle.EngineToCoolant&&moving.CoolantToRadiator>idle.CoolantToRadiator&&
            moving.RadiatorToAir>idle.RadiatorToAir&&moving.ThermostatOpening==1&&moving.Stored.Fan,"Pump airflow and hot fan");
        var hold=SpatialCoolingCircuit.Step(Engine(95),Loop(95,95,true),0,0,.01);
        var off=SpatialCoolingCircuit.Step(Engine(95),Loop(95,95,false),0,0,.01);
        var stop=SpatialCoolingCircuit.Step(Engine(90),Loop(90,90,true),0,0,.01);
        Require(hold.Stored.Fan&&!off.Stored.Fan&&!stop.Stored.Fan&&hold.RadiatorToAir>off.RadiatorToAir,"Fan hysteresis");
        var midpoint=SpatialCoolingCircuit.Step(Engine(88.5),Loop(88.5,88.5),850,0,.01);
        Require(Math.Abs(midpoint.ThermostatOpening-.5)<1e-10,"Thermostat midpoint");
        // Synthetic long warm-up then cooldown, independently audit all six masses.
        var heat=default(SpatialPowertrainThermal.Heat);var loop=default(SpatialCoolingCircuit.State);
        double deposited=0,rejected=0;bool opened=false,fanSeen=false;
        for(int i=0;i<2400;i++)
        {
            var t=SpatialPowertrainThermal.Step(heat,i<1200?16000:0,0,0,0,0,0,i<1200?0:20,.5,loop,i<1200?2500:0);
            heat=t.Stored;loop=t.Cooling.Stored;deposited+=t.Input.Total;rejected+=t.TotalRejected;
            opened|=t.Cooling.ThermostatOpening>0;fanSeen|=loop.Fan;
            Require(Math.Abs(t.Residual)<1e-6&&heat.EngineC>=Ambient&&loop.CoolantC>=Ambient&&loop.RadiatorC>=Ambient,"Loop ledger");
        }
        Require(opened&&fanSeen&&Math.Abs(heat.Total+loop.Total-deposited+rejected)<1e-4,"Warm up and cool down audit");
        var a=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalThermal:true);
        var b=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalThermal:true,experimentalCoolingCircuit:false);
        for(int i=0;i<8;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            Require(a.ThermalState.Total==b.ThermalState.Total&&b.CoolingState.Total==0,"Disabled exact parity");
        }
        var initial=new SpatialPowertrainThermal.Heat(Engine(110),0,0,0);var initialLoop=Loop(100,80);
        var c=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalThermal:true,
            experimentalCoolingCircuit:true,initialHeat:initial,initialCoolant:initialLoop,experimentalThermalProtection:true);
        deposited=rejected=0;
        for(int i=0;i<64;i++)
        {
            c.Step(new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48));
            var t=c.LastThermalTick;deposited+=t.Input.Total;rejected+=t.TotalRejected;
            Require(t.CoolingCircuitEnabled&&Math.Abs(t.Residual)<1e-6&&Math.Abs(c.LastTick.EngineEnergyResidual)<1e-5&&
                c.TotalThermalEnergy==t.TotalStored,"Integrated cooling/protection audit");
        }
        Require(c.CoolingState.Fan&&rejected>0&&Math.Abs(c.TotalThermalEnergy-initial.Total-initialLoop.Total-deposited+rejected)<1e-5,"Integrated circuit balance");
        Console.WriteLine("VECTOR LAB SPATIAL COOLING CIRCUIT PASS | engine="+c.ThermalState.EngineC+" coolant="+
            c.CoolingState.CoolantC+" radiator="+c.CoolingState.RadiatorC+" rejected="+rejected+" J fan="+c.CoolingState.Fan);
        c.Reset();Require(c.TotalThermalEnergy==initial.Total+initialLoop.Total&&!c.CoolingState.Fan&&!c.LastThermalTick.CoolingCircuitEnabled,"Loop reset");
        bool denied=false;try{new RefinedSpatialDrivingSession(experimentalCoolingCircuit:true);}catch(ArgumentException){denied=true;}
        Require(denied,"Cooling dependency");
    }

    private static void SpatialThermalProtectionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        SpatialPowertrainThermal.Heat Heat(double engine,double clutch)=>new SpatialPowertrainThermal.Heat(
            (engine-SpatialPowertrainThermal.AmbientC)*SpatialPowertrainThermal.EngineCapacity,
            (clutch-SpatialPowertrainThermal.AmbientC)*SpatialPowertrainThermal.ClutchCapacity,0,0);
        var cold=SpatialPowertrainThermal.EvaluateProtection(default);
        Require(cold.EngineFactor==1&&cold.ClutchFactor==1,"Cold unrestricted");
        var mid=SpatialPowertrainThermal.EvaluateProtection(Heat(122.5,265));
        Require(Math.Abs(mid.EngineFactor-.675)<1e-10&&Math.Abs(mid.ClutchFactor-.6)<1e-10,"Linear fade midpoint");
        double prevE=1,prevC=1;
        for(int i=20;i<=400;i++)
        {
            var p=SpatialPowertrainThermal.EvaluateProtection(Heat(i,i));
            Require(p.EngineFactor<=prevE&&p.ClutchFactor<=prevC&&
                p.EngineFactor>=.35&&p.ClutchFactor>=.2,"Monotonic bounded protection");
            prevE=p.EngineFactor;prevC=p.ClutchFactor;
        }
        Require(prevE==.35&&prevC==.2,"Hot floor");
        var hot=Heat(140,350);var state=hot;
        for(int i=0;i<180;i++)state=SpatialPowertrainThermal.Step(state,0,0,0,0,0,0,20,1).Stored;
        var recovery=SpatialPowertrainThermal.EvaluateProtection(state);
        Require(recovery.EngineFactor==1&&recovery.ClutchFactor==1,"Cooling recovery");
        RefinedSpatialDrivingSession Create(bool protection,SpatialPowertrainThermal.Heat heat=default,bool tcs=false)=>
            new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:tcs?.15f:1f),manualTransmission:true,
                experimentalPhysicalPowertrain:true,experimentalThermal:true,experimentalThermalProtection:protection,
                initialHeat:heat,experimentalDrivetrainLosses:true,experimentalTcs:tcs);
        var a=Create(false);var b=Create(true);
        for(int i=0;i<8;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            Require(a.Rig.PhysicalEngineOmega==b.Rig.PhysicalEngineOmega&&a.ThermalState.Total==b.ThermalState.Total,
                "Cold protection exact parity");
        }
        var hotOff=Create(false,hot);var hotOn=Create(true,hot);
        double neutralOff=hotOff.Step(new RefinedSpatialDrivingSession.Input(gas:true)).EngineCombustionWork;
        double neutralOn=hotOn.Step(new RefinedSpatialDrivingSession.Input(gas:true)).EngineCombustionWork;
        Require(neutralOn<neutralOff&&hotOn.Powertrain.EngineRpm<hotOff.Powertrain.EngineRpm,"Hot engine combustion reduced");
        // Separate clutch-only hot trial: equal mechanical initial state and
        // fully depressed pedal through the shift so crank speeds stay equal.
        var clutchHot=Heat(20,370);var c=Create(false,clutchHot);var d=Create(true,clutchHot);
        for(int i=0;i<32;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true,manualGear:i==0?1:(int?)null,clutchPedal:1);
            c.Step(input);d.Step(input);SpatialBenchmarkPlan.RequireAxialParity(c,d);
        }
        var full=new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:0);
        var t0=c.Step(full);var t1=d.Step(full);
        Require(t1.RearInputAngularImpulse>0&&t1.RearInputAngularImpulse<t0.RearInputAngularImpulse&&
            d.ClutchEngagementCommand==1&&d.ThermalProtection.ClutchFactor==.2,"Hot clutch reduced capacity");
        var e=Create(true,hot,true);double heatIn=0,cooled=0;int cuts=0;
        for(int i=0;i<64;i++)
        {
            var t=e.Step(new RefinedSpatialDrivingSession.Input(gas:i<56,brake:i>=56,manualGear:i==0?1:(int?)null,clutchPedal:0));
            Require(Math.Abs(t.EngineEnergyResidual)<1e-5&&t.EngineClutchLoss>=0&&Math.Abs(e.LastThermalTick.Residual)<1e-7,
                "Hot combined mechanical/thermal audit");
            if(i>=56)Require(t.RearInputAngularImpulse==0,"Hot brake interlock");
            heatIn+=e.LastThermalTick.Input.Total;cooled+=e.LastThermalTick.Cooled.Total;cuts+=t.TcsInterventions;
        }
        Require(Math.Abs(e.ThermalState.Total-hot.Total-heatIn+cooled)<1e-6,"Hot cumulative balance");
        Console.WriteLine("VECTOR LAB SPATIAL THERMAL PROTECTION PASS | neutral combustion off/on="+neutralOff+"/"+neutralOn+
            " clutch impulse off/on="+t0.RearInputAngularImpulse+"/"+t1.RearInputAngularImpulse+" TCS cuts="+cuts);
        e.Reset();Require(e.ThermalState.Total==hot.Total&&e.LastThermalTick.Input.Total==0,"Reset restores scenario initial heat");
        bool rejected=false;try{new RefinedSpatialDrivingSession(experimentalThermalProtection:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Protection dependency");
    }

    private static void SpatialPowertrainThermalChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double dt=1.0/120;
        var cold=SpatialPowertrainThermal.Step(default,0,0,0,0,0,0,0,dt);
        Require(cold.Stored.Total==0&&cold.Stored.EngineC==20&&cold.Cooled.Total==0,"Ambient equilibrium");
        var heated=SpatialPowertrainThermal.Step(default,100,20,40,10,5,7,0,dt);
        Require(heated.EstimatedCombustionHeat==150&&heated.Input.Engine==170&&heated.Input.Clutch==40&&
            heated.Input.Gearbox==10&&heated.Input.FinalDrive==12,"Heat routing");
        Require(heated.Stored.EngineC>20&&heated.Stored.ClutchC>20&&Math.Abs(heated.Residual)<1e-8,"Heating");
        var initial=new SpatialPowertrainThermal.Heat(800000,60000,180000,120000);
        var still=SpatialPowertrainThermal.Step(initial,0,0,0,0,0,0,0,1);
        var moving=SpatialPowertrainThermal.Step(initial,0,0,0,0,0,0,20,1);
        Require(Math.Abs(still.Stored.Engine-initial.Engine*Math.Exp(-100.0/80000))<1e-8,"Analytic cooling");
        Require(moving.Stored.Engine<still.Stored.Engine&&moving.Stored.Clutch<still.Stored.Clutch&&
            moving.Stored.Gearbox<still.Stored.Gearbox&&moving.Stored.FinalDrive<still.Stored.FinalDrive,"Airflow cooling");
        var partition=initial;
        for(int i=0;i<120;i++)partition=SpatialPowertrainThermal.Step(partition,0,0,0,0,0,0,20,dt).Stored;
        Require(Math.Abs(partition.Total-moving.Stored.Total)<1e-6,"Cooling time partition");
        var state=default(SpatialPowertrainThermal.Heat);double supplied=0,removed=0;
        for(int i=0;i<7200;i++)
        {
            var t=SpatialPowertrainThermal.Step(state,i<3600?200*dt:0,i<3600?100*dt:0,
                i<3600?1200*dt:0,i<3600?50*dt:0,i<3600?25*dt:0,0,i<3600?0:20,dt);
            state=t.Stored;supplied+=t.Input.Total;removed+=t.Cooled.Total;
            Require(state.EngineC>=20&&state.ClutchC>=20&&Math.Abs(t.Residual)<1e-7,"Long thermal audit");
            if(i==3599)Require(state.ClutchC>25,"Sustained clutch heating");
        }
        Require(Math.Abs(state.Total-supplied+removed)<1e-6,"Cumulative thermal balance");
        bool rejected=false;try{SpatialPowertrainThermal.Step(default,0,0,-1,0,0,0,0,dt);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Negative heat rejected");
        var a=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalDrivetrainLosses:true,experimentalTcs:true,
            road:new RefinedSpatialRoad(grip:.15f));
        var b=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalDrivetrainLosses:true,experimentalTcs:true,
            road:new RefinedSpatialRoad(grip:.15f),experimentalThermal:true);
        supplied=removed=0;
        for(int i=0;i<64;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48);
            a.Step(input);var tick=b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            Require(a.Rig.PhysicalEngineOmega==b.Rig.PhysicalEngineOmega&&a.ThermalState.Total==0,"Thermal observation only");
            var t=b.LastThermalTick;
            Require(Math.Abs(t.Input.Engine-(tick.EngineDragLoss+tick.EngineCombustionWork*SpatialPowertrainThermal.CombustionWasteHeatRatio))<1e-8&&
                t.Input.Clutch==tick.EngineClutchLoss&&t.Input.Gearbox==tick.EngineGearLoss&&
                t.Input.FinalDrive==tick.EngineFinalDriveLoss+tick.DifferentialLoss,"Committed ledger only");
            supplied+=t.Input.Total;removed+=t.Cooled.Total;
        }
        Require(b.ThermalState.ClutchC>20&&b.ThermalState.EngineC>20&&b.ThermalState.GearboxC>20&&
            Math.Abs(b.ThermalState.Total-supplied+removed)<1e-7,"Integrated thermal balance");
        Console.WriteLine("VECTOR LAB SPATIAL THERMAL PASS | engine="+b.ThermalState.EngineC+" C clutch="+
            b.ThermalState.ClutchC+" C gearbox="+b.ThermalState.GearboxC+" C final="+b.ThermalState.FinalDriveC+
            " C input="+supplied+" J cooled="+removed+" J");
        b.Reset();Require(b.ThermalState.Total==0&&b.LastThermalTick.Input.Total==0,"Cold reset");
    }

    private static void SpatialDrivetrainLossChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double dt=1.0/480;
        double idle=SpatialEngineClutch.IdleOmega,I=SpatialEngineClutch.WheelInertia;
        int cases=0;
        foreach(int gear in new[]{-1,0,1,2,3,4,5,6})
        foreach(double engine in new[]{0d,idle,350,800})
        foreach(double left in new[]{-50d,0,10,50})
        foreach(double right in new[]{-50d,0,10,50})
        foreach(double engagement in new[]{0d,.25,1})
        {
            var ideal=SpatialEngineClutch.Step(engine,left,right,gear,.5,engagement,dt);
            var lossy=SpatialEngineClutch.Step(engine,left,right,gear,.5,engagement,dt,drivetrainLosses:true);
            double loss=lossy.GearLoss+lossy.FinalDriveLoss;
            Require(lossy.GearLoss>=0&&lossy.FinalDriveLoss>=0&&Math.Abs(lossy.EnergyResidual)<1e-6&&
                Math.Abs(lossy.EngineAngularResidual)<1e-8&&Math.Abs(lossy.WheelAngularResidual)<1e-8,"Loss ledger");
            Require(ideal.ClutchImpulse==lossy.ClutchImpulse&&Math.Abs(lossy.WheelImpulse)<=Math.Abs(ideal.WheelImpulse)+1e-9&&
                lossy.WheelImpulse*ideal.WheelImpulse>=0&&Math.Abs((lossy.LeftOmega-lossy.RightOmega)-(left-right))<1e-9,"Passive equal axle transfer");
            Require(Math.Abs(SpatialEngineClutch.Energy(ideal.EngineOmega,ideal.LeftOmega,ideal.RightOmega)-
                SpatialEngineClutch.Energy(lossy.EngineOmega,lossy.LeftOmega,lossy.RightOmega)-loss)<1e-6,"Actual energy loss");
            if(gear==0||engagement==0)Require(loss==0&&ideal.EngineOmega==lossy.EngineOmega&&ideal.LeftOmega==lossy.LeftOmega&&ideal.RightOmega==lossy.RightOmega,"No disconnected loss");
            if(ideal.ClutchImpulse>0)
            {
                double mean=(left+right)*.5,after=(ideal.LeftOmega+ideal.RightOmega)*.5;
                double expected=Math.Max(0,I*(after-mean)*(after+mean))*(1-SpatialEngineClutch.GearEfficiency(gear)*SpatialEngineClutch.FinalDriveEfficiency);
                Require(Math.Abs(loss-expected)<1e-8,"Forward receiving work fraction");
            }
            cases++;
        }
        var forward=SpatialEngineClutch.Step(idle,0,0,1,1,1,dt,drivetrainLosses:true);
        var reverse=SpatialEngineClutch.Step(idle,0,0,-1,1,1,dt,drivetrainLosses:true);
        var overrun=SpatialEngineClutch.Step(idle,30,30,1,0,1,dt,drivetrainLosses:true);
        Require(forward.WheelImpulse>0&&reverse.WheelImpulse<0&&forward.GearLoss>0&&reverse.FinalDriveLoss>0&&
            overrun.ClutchImpulse<0&&overrun.CrankMeshDragImpulse>0&&overrun.GearLoss>0&&overrun.FinalDriveLoss>0,"Both flow directions");
        var a=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true);
        var b=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true,experimentalDrivetrainLosses:false);
        for(int i=0;i<8;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            Require(a.Rig.PhysicalEngineOmega==b.Rig.PhysicalEngineOmega&&b.LastTick.EngineGearLoss==0&&b.LastTick.EngineFinalDriveLoss==0,"Disabled parity");
        }
        foreach(float grip in new[]{1f,.15f})
        {
            var s=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),experimentalTcs:true,
                experimentalAbs:true,experimentalPhysicalPowertrain:true,experimentalDrivetrainLosses:true);
            double gear=0,final=0,work=0,drag=0,clutch=0,drive=0;int cuts=0;
            for(int i=0;i<80;i++)
            {
                var before=s.Rig.Momentum();
                var t=s.Step(new RefinedSpatialDrivingSession.Input(gas:i<64,brake:i>=64));
                var residual=s.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
                Require(residual.magnitude<.2f&&Math.Abs(t.EngineEnergyResidual)<1e-5&&
                    t.EngineGearLoss>=0&&t.EngineFinalDriveLoss>=0&&t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6,"Integrated drivetrain loss ledger");
                if(i>=64)Require(t.EngineGearLoss==0&&t.EngineFinalDriveLoss==0,"Service brake clutch disconnected");
                gear+=t.EngineGearLoss;final+=t.EngineFinalDriveLoss;work+=t.EngineCombustionWork;
                drag+=t.EngineDragLoss;clutch+=t.EngineClutchLoss;drive+=t.DriveWork;cuts+=t.TcsInterventions;
            }
            double delta=.5*SpatialEngineClutch.EngineInertia*(s.Rig.PhysicalEngineOmega*s.Rig.PhysicalEngineOmega-idle*idle);
            Require(gear>0&&final>0&&Math.Abs(delta+drive-work+drag+clutch+gear+final)<1e-4,"Cumulative lossy drivetrain audit");
            if(grip<1)Require(cuts>0,"Losses with TCS intervention");
            Console.WriteLine("VECTOR LAB DRIVETRAIN LOSS | grip="+grip+" gear="+gear+" final="+final+" wheel="+drive+" cuts="+cuts);
            s.Reset();Require(s.LastTick.EngineGearLoss==0&&s.LastTick.EngineFinalDriveLoss==0,"Loss reset");
        }
        Console.WriteLine("VECTOR LAB SPATIAL DRIVETRAIN LOSSES PASS | cases="+cases);
    }

    private static void SpatialEngineIgnitionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double dt=1.0/480;
        var stopped=SpatialEngineClutch.Step(0,0,0,0,1,0,dt,running:false);
        Require(stopped.EngineOmega==0&&stopped.CombustionWork==0&&stopped.StarterWork==0,"No automatic revival");
        var cranking=SpatialEngineClutch.Step(0,0,0,0,1,0,dt,running:false,starter:true);
        Require(cranking.EngineOmega>0&&cranking.CombustionWork==0&&cranking.StarterWork>0&&
            Math.Abs(cranking.EnergyResidual)<1e-9,"Starter energy");
        var a=new RefinedSpatialDrivingSession(manualTransmission:true,experimentalPhysicalPowertrain:true);
        var b=new RefinedSpatialDrivingSession(manualTransmission:true,experimentalPhysicalPowertrain:true,experimentalIgnition:false);
        for(int i=0;i<8;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            Require(a.Rig.PhysicalEngineOmega==b.Rig.PhysicalEngineOmega&&b.LastTick.EngineStarterWork==0,"Disabled ignition parity");
        }
        var s=new RefinedSpatialDrivingSession(manualTransmission:true,experimentalPhysicalPowertrain:true,experimentalIgnition:true);
        int stalls=0,starts=0;double starterWork=0,peak=0;
        RefinedSpatialSuspension.Tick Step(RefinedSpatialDrivingSession.Input input)
        {
            var t=s.Step(input);stalls+=t.EngineStalls;starts+=t.EngineStarts;starterWork+=t.EngineStarterWork;
            peak=Math.Max(peak,Math.Abs(t.EngineEnergyResidual));
            Require(Math.Abs(t.EngineEnergyResidual)<1e-5&&t.EngineStarterWork>=0&&t.EngineClutchLoss>=0,"Ignition integrated energy");
            return t;
        }
        Step(new RefinedSpatialDrivingSession.Input(manualGear:1,clutchPedal:1));
        for(int i=0;i<30;i++)Step(new RefinedSpatialDrivingSession.Input(clutchPedal:1));
        for(int i=0;i<180&&s.Rig.PhysicalEngineRunning;i++)Step(new RefinedSpatialDrivingSession.Input(clutchPedal:0));
        Require(!s.Rig.PhysicalEngineRunning&&stalls==1,"Loaded clutch stall");
        var denied=Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:0,starter:true));
        Require(!s.StarterAllowed&&denied.EngineStarterWork==0&&denied.EngineCombustionWork==0&&!s.Rig.PhysicalEngineRunning,"In-gear starter interlock");
        for(int i=0;i<12;i++)Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:1));
        Require(!s.Rig.PhysicalEngineRunning&&s.LastTick.EngineCombustionWork==0,"No restart by throttle");
        for(int i=0;i<180&&!s.Rig.PhysicalEngineRunning;i++)
        {
            var t=Step(new RefinedSpatialDrivingSession.Input(clutchPedal:1,starter:true));
            Require(t.RearInputAngularImpulse==0&&t.DriveWork==0,"Starter disconnected");
        }
        Require(s.Rig.PhysicalEngineRunning&&starts==1&&starterWork>0,"Explicit restart");
        Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:1,starter:true));
        Require(s.LastTick.EngineStarterWork==0&&s.LastTick.EngineCombustionWork>0,"Starter cuts out when running");
        Console.WriteLine("VECTOR LAB SPATIAL IGNITION PASS | stalls="+stalls+" starts="+starts+" starter work="+starterWork+" J residual="+peak);
        s.Reset();Require(s.Rig.PhysicalEngineRunning&&s.Rig.PhysicalEngineOmega==SpatialEngineClutch.IdleOmega&&!s.StarterAllowed,"Ignition reset");
    }

    private static void SpatialClutchPedalChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        RefinedSpatialDrivingSession Create()=>new RefinedSpatialDrivingSession(manualTransmission:true,experimentalPhysicalPowertrain:true);
        var open=Create();var half=Create();var closed=Create();
        foreach(var s in new[]{open,half,closed})
        {
            s.Step(new RefinedSpatialDrivingSession.Input(manualGear:1,clutchPedal:1));
            for(int i=0;i<30;i++)s.Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:1));
            Require(s.Powertrain.Gear==1&&!s.Powertrain.Shifting&&s.LastTick.DriveWork==0&&s.ClutchEngagementCommand==0,"Free rev before launch");
        }
        SpatialBenchmarkPlan.RequireAxialParity(open,half);SpatialBenchmarkPlan.RequireAxialParity(open,closed);
        var a=open.Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:1));
        var b=half.Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:.75f));
        var c=closed.Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:0));
        Require(a.RearInputAngularImpulse==0&&a.DriveWork==0&&a.EngineClutchLoss==0&&
            b.RearInputAngularImpulse>0&&c.RearInputAngularImpulse>b.RearInputAngularImpulse,"Pedal scales transmitted torque");
        Require(open.Rig.PhysicalEngineOmega>half.Rig.PhysicalEngineOmega&&half.Rig.PhysicalEngineOmega>closed.Rig.PhysicalEngineOmega,"Pedal changes crank reaction");
        Require(half.ClutchEngagementCommand==.25&&closed.ClutchEngagementCommand==1,"Explicit pedal convention");
        double work=0;
        for(int i=0;i<24;i++)
        {
            var before=half.Rig.Momentum();
            var t=half.Step(new RefinedSpatialDrivingSession.Input(gas:true,clutchPedal:.5f));
            var residual=half.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(residual.magnitude<.2f&&Math.Abs(t.EngineEnergyResidual)<1e-5&&t.EngineClutchLoss>=0&&
                t.TireLoss>=-1e-7&&half.ClutchEngagementCommand==.5,"Partial clutch physical audit");
            work+=t.DriveWork;
        }
        Require(work>0&&half.ForwardSpeed>0,"Half clutch launch");
        var braking=half.Step(new RefinedSpatialDrivingSession.Input(gas:true,brake:true,clutchPedal:0));
        Require(braking.RearInputAngularImpulse==0&&half.ClutchEngagementCommand==0,"Brake safety override");
        var shift=half.Step(new RefinedSpatialDrivingSession.Input(gas:true,manualGear:0,clutchPedal:0));
        Require(half.Powertrain.Gear==0&&shift.RearInputAngularImpulse==0&&half.ClutchEngagementCommand==0,"Shift/neutral override");
        foreach(float value in new[]{float.NaN,float.PositiveInfinity,-.1f,1.1f})
        {
            int ticks=half.Ticks;bool rejected=false;
            try{half.Step(new RefinedSpatialDrivingSession.Input(clutchPedal:value));}catch(ArgumentException){rejected=true;}
            Require(rejected&&half.Ticks==ticks,"Invalid pedal rejected before tick");
        }
        foreach(var s in new[]{new RefinedSpatialDrivingSession(manualTransmission:true),new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:true)})
        {
            bool rejected=false;try{s.Step(new RefinedSpatialDrivingSession.Input(clutchPedal:.5f));}catch(ArgumentException){rejected=true;}
            Require(rejected&&s.Ticks==0,"Pedal only in physical manual mode");
        }
        half.Reset();Require(!half.LastClutchPedal.HasValue&&half.ClutchEngagementCommand==0&&half.Powertrain.Gear==0,"Clutch reset");
        Console.WriteLine("VECTOR LAB SPATIAL CLUTCH PEDAL PASS | open/partial/full impulse="+a.RearInputAngularImpulse+"/"+b.RearInputAngularImpulse+"/"+c.RearInputAngularImpulse+" | half-clutch work="+work);
    }

    private static void SpatialEngineClutchIntegrationChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        double idle=SpatialEngineClutch.IdleOmega;
        var full=SpatialEngineClutch.Step(idle,0,0,1,1,1,1.0/480);
        var cut=SpatialEngineClutch.Step(idle,0,0,1,1,1,1.0/480,10);
        Require(cut.WheelImpulse<full.WheelImpulse&&cut.EngineOmega>full.EngineOmega&&
            Math.Abs(cut.WheelImpulse*480-10)<1e-9,"Reduced torque retained at crank");
        var a=new RefinedSpatialDrivingSession();
        var b=new RefinedSpatialDrivingSession(experimentalPhysicalPowertrain:false);
        for(int i=0;i<8;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            Require(!b.LastTick.PhysicalPowertrain,"Default unchanged");
        }
        foreach(float grip in new[]{1f,.15f})
        {
            var c=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                experimentalAbs:true,experimentalTcs:true,manualTransmission:true,experimentalPhysicalPowertrain:true);
            double drive=0,combustion=0,drag=0,clutch=0,peak=0;
            int cuts=0;
            for(int i=0;i<80;i++)
            {
                var before=c.Rig.Momentum();
                var t=c.Step(new RefinedSpatialDrivingSession.Input(gas:i<64,brake:i>=64,manualGear:i==4?1:(int?)null));
                var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
                Require(t.PhysicalPowertrain&&residual.magnitude<.2f&&t.TireLoss>=-1e-7&&t.BrakeLoss>=-1e-7&&
                    t.MaxAngularResidual<1e-6&&Math.Abs(t.EngineEnergyResidual)<1e-5&&t.EngineMaxSliceResidual<1e-6&&
                    t.EngineClutchLoss>=0&&t.EngineDragLoss>=0,"Integrated engine transfer ledger");
                Require(Math.Abs(c.Powertrain.EngineRpm-c.Rig.PhysicalEngineOmega/SpatialEngineClutch.RpmToRadians)<1e-8,"Actual RPM feedback");
                if(c.Powertrain.Gear==0||c.Powertrain.Shifting||i>=64)
                    Require(t.RearInputAngularImpulse==0&&t.DriveWork==0,"Neutral/shift/service brake disengages");
                drive+=t.DriveWork;combustion+=t.EngineCombustionWork;drag+=t.EngineDragLoss;clutch+=t.EngineClutchLoss;
                cuts+=t.TcsInterventions;peak=Math.Max(peak,Math.Abs(t.EngineEnergyResidual));
            }
            double delta=.5*SpatialEngineClutch.EngineInertia*(c.Rig.PhysicalEngineOmega*c.Rig.PhysicalEngineOmega-idle*idle);
            Require(drive>0&&clutch>0&&Math.Abs(delta+drive-combustion+drag+clutch)<1e-4,"Cumulative crank to actual wheel energy");
            if(grip<1)Require(cuts>0,"Low grip clutch TCS exercised");
            Console.WriteLine("VECTOR LAB ENGINE INTEGRATION | grip="+grip+" wheel work="+drive+" clutch="+clutch+" cuts="+cuts+" residual="+peak);
            c.Reset();Require(c.Rig.PhysicalEngineOmega==idle&&c.Powertrain.Gear==0&&!c.LastTick.PhysicalPowertrain,"Physical reset");
        }
        var broken=new RefinedSpatialDrivingSession(breakable:true,experimentalPhysicalPowertrain:true);
        var rear=RefinedSuspensionSupport.Corner.RearLeft;
        broken.Rig.BreakGuide(rear,0);broken.Rig.BreakGuide(rear,1);
        var tBroken=broken.Step(new RefinedSpatialDrivingSession.Input(gas:true));
        Require(tBroken.RearInputAngularImpulse==0&&tBroken.DriveWork==0&&tBroken.EngineClutchLoss==0&&broken.Rig.PhysicalEngineOmega>idle,"Disconnected axle free rev");
        Console.WriteLine("VECTOR LAB SPATIAL ENGINE CLUTCH INTEGRATION PASS");
    }

    private static void SpatialEngineClutchChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double dt=1.0/480;
        double idle=SpatialEngineClutch.IdleOmega;
        var neutral=SpatialEngineClutch.Step(idle,0,0,0,1,1,dt);
        Require(neutral.EngineOmega>idle&&neutral.ClutchImpulse==0&&neutral.LeftOmega==0,"Neutral free rev");
        var open=SpatialEngineClutch.Step(idle,1,2,1,1,0,dt);
        Require(open.LeftOmega==1&&open.RightOmega==2&&open.ClutchLoss==0,"Disengaged clutch");
        var launch=SpatialEngineClutch.Step(idle,0,0,1,1,1,dt);
        var reverse=SpatialEngineClutch.Step(idle,0,0,-1,1,1,dt);
        Require(launch.WheelImpulse>0&&reverse.WheelImpulse<0&&launch.ClutchLoss>0,"Forward and reverse transfer");
        var overrun=SpatialEngineClutch.Step(idle,30,30,1,0,1,dt);
        Require(overrun.ClutchImpulse<0&&overrun.WheelImpulse<0&&overrun.EngineOmega>idle,"Engine braking");
        var redline=SpatialEngineClutch.Step(SpatialEngineClutch.RedlineOmega,0,0,0,1,0,dt);
        Require(redline.CombustionImpulse==0&&redline.EngineOmega<SpatialEngineClutch.RedlineOmega,"Fuel cutoff");
        foreach(int gear in new[]{-1,0,1,2,3,4,5,6})
        foreach(double e in new[]{0d,idle,350,800})
        foreach(double l in new[]{-50d,0,10,50})
        foreach(double r in new[]{-50d,0,10,50})
        foreach(double throttle in new[]{0d,.5,1})
        foreach(double engagement in new[]{0d,.25,1})
        {
            var t=SpatialEngineClutch.Step(e,l,r,gear,throttle,engagement,dt);
            double ratio=RefinedDrivingPowertrain.SignedOverallRatio(gear);
            Require(t.EngineOmega>=-1e-10&&t.DragLoss>=0&&t.ClutchLoss>=0&&
                Math.Abs(t.EnergyResidual)<1e-6&&Math.Abs(t.EngineAngularResidual)<1e-8&&Math.Abs(t.WheelAngularResidual)<1e-8,"Engine/clutch ledger");
            Require(Math.Abs(t.ClutchImpulse)<=SpatialEngineClutch.ClutchCapacity*engagement*dt+1e-9&&
                Math.Abs(t.SlipAfter)<=Math.Abs(t.SlipBefore)+1e-8&&t.SlipAfter*t.SlipBefore>=-1e-8,"Passive coupling bound");
            Require(Math.Abs(t.WheelImpulse-ratio*t.ClutchImpulse*.5)<1e-10&&
                Math.Abs((t.LeftOmega-t.RightOmega)-(l-r))<1e-9,"Ideal equal torque ratio");
            if(gear==0||engagement==0)Require(t.ClutchImpulse==0&&t.LeftOmega==l&&t.RightOmega==r,"Disconnected exact parity");
        }
        // Repeated launch with progressive clutch engagement and no external
        // wheel contact, then closed-throttle overrun. Audit cumulative work.
        double engine=idle,left=0,right=0,work=0,drag=0,loss=0;
        double initial=SpatialEngineClutch.Energy(engine,left,right);
        for(int i=0;i<960;i++)
        {
            double pedal=Math.Min(1,i/120.0);
            var t=SpatialEngineClutch.Step(engine,left,right,1,i<480?1:0,pedal,dt);
            engine=t.EngineOmega;left=t.LeftOmega;right=t.RightOmega;
            work+=t.CombustionWork;drag+=t.DragLoss;loss+=t.ClutchLoss;
        }
        double final=SpatialEngineClutch.Energy(engine,left,right);
        Require(left>0&&right==left&&loss>0&&drag>0&&Math.Abs(final-initial-work+drag+loss)<1e-6,"Repeated coupled energy");
        Console.WriteLine("VECTOR LAB SPATIAL ENGINE CLUTCH PASS | 4608 cases | final rpm="+
            engine/SpatialEngineClutch.RpmToRadians+" | combustion="+work+" J | drag="+drag+" J | clutch="+loss+" J");
    }

    private static void SpatialGearRequestChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var request=new SpatialGearRequest();
        Require(!request.Consume().HasValue,"Initial empty");
        foreach(int gear in new[]{-1,0,1,2,3,4,5,6})
        {
            request.Request(gear);
            Require(request.Consume()==gear&&!request.Consume().HasValue,"Single physics-tick consumption");
        }
        request.Request(1);request.Request(2);
        Require(request.Consume()==2,"Latest input wins across zero-tick frames");
        request.Request(-1);request.Clear();
        Require(!request.Consume().HasValue,"Pause/reset clears input");
        request.Request(3);
        bool rejected=false;try{request.Request(7);}catch(ArgumentOutOfRangeException){rejected=true;}
        Require(rejected&&request.Consume()==3,"Invalid request does not replace valid one");
        Console.WriteLine("VECTOR LAB SPATIAL GEAR REQUEST PASS");
    }

    private static void SpatialManualTransmissionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double dt=1.0/120;
        var p=new RefinedDrivingPowertrain(manualTransmission:true);
        var commands=new RefinedTireDrive.Command[4];
        void Step(double speed=0,double rpm=0,bool gas=false,bool reverse=false,bool brake=false,int? gear=null)=>
            p.Step(dt,speed,rpm,rpm,gas,reverse,brake,0,commands,gear);
        void Finish()
        {
            for(int i=0;i<30;i++)Step();
            Require(!p.Shifting,"Manual shift finished");
        }
        Require(p.Gear==0&&p.ManualTransmission,"Manual starts neutral");
        Step(gas:true);Require(p.WheelTorque==0&&p.EngineRpm>RefinedDrivingPowertrain.IdleRpm,"Neutral rev");
        Step(gas:true,gear:1);Require(p.Gear==1&&p.Shifting&&p.WheelTorque==0&&
            p.LastShiftDecision==RefinedDrivingPowertrain.ShiftDecision.Accepted,"First gear shift");
        Step(gas:true,gear:2);Require(p.Gear==1&&p.LastShiftDecision==RefinedDrivingPowertrain.ShiftDecision.Busy,"Busy shift rejection");
        Finish();Step(gas:true);Require(p.WheelTorque>0&&commands[0].DriveTorque==0&&commands[2].DriveTorque==commands[3].DriveTorque,"Manual forward rear drive");
        Step(speed:5,rpm:600,gear:-1);Require(p.Gear==1&&p.LastShiftDecision==RefinedDrivingPowertrain.ShiftDecision.DirectionInterlock,"Moving reverse rejection");
        Step(speed:5,rpm:600,gear:6);Require(p.Gear==6&&p.Shifting,"Explicit upshift");Finish();
        Step(speed:5,rpm:700,gear:1);Require(p.Gear==6&&p.LastShiftDecision==RefinedDrivingPowertrain.ShiftDecision.OverRev,"Overrev downshift rejection");
        Step(speed:5,rpm:600,gas:true);Require(p.Gear==6,"No automatic downshift");
        Step(gear:0);Require(p.Gear==0&&p.WheelTorque==0,"Neutral disconnect");Finish();
        Step(speed:2,gear:-1);Require(p.Gear==0&&p.LastShiftDecision==RefinedDrivingPowertrain.ShiftDecision.DirectionInterlock,"Neutral cannot bypass reverse interlock");
        Step(gear:-1);Finish();Step(gas:true);Require(p.Gear==-1&&p.WheelTorque<0,"Explicit reverse throttle");
        Step(gas:true,speed:2);Require(p.WheelTorque==0&&p.BrakeTorque==900,"Opposite motion interlock");
        Step(gas:true,reverse:true);Require(p.WheelTorque==0&&p.BrakeTorque==900,"Legacy reverse pedal brake");
        Step(speed:-2,gear:1);Require(p.Gear==-1&&p.LastShiftDecision==RefinedDrivingPowertrain.ShiftDecision.DirectionInterlock,"Forward direction interlock");
        p.Reset();Require(p.Gear==0&&!p.Shifting&&p.LastShiftDecision==RefinedDrivingPowertrain.ShiftDecision.None,"Manual reset");
        bool rejected=false;try{Step(gear:7);}catch(ArgumentException){rejected=true;}
        Require(rejected&&p.Gear==0,"Invalid gear rejected before mutation");
        var a=new RefinedSpatialDrivingSession();var b=new RefinedSpatialDrivingSession(manualTransmission:false);
        var c=new RefinedSpatialDrivingSession(manualTransmission:true,experimentalAbs:true,experimentalTcs:true);
        double driven=0;int accepted=0;
        for(int i=0;i<64;i++)
        {
            var automatic=new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48);
            a.Step(automatic);b.Step(automatic);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var input=new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48,manualGear:i==0?1:(int?)null);
            var before=c.Rig.Momentum();var t=c.Step(input);
            var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(residual.magnitude<.2f&&t.TireLoss>=-1e-7&&t.BrakeLoss>=-1e-7&&t.MaxAngularResidual<1e-6,"Manual integration audit");
            if(c.Powertrain.Shifting)Require(c.Powertrain.WheelTorque==0,"No shift drive");
            if(c.Powertrain.LastShiftDecision==RefinedDrivingPowertrain.ShiftDecision.Accepted)accepted++;
            driven+=t.DriveWork;
        }
        Require(accepted==1&&c.Powertrain.Gear==1&&driven>0,"Manual integrated drive exercised");
        c.Reset();Require(c.Powertrain.Gear==0&&c.Ticks==0,"Manual session reset");
        Console.WriteLine("VECTOR LAB SPATIAL MANUAL TRANSMISSION PASS | neutral, shift interruption, direction, overrev, automatic parity, physics audit");
    }

    private static void SpatialTcsLaunchCompensationChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double r=.33,I=1.2,dt=1.0/480,load=3500;
        foreach(double grip in new[]{.15,1d})
        {
            double old=SpatialTcsController.Limit(0,0,r,I,750,load,grip,dt,false);
            double improved=SpatialTcsController.Limit(0,0,r,I,750,load,grip,dt,true);
            Require(improved>old&&improved<=750,"Launch torque allowance");
            double expected=RefinedTireFriction.LongitudinalMu*grip*load*dt*
                (1.0/RefinedUnsprungSuspension.WheelMass+r*r/I);
            double start=SpatialTcsController.RimCeiling(0,r,I,load,grip,dt);
            double legacy=SpatialTcsController.RimCeiling(0,r,I,load,grip,dt,false);
            Require(Math.Abs(start-legacy-expected)<1e-10,"Impulse-derived launch margin");
            double mid=SpatialTcsController.RimCeiling(2,r,I,load,grip,dt)-
                SpatialTcsController.RimCeiling(2,r,I,load,grip,dt,false);
            Require(Math.Abs(mid-expected*.5)<1e-10,"Launch fade");
            foreach(double speed in new[]{3d,8,20})
            foreach(double rim in new[]{0d,3,10,30})
                Require(SpatialTcsController.Limit(speed,rim/r,r,I,750,load,grip,dt,true)==
                    SpatialTcsController.Limit(speed,rim/r,r,I,750,load,grip,dt,false),"High speed parity");
            Require(SpatialTcsController.Limit(-2,0,r,I,750,load,grip,dt,true)==
                SpatialTcsController.Limit(-2,0,r,I,750,load,grip,dt,false),"Opposite direction legacy");
            var road=new RefinedSpatialRoad(grip:(float)grip);
            RefinedSpatialDrivingSession Create(bool tcs,bool compensation)=>new RefinedSpatialDrivingSession(
                road:road,experimentalTcs:tcs,tcsLaunchCompensation:compensation);
            var a=Create(true,false);var b=Create(true,true);
            var offA=Create(false,false);var offB=Create(false,true);
            SpatialBenchmarkPlan.RequireAxialParity(a,b);
            double cutA=0,cutB=0,peakA=0,peakB=0;
            for(int i=0;i<24;i++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:true);
                a.Step(input);var before=b.Rig.Momentum();var t=b.Step(input);
                offA.Step(input);offB.Step(input);SpatialBenchmarkPlan.RequireAxialParity(offA,offB);
                var residual=b.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
                Require(residual.magnitude<.2f&&t.TireLoss>=-1e-7&&t.BrakeLoss>=-1e-7&&
                    t.MaxAngularResidual<1e-6&&t.MaxDifferentialResidual<1e-6,"Launch physics ledger");
                Require(Math.Abs(2*b.Powertrain.WheelTorque*RefinedSpatialDrivingSession.Dt-t.RearInputAngularImpulse-
                    t.RejectedAxleAngularImpulse-t.TcsRejectedAxleAngularImpulse)<1e-6,"Launch axle accounting");
                cutA+=a.LastTick.TcsCutAngularImpulse;cutB+=t.TcsCutAngularImpulse;
                for(int wheel=2;wheel<4;wheel++)
                {
                    var c=(RefinedSuspensionSupport.Corner)wheel;
                    peakA=Math.Max(peakA,Math.Abs(r*a.Rig.AngularSpeed(c)));
                    peakB=Math.Max(peakB,Math.Abs(r*b.Rig.AngularSpeed(c)));
                }
            }
            Console.WriteLine("VECTOR LAB TCS LAUNCH COMPARISON | grip="+grip+" speed legacy/new/off="+
                a.ForwardSpeed+"/"+b.ForwardSpeed+"/"+offA.ForwardSpeed+" cut legacy/new="+cutA+"/"+cutB+
                " peak rim speed legacy/new="+peakA+"/"+peakB);
            Require(b.ForwardSpeed>a.ForwardSpeed&&cutB<cutA,"Improved short launch versus legacy TCS");
            Require(!double.IsNaN(peakB)&&!double.IsInfinity(peakB),"Finite launch spin");
        }
        Console.WriteLine("VECTOR LAB SPATIAL TCS LAUNCH COMPENSATION PASS");
    }

    private static void SpatialTcsChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double r=.33,I=1.2,dt=1.0/480;
        double Limit(double u,double w,double torque,double grip=1,double load=3500)=>
            SpatialTcsController.Limit(u,w,r,I,torque,load,grip,dt);
        Require(Limit(0,0,750)>0&&Limit(0,0,750)<=750,"Launch allowance");
        Require(Limit(0,0,750,.1)<Limit(0,0,750),"Low grip cut");
        Require(Limit(8,16/r,750)==0,"Overspin cut");
        Require(Limit(8,8/r,750)==-Limit(-8,-8/r,-750),"Reverse symmetry");
        Require(Limit(0,0,750,0)==0&&Limit(0,0,750,1,0)==0,"Airborne and zero grip");
        foreach(double speed in new[]{-20d,-2,0,2,20})
        foreach(double rim in new[]{-30d,-2,0,2,30})
        foreach(double torque in new[]{-750d,-100,0,100,750})
        foreach(double grip in new[]{0d,.1,1,2})
        foreach(double load in new[]{0d,3500})
        {
            double actual=Limit(speed,rim/r,torque,grip,load);
            Require(Math.Abs(actual)<=Math.Abs(torque)+1e-9&&actual*torque>=0,"No invented or reversed drive");
            if(actual!=0)
            {
                double direction=Math.Sign(torque),u=Math.Max(0,direction*speed);
                double ceiling=SpatialTcsController.RimCeiling(direction*speed,r,I,load,grip,dt,direction*speed>=0);
                Require(direction*(rim+r*actual*dt/I)<=ceiling+1e-9,"Predicted rim ceiling");
            }
        }
        RefinedSpatialDrivingSession Create(bool tcs)=>new RefinedSpatialDrivingSession(
            road:new RefinedSpatialRoad(grip:.15f),experimentalAbs:true,experimentalTcs:tcs);
        var a=Create(false);var b=Create(false);var c=Create(true);
        for(int i=0;i<8;i++)
        {
            a.Step(default);b.Step(default);c.Step(default);
            SpatialBenchmarkPlan.RequireAxialParity(a,b);SpatialBenchmarkPlan.RequireAxialParity(a,c);
        }
        int interventions=0,mask=0;double cut=0,driveA=0,driveC=0;
        for(int i=0;i<64;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48,steer:i>=24?.12f:0);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=c.Rig.Momentum();var t=c.Step(input);
            var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(residual.magnitude<.2f&&t.TireLoss>=-1e-7&&t.BrakeLoss>=-1e-7&&
                t.MaxAngularResidual<1e-6&&t.DifferentialLoss>=-1e-7&&t.MaxDifferentialResidual<1e-6,"TCS physics ledger");
            double requested=2*c.Powertrain.WheelTorque*RefinedSpatialDrivingSession.Dt;
            Require(Math.Abs(requested-t.RearInputAngularImpulse-t.RejectedAxleAngularImpulse-
                t.TcsRejectedAxleAngularImpulse)<1e-6,"Axle command accounting");
            Require(t.TcsInterventions>=0&&t.TcsInterventions<=4&&(t.TcsWheelMask&~12)==0&&t.TcsCutAngularImpulse>=0,"TCS telemetry");
            if(i>=48)Require(t.TcsInterventions==0,"No drive cut while braking");
            interventions+=t.TcsInterventions;mask|=t.TcsWheelMask;cut+=t.TcsCutAngularImpulse;
            driveA+=a.LastTick.DriveWork;driveC+=t.DriveWork;
        }
        Require(interventions>0&&mask!=0&&cut>0&&a.LastTick.TcsCutAngularImpulse==0,"Integrated TCS exercised");
        Console.WriteLine("VECTOR LAB SPATIAL TCS PASS | interventions="+interventions+" mask="+mask+" cut="+cut+
            " drive work off/on="+driveA+"/"+driveC);
        c.Reset();Require(c.LastTick.TcsInterventions==0&&c.LastTick.TcsWheelMask==0&&c.LastTick.TcsCutAngularImpulse==0,"TCS reset");
    }

    private static void SpatialAbsChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double radius=.33,inertia=1.2;
        double Limit(double u,double w,double requested,double surface=1)=>
            SpatialAbsController.Limit(u,w,radius,inertia,requested,surface);
        double rolling=8/radius;
        Require(Limit(8,rolling,100)<100&&Limit(8,rolling,100)>0,"Rolling brake limit");
        Require(Limit(8,rolling,100)==Limit(-8,-rolling,100),"Reverse symmetry");
        Require(Limit(8,rolling*.5,2)==0&&Limit(8,-rolling,2)==0,"Release already locked or counterrotating");
        Require(Limit(1,1/radius,1)==1&&Limit(8,rolling,1,0)==1,"Low speed and zero grip bypass");
        Require(Limit(8,rolling,0)==0,"No invented brake");
        Require(Limit(8,rolling,100,.2)<Limit(8,rolling,100,1),"Low-grip target");
        foreach(double u in new[]{-20d,-3,-2.5,-1,0,1,2.5,3,20})
        foreach(double ratio in new[]{-1d,0,.5,.9,1,1.2})
        foreach(double grip in new[]{0d,.2,1,2})
        foreach(double request in new[]{0d,.5,2,50})
        {
            double w=u/radius*ratio,actual=Limit(u,w,request,grip);
            double next=w-Math.Sign(w)*actual/inertia;
            Require(actual>=0&&actual<=request+1e-10&&Math.Abs(next)<=Math.Abs(w)+1e-10&&next*w>=-1e-10,"Passive brake bound");
            if(Math.Abs(u)>=SpatialAbsController.FullControlSpeed&&grip>0)
            {
                double floor=(1-SpatialAbsController.TargetSlip(grip))*Math.Abs(u)/radius;
                if(Math.Sign(u)*w>=floor)Require(Math.Sign(u)*next>=floor-1e-9,"Predicted slip cap");
            }
        }
        var a=new RefinedSpatialDrivingSession();
        var b=new RefinedSpatialDrivingSession(experimentalAbs:false);
        var c=new RefinedSpatialDrivingSession(experimentalAbs:true);
        for(int i=0;i<12;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            a.Step(input);b.Step(input);c.Step(input);
            SpatialBenchmarkPlan.RequireAxialParity(a,b);SpatialBenchmarkPlan.RequireAxialParity(a,c);
        }
        foreach(var session in new[]{a,b,c})
        {
            session.Reset();
            // Locked-wheel initial condition: matched body/hub translational
            // speed, initially zero spin. No hidden change to wheel inertia.
            for(int i=0;i<session.Rig.Model.NodeCount;i++)
            {
                var n=session.Rig.Model.Node(i);
                if(!n.Fixed)session.Rig.Solver.ApplyImpulse(i,Vector3.forward*(n.Mass*8));
            }
            for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,
                Vector3.forward*(RefinedSpatialSuspension.WheelMass*8));
        }
        int interventions=0,mask=0;double released=0,brakeA=0,brakeC=0;
        for(int i=0;i<24;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(brake:true,steer:.15f);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=c.Rig.Momentum();var t=c.Step(input);
            var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(residual.magnitude<.2f&&t.TireLoss>=-1e-7&&t.BrakeLoss>=-1e-7&&t.MaxAngularResidual<1e-6,"ABS physics ledger");
            Require(t.AbsInterventions>=0&&t.AbsInterventions<=16&&t.AbsWheelMask>=0&&t.AbsWheelMask<=15&&
                t.AbsReleasedAngularImpulse>=0,"ABS telemetry");
            interventions+=t.AbsInterventions;mask|=t.AbsWheelMask;released+=t.AbsReleasedAngularImpulse;
            brakeA+=a.LastTick.BrakeLoss;brakeC+=t.BrakeLoss;
        }
        Require(interventions>0&&mask!=0&&released>0&&a.LastTick.AbsInterventions==0,"Integrated ABS exercised");
        Console.WriteLine("VECTOR LAB SPATIAL ABS PASS | interventions="+interventions+" mask="+mask+" released="+released+
            " brake work off/on="+brakeA+"/"+brakeC);
        c.Reset();Require(c.LastTick.AbsInterventions==0&&c.LastTick.AbsWheelMask==0&&c.LastTick.AbsReleasedAngularImpulse==0,"ABS reset");
    }

    private static void SpatialBodyTerrainEnergyChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const float mass=10,radius=.04f;
        double k=(double)SpatialBodyTerrainContact.Frequency*SpatialBodyTerrainContact.Frequency;
        double threshold=SpatialBodyTerrainContact.MaxAcceleration/k;
        Require(SpatialBodyTerrainContact.ElasticEnergy(mass,-.1f)==0&&
            SpatialBodyTerrainContact.ElasticEnergy(mass,0)==0,"Separated energy");
        Require(Math.Abs(SpatialBodyTerrainContact.ElasticEnergy(mass,.01f)-.5*mass*k*.01*.01)<1e-5,"Linear spring integral");
        double expected=mass*(.5*k*threshold*threshold+SpatialBodyTerrainContact.MaxAcceleration*(.1-threshold));
        Require(Math.Abs(SpatialBodyTerrainContact.ElasticEnergy(mass,.1f)-expected)<1e-4,"Capped spring integral");
        // At exactly zero penetration the discrete contact applies no
        // impulse. The first drift creates depth = |v|*dt and thus the
        // analytically predictable O(dt^2) elastic-energy defect.
        // Audit that defect separately rather than require an impossible
        // fixed 0.01 J envelope for both resolutions.
        double Drop(float dt,out double maxIncrease)
        {
            var surface=new RefinedSpatialRoad.Sample(Vector3.zero,Vector3.up,1);
            var p=new Vector3(0,radius,0);var velocity=Vector3.down;
            double initial=.5*mass,peak=initial,positive=0,first=0,afterFirst=0,final=initial;
            for(int i=0;i<(int)Math.Round(.1/dt);i++)
            {
                double before=.5*mass*velocity.sqrMagnitude+SpatialBodyTerrainContact.ElasticEnergy(mass,radius-p.y);
                var result=SpatialBodyTerrainContact.Evaluate(p,velocity,mass,radius,surface,dt);
                if(i==0)Require(result.Hits==0&&result.Impulse.sqrMagnitude==0,"Zero-depth drift contract");
                velocity+=result.Impulse/mass;p+=velocity*dt;
                double after=.5*mass*velocity.sqrMagnitude+SpatialBodyTerrainContact.ElasticEnergy(mass,radius-p.y);
                Require(!double.IsNaN(after)&&!double.IsInfinity(after),"Finite isolated drop energy");
                double gain=Math.Max(0,after-before);
                if(i==0)first=after-before;else afterFirst+=gain;
                positive+=gain;peak=Math.Max(peak,after);final=after;
            }
            double expectedFirst=.5*mass*k*(double)dt*dt;
            maxIncrease=peak-initial;
            Require(Math.Abs(first-expectedFirst)<1e-5,"Analytic first drift energy");
            Require(afterFirst<1e-4&&maxIncrease<=expectedFirst+1e-4,"No further isolated energy gain");
            Require(final<initial*.1,"Damped drop removes energy");
            Console.WriteLine("VECTOR LAB TERRAIN DROP | dt="+dt+" first="+first+" expected="+expectedFirst+
                " additional="+afterFirst+" peak="+maxIncrease+" final="+final);
            return positive;
        }
        double coarse=Drop(1f/480,out double peakCoarse),fine=Drop(1f/1920,out double peakFine);
        Require(Math.Abs(peakCoarse-16*peakFine)<.002&&fine<coarse/15,"Quadratic first-drift convergence");
        bool rejected=false;try{new RefinedSpatialRoad(auditBodyTerrainEnergy:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Audit requires terrain contact");
        RefinedSpatialDrivingSession Create(bool audit)=>new RefinedSpatialDrivingSession(road:
            new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.3f,curbStart:-100,useBodyTerrainContact:true,bodyTerrainFriction:.4f,auditBodyTerrainEnergy:audit));
        var a=Create(false);var b=Create(true);
        double cumulative=0;int hits=0;
        for(int i=0;i<24;i++)
        {
            double start=SpatialBodyTerrainContact.StoredEnergy(b.Rig.Model,b.Rig.Solver,b.Road);
            a.Step(default);var t=b.Step(default);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            double end=SpatialBodyTerrainContact.StoredEnergy(b.Rig.Model,b.Rig.Solver,b.Road);
            Require(t.BodyTerrainEnergyAudited&&!a.LastTick.BodyTerrainEnergyAudited&&
                start==t.BodyTerrainElasticStart&&end==t.BodyTerrainElasticEnd,"Energy snapshots and disabled parity");
            Require(Math.Abs(t.BodyTerrainNormalResidual-(end-start+t.BodyTerrainNormalWork))<1e-7&&
                t.BodyTerrainMaxPositiveSliceResidual>=0&&!double.IsNaN(t.BodyTerrainNormalResidual)&&
                !double.IsInfinity(t.BodyTerrainNormalResidual),"Signed energy residual");
            cumulative+=t.BodyTerrainNormalResidual;hits+=t.BodyTerrainHits;
        }
        Require(hits>0,"Terrain audit exercised");
        b.Reset();Require(!b.LastTick.BodyTerrainEnergyAudited&&b.LastTick.BodyTerrainElasticEnd==0,"Audit reset");
        Console.WriteLine("VECTOR LAB SPATIAL BODY TERRAIN ENERGY PASS | isolated drop coarse="+coarse+" fine="+fine+" integrated residual="+cumulative);
    }

    private static void SpatialBodyTerrainFrictionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const float dt=1f/480,mass=10,radius=.04f,mu=.4f;
        var p=new Vector3(0,.03f,0);
        foreach(float grip in new[]{0f,.2f,1f,2f})
        foreach(float speed in new[]{-20f,-.02f,0,.02f,20})
        foreach(float normalSpeed in new[]{-2f,0,2f})
        foreach(float coefficient in new[]{0f,mu,1f})
        {
            var surface=new RefinedSpatialRoad.Sample(Vector3.zero,Vector3.up,grip);
            var velocity=new Vector3(speed,normalSpeed,0);
            var normal=SpatialBodyTerrainContact.Evaluate(p,velocity,mass,radius,surface,dt);
            var result=SpatialBodyTerrainContact.Evaluate(p,velocity,mass,radius,surface,dt,coefficient);
            var after=velocity+result.Impulse/mass;
            Require(result.FrictionLoss>=0&&result.FrictionImpulse.y==0&&
                result.FrictionImpulse.magnitude<=coefficient*grip*normal.Impulse.magnitude+1e-5f,"Coulomb bound");
            Require(Math.Abs(after.x)<=Math.Abs(speed)+1e-6f&&after.x*speed>=-1e-6f,"No slip reversal");
            Require(Math.Abs(result.NormalWork-normal.Work)<1e-8,"Normal work unchanged");
            double measured=.5*mass*((double)after.sqrMagnitude-velocity.sqrMagnitude);
            Require(Math.Abs(measured-result.Work)<.003,"Combined impulse kinetic work");
            if(coefficient==0||grip==0||normal.Hits==0)
                Require(result.FrictionLoss==0&&result.FrictionImpulse.sqrMagnitude==0&&result.Work==normal.Work,"Frictionless parity");
        }
        var flat=new RefinedSpatialRoad.Sample(Vector3.zero,Vector3.up,1);
        var stop=SpatialBodyTerrainContact.Evaluate(p,new Vector3(.01f,-1,0),mass,radius,flat,dt,mu);
        Require(Math.Abs(.01f+stop.Impulse.x/mass)<1e-6f&&stop.FrictionLoss>0,"Stop without reverse");
        var normalBank=new Vector3(-.3f,1,0).normalized;
        var bank=new RefinedSpatialRoad.Sample(Vector3.zero,normalBank,1);
        var bankResult=SpatialBodyTerrainContact.Evaluate(normalBank*.03f,Vector3.forward*5-normalBank,mass,radius,bank,dt,mu);
        Require(bankResult.FrictionImpulse.z<0&&Math.Abs(Vector3.Dot(bankResult.FrictionImpulse,normalBank))<1e-5f,"Bank tangent");
        bool rejected=false;try{new RefinedSpatialRoad(bodyTerrainFriction:mu);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Friction requires body terrain");
        RefinedSpatialDrivingSession Create(float friction)=>new RefinedSpatialDrivingSession(road:
            new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.3f,curbStart:-100,useBodyTerrainContact:true,bodyTerrainFriction:friction));
        var a=Create(0);var b=Create(0);var c=Create(mu);
        // Give the same forward velocity to the entire sprung body. The
        // elevated road guarantees contact with the low chassis nodes.
        foreach(var session in new[]{a,b,c})
        for(int i=0;i<session.Rig.Model.NodeCount;i++)
        {
            var node=session.Rig.Model.Node(i);
            if(!node.Fixed)session.Rig.Solver.ApplyImpulse(i,Vector3.forward*(node.Mass*2));
        }
        double loss=0;int hits=0;
        for(int i=0;i<16;i++)
        {
            a.Step(default);b.Step(default);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=c.Rig.Momentum();var t=c.Step(default);
            var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(residual.magnitude<.2f&&t.BodyTerrainFrictionLoss>=0&&
                Math.Abs(t.BodyTerrainWork-(t.BodyTerrainNormalWork-t.BodyTerrainFrictionLoss))<1e-7,"Terrain friction ledger");
            loss+=t.BodyTerrainFrictionLoss;hits+=t.BodyTerrainHits;
        }
        Require(loss>0&&hits>0&&a.LastTick.BodyTerrainFrictionLoss==0,"Integrated sliding exercised");
        c.Reset();Require(c.LastTick.BodyTerrainFrictionLoss==0&&c.LastTick.BodyTerrainFrictionImpulse.sqrMagnitude==0,"Reset friction ledger");
        Console.WriteLine("VECTOR LAB SPATIAL BODY TERRAIN FRICTION PASS | Coulomb, stop, bank, energy, momentum, reset");
    }

    private static void SpatialBodyTerrainChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const float dt=1f/480,radius=.04f;
        var flat=new RefinedSpatialRoad(useBodyTerrainContact:true);
        var p=new Vector3(0,.03f,0);var surface=flat.ContactAt(p);
        var a=SpatialBodyTerrainContact.Evaluate(p,Vector3.down,2,radius,surface,dt);
        var b=SpatialBodyTerrainContact.Evaluate(p,Vector3.down,10,radius,surface,dt);
        Require(a.Hits==1&&a.Impulse.y>0&&a.Impulse.x==0&&a.Impulse.z==0&&a.Work<0,"Normal reaction");
        Require((a.Impulse/2-b.Impulse/10).sqrMagnitude<1e-10f,"Mass scaled contact");
        Require(SpatialBodyTerrainContact.Evaluate(p,Vector3.up*10,2,radius,surface,dt).Hits==0,"No tensile contact");
        Require(SpatialBodyTerrainContact.Evaluate(Vector3.up,Vector3.down,2,radius,surface,dt).Hits==0,"Clearance");
        var bank=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Bank,.3f,useBodyTerrainContact:true);
        var q=bank.ContactAt(new Vector3(1,.31f,0));
        var reaction=SpatialBodyTerrainContact.Evaluate(new Vector3(1,.31f,0),-q.Normal,2,radius,q,dt);
        Require(reaction.Impulse.x<0&&reaction.Impulse.y>0&&Vector3.Cross(reaction.Impulse,q.Normal).sqrMagnitude<1e-10f,"Bank normal");
        var guard=new RefinedSpatialDrivingSession();
        bool rejected=false;try{SpatialBodyTerrainContact.Apply(guard.Rig.Model,guard.Rig.Solver,flat,dt);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Reject double ground contact");
        var baseline=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        var disabled=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(useBodyTerrainContact:false));
        for(int i=0;i<16;i++)
        {baseline.Step(default);disabled.Step(default);SpatialBenchmarkPlan.RequireAxialParity(baseline,disabled);}
        // Start on an elevated road that actually intersects low body nodes,
        // rather than depending on whether suspension bottoming happens in
        // an arbitrarily short driving test. Choose the height via live data.
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        float lowest=float.PositiveInfinity;
        for(int i=0;i<probe.Rig.Model.NodeCount;i++)
        {
            var n=probe.Rig.Model.Node(i);
            if(!n.Fixed)lowest=Mathf.Min(lowest,n.Position.y-n.Radius);
        }
        // Grade with zero slope is flat; curb top provides a raised plane.
        Require(lowest<.3f,"Fixture has low chassis nodes");
        var elevated=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.3f,curbStart:-100,useBodyTerrainContact:true);
        var session=new RefinedSpatialDrivingSession(road:elevated);
        int hits=0;float penetration=0;double work=0;
        for(int i=0;i<24;i++)
        {
            var before=session.Rig.Momentum();var t=session.Step(default);
            var residual=session.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            hits+=t.BodyTerrainHits;penetration=Mathf.Max(penetration,t.BodyTerrainMaxPenetration);work+=t.BodyTerrainWork;
            Require(residual.magnitude<.2f&&t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6,"Terrain momentum and tire audit");
            Require(!double.IsNaN(t.BodyTerrainWork)&&!double.IsInfinity(t.BodyTerrainWork),"Finite terrain work");
        }
        Require(hits>0&&penetration>0&&!double.IsNaN(work),"Terrain body contacts exercised");
        session.Reset();Require(session.LastTick.BodyTerrainHits==0&&session.LastTick.BodyTerrainImpulse.sqrMagnitude==0,"Reset terrain ledger");
        Console.WriteLine("VECTOR LAB SPATIAL BODY TERRAIN PASS | normal, mass scaling, separation, bank, no double ground, integrated audit");
    }

    private static void SpatialCurbCcdChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Near(Vector3 a,Vector3 b)=>(a-b).sqrMagnitude<1e-8f;
        const float radius=.33f,top=.15f;
        var road=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,top,curbStart:0,useCurbCcd:true);
        Require(road.TrySweepCurb(new Vector3(0,.1f,-1),new Vector3(0,0,2),radius,out var side)&&
            Math.Abs(side.Fraction-.335f)<1e-5f&&Near(side.Normal,Vector3.back),"Side TOI");
        Require(road.TrySweepCurb(new Vector3(0,1,1),new Vector3(0,-2,0),radius,out var upper)&&
            Math.Abs(upper.Fraction-.26f)<1e-5f&&Near(upper.Normal,Vector3.up),"Top TOI");
        var start=new Vector3(0,.35f,-1);var delta=new Vector3(.2f,0,2);
        Require(road.TrySweepCurb(start,delta,radius,out var edge)&&edge.Normal.y>0&&edge.Normal.z<0,"Edge TOI");
        var impact=start+delta*edge.Fraction;
        Require(Math.Abs((impact-new Vector3(impact.x,top,0)).magnitude-radius)<1e-5f,"Edge radius");
        var response=SpatialCurbSweep.Resolve(start,delta,.1f,40,edge);
        Require(response.KineticLoss>0&&Math.Abs(Vector3.Dot(response.Velocity,edge.Normal))<1e-5f&&
            response.Velocity.x==delta.x,"Frictionless passive impact");
        Require(Vector3.Dot(response.Position-impact,edge.Normal)>-1e-5f,"No inward remainder");
        Require(!road.TrySweepCurb(new Vector3(0,.6f,-1),delta,radius,out _),"Clear above curb");
        Require(!road.TrySweepCurb(new Vector3(0,.1f,-.1f),delta,radius,out _),"Existing overlap delegated");
        Require(!road.TrySweepCurb(new Vector3(0,.1f,-1),-delta,radius,out _),"Moving away");
        Require(!new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,top).TrySweepCurb(start,delta,radius,out _),"Default off");
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        var corner=RefinedSuspensionSupport.Corner.FrontLeft;
        float curb=probe.Rig.HubPosition(corner).z+.5f;
        var integrated=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,top,curbStart:curb,useCurbCcd:true));
        integrated.Rig.ApplyHubImpulse(corner,Vector3.forward*(RefinedSpatialSuspension.WheelMass*120));
        var before=integrated.Rig.Momentum();
        var tick=integrated.Step(default);
        var residual=integrated.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
        Require(tick.CurbCcdHits>0&&tick.CurbCcdLoss>0&&tick.GroundImpulse.z<0&&residual.magnitude<.2f,"Integrated CCD ledger");
        Require(tick.TireLoss>=-1e-7&&tick.MaxAngularResidual<1e-6,"Integrated tire audit");
        // Once on the raised top, the tires must carry the car and stop it.
        var climb=new RefinedSpatialDrivingSession(road:SpatialDrivingRoadPreset.Create(SpatialDrivingRoadPreset.Mode.Curb));
        for(int i=0;i<900&&climb.Center.z<SpatialDrivingRoadPreset.TransitionZ+4;i++)climb.Step(new RefinedSpatialDrivingSession.Input(gas:true));
        Require(climb.Center.z>=SpatialDrivingRoadPreset.TransitionZ+4,"Climb curb");
        float topSpeed=climb.ForwardSpeed;double load=0;
        for(int i=0;i<240;i++)
        {
            var t=climb.Step(new RefinedSpatialDrivingSession.Input(brake:true));
            if(i>=180)load+=(t.MeanLoads.Front+t.MeanLoads.Rear)/60;
        }
        double carWeight=(climb.Rig.SprungMass+4*RefinedUnsprungSuspension.WheelMass)*9.81;
        Console.WriteLine(FormattableString.Invariant($"curb top | speed {topSpeed:F2} -> {climb.ForwardSpeed:F3} m/s | load {load:F0} / weight {carWeight:F0} N"));
        Require(topSpeed>1&&Math.Abs(climb.ForwardSpeed)<.15f&&Math.Abs(load/carWeight-1)<.1,"Brake on curb top");
        Console.WriteLine("VECTOR LAB SPATIAL CURB CCD PASS | face, edge, top, miss, overlap, passive response, momentum");
    }

    private static void SpatialCurbContactChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Near(Vector3 a,Vector3 b)=>(a-b).sqrMagnitude<1e-8f;
        var road=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:0);
        var side=new Vector3(2,.1f,-.2f);
        Require(Near(road.ContactAt(side).Normal,Vector3.up)&&road.ContactAt(side).Point.y==0,"Approach floor");
        Require(road.TryAdditionalCurbContact(side,out var wall)&&Near(wall.Normal,Vector3.back)&&wall.Point.z==0&&wall.Grip==0,"Vertical face");
        var edge=new Vector3(2,.30f,-.20f);
        Require(road.TryAdditionalCurbContact(edge,out var corner)&&Near(corner.Point,new Vector3(2,.15f,0))&&
            Near(corner.Normal,(edge-corner.Point).normalized)&&corner.Normal.y>0&&corner.Normal.z<0,"Convex edge normal");
        var top=new Vector3(2,.4f,.1f);
        Require(Near(road.ContactAt(top).Normal,Vector3.up)&&road.ContactAt(top).Point.y==.15f&&
            !road.TryAdditionalCurbContact(top,out _),"Raised top without duplicate");
        Require(Near(road.ContactAt(new Vector3(2,.05f,.01f)).Normal,Vector3.back),"Embedded nearest side exit");
        Require(Near(road.ContactAt(new Vector3(2,.14f,.2f)).Normal,Vector3.up),"Embedded nearest top exit");
        Require(!new RefinedSpatialRoad().TryAdditionalCurbContact(side,out _),"Legacy no secondary");
        bool rejected=false;
        try{new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,0);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Reject zero curb");

        var flat=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        var distant=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:100));
        for(int i=0;i<24;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:true);
            flat.Step(input);distant.Step(input);SpatialBenchmarkPlan.RequireAxialParity(flat,distant);
        }
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        var front=RefinedSuspensionSupport.Corner.FrontLeft;
        float start=probe.Rig.HubPosition(front).z+.24f;
        var testRoad=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.12f,curbStart:start);
        var session=new RefinedSpatialDrivingSession(road:testRoad);
        var support=session.Rig.EvaluateRoad(front,testRoad);
        Require(support.GroundForce>0&&support.ExtraGroundForce.z<0&&support.ExtraGroundForce.y>0,"Simultaneous floor and curb reactions");
        bool hit=false;
        for(int i=0;i<32;i++)
        {
            var before=session.Rig.Momentum();
            var t=session.Step(new RefinedSpatialDrivingSession.Input(gas:i<24,brake:i>=24));
            var residual=session.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            hit|=t.GroundImpulse.z<-.001f;
            Require(residual.magnitude<.2f&&t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6,"Curb driving momentum and tire audit");
        }
        Require(hit,"Curb reaction reached driving ledger");
        Console.WriteLine("VECTOR LAB SPATIAL CURB CONTACT PASS | floor, face, edge, top, embedded, flat parity, impulse audit");
    }

    private static void SpatialDriftEntryTuningChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const float dt=RefinedSpatialDrivingSession.Dt;
        // Heading differences are computed directly in the horizontal plane
        // (positive yaw rotates forward toward right). These are kinematic
        // measurements, not a decomposition of the forces on the car.
        double MotionHeadingDelta(Vector3 from,Vector3 to)=>Math.Atan2(
            (double)from.z*to.x-(double)from.x*to.z,
            (double)from.x*to.x+(double)from.z*to.z)*180/Math.PI;
        double MotionWrap(double degrees)=>Math.Atan2(Math.Sin(degrees*Math.PI/180),Math.Cos(degrees*Math.PI/180))*180/Math.PI;
        Vector3 MotionDirection(double degrees)=>new Vector3((float)Math.Sin(degrees*Math.PI/180),0,(float)Math.Cos(degrees*Math.PI/180));
        int motionChecks=0;
        foreach(int motionSign in new[]{-1,1})
        {
            var initialBody=MotionDirection(motionSign*20);
            var initialTravel=MotionDirection(motionSign*24);
            foreach(var fixture in new[]{(Body:5d,Travel:0d),(Body:0d,Travel:5d),(Body:5d,Travel:5d),(Body:-3d,Travel:4d)})
            {
                var finalBody=MotionDirection(motionSign*(20+fixture.Body));
                var finalTravel=MotionDirection(motionSign*(24+fixture.Travel));
                double bodyContribution=motionSign*MotionHeadingDelta(initialBody,finalBody);
                double travelContribution=-motionSign*MotionHeadingDelta(initialTravel,finalTravel);
                double measuredChange=-motionSign*MotionWrap(MotionHeadingDelta(finalBody,finalTravel)-MotionHeadingDelta(initialBody,initialTravel));
                Require(Math.Abs(bodyContribution-fixture.Body)<1e-5&&Math.Abs(travelContribution+fixture.Travel)<1e-5&&
                    Math.Abs(measuredChange-bodyContribution-travelContribution)<1e-5,"Synthetic signed slip kinematics");
                motionChecks++;
            }
            Require(Math.Abs(MotionHeadingDelta(MotionDirection(motionSign*179),MotionDirection(-motionSign*179))-motionSign*2)<1e-5,
                "Heading wrap across 180 degrees");motionChecks++;
            Require(Math.Abs(MotionWrap(motionSign*358)+motionSign*2)<1e-9,"Slip change wrap");motionChecks++;
        }
        // Allocate the measured travel-heading change along the straight
        // segment in horizontal velocity space. Each contribution is
        // linear in its velocity increment; the remainder is explicit.
        // This is an order-independent attribution convention, not the
        // temporal order of forces during coupling slices.
        (double Front,double Rear,double Other,double Residual,double OtherImpulse) TravelAttribution(
            Vector3 initial,Vector3 final,Vector3 frontTransfer,Vector3 rearTransfer,double mass,int turn)
        {
            double x=initial.x,z=initial.z,fx=final.x,fz=final.z;
            double cross=z*fx-x*fz,dot=x*fx+z*fz;
            Require(dot>0&&mass>0&&Math.Abs(turn)==1,"Travel attribution domain");
            double angle=Math.Atan2(cross,dot);
            double scale=-turn*180/Math.PI*(Math.Abs(cross)>1e-12?angle/cross:1/dot);
            double frontX=frontTransfer.x/mass,frontZ=frontTransfer.z/mass;
            double rearX=rearTransfer.x/mass,rearZ=rearTransfer.z/mass;
            double otherX=fx-x-frontX-rearX,otherZ=fz-z-frontZ-rearZ;
            double front=scale*(z*frontX-x*frontZ),rear=scale*(z*rearX-x*rearZ),other=scale*(z*otherX-x*otherZ);
            return (front,rear,other,-turn*angle*180/Math.PI-front-rear-other,
                mass*Math.Sqrt(otherX*otherX+otherZ*otherZ));
        }
        int travelChecks=0;
        foreach(int travelSign in new[]{-1,1})
        {
            var initial=new Vector3(0,0,6);
            var final=new Vector3(travelSign,0,6);
            var split=TravelAttribution(initial,final,new Vector3(travelSign*3,0,0),new Vector3(travelSign,0,0),4,travelSign);
            double expected=-Math.Atan2(1,6)*180/Math.PI;
            Require(Math.Abs(split.Front-.75*expected)<1e-10&&Math.Abs(split.Rear-.25*expected)<1e-10&&
                Math.Abs(split.Other)<1e-10&&Math.Abs(split.Residual)<1e-10&&split.OtherImpulse==0,"Travel split proportionality");travelChecks++;
            var unassigned=TravelAttribution(initial,final,new Vector3(travelSign,0,0),new Vector3(travelSign,0,0),4,travelSign);
            Require(Math.Abs(unassigned.Other-.5*expected)<1e-10&&Math.Abs(unassigned.OtherImpulse-2)<1e-10&&
                Math.Abs(unassigned.Residual)<1e-10,"Travel unassigned increment remains explicit");travelChecks++;
            var cancellation=TravelAttribution(initial,initial,new Vector3(travelSign,0,0),new Vector3(-travelSign,0,0),4,travelSign);
            Require(cancellation.Front<0&&cancellation.Rear>0&&Math.Abs(cancellation.Front+cancellation.Rear)<1e-10&&
                cancellation.OtherImpulse==0&&Math.Abs(cancellation.Residual)<1e-10,"Zero net heading with opposing contributions");travelChecks++;
            var longitudinalOnly=TravelAttribution(initial,new Vector3(0,0,7),new Vector3(0,0,4),Vector3.zero,4,travelSign);
            Require(longitudinalOnly.Front==0&&longitudinalOnly.Rear==0&&longitudinalOnly.Other==0&&
                longitudinalOnly.OtherImpulse==0,"Longitudinal-only travel attribution");travelChecks++;
        }
        // Capture must be observational: matched flat sessions with capture
        // on/off are stepped with identical inputs, including parking.
        int parityTicks=0;
        RefinedSpatialDrivingSession MakeAuditSession(RefinedSpatialRoad road)=>new RefinedSpatialDrivingSession(
            RefinedAxleDifferential.Mode.LimitedSlip,road:road,experimentalMechanicalParking:true);
        foreach(int sign in new[]{-1,1})
        {
            var a=MakeAuditSession(new RefinedSpatialRoad());var b=MakeAuditSession(new RefinedSpatialRoad());
            a.Rig.CaptureTireYawLedger=true;
            foreach(var session in new[]{a,b})
            {
                var rig=session.Rig;var seed=Vector3.forward*7;
                for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
            }
            for(int k=0;k<48;k++)
            {
                var input=new RefinedSpatialDrivingSession.Input(k<12||k>=24?.5f:0,0,0,sign*.4f,parkingBrake:k>=12&&k<24);
                var ta=a.Step(input);var tb=b.Step(input);
                var audit=a.Rig.LastOrbitalYawAudit;
                Require(audit.Captured&&audit.Eligible&&Math.Abs(audit.Residual)<.25&&!b.Rig.LastOrbitalYawAudit.Captured,
                    "Capture eligibility and flat orbital balance");
                Require((a.Center-b.Center).sqrMagnitude==0&&(a.Heading-b.Heading).sqrMagnitude==0&&
                    (a.Rig.Momentum()-b.Rig.Momentum()).sqrMagnitude==0&&ta.TireLoss==tb.TireLoss&&
                    ta.BrakeLoss==tb.BrakeLoss&&ta.DifferentialLoss==tb.DifferentialLoss,"Capture physical parity");
                for(int i=0;i<a.Rig.Model.NodeCount;i++)
                    Require((a.Rig.Solver.Position(i)-b.Rig.Solver.Position(i)).sqrMagnitude==0&&
                        (a.Rig.Solver.Velocity(i)-b.Rig.Solver.Velocity(i)).sqrMagnitude==0,"Capture node parity");
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;
                    Require((a.Rig.HubPosition(c)-b.Rig.HubPosition(c)).sqrMagnitude==0&&
                        (a.Rig.HubVelocity(c)-b.Rig.HubVelocity(c)).sqrMagnitude==0&&
                        a.Rig.AngularSpeed(c)==b.Rig.AngularSpeed(c),"Capture wheel parity");
                }
                parityTicks++;
            }
        }
        foreach(var road in new[]{new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Bank,.05f),
            new RefinedSpatialRoad(useBodyTerrainContact:true)})
        {
            var session=MakeAuditSession(road);session.Rig.CaptureTireYawLedger=true;
            session.Step(new RefinedSpatialDrivingSession.Input());
            Require(session.Rig.LastOrbitalYawAudit.Captured&&!session.Rig.LastOrbitalYawAudit.Eligible,"Unsupported contact audit exclusion");
        }
        // Central reaction pairs conserve momentum and yaw about a fixed reference.
        var origin=new Vector3(3,0,5);
        var anchor=origin+new Vector3(1,0,2);var hub=anchor-Vector3.right;
        var transfer=default(RefinedSpatialSuspension.TransferLedger).Add(origin,anchor,hub,Vector3.right*3,true);
        Require(transfer.GuideYaw==6&&transfer.HubYaw==-6&&transfer.StrutYaw==0&&
            (transfer.Body+transfer.Hub).sqrMagnitude==0,"Central guide reaction");
        var strut=transfer.Add(origin,anchor,anchor-Vector3.up,Vector3.up*4,false);
        Require(strut.BodyYaw==6&&strut.HubYaw==-6&&strut.StrutBody.y==4&&
            (strut.Body+strut.Hub).sqrMagnitude==0,"Central strut reaction");
        var reflected=default(RefinedSpatialSuspension.TransferLedger).Add(origin,origin+new Vector3(-1,0,2),
            origin+new Vector3(0,0,2),-Vector3.right*3,true);
        Require(reflected.BodyYaw==-transfer.BodyYaw&&reflected.HubYaw==-transfer.HubYaw,"Transfer mirror");
        // Rightward impulse at the front contributes positive yaw; the
        // same impulse at the rear contributes negative yaw.
        var reference=new Vector3(3,2,5);
        var longitudinal=Vector3.forward*2;var lateral=Vector3.right*4;
        var front=default(RefinedSpatialSuspension.TireYawLedger).Add(reference,reference+new Vector3(1,0,2),longitudinal,lateral,3);
        var rear=default(RefinedSpatialSuspension.TireYawLedger).Add(reference,reference+new Vector3(1,0,-2),longitudinal,lateral,3);
        Require(front.LongitudinalYaw==-2&&front.LateralYaw==8&&rear.LateralYaw==-8&&
            front.Yaw==6&&rear.Yaw==-10&&front.Slices==1&&front.LoadImpulse==3,"Signed front/rear yaw convention");
        var mirror=default(RefinedSpatialSuspension.TireYawLedger).Add(reference,reference+new Vector3(-1,0,2),longitudinal,-lateral,3);
        Require(mirror.Yaw==-front.Yaw&&mirror.LongitudinalYaw==-front.LongitudinalYaw&&mirror.LateralYaw==-front.LateralYaw,"Yaw mirror");
        var translated=default(RefinedSpatialSuspension.TireYawLedger).Add(Vector3.zero,new Vector3(1,0,2),longitudinal,lateral,3);
        Require(translated.Yaw==front.Yaw,"Reference translation");
        var accumulated=front.Add(reference,reference+new Vector3(1,0,-2),longitudinal,lateral,3);
        Require(accumulated.Slices==2&&accumulated.Yaw==front.Yaw+rear.Yaw&&accumulated.LoadImpulse==6&&
            (accumulated.Impulse-front.Impulse-rear.Impulse).sqrMagnitude==0,"Yaw accumulation");
        var settings=new[]{SpatialDriftEntry.Tuning.Original,
            new SpatialDriftEntry.Tuning(0,.28,.25,.25),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.25),new SpatialDriftEntry.Tuning(.15,.24,.25,.25,5.5),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.25,5.5,1),new SpatialDriftEntry.Tuning(.15,.24,.25,.25,5.5,1,1.2),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.25,5.5,1,1.2,6.3),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.25,5.5,1,1.2,6.6),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.25,5.5,1,1.2,6.3,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,.25),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,0,6.3,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true),
            new SpatialDriftEntry.Tuning(.15,.24,.35,0,5.5,1,0,6.3,0),
            new SpatialDriftEntry.Tuning(.15,.24,.35,0,5.5,1,1.2,6.3,0,true),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.YawOnly),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.30),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,.10),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,.15),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.10),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.15),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.075),
            new SpatialDriftEntry.Tuning(.075,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.225,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.075,.24,.25,0,5.5,1,1.2,6.15,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.075,.24,.25,0,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6.15,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6,.15,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,1,1.2,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.15,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,1,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.5,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.35,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.35,1.6,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.35,1.6,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.35,1.6,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.YawOnly,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.35,1.6,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,.10,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.35,1.6,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,.15,0),
            new SpatialDriftEntry.Tuning(.15,.24,.30,.30,5.5,.35,1.6,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.24,.35,.30,5.5,.35,1.6,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.35,1.6,6,.15,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,.35,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,.15,5.5,.35,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.24,.25,0,5.5,.35,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.08,.25,.30,5.5,.35,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.10,.25,.30,5.5,.35,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.10,.25,.30,5.5,.5,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.10,.25,.30,5.5,1,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.10,.25,.30,5.5,.35,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0),
            new SpatialDriftEntry.Tuning(.15,.10,.25,.30,5.5,.35,1.6,6,.30,true,SpatialDriftEntry.ObserveFeedbackComponents.Both,.35,0,0)};
        // The original tuning guard permits observation throttle scales .35–1.
        // Keep the experimental profiles inside that range and exercise both endpoints.
        int throttleScaleChecks=0;
        foreach(double scale in new[]{.35,.5,1d})
        {
            var accepted=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,scale,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05));
            Require(accepted.Settings.ObserveThrottleScale==scale,"Accepted observation throttle scale retained");throttleScaleChecks++;
        }
        foreach(double scale in new[]{0d,.25,.349,1.001,double.NaN,double.PositiveInfinity})
        {
            bool rejected=false;
            try{new SpatialDriftEntry.Tuning(.15,.24,.25,.30,5.5,scale,1.2,6,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,.05);}
            catch(ArgumentException){rejected=true;}
            Require(rejected,"Reject observation throttle scale outside existing guard");throttleScaleChecks++;
        }
        Require(throttleScaleChecks==9&&settings[41].ObserveThrottleScale==1&&settings[52].ObserveThrottleScale==.5&&settings[53].ObserveThrottleScale==.35,"Exact rolling observation throttle profile contract");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE THROTTLE RANGE PASS | {throttleScaleChecks} checks");
        int pure=0,splitSteerChecks=0;
        foreach(var tuning in settings)
        foreach(int sign in new[]{-1,1})
        {
            var p=new SpatialDriftEntry(tuning);
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            RefinedSpatialDrivingSession.Input Step(double slip=0,bool healthy=true)
            {
                pure++;
                return p.Step(dt,plan,sign*.07,7,7*Math.Tan(slip*Math.PI/180),0,1,true,healthy,true,true);
            }
            int prepare=0,pulse=0,observe=0;
            for(int k=0;k<120;k++)
            {
                var input=Step();
                if(p.State==SpatialDriftEntry.Phase.Prepare)
                {
                    prepare++;Require(!input.ParkingBrake&&input.Gas,"Prepare uses ordinary drive");
                    Require(Math.Abs(input.Steer-(plan.Input.Steer+sign*tuning.TurnBias))<1e-7,"Independent preparation steer");
                }
                if(input.ParkingBrake)
                {
                    pulse++;Require(!input.Gas&&!input.Brake&&p.State==SpatialDriftEntry.Phase.Initiate,"Exclusive pulse");
                    Require(Math.Abs(input.Steer-(plan.Input.Steer+sign*tuning.PulseTurnBias))<1e-7,"Independent pulse steer");
                }
                if(p.State==SpatialDriftEntry.Phase.Observe){observe++;Require(!input.ParkingBrake&&input.ThrottlePedal<=.5*tuning.ObserveThrottleScale+1e-7,"Observe releases brake");}
                if(p.State==SpatialDriftEntry.Phase.Recover)break;
            }
            Require(prepare*dt<=tuning.PrepareSeconds+1e-7&&pulse>0&&pulse*dt<=tuning.PulseSeconds+1e-7&&
                observe*dt<=tuning.ObserveSeconds+1e-7&&p.Attempts==1&&p.Recoveries==1,"Tuning phase budgets");
            Require((prepare>0)==(tuning.PrepareSeconds>0)&&(observe>0)==(tuning.ObserveSeconds>0),"Optional phase coverage");
            splitSteerChecks++;
            if(tuning.ObserveSeconds>0)
            {
                p.Reset();
                for(int k=0;k<120&&p.State!=SpatialDriftEntry.Phase.Observe;k++)Step();
                Require(p.State==SpatialDriftEntry.Phase.Observe,"Release observation reached");
                var sustain=Step(-sign*12);
                Require(p.State==SpatialDriftEntry.Phase.Sustain&&p.Sustains==1&&!sustain.ParkingBrake,"Delayed slip accepted");
                Require(Step(healthy:false).Brake&&p.State==SpatialDriftEntry.Phase.Invalid,"Damage invalidates sustain");
            }
            p.Reset();Step();
            Require(Step(healthy:false).Brake&&p.State==SpatialDriftEntry.Phase.Invalid,"Damage aborts preparation or pulse");
        }
        foreach(var invalid in new[]{new[]{0d,0,.1,.1},new[]{.31,.2,0,.1},new[]{0d,.33,0,.1},
            new[]{0d,.2,.36,.1},new[]{0d,.2,0,.36},new[]{0d,double.NaN,0,.1}})
        {
            bool rejected=false;
            try{new SpatialDriftEntry.Tuning(invalid[0],invalid[1],invalid[2],invalid[3]);}
            catch(ArgumentException){rejected=true;}
            Require(rejected,"Tuning range rejection");
        }
        foreach(double bad in new[]{-.01,.351,double.NaN,double.PositiveInfinity})
        {
            bool rejected=false;
            try{new SpatialDriftEntry.Tuning(.15,.24,.25,.25,pulseTurnBias:bad);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Reject invalid independent pulse steer");splitSteerChecks++;
        }
        var legacyBias=new SpatialDriftEntry.Tuning(.15,.24,.25,.25);
        Require(legacyBias.PulseTurnBias==legacyBias.TurnBias&&SpatialDriftEntry.Tuning.Original.PulseTurnBias==.15,"Legacy steer defaults");
        splitSteerChecks++;
        bool rejectedDefault=false;
        try{new SpatialDriftEntry(default(SpatialDriftEntry.Tuning));}catch(ArgumentException){rejectedDefault=true;}
        Require(rejectedDefault,"Reject uninitialized tuning");
        // Compare the early-release guard with the original strict speed
        // envelope, then test recovery to the unchanged sustain threshold.
        foreach(int sign in new[]{-1,1})
        {
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            var policy=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,.25,5.5));
            Require(policy.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true).ParkingBrake,"Low-speed fixture starts pulse");
            var release=policy.Step(dt,plan,sign*.07,5.9,0,0,1,true,true,true,true);
            Require(!release.ParkingBrake&&policy.State==SpatialDriftEntry.Phase.Observe&&
                policy.LastBlockers==SpatialDriftEntry.Blocker.LowSpeed,"Low-speed pulse releases into observation");
            var stillSlow=policy.Step(dt,plan,sign*.07,5.8,-sign*1.3,0,1,true,true,true,true);
            Require(!stillSlow.ParkingBrake&&policy.State==SpatialDriftEntry.Phase.Observe&&policy.Sustains==0,"No low-speed sustain");
            var resumed=policy.Step(dt,plan,sign*.07,6.5,-sign*1.4,0,1,true,true,true,true);
            Require(!resumed.ParkingBrake&&policy.State==SpatialDriftEntry.Phase.Sustain,"Original sustain envelope restored");
            policy.Reset();policy.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true);
            Require(!policy.Step(dt,plan,sign*.07,5.4,0,0,1,true,true,true,true).ParkingBrake&&
                policy.State==SpatialDriftEntry.Phase.Recover,"Observation floor");
            policy.Reset();policy.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true);
            var blocked=new SpatialCourseDriver.Plan(plan.Input,plan.Target,8,3,.07,0,true);
            Require(!policy.Step(dt,blocked,sign*.07,5.9,0,0,1,true,true,true,true).ParkingBrake&&
                policy.State==SpatialDriftEntry.Phase.Recover&&
                (policy.LastBlockers&SpatialDriftEntry.Blocker.GateRecovery)!=0,"Gate guard remains strict");
            pure+=8;
        }
        // Same entry pulse; isolate the new observe command and its mirror,
        // speed floor, path-error fade, throttle cap, and brake priority.
        int releaseChecks=0;
        foreach(int sign in new[]{-1,1})
        {
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            var policy=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,.25,5.5,1,1.2));
            Require(policy.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true).ParkingBrake,"Release fixture");
            var release=policy.Step(dt,plan,sign*.07,5.9,sign*.3,sign*.3,1,true,true,true,true);
            Require(policy.State==SpatialDriftEntry.Phase.Observe&&!release.ParkingBrake&&release.ThrottlePedal==.5f&&
                sign*policy.LastObserveSteerCorrection>0&&Math.Abs(policy.LastObserveSteerCorrection)<=SpatialDriftEntry.MaximumObserveSteerCorrection+1e-7,"Signed release correction");
            var edge=new SpatialCourseDriver.Plan(plan.Input,plan.Target,8,3,.07,SpatialCourseDriver.GateRadius*.65,false);
            var faded=policy.Step(dt,edge,sign*.07,5.9,sign*.3,sign*.3,1,true,true,true,true);
            Require(faded.Steer==plan.Input.Steer&&policy.LastObserveSteerCorrection==0,"Gate boundary fade");
            var coast=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,0,sign*.3f),
                plan.Target,8,3,.07,0,false);
            Require(!policy.Step(dt,coast,sign*.07,5.9,sign*.3,sign*.3,1,true,true,true,true).Gas,"No new throttle from coast");
            var braking=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,.7f,sign*.3f),
                plan.Target,8,3,.07,0,false);
            var brake=policy.Step(dt,braking,sign*.07,5.9,sign*.3,sign*.3,1,true,true,true,true);
            Require(brake.BrakePedal==.7f&&!brake.Gas&&!brake.ParkingBrake&&policy.State==SpatialDriftEntry.Phase.Recover&&
                policy.LastObserveSteerCorrection==0,"Service brake priority");
            releaseChecks+=5;
        }
        foreach(var bad in new[]{new[]{.34,0d},new[]{1.01,0d},new[]{.35,-.1},new[]{.35,1.61},new[]{double.NaN,0d},new[]{1d,double.NaN}})
        {
            bool rejected=false;try{new SpatialDriftEntry.Tuning(0,.24,.25,.25,5.5,bad[0],bad[1]);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Reject release tuning outside bounds");releaseChecks++;
        }
        // Isolate observation feedback polarity with identical pre-release commands.
        int polarityChecks=0;
        foreach(int sign in new[]{-1,1})
        {
            var normal=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0));
            var reverse=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true));
            var disabled=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,0,6.3,0));
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            foreach(var p in new[]{normal,reverse,disabled})
            {
                var entry=p.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true);
                Require(entry.ParkingBrake&&entry.Steer==plan.Input.Steer&&!entry.Gas,"Identical pre-release commands");
            }
            polarityChecks++;
            var n=normal.Step(dt,plan,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true);
            var r=reverse.Step(dt,plan,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true);
            var d=disabled.Step(dt,plan,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true);
            Require(normal.LastProactiveRelease&&reverse.LastProactiveRelease&&disabled.LastProactiveRelease&&
                normal.State==SpatialDriftEntry.Phase.Observe&&reverse.State==normal.State&&disabled.State==normal.State&&
                !n.ParkingBrake&&!r.ParkingBrake&&!d.ParkingBrake&&n.ThrottlePedal==r.ThrottlePedal&&r.ThrottlePedal==d.ThrottlePedal,
                "Identical release and propulsion");polarityChecks++;
            Require(sign*normal.LastObserveSteerCorrection>0&&sign*reverse.LastObserveSteerCorrection<0&&
                Math.Abs(normal.LastObserveSteerCorrection+reverse.LastObserveSteerCorrection)<1e-7&&
                disabled.LastObserveSteerCorrection==0&&d.Steer==plan.Input.Steer&&
                Math.Abs(reverse.LastObserveSteerCorrection)<=SpatialDriftEntry.MaximumObserveSteerCorrection+1e-7,
                "Mirror correction and disabled identity");polarityChecks++;
            var edge=new SpatialCourseDriver.Plan(plan.Input,plan.Target,8,3,.07,SpatialCourseDriver.GateRadius*.65,false);
            Require(reverse.Step(dt,edge,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true).Steer==plan.Input.Steer&&
                reverse.LastObserveSteerCorrection==0,"Reversed feedback still fades at gate boundary");polarityChecks++;
            var coast=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,0,sign*.3f),plan.Target,8,3,.07,0,false);
            Require(!reverse.Step(dt,coast,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true).Gas,
                "Reversed feedback cannot create throttle");polarityChecks++;
            var braking=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,.7f,sign*.3f),plan.Target,8,3,.07,0,false);
            var br=reverse.Step(dt,braking,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true);
            Require(br.BrakePedal==.7f&&!br.ParkingBrake&&!br.Gas&&reverse.LastObserveSteerCorrection==0&&
                reverse.State==SpatialDriftEntry.Phase.Recover,"Reversed feedback preserves service brake priority");polarityChecks++;
            reverse.Reset();reverse.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true);
            reverse.Step(dt,plan,sign*.07,6.2,0,0,1,true,true,true,true);
            var slow=reverse.Step(dt,plan,sign*.07,5.9,-sign*1.3,0,1,true,true,true,true);
            Require(!slow.ParkingBrake&&reverse.State==SpatialDriftEntry.Phase.Observe&&reverse.Sustains==0,
                "Reversed feedback preserves sustain speed floor");polarityChecks++;
            Require(!reverse.Step(dt,plan,sign*.07,6.2,-sign*1.4,0,1,true,true,true,true).ParkingBrake&&
                reverse.State==SpatialDriftEntry.Phase.Sustain&&reverse.LastObserveSteerCorrection==0,
                "Compatible slip enters unchanged sustain policy");polarityChecks++;
        }
        Require(!SpatialDriftEntry.Tuning.Original.ReverseObserveCorrection,"Legacy polarity default");polarityChecks++;
        // Isolate slip and yaw terms before the common cap and path fade.
        int componentChecks=0;
        foreach(int sign in new[]{-1,1})
        foreach(var mode in new[]{SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,SpatialDriftEntry.ObserveFeedbackComponents.YawOnly})
        {
            var p=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,mode));
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            Require(p.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true).ParkingBrake,"Component fixture starts parking pulse");
            var released=p.Step(dt,plan,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true);
            double slipError=sign*(Math.Atan2(.3,6.2)+SpatialDriftFeedback.TargetSlipDegrees*Math.PI/180);
            double yawError=sign*(.3-6.2*.07);
            double raw=mode==SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly?1.2*slipError:-.35*yawError;
            double expected=-Math.Max(-SpatialDriftEntry.MaximumObserveSteerCorrection,Math.Min(SpatialDriftEntry.MaximumObserveSteerCorrection,raw));
            Require(p.State==SpatialDriftEntry.Phase.Observe&&!released.ParkingBrake&&released.ThrottlePedal==.5f&&
                Math.Abs(p.LastObserveSteerCorrection-expected)<1e-7,"Component isolated correction formula");componentChecks++;
            double prior=p.LastObserveSteerCorrection;
            p.Step(dt,plan,sign*.07,6.2,mode==SpatialDriftEntry.ObserveFeedbackComponents.YawOnly?sign*.8:sign*.3,
                mode==SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly?sign*.8:sign*.3,1,true,true,true,true);
            Require(Math.Abs(p.LastObserveSteerCorrection-prior)<1e-7,"Inactive component cannot influence command");componentChecks++;
            if(mode==SpatialDriftEntry.ObserveFeedbackComponents.YawOnly)
            {
                p.Step(dt,plan,sign*.07,6.2,0,sign*6.2*.07,1,true,true,true,true);
                Require(Math.Abs(p.LastObserveSteerCorrection)<1e-7,"Zero yaw error yields no yaw-only correction");
            }
            else
            {
                p.Step(dt,plan,sign*.07,5.9,-sign*5.9*Math.Tan(SpatialDriftFeedback.TargetSlipDegrees*Math.PI/180),0,1,true,true,true,true);
                Require(p.State==SpatialDriftEntry.Phase.Observe&&Math.Abs(p.LastObserveSteerCorrection)<1e-7,"Zero slip error yields no slip-only correction");
            }
            componentChecks++;
            var edge=new SpatialCourseDriver.Plan(plan.Input,plan.Target,8,3,.07,SpatialCourseDriver.GateRadius*.65,false);
            Require(p.Step(dt,edge,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true).Steer==plan.Input.Steer&&
                p.LastObserveSteerCorrection==0,"Component gate fade retained");componentChecks++;
            var brake=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,.7f,sign*.3f),plan.Target,8,3,.07,0,false);
            var blocked=p.Step(dt,brake,sign*.07,6.2,sign*.3,sign*.3,1,true,true,true,true);
            Require(blocked.BrakePedal==.7f&&!blocked.ParkingBrake&&!blocked.Gas&&p.State==SpatialDriftEntry.Phase.Recover&&
                p.LastObserveSteerCorrection==0,"Component service brake priority");componentChecks++;
        }
        foreach(var bad in new[]{(Mode:(SpatialDriftEntry.ObserveFeedbackComponents)99,Gain:1.2,Seconds:.25),
            (Mode:SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,Gain:0d,Seconds:.25),
            (Mode:SpatialDriftEntry.ObserveFeedbackComponents.YawOnly,Gain:1.2,Seconds:0d)})
        {
            bool rejected=false;
            try{new SpatialDriftEntry.Tuning(0,.24,bad.Seconds,0,5.5,1,bad.Gain,6,0,true,bad.Mode);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Reject invalid component settings");componentChecks++;
        }
        Require(SpatialDriftEntry.Tuning.Original.ObserveComponents==SpatialDriftEntry.ObserveFeedbackComponents.Both,"Legacy component default");componentChecks++;
        // Vary only the observation cap and expose raw, capped and applied requests.
        int capChecks=0;
        foreach(int sign in new[]{-1,1})
        foreach(double cap in new[]{.20,.30,.35})
        {
            var p=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,cap));
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            Require(p.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true).ParkingBrake,"Cap fixture starts parking pulse");
            var released=p.Step(dt,plan,sign*.07,6.2,sign*1.2,0,1,true,true,true,true);
            double raw=-sign*1.2*(Math.Atan2(1.2,6.2)+SpatialDriftFeedback.TargetSlipDegrees*Math.PI/180);
            Require(p.State==SpatialDriftEntry.Phase.Observe&&p.LastObserveCapLimited&&!released.ParkingBrake&&
                Math.Abs(p.LastObserveRawCorrection-raw)<1e-7&&Math.Abs(p.LastObserveCappedCorrection+sign*cap)<1e-7&&
                Math.Abs(p.LastObserveSteerCorrection+sign*cap)<1e-7,"Signed raw and saturated commands");capChecks++;
            p.Step(dt,plan,sign*.07,5.9,-sign*5.9*Math.Tan(11*Math.PI/180),0,1,true,true,true,true);
            Require(p.State==SpatialDriftEntry.Phase.Observe&&!p.LastObserveCapLimited&&
                Math.Abs(p.LastObserveRawCorrection-p.LastObserveCappedCorrection)<1e-7&&
                Math.Abs(p.LastObserveSteerCorrection-p.LastObserveRawCorrection)<1e-7,"Unsaturated command identity");capChecks++;
            var edge=new SpatialCourseDriver.Plan(plan.Input,plan.Target,8,3,.07,SpatialCourseDriver.GateRadius*.65,false);
            p.Step(dt,edge,sign*.07,6.2,sign*1.2,0,1,true,true,true,true);
            Require(p.LastObserveCapLimited&&Math.Abs(p.LastObserveCappedCorrection)>0&&p.LastObserveSteerCorrection==0,
                "Cap telemetry precedes path fade");capChecks++;
            var brake=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,.7f,sign*.3f),plan.Target,8,3,.07,0,false);
            var blocked=p.Step(dt,brake,sign*.07,6.2,sign*1.2,0,1,true,true,true,true);
            Require(blocked.BrakePedal==.7f&&!blocked.ParkingBrake&&!blocked.Gas&&p.State==SpatialDriftEntry.Phase.Recover&&
                !p.LastObserveCapLimited&&p.LastObserveRawCorrection==0&&p.LastObserveCappedCorrection==0&&p.LastObserveSteerCorrection==0,
                "Brake clears observation telemetry");capChecks++;
            p.Reset();
            Require(!p.LastObserveCapLimited&&p.LastObserveRawCorrection==0&&p.LastObserveCappedCorrection==0,"Cap reset");capChecks++;
        }
        foreach(double bad in new[]{.19,.351,double.NaN,double.PositiveInfinity})
        {
            bool rejected=false;
            try{new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,bad);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Reject cap outside experimental range");capChecks++;
        }
        Require(SpatialDriftEntry.Tuning.Original.ObserveCorrectionCap==.20,"Legacy cap retained");capChecks++;
        for(int profile=0;profile<settings.Length;profile++)
        {
            double expectedCap=profile==17?.30:profile>=18?.35:SpatialDriftEntry.MaximumObserveSteerCorrection;
            Require(settings[profile].ObserveCorrectionCap==expectedCap,"Exact per-profile observation cap");
        }
        // The rate override changes only non-neutral slew; the normal angle target
        // and neutral return remain identical for every experimental rate.
        int rateChecks=0;
        foreach(int sign in new[]{-1,1})
        foreach(float rate in new[]{100f,150f,200f})
        {
            float moved=RefinedDrivingHandling.SteeringStep(0,sign,7,dt,rate);
            Require(Math.Abs(moved-sign*rate*dt)<1e-6,"Research slew exact first step");rateChecks++;
            float target=sign*RefinedDrivingHandling.SteeringLimit(7);
            Require(RefinedDrivingHandling.SteeringStep(target,sign,7,dt,rate)==target,"Research angle target unchanged");rateChecks++;
            Require(RefinedDrivingHandling.SteeringStep(sign*10,0,7,dt,rate)==
                RefinedDrivingHandling.SteeringStep(sign*10,0,7,dt),"Neutral return unchanged");rateChecks++;
        }
        foreach(float invalidRate in new[]{99f,201f,float.NaN,float.PositiveInfinity})
        {
            bool rejected=false;
            try{RefinedDrivingHandling.SteeringStep(0,1,7,dt,invalidRate);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Reject out-of-range steering slew");rateChecks++;
        }
        // Validate rejection before any session mutation.
        var inactiveRateSession=MakeAuditSession(new RefinedSpatialRoad());
        bool inactiveRejected=false;
        try{inactiveRateSession.StepWithResearchSteeringRate(new RefinedSpatialDrivingSession.Input(gas:true,steer:1),150);}
        catch(ArgumentException){inactiveRejected=true;}
        Require(inactiveRejected&&inactiveRateSession.Ticks==0&&inactiveRateSession.Steering==0,"Override unavailable to ordinary session");rateChecks++;
        // Compare a time taper against the unchanged capped controller on frozen states.
        int taperChecks=0;
        foreach(int sign in new[]{-1,1})
        foreach(double taperStart in new[]{.10,.15})
        {
            var untapered=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35));
            var tapered=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,taperStart));
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            Require(untapered.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true).ParkingBrake&&
                tapered.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true).ParkingBrake,"Taper matched parking pulse");taperChecks++;
            int sameTicks=0,fadeTicks=0;double priorFactor=1;
            for(int k=0;k<60;k++)
            {
                var plain=untapered.Step(dt,plan,sign*.07,6.2,sign*.3,0,1,true,true,true,true);
                var faded=tapered.Step(dt,plan,sign*.07,6.2,sign*.3,0,1,true,true,true,true);
                Require(untapered.State==tapered.State,"Taper retains phase timing");
                if(tapered.State!=SpatialDriftEntry.Phase.Observe)break;
                double factor=tapered.LastObserveTaperFactor;
                double expected=Math.Max(0,Math.Min(1,(.25-tapered.PhaseSeconds)/(.25-taperStart)));
                Require(Math.Abs(factor-expected)<1e-12&&factor<=priorFactor&&factor>=0&&
                    plain.ThrottlePedal==faded.ThrottlePedal&&!faded.ParkingBrake&&!faded.Brake&&
                    Math.Abs(tapered.LastObserveSteerCorrection-untapered.LastObserveSteerCorrection*factor)<1e-7,
                    "Monotonic bounded taper formula and command isolation");
                if(factor==1){Require(plain.Steer==faded.Steer,"Taper exact prefix command");sameTicks++;}
                else fadeTicks++;
                priorFactor=factor;
            }
            Require(sameTicks>0&&fadeTicks>0&&tapered.State==SpatialDriftEntry.Phase.Recover&&
                tapered.LastObserveTaperFactor==0,"Taper prefix, actual fade and timeout coverage");taperChecks++;
            tapered.Reset();tapered.Step(dt,plan,sign*.07,7,0,0,1,true,true,true,true);
            for(int k=0;k<24;k++)tapered.Step(dt,plan,sign*.07,6.2,sign*.3,0,1,true,true,true,true);
            Require(tapered.State==SpatialDriftEntry.Phase.Observe&&tapered.LastObserveTaperFactor<1,"Guard fixture during taper");taperChecks++;
            var brake=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,.7f,sign*.3f),plan.Target,8,3,.07,0,false);
            var blocked=tapered.Step(dt,brake,sign*.07,6.2,sign*.3,0,1,true,true,true,true);
            Require(blocked.BrakePedal==.7f&&!blocked.Gas&&!blocked.ParkingBrake&&
                tapered.State==SpatialDriftEntry.Phase.Recover&&tapered.LastObserveTaperFactor==0,"Brake priority during taper");taperChecks++;
        }
        foreach(double invalidTaper in new[]{-.01,.01,.25,.26,double.NaN,double.PositiveInfinity})
        {
            bool rejected=false;
            try{new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,invalidTaper);}
            catch(ArgumentException){rejected=true;}
            Require(rejected,"Reject invalid taper start");taperChecks++;
        }
        Require(SpatialDriftEntry.Tuning.Original.ObserveTaperStartSeconds==0,"Legacy taper disabled");taperChecks++;
        // Match a frozen Observe sequence before and after the bounded gain switch.
        int lateGainChecks=0;
        foreach(int gainSign in new[]{-1,1})
        foreach(double gainStart in new[]{.05,.075,.10,.15})
        {
            var ordinaryGain=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35));
            var lateGain=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,gainStart));
            var gainPlan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,gainSign*.3f),Vector3.forward,8,3,.07,0,false);
            Require(ordinaryGain.Step(dt,gainPlan,gainSign*.07,7,0,0,1,true,true,true,true).ParkingBrake&&
                lateGain.Step(dt,gainPlan,gainSign*.07,7,0,0,1,true,true,true,true).ParkingBrake,"Late gain matched pulse");lateGainChecks++;
            int gainPrefix=0,gainBoosted=0;
            for(int k=0;k<60;k++)
            {
                var normalCommand=ordinaryGain.Step(dt,gainPlan,gainSign*.07,6.2,gainSign*.3,0,1,true,true,true,true);
                var lateCommand=lateGain.Step(dt,gainPlan,gainSign*.07,6.2,gainSign*.3,0,1,true,true,true,true);
                Require(ordinaryGain.State==lateGain.State,"Late gain phase timing");
                if(lateGain.State!=SpatialDriftEntry.Phase.Observe)break;
                double expectedGain=lateGain.PhaseSeconds>=gainStart?1.6:1.2;
                double expectedRaw=ordinaryGain.LastObserveRawCorrection*(expectedGain/1.2);
                Require(lateGain.LastObserveEffectiveGain==expectedGain&&Math.Abs(lateGain.LastObserveRawCorrection-expectedRaw)<1e-12&&
                    Math.Abs(lateGain.LastObserveCappedCorrection)<=.35&&normalCommand.ThrottlePedal==lateCommand.ThrottlePedal&&
                    !lateCommand.ParkingBrake&&!lateCommand.Brake,"Bounded late gain formula and interlocks");
                if(expectedGain==1.2){Require(normalCommand.Steer==lateCommand.Steer,"Exact gain prefix");gainPrefix++;}
                else gainBoosted++;
            }
            Require(gainPrefix>0&&gainBoosted>0&&lateGain.State==SpatialDriftEntry.Phase.Recover&&
                lateGain.LastObserveEffectiveGain==0,"Gain switch and timeout coverage");lateGainChecks++;
            lateGain.Reset();lateGain.Step(dt,gainPlan,gainSign*.07,7,0,0,1,true,true,true,true);
            for(int k=0;k<24;k++)lateGain.Step(dt,gainPlan,gainSign*.07,6.2,gainSign*.3,0,1,true,true,true,true);
            Require(lateGain.State==SpatialDriftEntry.Phase.Observe&&lateGain.LastObserveEffectiveGain==1.6,"Late gain brake fixture");lateGainChecks++;
            var gainBrake=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,.7f,gainSign*.3f),gainPlan.Target,8,3,.07,0,false);
            var gainBlocked=lateGain.Step(dt,gainBrake,gainSign*.07,6.2,gainSign*.3,0,1,true,true,true,true);
            Require(gainBlocked.BrakePedal==.7f&&!gainBlocked.Gas&&!gainBlocked.ParkingBrake&&
                lateGain.State==SpatialDriftEntry.Phase.Recover&&lateGain.LastObserveEffectiveGain==0,"Brake priority with late gain");lateGainChecks++;
        }
        foreach(double badGainStart in new[]{-.01,.01,.25,.26,double.NaN,double.PositiveInfinity})
        {
            bool gainRejected=false;
            try{new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,1.2,6.3,0,true,SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly,.35,0,badGainStart);}
            catch(ArgumentException){gainRejected=true;}
            Require(gainRejected,"Reject invalid late gain start");lateGainChecks++;
        }
        Require(SpatialDriftEntry.Tuning.Original.ObserveLateGainStartSeconds==0,"Legacy late gain disabled");lateGainChecks++;
        // Duration changes the timeout only; the longer window must never bypass interlocks.
        int durationChecks=0;
        foreach(int sign in new[]{-1,1})
        foreach(bool reverse in new[]{false,true})
        {
            var shortPolicy=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,0,5.5,1,reverse?1.2:0,6.3,0,reverse));
            var longPolicy=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.35,0,5.5,1,reverse?1.2:0,6.3,0,reverse));
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            RefinedSpatialDrivingSession.Input Step(SpatialDriftEntry p,double speed=6.2,double slip=0,double yaw=0,bool healthy=true,bool gate=false)
            {
                var cmd=new SpatialCourseDriver.Plan(plan.Input,plan.Target,8,3,.07,0,gate);
                return p.Step(dt,cmd,sign*.07,speed,speed*Math.Tan(slip*Math.PI/180),yaw,1,true,healthy,true,true);
            }
            Require(Step(shortPolicy,7).ParkingBrake&&Step(longPolicy,7).ParkingBrake,"Matched duration pulse");
            int shortTicks=0,longTicks=0;
            for(int k=0;k<60;k++)
            {
                var a=Step(shortPolicy);var b=Step(longPolicy);
                if(shortPolicy.State==SpatialDriftEntry.Phase.Observe)
                {
                    shortTicks++;
                    Require(longPolicy.State==SpatialDriftEntry.Phase.Observe&&a.Steer==b.Steer&&
                        a.ThrottlePedal==b.ThrottlePedal&&!a.ParkingBrake&&!b.ParkingBrake,"Identical duration prefix commands");
                }
                if(longPolicy.State==SpatialDriftEntry.Phase.Observe)longTicks++;
                else break;
            }
            Require(shortTicks>0&&longTicks>shortTicks&&shortTicks*dt<=.25+1e-7&&longTicks*dt<=.35+1e-7,
                "Distinct bounded observation timeouts");durationChecks++;
            foreach(int hazard in new[]{0,1,2,3})
            {
                longPolicy.Reset();Step(longPolicy,7);
                for(int k=0;k<shortTicks+1;k++)Step(longPolicy);
                Require(longPolicy.State==SpatialDriftEntry.Phase.Observe,"Extended-only guard fixture");
                var blocked=Step(longPolicy,hazard==0?5.4:6.2,yaw:hazard==1?1.6:0,healthy:hazard!=2,gate:hazard==3);
                Require(!blocked.ParkingBrake&&longPolicy.State!=SpatialDriftEntry.Phase.Observe&&
                    longPolicy.State!=SpatialDriftEntry.Phase.Sustain,"Extended observation never overrides guards");durationChecks++;
            }
            longPolicy.Reset();Step(longPolicy,7);
            for(int k=0;k<shortTicks+1;k++)Step(longPolicy);
            Require(!Step(longPolicy,6.2,-sign*12).ParkingBrake&&longPolicy.State==SpatialDriftEntry.Phase.Sustain,
                "Compatible slip can enter existing sustain during extension");durationChecks++;
        }
        // Proactive release must not relax the ordinary sustain or brake/gate guards.
        int marginChecks=0;
        foreach(int sign in new[]{-1,1})
        {
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            var margin=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,.25,5.5,1,1.2,6.3));
            var control=new SpatialDriftEntry(new SpatialDriftEntry.Tuning(0,.24,.25,.25,5.5,1,1.2));
            RefinedSpatialDrivingSession.Input Step(SpatialDriftEntry p,double speed,double slip=0,bool gate=false,bool brake=false)
            {
                var command=new SpatialCourseDriver.Plan(brake?new RefinedSpatialDrivingSession.Input(0,0,.5f,sign*.3f):plan.Input,
                    plan.Target,8,3,.07,0,gate);
                return p.Step(dt,command,sign*.07,speed,speed*Math.Tan(slip*Math.PI/180),0,1,true,true,true,true);
            }
            Require(Step(margin,7).ParkingBrake&&Step(control,7).ParkingBrake,"Margin matched entry");
            Require(Step(margin,6.31).ParkingBrake&&!margin.LastProactiveRelease&&Step(control,6.31).ParkingBrake,"Above release threshold");
            var released=Step(margin,6.3);
            Require(!released.ParkingBrake&&margin.LastProactiveRelease&&margin.State==SpatialDriftEntry.Phase.Observe&&
                Step(control,6.3).ParkingBrake&&!control.LastProactiveRelease,"Early release versus matched control");
            Require(!Step(margin,5.9,-sign*12).ParkingBrake&&!margin.LastProactiveRelease&&margin.Sustains==0,"No sustain below original floor");
            Require(!Step(margin,6.1,-sign*12).ParkingBrake&&margin.Sustains==1,"Original sustain threshold retained");
            margin.Reset();Step(margin,7);
            Require(!Step(margin,6.3,gate:true).ParkingBrake&&!margin.LastProactiveRelease&&margin.State==SpatialDriftEntry.Phase.Recover,"Gate wins over proactive release");
            margin.Reset();Step(margin,7);
            Require(Step(margin,6.3,brake:true).Brake&&!margin.LastProactiveRelease&&margin.State==SpatialDriftEntry.Phase.Recover,"Service brake wins over proactive release");
            margin.Reset();Step(margin,7);
            Require(!Step(margin,6.3,-sign*12).ParkingBrake&&!margin.LastProactiveRelease&&margin.Sustains==1,"Compatible slip wins over proactive release");
            margin.Reset();Require(!margin.LastProactiveRelease,"Margin reset");
            marginChecks+=9;
        }
        foreach(double bad in new[]{5.99,7.01,double.NaN,double.PositiveInfinity})
        {
            bool rejected=false;try{new SpatialDriftEntry.Tuning(0,.24,.25,.25,5.5,1,1.2,bad);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Reject invalid proactive release threshold");marginChecks++;
        }
        bool rejectedNoObserve=false;
        try{new SpatialDriftEntry.Tuning(0,.24,0,.25,5.5,1,1.2,6.3);}catch(ArgumentException){rejectedNoObserve=true;}
        Require(rejectedNoObserve,"Proactive release requires observation phase");marginChecks++;
        int horizon=extended?2400:360,trials=0,ticks=0,attempts=0,sustains=0,pulseTicks=0,observeTicks=0,wheelSamples=0,lowSpeedReleases=0;
        int proactiveReleases=0,actualPulseStarts=0,zeroPulseObservations=0;
        int polarityMatched=0,polarityObserved=0,reverseCorrectedTicks=0;
        int durationMatched=0,durationPrefixTicks=0,durationExtendedTicks=0;
        int slipOnlyTicks=0,yawOnlyTicks=0,componentMatched=0;
        int capMatched=0,legacySaturatedTicks=0,experimentalCapTicks=0;
        int actuatorAuditTicks=0,actuatorLimitedTicks=0,actuatorMatchedTicks=0,actuatorMaskedTicks=0,actuatorDivergedTicks=0;
        int rateMatched=0,rateOverrideTicks=0,rateChangedAngleTicks=0;
        int taperMatched=0,taperPrefixTotal=0,taperActualTicks=0;
        int gainMatched=0,gainPrefixTotal=0,gainActualTicks=0;
        int earlyGainMatched=0,earlyGainPrefixTotal=0,earlyGainBoostedTotal=0,gainTimingWindows=0;
        int preparationComparisons=0,preparationPrefixTicks=0,preparationActualTicks=0,preparationReferenceWindows=0,preparationObservedVariants=0;
        int releaseMatrixPairs=0,releaseMatrixPrefixTicks=0,releaseMatrixObserved=0,releaseMatrixPulseRestored=0,releaseMatrixReferenceCount=0;
        int stageSteerPairs=0,stageSteerPulsePairs=0,stageSteerPreparationPairs=0,stageSteerPrefixTicks=0,stageSteerReferenceCount=0,stageSteerObserved=0,stageSteerCommandTicks=0;
        int shortRateReferences=0,shortRatePairs=0,shortRatePrepared=0,shortRatePrepTicks=0,shortRatePulseTicks=0,shortRateEligibleTotal=0,shortRateEffectiveTotal=0;
        int shortThrottleReferences=0,shortThrottlePairs=0,shortThrottlePrepared=0,shortThrottlePrepTicks=0,shortThrottlePulseTicks=0,shortThrottleIncreased=0;
        int pulseBudgetReferences=0,pulseBudgetPairs=0,pulseBudgetPrepared=0,pulseBudgetPrefix=0,pulseBudgetShorter=0;
        int rollingPrepareReferences=0,rollingPreparePairs=0,rollingPreparePrepared=0,rollingPrepareTicksTotal=0,rollingPrepareChangedTotal=0,rollingPrepareEffectiveTotal=0;
        int rollingPulseReferences=0,rollingPulsePairs=0,rollingPulsePrepared=0,rollingPulseMatched=0,rollingPulseCommands=0,rollingPulseEffective=0;
        int rollingDurationReferences=0,rollingDurationPairs=0,rollingDurationPrepared=0,rollingDurationPrefix=0,rollingDurationExtra=0;
        int rollingTaperReferences=0,rollingTaperPairs=0,rollingTaperPrepared=0,rollingTaperPrefix=0,rollingTaperReduced=0;
        int rollingComponentReferences=0,rollingComponentPairs=0,rollingComponentPrepared=0,rollingComponentPrefix=0,rollingComponentTicks=0;
        int rollingObserveReferences=0,rollingObservePairs=0,rollingObserveMatchedTicks=0,rollingObserveChanged=0,rollingObservePrepared=0;
        int approachBrakeReferences=0,approachBrakeVariants=0,approachBrakePrepared=0,approachBrakeObserved=0,approachBrakeApplied=0;
        double approachBrakeLossTotal=0;
        int throttleReferences=0,throttleVariants=0,throttlePrepared=0,throttleObserved=0,throttleCuts=0;
        int stabilizeReferences=0,stabilizeVariants=0,stabilizePrepared=0,stabilizeObserved=0,stabilizeChanges=0;
        int spinSeedReferences=0,spinSeedVariants=0,spinSeedPrepared=0,spinSeedObserved=0;
        double spinSeedEnergyTotal=0;
        int approachAuditTrials=0,approachAuditTicks=0,approachAuditEligible=0,approachAuditNeverPrepared=0;
        // Controller envelope flags plus the separate stable/gas prerequisites.
        const int approachSlipUnstable=2048,approachYawUnstable=4096,approachNoGas=8192;
        int[] approachReasons={1,2,4,8,16,32,64,128,1024,approachSlipUnstable,approachYawUnstable,approachNoGas};
        int seedSpeedReferences=0,seedSpeedVariants=0,seedSpeedPrepared=0,seedSpeedInitiated=0,seedSpeedObserved=0;
        int prepRatePairs=0,prepRateReferences=0,prepRateOverrideTotal=0,prepRateChangedTotal=0,prepRateObserved=0;
        int entryActuatorRows=0,entryActuatorChanged=0,entryActuatorMasked=0,entryActuatorEffective=0,entryActuatorSummaries=0;
        int motionAuditTicks=0,motionExcludedTicks=0,motionFullWindows=0,motionReferenceWindows=0;
        double maxMotionClosure=0;
        int travelAuditedTicks=0,travelExcludedTicks=0,travelCompleteWindows=0,travelReferenceWindows=0;
        double travelMaxClosure=0,travelMaxOtherImpulse=0;
        int enhancedObserveTicks=0,correctedObserveTicks=0;
        double totalParking=0,maxYawResidual=0,totalAbsYawResidual=0,totalAbsTractionYaw=0;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-drift-entry-tuning-"+(extended?"extended":"ci");
        using var csv=new StreamWriter(prefix+"-ticks.csv");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var paired=new StreamWriter(prefix+"-paired.csv");
        using var wheels=new StreamWriter(prefix+"-wheels.csv");
        using var yawCsv=new StreamWriter(prefix+"-yaw.csv");
        using var transferCsv=new StreamWriter(prefix+"-transfer.csv");
        using var closureCsv=new StreamWriter(prefix+"-closure.csv");
        using var closureSummary=new StreamWriter(prefix+"-closure-summary.csv");
        using var releaseCsv=new StreamWriter(prefix+"-release.csv");
        using var releaseSummary=new StreamWriter(prefix+"-release-summary.csv");
        using var marginCsv=new StreamWriter(prefix+"-margin.csv");
        using var splitCsv=new StreamWriter(prefix+"-split-steer.csv");
        using var polarityCsv=new StreamWriter(prefix+"-observe-polarity.csv");
        using var durationCsv=new StreamWriter(prefix+"-observe-duration.csv");
        using var componentCsv=new StreamWriter(prefix+"-observe-components.csv");
        using var capCsv=new StreamWriter(prefix+"-observe-cap.csv");
        using var actuatorCsv=new StreamWriter(prefix+"-steering-actuator.csv");
        using var actuatorSummary=new StreamWriter(prefix+"-steering-actuator-summary.csv");
        using var rateCsv=new StreamWriter(prefix+"-observe-steering-rate.csv");
        using var taperCsv=new StreamWriter(prefix+"-observe-taper.csv");
        using var gainCsv=new StreamWriter(prefix+"-observe-late-gain.csv");
        using var gainTimingCsv=new StreamWriter(prefix+"-observe-gain-timing.csv");
        using var preparationCsv=new StreamWriter(prefix+"-preparation-duration.csv");
        using var releaseMatrixCsv=new StreamWriter(prefix+"-preparation-release-matrix.csv");
        using var stageSteerCsv=new StreamWriter(prefix+"-entry-steer-stage.csv");
        using var shortRateCsv=new StreamWriter(prefix+"-short-pulse-steering-rate.csv");
        shortRateCsv.WriteLine("course,profile,reference_profile,observe_rate_deg_s,matched_prepare_ticks,matched_pulse_ticks,release_tick,release_forward_m_s,release_yaw_rad_s,release_outward_deg,observe_ticks,eligible_rate_ticks,locally_effective_ticks,max_local_delta_deg,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,threshold_ticks,sustains,qualified_s,progress_m,outcome");
        using var shortThrottleCsv=new StreamWriter(prefix+"-short-pulse-throttle.csv");
        shortThrottleCsv.WriteLine("course,profile,reference_profile,throttle_scale,matched_prepare_ticks,matched_pulse_ticks,release_tick,release_forward_m_s,release_yaw_rad_s,release_outward_deg,first_baseline_pedal,first_applied_pedal,observe_ticks,positive_baseline_ticks,increased_pedal_ticks,pedal_sum,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,threshold_ticks,sustains,qualified_s,progress_m,outcome");
        using var pulseBudgetCsv=new StreamWriter(prefix+"-rolling-pulse-duration.csv");
        pulseBudgetCsv.WriteLine("course,profile,reference_profile,pulse_budget_s,prepare_ticks,matched_pulse_ticks,first_pulse_ticks,reference_pulse_ticks,first_pulse_loss_j,observe_tick,release_forward_m_s,release_yaw_rad_s,release_outward_deg,observe_ticks,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,threshold_ticks,sustains,qualified_s,outcome");
        using var rollingPrepareCsv=new StreamWriter(prefix+"-rolling-entry-preparation.csv");
        rollingPrepareCsv.WriteLine("course,profile,reference_profile,prepare_bias,pulse_bias,prepare_tick,prepare_ticks,changed_requests,effective_angle_ticks,max_local_angle_delta_deg,initiate_tick,initiate_forward_m_s,initiate_yaw_rad_s,initiate_outward_deg,parking_ticks,parking_loss_j,observe_tick,release_forward_m_s,release_yaw_rad_s,release_outward_deg,observe_ticks,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,threshold_ticks,sustains,qualified_s,progress_m,outcome");
        using var rollingPulseCsv=new StreamWriter(prefix+"-rolling-entry-pulse.csv");
        rollingPulseCsv.WriteLine("course,profile,reference_profile,pulse_bias,prepare_ticks,first_pulse_tick,pulse_ticks,changed_requests,effective_angle_ticks,peak_local_angle_delta_deg,initiate_forward_m_s,observe_tick,release_forward_m_s,release_yaw_rad_s,release_outward_deg,parking_loss_j,observe_ticks,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,threshold_ticks,sustains,qualified_s,progress_m,outcome");
        using var rollingDurationCsv=new StreamWriter(prefix+"-rolling-observe-duration.csv");
        rollingDurationCsv.WriteLine("course,profile,reference_profile,budget_s,observe_tick,matched_prefix_ticks,extension_ticks,observe_ticks,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,extension_peak_deg,extension_mean_deg,extension_positive_ticks,positive_ticks,threshold_ticks,exit_phase,exit_blockers,exit_forward_m_s,sustains,qualified_s,progress_m,outcome");
        using var rollingTaperCsv=new StreamWriter(prefix+"-rolling-observe-taper.csv");
        rollingTaperCsv.WriteLine("course,profile,reference_profile,taper_start_s,observe_tick,matched_prefix_ticks,tapered_ticks,observe_ticks,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,positive_ticks,threshold_ticks,mean_abs_correction,saturated_ticks,body_rotation_deg,travel_contribution_deg,sustains,qualified_s,progress_m,outcome");
        using var rollingComponentCsv=new StreamWriter(prefix+"-rolling-observe-components.csv");
        rollingComponentCsv.WriteLine("course,profile,reference_profile,components,base_gain,late_gain_start_s,throttle_scale,observe_tick,matched_prepare_ticks,observe_ticks,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,positive_ticks,threshold_ticks,mean_abs_correction,saturated_ticks,body_rotation_deg,travel_contribution_deg,parking_loss_j,sustains,qualified_s,progress_m,outcome");
        using var rollingObserveCsv=new StreamWriter(prefix+"-rolling-observe-throttle.csv");
        rollingObserveCsv.WriteLine("course,fixture,profile,reference_profile,throttle_scale,first_observe_tick,matched_prepare_ticks,parking_ticks,parking_loss_j,observe_ticks,changed_gas_ticks,sum_gas_request,peak_post_outward_deg,mean_post_outward_deg,last_outward_deg,positive_ticks,threshold_ticks,sustains,qualified_s,progress_m,outcome");
        using var approachBrakeCsv=new StreamWriter(prefix+"-entry-approach-brake.csv");
        using var approachBrakeTicksCsv=new StreamWriter(prefix+"-entry-approach-brake-ticks.csv");
        approachBrakeCsv.WriteLine("course,fixture,profile,reference_profile,seed_m_s,approach_ticks,unstable_slip_ticks,unstable_yaw_ticks,eligible_ticks,brake_ticks,peak_pedal,brake_tick_total_loss_j,first_prepare_tick,initiate_forward_m_s,observe_tick,parking_ticks,parking_loss_j,first_observe_ticks,peak_post_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m,outcome");
        approachBrakeTicksCsv.WriteLine("course,fixture,profile,tick,forward_m_s,session_forward_m_s,steer,gas,brake,total_brake_loss_j");
        using var throttleCsv=new StreamWriter(prefix+"-entry-approach-throttle.csv");
        using var throttleTicksCsv=new StreamWriter(prefix+"-entry-approach-throttle-ticks.csv");
        throttleCsv.WriteLine("course,fixture,profile,reference_profile,seed_m_s,approach_ticks,unstable_slip_ticks,unstable_yaw_ticks,eligible_ticks,throttle_cut_ticks,sum_throttle_reduction,first_prepare_tick,initiate_forward_m_s,observe_tick,parking_ticks,parking_loss_j,first_observe_ticks,positive_ticks,threshold_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m,outcome");
        throttleTicksCsv.WriteLine("course,fixture,profile,tick,mask,forward_m_s,slip_deg,yaw_rad_s,baseline_gas,actual_gas,steer,brake");
        using var stabilizeCsv=new StreamWriter(prefix+"-entry-approach-stabilization.csv");
        using var stabilizeTicksCsv=new StreamWriter(prefix+"-entry-approach-stabilization-ticks.csv");
        stabilizeCsv.WriteLine("course,fixture,profile,reference_profile,seed_m_s,approach_ticks,unstable_slip_ticks,unstable_yaw_ticks,eligible_intervention_ticks,changed_commands,max_delta,first_prepare_tick,initiate_forward_m_s,observe_tick,parking_ticks,parking_loss_j,first_observe_ticks,positive_ticks,threshold_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m,outcome");
        stabilizeTicksCsv.WriteLine("course,fixture,profile,tick,mask,forward_m_s,slip_deg,yaw_rad_s,baseline_steer,recovery_steer,actual_request,gas,brake");
        using var spinSeedCsv=new StreamWriter(prefix+"-entry-rolling-spin-seed.csv");
        spinSeedCsv.WriteLine("course,fixture,profile,reference_profile,seed_m_s,seeded_spin,initial_max_abs_rim_error_m_s,initial_rotational_energy_j,approach_ticks,unstable_slip_ticks,unstable_yaw_ticks,first_prepare_tick,initiate_forward_m_s,observe_tick,parking_ticks,parking_loss_j,first_observe_ticks,positive_ticks,threshold_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m,outcome");
        using var approachCsv=new StreamWriter(prefix+"-entry-approach-gates.csv");
        using var approachSummary=new StreamWriter(prefix+"-entry-approach-gate-summary.csv");
        using var approachMasks=new StreamWriter(prefix+"-entry-approach-gate-masks.csv");
        approachCsv.WriteLine("course,fixture,profile,tick,mask,controller_blockers,eligible,prepared,forward_m_s,target_m_s,curvature,slip_deg,yaw_rad_s,gas,brake,reverse,gate_recovery,cross_track_m,course_running,healthy");
        approachSummary.WriteLine("course,fixture,profile,seed_m_s,approach_ticks,eligible_ticks,prepared_transitions,first_eligible_tick,course_ticks,gate_recovery_ticks,parking_unavailable_ticks,brake_ticks,low_speed_ticks,high_speed_ticks,target_speed_ticks,curvature_ticks,invalid_ticks,unstable_slip_ticks,unstable_yaw_ticks,no_gas_ticks,never_prepared");
        approachMasks.WriteLine("course,fixture,profile,mask,ticks");
        using var seedSpeedCsv=new StreamWriter(prefix+"-entry-seed-speed.csv");
        seedSpeedCsv.WriteLine("course,fixture,profile,seed_forward_m_s,actual_seed_forward_m_s,prepare_tick,prepare_forward_m_s,prepare_ticks,prepare_rate_overrides,initiate_tick,initiate_forward_m_s,initiate_yaw_rad_s,initiate_outward_deg,observe_tick,observe_forward_m_s,observe_outward_deg,parking_ticks,parking_loss_j,first_observe_ticks,positive_ticks,threshold_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,attempts,sustains,qualified_s,progress_m,outcome");
        using var prepRateCsv=new StreamWriter(prefix+"-preparation-steering-rate.csv");
        prepRateCsv.WriteLine("course,fixture,profile,rate_deg_s,prepare_ticks,override_ticks,changed_angle_ticks,limited_ticks,max_same_state_rate_delta_deg,mean_abs_target_error_deg,initiate_tick,initiate_forward_m_s,initiate_yaw_rad_s,initiate_outward_deg,observe_tick,observe_outward_deg,parking_ticks,parking_loss_j,first_observe_ticks,positive_ticks,threshold_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m");
        using var entryActuatorCsv=new StreamWriter(prefix+"-entry-actuator.csv");
        using var entryActuatorSummary=new StreamWriter(prefix+"-entry-actuator-summary.csv");
        entryActuatorCsv.WriteLine("course,fixture,profile,tick,phase,baseline_request,request,speed_m_s,prior_deg,baseline_target_deg,target_deg,baseline_same_state_deg,actual_deg,rate_deg_s,rate_limited,changed_request,masked_request,effective_request,target_error_deg");
        entryActuatorSummary.WriteLine("course,fixture,profile,phase,ticks,rate_limited_ticks,changed_requests,masked_requests,effective_requests,mean_abs_target_error_deg,max_abs_target_error_deg,max_same_state_angle_delta_deg");
        stageSteerCsv.WriteLine("course,fixture,profile,prepare_bias,pulse_bias,matched_preparation_ticks,first_prepare_tick,prepare_command_ticks,pulse_command_ticks,initiate_tick,initiate_forward_m_s,initiate_yaw_rad_s,initiate_outward_deg,observe_tick,observe_forward_m_s,observe_yaw_rad_s,observe_outward_deg,parking_ticks,parking_loss_j,first_observe_ticks,positive_ticks,threshold_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m");
        releaseMatrixCsv.WriteLine("course,fixture,profile,reference_profile,prepare_s,release_threshold_m_s,prepare_ticks,matched_prepare_ticks,initiate_tick,initiate_forward_m_s,initiate_yaw_rad_s,initiate_outward_deg,observe_tick,observe_forward_m_s,observe_yaw_rad_s,observe_outward_deg,proactive_releases,pulse_starts,zero_pulse_observations,parking_ticks,parking_loss_j,reference_parking_ticks,reference_parking_loss_j,first_window_ticks,positive_ticks,threshold_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m");
        preparationCsv.WriteLine("course,fixture,profile,prepare_budget_s,prepare_ticks,matched_prefix_ticks,prepare_start_tick,prepare_start_forward_m_s,prepare_start_side_m_s,prepare_start_yaw_rad_s,initiate_tick,initiate_forward_m_s,initiate_side_m_s,initiate_yaw_rad_s,initiate_outward_deg,first_observe_tick,first_observe_forward_m_s,first_observe_side_m_s,first_observe_yaw_rad_s,first_observe_outward_deg,parking_ticks,parking_loss_j,first_observe_window_ticks,positive_post_ticks,entry_threshold_post_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m");
        gainTimingCsv.WriteLine("course,fixture,profile,gain_start_s,first_window_ticks,prefix_ticks,boosted_ticks,boosted_saturated_ticks,positive_post_ticks,longest_positive_streak_ticks,first_positive_tick,entry_threshold_post_ticks,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,first_window_peak_to_last_loss_deg,sustains,qualified_s,progress_m");
        gainCsv.WriteLine("course,fixture,profile,gain_start_s,observe_ticks,prefix_ticks,boosted_ticks,saturated_ticks,peak_tick,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,late_front_deg,late_rear_deg,late_travel_deg,sustains,qualified_s,progress_m");
        using var motionCsv=new StreamWriter(prefix+"-observe-slip-motion.csv");
        using var motionSummary=new StreamWriter(prefix+"-observe-slip-motion-summary.csv");
        using var travelCsv=new StreamWriter(prefix+"-observe-travel-impulse.csv");
        using var travelSummary=new StreamWriter(prefix+"-observe-travel-impulse-summary.csv");
        travelCsv.WriteLine("course,fixture,profile,tick,front_deg,rear_deg,unassigned_deg,travel_deg,closure_deg,unassigned_horizontal_impulse_ns,front_tire_lateral_ns,rear_tire_lateral_ns");
        travelSummary.WriteLine("course,fixture,profile,ticks,audited,excluded,peak_tick,early_front_deg,early_rear_deg,early_unassigned_deg,early_travel_deg,late_front_deg,late_rear_deg,late_unassigned_deg,late_travel_deg,late_front_tire_lateral_ns,late_rear_tire_lateral_ns,max_unassigned_impulse_ns,max_closure_deg");
        motionCsv.WriteLine("course,fixture,profile,tick,turn,pre_forward_m_s,post_forward_m_s,pre_outward_deg,post_outward_deg,body_contribution_deg,travel_contribution_deg,slip_change_deg,closure_deg,steer_deg,traction_yaw_nms");
        motionSummary.WriteLine("course,fixture,profile,first_window_ticks,audited_ticks,excluded_ticks,peak_tick,pre_peak_body_deg,pre_peak_travel_deg,pre_peak_change_deg,after_peak_body_deg,after_peak_travel_deg,after_peak_change_deg,max_closure_deg");
        taperCsv.WriteLine("course,fixture,profile,taper_start_s,observe_ticks,matched_prefix_ticks,tapered_ticks,peak_tick,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,peak_to_last_loss_deg,sustains,qualified_s,progress_m");
        rateCsv.WriteLine("course,fixture,profile,non_neutral_rate_deg_s,observe_ticks,override_ticks,changed_angle_ticks,rate_limited_ticks,mean_abs_target_error_deg,max_abs_target_error_deg,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m");
        actuatorCsv.WriteLine("course,fixture,profile,tick,phase,command,forward_m_s,prior_deg,target_deg,actual_deg,rate_deg_s,rate_limited,front_left_command_deg,front_right_command_deg,rear_left_command_deg,rear_right_command_deg");
        actuatorSummary.WriteLine("course,fixture,profile,observe_ticks,rate_limited_ticks,mean_abs_target_error_deg,max_abs_target_error_deg,matched_prestate_ticks,different_request_ticks,same_actual_different_request_ticks,different_actual_different_request_ticks");
        capCsv.WriteLine("course,fixture,profile,cap,observe_ticks,saturated_ticks,mean_abs_raw,mean_abs_capped,mean_abs_applied,peak_raw,peak_post_outward_deg,last_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m");
        componentCsv.WriteLine("course,fixture,profile,components,reverse,observed_ticks,corrected_ticks,mean_signed_correction,mean_pre_outward_deg,mean_post_outward_deg,first_outward_deg,last_outward_deg,peak_post_outward_deg,mean_forward_m_s,mean_signed_traction_yaw_nms,sustains,qualified_s,progress_m");
        durationCsv.WriteLine("course,fixture,profile,observe_budget_s,reverse_correction,first_observe_ticks,matched_prefix_ticks,extension_ticks,first_outward_deg,last_outward_deg,peak_post_outward_deg,mean_post_outward_deg,sustains,qualified_s,progress_m");
        polarityCsv.WriteLine("course,fixture,profile,steer_gain,reverse_correction,first_observe_tick,observe_ticks,corrected_ticks,mean_signed_correction,mean_pre_outward_deg,mean_post_outward_deg,peak_outward_deg,mean_forward_m_s,mean_signed_traction_yaw_nms,sustains,qualified_s,progress_m");
        splitCsv.WriteLine("course,fixture,profile,prepare_bias,pulse_bias,attempts,actual_pulse_starts,zero_pulse_observations,parking_ticks,parking_loss_j,observe_ticks,mean_pre_outward_deg,mean_post_outward_deg,mean_delta_outward_deg,mean_forward_m_s,sustains,qualified_s,progress_m");
        marginCsv.WriteLine("course,fixture,profile,release_speed_m_s,proactive_releases,parking_ticks,observe_ticks,sustains,qualified_s,progress_m");
        releaseCsv.WriteLine("course,fixture,profile,tick,phase,turn,forward_m_s,outward_slip_deg,yaw_rad_s,baseline_steer,actual_steer,correction,baseline_gas,actual_gas,parking,traction_yaw_nms");
        releaseSummary.WriteLine("course,fixture,profile,throttle_scale,steer_gain,observe_ticks,corrected_ticks,mean_outward_slip_deg,peak_outward_slip_deg,mean_signed_traction_yaw_nms,mean_forward_m_s,sustains,qualified_s");
        closureCsv.WriteLine("course,fixture,profile,tick,phase,body_delta_nms,hub_delta_nms,traction_nms,body_residual_nms,hub_residual_nms,internal_reaction_residual_nms,total_residual_nms");
        closureSummary.WriteLine("course,fixture,profile,ticks,peak_abs_residual_nms,sum_abs_residual_nms,sum_abs_traction_nms,normalized_abs_residual");
        transferCsv.WriteLine("course,fixture,profile,tick,phase,front_strut_yaw_nms,front_guide_yaw_nms,rear_strut_yaw_nms,rear_guide_yaw_nms,hub_reaction_yaw_nms,traction_yaw_nms,body_orbital_yaw_delta_nms,hub_orbital_yaw_delta_nms,body_unassigned_yaw_nms,hub_unassigned_yaw_nms,body_hub_reaction_yaw_residual_nms,reaction_impulse_residual_ns,heading_yaw_rad_s");
        yawCsv.WriteLine("course,fixture,profile,tick,phase,front_lateral_ns,rear_lateral_ns,front_longitudinal_ns,rear_longitudinal_ns,front_longitudinal_yaw_nms,front_lateral_yaw_nms,rear_longitudinal_yaw_nms,rear_lateral_yaw_nms,front_load_n,rear_load_n,traction_yaw_nms,heading_yaw_rad_s_before,heading_yaw_rad_s_after,impulse_residual_ns");
        wheels.WriteLine("course,fixture,profile,tick,phase,blockers,corner,attached,frame_valid,slice_dt,load_n,effective_surface,sliding_grip,radius_m,forward_m_s,lateral_m_s,driven_spin_rad_s,final_slice_spin_rad_s,post_tick_spin_rad_s,slip_speed_m_s,longitudinal_impulse_ns,lateral_impulse_ns,slice_parking_loss_j,tick_parking_loss_j");
        csv.WriteLine("course,fixture,profile,tick,phase,forward_m_s,slip_deg,yaw_rad_s,steer,gas,parking,parking_loss_j,progress_m,qualified,blockers");
        summary.WriteLine("course,fixture,profile,prepare_s,pulse_s,observe_s,bias,outcome,ticks,attempts,sustains,recoveries,parking_ticks,observe_ticks,parking_loss_j,qualified_s,peak_slip_deg,progress_m,mean_distance_m");
        paired.WriteLine("course,fixture,profile,sustain_delta,qualified_delta_s,peak_slip_delta_deg,progress_delta_m,parking_loss_delta_j");
        foreach(var course in new[]{RefinedDrivingTrack.DriftCourse.Skidpad,RefinedDrivingTrack.DriftCourse.FigureEight})
        foreach(bool rollingApproach in new[]{false,true})
        {
            double baseQualified=0,baseSlip=0,baseProgress=0,baseParking=0;
            int baseSustain=0;
            (int Tick,double Forward,double Side,double Yaw,float Steer,int Parking)? referenceObserve=null;
            var durationReferences=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,double PostForward,double PostSide,double PostYaw,double Outward,double PostOutward)>>();
            var steeringReference=new System.Collections.Generic.Dictionary<int,(float Prior,float Request,float Actual,float Speed,double Side,double Yaw,float Gas)>();
            (int Tick,float Prior,float Request,float Speed,float Gas)? rateReference=null;
            var preparationReference=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>();
            var releasePreparationReferences=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>>();
            var releaseInitiateReferences=new System.Collections.Generic.Dictionary<int,(int Tick,double Forward,double Side,double Yaw,double Outward)?>();
            var releaseParkingReferences=new System.Collections.Generic.Dictionary<int,(int Ticks,double Loss)>();
            (int Tick,double Forward,double Side,double Yaw,float Steer,Vector3 Heading,Vector3 Velocity)? prepRateReference=null;
            (int Tick,double Forward,double Side,double Yaw,float Steer,int Parking)? rollingObserveReference=null;
            var rollingObservePrep=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>();
            (int Tick,double Forward,double Side,double Yaw,double Outward)? rollingObserveInitiate=null;
            int rollingObserveParking=0;
            (int Tick,double Forward,double Side,double Yaw,float Steer,Vector3 Heading,Vector3 Velocity)? rollingPrepareReference=null;
            (int Tick,double Forward,double Side,double Yaw,float Steer,Vector3 Heading,Vector3 Velocity)? rollingPulseReference=null;
            (int Tick,double Forward,double Side,double Yaw,double Outward)? rollingPulseInitiate=null;
            var shortThrottlePrep=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>();
            var shortThrottlePulse=new System.Collections.Generic.List<(int Tick,float Command,float PriorSteer,float ActualSteer,double Forward,double Side,double Yaw,Vector3 PostHeading,Vector3 PostVelocity,double Loss)>();
            (int Tick,double Forward,double Side,double Yaw,float PriorSteer,float BaseSteer,float Command,float BasePedal,float SteeringSpeed,Vector3 Heading,Vector3 Velocity,int Parking)? shortThrottleRelease=null;
            var pulseBudgetReference=new System.Collections.Generic.List<(int Tick,float Command,float PriorSteer,float ActualSteer,double Forward,double Side,double Yaw,Vector3 PostHeading,Vector3 PostVelocity,double Loss)>();
            var pulseBudgetPrep=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>();
            var rollingPulsePrep=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>();
            (int Tick,double Forward,double Side,double Yaw,float Steer,int Parking)? rollingTaperReference=null;
            var rollingTaperWindow=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,double PostForward,double PostSide,double PostYaw,double Outward,double PostOutward)>();
            (int Tick,double Forward,double Side,double Yaw,float Steer,int Parking)? rollingComponentReference=null;
            (int Tick,double Forward,double Side,double Yaw,double Outward)? rollingComponentInitiate=null;
            var rollingComponentPrep=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>();
            var stabilizationSeeds=new System.Collections.Generic.Dictionary<int,(double Forward,double Energy,Vector3 Momentum,Vector3 Heading)>();
            var stageSteerReference=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>();
            (int Tick,double Forward,double Side,double Yaw,double Outward)? stageSteerInitiateReference=null;
            (int Tick,double Forward,double Side,double Yaw,float Steer,Vector3 Heading,Vector3 Velocity)? stageSteerStartReference=null;
            var taperReference=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,double PostForward,double PostSide,double PostYaw,double Outward,double PostOutward)>();
            for(int profile=0;profile<settings.Length;profile++)
            {
                // Only repeat the three immediate fixtures that motivated this experiment.
                bool brakeFocus=!rollingApproach&&(profile==49||profile==51||
                    (course==RefinedDrivingTrack.DriftCourse.FigureEight&&(profile==48||profile==50)));
                if(profile>=50&&profile<=51&&!brakeFocus)continue;
                bool rollingObserveFocus=rollingApproach&&(profile==41||profile==52||profile==53);
                bool rollingComponentFocus=rollingApproach&&profile>=53&&profile<=56;
                bool rollingTaperFocus=rollingApproach&&(profile==55||profile==57||profile==58);
                bool rollingDurationFocus=rollingApproach&&(profile==55||profile==59||profile==60);
                bool rollingPulseFocus=rollingApproach&&(profile==55||profile==61||profile==62);
                bool rollingPrepareFocus=rollingApproach&&profile>=62&&profile<=64;
                bool pulseBudgetFocus=rollingApproach&&(profile==62||profile==65||profile==66);
                bool shortThrottleFocus=rollingApproach&&profile>=66&&profile<=68;
                bool shortRateFocus=rollingApproach&&(profile==66||profile==69||profile==70);
                if(profile>=52&&!rollingObserveFocus&&!rollingComponentFocus&&!rollingTaperFocus&&!rollingDurationFocus&&!rollingPulseFocus&&!rollingPrepareFocus&&!pulseBudgetFocus&&!shortThrottleFocus&&!shortRateFocus)continue;
                var tuning=settings[profile];var policy=new SpatialDriftEntry(tuning);
                var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course);
                var driver=new SpatialCourseDriver(track);var metrics=new SpatialDriftMetrics();
                var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(),
                    experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,
                    experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
                    experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                    experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalEsc:true,experimentalTcs:true,
                    experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,experimentalDriftMode:true);
                var rig=session.Rig;rig.CaptureTireYawLedger=true;
                for(int w=0;w<4;w++)Require(!rig.LastTireSlice((RefinedSuspensionSupport.Corner)w).Sampled,"Fresh diagnostic state");
                // Identical observer-only translation in each fixture. Profiles 39/40
                // deliberately vary the initial translational seed, not the entry gate.
                // Rolling approach allows the wheels to acquire spin naturally.
                var offset=track.CoursePoint(0)-session.Center-(rollingApproach?Vector3.forward*5:Vector3.zero);offset.y=0;
                driver.Sample(session.Center+offset,dt,true);
                int seedReference=profile>=52?38:profile>=50?profile-11:profile>=47?profile-9:profile>=44?profile-6:profile>=41?profile-3:profile;
                float seedSpeed=(rollingApproach?5f:7f)+(seedReference>=39?seedReference-38:0);
                var seed=Vector3.forward*seedSpeed;
                for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
                double actualSeedForward=Vector3.Dot(rig.Solver.Momentum()/rig.SprungMass,session.Heading);
                if(profile>=38)Require(Math.Abs(actualSeedForward-seedSpeed)<.01,"Entry speed applied translational seed");
                double initialSpinEnergy=0,initialRimError=0;
                if(profile>=38)
                {
                    var seedMomentum=rig.Momentum();
                    if(profile>=41)initialSpinEnergy=rig.SeedResearchRollingSpin();
                    Require(rig.Momentum()==seedMomentum,"Spin seed preserves translational momentum");
                    for(int w=0;w<4;w++)
                    {
                        var corner=(RefinedSuspensionSupport.Corner)w;
                        double rim=rig.AngularSpeed(corner)*rig.EffectiveTireRadius(corner);
                        double hubForward=Vector3.Dot(rig.HubVelocity(corner),rig.WheelHeading(corner));
                        initialRimError=Math.Max(initialRimError,Math.Abs(rim-hubForward));
                        if(profile<41)Require(rig.AngularSpeed(corner)==0,"Original seed wheel spin unchanged");
                    }
                    if(profile>=41)
                    {
                        Require(initialRimError<1e-6&&initialSpinEnergy>0,"Initial rolling spin parity");
                        bool rejected=false;try{rig.SeedResearchRollingSpin();}catch(InvalidOperationException){rejected=true;}
                        Require(rejected,"Repeated spin seed rejected");
                    }
                }
                if(profile>=41)
                {
                    var seedState=(actualSeedForward,initialSpinEnergy,rig.Momentum(),session.Heading);
                    if(profile<=43)stabilizationSeeds.Add(profile,seedState);
                    else
                    {
                        Require(seedState.Equals(stabilizationSeeds[profile>=52?41:profile>=50?profile-2:profile-3]),"Stabilization matched initial rolling state");
                        if(profile<=49)stabilizationSeeds.Add(profile,seedState);
                    }
                }
                int stabilizeEligible=0,stabilizeChanged=0;double stabilizeMaxDelta=0;
                int throttleEligible=0,throttleCutTicks=0;double throttleReduction=0;
                (int Tick,double Forward,double Side,double Yaw,float Steer,Vector3 Heading,Vector3 Velocity)? rollingPulseStart=null;
                int rollingPulseTicks=0,rollingPulseChanged=0,rollingPulseAngles=0;double rollingPulseMaxDelta=0;
                var pulseBudgetWindow=new System.Collections.Generic.List<(int Tick,float Command,float PriorSteer,float ActualSteer,double Forward,double Side,double Yaw,Vector3 PostHeading,Vector3 PostVelocity,double Loss)>();
                double pulseBudgetLoss=0;
                (int Tick,double Forward,double Side,double Yaw,float PriorSteer,float BaseSteer,float Command,float BasePedal,float SteeringSpeed,Vector3 Heading,Vector3 Velocity,int Parking)? shortThrottleFirst=null;
                float shortThrottleFirstApplied=0;
                int shortRateEligible=0,shortRateEffective=0;double shortRateMaxDelta=0;
                int shortThrottlePositive=0,shortThrottleHigher=0;double shortThrottleSum=0;
                int rollingPrepareTicks=0,rollingPrepareChanged=0,rollingPrepareAngles=0;double rollingPrepareMaxDelta=0;
                string rollingDurationExit="";int rollingDurationBlockers=0;double? rollingDurationExitForward=null;
                int rollingTaperFull=0,rollingTaperReducedTicks=0;double rollingTaperPrevious=1;
                int rollingObserveChangedTicks=0;double rollingObserveGasSum=0;
                int approachBrakeEligible=0,approachBrakeTicks=0;double approachBrakePeak=0,approachBrakeLoss=0;
                var priorHeading=session.Heading;double yaw=0,parkingLoss=0,sum=0,loss=0,cooled=0;
                int count=0,parked=0,observed=0,streak=0,proactive=0,pulseStarts=0,zeroPulse=0;
                bool attemptHadParking=false;
                (int Tick,double Forward,double Side,double Yaw,float Steer,int Parking)? firstObserve=null;
                double signedCorrectionSum=0,rawAbsSum=0,cappedAbsSum=0,appliedAbsSum=0,peakRaw=0;
                int saturatedTicks=0,steeringLimited=0,steeringMatched=0,steeringRequestDiff=0,steeringMasked=0,steeringDiverged=0;
                double steeringErrorSum=0,steeringErrorMax=0;
                int overrideTicks=0,changedAngleTicks=0;
                float preparationRate=profile==37?150f:profile>=38?200f:100f;
                int prepRateTicks=0,prepRateOverrides=0,prepRateChanged=0,prepRateLimited=0;
                double prepRateMaxDelta=0,prepRateError=0;
                float observationRate=profile==69?100f:profile==70||profile==19?150f:profile>=20?200f:100f;
                int taperPrefixCount=0,taperedTicks=0,gainPrefixCount=0,gainBoostedTicks=0,gainBoostedSaturatedTicks=0;
                double gainLateFront=0,gainLateRear=0,gainLateTravel=0;bool gainTravelComplete=false;
                (int Tick,float Prior,float Request,float Speed,float Gas)? rateFirst=null;
                var firstWindow=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,double PostForward,double PostSide,double PostYaw,double Outward,double PostOutward)>();
                bool firstWindowClosed=false;
                var preparationWindow=new System.Collections.Generic.List<(int Tick,double Forward,double Side,double Yaw,float Steer,float Gas,Vector3 PostHeading,Vector3 PostVelocity)>();
                bool preparationWindowClosed=false;
                (int Tick,double Forward,double Side,double Yaw,double Outward)? preparationInitiate=null;
                double? preparationObserveOutward=null;
                (int Tick,double Forward,double Side,double Yaw,float Steer,Vector3 Heading,Vector3 Velocity)? stageSteerStart=null;
                int stagePrepareCommands=0,stagePulseCommands=0;
                int approachTicks=0,approachEligible=0,approachEntered=0,approachFirstEligible=0;
                var approachCounts=new int[approachReasons.Length];
                var approachHistogram=new System.Collections.Generic.SortedDictionary<int,int>();
                // Index 0: preparation; index 1: actual parking pulse.
                var entryRows=new int[2];var entryLimited=new int[2];var entryChanged=new int[2];
                var entryMasked=new int[2];var entryEffective=new int[2];
                var entryError=new double[2];var entryMaxError=new double[2];var entryMaxDelta=new double[2];
                var motionWindow=new System.Collections.Generic.List<(int Tick,double Body,double Travel,double Change,double Closure,double Post)>();
                int motionWindowExcluded=0;
                var travelWindow=new System.Collections.Generic.List<(int Tick,double Front,double Rear,double Other,double Travel,double Closure,double OtherImpulse,double FrontTire,double RearTire)>();
                int travelWindowExcluded=0;
                double peakResidual=0,sumAbsResidual=0,sumAbsTraction=0;
                int corrected=0;double outwardSum=0,outwardPeak=double.NegativeInfinity,observeYaw=0,observeForward=0,postOutwardSum=0;
                for(int k=0;k<horizon;k++)
                {
                    var center=session.Center;var heading=session.Heading;var before=rig.Momentum();
                    var v=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(v,heading),side=Vector3.Dot(v,Vector3.Cross(Vector3.up,heading));
                    double rearGrip=.5*(rig.SlidingGripFactor(RefinedSuspensionSupport.Corner.RearLeft)+rig.SlidingGripFactor(RefinedSuspensionSupport.Corner.RearRight));
                    bool healthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(center+offset);
                    double progress=driver.Progress;
                    var plan=driver.AdaptiveCommand(center+offset,heading,forward);
                    var priorPhase=policy.State;int priorAttempts=policy.Attempts;
                    double entryCurvature=driver.ActiveSignedCurvature;int entryTurn=Math.Sign(entryCurvature);
                    bool courseRunning=driver.State==SpatialCourseDriver.Status.Running;
                    bool approachBrakeTick=false;
                    var input=policy.Step(dt,plan,entryCurvature,forward,side,yaw,rearGrip,true,healthy,courseRunning,true);
                    if(profile>=38&&priorPhase==SpatialDriftEntry.Phase.Approach)
                    {
                        double slip=Math.Atan2(side,Math.Max(.001,forward))*180/Math.PI;
                        bool invalid=!healthy||double.IsNaN(entryCurvature)||double.IsInfinity(entryCurvature)||
                            double.IsNaN(forward)||double.IsInfinity(forward)||double.IsNaN(side)||double.IsInfinity(side)||
                            double.IsNaN(yaw)||double.IsInfinity(yaw)||Math.Abs(entryCurvature)>1||Math.Abs(forward)>300||
                            Math.Abs(side)>300||Math.Abs(yaw)>20||!(rearGrip>=0&&rearGrip<=1);
                        int envelope=0;
                        if(invalid)envelope=(int)SpatialDriftEntry.Blocker.Invalid;
                        else
                        {
                            if(!courseRunning)envelope|=(int)SpatialDriftEntry.Blocker.Course;
                            if(plan.GateRecovery)envelope|=(int)SpatialDriftEntry.Blocker.GateRecovery;
                            // Parking availability is true in this fixture.
                            if(plan.Input.Brake||plan.Input.Reverse||plan.Input.ParkingBrake)envelope|=(int)SpatialDriftEntry.Blocker.Brake;
                            if(forward<SpatialDriftEntry.EntryMinimumSpeed)envelope|=(int)SpatialDriftEntry.Blocker.LowSpeed;
                            if(forward>SpatialDriftEntry.EntryMaximumSpeed)envelope|=(int)SpatialDriftEntry.Blocker.HighSpeed;
                            if(!(plan.TargetSpeed>=6))envelope|=(int)SpatialDriftEntry.Blocker.TargetSpeed;
                            if(Math.Abs(entryCurvature)<.025)envelope|=(int)SpatialDriftEntry.Blocker.Curvature;
                        }
                        int mask=envelope;
                        if(!invalid)
                        {
                            if(Math.Abs(slip)>SpatialDriftEntry.StableSlipDegrees)mask|=approachSlipUnstable;
                            if(Math.Abs(yaw)>SpatialDriftEntry.StableYaw)mask|=approachYawUnstable;
                            if(!plan.Input.Gas)mask|=approachNoGas;
                        }
                        // Direction and danger are phase-dependent, not extra Approach
                        // prerequisites; stable slip/yaw already excludes danger.
                        Require(((int)policy.LastBlockers&(255|1024))==envelope,"Approach envelope independent parity");
                        bool eligible=mask==0,entered=policy.State==SpatialDriftEntry.Phase.Prepare;
                        Require(eligible==entered,"Approach gate predicts preparation transition");
                        approachTicks++;if(eligible){approachEligible++;if(approachFirstEligible==0)approachFirstEligible=k+1;}
                        if(entered)approachEntered++;
                        for(int reason=0;reason<approachReasons.Length;reason++)if((mask&approachReasons[reason])!=0)approachCounts[reason]++;
                        approachHistogram.TryGetValue(mask,out int maskCount);approachHistogram[mask]=maskCount+1;
                        approachCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{mask},{(int)policy.LastBlockers},{eligible},{entered},{forward:R},{plan.TargetSpeed:R},{entryCurvature:R},{slip:R},{yaw:R},{plan.Input.ThrottlePedal:R},{plan.Input.BrakePedal:R},{plan.Input.Reverse},{plan.GateRecovery},{plan.CrossTrack:R},{courseRunning},{healthy}"));
                        // Keep the entry policy and its eligibility audit unchanged. Only
                        // alter ordinary steer while still in Approach, before the first
                        // preparation, inside the original envelope and below danger.
                        if(profile>=41&&profile<=51&&!stageSteerStart.HasValue&&policy.State==SpatialDriftEntry.Phase.Approach&&
                            envelope==0&&(mask&(approachSlipUnstable|approachYawUnstable))!=0&&Math.Abs(slip)<35&&Math.Abs(yaw)<1.5)
                        {
                            Require(!input.Brake&&!input.Reverse&&!input.ParkingBrake&&input.Steer==plan.Input.Steer,"Approach stabilization baseline interlocks");
                            stabilizeEligible++;
                            float baseline=input.Steer;
                            float recovery=RefinedDrivingHandling.RecoverySteer(forward,side,yaw,rearGrip);
                            if(profile>=44)
                            {
                                float steer=(float)Math.Max(-1,Math.Min(1,baseline+Math.Max(-.45,Math.Min(.45,(double)recovery-baseline))));
                                var stabilized=new RefinedSpatialDrivingSession.Input(input.ThrottlePedal,input.ReversePedal,input.BrakePedal,steer);
                                double delta=Math.Abs((double)stabilized.Steer-baseline);
                                Require(delta<=.4500001&&Math.Abs(stabilized.Steer-recovery)<=Math.Abs(baseline-recovery)+1e-7&&
                                    stabilized.ThrottlePedal==input.ThrottlePedal&&stabilized.ReversePedal==input.ReversePedal&&
                                    stabilized.BrakePedal==input.BrakePedal&&!stabilized.ParkingBrake,"Approach steering-only bounded recovery blend");
                                if(delta>1e-5)stabilizeChanged++;
                                stabilizeMaxDelta=Math.Max(stabilizeMaxDelta,delta);input=stabilized;
                            }
                            if(profile>=44)
                            {
                                throttleEligible++;
                                float baselineGas=input.ThrottlePedal;
                                // Keep the original steering intervention, but coast on
                                // unstable pre-entry ticks instead of adding drive torque.
                                // No service brake, no parking, no change to the plan or gate.
                                if(profile>=47)
                                {
                                    var coast=new RefinedSpatialDrivingSession.Input(0,input.ReversePedal,input.BrakePedal,input.Steer);
                                    Require(coast.ThrottlePedal==0&&coast.Steer==input.Steer&&coast.ReversePedal==input.ReversePedal&&
                                        coast.BrakePedal==input.BrakePedal&&!coast.ParkingBrake,"Approach coast preserves other controls");
                                    if(baselineGas>0){throttleCutTicks++;throttleReduction+=baselineGas;}
                                    input=coast;
                                }
                                if(brakeFocus&&forward>7.5&&session.ForwardSpeed>7.5f&&session.ForwardSpeed<=12f)
                                {
                                    approachBrakeEligible++;
                                    if(profile>=50)
                                    {
                                        float pedal=(float)Math.Min(.15,.2*(Math.Min(forward,session.ForwardSpeed)-7.5));
                                        var slowed=new RefinedSpatialDrivingSession.Input(0,0,pedal,input.Steer);
                                        Require(pedal>0&&pedal<=.15f&&!input.Gas&&!input.Brake&&!input.Reverse&&!input.ParkingBrake&&
                                            !slowed.Gas&&!slowed.Reverse&&!slowed.ParkingBrake&&slowed.Steer==input.Steer&&
                                            policy.State==SpatialDriftEntry.Phase.Approach&&!stageSteerStart.HasValue,
                                            "Guarded approach service brake isolation");
                                        approachBrakeTick=true;approachBrakeTicks++;approachBrakePeak=Math.Max(approachBrakePeak,pedal);input=slowed;
                                    }
                                }
                                if(profile<=49)throttleTicksCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{mask},{forward:R},{slip:R},{yaw:R},{baselineGas:R},{input.ThrottlePedal:R},{input.Steer:R},{input.BrakePedal:R}"));
                            }
                            if(profile<=46)stabilizeTicksCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{mask},{forward:R},{slip:R},{yaw:R},{baseline:R},{recovery:R},{input.Steer:R},{input.ThrottlePedal:R},{input.BrakePedal:R}"));
                        }
                    }
                    Require((rig.Momentum()-before).sqrMagnitude==0&&driver.Progress==progress&&
                        input.ThrottlePedal>=0&&input.ThrottlePedal<=1&&input.BrakePedal>=0&&input.BrakePedal<=1&&
                        input.Steer>=-1&&input.Steer<=1&&!input.Reverse&&!(input.Gas&&input.Brake),"Tuned input bounds");
                    if(policy.Attempts>priorAttempts)
                    {
                        attemptHadParking=false;
                        if(!preparationInitiate.HasValue)preparationInitiate=(k+1,forward,side,yaw,-entryTurn*Math.Atan2(side,Math.Max(.001,forward))*180/Math.PI);
                    }
                    if(preparationWindow.Count>0&&policy.State!=SpatialDriftEntry.Phase.Prepare)preparationWindowClosed=true;
                    if(profile>=32)
                    {
                        if(policy.State==SpatialDriftEntry.Phase.Prepare)
                        {
                            if(!stageSteerStart.HasValue)stageSteerStart=(k+1,forward,side,yaw,session.Steering,heading,v);
                            double expectedStageSteer=Math.Max(-1,Math.Min(1,plan.Input.Steer+entryTurn*tuning.TurnBias));
                            Require(Math.Abs(input.Steer-expectedStageSteer)<1e-7&&!input.ParkingBrake&&!input.Brake,"Stage steer preparation command isolation");
                            if(input.Steer!=plan.Input.Steer)stagePrepareCommands++;
                        }
                        if(input.ParkingBrake)
                        {
                            double expectedStageSteer=Math.Max(-1,Math.Min(1,plan.Input.Steer+entryTurn*tuning.PulseTurnBias));
                            Require(Math.Abs(input.Steer-expectedStageSteer)<1e-7&&!input.Gas&&!input.Brake&&forward>=SpatialDriftEntry.EntryMinimumSpeed,"Stage steer parking command isolation");
                            if(input.Steer!=plan.Input.Steer)stagePulseCommands++;
                        }
                    }
                    if(input.ParkingBrake)
                    {
                        if(!attemptHadParking){pulseStarts++;attemptHadParking=true;}
                        parked++;streak++;
                        Require(!input.Gas&&!input.Brake&&streak*dt<=tuning.PulseSeconds+1e-7&&
                            policy.State==SpatialDriftEntry.Phase.Initiate,"Tuned actual pulse budget");
                    }
                    else streak=0;
                    if(firstWindow.Count>0&&policy.State!=SpatialDriftEntry.Phase.Observe)
                    {
                        if(rollingDurationFocus&&!firstWindowClosed){rollingDurationExit=policy.State.ToString();rollingDurationBlockers=(int)policy.LastBlockers;rollingDurationExitForward=forward;}
                        firstWindowClosed=true;
                    }
                    if(policy.State==SpatialDriftEntry.Phase.Observe)
                    {
                        observed++;
                        if(!firstObserve.HasValue)
                        {
                            firstObserve=(k+1,forward,side,yaw,plan.Input.Steer,parked);
                            preparationObserveOutward=-entryTurn*Math.Atan2(side,Math.Max(.001,forward))*180/Math.PI;
                        }
                        if(priorPhase!=SpatialDriftEntry.Phase.Observe&&!attemptHadParking)zeroPulse++;
                    }
                    if(policy.LastProactiveRelease)
                    {
                        Require(profile>=6&&policy.State==SpatialDriftEntry.Phase.Observe&&!input.ParkingBrake&&!input.Brake&&
                            policy.LastBlockers==SpatialDriftEntry.Blocker.None&&forward>=SpatialDriftEntry.EntryMinimumSpeed&&
                            forward<=tuning.ProactiveReleaseSpeed,"Actual proactive release guard");
                        proactive++;proactiveReleases++;
                    }
                    if(priorPhase==SpatialDriftEntry.Phase.Initiate&&policy.State==SpatialDriftEntry.Phase.Observe&&
                        (policy.LastBlockers&SpatialDriftEntry.Blocker.LowSpeed)!=0)
                    {
                        Require(profile>=3&&!input.ParkingBrake&&forward>=5.5&&forward<6,"Only experimental low-speed release");
                        lowSpeedReleases++;
                    }
                    double bodyYawStart=rig.BodyOrbitalYaw(center),hubYawStart=rig.HubOrbitalYaw(center);
                    float priorSteering=session.Steering,steeringSpeed=session.ForwardSpeed;
                    float steeringTarget=input.Steer*RefinedDrivingHandling.SteeringLimit(steeringSpeed);
                    if((shortThrottleFocus||shortRateFocus)&&policy.State==SpatialDriftEntry.Phase.Observe&&!shortThrottleFirst.HasValue)
                    {
                        shortThrottleFirst=(k+1,forward,side,yaw,priorSteering,plan.Input.Steer,input.Steer,plan.Input.ThrottlePedal,steeringSpeed,heading,v,parked);
                        shortThrottleFirstApplied=input.ThrottlePedal;
                    }
                    bool useResearchRate=profile>=19&&policy.State==SpatialDriftEntry.Phase.Observe&&input.Gas&&
                        !input.Brake&&!input.Reverse&&!input.ParkingBrake&&healthy&&session.DriftModeActive&&steeringSpeed>=5.5f&&steeringSpeed<=12f;
                    bool usePreparationRate=profile>=37&&policy.State==SpatialDriftEntry.Phase.Prepare&&input.Gas&&
                        !input.Brake&&!input.Reverse&&!input.ParkingBrake&&healthy&&session.DriftModeActive&&steeringSpeed>=6f&&steeringSpeed<=12f&&forward>=SpatialDriftEntry.EntryMinimumSpeed;
                    float appliedResearchRate=usePreparationRate?preparationRate:observationRate;
                    float steeringRate=Math.Abs(input.Steer)<.001f?150f:usePreparationRate||useResearchRate?appliedResearchRate:100f;
                    if(policy.State==SpatialDriftEntry.Phase.Observe&&!rateFirst.HasValue)rateFirst=(k+1,priorSteering,input.Steer,steeringSpeed,input.ThrottlePedal);
                    float steeringDelta=steeringTarget-priorSteering,steeringBudget=steeringRate*dt;
                    bool rateLimited=Math.Abs(steeringDelta)>steeringBudget;
                    float expectedSteering=priorSteering+Math.Max(-steeringBudget,Math.Min(steeringBudget,steeringDelta));
                    bool rollingPulseTick=rollingPulseFocus&&input.ParkingBrake&&!firstObserve.HasValue;
                    if(rollingPulseTick&&!rollingPulseStart.HasValue)rollingPulseStart=(k+1,forward,side,yaw,priorSteering,heading,v);
                    var t=(useResearchRate||usePreparationRate)?session.StepWithResearchSteeringRate(input,appliedResearchRate):session.Step(input);
                    float actualSteering=session.Steering;
                    if(shortRateFocus&&policy.State==SpatialDriftEntry.Phase.Observe&&!firstWindowClosed)
                    {
                        Require(!input.ParkingBrake&&!input.Brake&&!input.Reverse&&!usePreparationRate,"Short pulse observation rate interlocks");
                        if(useResearchRate)
                        {
                            shortRateEligible++;
                            float referenceAngle=RefinedDrivingHandling.SteeringStep(priorSteering,input.Steer,steeringSpeed,dt,200f);
                            double delta=Math.Abs(actualSteering-referenceAngle);
                            if(delta>1e-5)shortRateEffective++;
                            shortRateMaxDelta=Math.Max(shortRateMaxDelta,delta);
                        }
                    }
                    if(rollingPrepareFocus&&policy.State==SpatialDriftEntry.Phase.Prepare&&!preparationWindowClosed)
                    {
                        Require(!input.Brake&&!input.Reverse&&!input.ParkingBrake&&!useResearchRate,"Rolling preparation actuator interlocks");
                        float ordinary=RefinedDrivingHandling.SteeringStep(priorSteering,plan.Input.Steer,steeringSpeed,dt,usePreparationRate?preparationRate:100f);
                        double delta=Math.Abs(actualSteering-ordinary);
                        rollingPrepareTicks++;
                        if(input.Steer!=plan.Input.Steer)rollingPrepareChanged++;
                        if(delta>1e-5)rollingPrepareAngles++;
                        rollingPrepareMaxDelta=Math.Max(rollingPrepareMaxDelta,delta);
                    }
                    if(rollingPulseTick)
                    {
                        Require(!useResearchRate&&!usePreparationRate&&!input.Gas&&!input.Brake,"Rolling parking pulse actuator isolation");
                        rollingPulseTicks++;
                        float ordinary=RefinedDrivingHandling.SteeringStep(priorSteering,plan.Input.Steer,steeringSpeed,dt);
                        double delta=Math.Abs(actualSteering-ordinary);
                        if(input.Steer!=plan.Input.Steer)rollingPulseChanged++;
                        if(delta>1e-5)rollingPulseAngles++;
                        rollingPulseMaxDelta=Math.Max(rollingPulseMaxDelta,delta);
                    }
                    if(approachBrakeTick)
                    {
                        Require(!useResearchRate&&!usePreparationRate&&t.BrakeLoss>=0&&!double.IsInfinity(t.BrakeLoss),"Approach brake physical tick accounting");
                        approachBrakeLoss+=t.BrakeLoss;
                        approachBrakeTicksCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{forward:R},{steeringSpeed:R},{input.Steer:R},{input.ThrottlePedal:R},{input.BrakePedal:R},{t.BrakeLoss:R}"));
                    }
                    if(useResearchRate)
                    {
                        overrideTicks++;rateOverrideTicks++;
                        float legacyAngle=RefinedDrivingHandling.SteeringStep(priorSteering,input.Steer,steeringSpeed,dt);
                        if(actualSteering!=legacyAngle){changedAngleTicks++;rateChangedAngleTicks++;}
                    }
                    double leftSteer=session.LastWheelSteerCommandDegrees(RefinedSuspensionSupport.Corner.FrontLeft),
                        rightSteer=session.LastWheelSteerCommandDegrees(RefinedSuspensionSupport.Corner.FrontRight),
                        rearLeftSteer=session.LastWheelSteerCommandDegrees(RefinedSuspensionSupport.Corner.RearLeft),
                        rearRightSteer=session.LastWheelSteerCommandDegrees(RefinedSuspensionSupport.Corner.RearRight);
                    Require(Math.Abs(actualSteering-expectedSteering)<1e-5&&
                        Math.Abs(actualSteering-priorSteering)<=steeringBudget+1e-5&&
                        Math.Abs(actualSteering)<=RefinedDrivingHandling.MaximumSteering+1e-5&&
                        leftSteer==actualSteering&&rightSteer==actualSteering&&rearLeftSteer==0&&rearRightSteer==0,
                        "Steering slew and final tire command parity");
                    actuatorAuditTicks++;
                    if(profile>=36&&policy.State==SpatialDriftEntry.Phase.Prepare)
                    {
                        float ordinaryAngle=RefinedDrivingHandling.SteeringStep(priorSteering,input.Steer,steeringSpeed,dt);
                        double delta=Math.Abs(actualSteering-ordinaryAngle);
                        Require(!useResearchRate&&(usePreparationRate||delta<=1e-5),"Preparation rate isolation and fallback parity");
                        prepRateTicks++;if(rateLimited)prepRateLimited++;
                        prepRateError+=Math.Abs(steeringTarget-actualSteering);prepRateMaxDelta=Math.Max(prepRateMaxDelta,delta);
                        if(usePreparationRate){prepRateOverrides++;if(delta>1e-5)prepRateChanged++;}
                    }
                    if(profile>=32&&profile<=36&&(policy.State==SpatialDriftEntry.Phase.Prepare||input.ParkingBrake))
                    {
                        int stage=input.ParkingBrake?1:0;
                        // Local counterfactual only: evaluate the ordinary course request
                        // at exactly the same prior actuator angle and speed. No second
                        // physical step, no claim of a matched trajectory after divergence.
                        float baselineTarget=plan.Input.Steer*RefinedDrivingHandling.SteeringLimit(steeringSpeed);
                        float baselineAngle=RefinedDrivingHandling.SteeringStep(priorSteering,plan.Input.Steer,steeringSpeed,dt);
                        double angleDelta=Math.Abs(actualSteering-baselineAngle);
                        double targetError=Math.Abs(steeringTarget-actualSteering);
                        bool changed=input.Steer!=plan.Input.Steer;
                        bool masked=changed&&angleDelta<=1e-5;
                        bool effective=changed&&!masked;
                        Require(!useResearchRate&&!float.IsNaN(baselineAngle)&&!float.IsInfinity(baselineAngle)&&
                            (!changed?angleDelta<=1e-5:true),"Entry actuator same-state baseline parity");
                        entryRows[stage]++;entryActuatorRows++;
                        if(rateLimited)entryLimited[stage]++;
                        if(changed){entryChanged[stage]++;entryActuatorChanged++;}
                        if(masked){entryMasked[stage]++;entryActuatorMasked++;}
                        if(effective){entryEffective[stage]++;entryActuatorEffective++;}
                        entryError[stage]+=targetError;entryMaxError[stage]=Math.Max(entryMaxError[stage],targetError);
                        entryMaxDelta[stage]=Math.Max(entryMaxDelta[stage],angleDelta);
                        entryActuatorCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{policy.State},{plan.Input.Steer:R},{input.Steer:R},{steeringSpeed:R},{priorSteering:R},{baselineTarget:R},{steeringTarget:R},{baselineAngle:R},{actualSteering:R},{steeringRate:R},{rateLimited},{changed},{masked},{effective},{targetError:R}"));
                    }
                    if(policy.State==SpatialDriftEntry.Phase.Observe)
                    {
                        double targetError=Math.Abs(steeringTarget-actualSteering);
                        steeringErrorSum+=targetError;steeringErrorMax=Math.Max(steeringErrorMax,targetError);
                        if(rateLimited){steeringLimited++;actuatorLimitedTicks++;}
                        if(profile==15||profile>=17)
                            actuatorCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{policy.State},{input.Steer:R},{steeringSpeed:R},{priorSteering:R},{steeringTarget:R},{actualSteering:R},{steeringRate:R},{rateLimited},{leftSteer:R},{rightSteer:R},{rearLeftSteer:R},{rearRightSteer:R}"));
                        if(profile==17)steeringReference.Add(k+1,(priorSteering,input.Steer,actualSteering,steeringSpeed,side,yaw,input.ThrottlePedal));
                        if(profile==18&&steeringReference.TryGetValue(k+1,out var steeringSample)&&
                            steeringSample.Prior==priorSteering&&steeringSample.Speed==steeringSpeed&&steeringSample.Side==side&&steeringSample.Yaw==yaw&&steeringSample.Gas==input.ThrottlePedal)
                        {
                            steeringMatched++;actuatorMatchedTicks++;
                            if(steeringSample.Request!=input.Steer)
                            {
                                steeringRequestDiff++;
                                if(steeringSample.Actual==actualSteering){steeringMasked++;actuatorMaskedTicks++;}
                                else {steeringDiverged++;actuatorDivergedTicks++;}
                            }
                        }
                    }
                    double frontStrutYaw=0,frontGuideYaw=0,rearStrutYaw=0,rearGuideYaw=0,hubReactionYaw=0;
                    var strutBody=Vector3.zero;var guideBody=Vector3.zero;var hubReaction=Vector3.zero;
                    var frontBodyTransfer=Vector3.zero;var rearBodyTransfer=Vector3.zero;
                    for(int w=0;w<4;w++)
                    {
                        var q=rig.LastTransferYaw((RefinedSuspensionSupport.Corner)w);
                        strutBody+=q.StrutBody;guideBody+=q.GuideBody;hubReaction+=q.Hub;
                        hubReactionYaw+=q.HubYaw;
                        if(w<2){frontStrutYaw+=q.StrutYaw;frontGuideYaw+=q.GuideYaw;frontBodyTransfer+=q.Body;}
                        else {rearStrutYaw+=q.StrutYaw;rearGuideYaw+=q.GuideYaw;rearBodyTransfer+=q.Body;}
                    }
                    double transferBodyYaw=frontStrutYaw+frontGuideYaw+rearStrutYaw+rearGuideYaw;
                    double reactionYawResidual=transferBodyYaw+hubReactionYaw;
                    double reactionImpulseResidual=(strutBody+guideBody+hubReaction).magnitude;
                    double bodyYawDelta=rig.BodyOrbitalYaw(center)-bodyYawStart,hubYawDelta=rig.HubOrbitalYaw(center)-hubYawStart;
                    Require((strutBody-t.SpringImpulse).magnitude<1e-3&&
                        (guideBody-t.GuideImpulseOnBody).magnitude<1e-3&&reactionImpulseResidual<1e-3&&
                        Math.Abs(reactionYawResidual)<.01&&
                        (frontBodyTransfer+rearBodyTransfer-strutBody-guideBody).magnitude<1e-3&&
                        !double.IsNaN(bodyYawDelta)&&!double.IsInfinity(bodyYawDelta)&&
                        !double.IsNaN(hubYawDelta)&&!double.IsInfinity(hubYawDelta),"Suspension reaction ledger and finite orbital response");
                    var bodyHeading=rig.LastTireYawHeading;var bodyRight=Vector3.Cross(Vector3.up,bodyHeading);
                    var frontImpulse=Vector3.zero;var rearImpulse=Vector3.zero;
                    double frontLongYaw=0,frontLatYaw=0,rearLongYaw=0,rearLatYaw=0,frontLoad=0,rearLoad=0;
                    Require((rig.LastTireYawOrigin-center).magnitude<1e-5f&&
                        (bodyHeading-heading).magnitude<1e-5f,"Fixed pre-tick yaw frame");
                    for(int w=0;w<4;w++)
                    {
                        var q=rig.LastTireYaw((RefinedSuspensionSupport.Corner)w);
                        Require(q.Slices==RefinedUnsprungSuspension.CouplingSlices&&q.LoadImpulse>=0&&
                            !double.IsNaN(q.Yaw)&&!double.IsInfinity(q.Yaw),"Full-tick yaw samples");
                        if(w<2){frontImpulse+=q.Impulse;frontLongYaw+=q.LongitudinalYaw;frontLatYaw+=q.LateralYaw;frontLoad+=q.LoadImpulse/dt;}
                        else {rearImpulse+=q.Impulse;rearLongYaw+=q.LongitudinalYaw;rearLatYaw+=q.LateralYaw;rearLoad+=q.LoadImpulse/dt;}
                    }
                    double tireImpulseResidual=(frontImpulse+rearImpulse-t.TireImpulse).magnitude;
                    Require(tireImpulseResidual<1e-3&&Math.Abs(frontLoad-t.MeanLoads.Front)<.02&&
                        Math.Abs(rearLoad-t.MeanLoads.Rear)<.02,"Traction ledger matches tick impulse and normal loads");
                    for(int w=0;w<4;w++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)w;var sample=rig.LastTireSlice(c);
                        Require(sample.Sampled&&sample.Dt>0&&sample.Dt<=dt&&sample.Load>=0&&sample.Surface>=0&&
                            sample.Grip>=0&&sample.Grip<=1&&sample.Radius>0&&sample.ParkingLoss>=0&&
                            sample.ParkingLoss<=rig.LastMechanicalParkingLossAt(c)+1e-8&&
                            (w>=2||sample.ParkingLoss==0)&&
                            !double.IsNaN(sample.LongitudinalSlipSpeed)&&!double.IsInfinity(sample.LongitudinalSlipSpeed)&&
                            !double.IsNaN(sample.Lateral)&&!double.IsInfinity(sample.Lateral)&&
                            !double.IsNaN(sample.LongitudinalImpulse)&&!double.IsInfinity(sample.LongitudinalImpulse)&&
                            !double.IsNaN(sample.LateralImpulse)&&!double.IsInfinity(sample.LateralImpulse),"Actual contact slice diagnostics");
                        wheels.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{policy.State},{(int)policy.LastBlockers},{c},{sample.Attached},{sample.FrameValid},{sample.Dt:R},{sample.Load:R},{sample.Surface:R},{sample.Grip:R},{sample.Radius:R},{sample.Forward:R},{sample.Lateral:R},{sample.DrivenSpin:R},{sample.FinalSpin:R},{rig.AngularSpeed(c):R},{sample.LongitudinalSlipSpeed:R},{sample.LongitudinalImpulse:R},{sample.LateralImpulse:R},{sample.ParkingLoss:R},{rig.LastMechanicalParkingLossAt(c):R}"));
                        wheelSamples++;
                    }
                    bool postHealthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(session.Center+offset);
                    driver.Sample(session.Center+offset,dt,postHealthy);
                    var currentHeading=session.Heading;var currentV=rig.Solver.Momentum()/rig.SprungMass;
                    if((profile==25||profile>=27)&&policy.State==SpatialDriftEntry.Phase.Prepare&&!preparationWindowClosed)
                        preparationWindow.Add((k+1,forward,side,yaw,input.Steer,input.ThrottlePedal,currentHeading,currentV));
                    double distance=track.CourseDistance(session.Center+offset);
                    metrics.Sample(dt,true,Vector3.Dot(currentV,currentHeading),Vector3.Dot(currentV,Vector3.Cross(Vector3.up,currentHeading)),distance,postHealthy);
                    double residual=(rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                    double heat=0;for(int w=0;w<4;w++)heat+=rig.LastBrakeThermal((RefinedSuspensionSupport.Corner)w).Input;
                    double park=rig.LastMechanicalParkingLoss;parkingLoss+=park;sum+=distance;
                    if((pulseBudgetFocus||shortThrottleFocus||shortRateFocus)&&input.ParkingBrake&&!firstObserve.HasValue)
                    {
                        Require(!input.Gas&&!input.Brake&&!useResearchRate&&!usePreparationRate,"Pulse duration parking interlocks");
                        pulseBudgetWindow.Add((k+1,input.Steer,priorSteering,actualSteering,forward,side,yaw,currentHeading,currentV,park));
                        pulseBudgetLoss+=park;
                    }
                    loss+=rig.LastLsdCondition.Input;cooled+=rig.LastLsdCondition.Cooled;
                    Require(!double.IsNaN(residual)&&residual<.2&&!double.IsNaN(distance)&&!double.IsInfinity(distance)&&
                        t.MaxAngularResidual<1e-6&&t.MaxDifferentialResidual<1e-6&&t.DifferentialLoss>=0&&
                        rig.LastLsdCondition.Input==t.DifferentialLoss&&Math.Abs(rig.LsdCondition.Heat-loss+cooled)<1e-5&&
                        park>=0&&park<=t.BrakeLoss+1e-8&&(input.ParkingBrake||park==0)&&Math.Abs(heat-t.BrakeLoss)<1e-5&&
                        driver.Progress>=progress&&driver.Progress<=driver.Length,"Tuned mechanical and thermal ledger");
                    csv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{policy.State},{forward:R},{Math.Atan2(side,forward)*180/Math.PI:R},{yaw:R},{input.Steer:R},{input.ThrottlePedal:R},{(input.ParkingBrake?1:0)},{park:R},{driver.Progress:R},{(metrics.LastQualified?1:0)},{(int)policy.LastBlockers}"));
                    double yawBefore=yaw;
                    yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(priorHeading,currentHeading),Vector3.up),Vector3.Dot(priorHeading,currentHeading))/dt;
                    yawCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{policy.State},{Vector3.Dot(frontImpulse,bodyRight):R},{Vector3.Dot(rearImpulse,bodyRight):R},{Vector3.Dot(frontImpulse,bodyHeading):R},{Vector3.Dot(rearImpulse,bodyHeading):R},{frontLongYaw:R},{frontLatYaw:R},{rearLongYaw:R},{rearLatYaw:R},{frontLoad:R},{rearLoad:R},{frontLongYaw+frontLatYaw+rearLongYaw+rearLatYaw:R},{yawBefore:R},{yaw:R},{tireImpulseResidual:R}"));
                    double tractionYaw=frontLongYaw+frontLatYaw+rearLongYaw+rearLatYaw;
                    int turn=entryTurn;
                    double outward=-turn*Math.Atan2(side,Math.Max(.001,forward))*180/Math.PI;
                    if(policy.State==SpatialDriftEntry.Phase.Observe)
                    {
                        Require(!input.ParkingBrake&&!input.Brake&&input.ThrottlePedal<=plan.Input.ThrottlePedal+1e-7&&
                            Math.Abs(input.Steer)<=1&&Math.Abs(policy.LastObserveSteerCorrection)<=tuning.ObserveCorrectionCap+1e-7&&
                            Math.Abs(policy.LastObserveSteerCorrection)<=SpatialDriftEntry.MaximumExperimentalObserveSteerCorrection+1e-7&&
                            (profile>=17||Math.Abs(policy.LastObserveSteerCorrection)<=SpatialDriftEntry.MaximumObserveSteerCorrection+1e-7),
                            "Release control keeps actuator interlocks and the profile-specific correction cap");
                        double postForward=Vector3.Dot(currentV,currentHeading),postSide=Vector3.Dot(currentV,Vector3.Cross(Vector3.up,currentHeading));
                        double postOutward=-turn*Math.Atan2(postSide,Math.Max(.001,postForward))*180/Math.PI;
                        Require(turn!=0&&!double.IsNaN(postOutward)&&!double.IsInfinity(postOutward),"Finite matched post-step slip");
                        if(shortThrottleFocus&&!firstWindowClosed)
                        {
                            float baseline=plan.Input.ThrottlePedal;
                            Require(Math.Abs(input.ThrottlePedal-baseline*(float)tuning.ObserveThrottleScale)<1e-7&&!input.Reverse,"Short pulse exact observation pedal and interlocks");
                            if(baseline>0)shortThrottlePositive++;
                            if(input.ThrottlePedal>baseline*.35f+1e-7)shortThrottleHigher++;
                            shortThrottleSum+=input.ThrottlePedal;
                        }
                        if(rollingObserveFocus&&!firstWindowClosed)
                        {
                            Require(Math.Abs(input.ThrottlePedal-plan.Input.ThrottlePedal*(float)tuning.ObserveThrottleScale)<1e-7,"Rolling observation exact pedal scale");
                            rollingObserveGasSum+=input.ThrottlePedal;
                            if(input.ThrottlePedal!=plan.Input.ThrottlePedal)rollingObserveChangedTicks++;
                        }
                        postOutwardSum+=postOutward;
                        if(profile>=11&&!firstWindowClosed)
                        {
                            firstWindow.Add((k+1,forward,side,yawBefore,input.Steer,input.ThrottlePedal,postForward,postSide,yaw,outward,postOutward));
                            // The recorded slip uses a positive-forward floor.
                            // Exclude any tick where that floor changes the
                            // geometric definition rather than force closure.
                            if(forward>.001&&postForward>.001)
                            {
                                double motionBody=turn*MotionHeadingDelta(heading,currentHeading);
                                double motionTravel=-turn*MotionHeadingDelta(v,currentV);
                                double motionChange=postOutward-outward;
                                double motionResidual=MotionWrap(motionChange-motionBody-motionTravel);
                                Require(!double.IsNaN(motionResidual)&&!double.IsInfinity(motionResidual)&&
                                    Math.Abs(motionResidual)<.001,"Horizontal signed slip change closure");
                                motionWindow.Add((k+1,motionBody,motionTravel,motionChange,motionResidual,postOutward));
                                motionAuditTicks++;maxMotionClosure=Math.Max(maxMotionClosure,Math.Abs(motionResidual));
                                double travelDot=(double)v.x*currentV.x+(double)v.z*currentV.z;
                                if(travelDot>0)
                                {
                                    var attributed=TravelAttribution(v,currentV,frontBodyTransfer,rearBodyTransfer,rig.SprungMass,turn);
                                    double travelResidual=attributed.Front+attributed.Rear+attributed.Other-motionTravel;
                                    double horizontalSpeed=Math.Sqrt((double)v.x*v.x+(double)v.z*v.z);
                                    // External tire lateral impulse is reported separately;
                                    // it acts first on the hubs, not directly on sprung mass.
                                    double signedFrontTire=turn*((double)v.z*frontImpulse.x-(double)v.x*frontImpulse.z)/horizontalSpeed;
                                    double signedRearTire=turn*((double)v.z*rearImpulse.x-(double)v.x*rearImpulse.z)/horizontalSpeed;
                                    Require(!double.IsNaN(travelResidual)&&!double.IsInfinity(attributed.OtherImpulse)&&
                                        Math.Abs(travelResidual)<1e-8&&Math.Abs(attributed.Residual)<1e-8,"Travel impulse attribution closure");
                                    travelWindow.Add((k+1,attributed.Front,attributed.Rear,attributed.Other,motionTravel,travelResidual,attributed.OtherImpulse,signedFrontTire,signedRearTire));
                                    travelAuditedTicks++;travelMaxClosure=Math.Max(travelMaxClosure,Math.Abs(travelResidual));
                                    travelMaxOtherImpulse=Math.Max(travelMaxOtherImpulse,attributed.OtherImpulse);
                                    travelCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{attributed.Front:R},{attributed.Rear:R},{attributed.Other:R},{motionTravel:R},{travelResidual:R},{attributed.OtherImpulse:R},{signedFrontTire:R},{signedRearTire:R}"));
                                }
                                else {travelWindowExcluded++;travelExcludedTicks++;}
                                motionCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{turn},{forward:R},{postForward:R},{outward:R},{postOutward:R},{motionBody:R},{motionTravel:R},{motionChange:R},{motionResidual:R},{actualSteering:R},{tractionYaw:R}"));
                            }
                            else {motionWindowExcluded++;motionExcludedTicks++;travelWindowExcluded++;travelExcludedTicks++;}
                            if(profile>=23)
                            {
                                Require(policy.LastObserveEffectiveGain==1.2||policy.LastObserveEffectiveGain==1.6,"Actual late gain bound");
                                if(policy.LastObserveEffectiveGain==1.2){Require(gainBoostedTicks==0,"Gain switch cannot revert in first window");gainPrefixCount++;}
                                else {gainBoostedTicks++;if(policy.LastObserveCapLimited)gainBoostedSaturatedTicks++;}
                            }
                            if(rollingTaperFocus)
                            {
                                double factor=policy.LastObserveTaperFactor;
                                Require(factor>=0&&factor<=rollingTaperPrevious+1e-12,"Rolling taper bounded monotonic fade");
                                rollingTaperPrevious=factor;
                                if(factor==1){Require(rollingTaperReducedTicks==0,"Rolling taper prefix cannot resume");rollingTaperFull++;}
                                else rollingTaperReducedTicks++;
                            }
                            if(profile==21||profile==22)
                            {
                                Require(policy.LastObserveTaperFactor>=0&&policy.LastObserveTaperFactor<=1,"Actual taper factor bound");
                                if(policy.LastObserveTaperFactor==1)
                                {
                                    Require(taperedTicks==0,"Taper cannot return to full strength in first window");
                                    taperPrefixCount++;
                                }
                                else taperedTicks++;
                            }
                        }
                        signedCorrectionSum+=turn*policy.LastObserveSteerCorrection;
                        double rawAbs=Math.Abs(policy.LastObserveRawCorrection),cappedAbs=Math.Abs(policy.LastObserveCappedCorrection),appliedAbs=Math.Abs(policy.LastObserveSteerCorrection);
                        Require(!double.IsNaN(rawAbs)&&!double.IsInfinity(rawAbs)&&cappedAbs<=tuning.ObserveCorrectionCap+1e-7&&
                            appliedAbs<=cappedAbs+1e-7&&policy.LastObserveCapLimited==(rawAbs>tuning.ObserveCorrectionCap),"Actual observation cap ledger");
                        rawAbsSum+=rawAbs;cappedAbsSum+=cappedAbs;appliedAbsSum+=appliedAbs;peakRaw=Math.Max(peakRaw,rawAbs);
                        if(policy.LastObserveCapLimited)saturatedTicks++;
                        if(profile==17||profile==18)experimentalCapTicks++;
                        if(profile==11||profile==13)Require(policy.LastObserveSteerCorrection==0,"Disabled observation correction identity");
                        if((profile==12||profile==14)&&Math.Abs(policy.LastObserveSteerCorrection)>1e-6)reverseCorrectedTicks++;
                        if(profile==15&&Math.Abs(policy.LastObserveSteerCorrection)>1e-6)slipOnlyTicks++;
                        if(profile==16&&Math.Abs(policy.LastObserveSteerCorrection)>1e-6)yawOnlyTicks++;
                        outwardSum+=outward;outwardPeak=Math.Max(outwardPeak,outward);observeYaw+=turn*tractionYaw;observeForward+=forward;
                        if(profile>=4)enhancedObserveTicks++;
                        if(Math.Abs(policy.LastObserveSteerCorrection)>1e-6){corrected++;correctedObserveTicks++;}
                        releaseCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{policy.State},{turn},{forward:R},{outward:R},{yawBefore:R},{plan.Input.Steer:R},{input.Steer:R},{policy.LastObserveSteerCorrection:R},{plan.Input.ThrottlePedal:R},{input.ThrottlePedal:R},{(input.ParkingBrake?1:0)},{tractionYaw:R}"));
                    }
                    var audit=rig.LastOrbitalYawAudit;
                    Require(audit.Captured&&audit.Eligible&&Math.Abs(audit.BodyDelta-bodyYawDelta)<1e-8&&
                        Math.Abs(audit.HubDelta-hubYawDelta)<1e-8&&Math.Abs(audit.Traction-tractionYaw)<1e-8&&
                        Math.Abs(audit.BodyReaction-transferBodyYaw)<1e-8&&Math.Abs(audit.HubReaction-hubReactionYaw)<1e-8,
                        "Independent orbital balance agreement");
                    Require(Math.Abs(audit.Residual)<.25&&Math.Abs(audit.HubResidual)<.01&&
                        Math.Abs(audit.Residual-audit.BodyResidual-audit.HubResidual-audit.ReactionResidual)<1e-8,
                        "Scoped flat orbital yaw residual");
                    peakResidual=Math.Max(peakResidual,Math.Abs(audit.Residual));
                    sumAbsResidual+=Math.Abs(audit.Residual);sumAbsTraction+=Math.Abs(audit.Traction);
                    closureCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{policy.State},{audit.BodyDelta:R},{audit.HubDelta:R},{audit.Traction:R},{audit.BodyResidual:R},{audit.HubResidual:R},{audit.ReactionResidual:R},{audit.Residual:R}"));
                    // Unassigned components are diagnostic only: other impulses,
                    // solver constraints and integration effects are not audited here.
                    transferCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{k+1},{policy.State},{frontStrutYaw:R},{frontGuideYaw:R},{rearStrutYaw:R},{rearGuideYaw:R},{hubReactionYaw:R},{tractionYaw:R},{bodyYawDelta:R},{hubYawDelta:R},{bodyYawDelta-transferBodyYaw:R},{hubYawDelta-hubReactionYaw-tractionYaw:R},{reactionYawResidual:R},{reactionImpulseResidual:R},{yaw:R}"));
                    priorHeading=currentHeading;Require(!double.IsNaN(yaw)&&!double.IsInfinity(yaw),"Finite yaw");
                    count++;ticks++;
                    if(driver.State==SpatialCourseDriver.Status.Complete||driver.State==SpatialCourseDriver.Status.Invalid)break;
                }
                var result=metrics.Drift;
                string outcome=driver.State==SpatialCourseDriver.Status.Complete?"complete":driver.State==SpatialCourseDriver.Status.Invalid?"invalid":"timeout";
                Require(count>0&&result.Ticks==count&&policy.Sustains<=policy.Attempts&&policy.Recoveries<=policy.Attempts,"Tuning accounting");
                summary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.PrepareSeconds:R},{tuning.PulseSeconds:R},{tuning.ObserveSeconds:R},{tuning.TurnBias:R},{outcome},{count},{policy.Attempts},{policy.Sustains},{policy.Recoveries},{parked},{observed},{parkingLoss:R},{result.DriftSeconds:R},{result.PeakSlip:R},{driver.Progress:R},{sum/count:R}"));
                if(profile==0){baseQualified=result.DriftSeconds;baseSlip=result.PeakSlip;baseProgress=driver.Progress;baseParking=parkingLoss;baseSustain=policy.Sustains;}
                else paired.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{policy.Sustains-baseSustain},{result.DriftSeconds-baseQualified:R},{result.PeakSlip-baseSlip:R},{driver.Progress-baseProgress:R},{parkingLoss-baseParking:R}"));
                Require(pulseStarts<=policy.Attempts&&zeroPulse<=policy.Attempts-pulseStarts&&
                    pulseStarts<=parked&&(parked>0)==(pulseStarts>0),"Distinguish attempts, commanded pulses and skipped pulses");
                actualPulseStarts+=pulseStarts;zeroPulseObservations+=zeroPulse;
                string ObserveValue(double value)=>observed>0?value.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"";
                if(profile==10)referenceObserve=firstObserve;
                if(profile==11||profile==12)durationReferences.Add(profile,firstWindow);
                int matchedPrefix=0,extension=0;
                if(profile==13||profile==14)
                {
                    var shorter=durationReferences[profile-2];
                    Require(firstWindow.Count>=shorter.Count,"Longer observation cannot truncate the matched prefix");
                    for(int i=0;i<shorter.Count;i++)Require(firstWindow[i].Equals(shorter[i]),"Exact observation prefix parity");
                    matchedPrefix=shorter.Count;extension=firstWindow.Count-matchedPrefix;
                    durationMatched++;durationPrefixTicks+=matchedPrefix;durationExtendedTicks+=extension;
                }
                if(profile>=11)
                {
                    Require(firstWindow.Count*dt<=tuning.ObserveSeconds+1e-7,"Actual first observation budget");
                    string WindowValue(double value)=>firstWindow.Count>0?value.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"";
                    double first=firstWindow.Count>0?firstWindow[0].Outward:0,last=firstWindow.Count>0?firstWindow[firstWindow.Count-1].PostOutward:0;
                    double peak=double.NegativeInfinity,sumPost=0;
                    foreach(var sample in firstWindow){peak=Math.Max(peak,sample.PostOutward);sumPost+=sample.PostOutward;}
                    double mean=sumPost/Math.Max(1,firstWindow.Count);
                    durationCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ObserveSeconds:R},{tuning.ReverseObserveCorrection},{firstWindow.Count},{matchedPrefix},{extension},{WindowValue(first)},{WindowValue(last)},{WindowValue(peak)},{WindowValue(mean)},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE DURATION | {course} fixture={(rollingApproach?1:0)} profile={profile} budget={tuning.ObserveSeconds:R} reverse={tuning.ReverseObserveCorrection} firstTicks={firstWindow.Count} prefix={matchedPrefix} extension={extension} firstOutward={WindowValue(first)} lastOutward={WindowValue(last)} peakPost={WindowValue(peak)} meanPost={WindowValue(mean)} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                }
                if(profile>=11&&profile<=26)
                {
                    Require(Nullable.Equals(firstObserve,referenceObserve),"Polarity variants have identical first observation pre-state");
                    polarityMatched++;
                    if(firstObserve.HasValue)polarityObserved++;
                    if(profile==15||profile==16){Require(firstObserve.HasValue,"Component comparison reached observation");componentMatched++;}
                    if(profile==17||profile==18){Require(firstObserve.HasValue,"Cap comparison reached observation");capMatched++;}
                    if(profile==18)rateReference=rateFirst;
                    if(profile==19||profile==20){Require(rateFirst.HasValue&&Nullable.Equals(rateFirst,rateReference),"Identical first observation actuator state");rateMatched++;}
                    if(profile>=21)Require(rateFirst.HasValue&&Nullable.Equals(rateFirst,rateReference),"Time-variant matched first actuator state");
                }
                if(profile==15||profile==17||profile==18)
                {
                    Require(steeringLimited<=observed&&steeringMatched<=observed&&steeringRequestDiff==steeringMasked+steeringDiverged&&
                        steeringRequestDiff<=steeringMatched,"Steering comparison accounting");
                    actuatorSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{observed},{steeringLimited},{ObserveValue(steeringErrorSum/Math.Max(1,observed))},{ObserveValue(steeringErrorMax)},{steeringMatched},{steeringRequestDiff},{steeringMasked},{steeringDiverged}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT STEERING ACTUATOR | {course} fixture={(rollingApproach?1:0)} profile={profile} observe={observed} rateLimited={steeringLimited} meanError={ObserveValue(steeringErrorSum/Math.Max(1,observed))} maxError={ObserveValue(steeringErrorMax)} matched={steeringMatched} requestDiff={steeringRequestDiff} masked={steeringMasked} diverged={steeringDiverged}"));
                }
                if(profile>=11)
                {
                    Require(motionWindow.Count+motionWindowExcluded==firstWindow.Count,"First-window motion audit accounting");
                    Require(travelWindow.Count+travelWindowExcluded==firstWindow.Count,"First-window travel impulse accounting");
                    // Only complete windows support the peak split. The
                    // peak tick belongs to the initial segment; later ticks
                    // describe loss or gain after the maximum outward slip.
                    if(firstWindow.Count>0&&motionWindowExcluded==0)
                    {
                        int motionPeakIndex=0;
                        for(int i=1;i<motionWindow.Count;i++)
                            if(motionWindow[i].Post>motionWindow[motionPeakIndex].Post)motionPeakIndex=i;
                        double earlyBody=0,earlyTravel=0,earlyChange=0,lateBody=0,lateTravel=0,lateChange=0,windowClosure=0;
                        for(int i=0;i<motionWindow.Count;i++)
                        {
                            var sample=motionWindow[i];
                            if(i<=motionPeakIndex){earlyBody+=sample.Body;earlyTravel+=sample.Travel;earlyChange+=sample.Change;}
                            else {lateBody+=sample.Body;lateTravel+=sample.Travel;lateChange+=sample.Change;}
                            windowClosure=Math.Max(windowClosure,Math.Abs(sample.Closure));
                        }
                        double peakOutward=motionWindow[motionPeakIndex].Post;
                        Require(Math.Abs(earlyChange-(peakOutward-firstWindow[0].Outward))<.001&&
                            Math.Abs(lateChange-(firstWindow[firstWindow.Count-1].PostOutward-peakOutward))<.001&&
                            Math.Abs(earlyChange-earlyBody-earlyTravel)<.001*motionWindow.Count&&
                            Math.Abs(lateChange-lateBody-lateTravel)<.001*motionWindow.Count,
                            "Peak split signed slip closure");
                        if(travelWindowExcluded==0)
                        {
                            double earlyFront=0,earlyRear=0,earlyOther=0,earlyTravelTotal=0;
                            double lateFront=0,lateRear=0,lateOther=0,lateTravelTotal=0,lateFrontTire=0,lateRearTire=0,otherImpulseMax=0,travelClosureMax=0;
                            for(int i=0;i<travelWindow.Count;i++)
                            {
                                var travelSample=travelWindow[i];
                                Require(travelSample.Tick==motionWindow[i].Tick,"Travel and motion sample alignment");
                                if(i<=motionPeakIndex){earlyFront+=travelSample.Front;earlyRear+=travelSample.Rear;earlyOther+=travelSample.Other;earlyTravelTotal+=travelSample.Travel;}
                                else {lateFront+=travelSample.Front;lateRear+=travelSample.Rear;lateOther+=travelSample.Other;lateTravelTotal+=travelSample.Travel;lateFrontTire+=travelSample.FrontTire;lateRearTire+=travelSample.RearTire;}
                                otherImpulseMax=Math.Max(otherImpulseMax,travelSample.OtherImpulse);
                                travelClosureMax=Math.Max(travelClosureMax,Math.Abs(travelSample.Closure));
                            }
                            Require(Math.Abs(earlyTravelTotal-earlyTravel)<1e-8&&Math.Abs(lateTravelTotal-lateTravel)<1e-8&&
                                Math.Abs(earlyFront+earlyRear+earlyOther-earlyTravelTotal)<1e-6&&
                                Math.Abs(lateFront+lateRear+lateOther-lateTravelTotal)<1e-6,"Peak split travel attribution closure");
                            travelCompleteWindows++;
                            gainLateFront=lateFront;gainLateRear=lateRear;gainLateTravel=lateTravelTotal;gainTravelComplete=true;
                            if(profile==20)travelReferenceWindows++;
                            travelSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{firstWindow.Count},{travelWindow.Count},0,{motionPeakIndex+1},{earlyFront:R},{earlyRear:R},{earlyOther:R},{earlyTravelTotal:R},{lateFront:R},{lateRear:R},{lateOther:R},{lateTravelTotal:R},{lateFrontTire:R},{lateRearTire:R},{otherImpulseMax:R},{travelClosureMax:R}"));
                            Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE TRAVEL IMPULSE | {course} fixture={(rollingApproach?1:0)} profile={profile} ticks={travelWindow.Count} peakTick={motionPeakIndex+1} earlyFront={earlyFront:R} earlyRear={earlyRear:R} earlyOther={earlyOther:R} earlyTravel={earlyTravelTotal:R} lateFront={lateFront:R} lateRear={lateRear:R} lateOther={lateOther:R} lateTravel={lateTravelTotal:R} lateFrontTireNs={lateFrontTire:R} lateRearTireNs={lateRearTire:R} maxOtherNs={otherImpulseMax:R} closure={travelClosureMax:R}"));
                        }
                        motionFullWindows++;
                        if(profile==20)motionReferenceWindows++;
                        motionSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{firstWindow.Count},{motionWindow.Count},0,{motionPeakIndex+1},{earlyBody:R},{earlyTravel:R},{earlyChange:R},{lateBody:R},{lateTravel:R},{lateChange:R},{windowClosure:R}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE SLIP MOTION | {course} fixture={(rollingApproach?1:0)} profile={profile} ticks={motionWindow.Count} peakTick={motionPeakIndex+1} earlyBody={earlyBody:R} earlyTravel={earlyTravel:R} earlyChange={earlyChange:R} lateBody={lateBody:R} lateTravel={lateTravel:R} lateChange={lateChange:R} closure={windowClosure:R}"));
                    }
                    else
                    {
                        motionSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{firstWindow.Count},{motionWindow.Count},{motionWindowExcluded},,,,,,,,"));
                        Console.WriteLine($"DRIFT OBSERVE SLIP MOTION EXCLUDED | {course} fixture={(rollingApproach?1:0)} profile={profile} ticks={firstWindow.Count} excluded={motionWindowExcluded}");
                    }
                }
                if(profile>=11&&(firstWindow.Count==0||travelWindowExcluded>0))
                {
                    travelSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{firstWindow.Count},{travelWindow.Count},{travelWindowExcluded},,,,,,,,,,,,,"));
                    Console.WriteLine($"DRIFT OBSERVE TRAVEL IMPULSE EXCLUDED | {course} fixture={(rollingApproach?1:0)} profile={profile} ticks={firstWindow.Count} excluded={travelWindowExcluded}");
                }
                if(profile>=20&&profile<=22)
                {
                    if(profile==20)taperReference=firstWindow;
                    else
                    {
                        Require(taperPrefixCount>0&&taperedTicks>0&&taperPrefixCount<=taperReference.Count&&
                            taperPrefixCount+taperedTicks==firstWindow.Count,"Matched taper prefix and fade coverage");
                        for(int i=0;i<taperPrefixCount;i++)Require(firstWindow[i].Equals(taperReference[i]),"Exact pre-taper physical parity");
                        taperMatched++;taperPrefixTotal+=taperPrefixCount;taperActualTicks+=taperedTicks;
                    }
                    double taperPeak=double.NegativeInfinity,taperSum=0;int taperPeakTick=0;
                    foreach(var sample in firstWindow)
                    {
                        if(sample.PostOutward>taperPeak){taperPeak=sample.PostOutward;taperPeakTick=sample.Tick-firstWindow[0].Tick+1;}
                        taperSum+=sample.PostOutward;
                    }
                    Require(firstWindow.Count>0,"Taper comparison observation coverage");
                    double taperLast=firstWindow[firstWindow.Count-1].PostOutward,taperMean=taperSum/firstWindow.Count;
                    taperCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ObserveTaperStartSeconds:R},{firstWindow.Count},{taperPrefixCount},{taperedTicks},{taperPeakTick},{taperPeak:R},{taperLast:R},{taperMean:R},{taperPeak-taperLast:R},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE TAPER | {course} fixture={(rollingApproach?1:0)} profile={profile} start={tuning.ObserveTaperStartSeconds:R} observe={firstWindow.Count} prefix={taperPrefixCount} tapered={taperedTicks} peakTick={taperPeakTick} peakPost={taperPeak:R} lastOutward={taperLast:R} meanPost={taperMean:R} peakToLastLoss={taperPeak-taperLast:R} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                }
                if(profile==20||(profile>=23&&profile<=26))
                {
                    Require(firstWindow.Count>0&&gainTravelComplete,"Late gain complete observation and travel attribution");
                    if(profile>=23)
                    {
                        Require(gainPrefixCount>0&&gainBoostedTicks>0&&gainPrefixCount+gainBoostedTicks==firstWindow.Count&&
                            gainPrefixCount<=taperReference.Count,"Late gain matched prefix and switch coverage");
                        for(int i=0;i<gainPrefixCount;i++)Require(firstWindow[i].Equals(taperReference[i]),"Exact pre-gain-switch physical parity");
                        if(profile<=24){gainMatched++;gainPrefixTotal+=gainPrefixCount;gainActualTicks+=gainBoostedTicks;}
                        else {earlyGainMatched++;earlyGainPrefixTotal+=gainPrefixCount;earlyGainBoostedTotal+=gainBoostedTicks;}
                    }
                    double gainPeak=double.NegativeInfinity,gainSum=0;int gainPeakTick=0;
                    foreach(var gainSample in firstWindow)
                    {
                        if(gainSample.PostOutward>gainPeak){gainPeak=gainSample.PostOutward;gainPeakTick=gainSample.Tick-firstWindow[0].Tick+1;}
                        gainSum+=gainSample.PostOutward;
                    }
                    double gainLast=firstWindow[firstWindow.Count-1].PostOutward,gainMean=gainSum/firstWindow.Count;
                    // Positive outward slip is not a qualified drift. Count sampled
                    // post-step sign and threshold independently of phase/sustain.
                    int positivePostTicks=0,positiveStreak=0,longestPositiveStreak=0,firstPositiveTick=0,thresholdPostTicks=0;
                    for(int i=0;i<firstWindow.Count;i++)
                    {
                        double postSlip=firstWindow[i].PostOutward;
                        if(postSlip>0)
                        {
                            positivePostTicks++;positiveStreak++;
                            if(firstPositiveTick==0)firstPositiveTick=i+1;
                            longestPositiveStreak=Math.Max(longestPositiveStreak,positiveStreak);
                        }
                        else positiveStreak=0;
                        if(postSlip>=SpatialDriftEntry.EntrySlipDegrees)thresholdPostTicks++;
                    }
                    Require(thresholdPostTicks<=positivePostTicks&&longestPositiveStreak<=positivePostTicks&&
                        positivePostTicks<=firstWindow.Count&&gainBoostedSaturatedTicks<=gainBoostedTicks&&
                        (positivePostTicks>0)==(firstPositiveTick>0)&&(positivePostTicks>0)==(gainPeak>0)&&
                        (thresholdPostTicks>0)==(gainPeak>=SpatialDriftEntry.EntrySlipDegrees),"Gain timing sign and threshold accounting");
                    gainTimingWindows++;
                    gainTimingCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ObserveLateGainStartSeconds:R},{firstWindow.Count},{gainPrefixCount},{gainBoostedTicks},{gainBoostedSaturatedTicks},{positivePostTicks},{longestPositiveStreak},{firstPositiveTick},{thresholdPostTicks},{gainPeak:R},{gainLast:R},{gainMean:R},{gainPeak-gainLast:R},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE GAIN TIMING | {course} fixture={(rollingApproach?1:0)} profile={profile} start={tuning.ObserveLateGainStartSeconds:R} observe={firstWindow.Count} prefix={gainPrefixCount} boosted={gainBoostedTicks} boostedSaturated={gainBoostedSaturatedTicks} positive={positivePostTicks} longestPositive={longestPositiveStreak} firstPositive={firstPositiveTick} threshold={thresholdPostTicks} peakPost={gainPeak:R} lastOutward={gainLast:R} meanPost={gainMean:R} peakToLastLoss={gainPeak-gainLast:R} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                    gainCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ObserveLateGainStartSeconds:R},{firstWindow.Count},{gainPrefixCount},{gainBoostedTicks},{saturatedTicks},{gainPeakTick},{gainPeak:R},{gainLast:R},{gainMean:R},{gainLateFront:R},{gainLateRear:R},{gainLateTravel:R},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE LATE GAIN | {course} fixture={(rollingApproach?1:0)} profile={profile} start={tuning.ObserveLateGainStartSeconds:R} observe={firstWindow.Count} prefix={gainPrefixCount} boosted={gainBoostedTicks} saturated={saturatedTicks} peakTick={gainPeakTick} peakPost={gainPeak:R} lastOutward={gainLast:R} meanPost={gainMean:R} lateFront={gainLateFront:R} lateRear={gainLateRear:R} lateTravel={gainLateTravel:R} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                }
                if(profile==25||profile>=27)
                {
                    // Preparation duration is the independent variable. These
                    // variants must not be forced to share release/observe
                    // states: the changed entry state is the measured outcome.
                    int prepPrefix=0;
                    Require(preparationWindow.Count*dt<=tuning.PrepareSeconds+1e-7,"First preparation duration budget");
                    if(profile==25)
                    {
                        Require(preparationWindow.Count>0,"Reference preparation window");
                        preparationReference=preparationWindow;preparationReferenceWindows++;
                    }
                    else if(profile<=28)
                    {
                        prepPrefix=Math.Min(preparationReference.Count,preparationWindow.Count);
                        Require(prepPrefix>0,"Preparation comparison common prefix");
                        for(int i=0;i<prepPrefix;i++)
                            Require(preparationReference[i].Equals(preparationWindow[i]),"Exact preparation prefix physical parity");
                        preparationComparisons++;preparationPrefixTicks+=prepPrefix;preparationActualTicks+=preparationWindow.Count;
                        if(firstObserve.HasValue)preparationObservedVariants++;
                    }
                    if(profile==25||profile==27)
                    {
                        Require(preparationInitiate.HasValue,"Release matrix reference initiation");
                        releasePreparationReferences.Add(profile,preparationWindow);
                        releaseInitiateReferences.Add(profile,preparationInitiate);
                        releaseParkingReferences.Add(profile,(parked,parkingLoss));
                        releaseMatrixReferenceCount++;
                    }
                    int matrixReferenceProfile=profile<=30?27:25;
                    int matrixPrefix=0;
                    if(profile>=29&&profile<=32)
                    {
                        var matrixReference=releasePreparationReferences[matrixReferenceProfile];
                        Require(preparationWindow.Count>0&&preparationWindow.Count==matrixReference.Count&&
                            preparationInitiate.HasValue&&Nullable.Equals(preparationInitiate,releaseInitiateReferences[matrixReferenceProfile]),
                            "Release matrix identical first initiation pre-state");
                        matrixPrefix=matrixReference.Count;
                        for(int i=0;i<matrixPrefix;i++)
                            Require(preparationWindow[i].Equals(matrixReference[i]),"Release matrix exact full preparation parity");
                        if(tuning.ProactiveReleaseSpeed==SpatialDriftEntry.EntryMinimumSpeed)
                            Require(proactive==0,"Original release threshold disables proactive release");
                        releaseMatrixPairs++;releaseMatrixPrefixTicks+=matrixPrefix;
                        if(firstObserve.HasValue)releaseMatrixObserved++;
                        if(releaseParkingReferences[matrixReferenceProfile].Ticks==0&&parked>0)releaseMatrixPulseRestored++;
                    }
                    int prepPositive=0,prepThreshold=0;
                    double prepPeak=double.NegativeInfinity,prepSum=0;
                    foreach(var prepSample in firstWindow)
                    {
                        prepPeak=Math.Max(prepPeak,prepSample.PostOutward);prepSum+=prepSample.PostOutward;
                        if(prepSample.PostOutward>0)prepPositive++;
                        if(prepSample.PostOutward>=SpatialDriftEntry.EntrySlipDegrees)prepThreshold++;
                    }
                    Require(prepThreshold<=prepPositive&&prepPositive<=firstWindow.Count,"Preparation slip sign accounting");
                    string PrepNumber(double? value)=>value.HasValue?value.Value.ToString("R",CultureInfo.InvariantCulture):"";
                    var prepStart=preparationWindow.Count>0?preparationWindow[0]:default;
                    string prepStartFields=preparationWindow.Count>0?FormattableString.Invariant($"{prepStart.Tick},{prepStart.Forward:R},{prepStart.Side:R},{prepStart.Yaw:R}"):",,,";
                    string initiateFields=preparationInitiate.HasValue?FormattableString.Invariant($"{preparationInitiate.Value.Tick},{preparationInitiate.Value.Forward:R},{preparationInitiate.Value.Side:R},{preparationInitiate.Value.Yaw:R},{preparationInitiate.Value.Outward:R}"):",,,,";
                    string observeFields=firstObserve.HasValue?FormattableString.Invariant($"{firstObserve.Value.Tick},{firstObserve.Value.Forward:R},{firstObserve.Value.Side:R},{firstObserve.Value.Yaw:R},{PrepNumber(preparationObserveOutward)}"):",,,,";
                    string prepPeakValue=PrepNumber(firstWindow.Count>0?prepPeak:(double?)null);
                    string prepLastValue=PrepNumber(firstWindow.Count>0?firstWindow[firstWindow.Count-1].PostOutward:(double?)null);
                    string prepMeanValue=PrepNumber(firstWindow.Count>0?prepSum/firstWindow.Count:(double?)null);
                    if(profile<=28)preparationCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.PrepareSeconds:R},{preparationWindow.Count},{prepPrefix},{prepStartFields},{initiateFields},{observeFields},{parked},{parkingLoss:R},{firstWindow.Count},{prepPositive},{prepThreshold},{prepPeakValue},{prepLastValue},{prepMeanValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    if(profile<=28)Console.WriteLine(FormattableString.Invariant($"DRIFT PREPARATION DURATION | {course} fixture={(rollingApproach?1:0)} profile={profile} budget={tuning.PrepareSeconds:R} prepare={preparationWindow.Count} prefix={prepPrefix} initiateTick={preparationInitiate?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} initiateYaw={PrepNumber(preparationInitiate?.Yaw)} initiateOutward={PrepNumber(preparationInitiate?.Outward)} observeTick={firstObserve?.Tick??0} observeForward={PrepNumber(firstObserve?.Forward)} observeYaw={PrepNumber(firstObserve?.Yaw)} observeOutward={PrepNumber(preparationObserveOutward)} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} positive={prepPositive} threshold={prepThreshold} peakPost={prepPeakValue} lastOutward={prepLastValue} meanPost={prepMeanValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                    if(profile==25||profile==27||(profile>=29&&profile<=32))
                    {
                        int matrixBase=profile>=29?matrixReferenceProfile:profile;
                        var matrixParking=releaseParkingReferences[matrixBase];
                        releaseMatrixCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{matrixBase},{tuning.PrepareSeconds:R},{tuning.ProactiveReleaseSpeed:R},{preparationWindow.Count},{matrixPrefix},{preparationInitiate?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{PrepNumber(preparationInitiate?.Yaw)},{PrepNumber(preparationInitiate?.Outward)},{firstObserve?.Tick??0},{PrepNumber(firstObserve?.Forward)},{PrepNumber(firstObserve?.Yaw)},{PrepNumber(preparationObserveOutward)},{proactive},{pulseStarts},{zeroPulse},{parked},{parkingLoss:R},{matrixParking.Ticks},{matrixParking.Loss:R},{firstWindow.Count},{prepPositive},{prepThreshold},{prepPeakValue},{prepLastValue},{prepMeanValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT PREPARATION RELEASE MATRIX | {course} fixture={(rollingApproach?1:0)} profile={profile} reference={matrixBase} prepare={tuning.PrepareSeconds:R} release={tuning.ProactiveReleaseSpeed:R} prefix={matrixPrefix} initiateTick={preparationInitiate?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} initiateYaw={PrepNumber(preparationInitiate?.Yaw)} observeTick={firstObserve?.Tick??0} observeForward={PrepNumber(firstObserve?.Forward)} observeYaw={PrepNumber(firstObserve?.Yaw)} observeOutward={PrepNumber(preparationObserveOutward)} proactive={proactive} pulseStarts={pulseStarts} zeroPulse={zeroPulse} parking={parked} referenceParking={matrixParking.Ticks} parkingJ={parkingLoss:R} referenceParkingJ={matrixParking.Loss:R} observe={firstWindow.Count} positive={prepPositive} threshold={prepThreshold} peakPost={prepPeakValue} lastOutward={prepLastValue} meanPost={prepMeanValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                    }
                    if(profile>=38)
                    {
                        int histogramTicks=0;foreach(var pair in approachHistogram)
                        {
                            histogramTicks+=pair.Value;
                            approachMasks.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{pair.Key},{pair.Value}"));
                        }
                        approachHistogram.TryGetValue(0,out int clearTicks);
                        bool neverPrepared=!stageSteerStart.HasValue;
                        Require(approachTicks>0&&histogramTicks==approachTicks&&clearTicks==approachEligible&&approachEligible==approachEntered&&
                            (approachEntered==0)==neverPrepared&&(approachFirstEligible==0)==neverPrepared&&
                            (neverPrepared||approachFirstEligible==stageSteerStart.Value.Tick),"Approach gate summary and transition coverage");
                        for(int reason=0;reason<approachReasons.Length;reason++)
                        {
                            int expected=0;foreach(var pair in approachHistogram)if((pair.Key&approachReasons[reason])!=0)expected+=pair.Value;
                            Require(expected==approachCounts[reason],"Approach reason histogram reconciliation");
                        }
                        approachAuditTrials++;approachAuditTicks+=approachTicks;approachAuditEligible+=approachEligible;
                        if(neverPrepared)approachAuditNeverPrepared++;
                        string reasonCounts=string.Join(",",Array.ConvertAll(approachCounts,x=>x.ToString(CultureInfo.InvariantCulture)));
                        approachSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{seedSpeed:R},{approachTicks},{approachEligible},{approachEntered},{approachFirstEligible},{reasonCounts},{neverPrepared}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ENTRY APPROACH GATES | {course} fixture={(rollingApproach?1:0)} profile={profile} seed={seedSpeed:R} approach={approachTicks} eligible={approachEligible} firstEligible={approachFirstEligible} course={approachCounts[0]} gate={approachCounts[1]} parkingUnavailable={approachCounts[2]} brake={approachCounts[3]} lowSpeed={approachCounts[4]} highSpeed={approachCounts[5]} targetSpeed={approachCounts[6]} curvature={approachCounts[7]} invalid={approachCounts[8]} unstableSlip={approachCounts[9]} unstableYaw={approachCounts[10]} noGas={approachCounts[11]} neverPrepared={neverPrepared}"));
                        Require(prepRateChanged<=prepRateOverrides&&prepRateOverrides<=prepRateTicks,
                            "Seed speed preparation rate accounting");
                        // Profiles 38–60 vary other inputs but intentionally retain zero pulse bias.
                        // Profiles 61/62 isolate a nonzero pulse bias with the same preparation.
                        Require(stagePulseCommands<=parked,"Parking steering command accounting");
                        if(profile<=60)
                            Require(tuning.PulseTurnBias==0&&stagePulseCommands==0,"Original seed speed and rolling profile pulse isolation");
                        else if(profile<=62)
                            Require(rollingPulseFocus&&tuning.PulseTurnBias==(profile==61?.15:.30)&&
                                rollingPulseChanged<=stagePulseCommands&&rollingPulseTicks<=parked,
                                "Explicit rolling pulse variant command accounting");
                        else if(profile<=64)
                            Require(rollingPrepareFocus&&tuning.PulseTurnBias==.30&&tuning.TurnBias==(profile==63?.15:0),
                                "Explicit matched rolling preparation variant contract");
                        else if(profile<=66)
                            Require(pulseBudgetFocus&&tuning.PulseTurnBias==.30&&tuning.TurnBias==.30&&tuning.PulseSeconds==(profile==65?.08:.10),"Explicit rolling pulse duration variant contract");
                        else if(profile<=68)
                            Require(shortThrottleFocus&&tuning.PulseTurnBias==.30&&tuning.TurnBias==.30&&tuning.PulseSeconds==.10&&tuning.ObserveThrottleScale==(profile==67?.5:1),"Explicit short pulse observation throttle contract");
                        else
                            Require(shortRateFocus&&tuning.PulseTurnBias==.30&&tuning.TurnBias==.30&&tuning.PulseSeconds==.10&&tuning.ObserveThrottleScale==.35&&observationRate==(profile==69?100f:150f),"Explicit short pulse observation steering rate contract");
                        if(profile==38)seedSpeedReferences++;
                        else if(profile<=40)
                        {
                            seedSpeedVariants++;
                            if(stageSteerStart.HasValue)seedSpeedPrepared++;
                            if(preparationInitiate.HasValue)seedSpeedInitiated++;
                            if(firstObserve.HasValue)seedSpeedObserved++;
                        }
                        if(profile<=40)seedSpeedCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{seedSpeed:R},{actualSeedForward:R},{stageSteerStart?.Tick??0},{PrepNumber(stageSteerStart?.Forward)},{prepRateTicks},{prepRateOverrides},{preparationInitiate?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{PrepNumber(preparationInitiate?.Yaw)},{PrepNumber(preparationInitiate?.Outward)},{firstObserve?.Tick??0},{PrepNumber(firstObserve?.Forward)},{PrepNumber(preparationObserveOutward)},{parked},{parkingLoss:R},{firstWindow.Count},{prepPositive},{prepThreshold},{prepPeakValue},{prepLastValue},{prepMeanValue},{policy.Attempts},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        if(profile<=40)Console.WriteLine(FormattableString.Invariant($"DRIFT ENTRY SEED SPEED | {course} fixture={(rollingApproach?1:0)} profile={profile} seed={seedSpeed:R} actualSeed={actualSeedForward:R} prepareTick={stageSteerStart?.Tick??0} prepareForward={PrepNumber(stageSteerStart?.Forward)} prepare={prepRateTicks} override={prepRateOverrides} initiateTick={preparationInitiate?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} initiateYaw={PrepNumber(preparationInitiate?.Yaw)} initiateOutward={PrepNumber(preparationInitiate?.Outward)} observeTick={firstObserve?.Tick??0} observeForward={PrepNumber(firstObserve?.Forward)} observeOutward={PrepNumber(preparationObserveOutward)} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} positive={prepPositive} threshold={prepThreshold} peakPost={prepPeakValue} lastOutward={prepLastValue} meanPost={prepMeanValue} attempts={policy.Attempts} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(profile>=38&&profile<=43)
                    {
                        if(profile<=40)spinSeedReferences++;
                        else
                        {
                            spinSeedVariants++;spinSeedEnergyTotal+=initialSpinEnergy;
                            if(stageSteerStart.HasValue)spinSeedPrepared++;
                            if(firstObserve.HasValue)spinSeedObserved++;
                        }
                        spinSeedCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{seedReference},{seedSpeed:R},{profile>=41},{initialRimError:R},{initialSpinEnergy:R},{approachTicks},{approachCounts[9]},{approachCounts[10]},{stageSteerStart?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{firstObserve?.Tick??0},{parked},{parkingLoss:R},{firstWindow.Count},{prepPositive},{prepThreshold},{prepPeakValue},{prepLastValue},{prepMeanValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ENTRY ROLLING SPIN | {course} fixture={(rollingApproach?1:0)} profile={profile} reference={seedReference} seed={seedSpeed:R} seeded={profile>=41} rimError={initialRimError:R} seedEnergy={initialSpinEnergy:R} approach={approachTicks} unstableSlip={approachCounts[9]} unstableYaw={approachCounts[10]} prepareTick={stageSteerStart?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} observeTick={firstObserve?.Tick??0} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} positive={prepPositive} threshold={prepThreshold} peakPost={prepPeakValue} lastOutward={prepLastValue} meanPost={prepMeanValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(profile>=41&&profile<=46)
                    {
                        Require(stabilizeChanged<=stabilizeEligible&&stabilizeEligible<=approachTicks,"Approach stabilization tick coverage");
                        if(profile<=43){stabilizeReferences++;Require(stabilizeChanged==0&&stabilizeMaxDelta==0,"Unmodified rolling reference");}
                        else
                        {
                            stabilizeVariants++;stabilizeChanges+=stabilizeChanged;
                            if(stageSteerStart.HasValue)stabilizePrepared++;
                            if(firstObserve.HasValue)stabilizeObserved++;
                        }
                        int stabilizeReference=profile>=44?profile-3:profile;
                        stabilizeCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{stabilizeReference},{seedSpeed:R},{approachTicks},{approachCounts[9]},{approachCounts[10]},{stabilizeEligible},{stabilizeChanged},{stabilizeMaxDelta:R},{stageSteerStart?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{firstObserve?.Tick??0},{parked},{parkingLoss:R},{firstWindow.Count},{prepPositive},{prepThreshold},{prepPeakValue},{prepLastValue},{prepMeanValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ENTRY APPROACH STABILIZATION | {course} fixture={(rollingApproach?1:0)} profile={profile} reference={stabilizeReference} seed={seedSpeed:R} approach={approachTicks} unstableSlip={approachCounts[9]} unstableYaw={approachCounts[10]} eligible={stabilizeEligible} changed={stabilizeChanged} maxDelta={stabilizeMaxDelta:R} prepareTick={stageSteerStart?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} observeTick={firstObserve?.Tick??0} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} positive={prepPositive} threshold={prepThreshold} peakPost={prepPeakValue} lastOutward={prepLastValue} meanPost={prepMeanValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(profile>=44&&profile<=49)
                    {
                        Require(throttleCutTicks<=throttleEligible&&throttleEligible==stabilizeEligible&&throttleReduction>=0&&throttleReduction<=throttleCutTicks,
                            "Approach throttle intervention accounting");
                        if(profile<=46){throttleReferences++;Require(throttleCutTicks==0&&throttleReduction==0,"Steering-only reference preserved");}
                        else
                        {
                            throttleVariants++;throttleCuts+=throttleCutTicks;
                            if(stageSteerStart.HasValue)throttlePrepared++;
                            if(firstObserve.HasValue)throttleObserved++;
                        }
                        int throttleReference=profile>=47?profile-3:profile;
                        throttleCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{throttleReference},{seedSpeed:R},{approachTicks},{approachCounts[9]},{approachCounts[10]},{throttleEligible},{throttleCutTicks},{throttleReduction:R},{stageSteerStart?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{firstObserve?.Tick??0},{parked},{parkingLoss:R},{firstWindow.Count},{prepPositive},{prepThreshold},{prepPeakValue},{prepLastValue},{prepMeanValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ENTRY APPROACH THROTTLE | {course} fixture={(rollingApproach?1:0)} profile={profile} reference={throttleReference} seed={seedSpeed:R} approach={approachTicks} unstableSlip={approachCounts[9]} unstableYaw={approachCounts[10]} eligible={throttleEligible} cuts={throttleCutTicks} reduction={throttleReduction:R} prepareTick={stageSteerStart?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} observeTick={firstObserve?.Tick??0} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} positive={prepPositive} threshold={prepThreshold} peakPost={prepPeakValue} lastOutward={prepLastValue} meanPost={prepMeanValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(rollingObserveFocus)
                    {
                        Require(firstObserve.HasValue&&preparationInitiate.HasValue&&preparationWindow.Count>0&&firstWindow.Count>0,"Rolling observation matched stage coverage");
                        int matchedPrep=0;
                        if(profile==41)
                        {
                            rollingObserveReferences++;rollingObserveReference=firstObserve;rollingObservePrep=preparationWindow;
                            rollingObserveInitiate=preparationInitiate;rollingObserveParking=firstObserve.Value.Parking;
                            Require(rollingObserveChangedTicks==0,"Full pedal reference");
                        }
                        else
                        {
                            Require(Nullable.Equals(firstObserve,rollingObserveReference)&&Nullable.Equals(preparationInitiate,rollingObserveInitiate)&&
                                preparationWindow.Count==rollingObservePrep.Count&&firstObserve.Value.Parking==rollingObserveParking,
                                "Rolling observation matched first release state");
                            for(int i=0;i<preparationWindow.Count;i++)Require(preparationWindow[i].Equals(rollingObservePrep[i]),"Rolling observation exact preparation prefix");
                            matchedPrep=preparationWindow.Count;rollingObserveMatchedTicks+=matchedPrep;
                            rollingObservePairs++;rollingObservePrepared++;rollingObserveChanged+=rollingObserveChangedTicks;
                        }
                        rollingObserveCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},41,{tuning.ObserveThrottleScale:R},{firstObserve.Value.Tick},{matchedPrep},{parked},{parkingLoss:R},{firstWindow.Count},{rollingObserveChangedTicks},{rollingObserveGasSum:R},{prepPeakValue},{prepMeanValue},{prepLastValue},{prepPositive},{prepThreshold},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ROLLING OBSERVE THROTTLE | {course} profile={profile} reference=41 scale={tuning.ObserveThrottleScale:R} observeTick={firstObserve.Value.Tick} matchedPrep={matchedPrep} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} changed={rollingObserveChangedTicks} gasSum={rollingObserveGasSum:R} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} positive={prepPositive} threshold={prepThreshold} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(rollingComponentFocus)
                    {
                        Require(tuning.ObserveThrottleScale==.35&&firstObserve.HasValue&&preparationInitiate.HasValue&&preparationWindow.Count>0&&firstWindow.Count>0,"Rolling component matched stage coverage");
                        int matchedPrep=0;
                        if(profile==53)
                        {
                            rollingComponentReferences++;rollingComponentReference=firstObserve;rollingComponentInitiate=preparationInitiate;rollingComponentPrep=preparationWindow;
                        }
                        else
                        {
                            var expected=profile==54?SpatialDriftEntry.ObserveFeedbackComponents.SlipOnly:profile==55?SpatialDriftEntry.ObserveFeedbackComponents.Both:SpatialDriftEntry.ObserveFeedbackComponents.YawOnly;
                            Require(tuning.ObserveComponents==expected&&tuning.ObserveSteerGain==1.6&&tuning.ObserveLateGainStartSeconds==0&&tuning.ReverseObserveCorrection,"Fixed gain component isolation");
                            Require(Nullable.Equals(firstObserve,rollingComponentReference)&&Nullable.Equals(preparationInitiate,rollingComponentInitiate)&&preparationWindow.Count==rollingComponentPrep.Count,"Rolling component matched first release state");
                            for(int i=0;i<preparationWindow.Count;i++)Require(preparationWindow[i].Equals(rollingComponentPrep[i]),"Rolling component exact preparation prefix");
                            matchedPrep=preparationWindow.Count;rollingComponentPrefix+=matchedPrep;
                            rollingComponentPairs++;rollingComponentPrepared++;rollingComponentTicks+=firstWindow.Count;
                        }
                        double bodyRotation=0,travelContribution=0;
                        foreach(var motion in motionWindow){bodyRotation+=motion.Body;travelContribution+=motion.Travel;}
                        string bodyValue=PrepNumber(motionWindowExcluded==0?bodyRotation:(double?)null),travelValue=PrepNumber(motionWindowExcluded==0?travelContribution:(double?)null);
                        int componentReference=profile>=55?54:53;
                        rollingComponentCsv.WriteLine(FormattableString.Invariant($"{course},{profile},{componentReference},{tuning.ObserveComponents},{tuning.ObserveSteerGain:R},{tuning.ObserveLateGainStartSeconds:R},{tuning.ObserveThrottleScale:R},{firstObserve.Value.Tick},{matchedPrep},{firstWindow.Count},{prepPeakValue},{prepMeanValue},{prepLastValue},{prepPositive},{prepThreshold},{appliedAbsSum/Math.Max(1,observed):R},{saturatedTicks},{bodyValue},{travelValue},{parkingLoss:R},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ROLLING OBSERVE COMPONENTS | {course} profile={profile} reference={componentReference} components={tuning.ObserveComponents} gain={tuning.ObserveSteerGain:R} lateStart={tuning.ObserveLateGainStartSeconds:R} scale={tuning.ObserveThrottleScale:R} observeTick={firstObserve.Value.Tick} matchedPrep={matchedPrep} observe={firstWindow.Count} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} positive={prepPositive} threshold={prepThreshold} meanAbsCorrection={appliedAbsSum/Math.Max(1,observed):R} saturated={saturatedTicks} body={bodyValue} travel={travelValue} parkingJ={parkingLoss:R} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(rollingTaperFocus)
                    {
                        Require(tuning.ObserveComponents==SpatialDriftEntry.ObserveFeedbackComponents.Both&&tuning.ObserveSteerGain==1.6&&tuning.ObserveThrottleScale==.35&&firstObserve.HasValue&&firstWindow.Count>0&&rollingTaperFull+rollingTaperReducedTicks==firstWindow.Count,"Rolling taper matched stage and factor accounting");
                        int prefixTicks=0;
                        if(profile==55)
                        {
                            rollingTaperReferences++;rollingTaperReference=firstObserve;rollingTaperWindow=firstWindow;
                            Require(rollingTaperReducedTicks==0,"Untapered combined reference");
                        }
                        else
                        {
                            Require(tuning.ObserveTaperStartSeconds==(profile==57?.10:.15)&&Nullable.Equals(firstObserve,rollingTaperReference)&&rollingTaperFull>0&&rollingTaperFull<=rollingTaperWindow.Count,"Rolling taper matched first release and common prefix");
                            prefixTicks=rollingTaperFull;
                            for(int i=0;i<prefixTicks;i++)Require(firstWindow[i].Equals(rollingTaperWindow[i]),"Rolling taper exact full-strength physical prefix");
                            rollingTaperPairs++;rollingTaperPrepared++;rollingTaperPrefix+=prefixTicks;rollingTaperReduced+=rollingTaperReducedTicks;
                        }
                        double bodyRotation=0,travelContribution=0;
                        foreach(var motion in motionWindow){bodyRotation+=motion.Body;travelContribution+=motion.Travel;}
                        string bodyValue=PrepNumber(motionWindowExcluded==0?bodyRotation:(double?)null),travelValue=PrepNumber(motionWindowExcluded==0?travelContribution:(double?)null);
                        rollingTaperCsv.WriteLine(FormattableString.Invariant($"{course},{profile},55,{tuning.ObserveTaperStartSeconds:R},{firstObserve.Value.Tick},{prefixTicks},{rollingTaperReducedTicks},{firstWindow.Count},{prepPeakValue},{prepMeanValue},{prepLastValue},{prepPositive},{prepThreshold},{appliedAbsSum/Math.Max(1,observed):R},{saturatedTicks},{bodyValue},{travelValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ROLLING OBSERVE TAPER | {course} profile={profile} reference=55 start={tuning.ObserveTaperStartSeconds:R} observeTick={firstObserve.Value.Tick} prefix={prefixTicks} tapered={rollingTaperReducedTicks} observe={firstWindow.Count} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} positive={prepPositive} threshold={prepThreshold} meanAbsCorrection={appliedAbsSum/Math.Max(1,observed):R} saturated={saturatedTicks} body={bodyValue} travel={travelValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(rollingDurationFocus)
                    {
                        Require(tuning.ObserveComponents==SpatialDriftEntry.ObserveFeedbackComponents.Both&&tuning.ObserveSteerGain==1.6&&tuning.ObserveThrottleScale==.35&&tuning.ObserveTaperStartSeconds==0&&firstObserve.HasValue&&firstWindow.Count>0&&firstWindow.Count*dt<=tuning.ObserveSeconds+1e-7,"Rolling duration phase and budget coverage");
                        int prefixTicks=0,extensionTicks=0,extensionPositive=0;double extensionPeak=double.NegativeInfinity,extensionSum=0;
                        if(profile==55){rollingDurationReferences++;Require(tuning.ObserveSeconds==.25,"Original combined observation budget");}
                        else
                        {
                            // Reference 55 is also captured by the taper comparison above.
                            Require(tuning.ObserveSeconds==(profile==59?.30:.35)&&Nullable.Equals(firstObserve,rollingTaperReference)&&firstWindow.Count>=rollingTaperWindow.Count,"Rolling duration matched release and complete original window");
                            prefixTicks=rollingTaperWindow.Count;
                            for(int i=0;i<prefixTicks;i++)Require(firstWindow[i].Equals(rollingTaperWindow[i]),"Rolling duration exact original physical window");
                            extensionTicks=firstWindow.Count-prefixTicks;
                            for(int i=prefixTicks;i<firstWindow.Count;i++)
                            {double outward=firstWindow[i].PostOutward;extensionPeak=Math.Max(extensionPeak,outward);extensionSum+=outward;if(outward>0)extensionPositive++;}
                            rollingDurationPairs++;rollingDurationPrepared++;rollingDurationPrefix+=prefixTicks;rollingDurationExtra+=extensionTicks;
                        }
                        string extensionPeakValue=PrepNumber(extensionTicks>0?extensionPeak:(double?)null),extensionMeanValue=PrepNumber(extensionTicks>0?extensionSum/extensionTicks:(double?)null);
                        rollingDurationCsv.WriteLine(FormattableString.Invariant($"{course},{profile},55,{tuning.ObserveSeconds:R},{firstObserve.Value.Tick},{prefixTicks},{extensionTicks},{firstWindow.Count},{prepPeakValue},{prepMeanValue},{prepLastValue},{extensionPeakValue},{extensionMeanValue},{extensionPositive},{prepPositive},{prepThreshold},{rollingDurationExit},{rollingDurationBlockers},{PrepNumber(rollingDurationExitForward)},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ROLLING OBSERVE DURATION | {course} profile={profile} reference=55 budget={tuning.ObserveSeconds:R} observeTick={firstObserve.Value.Tick} prefix={prefixTicks} extension={extensionTicks} observe={firstWindow.Count} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} extensionPeak={extensionPeakValue} extensionMean={extensionMeanValue} extensionPositive={extensionPositive} positive={prepPositive} threshold={prepThreshold} exit={rollingDurationExit} exitBlockers={rollingDurationBlockers} exitForward={PrepNumber(rollingDurationExitForward)} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(rollingPulseFocus)
                    {
                        Require(tuning.ObserveSeconds==.25&&tuning.ObserveComponents==SpatialDriftEntry.ObserveFeedbackComponents.Both&&tuning.ObserveThrottleScale==.35&&tuning.TurnBias==.30&&rollingPulseStart.HasValue&&preparationInitiate.HasValue&&preparationWindow.Count>0&&rollingPulseTicks>0&&rollingPulseAngles<=rollingPulseTicks&&rollingPulseChanged<=rollingPulseTicks,"Rolling pulse matched preparation and actuator coverage");
                        if(profile==55)
                        {
                            rollingPulseReferences++;rollingPulseReference=rollingPulseStart;rollingPulseInitiate=preparationInitiate;rollingPulsePrep=preparationWindow;
                            Require(tuning.PulseTurnBias==0&&rollingPulseChanged==0&&rollingPulseAngles==0,"Unbiased parking reference");
                        }
                        else
                        {
                            Require(tuning.PulseTurnBias==(profile==61?.15:.30)&&Nullable.Equals(rollingPulseStart,rollingPulseReference)&&Nullable.Equals(preparationInitiate,rollingPulseInitiate)&&preparationWindow.Count==rollingPulsePrep.Count,"Rolling pulse identical first parking pre-state");
                            Require(rollingPulseAngles<=rollingPulseChanged&&rollingPulseChanged<=stagePulseCommands&&rollingPulseTicks<=parked,
                                "Rolling pulse first-window command and effective-angle accounting");
                            for(int i=0;i<preparationWindow.Count;i++)Require(preparationWindow[i].Equals(rollingPulsePrep[i]),"Rolling pulse exact preparation parity");
                            rollingPulsePairs++;rollingPulsePrepared++;rollingPulseMatched+=preparationWindow.Count;rollingPulseCommands+=rollingPulseChanged;rollingPulseEffective+=rollingPulseAngles;
                        }
                        rollingPulseCsv.WriteLine(FormattableString.Invariant($"{course},{profile},55,{tuning.PulseTurnBias:R},{preparationWindow.Count},{rollingPulseStart.Value.Tick},{rollingPulseTicks},{rollingPulseChanged},{rollingPulseAngles},{rollingPulseMaxDelta:R},{PrepNumber(preparationInitiate?.Forward)},{firstObserve?.Tick??0},{PrepNumber(firstObserve?.Forward)},{PrepNumber(firstObserve?.Yaw)},{PrepNumber(preparationObserveOutward)},{parkingLoss:R},{firstWindow.Count},{prepPeakValue},{prepMeanValue},{prepLastValue},{prepThreshold},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ROLLING ENTRY PULSE | {course} profile={profile} reference=55 bias={tuning.PulseTurnBias:R} prepare={preparationWindow.Count} pulseStart={rollingPulseStart.Value.Tick} pulse={rollingPulseTicks} changed={rollingPulseChanged} effective={rollingPulseAngles} maxLocalDelta={rollingPulseMaxDelta:R} initiateForward={PrepNumber(preparationInitiate?.Forward)} observeTick={firstObserve?.Tick??0} releaseForward={PrepNumber(firstObserve?.Forward)} releaseYaw={PrepNumber(firstObserve?.Yaw)} releaseOutward={PrepNumber(preparationObserveOutward)} parkingJ={parkingLoss:R} observe={firstWindow.Count} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} threshold={prepThreshold} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(shortThrottleFocus)
                    {
                        Require(tuning.PrepareSeconds==.15&&tuning.PulseSeconds==.10&&tuning.TurnBias==.30&&tuning.PulseTurnBias==.30&&tuning.ProactiveReleaseSpeed==6&&tuning.ObserveMinimumSpeed==5.5&&tuning.ObserveSeconds==.25&&tuning.ObserveSteerGain==1.6&&tuning.ObserveComponents==SpatialDriftEntry.ObserveFeedbackComponents.Both&&tuning.ObserveCorrectionCap==.35&&tuning.ReverseObserveCorrection&&tuning.ObserveTaperStartSeconds==0&&tuning.ObserveLateGainStartSeconds==0,"Short pulse matched settings");
                        Require(firstObserve.HasValue&&shortThrottleFirst.HasValue&&preparationWindow.Count>0&&pulseBudgetWindow.Count>0&&firstWindow.Count>0&&shortThrottlePositive<=firstWindow.Count&&shortThrottleHigher<=shortThrottlePositive,"Short pulse throttle coverage");
                        int matchedPrep=0,matchedPulse=0;
                        if(profile==66)
                        {
                            Require(tuning.ObserveThrottleScale==.35&&shortThrottleHigher==0,"Short pulse throttle reference");
                            shortThrottleReferences++;shortThrottlePrep=preparationWindow;shortThrottlePulse=pulseBudgetWindow;shortThrottleRelease=shortThrottleFirst;
                        }
                        else
                        {
                            Require(Nullable.Equals(shortThrottleFirst,shortThrottleRelease)&&preparationWindow.Count==shortThrottlePrep.Count&&pulseBudgetWindow.Count==shortThrottlePulse.Count,"Short pulse exact first observation state");
                            matchedPrep=preparationWindow.Count;matchedPulse=pulseBudgetWindow.Count;
                            for(int i=0;i<matchedPrep;i++)Require(preparationWindow[i].Equals(shortThrottlePrep[i]),"Short pulse throttle preparation parity");
                            for(int i=0;i<matchedPulse;i++)Require(pulseBudgetWindow[i].Equals(shortThrottlePulse[i]),"Short pulse throttle parking parity");
                            if(shortThrottleFirst.Value.BasePedal>1e-5)Require(shortThrottleFirstApplied>shortThrottleFirst.Value.BasePedal*.35f,"Short pulse first increased pedal");
                            shortThrottlePairs++;shortThrottlePrepared++;shortThrottlePrepTicks+=matchedPrep;shortThrottlePulseTicks+=matchedPulse;shortThrottleIncreased+=shortThrottleHigher;
                        }
                        shortThrottleCsv.WriteLine(FormattableString.Invariant($"{course},{profile},66,{tuning.ObserveThrottleScale:R},{matchedPrep},{matchedPulse},{firstObserve.Value.Tick},{PrepNumber(firstObserve?.Forward)},{PrepNumber(firstObserve?.Yaw)},{PrepNumber(preparationObserveOutward)},{shortThrottleFirst.Value.BasePedal:R},{shortThrottleFirstApplied:R},{firstWindow.Count},{shortThrottlePositive},{shortThrottleHigher},{shortThrottleSum:R},{prepPeakValue},{prepMeanValue},{prepLastValue},{prepThreshold},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT SHORT PULSE THROTTLE | {course} profile={profile} reference=66 scale={tuning.ObserveThrottleScale:R} matchedPrep={matchedPrep} matchedPulse={matchedPulse} releaseTick={firstObserve.Value.Tick} releaseForward={PrepNumber(firstObserve?.Forward)} releaseYaw={PrepNumber(firstObserve?.Yaw)} releaseOutward={PrepNumber(preparationObserveOutward)} firstBase={shortThrottleFirst.Value.BasePedal:R} firstApplied={shortThrottleFirstApplied:R} observe={firstWindow.Count} positiveBase={shortThrottlePositive} increased={shortThrottleHigher} pedalSum={shortThrottleSum:R} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} threshold={prepThreshold} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(shortRateFocus)
                    {
                        Require(tuning.PrepareSeconds==.15&&tuning.PulseSeconds==.10&&tuning.TurnBias==.30&&tuning.PulseTurnBias==.30&&tuning.ProactiveReleaseSpeed==6&&tuning.ObserveMinimumSpeed==5.5&&tuning.ObserveSeconds==.25&&tuning.ObserveThrottleScale==.35&&tuning.ObserveSteerGain==1.6&&tuning.ObserveComponents==SpatialDriftEntry.ObserveFeedbackComponents.Both&&tuning.ObserveCorrectionCap==.35&&tuning.ReverseObserveCorrection&&tuning.ObserveTaperStartSeconds==0&&tuning.ObserveLateGainStartSeconds==0&&preparationRate==200f,"Short pulse rate matched settings");
                        Require(firstObserve.HasValue&&shortThrottleFirst.HasValue&&firstWindow.Count>0&&shortRateEligible<=firstWindow.Count&&shortRateEffective<=shortRateEligible,"Short pulse steering rate coverage");
                        int matchedPrep=0,matchedPulse=0;
                        if(profile==66)
                        {
                            Require(observationRate==200f&&shortRateEffective==0&&shortRateMaxDelta<=1e-5,"Short pulse reference local steering identity");
                            shortRateReferences++;
                        }
                        else
                        {
                            Require(Nullable.Equals(shortThrottleFirst,shortThrottleRelease)&&preparationWindow.Count==shortThrottlePrep.Count&&pulseBudgetWindow.Count==shortThrottlePulse.Count&&preparationWindow.Count>0&&pulseBudgetWindow.Count>0,"Short pulse rate identical first observation state");
                            matchedPrep=preparationWindow.Count;matchedPulse=pulseBudgetWindow.Count;
                            for(int i=0;i<matchedPrep;i++)Require(preparationWindow[i].Equals(shortThrottlePrep[i]),"Short pulse rate preparation parity");
                            for(int i=0;i<matchedPulse;i++)Require(pulseBudgetWindow[i].Equals(shortThrottlePulse[i]),"Short pulse rate parking parity");
                            shortRatePairs++;shortRatePrepared++;shortRatePrepTicks+=matchedPrep;shortRatePulseTicks+=matchedPulse;shortRateEligibleTotal+=shortRateEligible;shortRateEffectiveTotal+=shortRateEffective;
                        }
                        shortRateCsv.WriteLine(FormattableString.Invariant($"{course},{profile},66,{observationRate:R},{matchedPrep},{matchedPulse},{firstObserve.Value.Tick},{PrepNumber(firstObserve?.Forward)},{PrepNumber(firstObserve?.Yaw)},{PrepNumber(preparationObserveOutward)},{firstWindow.Count},{shortRateEligible},{shortRateEffective},{shortRateMaxDelta:R},{prepPeakValue},{prepMeanValue},{prepLastValue},{prepThreshold},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT SHORT PULSE STEERING RATE | {course} profile={profile} reference=66 rate={observationRate:R} matchedPrep={matchedPrep} matchedPulse={matchedPulse} releaseTick={firstObserve.Value.Tick} releaseForward={PrepNumber(firstObserve?.Forward)} releaseYaw={PrepNumber(firstObserve?.Yaw)} releaseOutward={PrepNumber(preparationObserveOutward)} observe={firstWindow.Count} eligible={shortRateEligible} effective={shortRateEffective} maxLocalDelta={shortRateMaxDelta:R} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} threshold={prepThreshold} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(pulseBudgetFocus)
                    {
                        Require(tuning.PrepareSeconds==.15&&tuning.TurnBias==.30&&tuning.PulseTurnBias==.30&&tuning.ProactiveReleaseSpeed==6&&tuning.ObserveSeconds==.25&&tuning.ObserveThrottleScale==.35&&tuning.ObserveSteerGain==1.6&&tuning.ObserveComponents==SpatialDriftEntry.ObserveFeedbackComponents.Both&&tuning.ObserveCorrectionCap==.35&&tuning.ReverseObserveCorrection,"Matched pulse duration settings");
                        Require(preparationWindow.Count>0&&pulseBudgetWindow.Count>0&&pulseBudgetWindow.Count*dt<=tuning.PulseSeconds+1e-7&&pulseBudgetLoss>=0&&pulseBudgetLoss<=parkingLoss,"Pulse duration first-window accounting");
                        int matched=0;
                        if(profile==62){Require(tuning.PulseSeconds==.24,"Pulse duration reference budget");pulseBudgetReferences++;pulseBudgetReference=pulseBudgetWindow;pulseBudgetPrep=preparationWindow;}
                        else
                        {
                            Require(preparationWindow.Count==pulseBudgetPrep.Count&&pulseBudgetWindow.Count<=pulseBudgetReference.Count,"Pulse duration shared entry window");
                            for(int i=0;i<preparationWindow.Count;i++)Require(preparationWindow[i].Equals(pulseBudgetPrep[i]),"Pulse duration exact preparation parity");
                            matched=pulseBudgetWindow.Count;
                            for(int i=0;i<matched;i++)Require(pulseBudgetWindow[i].Equals(pulseBudgetReference[i]),"Pulse duration exact shared parking state and loss");
                            pulseBudgetPairs++;pulseBudgetPrepared++;pulseBudgetPrefix+=matched;
                            if(matched<pulseBudgetReference.Count)pulseBudgetShorter++;
                        }
                        pulseBudgetCsv.WriteLine(FormattableString.Invariant($"{course},{profile},62,{tuning.PulseSeconds:R},{preparationWindow.Count},{matched},{pulseBudgetWindow.Count},{pulseBudgetReference.Count},{pulseBudgetLoss:R},{firstObserve?.Tick??0},{PrepNumber(firstObserve?.Forward)},{PrepNumber(firstObserve?.Yaw)},{PrepNumber(preparationObserveOutward)},{firstWindow.Count},{prepPeakValue},{prepMeanValue},{prepLastValue},{prepThreshold},{policy.Sustains},{result.DriftSeconds:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ROLLING PULSE DURATION | {course} profile={profile} reference=62 budget={tuning.PulseSeconds:R} matched={matched} pulse={pulseBudgetWindow.Count} referencePulse={pulseBudgetReference.Count} firstPulseJ={pulseBudgetLoss:R} observeTick={firstObserve?.Tick??0} releaseForward={PrepNumber(firstObserve?.Forward)} releaseYaw={PrepNumber(firstObserve?.Yaw)} releaseOutward={PrepNumber(preparationObserveOutward)} observe={firstWindow.Count} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} threshold={prepThreshold} sustain={policy.Sustains} qualified={result.DriftSeconds:R} outcome={outcome}"));
                    }
                    if(rollingPrepareFocus)
                    {
                        Require(tuning.ObserveSeconds==.25&&tuning.ObserveComponents==SpatialDriftEntry.ObserveFeedbackComponents.Both&&tuning.ObserveSteerGain==1.6&&tuning.ObserveThrottleScale==.35&&tuning.PulseTurnBias==.30&&stageSteerStart.HasValue&&preparationWindow.Count>0&&rollingPrepareTicks==preparationWindow.Count&&rollingPrepareChanged<=stagePrepareCommands&&rollingPrepareAngles<=rollingPrepareChanged&&rollingPrepareChanged<=rollingPrepareTicks,"Rolling preparation phase and actuator accounting");
                        if(profile==62){rollingPrepareReferences++;rollingPrepareReference=stageSteerStart;Require(tuning.TurnBias==.30,"Rolling preparation reference bias");}
                        else
                        {
                            Require(tuning.TurnBias==(profile==63?.15:0)&&Nullable.Equals(stageSteerStart,rollingPrepareReference),"Rolling preparation identical first prepare pre-state");
                            if(profile==64)Require(rollingPrepareChanged==0&&rollingPrepareAngles==0&&rollingPrepareMaxDelta==0,"Zero additional preparation steer identity");
                            rollingPreparePairs++;rollingPreparePrepared++;rollingPrepareTicksTotal+=rollingPrepareTicks;rollingPrepareChangedTotal+=rollingPrepareChanged;rollingPrepareEffectiveTotal+=rollingPrepareAngles;
                        }
                        rollingPrepareCsv.WriteLine(FormattableString.Invariant($"{course},{profile},62,{tuning.TurnBias:R},{tuning.PulseTurnBias:R},{stageSteerStart.Value.Tick},{rollingPrepareTicks},{rollingPrepareChanged},{rollingPrepareAngles},{rollingPrepareMaxDelta:R},{preparationInitiate?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{PrepNumber(preparationInitiate?.Yaw)},{PrepNumber(preparationInitiate?.Outward)},{parked},{parkingLoss:R},{firstObserve?.Tick??0},{PrepNumber(firstObserve?.Forward)},{PrepNumber(firstObserve?.Yaw)},{PrepNumber(preparationObserveOutward)},{firstWindow.Count},{prepPeakValue},{prepMeanValue},{prepLastValue},{prepThreshold},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ROLLING ENTRY PREPARATION | {course} profile={profile} reference=62 bias={tuning.TurnBias:R} pulseBias={tuning.PulseTurnBias:R} prepareTick={stageSteerStart.Value.Tick} prepare={rollingPrepareTicks} changed={rollingPrepareChanged} effective={rollingPrepareAngles} maxLocalDelta={rollingPrepareMaxDelta:R} initiateTick={preparationInitiate?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} initiateYaw={PrepNumber(preparationInitiate?.Yaw)} initiateOutward={PrepNumber(preparationInitiate?.Outward)} parking={parked} parkingJ={parkingLoss:R} observeTick={firstObserve?.Tick??0} releaseForward={PrepNumber(firstObserve?.Forward)} releaseYaw={PrepNumber(firstObserve?.Yaw)} releaseOutward={PrepNumber(preparationObserveOutward)} observe={firstWindow.Count} peakPost={prepPeakValue} meanPost={prepMeanValue} lastOutward={prepLastValue} threshold={prepThreshold} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(brakeFocus)
                    {
                        Require(approachBrakeTicks<=approachBrakeEligible&&approachBrakeEligible<=throttleEligible&&approachBrakePeak<=.15000001&&approachBrakeLoss>=0,
                            "Approach brake intervention accounting");
                        if(profile<=49){approachBrakeReferences++;Require(approachBrakeTicks==0&&approachBrakeLoss==0,"Coasting reference unchanged");}
                        else
                        {
                            approachBrakeVariants++;approachBrakeApplied+=approachBrakeTicks;approachBrakeLossTotal+=approachBrakeLoss;
                            if(stageSteerStart.HasValue)approachBrakePrepared++;
                            if(firstObserve.HasValue)approachBrakeObserved++;
                        }
                        int brakeReference=profile>=50?profile-2:profile;
                        approachBrakeCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{brakeReference},{seedSpeed:R},{approachTicks},{approachCounts[9]},{approachCounts[10]},{approachBrakeEligible},{approachBrakeTicks},{approachBrakePeak:R},{approachBrakeLoss:R},{stageSteerStart?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{firstObserve?.Tick??0},{parked},{parkingLoss:R},{firstWindow.Count},{prepPeakValue},{prepMeanValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R},{outcome}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ENTRY APPROACH BRAKE | {course} fixture={(rollingApproach?1:0)} profile={profile} reference={brakeReference} seed={seedSpeed:R} approach={approachTicks} unstableSlip={approachCounts[9]} unstableYaw={approachCounts[10]} eligible={approachBrakeEligible} brakeTicks={approachBrakeTicks} peakPedal={approachBrakePeak:R} brakeTickLoss={approachBrakeLoss:R} prepareTick={stageSteerStart?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} observeTick={firstObserve?.Tick??0} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} peakPost={prepPeakValue} meanPost={prepMeanValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outcome={outcome}"));
                    }
                    if(profile>=36&&profile<=38)
                    {
                        Require(stageSteerStart.HasValue&&preparationWindow.Count>0&&prepRateTicks>=preparationWindow.Count&&
                            prepRateChanged<=prepRateOverrides&&prepRateOverrides<=prepRateTicks&&prepRateLimited<=prepRateTicks&&stagePulseCommands==0,"Preparation rate actual coverage and pulse isolation");
                        if(profile==36)
                        {
                            prepRateReference=stageSteerStart;prepRateReferences++;
                            Require(prepRateOverrides==0&&prepRateChanged==0,"Default preparation rate reference");
                        }
                        else
                        {
                            Require(Nullable.Equals(stageSteerStart,prepRateReference)&&prepRateOverrides>0,"Preparation rate matched initial pre-state and actual override");
                            prepRatePairs++;prepRateOverrideTotal+=prepRateOverrides;prepRateChangedTotal+=prepRateChanged;
                            if(firstObserve.HasValue)prepRateObserved++;
                        }
                        string rateMean=PrepNumber(prepRateTicks>0?prepRateError/prepRateTicks:(double?)null);
                        prepRateCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{preparationRate:R},{prepRateTicks},{prepRateOverrides},{prepRateChanged},{prepRateLimited},{prepRateMaxDelta:R},{rateMean},{preparationInitiate?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{PrepNumber(preparationInitiate?.Yaw)},{PrepNumber(preparationInitiate?.Outward)},{firstObserve?.Tick??0},{PrepNumber(preparationObserveOutward)},{parked},{parkingLoss:R},{firstWindow.Count},{prepPositive},{prepThreshold},{prepPeakValue},{prepLastValue},{prepMeanValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT PREPARATION STEERING RATE | {course} fixture={(rollingApproach?1:0)} profile={profile} rate={preparationRate:R} prepare={prepRateTicks} override={prepRateOverrides} changed={prepRateChanged} limited={prepRateLimited} maxDelta={prepRateMaxDelta:R} meanError={rateMean} initiateTick={preparationInitiate?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} initiateYaw={PrepNumber(preparationInitiate?.Yaw)} initiateOutward={PrepNumber(preparationInitiate?.Outward)} observeTick={firstObserve?.Tick??0} observeOutward={PrepNumber(preparationObserveOutward)} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} positive={prepPositive} threshold={prepThreshold} peakPost={prepPeakValue} lastOutward={prepLastValue} meanPost={prepMeanValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                    }
                    if(profile>=32&&profile<=36)
                    {
                        for(int stage=0;stage<2;stage++)
                        {
                            Require(entryRows[stage]>=entryChanged[stage]&&entryRows[stage]>=entryLimited[stage]&&
                                entryChanged[stage]==entryMasked[stage]+entryEffective[stage]&&
                                entryChanged[stage]==(stage==0?stagePrepareCommands:stagePulseCommands),"Entry actuator stage accounting");
                            if(stage==1)Require(entryRows[stage]==parked,"Entry actuator parking tick coverage");
                            string phase=stage==0?"Prepare":"Initiate";
                            string mean=PrepNumber(entryRows[stage]>0?entryError[stage]/entryRows[stage]:(double?)null);
                            string maxError=PrepNumber(entryRows[stage]>0?entryMaxError[stage]:(double?)null);
                            string maxDelta=PrepNumber(entryRows[stage]>0?entryMaxDelta[stage]:(double?)null);
                            entryActuatorSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{phase},{entryRows[stage]},{entryLimited[stage]},{entryChanged[stage]},{entryMasked[stage]},{entryEffective[stage]},{mean},{maxError},{maxDelta}"));
                            Console.WriteLine(FormattableString.Invariant($"DRIFT ENTRY ACTUATOR | {course} fixture={(rollingApproach?1:0)} profile={profile} phase={phase} ticks={entryRows[stage]} limited={entryLimited[stage]} changed={entryChanged[stage]} masked={entryMasked[stage]} effective={entryEffective[stage]} meanError={mean} maxError={maxError} maxDelta={maxDelta}"));
                            entryActuatorSummaries++;
                        }
                        int stagePrefix=0;
                        Require(stageSteerStart.HasValue&&preparationWindow.Count>0,"Stage steer first preparation coverage");
                        if(profile==32)
                        {
                            Require(preparationInitiate.HasValue,"Stage steer reference initiation");
                            stageSteerReference=preparationWindow;
                            stageSteerInitiateReference=preparationInitiate;
                            stageSteerStartReference=stageSteerStart;
                            stageSteerReferenceCount++;
                        }
                        else
                        {
                            Require(Nullable.Equals(stageSteerStart,stageSteerStartReference),"Stage steer matched initial preparation pre-state");
                            if(profile<=34)
                            {
                                Require(preparationWindow.Count==stageSteerReference.Count&&
                                    Nullable.Equals(preparationInitiate,stageSteerInitiateReference),"Pulse-only steer matched initiation pre-state");
                                stagePrefix=stageSteerReference.Count;
                                for(int i=0;i<stagePrefix;i++)Require(preparationWindow[i].Equals(stageSteerReference[i]),"Pulse-only exact preparation trajectory");
                                Require(stagePrepareCommands==0,"Pulse-only no additional preparation steer");
                                stageSteerPulsePairs++;
                            }
                            else
                            {
                                Require(stagePulseCommands==0,"Preparation-only no additional pulse steer");
                                stageSteerPreparationPairs++;
                            }
                            stageSteerPairs++;stageSteerPrefixTicks+=stagePrefix;
                            stageSteerCommandTicks+=stagePrepareCommands+stagePulseCommands;
                            if(firstObserve.HasValue)stageSteerObserved++;
                        }
                        stageSteerCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.TurnBias:R},{tuning.PulseTurnBias:R},{stagePrefix},{stageSteerStart?.Tick??0},{stagePrepareCommands},{stagePulseCommands},{preparationInitiate?.Tick??0},{PrepNumber(preparationInitiate?.Forward)},{PrepNumber(preparationInitiate?.Yaw)},{PrepNumber(preparationInitiate?.Outward)},{firstObserve?.Tick??0},{PrepNumber(firstObserve?.Forward)},{PrepNumber(firstObserve?.Yaw)},{PrepNumber(preparationObserveOutward)},{parked},{parkingLoss:R},{firstWindow.Count},{prepPositive},{prepThreshold},{prepPeakValue},{prepLastValue},{prepMeanValue},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                        Console.WriteLine(FormattableString.Invariant($"DRIFT ENTRY STEER STAGE | {course} fixture={(rollingApproach?1:0)} profile={profile} prepareBias={tuning.TurnBias:R} pulseBias={tuning.PulseTurnBias:R} prefix={stagePrefix} prepareCommands={stagePrepareCommands} pulseCommands={stagePulseCommands} initiateTick={preparationInitiate?.Tick??0} initiateForward={PrepNumber(preparationInitiate?.Forward)} initiateYaw={PrepNumber(preparationInitiate?.Yaw)} initiateOutward={PrepNumber(preparationInitiate?.Outward)} observeTick={firstObserve?.Tick??0} observeForward={PrepNumber(firstObserve?.Forward)} observeYaw={PrepNumber(firstObserve?.Yaw)} observeOutward={PrepNumber(preparationObserveOutward)} parking={parked} parkingJ={parkingLoss:R} observe={firstWindow.Count} positive={prepPositive} threshold={prepThreshold} peakPost={prepPeakValue} lastOutward={prepLastValue} meanPost={prepMeanValue} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                    }
                }
                if(profile>=18&&profile<=20)
                {
                    Require(overrideTicks<=observed&&changedAngleTicks<=overrideTicks&&(profile==18?overrideTicks==0:overrideTicks>0),"Research slew observation accounting");
                    double peak=double.NegativeInfinity;
                    foreach(var sample in firstWindow)peak=Math.Max(peak,sample.PostOutward);
                    double last=firstWindow.Count>0?firstWindow[firstWindow.Count-1].PostOutward:0;
                    rateCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{observationRate:R},{observed},{overrideTicks},{changedAngleTicks},{steeringLimited},{ObserveValue(steeringErrorSum/Math.Max(1,observed))},{ObserveValue(steeringErrorMax)},{ObserveValue(peak)},{ObserveValue(last)},{ObserveValue(postOutwardSum/Math.Max(1,observed))},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE STEERING RATE | {course} fixture={(rollingApproach?1:0)} profile={profile} rate={observationRate:R} observe={observed} override={overrideTicks} changedAngle={changedAngleTicks} limited={steeringLimited} meanError={ObserveValue(steeringErrorSum/Math.Max(1,observed))} maxError={ObserveValue(steeringErrorMax)} peakPost={ObserveValue(peak)} lastOutward={ObserveValue(last)} meanPost={ObserveValue(postOutwardSum/Math.Max(1,observed))} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                }
                if(profile==12||profile==15||profile==17||profile==18)
                {
                    if(profile==15)legacySaturatedTicks+=saturatedTicks;
                    double peak=double.NegativeInfinity;
                    foreach(var sample in firstWindow)peak=Math.Max(peak,sample.PostOutward);
                    double last=firstWindow.Count>0?firstWindow[firstWindow.Count-1].PostOutward:0;
                    string CapValue(double value)=>firstWindow.Count>0?value.ToString("R",CultureInfo.InvariantCulture):"";
                    capCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ObserveCorrectionCap:R},{observed},{saturatedTicks},{ObserveValue(rawAbsSum/Math.Max(1,observed))},{ObserveValue(cappedAbsSum/Math.Max(1,observed))},{ObserveValue(appliedAbsSum/Math.Max(1,observed))},{ObserveValue(peakRaw)},{CapValue(peak)},{CapValue(last)},{ObserveValue(postOutwardSum/Math.Max(1,observed))},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE CAP | {course} fixture={(rollingApproach?1:0)} profile={profile} cap={tuning.ObserveCorrectionCap:R} observe={observed} saturated={saturatedTicks} raw={ObserveValue(rawAbsSum/Math.Max(1,observed))} capped={ObserveValue(cappedAbsSum/Math.Max(1,observed))} applied={ObserveValue(appliedAbsSum/Math.Max(1,observed))} peakRaw={ObserveValue(peakRaw)} peakPost={CapValue(peak)} lastOutward={CapValue(last)} meanPost={ObserveValue(postOutwardSum/Math.Max(1,observed))} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                }
                if(profile==11||profile==12||profile==15||profile==16)
                {
                    string ComponentValue(double value)=>firstWindow.Count>0?value.ToString("R",CultureInfo.InvariantCulture):"";
                    double first=firstWindow.Count>0?firstWindow[0].Outward:0,last=firstWindow.Count>0?firstWindow[firstWindow.Count-1].PostOutward:0;
                    double peak=double.NegativeInfinity;
                    foreach(var sample in firstWindow)peak=Math.Max(peak,sample.PostOutward);
                    componentCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ObserveComponents},{tuning.ReverseObserveCorrection},{observed},{corrected},{ObserveValue(signedCorrectionSum/Math.Max(1,observed))},{ObserveValue(outwardSum/Math.Max(1,observed))},{ObserveValue(postOutwardSum/Math.Max(1,observed))},{ComponentValue(first)},{ComponentValue(last)},{ComponentValue(peak)},{ObserveValue(observeForward/Math.Max(1,observed))},{ObserveValue(observeYaw/Math.Max(1,observed))},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE COMPONENTS | {course} fixture={(rollingApproach?1:0)} profile={profile} components={tuning.ObserveComponents} reverse={tuning.ReverseObserveCorrection} observe={observed} corrected={corrected} signedCorrection={ObserveValue(signedCorrectionSum/Math.Max(1,observed))} firstOutward={ComponentValue(first)} lastOutward={ComponentValue(last)} peakPost={ComponentValue(peak)} meanPost={ObserveValue(postOutwardSum/Math.Max(1,observed))} speed={ObserveValue(observeForward/Math.Max(1,observed))} signedYaw={ObserveValue(observeYaw/Math.Max(1,observed))} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                }
                if(profile>=10)
                {
                    string firstTick=firstObserve.HasValue?firstObserve.Value.Tick.ToString(System.Globalization.CultureInfo.InvariantCulture):"";
                    polarityCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ObserveSteerGain:R},{tuning.ReverseObserveCorrection},{firstTick},{observed},{corrected},{ObserveValue(signedCorrectionSum/Math.Max(1,observed))},{ObserveValue(outwardSum/Math.Max(1,observed))},{ObserveValue(postOutwardSum/Math.Max(1,observed))},{ObserveValue(outwardPeak)},{ObserveValue(observeForward/Math.Max(1,observed))},{ObserveValue(observeYaw/Math.Max(1,observed))},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                    Console.WriteLine(FormattableString.Invariant($"DRIFT OBSERVE POLARITY | {course} fixture={(rollingApproach?1:0)} profile={profile} gain={tuning.ObserveSteerGain:R} reverse={tuning.ReverseObserveCorrection} first={firstTick} observe={observed} corrected={corrected} signedCorrection={ObserveValue(signedCorrectionSum/Math.Max(1,observed))} outwardPre={ObserveValue(outwardSum/Math.Max(1,observed))} outwardPost={ObserveValue(postOutwardSum/Math.Max(1,observed))} outwardPeak={ObserveValue(outwardPeak)} speed={ObserveValue(observeForward/Math.Max(1,observed))} signedYaw={ObserveValue(observeYaw/Math.Max(1,observed))} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                }
                splitCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.TurnBias:R},{tuning.PulseTurnBias:R},{policy.Attempts},{pulseStarts},{zeroPulse},{parked},{parkingLoss:R},{observed},{ObserveValue(outwardSum/Math.Max(1,observed))},{ObserveValue(postOutwardSum/Math.Max(1,observed))},{ObserveValue((postOutwardSum-outwardSum)/Math.Max(1,observed))},{ObserveValue(observeForward/Math.Max(1,observed))},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                if(profile==6||profile>=8)Console.WriteLine(FormattableString.Invariant($"DRIFT SPLIT STEER | {course} fixture={(rollingApproach?1:0)} profile={profile} prepare={tuning.TurnBias:R} pulse={tuning.PulseTurnBias:R} attempts={policy.Attempts} pulseStarts={pulseStarts} zeroPulse={zeroPulse} parking={parked} outwardPre={ObserveValue(outwardSum/Math.Max(1,observed))} outwardPost={ObserveValue(postOutwardSum/Math.Max(1,observed))} speed={ObserveValue(observeForward/Math.Max(1,observed))} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R}"));
                releaseSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ObserveThrottleScale:R},{tuning.ObserveSteerGain:R},{observed},{corrected},{ObserveValue(outwardSum/Math.Max(1,observed))},{ObserveValue(outwardPeak)},{ObserveValue(observeYaw/Math.Max(1,observed))},{ObserveValue(observeForward/Math.Max(1,observed))},{policy.Sustains},{result.DriftSeconds:R}"));
                marginCsv.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{tuning.ProactiveReleaseSpeed:R},{proactive},{parked},{observed},{policy.Sustains},{result.DriftSeconds:R},{driver.Progress:R}"));
                if(profile>=5)Console.WriteLine(FormattableString.Invariant($"DRIFT MARGIN | {course} fixture={(rollingApproach?1:0)} profile={profile} threshold={tuning.ProactiveReleaseSpeed:R} releases={proactive} parking={parked} observe={observed} sustain={policy.Sustains} qualified={result.DriftSeconds:R} progress={driver.Progress:R} outwardMean={ObserveValue(outwardSum/Math.Max(1,observed))} forwardMean={ObserveValue(observeForward/Math.Max(1,observed))}"));
                // Each tick has its own fixed origin; sum magnitudes only
                // as a normalized error metric, never as cumulative angular momentum.
                double normalized=sumAbsResidual/Math.Max(1,sumAbsTraction);
                Require(normalized<.003,"Flat orbital residual aggregate budget");
                closureSummary.WriteLine(FormattableString.Invariant($"{course},{(rollingApproach?1:0)},{profile},{count},{peakResidual:R},{sumAbsResidual:R},{sumAbsTraction:R},{normalized:R}"));
                maxYawResidual=Math.Max(maxYawResidual,peakResidual);totalAbsYawResidual+=sumAbsResidual;totalAbsTractionYaw+=sumAbsTraction;
                if(profile>=38)
                {
                    bool rejected=false;try{rig.SeedResearchRollingSpin();}catch(InvalidOperationException){rejected=true;}
                    Require(rejected,"Spin seed unavailable after stepping");
                }
                session.Reset();
                Require(!rig.LastOrbitalYawAudit.Captured&&!rig.LastOrbitalYawAudit.Eligible,"Orbital audit reset");
                Require(session.Steering==0,"Steering reset");
                for(int w=0;w<4;w++)Require(session.LastWheelSteerCommandDegrees((RefinedSuspensionSupport.Corner)w)==0,"Wheel command reset");
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;var q=rig.LastTransferYaw(c);
                    Require(rig.LastTireYaw(c).Slices==0&&q.Body.sqrMagnitude==0&&q.Hub.sqrMagnitude==0&&
                        q.BodyYaw==0&&q.HubYaw==0,"Yaw and transfer ledger reset");
                }
                rig.CaptureTireYawLedger=false;session.Step(new RefinedSpatialDrivingSession.Input());
                Require(!rig.LastOrbitalYawAudit.Captured,"Disabled orbital audit");
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;var q=rig.LastTransferYaw(c);
                    Require(rig.LastTireYaw(c).Slices==0&&q.Body.sqrMagnitude==0&&q.Hub.sqrMagnitude==0&&
                        q.BodyYaw==0&&q.HubYaw==0,"Disabled yaw and transfer capture");
                }
                attempts+=policy.Attempts;sustains+=policy.Sustains;pulseTicks+=parked;observeTicks+=observed;totalParking+=parkingLoss;trials++;
            }
        }
        Require(parityTicks==96&&totalAbsTractionYaw>0,"Orbital yaw audit coverage");
        Console.WriteLine($"VECTOR LAB ORBITAL YAW PASS | {parityTicks} parity ticks | {ticks} flat audit ticks | max residual {maxYawResidual:R} Nms | normalized {totalAbsYawResidual/totalAbsTractionYaw:R}");
        Require(trials==241&&ticks>=241&&ticks<=241*horizon&&wheelSamples==4*ticks&&attempts>0&&pulseTicks>0&&totalParking>0,"Tuning actual vehicle coverage");
        Require(releaseChecks==16&&enhancedObserveTicks>0&&correctedObserveTicks>0,"Actual enhanced observation coverage");
        Require(marginChecks==23,"Proactive release policy coverage");
        Require(splitSteerChecks==147&&actualPulseStarts>0&&actualPulseStarts+zeroPulseObservations<=attempts,"Split steer policy and actual pulse accounting");
        Require(polarityChecks==17&&polarityMatched==64&&polarityObserved>0&&reverseCorrectedTicks>0,"Observation polarity policy and actual matched coverage");
        Require(durationChecks==24&&durationMatched==8&&durationPrefixTicks>0&&durationExtendedTicks>0,"Observation duration checks and actual matched extension coverage");
        Require(componentChecks==24&&componentMatched==8&&slipOnlyTicks>0&&yawOnlyTicks>0,"Component isolation and actual matched coverage");
        Require(capChecks==35&&capMatched==8&&legacySaturatedTicks>0&&experimentalCapTicks>0,"Cap checks and actual matched coverage");
        Require(actuatorAuditTicks==ticks&&actuatorLimitedTicks>0&&actuatorMatchedTicks>0,"Steering actuator actual coverage");
        Require(rateChecks==23&&rateMatched==8&&rateOverrideTicks>0&&rateChangedAngleTicks>0,"Research steering rate checks and matched actual coverage");
        Require(taperChecks==23&&taperMatched==8&&taperPrefixTotal>0&&taperActualTicks>0,"Taper checks and actual matched fade coverage");
        Require(motionChecks==12&&motionAuditTicks>0&&motionFullWindows>0&&motionReferenceWindows==4,"Signed slip motion diagnostic coverage");
        Require(travelChecks==8&&travelAuditedTicks+travelExcludedTicks==motionAuditTicks+motionExcludedTicks&&travelAuditedTicks>0&&travelCompleteWindows>0&&travelReferenceWindows==4,"Travel attribution actual coverage");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE TRAVEL IMPULSE PASS | {travelChecks} checks | {travelAuditedTicks} audited ticks | {travelExcludedTicks} excluded ticks | {travelCompleteWindows} complete windows | {travelReferenceWindows} reference windows | max closure {travelMaxClosure:R} deg | max unassigned horizontal impulse {travelMaxOtherImpulse:R} Ns");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE SLIP MOTION PASS | {motionChecks} checks | {motionAuditTicks} audited ticks | {motionExcludedTicks} excluded ticks | {motionFullWindows} complete windows | {motionReferenceWindows} reference windows | max closure {maxMotionClosure:R} deg");
        Require(lateGainChecks==39&&gainMatched==8&&gainPrefixTotal>0&&gainActualTicks>0,"Late gain checks and actual matched switch coverage");
        Require(earlyGainMatched==8&&earlyGainPrefixTotal>0&&earlyGainBoostedTotal>0&&gainTimingWindows==20,"Earlier gain timing and sign diagnostic coverage");
        Require(preparationComparisons==8&&preparationReferenceWindows==4&&preparationPrefixTicks>0&&preparationActualTicks>0,"Preparation duration matched coverage");
        Require(releaseMatrixPairs==16&&releaseMatrixReferenceCount==8&&releaseMatrixPrefixTicks>0,"Preparation/release matrix matched coverage");
        Require(stageSteerPairs==16&&stageSteerPulsePairs==8&&stageSteerPreparationPairs==8&&stageSteerReferenceCount==4&&stageSteerPrefixTicks>0&&stageSteerCommandTicks>0,"Entry steer stage matched coverage");
        Require(entryActuatorSummaries==40&&entryActuatorRows>0&&entryActuatorChanged==stageSteerCommandTicks&&entryActuatorChanged==entryActuatorMasked+entryActuatorEffective,"Entry actuator aggregate coverage");
        Require(prepRatePairs==8&&prepRateReferences==4&&prepRateOverrideTotal>0&&prepRateChangedTotal>0,"Preparation steering rate matched coverage");
        Require(seedSpeedReferences==4&&seedSpeedVariants==8&&seedSpeedPrepared<=seedSpeedVariants&&seedSpeedInitiated<=seedSpeedVariants&&seedSpeedObserved<=seedSpeedVariants,"Seed speed comparison coverage");
        Require(approachAuditTrials==89&&approachAuditTicks>0&&approachAuditEligible>0&&approachAuditNeverPrepared==89-(4+seedSpeedPrepared+spinSeedPrepared+stabilizePrepared+throttlePrepared+approachBrakePrepared+rollingObservePrepared+rollingComponentPrepared+rollingTaperPrepared+rollingDurationPrepared+rollingPulsePrepared+rollingPreparePrepared+pulseBudgetPrepared+shortThrottlePrepared+shortRatePrepared),"Approach gate audit coverage");
        Require(spinSeedReferences==12&&spinSeedVariants==12&&spinSeedPrepared<=spinSeedVariants&&spinSeedObserved<=spinSeedVariants&&spinSeedEnergyTotal>0,"Rolling spin seed comparison coverage");
        Require(stabilizeReferences==12&&stabilizeVariants==12&&stabilizePrepared<=stabilizeVariants&&stabilizeObserved<=stabilizeVariants&&stabilizeChanges>0,"Approach stabilization actual comparison coverage");
        Require(throttleReferences==12&&throttleVariants==12&&throttlePrepared<=throttleVariants&&throttleObserved<=throttleVariants&&throttleCuts>0,"Approach throttle actual comparison coverage");
        Require(approachBrakeReferences==3&&approachBrakeVariants==3&&approachBrakePrepared<=3&&approachBrakeObserved<=3&&approachBrakeApplied>0&&approachBrakeLossTotal>0,"Approach brake actual comparison coverage");
        Require(rollingObserveReferences==2&&rollingObservePairs==4&&rollingObserveMatchedTicks>0&&rollingObserveChanged>0,"Rolling observation throttle matched coverage");
        Require(rollingComponentReferences==2&&rollingComponentPairs==6&&rollingComponentPrefix>0&&rollingComponentTicks>0,"Rolling observation component matched coverage");
        Require(rollingTaperReferences==2&&rollingTaperPairs==4&&rollingTaperPrefix>0&&rollingTaperReduced>0,"Rolling observation taper matched coverage");
        Require(rollingDurationReferences==2&&rollingDurationPairs==4&&rollingDurationPrefix>0,"Rolling observation duration matched coverage");
        Require(rollingPulseReferences==2&&rollingPulsePairs==4&&rollingPulseMatched>0&&rollingPulseCommands>0,"Rolling entry pulse matched comparison coverage");
        Require(shortRateReferences==2&&shortRatePairs==4&&shortRatePrepTicks>0&&shortRatePulseTicks>0&&shortRateEligibleTotal>0&&shortRateEffectiveTotal>0,"Short pulse observation steering rate matched and locally effective coverage");
        Console.WriteLine($"VECTOR LAB DRIFT SHORT PULSE STEERING RATE PASS | {shortRateReferences} references | {shortRatePairs} matched pairs | {shortRatePrepTicks} exact preparation ticks | {shortRatePulseTicks} exact parking ticks | {shortRateEligibleTotal} eligible rate ticks | {shortRateEffectiveTotal} locally effective ticks");
        Require(shortThrottleReferences==2&&shortThrottlePairs==4&&shortThrottlePrepTicks>0&&shortThrottlePulseTicks>0&&shortThrottleIncreased>0,"Short pulse observation throttle matched and increased coverage");
        Console.WriteLine($"VECTOR LAB DRIFT SHORT PULSE THROTTLE PASS | {shortThrottleReferences} references | {shortThrottlePairs} matched pairs | {shortThrottlePrepTicks} exact preparation ticks | {shortThrottlePulseTicks} exact parking ticks | {shortThrottleIncreased} increased pedal ticks");
        Require(pulseBudgetReferences==2&&pulseBudgetPairs==4&&pulseBudgetPrefix>0&&pulseBudgetShorter>0,"Rolling pulse duration matched and shortened coverage");
        Console.WriteLine($"VECTOR LAB DRIFT ROLLING PULSE DURATION PASS | {pulseBudgetReferences} references | {pulseBudgetPairs} matched pairs | {pulseBudgetPrefix} exact shared parking ticks | {pulseBudgetShorter} shortened windows");
        Require(rollingPrepareReferences==2&&rollingPreparePairs==4&&rollingPrepareTicksTotal>0&&rollingPrepareChangedTotal>0,"Rolling entry preparation matched comparison coverage");
        Console.WriteLine($"VECTOR LAB DRIFT ROLLING ENTRY PREPARATION PASS | {rollingPrepareReferences} references | {rollingPreparePairs} matched pairs | {rollingPrepareTicksTotal} preparation ticks | {rollingPrepareChangedTotal} changed requests | {rollingPrepareEffectiveTotal} locally effective angles");
        Console.WriteLine($"VECTOR LAB DRIFT ROLLING ENTRY PULSE PASS | {rollingPulseReferences} references | {rollingPulsePairs} matched pairs | {rollingPulseMatched} exact preparation ticks | {rollingPulseCommands} changed requests | {rollingPulseEffective} locally effective angles");
        Console.WriteLine($"VECTOR LAB DRIFT ROLLING OBSERVE DURATION PASS | {rollingDurationReferences} references | {rollingDurationPairs} matched pairs | {rollingDurationPrefix} exact original ticks | {rollingDurationExtra} extension ticks");
        Console.WriteLine($"VECTOR LAB DRIFT ROLLING OBSERVE TAPER PASS | {rollingTaperReferences} references | {rollingTaperPairs} matched pairs | {rollingTaperPrefix} exact full-strength ticks | {rollingTaperReduced} tapered ticks");
        Console.WriteLine($"VECTOR LAB DRIFT ROLLING OBSERVE COMPONENTS PASS | {rollingComponentReferences} references | {rollingComponentPairs} matched pairs | {rollingComponentPrefix} exact preparation ticks | {rollingComponentTicks} observation ticks");
        Console.WriteLine($"VECTOR LAB DRIFT ROLLING OBSERVE THROTTLE PASS | {rollingObserveReferences} references | {rollingObservePairs} matched pairs | {rollingObserveMatchedTicks} exact preparation ticks | {rollingObserveChanged} changed pedal ticks");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY APPROACH BRAKE PASS | {approachBrakeReferences} references | {approachBrakeVariants} variants | {approachBrakeApplied} brake ticks | {approachBrakeLossTotal:R} J total brake loss on intervention ticks | {approachBrakePrepared} prepared | {approachBrakeObserved} observed");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY APPROACH THROTTLE PASS | {throttleReferences} references | {throttleVariants} variants | {throttleCuts} throttle cut ticks | {throttlePrepared} prepared | {throttleObserved} observed");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY APPROACH STABILIZATION PASS | {stabilizeReferences} references | {stabilizeVariants} variants | {stabilizeChanges} changed commands | {stabilizePrepared} prepared | {stabilizeObserved} observed");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY ROLLING SPIN PASS | {spinSeedReferences} references | {spinSeedVariants} variants | {spinSeedPrepared} prepared | {spinSeedObserved} observed | {spinSeedEnergyTotal:R} J initial rotational energy");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY APPROACH GATES PASS | {approachAuditTrials} trials | {approachAuditTicks} approach ticks | {approachAuditEligible} eligible transitions | {approachAuditNeverPrepared} never prepared");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY SEED SPEED PASS | {seedSpeedReferences} references | {seedSpeedVariants} variants | {seedSpeedPrepared} prepared | {seedSpeedInitiated} initiated | {seedSpeedObserved} observed");
        Console.WriteLine($"VECTOR LAB DRIFT PREPARATION STEERING RATE PASS | {prepRatePairs} matched initial pairs | {prepRateOverrideTotal} override ticks | {prepRateChangedTotal} changed angle ticks | {prepRateObserved} variants reached observation");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY ACTUATOR PASS | {entryActuatorRows} ticks | {entryActuatorSummaries} phase summaries | {entryActuatorChanged} changed requests | {entryActuatorMasked} masked | {entryActuatorEffective} effective");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY STEER STAGE PASS | {stageSteerPairs} matched initial pairs | {stageSteerPulsePairs} pulse-only pairs | {stageSteerPreparationPairs} preparation-only pairs | {stageSteerPrefixTicks} exact preparation ticks | {stageSteerCommandTicks} additional steer command ticks | {stageSteerObserved} variants reached observation");
        Console.WriteLine($"VECTOR LAB DRIFT PREPARATION RELEASE MATRIX PASS | {releaseMatrixPairs} matched initiation pairs | {releaseMatrixPrefixTicks} exact preparation ticks | {releaseMatrixObserved} variants reached observation | {releaseMatrixPulseRestored} variants restored a parking pulse relative to their reference");
        Console.WriteLine($"VECTOR LAB DRIFT PREPARATION DURATION PASS | {preparationComparisons} matched pairs | {preparationPrefixTicks} exact preparation prefix ticks | {preparationActualTicks} variant preparation ticks | {preparationObservedVariants} variants reached observation");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE GAIN TIMING PASS | {earlyGainMatched} additional matched pairs | {earlyGainPrefixTotal} exact prefix ticks | {earlyGainBoostedTotal} boosted ticks | {gainTimingWindows} sign diagnostic windows");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE LATE GAIN PASS | {lateGainChecks} checks | {gainMatched} matched pairs | {gainPrefixTotal} exact prefix ticks | {gainActualTicks} boosted ticks");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE TAPER PASS | {taperChecks} checks | {taperMatched} matched pairs | {taperPrefixTotal} exact prefix ticks | {taperActualTicks} tapered ticks");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE STEERING RATE PASS | {rateChecks} checks | {rateMatched} matched first actuator states | {rateOverrideTicks} override ticks | {rateChangedAngleTicks} changed angle ticks");
        Console.WriteLine($"VECTOR LAB DRIFT STEERING ACTUATOR PASS | {actuatorAuditTicks} audited ticks | {actuatorLimitedTicks} rate-limited observation ticks | {actuatorMatchedTicks} matched ticks | {actuatorMaskedTicks} different requests with same actual angle | {actuatorDivergedTicks} different actual angles");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE CAP PASS | {capChecks} checks | {capMatched} matched observations | {legacySaturatedTicks} legacy saturated ticks | {experimentalCapTicks} experimental observation ticks");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE COMPONENTS PASS | {componentChecks} checks | {componentMatched} matched observations | {slipOnlyTicks} slip-only corrected ticks | {yawOnlyTicks} yaw-only corrected ticks");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE DURATION PASS | {durationChecks} checks | {durationMatched} matched pairs | {durationPrefixTicks} exact prefix ticks | {durationExtendedTicks} extension ticks");
        Console.WriteLine($"VECTOR LAB DRIFT OBSERVE POLARITY PASS | {polarityChecks} checks | {polarityMatched} matched first-observe states | {polarityObserved} observed comparisons | {reverseCorrectedTicks} reversed correction ticks");
        Console.WriteLine($"VECTOR LAB DRIFT SPLIT STEER PASS | {splitSteerChecks} checks | {actualPulseStarts} commanded pulse starts | {zeroPulseObservations} zero-pulse observations");
        Console.WriteLine($"VECTOR LAB DRIFT MARGIN PASS | {marginChecks} checks | {proactiveReleases} actual proactive releases (diagnostic only)");
        Console.WriteLine($"VECTOR LAB DRIFT RELEASE PASS | {releaseChecks} checks | {enhancedObserveTicks} enhanced observation ticks | {correctedObserveTicks} corrected ticks");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY TUNING PASS | {pure} policy steps | {trials} trials | {ticks} ticks | {attempts} attempts | {sustains} sustain | {pulseTicks} parking ticks | {observeTicks} observation ticks | {totalParking:R} J parking | {wheelSamples} tire samples | {lowSpeedReleases} low-speed releases");
    }

    private static void SpatialDriftEntryChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        const float dt=RefinedSpatialDrivingSession.Dt;
        var policy=new SpatialDriftEntry();
        int pure=0;
        foreach(int sign in new[]{-1,1})
        {
            double bend=sign*.07;
            var plan=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(.5f,0,0,sign*.3f),
                Vector3.forward,8,3,.07,0,false);
            RefinedSpatialDrivingSession.Input Step(double speed=7,double slip=0,double yaw=0,bool enabled=true,
                bool healthy=true,bool running=true,bool parking=true)
            {
                pure++;
                return policy.Step(dt,plan,bend,speed,Math.Tan(slip*Math.PI/180)*speed,yaw,1,
                    enabled,healthy,running,parking);
            }
            policy.Reset();
            Require(!Step(parking:false).ParkingBrake&&policy.Attempts==0,"Parking capability guard");
            Require(!Step(speed:5).ParkingBrake&&policy.Attempts==0,"Entry speed guard");
            Require(!Step(running:false).ParkingBrake&&policy.Attempts==0,"Approach guard");
            Require(!Step(enabled:false).ParkingBrake&&policy.Attempts==0,"Disabled entry identity");
            var entry=Step();
            Require(entry.ParkingBrake&&!entry.Gas&&!entry.Brake&&policy.Attempts==1&&
                policy.State==SpatialDriftEntry.Phase.Initiate&&Math.Sign(entry.Steer)==sign,"Entry pulse");
            var sustain=Step(slip:-sign*12,yaw:sign*.4);
            Require(!sustain.ParkingBrake&&policy.State==SpatialDriftEntry.Phase.Sustain&&policy.Sustains==1,"Compatible slip releases pulse");
            var recovery=Step(slip:-sign*38,yaw:sign*1.6);
            Require(!recovery.ParkingBrake&&!recovery.Gas&&policy.State==SpatialDriftEntry.Phase.Recover&&policy.Recoveries==1,"Excessive slide recovery");
            for(int k=0;k<30;k++)Require(!Step().ParkingBrake,"Recovery dwell");
            Require(policy.State==SpatialDriftEntry.Phase.Cooldown,"Stable recovery cooldown");
            for(int k=0;k<60;k++)Require(!Step().ParkingBrake,"Cooldown prevents immediate re-entry");
            policy.Reset();
            int pulse=0;
            for(int k=0;k<40;k++)
            {
                var input=Step();
                if(input.ParkingBrake)pulse++;
                Require(!input.ParkingBrake||!input.Gas&&!input.Brake,"Pulse exclusivity");
            }
            Require(pulse>0&&pulse*dt<=SpatialDriftEntry.EntryMaximumSeconds+1e-8&&policy.Attempts==1&&
                policy.Sustains==0&&policy.Recoveries==1,"Entry timeout and bounded duration");
            policy.Reset();Step();
            Require(Step(healthy:false).Brake&&policy.State==SpatialDriftEntry.Phase.Invalid,"Damage cancels pulse");
            Require(Step().Brake&&policy.State==SpatialDriftEntry.Phase.Invalid,"Invalid latch");
            Require(!Step(enabled:false).Brake&&policy.State==SpatialDriftEntry.Phase.Approach&&policy.Attempts==0,"Disabled reset");
            policy.Reset();Step();
            Require(!Step(running:false).ParkingBrake&&policy.State==SpatialDriftEntry.Phase.Recover,"Course guard releases parking");
            policy.Reset();Step();
            var service=new SpatialCourseDriver.Plan(new RefinedSpatialDrivingSession.Input(0,0,.7f,0),
                Vector3.forward,8,3,.07,0,false);
            var brake=policy.Step(dt,service,bend,7,0,0,1,true,true,true,true);
            pure++;
            Require(brake.BrakePedal==.7f&&!brake.ParkingBrake,"Service brake priority");
        }
        const int shortHorizon=240;
        int horizon=extended?5400:shortHorizon,trials=0,ticks=0,pulseTicks=0,attempts=0,sustains=0,recoveries=0,completed=0;
        double totalParking=0;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-drift-entry-"+(extended?"extended":"ci");
        using var csv=new StreamWriter(prefix+"-ticks.csv");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var paired=new StreamWriter(prefix+"-paired.csv");
        csv.WriteLine("course,entry_fixture,automatic,tick,phase,phase_s,attempts,progress_m,forward_m_s,lateral_m_s,yaw_rad_s,steer,gas,service_brake,parking,parking_loss_j,brake_loss_j,qualified,distance_m");
        summary.WriteLine("course,entry_fixture,automatic,outcome,ticks,gates,progress_m,attempts,sustains,recoveries,parking_ticks,parking_loss_j,qualified_s,peak_slip_deg,mean_distance_m");
        paired.WriteLine("course,entry_fixture,progress_delta_m,qualified_delta_s,mean_distance_delta_m,attempts,sustains,recoveries,parking_loss_j");
        foreach(var course in new[]{RefinedDrivingTrack.DriftCourse.Skidpad,RefinedDrivingTrack.DriftCourse.FigureEight,RefinedDrivingTrack.DriftCourse.Slalom})
        foreach(bool entry in new[]{false,true})
        {
            double baseProgress=0,baseQualified=0,baseMean=0;
            foreach(bool automatic in new[]{false,true})
            {
                var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course);
                var driver=new SpatialCourseDriver(track);var metrics=new SpatialDriftMetrics();policy.Reset();
                var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(),
                    experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,
                    experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
                    experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                    experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalEsc:true,experimentalTcs:true,
                    experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,experimentalDriftMode:true);
                var rig=session.Rig;
                // Matched entry fixture starts at the observed route entry,
                // but never seeds lateral velocity or yaw.
                var offset=entry?track.CoursePoint(0)-session.Center:Vector3.zero;offset.y=0;
                driver.Sample(session.Center+offset,dt,true);
                var seed=Vector3.forward*(entry?7:5);
                for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
                var priorHeading=session.Heading;double yaw=0,parkingLoss=0,sum=0,loss=0,cooled=0;
                int count=0,parked=0,streak=0;
                for(int k=0;k<horizon;k++)
                {
                    var center=session.Center;var heading=session.Heading;var before=rig.Momentum();
                    var v=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(v,heading),side=Vector3.Dot(v,Vector3.Cross(Vector3.up,heading));
                    double rearGrip=.5*(rig.SlidingGripFactor(RefinedSuspensionSupport.Corner.RearLeft)+rig.SlidingGripFactor(RefinedSuspensionSupport.Corner.RearRight));
                    bool healthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(center+offset);
                    double progress=driver.Progress;
                    var plan=driver.AdaptiveCommand(center+offset,heading,forward);
                    var input=policy.Step(dt,plan,driver.ActiveSignedCurvature,forward,side,yaw,rearGrip,
                        automatic,healthy,driver.State==SpatialCourseDriver.Status.Running,true);
                    Require((rig.Momentum()-before).sqrMagnitude==0&&(session.Center-center).sqrMagnitude==0&&driver.Progress==progress&&
                        input.ThrottlePedal>=0&&input.ThrottlePedal<=1&&input.BrakePedal>=0&&input.BrakePedal<=1&&
                        input.Steer>=-1&&input.Steer<=1&&!input.Reverse&&!(input.Gas&&input.Brake),"Entry command bounds");
                    if(!automatic)Require(!input.ParkingBrake&&input.Steer==plan.Input.Steer&&input.ThrottlePedal==plan.Input.ThrottlePedal&&
                        input.BrakePedal==plan.Input.BrakePedal,"Disabled entry parity");
                    if(input.ParkingBrake)
                    {
                        parked++;streak++;
                        Require(automatic&&policy.State==SpatialDriftEntry.Phase.Initiate&&!input.Gas&&!input.Brake&&
                            streak*dt<=SpatialDriftEntry.EntryMaximumSeconds+1e-8,"Actual pulse budget");
                    }
                    else streak=0;
                    var t=session.Step(input);
                    bool postHealthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(session.Center+offset);
                    driver.Sample(session.Center+offset,dt,postHealthy);
                    var currentHeading=session.Heading;var currentV=rig.Solver.Momentum()/rig.SprungMass;
                    double distance=track.CourseDistance(session.Center+offset);
                    metrics.Sample(dt,true,Vector3.Dot(currentV,currentHeading),Vector3.Dot(currentV,Vector3.Cross(Vector3.up,currentHeading)),distance,postHealthy);
                    double residual=(rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                    double heat=0;for(int w=0;w<4;w++)heat+=rig.LastBrakeThermal((RefinedSuspensionSupport.Corner)w).Input;
                    double park=rig.LastMechanicalParkingLoss;parkingLoss+=park;sum+=distance;
                    loss+=rig.LastLsdCondition.Input;cooled+=rig.LastLsdCondition.Cooled;
                    Require(Finite(residual)&&residual<.2&&Finite(distance)&&t.MaxAngularResidual<1e-6&&t.MaxDifferentialResidual<1e-6&&
                        t.DifferentialLoss>=0&&rig.LastLsdCondition.Input==t.DifferentialLoss&&Math.Abs(rig.LsdCondition.Heat-loss+cooled)<1e-5&&
                        park>=0&&park<=t.BrakeLoss+1e-8&&(input.ParkingBrake||park==0)&&Math.Abs(heat-t.BrakeLoss)<1e-5&&
                        driver.Progress>=progress&&driver.Progress<=driver.Length,"Entry mechanical and thermal ledger");
                    csv.WriteLine(FormattableString.Invariant($"{course},{(entry?1:0)},{(automatic?1:0)},{k+1},{policy.State},{policy.PhaseSeconds:R},{policy.Attempts},{driver.Progress:R},{forward:R},{side:R},{yaw:R},{input.Steer:R},{input.ThrottlePedal:R},{input.BrakePedal:R},{(input.ParkingBrake?1:0)},{park:R},{t.BrakeLoss:R},{(metrics.LastQualified?1:0)},{distance:R}"));
                    yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(priorHeading,currentHeading),Vector3.up),Vector3.Dot(priorHeading,currentHeading))/dt;
                    priorHeading=currentHeading;Require(Finite(yaw),"Committed yaw sample");
                    ticks++;count++;
                    if(driver.State==SpatialCourseDriver.Status.Complete||driver.State==SpatialCourseDriver.Status.Invalid)break;
                }
                var result=metrics.Drift;
                bool complete=driver.State==SpatialCourseDriver.Status.Complete;
                if(complete){completed++;Require(driver.PassedGates==driver.GateCount&&driver.Progress==driver.Length,"Completion evidence");}
                string outcome=complete?"complete":driver.State==SpatialCourseDriver.Status.Invalid?"invalid":"timeout";
                Require(count>0&&result.Ticks==count&&policy.Sustains<=policy.Attempts&&policy.Recoveries<=policy.Attempts&&
                    (automatic||policy.Attempts==0&&parked==0&&parkingLoss==0),"Entry trial accounting");
                double mean=sum/count;
                summary.WriteLine(FormattableString.Invariant($"{course},{(entry?1:0)},{(automatic?1:0)},{outcome},{count},{driver.PassedGates},{driver.Progress:R},{policy.Attempts},{policy.Sustains},{policy.Recoveries},{parked},{parkingLoss:R},{result.DriftSeconds:R},{result.PeakSlip:R},{mean:R}"));
                if(!automatic){baseProgress=driver.Progress;baseQualified=result.DriftSeconds;baseMean=mean;}
                else paired.WriteLine(FormattableString.Invariant($"{course},{(entry?1:0)},{driver.Progress-baseProgress:R},{result.DriftSeconds-baseQualified:R},{mean-baseMean:R},{policy.Attempts},{policy.Sustains},{policy.Recoveries},{parkingLoss:R}"));
                attempts+=policy.Attempts;sustains+=policy.Sustains;recoveries+=policy.Recoveries;pulseTicks+=parked;totalParking+=parkingLoss;trials++;
            }
        }
        Require(trials==12&&ticks>=12&&ticks<=12*horizon&&attempts>0&&pulseTicks>0&&totalParking>0,"Actual mechanical entry coverage");
        Console.WriteLine($"VECTOR LAB DRIFT ENTRY PASS | {pure} policy steps | {trials} trials | {ticks} ticks | {attempts} attempts | {sustains} sustain | {recoveries} recovery | {pulseTicks} parking ticks | {totalParking:R} J parking | {completed} completed");
    }

    private static void SpatialDriftFeedbackChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        int pure=0,tracking=0,recovering=0;
        var baseline=new RefinedSpatialDrivingSession.Input(.5f,0,0,.3f);
        foreach(double bend in new[]{-.1,0,.1})
        foreach(double speed in new[]{-3d,0,6,8,12,20})
        foreach(double angle in new[]{-45d,-20,-12,-6,0,6,12,20,45})
        foreach(double yaw in new[]{-2d,-.5,0,.5,2})
        foreach(double grip in new[]{.3,1d})
        {
            double lateral=Math.Abs(speed)*Math.Tan(angle*Math.PI/180);
            var a=SpatialDriftFeedback.Evaluate(baseline,bend,speed,lateral,yaw,grip,true,true,true);
            var mirrored=new RefinedSpatialDrivingSession.Input(.5f,0,0,-.3f);
            var b=SpatialDriftFeedback.Evaluate(mirrored,-bend,speed,-lateral,-yaw,grip,true,true,true);
            Require(a.State==b.State&&Math.Abs(a.Input.Steer+b.Input.Steer)<1e-6&&
                Math.Abs(a.Input.ThrottlePedal-b.Input.ThrottlePedal)<1e-6&&Math.Abs(a.Correction)<=SpatialDriftFeedback.MaximumCorrection+1e-10&&
                Math.Abs(a.TargetSlip+b.TargetSlip)<1e-10&&Math.Abs(a.TargetYaw+b.TargetYaw)<1e-10&&
                a.Input.ThrottlePedal>=0&&a.Input.ThrottlePedal<=1&&a.Input.Steer>=-1&&a.Input.Steer<=1&&
                !a.Input.ParkingBrake&&!a.Input.Reverse&&!(a.Input.Gas&&a.Input.Brake),"Feedback bounds and mirror parity");
            var disabled=SpatialDriftFeedback.Evaluate(baseline,bend,speed,lateral,yaw,grip,false,true,true);
            Require(disabled.State==SpatialDriftFeedback.Phase.Base&&disabled.Input.ThrottlePedal==baseline.ThrottlePedal&&
                disabled.Input.Steer==baseline.Steer&&disabled.Input.BrakePedal==baseline.BrakePedal,"Disabled identity");
            if(a.State==SpatialDriftFeedback.Phase.Tracking)
            {
                Require(a.Slip*a.TargetSlip>0&&Math.Abs(a.TargetSlip*180/Math.PI-(-Math.Sign(bend)*12))<1e-10&&
                    a.ThrottleFactor>=.25&&a.ThrottleFactor<=1.2,"Signed slip target");
                tracking++;
            }
            if(a.State==SpatialDriftFeedback.Phase.Recovery)
            {Require(!a.Input.Gas&&a.ThrottleFactor==0,"Recovery cuts propulsion");recovering++;}
            pure++;
        }
        Require(tracking>0&&recovering>0&&pure==1620,"Pure feedback coverage");
        var invalid=SpatialDriftFeedback.Evaluate(baseline,.1,8,double.NaN,0,1,true,true,true);
        Require(invalid.State==SpatialDriftFeedback.Phase.Invalid&&invalid.Input.Brake&&!invalid.Input.Gas,"Invalid sensor interlock");
        Require(SpatialDriftFeedback.Evaluate(baseline,.1,8,-2,0,1,true,false,true).Input.Brake,"Damage interlock");
        Require(SpatialDriftFeedback.Evaluate(baseline,.1,8,-2,0,1,true,true,false).Input.Steer==baseline.Steer,"Gate recovery priority");
        var braking=new RefinedSpatialDrivingSession.Input(0,0,.4f,.2f);
        Require(SpatialDriftFeedback.Evaluate(braking,.1,8,-2,0,1,true,true,true).Input.BrakePedal==.4f,"Service brake priority");
        var coast=new RefinedSpatialDrivingSession.Input(0,0,0,.2f);
        Require(!SpatialDriftFeedback.Evaluate(coast,.1,8,-1,0,1,true,true,true).Input.Gas,"No throttle bypass");
        const float dt=RefinedSpatialDrivingSession.Dt;
        int horizon=extended?5400:240,trials=0,ticks=0,activeTicks=0,recoveryTicks=0,completed=0;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-drift-feedback-"+(extended?"extended":"ci");
        using var csv=new StreamWriter(prefix+"-ticks.csv");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var paired=new StreamWriter(prefix+"-paired.csv");
        csv.WriteLine("course,entry_seed,feedback,tick,state,phase,progress_m,forward_m_s,lateral_m_s,prior_yaw_rad_s,prior_rear_grip,slip_rad,target_slip_rad,target_yaw_rad_s,steer_correction,throttle_factor,steer,gas,brake,distance_m,qualified,lsd_loss_j");
        summary.WriteLine("course,entry_seed,feedback,outcome,ticks,gates,progress_m,qualified_s,peak_slip_deg,mean_distance_m,tracking_ticks,recovery_ticks,mean_tracking_slip_error_deg,lsd_loss_j");
        paired.WriteLine("course,entry_seed,baseline_outcome,feedback_outcome,progress_delta_m,qualified_delta_s,mean_distance_delta_m,tracking_ticks,recovery_ticks");
        foreach(var course in new[]{RefinedDrivingTrack.DriftCourse.Skidpad,RefinedDrivingTrack.DriftCourse.FigureEight,RefinedDrivingTrack.DriftCourse.Slalom})
        foreach(bool entry in new[]{false,true})
        {
            double baselineProgress=0,baselineQualified=0,baselineMean=0;
            string baselineOutcome="";
            foreach(bool feedback in new[]{false,true})
            {
                var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course);
                var driver=new SpatialCourseDriver(track);var metrics=new SpatialDriftMetrics();
                var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(),
                    experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,
                    experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
                    experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                    experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalEsc:true,experimentalTcs:true,
                    experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,experimentalDriftMode:true);
                var rig=session.Rig;
                // The entry fixture translates the virtual route into the
                // spawn frame on uniform flat ground. Only the observer sees
                // the offset; physics and player courses remain unchanged.
                var offset=entry?track.CoursePoint(0)-session.Center:Vector3.zero;offset.y=0;
                driver.Sample(session.Center+offset,dt,true);
                double sign=Math.Sign(driver.ActiveSignedCurvature);
                var seed=entry?Vector3.forward*8-Vector3.right*(float)(sign*1.7):Vector3.forward*5;
                for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
                var priorHeading=session.Heading;double yaw=0,loss=0,cooled=0,sum=0,error=0;
                int count=0,tracked=0,recovered=0;
                for(int k=0;k<horizon;k++)
                {
                    var center=session.Center;var heading=session.Heading;var before=rig.Momentum();
                    var v=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(v,heading),side=Vector3.Dot(v,Vector3.Cross(Vector3.up,heading));
                    double rearGrip=.5*(rig.SlidingGripFactor(RefinedSuspensionSupport.Corner.RearLeft)+rig.SlidingGripFactor(RefinedSuspensionSupport.Corner.RearRight));
                    bool healthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(center+offset);
                    double progress=driver.Progress;
                    var plan=driver.AdaptiveCommand(center+offset,heading,forward);
                    var p=driver.DriftFeedbackCommand(center+offset,heading,forward,side,yaw,rearGrip,feedback,healthy);
                    var input=p.Input;
                    Require((rig.Momentum()-before).sqrMagnitude==0&&(session.Center-center).sqrMagnitude==0&&driver.Progress==progress&&
                        input.ThrottlePedal>=0&&input.ThrottlePedal<=1&&input.BrakePedal>=0&&input.BrakePedal<=1&&
                        input.Steer>=-1&&input.Steer<=1&&!input.Reverse&&!input.ParkingBrake&&!(input.Gas&&input.Brake),"Read-only feedback command");
                    if(!feedback||p.State==SpatialDriftFeedback.Phase.Base)
                        Require(input.Steer==plan.Input.Steer&&input.ThrottlePedal==plan.Input.ThrottlePedal&&
                            input.BrakePedal==plan.Input.BrakePedal,"Baseline fallback");
                    if(p.State==SpatialDriftFeedback.Phase.Tracking)
                    {tracked++;error+=Math.Abs(p.Slip-p.TargetSlip)*180/Math.PI;}
                    if(p.State==SpatialDriftFeedback.Phase.Recovery)recovered++;
                    var t=session.Step(input);
                    bool postHealthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(session.Center+offset);
                    driver.Sample(session.Center+offset,dt,postHealthy);
                    var currentHeading=session.Heading;var currentV=rig.Solver.Momentum()/rig.SprungMass;
                    double distance=track.CourseDistance(session.Center+offset);
                    metrics.Sample(dt,true,Vector3.Dot(currentV,currentHeading),Vector3.Dot(currentV,Vector3.Cross(Vector3.up,currentHeading)),distance,postHealthy);
                    double residual=(rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                    loss+=rig.LastLsdCondition.Input;cooled+=rig.LastLsdCondition.Cooled;sum+=distance;
                    Require(Finite(residual)&&residual<.2&&Finite(distance)&&t.MaxAngularResidual<1e-6&&t.MaxDifferentialResidual<1e-6&&
                        t.DifferentialLoss>=0&&rig.LastLsdCondition.Input==t.DifferentialLoss&&Math.Abs(rig.LsdCondition.Heat-loss+cooled)<1e-5&&
                        driver.Progress>=progress&&driver.Progress<=driver.Length,"Feedback physics ledger");
                    csv.WriteLine(FormattableString.Invariant($"{course},{(entry?1:0)},{(feedback?1:0)},{k+1},{driver.State},{p.State},{driver.Progress:R},{forward:R},{side:R},{yaw:R},{rearGrip:R},{p.Slip:R},{p.TargetSlip:R},{p.TargetYaw:R},{p.Correction:R},{p.ThrottleFactor:R},{input.Steer:R},{input.ThrottlePedal:R},{input.BrakePedal:R},{distance:R},{(metrics.LastQualified?1:0)},{t.DifferentialLoss:R}"));
                    yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(priorHeading,currentHeading),Vector3.up),Vector3.Dot(priorHeading,currentHeading))/dt;
                    priorHeading=currentHeading;Require(Finite(yaw),"Committed yaw feedback");
                    count++;ticks++;
                    if(driver.State==SpatialCourseDriver.Status.Complete||driver.State==SpatialCourseDriver.Status.Invalid)break;
                }
                var result=metrics.Drift;
                bool complete=driver.State==SpatialCourseDriver.Status.Complete;
                if(complete){completed++;Require(driver.PassedGates==driver.GateCount&&driver.Progress==driver.Length,"Feedback completion evidence");}
                string outcome=complete?"complete":driver.State==SpatialCourseDriver.Status.Invalid?"invalid":"timeout";
                Require(count>0&&result.Ticks==count&&(feedback||tracked==0&&recovered==0),"Feedback trial accounting");
                double mean=sum/count;
                summary.WriteLine(FormattableString.Invariant($"{course},{(entry?1:0)},{(feedback?1:0)},{outcome},{count},{driver.PassedGates},{driver.Progress:R},{result.DriftSeconds:R},{result.PeakSlip:R},{mean:R},{tracked},{recovered},{(tracked>0?error/tracked:0):R},{loss:R}"));
                if(!feedback){baselineOutcome=outcome;baselineProgress=driver.Progress;baselineQualified=result.DriftSeconds;baselineMean=mean;}
                else paired.WriteLine(FormattableString.Invariant($"{course},{(entry?1:0)},{baselineOutcome},{outcome},{driver.Progress-baselineProgress:R},{result.DriftSeconds-baselineQualified:R},{mean-baselineMean:R},{tracked},{recovered}"));
                activeTicks+=tracked;recoveryTicks+=recovered;trials++;
            }
        }
        Require(trials==12&&ticks>=12&&ticks<=12*horizon&&activeTicks>0,"Actual feedback coverage");
        Console.WriteLine($"VECTOR LAB DRIFT FEEDBACK PASS | {pure} pure | {trials} trials | {ticks} ticks | {activeTicks} tracking | {recoveryTicks} recovery | {completed} completed");
    }

    private static void SpatialAdaptiveCourseChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        const float dt=RefinedSpatialDrivingSession.Dt;
        int horizon=extended?5400:480,geometry=0,plans=0,trials=0,ticks=0,entered=0,completed=0;
        double nominalCurvature=Math.Tan(RefinedDrivingHandling.MaximumSteering*Math.PI/180)/SpatialCourseDriver.NominalWheelbase;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-course-adaptive-"+(extended?"extended":"ci");
        using var csv=new StreamWriter(prefix+"-ticks.csv");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var paired=new StreamWriter(prefix+"-paired.csv");
        csv.WriteLine("course,drift,adaptive,tick,state,gates,progress_m,length_m,distance_m,forward_m_s,lateral_m_s,steer_command,steer_deg,gas,brake,target_speed_m_s,lookahead_m,curvature_inv_m,cross_track_m,gate_recovery,allowance,qualified");
        summary.WriteLine("course,drift,adaptive,outcome,ticks,gates,progress_m,length_m,elapsed_s,completion_s,mean_distance_m,peak_distance_m,mean_abs_steer,qualified_s,peak_slip_deg,lsd_loss_j,recovery_ticks,allowance_ticks");
        paired.WriteLine("course,drift,baseline_outcome,adaptive_outcome,baseline_gates,adaptive_gates,progress_delta_m,mean_distance_delta_m,peak_distance_delta_m,qualified_delta_s");
        foreach(var course in new[]{RefinedDrivingTrack.DriftCourse.Skidpad,RefinedDrivingTrack.DriftCourse.FigureEight,RefinedDrivingTrack.DriftCourse.Slalom})
        {
            var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course);
            var driver=new SpatialCourseDriver(track);
            double maxCurvature=0;
            for(int i=0;i<driver.GateCount;i++)
            {
                double bend=driver.RouteCurvature(i);
                Require(Finite(bend)&&bend>=0&&bend<=nominalCurvature+1e-5,"Nominal low-speed steering envelope");
                maxCurvature=Math.Max(maxCurvature,bend);geometry++;
            }
            Require(maxCurvature>.04&&maxCurvature<nominalCurvature,"Nontrivial feasible course curvature");
            var start=track.CoursePoint(0);
            var approach=driver.AdaptiveCommand(start-Vector3.forward*10,Vector3.forward,5);
            Require(approach.TargetSpeed>5.5&&approach.Input.Gas&&!approach.Input.Brake&&Math.Abs(approach.Input.Steer)<1e-6,"Faster bounded approach");
            driver.Sample(start,.05,true);
            var tangent=(track.CoursePoint(1)-start).normalized;
            var right=Vector3.Cross(Vector3.up,tangent);
            foreach(double speed in new[]{0d,3,6,8,12})
            foreach(float lateral in new[]{-2f,-.2f,0f,.2f,2f})
            {
                var center=start+right*lateral;
                double before=driver.Progress;
                var p=driver.AdaptiveCommand(center,tangent,speed);
                Require(p.TargetSpeed>=0&&p.TargetSpeed<=8.5&&p.Lookahead>=0&&p.Curvature>0&&
                    p.TargetSpeed*p.TargetSpeed*p.Curvature<=SpatialCourseDriver.MaximumLateralAcceleration+1e-8&&
                    p.Input.Steer>=-1&&p.Input.Steer<=1&&!(p.Input.Gas&&p.Input.Brake)&&driver.Progress==before&&
                    driver.PassedGates==1,"Bounded read-only adaptive plan");
                if(Math.Abs(lateral)>1)
                    Require(p.GateRecovery&&p.TargetSpeed<=2.5&&(p.Target-track.CoursePoint(1)).sqrMagnitude<1e-8f,"Recover only next gate");
                else Require(!p.GateRecovery&&p.Lookahead>=1.5&&p.Lookahead<=4.5,"Nominal adaptive pursuit");
                plans++;
            }
            var missed=driver.AdaptiveCommand(track.CoursePoint(1)+tangent*2,tangent,6);
            Require(missed.GateRecovery&&missed.Input.Brake&&missed.TargetSpeed<=2.5&&
                (missed.Target-track.CoursePoint(1)).sqrMagnitude<1e-8f&&driver.PassedGates==1,"Missed gate recovery without credit");
            Require(driver.AdaptiveCommand(start,Vector3.zero,5).Input.Brake&&
                driver.AdaptiveCommand(start,tangent,double.NaN).Input.Brake,"Invalid adaptive feedback");
            foreach(bool drift in new[]{false,true})
            {
                string baselineOutcome="";int baselineGates=0;
                double baselineProgress=0,baselineMean=0,baselinePeak=0,baselineQualified=0;
                foreach(bool adaptive in new[]{false,true})
                {
                    driver.Reset();var metrics=new SpatialDriftMetrics();
                    var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(),
                        experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,
                        experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
                        experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                        experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalEsc:true,experimentalTcs:true,
                        experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,experimentalDriftMode:true,startInDriftMode:drift);
                    var rig=session.Rig;var seed=Vector3.forward*5;
                    for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
                    for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
                    driver.Sample(session.Center,dt,true);
                    double peak=0,sum=0,steering=0,loss=0,cooled=0;
                    int count=0,recovery=0,allowance=0;
                    for(int k=0;k<horizon;k++)
                    {
                        var before=rig.Momentum();double progress=driver.Progress;
                        var plan=adaptive?driver.AdaptiveCommand(session.Center,session.Heading,session.ForwardSpeed):default;
                        var command=adaptive?plan.Input:driver.Command(session.Center,session.Heading,session.ForwardSpeed);
                        Require((rig.Momentum()-before).sqrMagnitude==0&&driver.Progress==progress&&
                            command.ThrottlePedal>=0&&command.ThrottlePedal<=1&&command.BrakePedal>=0&&command.BrakePedal<=1&&
                            command.Steer>=-1&&command.Steer<=1&&!(command.Gas&&command.Brake)&&!command.ParkingBrake&&
                            command.ReversePedal==0,"Adaptive command actuator bounds");
                        var t=session.Step(command);
                        bool healthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(session.Center);
                        driver.Sample(session.Center,dt,healthy);
                        var heading=session.Heading;var v=rig.Solver.Momentum()/rig.SprungMass;
                        double forward=Vector3.Dot(v,heading),side=Vector3.Dot(v,Vector3.Cross(Vector3.up,heading));
                        double distance=track.CourseDistance(session.Center);
                        metrics.Sample(dt,drift,forward,side,distance,healthy);
                        double residual=(rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                        loss+=rig.LastLsdCondition.Input;cooled+=rig.LastLsdCondition.Cooled;
                        Require(Finite(residual)&&residual<.2&&Finite(distance)&&Finite(forward)&&Finite(side)&&
                            t.MaxAngularResidual<1e-6&&t.MaxDifferentialResidual<1e-6&&
                            rig.LastLsdCondition.Input==t.DifferentialLoss&&Math.Abs(rig.LsdCondition.Heat-loss+cooled)<1e-5&&
                            driver.Progress>=progress&&driver.Progress<=driver.Length,"Adaptive driver mechanical ledger");
                        peak=Math.Max(peak,distance);sum+=distance;steering+=Math.Abs(command.Steer);
                        if(plan.GateRecovery)recovery++;
                        if(rig.LastDriftAllowance>0)allowance++;
                        csv.WriteLine(FormattableString.Invariant($"{course},{(drift?1:0)},{(adaptive?1:0)},{k+1},{driver.State},{driver.PassedGates},{driver.Progress:R},{driver.Length:R},{distance:R},{forward:R},{side:R},{command.Steer:R},{session.Steering:R},{command.ThrottlePedal:R},{command.BrakePedal:R},{plan.TargetSpeed:R},{plan.Lookahead:R},{plan.Curvature:R},{plan.CrossTrack:R},{(plan.GateRecovery?1:0)},{rig.LastDriftAllowance:R},{(metrics.LastQualified?1:0)}"));
                        ticks++;count++;
                        if(driver.State==SpatialCourseDriver.Status.Complete||driver.State==SpatialCourseDriver.Status.Invalid)break;
                    }
                    var result=drift?metrics.Drift:metrics.Normal;
                    bool complete=driver.State==SpatialCourseDriver.Status.Complete;
                    if(complete){completed++;Require(driver.PassedGates==driver.GateCount&&driver.Progress==driver.Length,"Adaptive completion evidence");}
                    if(driver.PassedGates>0)entered++;
                    Require(count>0&&result.Ticks==count&&(!drift?allowance==0:true),"Adaptive telemetry accounting");
                    string outcome=complete?"complete":driver.State==SpatialCourseDriver.Status.Invalid?"invalid":"timeout";
                    string completion=complete?driver.ElapsedSeconds.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"";
                    double mean=sum/count;
                    summary.WriteLine(FormattableString.Invariant($"{course},{(drift?1:0)},{(adaptive?1:0)},{outcome},{count},{driver.PassedGates},{driver.Progress:R},{driver.Length:R},{driver.ElapsedSeconds:R},{completion},{mean:R},{peak:R},{steering/count:R},{result.DriftSeconds:R},{result.PeakSlip:R},{loss:R},{recovery},{allowance}"));
                    if(!adaptive)
                    {baselineOutcome=outcome;baselineGates=driver.PassedGates;baselineProgress=driver.Progress;baselineMean=mean;baselinePeak=peak;baselineQualified=result.DriftSeconds;}
                    else paired.WriteLine(FormattableString.Invariant($"{course},{(drift?1:0)},{baselineOutcome},{outcome},{baselineGates},{driver.PassedGates},{driver.Progress-baselineProgress:R},{mean-baselineMean:R},{peak-baselinePeak:R},{result.DriftSeconds-baselineQualified:R}"));
                    trials++;
                }
            }
        }
        Require(geometry==195&&plans==75&&trials==12&&ticks>=12&&ticks<=12*horizon&&entered>0,"Adaptive comparison coverage");
        Console.WriteLine($"VECTOR LAB ADAPTIVE COURSE PASS | {geometry} geometry | {plans} plans | {trials} trials | {ticks} ticks | {entered} entered | {completed} completed");
    }

    private static void SpatialCourseDriverChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        const float dt=RefinedSpatialDrivingSession.Dt;
        int routeCompletions=0,scriptSamples=0,trials=0,ticks=0,completed=0;
        int horizon=extended?5400:240;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-course-driver-"+(extended?"extended":"ci");
        using var csv=new StreamWriter(prefix+"-ticks.csv");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        csv.WriteLine("course,drift,tick,state,gates,total_gates,progress_m,length_m,course_distance_m,forward_m_s,side_m_s,steer_command,steer_deg,throttle,brake,qualified,lsd_loss_j,tcs_cut_nms");
        summary.WriteLine("course,drift,state,ticks,passed_gates,total_gates,progress_m,length_m,elapsed_s,completion_s,qualified_s,peak_slip_deg,peak_distance_m,lsd_loss_j");
        foreach(var course in new[]{RefinedDrivingTrack.DriftCourse.Skidpad,RefinedDrivingTrack.DriftCourse.FigureEight,RefinedDrivingTrack.DriftCourse.Slalom})
        {
            var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course);
            var driver=new SpatialCourseDriver(track);
            var start=track.CoursePoint(0);
            Require(driver.GateCount==(course==RefinedDrivingTrack.DriftCourse.FigureEight?97:49)&&driver.Length>90&&
                driver.State==SpatialCourseDriver.Status.Approach,"Ordered route geometry");
            // An artificial traversal checks the observer, not the vehicle.
            driver.Sample(start,.05,true);
            Require(driver.PassedGates==1&&driver.State==SpatialCourseDriver.Status.Running&&driver.ElapsedSeconds==0,"Start gate");
            for(int i=1;i<track.CoursePointCount;i++)
            {
                var a=track.CoursePoint(i-1);var b=track.CoursePoint(i);
                int pieces=Math.Max(1,(int)Math.Ceiling((b-a).magnitude/.25));
                for(int j=1;j<=pieces;j++)
                {
                    double prior=driver.Progress;int before=driver.PassedGates;
                    driver.Sample(a+(b-a)*(j/(float)pieces),.05,true);
                    Require(driver.Progress>=prior&&driver.Progress<=driver.Length&&driver.PassedGates>=before&&
                        driver.PassedGates<=before+1,"Monotone ordered progress");
                    scriptSamples++;
                }
            }
            Require(driver.State==SpatialCourseDriver.Status.Complete&&driver.PassedGates==driver.GateCount&&
                driver.Progress==driver.Length&&driver.ElapsedSeconds>0,"Ordered synthetic full route");
            var stop=driver.Command(start,Vector3.forward,7);
            Require(stop.Brake&&stop.ThrottlePedal==0&&stop.Steer==0,"Completion stops driver");
            double finishedTime=driver.ElapsedSeconds;
            driver.Sample(start,.05,true);Require(driver.ElapsedSeconds==finishedTime,"Terminal result frozen");
            routeCompletions++;
            driver.Reset();driver.Sample(start,.05,true);
            for(int i=0;i<20;i++)driver.Sample(start,.05,true);
            Require(driver.PassedGates==1&&driver.Progress==0,"Stationary start cannot complete a loop");
            driver.Sample(track.CoursePoint(2),.001,true);
            Require(driver.State==SpatialCourseDriver.Status.Invalid&&driver.PassedGates==1,"Teleport guard");
            driver.Reset();driver.Sample(start,.05,true);
            var first=track.CoursePoint(1)-start;
            driver.Sample(start-first.normalized*.25f,.05,true);
            Require(driver.PassedGates==1&&driver.Progress==0,"Wrong-direction motion no credit");
            driver.Sample(start,.05,false);
            Require(driver.State==SpatialCourseDriver.Status.Invalid&&driver.Command(start,Vector3.forward,0).Brake,"Damage invalidates trial");
            driver.Reset();
            Require(driver.Progress==0&&driver.ElapsedSeconds==0&&driver.PassedGates==0&&driver.State==SpatialCourseDriver.Status.Approach,"Observer reset");
            Require(driver.Command(start,Vector3.zero,0).Brake&&driver.Command(start,Vector3.forward,double.NaN).Brake&&
                driver.Command(start,Vector3.forward,-2).Brake,"Invalid feedback fails closed");
            var approach=driver.Command(start-Vector3.forward*5,Vector3.forward,0);
            Require(approach.ThrottlePedal>0&&!approach.Brake&&Math.Abs(approach.Steer)<1e-6,"Straight approach");
            var left=driver.Command(start+Vector3.right*2-Vector3.forward*5,Vector3.forward,4);
            var right=driver.Command(start-Vector3.right*2-Vector3.forward*5,Vector3.forward,4);
            Require(left.Steer<0&&right.Steer>0&&Math.Abs(left.Steer+right.Steer)<1e-6,"Pursuit sign symmetry");
            var overspeed=driver.Command(start-Vector3.forward*5,Vector3.forward,12);
            Require(overspeed.Brake&&!overspeed.Gas,"Speed governor");

            foreach(bool drift in new[]{false,true})
            {
                driver.Reset();var metrics=new SpatialDriftMetrics();
                var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(),
                    experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,
                    experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
                    experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                    experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalEsc:true,experimentalTcs:true,
                    experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,experimentalDriftMode:true,startInDriftMode:drift);
                var rig=session.Rig;
                // A single matched launch seed; no teleport or velocity
                // correction during the measured traversal.
                var seed=Vector3.forward*5;
                for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
                driver.Sample(session.Center,dt,true);
                double peakDistance=0,loss=0,cooled=0;
                int count=0;
                for(int k=0;k<horizon;k++)
                {
                    var before=rig.Momentum();var center=session.Center;
                    double progress=driver.Progress;
                    var command=driver.Command(center,session.Heading,session.ForwardSpeed);
                    Require(command.ThrottlePedal>=0&&command.ThrottlePedal<=1&&command.BrakePedal>=0&&command.BrakePedal<=1&&
                        command.Steer>=-1&&command.Steer<=1&&command.ReversePedal==0&&!command.ParkingBrake&&
                        !(command.Gas&&command.Brake)&&(rig.Momentum()-before).sqrMagnitude==0&&
                        (session.Center-center).sqrMagnitude==0,"Bounded observational driver command");
                    var t=session.Step(command);
                    bool healthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(session.Center);
                    driver.Sample(session.Center,dt,healthy);
                    var heading=session.Heading;var v=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(v,heading),side=Vector3.Dot(v,Vector3.Cross(Vector3.up,heading));
                    double distance=track.CourseDistance(session.Center);
                    metrics.Sample(dt,drift,forward,side,distance,healthy);
                    double residual=(rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                    loss+=rig.LastLsdCondition.Input;cooled+=rig.LastLsdCondition.Cooled;
                    Require(Finite(forward)&&Finite(side)&&Finite(distance)&&Finite(residual)&&residual<.2&&
                        t.MaxAngularResidual<1e-6&&t.MaxDifferentialResidual<1e-6&&t.DifferentialLoss>=0&&
                        rig.LastLsdCondition.Input==t.DifferentialLoss&&Math.Abs(rig.LsdCondition.Heat-loss+cooled)<1e-5&&
                        driver.Progress>=progress&&driver.Progress<=driver.Length,"Course driver physics and progress audit");
                    peakDistance=Math.Max(peakDistance,distance);ticks++;count++;
                    csv.WriteLine(FormattableString.Invariant($"{course},{(drift?1:0)},{k+1},{driver.State},{driver.PassedGates},{driver.GateCount},{driver.Progress:R},{driver.Length:R},{distance:R},{forward:R},{side:R},{command.Steer:R},{session.Steering:R},{command.ThrottlePedal:R},{command.BrakePedal:R},{(metrics.LastQualified?1:0)},{t.DifferentialLoss:R},{t.TcsCutAngularImpulse:R}"));
                    if(driver.State==SpatialCourseDriver.Status.Complete||driver.State==SpatialCourseDriver.Status.Invalid)break;
                }
                var result=drift?metrics.Drift:metrics.Normal;
                bool complete=driver.State==SpatialCourseDriver.Status.Complete;
                if(complete){completed++;Require(driver.PassedGates==driver.GateCount&&driver.Progress==driver.Length,"Vehicle completion evidence");}
                Require(count>0&&result.Ticks==count&&driver.ElapsedSeconds<=count*(double)dt+1e-8,"Course trial accounting");
                string outcome=complete?"complete":driver.State==SpatialCourseDriver.Status.Invalid?"invalid":"timeout";
                string completion=complete?driver.ElapsedSeconds.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"";
                summary.WriteLine(FormattableString.Invariant($"{course},{(drift?1:0)},{outcome},{count},{driver.PassedGates},{driver.GateCount},{driver.Progress:R},{driver.Length:R},{driver.ElapsedSeconds:R},{completion},{result.DriftSeconds:R},{result.PeakSlip:R},{peakDistance:R},{loss:R}"));
                trials++;
            }
        }
        Require(routeCompletions==3&&scriptSamples>1000&&trials==6&&ticks>=6&&ticks<=6*horizon,"Course driver coverage");
        Console.WriteLine($"VECTOR LAB COURSE DRIVER PASS | {routeCompletions} synthetic routes | {scriptSamples} samples | {trials} vehicle trials | {ticks} ticks | {completed} vehicle completions");
    }

    private static void SpatialDriftCourseChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var free=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free);
        Require(free.CoursePointCount==0&&float.IsPositiveInfinity(free.CourseDistance(Vector3.zero)),"Default free pad unchanged");
        bool rejected=false;
        try{new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Frontal,RefinedDrivingTrack.DriftCourse.Skidpad);}
        catch(ArgumentException){rejected=true;}
        Require(rejected,"Course cannot replace collision scenario");
        var metrics=new SpatialDriftMetrics();
        metrics.Sample(.25,false,10,3,0,true);
        metrics.Sample(.25,false,10,-3,3,true);
        Require(metrics.Normal.QualifiedTicks==2&&metrics.Normal.LongestDriftSeconds==.5,"Signed slip and boundary");
        metrics.Sample(.5,true,10,3,0,true);
        metrics.Sample(.25,false,10,3,0,true);
        metrics.Sample(.25,false,10,3,3.01,true);
        metrics.Sample(.25,false,5,3,0,true);
        metrics.Sample(.25,false,10,3,0,false);
        metrics.Sample(.25,false,10,20,0,true);
        metrics.Sample(.25,false,10,double.NaN,0,true);
        Require(metrics.Normal.Ticks==8&&metrics.Normal.ValidTicks==5&&metrics.Normal.QualifiedTicks==3&&
            metrics.Normal.DriftSeconds==.75&&metrics.Normal.LongestDriftSeconds==.5&&
            metrics.Normal.OnCourseSeconds==1.75&&metrics.Drift.QualifiedTicks==1&&metrics.Drift.DriftSeconds==.5&&
            !metrics.LastValid&&!metrics.LastQualified,"Qualified slide and mode-separated streak");
        metrics.Reset();
        Require(metrics.Normal.Ticks==0&&metrics.Drift.Ticks==0&&!metrics.LastValid&&float.IsPositiveInfinity((float)metrics.LastDistance),"Metrics reset");
        const int horizon=48;
        const float dt=RefinedSpatialDrivingSession.Dt;
        int points=0,trials=0,ticks=0;
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var csv=new StreamWriter("Logs/ResearchHarness/spatial-drift-course.csv");
        csv.WriteLine("course,mode,ticks,valid_ticks,qualified_ticks,time_s,on_course_s,qualified_s,longest_s,peak_slip_deg,mean_abs_slip_deg");
        foreach(var course in new[]{RefinedDrivingTrack.DriftCourse.Skidpad,RefinedDrivingTrack.DriftCourse.FigureEight,RefinedDrivingTrack.DriftCourse.Slalom})
        {
            var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course);
            Require(track.Obstacles.Length==0&&track.CoursePointCount==(course==RefinedDrivingTrack.DriftCourse.FigureEight?98:49)&&
                track.CourseDistance(new Vector3(39,0,120))>RefinedDrivingTrack.CourseHalfWidth,"Course geometry and non-solid boundary");
            for(int i=0;i<track.CoursePointCount;i++)
            {
                var p=track.CoursePoint(i);
                Require(track.Contains(p)&&track.CourseDistance(p)<1e-4f&&track.CourseDistance(p+Vector3.up*5)<1e-4f,"Course point projection");
                if(i>0)Require((p-track.CoursePoint(i-1)).magnitude<4,"Course segment continuity");
                points++;
            }
            foreach(bool drift in new[]{false,true})
            {
                var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(),
                    experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,
                    experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
                    experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                    experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalEsc:true,experimentalTcs:true,
                    experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,experimentalDriftMode:true,startInDriftMode:drift);
                var rig=session.Rig;var seed=Vector3.forward*10+Vector3.right*2;
                for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
                metrics.Reset();
                for(int k=0;k<horizon;k++)
                {
                    var t=session.Step(new RefinedSpatialDrivingSession.Input(gas:k<24,steer:k<24?.4f:-.4f));
                    var momentum=rig.Momentum();var center=session.Center;var heading=session.Heading;
                    var v=rig.Solver.Momentum()/rig.SprungMass;
                    metrics.Sample(dt,session.DriftModeActive,Vector3.Dot(v,heading),Vector3.Dot(v,Vector3.Cross(Vector3.up,heading)),
                        track.CourseDistance(center),rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&track.Contains(center));
                    Require((rig.Momentum()-momentum).sqrMagnitude==0&&(session.Center-center).sqrMagnitude==0&&
                        t.MaxAngularResidual<1e-6&&t.MaxDifferentialResidual<1e-6,"Observational course metrics");
                    ticks++;
                }
                var result=drift?metrics.Drift:metrics.Normal;
                Require(result.Ticks==horizon&&(drift?metrics.Normal:metrics.Drift).Ticks==0&&
                    result.QualifiedTicks<=result.ValidTicks&&result.ValidTicks<=horizon&&result.LongestDriftSeconds<=result.DriftSeconds&&
                    result.DriftSeconds<=result.OnCourseSeconds&&result.OnCourseSeconds<=result.Seconds,"Course metrics accounting");
                csv.WriteLine(FormattableString.Invariant($"{course},{(drift?1:0)},{result.Ticks},{result.ValidTicks},{result.QualifiedTicks},{result.Seconds:R},{result.OnCourseSeconds:R},{result.DriftSeconds:R},{result.LongestDriftSeconds:R},{result.PeakSlip:R},{result.MeanAbsSlip:R}"));
                trials++;
            }
        }
        Require(points==196&&trials==6&&ticks==288,"Course coverage");
        Console.WriteLine($"VECTOR LAB DRIFT COURSE PASS | {points} path points | {trials} trials | {ticks} ticks");
    }

    private static void SpatialDriftSwitchChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var unsupported=new RefinedSpatialDrivingSession();
        Require(!unsupported.DriftModeAvailable&&!unsupported.DriftModeActive&&!unsupported.SetDriftMode(true)&&
            unsupported.SetDriftMode(false),"Unavailable drift selection");
        var initial=new SpatialLsdCondition.State(600000,.5);
        RefinedSpatialDrivingSession Make(bool capable,bool start=false,bool physical=false)=>new RefinedSpatialDrivingSession(
            RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(grip:1),
            experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,initialLsdCondition:initial,
            experimentalPhysicalPowertrain:physical,experimentalThermal:physical,experimentalDrivetrainLosses:physical,
            experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
            experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
            experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,
            experimentalEsc:true,experimentalTcs:true,experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,
            experimentalDriftMode:capable,startInDriftMode:start);
        var old=Make(true,true);
        Require(old.DriftModeActive&&old.SetDriftMode(false),"Explicit initial drift compatibility");
        old.Reset();Require(old.DriftModeActive,"Explicit initial drift restored");
        void Seed(RefinedSpatialDrivingSession session)
        {
            var rig=session.Rig;var v=Vector3.forward*10+Vector3.right*2;
            for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*v);}
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
        }
        int ticks=0,active=0,transitions=0;
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var csv=new StreamWriter("Logs/ResearchHarness/spatial-drift-switch.csv");
        csv.WriteLine("physical,tick,selected,allowance,parking,brake,heat_j,wear,lsd_factor,esc_factor,tcs_cut_nms");
        foreach(bool physical in new[]{false,true})
        {
            var control=Make(false,physical:physical);
            var session=Make(true,physical:physical);
            var twin=Make(true,physical:physical);
            Require(session.DriftModeAvailable&&!session.DriftModeActive,"Switch starts normal");
            Seed(control);Seed(session);Seed(twin);
            var rig=session.Rig;
            for(int k=0;k<96;k++)
            {
                bool selected=(k>=24&&k<60)||k>=72;
                if(session.DriftModeActive!=selected)
                {
                    var solver=rig.Solver;var momentum=rig.Momentum();var heat=rig.LsdCondition;
                    var center=session.Center;var steering=session.Steering;var elapsed=session.Ticks;
                    double omega=rig.PhysicalEngineOmega,thermal=session.TotalThermalEnergy;
                    double[] rim={rig.Rpm(RefinedSuspensionSupport.Corner.RearLeft),rig.Rpm(RefinedSuspensionSupport.Corner.RearRight)};
                    double brakePressure=rig.BrakePressure(RefinedSuspensionSupport.Corner.FrontLeft).Fraction;
                    Require(session.SetDriftMode(selected)&&twin.SetDriftMode(selected)&&session.DriftModeActive==selected&&
                        rig.LastDriftAllowance==0&&session.Rig==rig&&rig.Solver==solver&&session.Ticks==elapsed&&
                        (rig.Momentum()-momentum).sqrMagnitude==0&&(session.Center-center).sqrMagnitude==0&&
                        session.Steering==steering&&rig.LsdCondition.Heat==heat.Heat&&rig.LsdCondition.Wear==heat.Wear&&
                        rig.PhysicalEngineOmega==omega&&session.TotalThermalEnergy==thermal&&
                        rig.Rpm(RefinedSuspensionSupport.Corner.RearLeft)==rim[0]&&rig.Rpm(RefinedSuspensionSupport.Corner.RearRight)==rim[1]&&
                        rig.BrakePressure(RefinedSuspensionSupport.Corner.FrontLeft).Fraction==brakePressure,"Live switch must preserve committed physics");
                    transitions++;
                }
                bool park=k>=36&&k<48,brake=k>=84;
                var input=new RefinedSpatialDrivingSession.Input(gas:!park&&!brake,brake:brake,steer:k<48?.4f:-.4f,parkingBrake:park);
                var before=rig.Momentum();
                var t=session.Step(input);var u=twin.Step(input);
                SpatialBenchmarkPlan.RequireAxialParity(session,twin);
                Require(t.DifferentialLoss==u.DifferentialLoss&&t.TcsCutAngularImpulse==u.TcsCutAngularImpulse&&
                    rig.LastDriftAllowance==twin.Rig.LastDriftAllowance&&rig.LsdCondition.Heat==twin.Rig.LsdCondition.Heat&&
                    rig.LsdCondition.Wear==twin.Rig.LsdCondition.Wear,"Deterministic mode sequence");
                if(k<24)
                {
                    var c=control.Step(input);SpatialBenchmarkPlan.RequireAxialParity(control,session);
                    Require(c.DifferentialLoss==t.DifferentialLoss&&c.TcsCutAngularImpulse==t.TcsCutAngularImpulse&&
                        control.Rig.LsdCondition.Heat==rig.LsdCondition.Heat,"Inactive capable normal-mode parity");
                }
                Require(rig.LastDriftAllowance>=0&&rig.LastDriftAllowance<=1&&
                    ((selected&&!park&&!brake)||rig.LastDriftAllowance==0),"Live selection and braking gate");
                double allowance=rig.LastDriftAllowance;
                Require(session.SetDriftMode(selected)&&rig.LastDriftAllowance==allowance,"Idempotent mode selection");
                if(allowance>0)active++;
                double error=(rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                Require(error<.2&&t.MaxAngularResidual<1e-6&&t.MaxDifferentialResidual<1e-6&&t.DifferentialLoss>=0&&
                    rig.LastLsdCondition.Input==t.DifferentialLoss&&Math.Abs(rig.LastLsdCondition.Residual)<1e-7&&
                    rig.LastDifferentialAbsoluteImpulse<=rig.LastDifferentialImpulseBudget+1e-8,"Live switch conservation");
                csv.WriteLine(FormattableString.Invariant($"{(physical?1:0)},{k+1},{(selected?1:0)},{allowance:R},{(park?1:0)},{(brake?1:0)},{rig.LsdCondition.Heat:R},{rig.LsdCondition.Wear:R},{rig.LastLsdAppliedFactor:R},{rig.LastEscAppliedEngineFactor:R},{t.TcsCutAngularImpulse:R}"));
                ticks++;
            }
            session.Reset();
            Require(!session.DriftModeActive&&session.DriftModeAvailable&&session.Ticks==0&&rig.LastDriftAllowance==0&&
                rig.LsdCondition.Heat==initial.Heat&&rig.LsdCondition.Wear==initial.Wear,"Normal-start reset");
        }
        Require(ticks==192&&transitions==6&&active>0,"Live switch coverage");
        Console.WriteLine($"VECTOR LAB DRIFT SWITCH PASS | {ticks} paired ticks | {transitions} transitions | {active} active");
    }

    private static void SpatialDriftModeChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        const double h=1.0/480,I=RefinedWheelRotation.DefaultInertia,radius=.32;
        int pure=0;
        foreach(double speed in new[]{-8d,0,6,8,10,18,301})
        foreach(double angle in new[]{-50d,-30,-10,0,10,30,50})
        foreach(double yaw in new[]{-2d,-.6,0,.6,2})
        foreach(double surface in new[]{0d,.25,1,2})
        {
            double lateral=Math.Abs(speed)*Math.Tan(angle*Math.PI/180);
            double allowance=SpatialEscController.DriftAllowance(speed,lateral,yaw);
            Require(allowance>=0&&allowance<=1&&
                allowance==SpatialEscController.DriftAllowance(speed,-lateral,-yaw),"Drift allowance bounds and symmetry");
            if(speed<=6||speed>300||Math.Abs(angle)>=50||Math.Abs(yaw)>=2)
                Require(allowance==0,"Drift relaxation outside envelope");
            if(speed>=6&&speed<=300)
            {
                var normal=SpatialEscController.Evaluate(speed,12,2.6,yaw,surface,15,lateral);
                var drift=SpatialEscController.Evaluate(speed,12,2.6,yaw,surface,15,lateral,driftAllowance:allowance);
                Require(drift.DesiredYaw==normal.DesiredYaw&&drift.Request<=normal.Request+1e-10&&
                    drift.EngineFactor>=normal.EngineFactor-1e-10&&drift.EngineFactor<=1&&
                    drift.Request<=SpatialEscController.MaximumRequest&&
                    (drift.WheelMask==0||drift.WheelMask==normal.WheelMask),"Drift ESC bounded relaxation");
                if(allowance==0)Require(drift.Request==normal.Request&&drift.EngineFactor==normal.EngineFactor&&
                    drift.WheelMask==normal.WheelMask,"Normal ESC identity");
            }
            double target=SpatialTcsController.TargetSlip(surface,allowance);
            Require(target>=SpatialTcsController.TargetSlip(surface)&&target<=.30+1e-12,"Drift TCS target bounds");
            double normalTorque=SpatialTcsController.Limit(speed,speed/radius,radius,I,1000,3000,surface,h);
            double driftTorque=SpatialTcsController.Limit(speed,speed/radius,radius,I,1000,3000,surface,h,driftAllowance:allowance);
            Require(driftTorque>=normalTorque&&driftTorque<=1000&&(surface!=0||driftTorque==0),"Drift TCS passive torque ceiling");
            double reverseNormal=SpatialTcsController.Limit(-10,-10/radius,radius,I,-1000,3000,surface,h);
            double reverseDrift=SpatialTcsController.Limit(-10,-10/radius,radius,I,-1000,3000,surface,h,driftAllowance:allowance);
            Require(reverseDrift==reverseNormal,"Reverse TCS identity");
            pure++;
        }
        double omega=10/(radius*.85);
        Require(SpatialEscController.DriftAllowance(10,2,0)> .99&&SpatialEscController.DriftAllowance(double.NaN,0,0)==0&&
            SpatialTcsController.Limit(10,omega,radius,I,1000,3000,1,h)==0&&
            SpatialTcsController.Limit(10,omega,radius,I,1000,3000,1,h,driftAllowance:1)>0&&
            SpatialTcsController.Limit(10,omega,radius,I,1000,0,1,h,driftAllowance:1)==0,"Active relaxation and no-contact isolation");
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalDriftMode:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Drift preset LSD dependency");
        rejected=false;
        try{new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalDriftMode:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Drift preset assist dependency");
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var csv=new StreamWriter("Logs/ResearchHarness/spatial-drift-mode.csv");
        using var summary=new StreamWriter("Logs/ResearchHarness/spatial-drift-mode-summary.csv");
        csv.WriteLine("physical,split_grip,hot,mode,tick,gas,brake,parking,allowance,forward_m_s,lateral_m_s,slip_deg,slip_valid,yaw_rad_s,esc_factor,esc_brake_nm,tcs_cut_nms,axle_input_nms,lsd_loss_j,lsd_factor,lsd_heat_j,lsd_wear,parking_loss_j,brake_loss_j,tire_loss_j");
        summary.WriteLine("physical,split_grip,hot,mode,active_ticks,max_allowance,valid_slip_ticks,peak_slip_deg,peak_abs_yaw_rad_s,total_abs_axle_input_nms,total_tcs_cut_nms,total_lsd_loss_j,ending_lsd_temperature_c,ending_lsd_wear");
        const int horizon=96;
        const float dt=RefinedSpatialDrivingSession.Dt;
        int trials=0,ticks=0,totalActive=0;double totalCut=0,totalLsd=0;
        foreach(bool physical in new[]{false,true})
        foreach(bool split in new[]{false,true})
        foreach(bool hot in new[]{false,true})
        foreach(bool drift in new[]{false,true})
        {
            var initial=hot?new SpatialLsdCondition.State(600000,.5):default;
            var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,
                road:new RefinedSpatialRoad(grip:1,gripLayout:split?RefinedSpatialRoad.GripLayout.SplitX:RefinedSpatialRoad.GripLayout.Uniform,alternateGrip:.25f),
                experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,initialLsdCondition:initial,
                experimentalPhysicalPowertrain:physical,experimentalThermal:physical,experimentalDrivetrainLosses:physical,
                experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
                experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,
                experimentalEsc:true,experimentalTcs:true,experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,
                experimentalDriftMode:drift);
            var rig=session.Rig;var seed=Vector3.forward*10+Vector3.right*2;
            for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
            var previousHeading=session.Heading;
            int active=0,validTicks=0;
            double maxAllowance=0,peakSlip=0,peakYaw=0,axle=0,cut=0,loss=0,cooled=0,otherInput=0,otherCooled=0;
            for(int k=0;k<horizon;k++)
            {
                bool park=k>=24&&k<48,brake=k>=84;
                float gas=k<24?.75f:k<48?0:k<84?.75f:0;
                float steer=k<48?.4f:k<72?-.4f:0;
                var before=rig.Momentum();var prior=rig.LsdCondition;
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas,0,brake?1:0,steer,parkingBrake:park));
                double allowance=rig.LastDriftAllowance;
                Require(allowance>=0&&allowance<=1&&((drift&&!park&&!brake)||allowance==0),"Drift mode gating");
                if(allowance>0)active++;
                maxAllowance=Math.Max(maxAllowance,allowance);
                var heading=session.Heading;var velocity=rig.Solver.Momentum()/rig.SprungMass;
                double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                bool valid=forward>=SpatialEscController.MinimumSpeed;
                double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                double yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(previousHeading,heading),Vector3.up),Vector3.Dot(previousHeading,heading))/dt;
                previousHeading=heading;
                double heat=0,escBrake=0;
                for(int w=0;w<4;w++)
                {
                    var corner=(RefinedSuspensionSupport.Corner)w;
                    heat+=rig.LastBrakeThermal(corner).Input;escBrake=Math.Max(escBrake,rig.LastEscAddedTorque(corner));
                }
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(Finite(residual)&&residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7&&tick.DifferentialLoss>=0&&Math.Abs(heat-tick.BrakeLoss)<1e-5&&
                    rig.LastMechanicalParkingLoss<=tick.BrakeLoss+1e-8&&(park||rig.LastMechanicalParkingLoss==0),"Drift combined mechanical ledger");
                Require(escBrake>=0&&escBrake<=SpatialEscController.MaximumRequest&&tick.TcsCutAngularImpulse>=0&&
                    rig.LastEscAppliedEngineFactor>=SpatialEscController.MinimumEngineFactor-1e-12&&rig.LastEscAppliedEngineFactor<=1,
                    "Drift assist actuator limits");
                var condition=rig.LastLsdCondition;
                Require(rig.LastLsdAppliedFactor==prior.Factor&&rig.LastDifferentialAbsoluteImpulse<=rig.LastDifferentialImpulseBudget+1e-8&&
                    rig.LastDifferentialImpulseBudget<=200*dt*prior.Factor+1e-6&&condition.Input==tick.DifferentialLoss&&
                    rig.LsdCondition.Wear>=prior.Wear&&Math.Abs(condition.Residual)<1e-7,"Drift combined clutch ledger");
                loss+=condition.Input;cooled+=condition.Cooled;
                if(physical)
                {
                    var thermal=session.LastThermalTick;
                    Require(thermal.Input.FinalDrive==tick.EngineFinalDriveLoss,"Drift duplicate heat guard");
                    otherInput+=thermal.Input.Total;otherCooled+=thermal.Cooled.Total;
                }
                Require(Math.Abs(session.TotalThermalEnergy-initial.Heat-loss-otherInput+cooled+otherCooled)<1e-5+1e-10*(initial.Heat+loss+otherInput),
                    "Drift cumulative thermal balance");
                Require(Finite(forward)&&Finite(side)&&Finite(slip)&&Finite(yaw),"Drift motion metrics");
                if(valid){validTicks++;peakSlip=Math.Max(peakSlip,Math.Abs(slip));}
                peakYaw=Math.Max(peakYaw,Math.Abs(yaw));axle+=Math.Abs(tick.RearInputAngularImpulse);cut+=tick.TcsCutAngularImpulse;
                csv.WriteLine(FormattableString.Invariant($"{(physical?1:0)},{(split?1:0)},{(hot?1:0)},{(drift?1:0)},{k+1},{gas:R},{(brake?1:0)},{(park?1:0)},{allowance:R},{forward:R},{side:R},{slip:R},{(valid?1:0)},{yaw:R},{rig.LastEscAppliedEngineFactor:R},{escBrake:R},{tick.TcsCutAngularImpulse:R},{tick.RearInputAngularImpulse:R},{condition.Input:R},{rig.LastLsdAppliedFactor:R},{rig.LsdCondition.Heat:R},{rig.LsdCondition.Wear:R},{rig.LastMechanicalParkingLoss:R},{tick.BrakeLoss:R},{tick.TireLoss:R}"));
                ticks++;
            }
            summary.WriteLine(FormattableString.Invariant($"{(physical?1:0)},{(split?1:0)},{(hot?1:0)},{(drift?1:0)},{active},{maxAllowance:R},{validTicks},{peakSlip:R},{peakYaw:R},{axle:R},{cut:R},{loss:R},{rig.LsdCondition.TemperatureC:R},{rig.LsdCondition.Wear:R}"));
            totalActive+=active;totalCut+=cut;totalLsd+=loss;
            session.Reset();
            Require(rig.LastDriftAllowance==0&&rig.LsdCondition.Heat==initial.Heat&&rig.LsdCondition.Wear==initial.Wear,"Drift reset");
            trials++;
        }
        Require(pure==980&&trials==16&&ticks==1536&&totalActive>0&&totalCut>0&&totalLsd>0,"Drift mode coverage");
        Console.WriteLine($"VECTOR LAB DRIFT MODE PASS | {pure} pure | {trials} trials | {ticks} ticks | {totalActive} active | TCS cut {totalCut:R} Nms | LSD loss {totalLsd:R} J");
    }

    private static void SpatialLsdEnduranceChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        const float dt=RefinedSpatialDrivingSession.Dt;
        const double h=1.0/480,I=RefinedWheelRotation.DefaultInertia;
        string prefix="Logs/ResearchHarness/spatial-lsd-endurance-"+(extended?"extended":"ci");
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var bench=new StreamWriter(prefix+"-bench.csv");
        bench.WriteLine("seed,cycle,phase,tick,axle_torque_nm,carrier_rad_s,imposed_gap_rad_s,loss_j,heat_j,cooled_j,temperature_c,wear,applied_factor,stored_factor");
        using var csv=new StreamWriter(prefix+"-vehicle.csv");
        csv.WriteLine("physical,split_grip,seed,cycle,phase,tick,throttle,steer,parking,forward_m_s,lateral_m_s,yaw_rad_s,slip_deg,slip_valid,rear_rpm_gap,axle_input_nms,clutch_impulse_nms,clutch_budget_nms,clutch_loss_j,heat_j,cooled_j,temperature_c,wear,applied_factor,brake_loss_j,tire_loss_j,combined_heat_residual_j");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        summary.WriteLine("physical,split_grip,seed,cycle,ticks,clutch_input_j,clutch_cooled_j,ending_temperature_c,peak_temperature_c,ending_wear,min_applied_factor,peak_rpm_gap,peak_abs_yaw_rad_s,valid_slip_ticks,peak_abs_slip_deg,parking_work_j,absolute_axle_input_nms");
        var hot=new SpatialLsdCondition.State(600000,.5);
        var differential=new RefinedAxleDifferential(RefinedAxleDifferential.Mode.LimitedSlip,200,true,true);
        int benchTicks=0;double benchWork=0;
        // Forced-speed clutch dynamometer, not a free vehicle trajectory.
        // An external fixture reimposes the shaft speeds at every slice;
        // audit the clutch loss only, never call that fixture energy vehicle work.
        foreach(int seed in new[]{0,1})
        {
            var initial=seed==0?default:hot;var condition=initial;
            double totalInput=0,totalCooled=0;
            for(int cycle=0;cycle<3;cycle++)
            for(int k=0;k<1200;k++)
            {
                int phase=k/400;
                double carrier=cycle%2==0?20:-20,torque=phase==0?Math.Sign(carrier)*800:phase==1?-Math.Sign(carrier)*400:0;
                double gap=phase==2?0:100,loss=0,factor=condition.Factor;
                for(int slice=0;slice<4;slice++)
                {
                    double left=carrier-gap*.5,right=carrier+gap*.5;
                    var x=differential.Couple(left,right,I,h,true,torque,carrier,factor);
                    double budget=differential.CouplingCapacity(torque,carrier,factor)*h;
                    Require(Math.Abs(x.LeftImpulse)<=budget+1e-10&&Math.Abs(x.Residual)<1e-10&&x.Loss>=0&&
                        Math.Abs(x.Loss-.5*I*(left*left+right*right-x.LeftSpeed*x.LeftSpeed-x.RightSpeed*x.RightSpeed))<1e-8,
                        "Endurance bench coupling audit");
                    loss+=x.Loss;
                }
                var result=SpatialLsdCondition.Step(condition,loss,phase==2?30:5,dt);
                Require(result.Input==loss&&Math.Abs(result.Residual)<1e-7&&result.Stored.Wear>=condition.Wear&&
                    result.Stored.Factor>=.12-1e-12&&result.Stored.Factor<=1,"Endurance bench thermal audit");
                if(phase==2)Require(loss==0&&result.Stored.Heat<=condition.Heat&&result.Stored.Wear==condition.Wear&&
                    result.Stored.Factor>=condition.Factor-1e-12,"Cooling does not undo wear");
                condition=result.Stored;totalInput+=loss;totalCooled+=result.Cooled;
                bench.WriteLine(FormattableString.Invariant($"{seed},{cycle+1},{phase},{k+1},{torque:R},{carrier:R},{gap:R},{loss:R},{condition.Heat:R},{result.Cooled:R},{condition.TemperatureC:R},{condition.Wear:R},{factor:R},{condition.Factor:R}"));
                benchTicks++;
            }
            Require(Math.Abs(condition.Heat-initial.Heat-totalInput+totalCooled)<1e-5&&condition.Wear>initial.Wear,
                "Endurance bench cumulative balance");
            benchWork+=totalInput;
        }
        int phaseTicks=extended?150:24,cycleTicks=4*phaseTicks;
        int trials=0,ticks=0;double vehicleHeat=0,vehicleCooled=0,vehicleParking=0;
        foreach(bool physical in new[]{false,true})
        foreach(bool splitGrip in new[]{false,true})
        foreach(int seed in new[]{0,1})
        {
            var initial=seed==0?default:hot;
            var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,
                road:new RefinedSpatialRoad(grip:1,gripLayout:splitGrip?RefinedSpatialRoad.GripLayout.SplitX:RefinedSpatialRoad.GripLayout.Uniform,alternateGrip:.25f),
                experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,initialLsdCondition:initial,
                experimentalPhysicalPowertrain:physical,experimentalThermal:physical,experimentalDrivetrainLosses:physical,
                experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalTireRelaxation:true,
                experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true);
            var rig=session.Rig;var v=Vector3.forward*8+Vector3.right*2;
            for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*v);}
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
            var previousHeading=session.Heading;
            double input=0,removed=0,otherInput=0,otherRemoved=0;
            for(int cycle=0;cycle<2;cycle++)
            {
                // No reset or external velocity seed between cycles. This
                // is a repeated command sequence, not guaranteed drift/coast.
                int sign=cycle==0?1:-1;
                double cycleInput=0,cycleCooled=0,peakTemp=rig.LsdCondition.TemperatureC,minFactor=1,peakGap=0,peakYaw=0,peakSlip=0,parkingWork=0,axleInput=0;
                int validTicks=0;
                for(int k=0;k<cycleTicks;k++)
                {
                    int phase=k/phaseTicks;
                    bool park=phase==1;float gas=phase==0?.5f:phase==2?.75f:0;
                    float steer=phase<2?sign*.4f:phase==2?-sign*.4f:0;
                    var before=rig.Momentum();var prior=rig.LsdCondition;
                    var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas,0,0,steer,parkingBrake:park));
                    var t=rig.LastLsdCondition;var current=rig.LsdCondition;
                    double momentum=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    double heat=0;for(int w=0;w<4;w++)heat+=rig.LastBrakeThermal((RefinedSuspensionSupport.Corner)w).Input;
                    Require(Finite(momentum)&&momentum<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                        tick.DifferentialLoss>=0&&tick.TireLoss>=-1e-7&&tick.BrakeLoss>=-1e-7&&
                        Math.Abs(heat-tick.BrakeLoss)<1e-5&&rig.LastMechanicalParkingLoss<=tick.BrakeLoss+1e-8&&
                        (park||rig.LastMechanicalParkingLoss==0),"Endurance vehicle mechanical audit");
                    Require(rig.LastLsdAppliedFactor==prior.Factor&&rig.LastDifferentialAbsoluteImpulse<=rig.LastDifferentialImpulseBudget+1e-8&&
                        rig.LastDifferentialImpulseBudget<=200*dt*prior.Factor+1e-6&&
                        current.Wear>=prior.Wear&&current.Factor>=.12-1e-12&&current.Factor<=1&&
                        t.Input==tick.DifferentialLoss&&t.Cooled>=0&&Math.Abs(t.Residual)<1e-7,"Endurance vehicle LSD audit");
                    if(t.Input==0)Require(current.Wear==prior.Wear&&current.Heat<=prior.Heat,"Zero-work condition isolation");
                    input+=t.Input;removed+=t.Cooled;cycleInput+=t.Input;cycleCooled+=t.Cooled;
                    if(physical)
                    {
                        var thermal=session.LastThermalTick;
                        Require(thermal.Input.FinalDrive==tick.EngineFinalDriveLoss,"Differential heat counted once");
                        otherInput+=thermal.Input.Total;otherRemoved+=thermal.Cooled.Total;
                    }
                    double combinedResidual=session.TotalThermalEnergy-initial.Heat-input-otherInput+removed+otherRemoved;
                    Require(Finite(combinedResidual)&&Math.Abs(combinedResidual)<1e-5+1e-10*(initial.Heat+input+otherInput),
                        "Endurance cumulative combined heat");
                    var heading=session.Heading;var velocity=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                    bool valid=forward>=SpatialEscController.MinimumSpeed;
                    double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                    double yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(previousHeading,heading),Vector3.up),Vector3.Dot(previousHeading,heading))/dt;
                    previousHeading=heading;
                    double gap=Math.Abs(rig.Rpm(RefinedSuspensionSupport.Corner.RearLeft)-rig.Rpm(RefinedSuspensionSupport.Corner.RearRight));
                    Require(Finite(forward)&&Finite(side)&&Finite(slip)&&Finite(yaw)&&Finite(gap),"Endurance motion metrics");
                    if(valid){validTicks++;peakSlip=Math.Max(peakSlip,Math.Abs(slip));}
                    peakTemp=Math.Max(peakTemp,current.TemperatureC);minFactor=Math.Min(minFactor,rig.LastLsdAppliedFactor);
                    peakGap=Math.Max(peakGap,gap);peakYaw=Math.Max(peakYaw,Math.Abs(yaw));
                    parkingWork+=rig.LastMechanicalParkingLoss;axleInput+=Math.Abs(tick.RearInputAngularImpulse);
                    csv.WriteLine(FormattableString.Invariant($"{(physical?1:0)},{(splitGrip?1:0)},{seed},{cycle+1},{phase},{k+1},{gas:R},{steer:R},{(park?1:0)},{forward:R},{side:R},{yaw:R},{slip:R},{(valid?1:0)},{gap:R},{tick.RearInputAngularImpulse:R},{rig.LastDifferentialAbsoluteImpulse:R},{rig.LastDifferentialImpulseBudget:R},{t.Input:R},{current.Heat:R},{t.Cooled:R},{current.TemperatureC:R},{current.Wear:R},{rig.LastLsdAppliedFactor:R},{tick.BrakeLoss:R},{tick.TireLoss:R},{combinedResidual:R}"));
                    ticks++;
                }
                summary.WriteLine(FormattableString.Invariant($"{(physical?1:0)},{(splitGrip?1:0)},{seed},{cycle+1},{cycleTicks},{cycleInput:R},{cycleCooled:R},{rig.LsdCondition.TemperatureC:R},{peakTemp:R},{rig.LsdCondition.Wear:R},{minFactor:R},{peakGap:R},{peakYaw:R},{validTicks},{peakSlip:R},{parkingWork:R},{axleInput:R}"));
                vehicleParking+=parkingWork;
            }
            vehicleHeat+=input;vehicleCooled+=removed;
            session.Reset();
            Require(rig.LsdCondition.Heat==initial.Heat&&rig.LsdCondition.Wear==initial.Wear&&rig.LastLsdCondition.Input==0&&
                rig.LastDifferentialAbsoluteImpulse==0&&rig.LastDifferentialImpulseBudget==0,"Endurance seeded reset");
            trials++;
        }
        Require(benchTicks==7200&&benchWork>0&&trials==8&&ticks==8*2*cycleTicks&&vehicleHeat>0&&vehicleCooled>0&&vehicleParking>0,
            "Endurance coverage");
        Console.WriteLine($"VECTOR LAB LSD ENDURANCE PASS | {benchTicks} bench ticks | {trials} vehicle trials | {ticks} vehicle ticks | bench work {benchWork:R} J | vehicle heat {vehicleHeat:R} J | cooled {vehicleCooled:R} J");
    }

    private static void SpatialLsdConditionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double h=1.0/480,I=RefinedWheelRotation.DefaultInertia;
        var diff=new RefinedAxleDifferential(RefinedAxleDifferential.Mode.LimitedSlip,200,true,true);
        Require(diff.CouplingCapacity(400,20)==160&&diff.CouplingCapacity(-400,20)==100&&
            diff.CouplingCapacity(-400,-20)==160&&diff.CouplingCapacity(400,-20)==100&&
            diff.CouplingCapacity(-400,1)==130&&diff.CouplingCapacity(0,20)==60,"Power/coast ramp and reverse symmetry");
        int pure=0;
        foreach(double torque in new[]{-1000d,-400,0,400,1000})
        foreach(double carrier in new[]{-20d,-2,-1,0,1,2,20})
        foreach(double factor in new[]{0d,.12,.5,1})
        foreach(double gap in new[]{-100d,-1,0,1,100})
        {
            double left=carrier-gap*.5,right=carrier+gap*.5;
            var x=diff.Couple(left,right,I,h,true,torque,carrier,factor);
            var y=diff.Couple(-left,-right,I,h,true,-torque,-carrier,factor);
            double cap=diff.CouplingCapacity(torque,carrier,factor);
            Require(cap>=0&&cap<=200*factor+1e-10&&Math.Abs(x.LeftImpulse)<=cap*h+1e-10&&
                Math.Abs(x.Residual)<1e-10&&x.Loss>=0&&Math.Abs(x.Loss-.5*I*(left*left+right*right-x.LeftSpeed*x.LeftSpeed-x.RightSpeed*x.RightSpeed))<1e-8&&
                Math.Abs(x.LeftSpeed-x.RightSpeed)<=Math.Abs(gap)+1e-10&&Math.Abs(x.LeftSpeed+y.LeftSpeed)<1e-10&&
                Math.Abs(x.RightSpeed+y.RightSpeed)<1e-10&&Math.Abs(x.Loss-y.Loss)<1e-10,"Conditioned coupling passivity and symmetry");
            pure++;
        }
        var seed=new SpatialLsdCondition.State(600000,.5);
        Require(Math.Abs(seed.TemperatureC-260)<1e-10&&Math.Abs(seed.Factor-.26)<1e-10,"Thermal fade and wear");
        var stationary=SpatialLsdCondition.Step(seed,0,0,1);
        var moving=SpatialLsdCondition.Step(seed,0,30,1);
        Require(moving.Stored.Heat<stationary.Stored.Heat&&stationary.Stored.Heat<seed.Heat&&moving.Stored.Wear==seed.Wear,
            "Cooling without wear recovery");
        var partition=seed;
        for(int i=0;i<120;i++)partition=SpatialLsdCondition.Step(partition,0,30,1.0/120).Stored;
        Require(Math.Abs(partition.Heat-moving.Stored.Heat)<1e-6,"Cooling subdivision");
        var state=default(SpatialLsdCondition.State);double supplied=0,cooled=0;
        for(int k=0;k<7200;k++)
        {
            double loss=k<3600?200:0;
            var x=SpatialLsdCondition.Step(state,loss,k<3600?0:30,1.0/120);
            Require(x.Stored.Wear>=state.Wear&&x.Stored.Factor>=.12-1e-12&&x.Stored.Factor<=1&&
                Math.Abs(x.Residual)<1e-7&&x.Input==loss&&x.Cooled>=0,"Long condition ledger");
            state=x.Stored;supplied+=x.Input;cooled+=x.Cooled;
        }
        Require(Math.Abs(state.Heat-supplied+cooled)<1e-5&&state.Wear>0&&state.Factor<1,"Cumulative condition ledger");
        Require(SpatialLsdCondition.Step(new SpatialLsdCondition.State(0,.99),1000000,0,1).Stored.Wear==1,"Wear saturation");
        bool rejected=false;try{new RefinedAxleDifferential(RefinedAxleDifferential.Mode.LimitedSlip,200,false,true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Asymmetric dependency");
        rejected=false;try{new RefinedSpatialDrivingSession(experimentalLsdCondition:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Condition dependency");
        const int horizon=96;
        const float dt=RefinedSpatialDrivingSession.Dt;
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var csv=new StreamWriter("Logs/ResearchHarness/spatial-lsd-condition.csv");
        csv.WriteLine("physical,mode,tick,gas,parking,axle_input_nms,clutch_impulse_nms,clutch_budget_nms,clutch_loss_j,heat_j,temperature_c,wear,applied_factor,cooled_j,final_drive_heat_input_j");
        int trials=0,ticks=0;double totalConditionInput=0,totalConditionCooled=0;
        foreach(bool physical in new[]{false,true})
        foreach(int mode in new[]{0,1,2,3})
        {
            bool enabled=mode>=2;
            var initial=mode==3?seed:default;
            var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,
                road:new RefinedSpatialRoad(grip:1,gripLayout:RefinedSpatialRoad.GripLayout.SplitX,alternateGrip:.25f),
                experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:mode!=0,experimentalLsdCondition:enabled,initialLsdCondition:initial,
                experimentalPhysicalPowertrain:physical,experimentalThermal:physical,experimentalDrivetrainLosses:physical,
                experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalTireRelaxation:true,
                experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
                experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true);
            var rig=session.Rig;var v=Vector3.forward*8+Vector3.right*2;
            for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*v);}
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
            double heatIn=0,heatOut=0,allIn=0,allOut=0;
            for(int k=0;k<horizon;k++)
            {
                bool park=k>=24&&k<48;float gas=k<24?.5f:k<48?0:k<72?.75f:0;
                var before=rig.Momentum();var conditionBefore=rig.LsdCondition;
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas,0,0,k<48?.4f:k<72?-.4f:0,parkingBrake:park));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                var t=rig.LastLsdCondition;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&tick.DifferentialLoss>=0&&
                    rig.LastDifferentialAbsoluteImpulse<=rig.LastDifferentialImpulseBudget+1e-8&&
                    rig.LastDifferentialImpulseBudget<=200*dt*rig.LastLsdAppliedFactor+1e-6,"Conditioned axle mechanics");
                Require(rig.LastLsdAppliedFactor==(enabled?conditionBefore.Factor:1)&&rig.LsdCondition.Wear>=conditionBefore.Wear,
                    "Prior committed condition and irreversible wear");
                if(enabled)Require(t.Input==tick.DifferentialLoss&&Math.Abs(t.Residual)<1e-7&&t.Cooled>=0,"Separate committed clutch heat");
                else Require(t.Input==0&&rig.LsdCondition.Heat==0&&rig.LsdCondition.Wear==0,"Disabled condition isolation");
                heatIn+=t.Input;heatOut+=t.Cooled;
                double finalDriveInput=physical?session.LastThermalTick.Input.FinalDrive:0;
                if(physical)
                {
                    var thermal=session.LastThermalTick;
                    Require(finalDriveInput==tick.EngineFinalDriveLoss+(enabled?0:tick.DifferentialLoss),"No duplicate differential heat");
                    allIn+=thermal.Input.Total;allOut+=thermal.Cooled.Total;
                }
                csv.WriteLine(FormattableString.Invariant($"{(physical?1:0)},{mode},{k+1},{gas:R},{(park?1:0)},{tick.RearInputAngularImpulse:R},{rig.LastDifferentialAbsoluteImpulse:R},{rig.LastDifferentialImpulseBudget:R},{tick.DifferentialLoss:R},{rig.LsdCondition.Heat:R},{rig.LsdCondition.TemperatureC:R},{rig.LsdCondition.Wear:R},{rig.LastLsdAppliedFactor:R},{t.Cooled:R},{finalDriveInput:R}"));
                ticks++;
            }
            Require(Math.Abs(rig.LsdCondition.Heat-initial.Heat-heatIn+heatOut)<1e-6&&
                Math.Abs(session.TotalThermalEnergy-initial.Heat-heatIn-allIn+heatOut+allOut)<1e-5,"Integrated total thermal ledger");
            totalConditionInput+=heatIn;totalConditionCooled+=heatOut;
            session.Reset();
            Require(rig.LsdCondition.Heat==initial.Heat&&rig.LsdCondition.Wear==initial.Wear&&rig.LastLsdCondition.Input==0,"Seeded condition reset");
            trials++;
        }
        Require(pure==700&&trials==8&&ticks==768&&totalConditionInput>0&&totalConditionCooled>0,"LSD condition coverage");
        Console.WriteLine($"VECTOR LAB LSD CONDITION PASS | {pure} pure | {trials} trials | {ticks} ticks | heat {totalConditionInput:R} J | cooled {totalConditionCooled:R} J");
    }

    private static void SpatialDriftDifferentialChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        const double inertia=RefinedWheelRotation.DefaultInertia,h=1.0/480;
        RefinedAxleDifferential.Mode Kind(int mode)=>mode==0?RefinedAxleDifferential.Mode.Open:
            mode==3?RefinedAxleDifferential.Mode.Locked:RefinedAxleDifferential.Mode.LimitedSlip;
        var ramp=new RefinedAxleDifferential(RefinedAxleDifferential.Mode.LimitedSlip,200,true);
        Require(ramp.CouplingCapacity(0)==60&&ramp.CouplingCapacity(200)==110&&
            ramp.CouplingCapacity(-200)==110&&ramp.CouplingCapacity(1000)==200,"LSD torque ramp");
        int pure=0;
        foreach(int mode in new[]{0,1,2,3})
        foreach(double left in new[]{-100d,-10,0,10,100})
        foreach(double right in new[]{-100d,-10,0,10,100})
        foreach(double torque in new[]{-1000d,-200,0,200,1000})
        foreach(bool connected in new[]{false,true})
        {
            var diff=new RefinedAxleDifferential(Kind(mode),200,mode==2);
            var x=diff.Couple(left,right,inertia,h,connected,torque);
            var mirror=diff.Couple(right,left,inertia,h,connected,-torque);
            double energy=.5*inertia*(left*left+right*right-x.LeftSpeed*x.LeftSpeed-x.RightSpeed*x.RightSpeed);
            Require(Math.Abs(x.LeftSpeed+x.RightSpeed-left-right)<1e-10&&Math.Abs(x.Residual)<1e-10&&
                x.Loss>=0&&Math.Abs(x.Loss-energy)<1e-8&&Math.Abs(x.LeftSpeed-x.RightSpeed)<=Math.Abs(left-right)+1e-10,
                "Differential passivity and momentum");
            Require(Math.Abs(x.LeftSpeed-mirror.RightSpeed)<1e-10&&Math.Abs(x.RightSpeed-mirror.LeftSpeed)<1e-10&&
                Math.Abs(x.Loss-mirror.Loss)<1e-10,"Differential mirror");
            if(!connected||mode==0)Require(x.LeftImpulse==0&&x.Loss==0&&x.LeftSpeed==left&&x.RightSpeed==right,"Open/disconnected isolation");
            else if(mode==3)Require(Math.Abs(x.LeftSpeed-x.RightSpeed)<1e-10,"Locked equalization");
            else Require(Math.Abs(x.LeftImpulse)<=diff.CouplingCapacity(torque)*h+1e-10,"LSD impulse cap");
            pure++;
        }
        bool rejected=false;
        try{new RefinedAxleDifferential(RefinedAxleDifferential.Mode.Open,200,true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"LSD option dependency");
        const int horizon=96;
        const float dt=RefinedSpatialDrivingSession.Dt;
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var csv=new StreamWriter("Logs/ResearchHarness/spatial-drift-differential-ticks.csv");
        using var summary=new StreamWriter("Logs/ResearchHarness/spatial-drift-differential-summary.csv");
        csv.WriteLine("split_grip,physical,mode,tick,throttle,parking,rear_input_nms,clutch_abs_impulse_nms,clutch_budget_nms,clutch_loss_j,left_rpm,right_rpm,left_slip_m_s,right_slip_m_s,body_slip_deg,slip_valid,yaw_rad_s,drive_work_j,brake_loss_j,tire_loss_j");
        summary.WriteLine("split_grip,physical,mode,ticks,post_peak_rpm_gap,post_rms_rpm_gap,post_peak_slip_deg,post_valid_slip_ticks,post_peak_yaw_rad_s,total_clutch_impulse_nms,total_clutch_loss_j,total_abs_axle_input_nms");
        int trials=0,ticks=0;double rampWork=0,axleWork=0;
        foreach(bool splitGrip in new[]{false,true})
        foreach(bool physical in new[]{false,true})
        foreach(int mode in new[]{0,1,2,3})
        {
            var road=new RefinedSpatialRoad(grip:1,gripLayout:splitGrip?RefinedSpatialRoad.GripLayout.SplitX:RefinedSpatialRoad.GripLayout.Uniform,alternateGrip:.25f);
            var session=new RefinedSpatialDrivingSession(Kind(mode),road:road,
                experimentalTorqueSensitiveLsd:mode==2,experimentalPhysicalPowertrain:physical,
                experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalTireRelaxation:true,
                experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true);
            var rig=session.Rig;var velocity=Vector3.forward*8+Vector3.right*2;
            for(int i=0;i<rig.Model.NodeCount;i++)
            {
                var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*velocity);
            }
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,velocity*RefinedSpatialSuspension.WheelMass);
            var previousHeading=session.Heading;
            double peakGap=0,gapSquares=0,peakSlip=0,peakYaw=0,totalLoss=0,totalImpulse=0,totalInput=0;
            int validTicks=0;
            for(int k=0;k<horizon;k++)
            {
                bool park=k>=24&&k<48;float gas=k<24?.5f:k<48?0:k<72?.75f:0;
                var before=rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas,0,0,k<48?.4f:k<72?-.4f:0,parkingBrake:park));
                var heading=session.Heading;var v=rig.Solver.Momentum()/rig.SprungMass;
                double forward=Vector3.Dot(v,heading),side=Vector3.Dot(v,Vector3.Cross(Vector3.up,heading));
                bool valid=forward>=SpatialEscController.MinimumSpeed;
                double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                double yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(previousHeading,heading),Vector3.up),Vector3.Dot(previousHeading,heading))/dt;
                previousHeading=heading;
                var l=RefinedSuspensionSupport.Corner.RearLeft;var r=RefinedSuspensionSupport.Corner.RearRight;
                double left=rig.Rpm(l),right=rig.Rpm(r),gap=Math.Abs(left-right);
                double leftSlip=rig.AngularSpeed(l)*rig.EffectiveTireRadius(l)-Vector3.Dot(rig.HubVelocity(l),rig.WheelHeading(l));
                double rightSlip=rig.AngularSpeed(r)*rig.EffectiveTireRadius(r)-Vector3.Dot(rig.HubVelocity(r),rig.WheelHeading(r));
                double impulse=rig.LastDifferentialAbsoluteImpulse,budget=rig.LastDifferentialImpulseBudget;
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                double heat=0;for(int w=0;w<4;w++)heat+=rig.LastBrakeThermal((RefinedSuspensionSupport.Corner)w).Input;
                Require(Finite(left)&&Finite(right)&&Finite(leftSlip)&&Finite(rightSlip)&&Finite(slip)&&Finite(yaw)&&
                    residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    tick.DifferentialLoss>=0&&tick.TireLoss>=-1e-7&&tick.BrakeLoss>=-1e-7&&Math.Abs(heat-tick.BrakeLoss)<1e-5&&
                    rig.LastMechanicalParkingLoss<=tick.BrakeLoss+1e-8&&impulse>=0,"Drift axle energy and momentum");
                if(mode==0)Require(impulse==0&&budget==0&&tick.DifferentialLoss==0,"Open axle isolation");
                if(mode==1||mode==2)Require(impulse<=budget+1e-8&&budget<=200*dt+1e-6,"LSD cumulative capacity");
                if(mode==3)Require(gap<1e-7,"Locked axle final speed parity");
                if(physical)Require(Finite(tick.EngineEnergyResidual)&&Finite(tick.EngineMaxSliceResidual),"Physical engine audit finite");
                if(k>=48)
                {
                    peakGap=Math.Max(peakGap,gap);gapSquares+=gap*gap;peakYaw=Math.Max(peakYaw,Math.Abs(yaw));
                    if(valid){peakSlip=Math.Max(peakSlip,Math.Abs(slip));validTicks++;}
                }
                totalInput+=Math.Abs(tick.RearInputAngularImpulse);totalImpulse+=impulse;totalLoss+=tick.DifferentialLoss;
                csv.WriteLine(FormattableString.Invariant($"{(splitGrip?1:0)},{(physical?1:0)},{mode},{k+1},{gas:R},{(park?1:0)},{tick.RearInputAngularImpulse:R},{impulse:R},{budget:R},{tick.DifferentialLoss:R},{left:R},{right:R},{leftSlip:R},{rightSlip:R},{slip:R},{(valid?1:0)},{yaw:R},{tick.DriveWork:R},{tick.BrakeLoss:R},{tick.TireLoss:R}"));
                ticks++;
            }
            summary.WriteLine(FormattableString.Invariant($"{(splitGrip?1:0)},{(physical?1:0)},{mode},{horizon},{peakGap:R},{Math.Sqrt(gapSquares/(horizon-48)):R},{peakSlip:R},{validTicks},{peakYaw:R},{totalImpulse:R},{totalLoss:R},{totalInput:R}"));
            if(mode==2)rampWork+=totalLoss;
            axleWork+=totalInput;
            session.Reset();
            Require(rig.LastDifferentialAbsoluteImpulse==0&&rig.LastDifferentialImpulseBudget==0,"Differential telemetry reset");
            trials++;
        }
        Require(pure==1000&&trials==16&&ticks==1536&&rampWork>0&&axleWork>0,"Drift differential coverage");
        Console.WriteLine($"VECTOR LAB DRIFT DIFFERENTIAL PASS | {pure} pure | {trials} trials | {ticks} ticks | ramp loss {rampWork:R} J | axle impulse {axleWork:R} Nms");
    }

    private static void SpatialAdaptiveCountersteerChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double a?a.ToString("R",CultureInfo.InvariantCulture):
            x is float b?b.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        float Policy(double u,double v,double yaw,double grip,bool valid=true)=>RefinedDrivingHandling.RecoverySteer(u,v,yaw,grip,valid);
        int pure=0;
        foreach(double speed in new[]{-10d,0,3,3.1,4.5,6,10,20})
        foreach(double side in new[]{-20d,-2,-.01,0,.01,2,20})
        foreach(double yaw in new[]{-5d,-.5,0,.5,5})
        foreach(double grip in new[]{0d,.72,1})
        {
            double command=Policy(speed,side,yaw,grip);
            Require(Math.Abs(command)<=RefinedDrivingHandling.RecoveryMaximumCommand&&command==-Policy(speed,-side,-yaw,grip),
                "Recovery policy bounds/mirror");
            if(speed<=3)Require(command==0,"Recovery crawl/reverse neutral");
            Require(Policy(speed,side,yaw,grip,false)==0,"Invalid measurement neutral");
            pure++;
        }
        Require(Policy(8,2,0,1)>0&&Policy(8,-2,0,1)<0&&Policy(8,0,1,1)<0&&Policy(8,0,-1,1)>0&&
            Policy(8,0,0,1)==0&&Policy(8,.01,0,1)==0,"Recovery feedback signs/deadband");
        Require(Math.Abs(Policy(8,2,0,.72))<Math.Abs(Policy(8,2,0,1))&&
            Policy(double.NaN,0,0,1)==0&&Policy(8,double.PositiveInfinity,0,1)==0&&Policy(8,0,21,1)==0&&
            Policy(8,0,1,double.NaN)==0&&Policy(8,0,1,-1)==0,"Recovery authority and invalid input guard");
        // Same slip and yaw at different speeds isolates the smooth speed fade.
        Require(Math.Abs(Policy(4.5,1.125,0,1))<Math.Abs(Policy(6,1.5,0,1)),"Recovery speed fade");
        const float dt=RefinedSpatialDrivingSession.Dt;
        int horizon=extended?600:120,parkStart=extended?120:24,release=extended?240:48,straighten=extended?420:84;
        string prefix="Logs/ResearchHarness/spatial-adaptive-countersteer-"+(extended?"extended":"ci");
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var csv=new StreamWriter(prefix+"-ticks.csv");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        csv.WriteLine("grip,turn_sign,esc,mode,tick,parking,command,actual_steer_deg,prior_forward_m_s,prior_lateral_m_s,prior_yaw_rad_s,prior_rear_grip,prior_valid,forward_m_s,lateral_m_s,yaw_rad_s,slip_deg,slip_valid,rear_grip,brake_loss_j,tire_loss_j,parking_work_j,momentum_residual_ns");
        summary.WriteLine("grip,turn_sign,esc,mode,ticks,post_valid_slip_ticks,post_rms_slip_deg,post_peak_slip_deg,post_rms_yaw_rad_s,post_peak_yaw_rad_s,post_command_abs_integral_s,post_command_variation,final_speed_m_s,delta_rms_slip_deg,delta_rms_yaw_rad_s");
        int trials=0,ticks=0,active=0;double totalParking=0;
        foreach(float grip in new[]{1f,.25f})
        foreach(int sign in new[]{-1,1})
        foreach(bool esc in new[]{false,true})
        {
            var common=new double[release,10];
            double neutralRms=0,neutralYaw=0;
            foreach(int mode in new[]{0,1,2})
            {
                // 0 neutral, 1 fixed opposite, 2 measured feedback.
                var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                    experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:esc,
                    experimentalTireRelaxation:true,experimentalAbs:true,experimentalAbsValve:true,
                    experimentalEbd:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                    experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalEsc:esc,
                    experimentalAssistFailsafe:esc,experimentalEscRoadFrame:esc);
                var rig=session.Rig;var v=Vector3.forward*8+Vector3.right*(sign*2);
                for(int i=0;i<rig.Model.NodeCount;i++)
                {
                    var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*v);
                }
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
                var previousHeading=session.Heading;
                double priorForward=8,priorSide=sign*2,priorYaw=0,priorGrip=1;
                bool priorValid=true;
                double peakSlip=0,slipSquares=0,peakYaw=0,yawSquares=0,commandIntegral=0,commandVariation=0,previousCommand=0,finalSpeed=0;
                int validTicks=0;
                for(int k=0;k<horizon;k++)
                {
                    bool park=k>=parkStart&&k<release;
                    float command=k<release?sign*.45f:k>=straighten||mode==0?0:
                        mode==1?-sign*.45f:Policy(priorForward,priorSide,priorYaw,priorGrip,priorValid);
                    if(mode==2&&k>=release&&k<straighten)
                    {
                        if(!priorValid||priorForward<=3)Require(command==0,"Recovery invalid state command");
                        if(command!=0)active++;
                    }
                    double steerBefore=session.Steering;
                    var before=rig.Momentum();
                    var tick=session.Step(new RefinedSpatialDrivingSession.Input(steer:command,parkingBrake:park));
                    var heading=session.Heading;var velocity=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                    bool valid=forward>=RefinedDrivingHandling.RecoveryMinimumSpeed;
                    double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                    double yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(previousHeading,heading),Vector3.up),Vector3.Dot(previousHeading,heading))/dt;
                    previousHeading=heading;
                    double heat=0,rearGrip=0,escRequest=0;
                    for(int w=0;w<4;w++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)w;
                        heat+=rig.LastBrakeThermal(c).Input;escRequest=Math.Max(escRequest,rig.LastEscAddedTorque(c));
                        if(w>=2)rearGrip+=.5*rig.SlidingGripFactor(c);
                    }
                    double work=rig.LastMechanicalParkingLoss;
                    double error=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    Require(Finite(forward)&&Finite(side)&&Finite(yaw)&&Finite(slip)&&rearGrip>=SpatialSlidingGrip.MinimumFactor&&rearGrip<=1&&
                        Finite(error)&&error<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                        tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7&&work>=0&&work<=tick.BrakeLoss+1e-8&&
                        Math.Abs(heat-tick.BrakeLoss)<1e-5&&(!esc?escRequest==0:escRequest<=SpatialEscController.MaximumRequest),
                        "Recovery controller physics audit");
                    Require(Math.Abs(command)<=1&&Math.Abs(session.Steering)<=RefinedDrivingHandling.MaximumSteering+1e-5&&
                        Math.Abs(session.Steering-steerBefore)<=150*dt+1e-5&&rig.MechanicalParkingRequested==park&&
                        (park||work==0),"Recovery actuator and parking bounds");
                    if(k<release)
                    {
                        double[] measured={forward,side,yaw,rearGrip,work,tick.BrakeLoss,tick.TireLoss,escRequest,session.Steering,command};
                        for(int j=0;j<measured.Length;j++)
                        {
                            if(mode==0)common[k,j]=measured[j];
                            else Require(Math.Abs(measured[j]-common[k,j])<=1e-8,"Recovery pre-treatment parity");
                        }
                    }
                    else
                    {
                        if(valid){validTicks++;slipSquares+=slip*slip;peakSlip=Math.Max(peakSlip,Math.Abs(slip));}
                        yawSquares+=yaw*yaw;peakYaw=Math.Max(peakYaw,Math.Abs(yaw));
                        commandIntegral+=Math.Abs(command)*dt;commandVariation+=Math.Abs(command-previousCommand);
                    }
                    totalParking+=work;finalSpeed=Math.Sqrt(forward*forward+side*side);
                    csv.WriteLine(Csv(grip,sign,esc?1:0,mode,k+1,park?1:0,command,session.Steering,
                        priorForward,priorSide,priorYaw,priorGrip,priorValid?1:0,forward,side,yaw,slip,valid?1:0,rearGrip,
                        tick.BrakeLoss,tick.TireLoss,work,error));
                    priorForward=forward;priorSide=side;priorYaw=yaw;priorGrip=rearGrip;
                    priorValid=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0;
                    previousCommand=command;ticks++;
                }
                double rms=validTicks==0?0:Math.Sqrt(slipSquares/validTicks),yawRms=Math.Sqrt(yawSquares/(horizon-release));
                if(mode==0){neutralRms=rms;neutralYaw=yawRms;}
                summary.WriteLine(Csv(grip,sign,esc?1:0,mode,horizon,validTicks,rms,peakSlip,yawRms,peakYaw,commandIntegral,
                    commandVariation,finalSpeed,rms-neutralRms,yawRms-neutralYaw));
                session.Reset();
                Require(session.Steering==0&&!rig.MechanicalParkingRequested&&rig.LastMechanicalParkingLoss==0,"Recovery reset");
                trials++;
            }
        }
        Require(pure==840&&trials==24&&ticks==24*horizon&&active>0&&totalParking>0,"Adaptive recovery coverage");
        Console.WriteLine($"VECTOR LAB ADAPTIVE COUNTERSTEER PASS | {pure} pure | {trials} trials | {ticks} ticks | {active} active feedback ticks");
    }

    private static void SpatialParkingRecoveryChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double v)=>!double.IsNaN(v)&&!double.IsInfinity(v);
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double a?a.ToString("R",CultureInfo.InvariantCulture):
            x is float b?b.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        const float dt=RefinedSpatialDrivingSession.Dt;
        int horizon=extended?600:120,parkStart=extended?120:24,release=extended?240:48,
            straighten=extended?420:84;
        string prefix="Logs/ResearchHarness/spatial-parking-recovery-"+(extended?"extended":"ci");
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var samples=new StreamWriter(prefix+"-ticks.csv");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        samples.WriteLine("grip,turn_sign,esc,countersteer,tick,phase,steer_command,steer_actual,forward_m_s,side_m_s,slip_deg,slip_valid,yaw_rate_deg_s,rear_left_slip_m_s,rear_right_slip_m_s,parking_work_j,brake_loss_j,tire_loss_j,esc_request_nm,momentum_residual_ns");
        summary.WriteLine("grip,turn_sign,esc,countersteer,ticks,post_valid_ticks,post_peak_slip_deg,post_rms_slip_deg,post_peak_yaw_rate_deg_s,post_rms_yaw_rate_deg_s,final_speed_m_s,final_slip_deg,final_slip_valid,parking_work_j,post_brake_loss_j,post_tire_loss_j,post_esc_ticks,delta_post_peak_slip_deg,delta_post_rms_yaw_rate_deg_s");
        int trials=0,ticks=0;double totalParkingWork=0;
        foreach(float grip in new[]{1f,.25f})
        foreach(int sign in new[]{-1,1})
        foreach(bool esc in new[]{false,true})
        {
            var prefixControl=new double[release,10];
            double basePeak=0,baseYawRms=0;
            foreach(bool counter in new[]{false,true})
            {
                var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                    experimentalMechanicalParking:true,experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,
                    experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalBrakeThermal:true,
                    experimentalBrakeWear:true,experimentalTireRelaxation:true,experimentalEsc:esc);
                var rig=session.Rig;
                // Identical signed disturbance, zero initial spin. Warm-up is
                // simulated rather than setting rim spin or injecting yaw.
                var v=Vector3.forward*8+Vector3.right*(sign*2);
                for(int i=0;i<rig.Model.NodeCount;i++)
                {
                    var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*v);
                }
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
                var previousHeading=session.Heading;
                int validTicks=0,escTicks=0;
                double peak=0,slipSquares=0,peakYaw=0,yawSquares=0,parkingWork=0,postBrake=0,postTire=0,finalSlip=0,finalSpeed=0;
                bool finalValid=false;
                for(int k=0;k<horizon;k++)
                {
                    bool park=k>=parkStart&&k<release;
                    float steer=k<release?sign*.45f:counter&&k<straighten?-sign*.45f:0;
                    string phase=k<parkStart?"approach":park?"parking":k<straighten?"recovery":"straighten";
                    var before=rig.Momentum();
                    var tick=session.Step(new RefinedSpatialDrivingSession.Input(steer:steer,parkingBrake:park));
                    var heading=session.Heading;
                    var velocity=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                    bool valid=forward>=SpatialEscController.MinimumSpeed;
                    double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                    double yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(previousHeading,heading),Vector3.up),
                        Vector3.Dot(previousHeading,heading))*180/Math.PI/dt;
                    previousHeading=heading;
                    double RearSlip(RefinedSuspensionSupport.Corner c)=>rig.AngularSpeed(c)*rig.EffectiveTireRadius(c)-
                        Vector3.Dot(rig.HubVelocity(c),rig.WheelHeading(c));
                    double left=RearSlip(RefinedSuspensionSupport.Corner.RearLeft),right=RearSlip(RefinedSuspensionSupport.Corner.RearRight);
                    double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    double heat=0,escRequest=0;
                    for(int w=0;w<4;w++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)w;
                        heat+=rig.LastBrakeThermal(c).Input;escRequest=Math.Max(escRequest,rig.LastEscAddedTorque(c));
                        double used=rig.LastMechanicalParkingImpulse(c),torque=rig.LastMechanicalParkingTorque(c);
                        Require(used>=0&&used<=SpatialMechanicalParkingBrake.NominalTorque*dt+1e-8&&
                            torque>=0&&torque<=SpatialMechanicalParkingBrake.NominalTorque,"Recovery parking budget");
                        if(!park||w<2)Require(used==0&&torque==0&&rig.LastMechanicalParkingLossAt(c)==0,"Recovery parking release/isolation");
                    }
                    double work=rig.LastMechanicalParkingLoss;
                    Require(Finite(forward)&&Finite(side)&&Finite(slip)&&Finite(yaw)&&Finite(left)&&Finite(right)&&
                        Finite(residual)&&residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                        tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7&&work>=0&&work<=tick.BrakeLoss+1e-8&&
                        Math.Abs(heat-tick.BrakeLoss)<1e-5,"Recovery motion and energy audit");
                    Require(rig.MechanicalParkingRequested==park&&escRequest>=0&&escRequest<=SpatialEscController.MaximumRequest&&
                        (esc||escRequest==0),"Recovery actuator isolation");
                    // No treatment differences are permitted until release.
                    if(k<release)
                    {
                        double[] measured={forward,side,yaw,left,right,work,tick.BrakeLoss,tick.TireLoss,escRequest,session.Steering};
                        for(int j=0;j<measured.Length;j++)
                        {
                            if(!counter)prefixControl[k,j]=measured[j];
                            else Require(Math.Abs(measured[j]-prefixControl[k,j])<=1e-8,"Recovery pre-treatment parity");
                        }
                    }
                    parkingWork+=work;
                    if(k>=release)
                    {
                        if(valid){validTicks++;peak=Math.Max(peak,Math.Abs(slip));slipSquares+=slip*slip;}
                        peakYaw=Math.Max(peakYaw,Math.Abs(yaw));yawSquares+=yaw*yaw;
                        postBrake+=tick.BrakeLoss;postTire+=tick.TireLoss;if(escRequest>0)escTicks++;
                    }
                    finalSlip=slip;finalValid=valid;finalSpeed=Math.Sqrt(forward*forward+side*side);
                    samples.WriteLine(Csv(grip,sign,esc?1:0,counter?1:0,k+1,phase,steer,session.Steering,forward,side,slip,valid?1:0,yaw,
                        left,right,work,tick.BrakeLoss,tick.TireLoss,escRequest,residual));
                    ticks++;
                }
                double rms=validTicks==0?0:Math.Sqrt(slipSquares/validTicks),yawRms=Math.Sqrt(yawSquares/(horizon-release));
                if(!counter){basePeak=peak;baseYawRms=yawRms;}
                summary.WriteLine(Csv(grip,sign,esc?1:0,counter?1:0,horizon,validTicks,peak,rms,peakYaw,yawRms,finalSpeed,
                    finalSlip,finalValid?1:0,parkingWork,postBrake,postTire,escTicks,peak-basePeak,yawRms-baseYawRms));
                totalParkingWork+=parkingWork;
                session.Reset();
                Require(!rig.MechanicalParkingRequested&&rig.LastMechanicalParkingLoss==0&&session.Steering==0,"Recovery reset");
                trials++;
            }
        }
        Require(trials==16&&ticks==16*horizon&&totalParkingWork>0,"Recovery coverage and actual parking work");
        // Low-speed samples are explicitly invalid for body sideslip.
        // Opposite steering is an input comparison, not a guaranteed recovery.
        Console.WriteLine($"VECTOR LAB PARKING RECOVERY PASS | {trials} trials | {ticks} ticks | {prefix}-summary.csv");
    }

    private static void SpatialParkingDriftChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double v)=>!double.IsNaN(v)&&!double.IsInfinity(v);
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double a?a.ToString("R",CultureInfo.InvariantCulture):
            x is float b?b.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        const int horizon=48;
        const float dt=RefinedSpatialDrivingSession.Dt;
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var samples=new StreamWriter("Logs/ResearchHarness/spatial-parking-drift-ticks.csv");
        using var summary=new StreamWriter("Logs/ResearchHarness/spatial-parking-drift-summary.csv");
        samples.WriteLine("grip,scenario,esc,mode,tick,parking,forward_m_s,side_m_s,body_slip_deg,slip_valid,yaw_rate_deg_s,left_rear_slip_m_s,right_rear_slip_m_s,parking_work_j,brake_loss_j,tire_loss_j,esc_request_nm,abs_interventions,momentum_residual_ns");
        summary.WriteLine("grip,scenario,esc,mode,ticks,valid_slip_ticks,peak_abs_slip_deg,peak_abs_yaw_rate_deg_s,peak_abs_rear_slip_m_s,parking_work_j,brake_loss_j,tire_loss_j,esc_request_ticks,final_forward_m_s,delta_peak_slip_deg,delta_peak_yaw_rate_deg_s");
        int trials=0,ticks=0;double totalWork=0;
        foreach(float grip in new[]{1f,.25f})
        foreach(string scenario in new[]{"turn","seeded-slide"})
        foreach(bool esc in new[]{false,true})
        {
            var control=new double[horizon,8];
            double baseSlip=0,baseYaw=0;
            foreach(int mode in new[]{0,1,2})
            {
                // mode 0: no parking; 1: healthy parking; 2: both cables failed.
                var cable=new SpatialMechanicalParkingBrake.State(mode==2?1:0);
                var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                    experimentalMechanicalParking:true,initialParkingLeft:cable,initialParkingRight:cable,
                    experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,
                    experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalBrakeThermal:true,
                    experimentalBrakeWear:true,experimentalTireRelaxation:true,experimentalEsc:esc);
                var rig=session.Rig;
                // All paired trials start at the same velocity and zero wheel spin.
                var v=Vector3.forward*8+(scenario=="seeded-slide"?Vector3.right*2:Vector3.zero);
                for(int i=0;i<rig.Model.NodeCount;i++)
                {
                    var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*v);
                }
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
                double peakSlip=0,peakYaw=0,peakRear=0,work=0,brakeLoss=0,tireLoss=0;
                int validCount=0,escTicks=0;
                var previousHeading=session.Heading;
                for(int k=0;k<horizon;k++)
                {
                    bool park=mode!=0&&k>=16&&k<32;
                    var before=rig.Momentum();
                    var tick=session.Step(new RefinedSpatialDrivingSession.Input(steer:k<32?.45f:0,parkingBrake:park));
                    double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    var heading=session.Heading;
                    var velocity=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                    bool valid=forward>=SpatialEscController.MinimumSpeed;
                    double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                    double yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(previousHeading,heading),Vector3.up),
                        Vector3.Dot(previousHeading,heading))*180/Math.PI/dt;
                    previousHeading=heading;
                    double RearSlip(RefinedSuspensionSupport.Corner c)=>rig.Rpm(c)*(2*Math.PI/60)*rig.EffectiveTireRadius(c)-
                        Vector3.Dot(rig.HubVelocity(c),rig.WheelHeading(c));
                    double left=RearSlip(RefinedSuspensionSupport.Corner.RearLeft),right=RearSlip(RefinedSuspensionSupport.Corner.RearRight);
                    double heat=0,escRequest=0;
                    for(int w=0;w<4;w++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)w;
                        heat+=rig.LastBrakeThermal(c).Input;escRequest=Math.Max(escRequest,rig.LastEscAddedTorque(c));
                        double torque=rig.LastMechanicalParkingTorque(c),used=rig.LastMechanicalParkingImpulse(c);
                        Require(torque>=0&&torque<=SpatialMechanicalParkingBrake.NominalTorque&&used>=0&&
                            used<=SpatialMechanicalParkingBrake.NominalTorque*dt+1e-8,"Drift parking wheel budget");
                        if(!park||mode==2||w<2)
                            Require(torque==0&&used==0&&rig.LastMechanicalParkingLossAt(c)==0,"Drift parking isolation");
                    }
                    double parking=rig.LastMechanicalParkingLoss;
                    Require(Finite(residual)&&residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                        tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7&&parking>=0&&parking<=tick.BrakeLoss+1e-8&&
                        Math.Abs(heat-tick.BrakeLoss)<1e-5,"Drift momentum/energy audit");
                    Require(Finite(forward)&&Finite(side)&&Finite(slip)&&Finite(yaw)&&Finite(left)&&Finite(right)&&
                        escRequest>=0&&escRequest<=SpatialEscController.MaximumRequest&&(esc||escRequest==0),
                        "Drift finite metrics and ESC isolation");
                    // Failed cables are a negative control, not just an absence of work.
                    double[] measured={forward,side,yaw,left,right,tick.BrakeLoss,tick.TireLoss,escRequest};
                    for(int j=0;j<measured.Length;j++)
                    {
                        if(mode==0)control[k,j]=measured[j];
                        if(mode==2)Require(Math.Abs(measured[j]-control[k,j])<=1e-8,"Failed cables changed control trajectory");
                    }
                    if(valid){validCount++;peakSlip=Math.Max(peakSlip,Math.Abs(slip));}
                    peakYaw=Math.Max(peakYaw,Math.Abs(yaw));peakRear=Math.Max(peakRear,Math.Max(Math.Abs(left),Math.Abs(right)));
                    work+=parking;brakeLoss+=tick.BrakeLoss;tireLoss+=tick.TireLoss;if(escRequest>0)escTicks++;
                    samples.WriteLine(Csv(grip,scenario,esc?1:0,mode,k+1,park?1:0,forward,side,slip,valid?1:0,yaw,left,right,
                        parking,tick.BrakeLoss,tick.TireLoss,escRequest,tick.AbsInterventions,residual));
                    ticks++;
                }
                if(mode==0){baseSlip=peakSlip;baseYaw=peakYaw;}
                if(mode==1)totalWork+=work;else Require(work==0,"Inactive parking produced work");
                summary.WriteLine(Csv(grip,scenario,esc?1:0,mode,horizon,validCount,peakSlip,peakYaw,peakRear,
                    work,brakeLoss,tireLoss,escTicks,session.ForwardSpeed,peakSlip-baseSlip,peakYaw-baseYaw));
                session.Reset();
                Require(!rig.MechanicalParkingRequested&&rig.LastMechanicalParkingLoss==0&&
                    rig.ParkingCable(RefinedSuspensionSupport.Corner.RearLeft).Equals(cable)&&
                    rig.ParkingCable(RefinedSuspensionSupport.Corner.RearRight).Equals(cable),"Drift reset");
                trials++;
            }
        }
        Require(trials==24&&ticks==1152&&totalWork>0,"Parking drift coverage and actual work");
        // This short diagnostic reports differences, not an asserted drift
        // threshold, ESC benefit or measured vehicle handling calibration.
        Console.WriteLine($"VECTOR LAB PARKING DRIFT PASS | {trials} trials | {ticks} ticks | parking work {totalWork:R} J");
    }

    private static void SpatialMechanicalParkingChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        int pure=0;
        foreach(double damage in new[]{0d,.25,.75,1d})
        foreach(double capacity in new[]{0d,.5,1d})
        foreach(bool attached in new[]{false,true})
        foreach(double spin in new[]{-20d,-.1,0,.1,20d})
        foreach(double service in new[]{0d,500,4500,5000})
        {
            var state=new SpatialMechanicalParkingBrake.State(damage);
            double torque=SpatialMechanicalParkingBrake.AdditionalTorque(service,state.Torque(capacity,attached));
            double budget=torque/480;
            var step=SpatialMechanicalParkingBrake.Apply(spin,1.2,budget);
            Require(torque>=0&&torque+service<=5000&&Math.Abs(step.Impulse)<=budget+1e-12&&
                Math.Abs(step.Spin)<=Math.Abs(spin)+1e-12&&step.Loss>=0&&
                Math.Abs(1.2*(step.Spin-spin)-step.Impulse)<1e-10&&
                Math.Abs(.6*(spin*spin-step.Spin*step.Spin)-step.Loss)<1e-10,"Parking passive impulse and capacity");
            if(!attached||damage==1||capacity==0)Require(torque==0&&step.Impulse==0&&step.Loss==0,"Parking unavailable");
            pure++;
        }
        var cable=new SpatialMechanicalParkingBrake.State(.2);
        Require(cable.Impact(499).CableDamage==.2&&cable.Impact(1500).CableDamage>.2&&cable.Impact(2500).CableDamage==1,"Cable impact progression");
        int trials=0,ticks=0;double isolatedWork=0;
        foreach(bool physical in new[]{false,true})
        foreach(bool coupled in new[]{false,true})
        foreach(int fault in new[]{0,1,2,3})
        {
            bool hydraulicFailed=fault!=0,oneCable=fault==2,bothCables=fault==3;
            var circuit=hydraulicFailed?new SpatialBrakeHydraulics.State(1,0):default;
            var left=new SpatialMechanicalParkingBrake.State(oneCable||bothCables?1:0);
            var right=new SpatialMechanicalParkingBrake.State(bothCables?1:0);
            var road=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,.1f,useClosestPointContact:true,useBodyTerrainContact:true,bodyTerrainFriction:.4f);
            var session=new RefinedSpatialDrivingSession(road:road,alignInitialRoad:true,settleInitialRoad:true,
                experimentalMechanicalParking:true,initialParkingLeft:left,initialParkingRight:right,
                experimentalLowSpeedTraction:true,experimentalLowSpeedBrakeCoupling:coupled,experimentalTireRelaxation:true,
                experimentalPhysicalPowertrain:physical,experimentalBrakeThermal:true,experimentalBrakeWear:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalAbs:true,experimentalAbsValve:true,
                experimentalEbd:true,experimentalTcs:true,initialCircuitA:circuit,initialCircuitB:circuit);
            var rig=session.Rig;
            // Seed a signed rolling disturbance independent of the engine.
            var v=Vector3.forward*.15f;
            for(int i=0;i<rig.Model.NodeCount;i++)
            {
                var node=rig.Model.Node(i);if(!node.Fixed)rig.Solver.ApplyImpulse(i,node.Mass*v);
            }
            for(int i=0;i<4;i++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,v*RefinedSpatialSuspension.WheelMass);
            double parkingWork=0;
            for(int k=0;k<48;k++)
            {
                bool park=k<32,service=k>=16&&k<40;
                var before=rig.Momentum();var tick=session.Step(new RefinedSpatialDrivingSession.Input(brake:service,parkingBrake:park));
                double error=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(error<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    Math.Abs(tick.EngineEnergyResidual)<1e-4&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Parking runtime audit");
                double heat=0;
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;heat+=rig.LastBrakeThermal(c).Input;
                    double loss=rig.LastMechanicalParkingLossAt(c),used=rig.LastMechanicalParkingImpulse(c),torque=rig.LastMechanicalParkingTorque(c);
                    Require(loss>=0&&used>=0&&used<=SpatialMechanicalParkingBrake.NominalTorque*RefinedSpatialDrivingSession.Dt+1e-8&&
                        torque>=0&&torque<=SpatialMechanicalParkingBrake.NominalTorque,"Parking per-wheel budget");
                    if(!park||w<2||(w==2&&(oneCable||bothCables))||(w==3&&bothCables))
                        Require(loss==0&&used==0&&torque==0,"Parking channel isolation");
                    if(hydraulicFailed)Require(rig.BrakePressure(c).Fraction==0&&rig.EffectiveBrakeFactor(c)==0,"No hydraulic resurrection");
                }
                Require(rig.MechanicalParkingRequested==park&&Math.Abs(heat-tick.BrakeLoss)<1e-5&&
                    rig.LastMechanicalParkingLoss<=tick.BrakeLoss+1e-8,"Shared rotor energy counted once");
                if(hydraulicFailed)Require(Math.Abs(tick.BrakeLoss-rig.LastMechanicalParkingLoss)<1e-8,"Only independent mechanical brake work");
                parkingWork+=rig.LastMechanicalParkingLoss;ticks++;
            }
            if(bothCables)Require(parkingWork==0,"Both cables failed");
            else Require(parkingWork>0,"Actual mechanical work");
            if(fault==1)isolatedWork+=parkingWork;
            session.Reset();
            Require(!rig.MechanicalParkingRequested&&rig.LastMechanicalParkingLoss==0&&
                rig.ParkingCable(RefinedSuspensionSupport.Corner.RearLeft).Equals(left)&&
                rig.ParkingCable(RefinedSuspensionSupport.Corner.RearRight).Equals(right),"Parking reset seed");
            trials++;
        }
        Require(pure==480&&trials==16&&ticks==768&&isolatedWork>0,"Mechanical parking coverage");
        Console.WriteLine($"VECTOR LAB MECHANICAL PARKING PASS | {pure} pure | {trials} trials | {ticks} ticks | isolated work {isolatedWork:R} J");
    }

    private static void SpatialLowSpeedEndurance(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double d?d.ToString("R",CultureInfo.InvariantCulture):
            x is float f?f.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        const float dt=RefinedSpatialDrivingSession.Dt;
        // Arm, hold/timeout, parking, re-arm, launch, stop, coast.
        // CI is a short smoke; only extended covers the nominal hold timeout.
        int[] lengths=extended?new[]{120,240,240,120,120,120,120}:new[]{8,8,8,8,8,8,8};
        int cycleTicks=0;foreach(int length in lengths)cycleTicks+=length;
        int cycles=extended?2:1,horizon=cycleTicks*cycles;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-low-speed-endurance-"+(extended?"extended":"ci");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var samples=new StreamWriter(prefix+"-ticks.csv");
        using var paired=new StreamWriter(prefix+"-paired.csv");
        summary.WriteLine("scenario,grade,grip,physical,coupled,ticks,seconds,cycles,hold_peak_excursion_m,parking_peak_excursion_m,hold_peak_speed_m_s,parking_peak_speed_m_s,hold_speed_variation_m_s,parking_speed_variation_m_s,hold_wheel_rim_variation_m_s,parking_wheel_rim_variation_m_s,peak_coupled_residual_m_s,hold_ticks,release_ticks,parking_ticks,brake_loss_j,tire_loss_j,cooled_j,heat_residual_j,final_fill_a,min_brake_factor,coupled_contacts,passes,contact_evaluations,brake_evaluations,mean_step_ms,p95_step_ms,max_step_ms,peak_momentum_error_ns,peak_engine_error_j");
        samples.WriteLine("scenario,physical,coupled,tick,cycle,phase,z_m,forward_m_s,phase_excursion_m,hold_state,hold_remaining_s,hold_request_nm,parking,fl_rim_m_s,fr_rim_m_s,rl_rim_m_s,rr_rim_m_s,peak_coupled_residual_m_s,coupled_contacts,passes,fixed_points,budget_stops,brake_loss_j,tire_loss_j,heat_residual_j,fill_a,fill_b,min_brake_factor,momentum_error_ns,engine_error_j");
        paired.WriteLine("scenario,physical,delta_hold_peak_excursion_m,delta_parking_peak_excursion_m,delta_hold_peak_speed_m_s,delta_parking_peak_speed_m_s,delta_hold_wheel_rim_variation_m_s,delta_parking_wheel_rim_variation_m_s,delta_brake_loss_j,delta_tire_loss_j,delta_mean_step_ms");
        int trials=0,pairs=0,totalTicks=0;long actualCoupled=0;int healthyHoldTrials=0,leakTrials=0,failedTrials=0;
        foreach(string scenario in new[]{"uphill-dry","downhill-dry","uphill-low-grip","downhill-low-grip","failed-circuit","hot-leaking"})
        foreach(bool physical in new[]{false,true})
        {
            float slope=scenario.StartsWith("downhill",StringComparison.Ordinal)||scenario=="hot-leaking"?-.1f:.1f;
            float grip=scenario.Contains("low-grip")?.15f:scenario=="hot-leaking"?.25f:1f;
            bool failed=scenario=="failed-circuit",hot=scenario=="hot-leaking";
            var circuit=failed?new SpatialBrakeHydraulics.State(1,0):hot?new SpatialBrakeHydraulics.State(.65,.25):default;
            var rotor=hot?new SpatialBrakeThermal.State((720-SpatialBrakeThermal.AmbientC)*SpatialBrakeThermal.HeatCapacity):default;
            var fluid=hot?new SpatialBrakeFluid.State(SpatialBrakeFluid.BoilEnergy+.4*SpatialBrakeFluid.LatentEnergy):default;
            var comparison=new double[2,9];
            foreach(bool coupled in new[]{false,true})
            {
                var road=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,slope,grip:grip,useClosestPointContact:true,
                    useBodyTerrainContact:true,bodyTerrainFriction:.4f);
                var session=new RefinedSpatialDrivingSession(road:road,alignInitialRoad:true,settleInitialRoad:true,
                    experimentalHillHold:true,experimentalPhysicalPowertrain:physical,
                    experimentalLowSpeedTraction:true,experimentalLowSpeedBrakeCoupling:coupled,experimentalTireRelaxation:true,
                    experimentalCamberTraction:true,experimentalLoadSensitivity:true,experimentalTireCondition:true,
                    experimentalTirePressure:true,experimentalPressureMechanics:true,experimentalAbs:true,experimentalTcs:true,
                    experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalBrakeHydraulics:true,
                    experimentalBrakeFluid:true,experimentalBrakePressure:true,experimentalAbsValve:true,experimentalEbd:true,
                    experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,experimentalAssistStabilization:true,
                    experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,experimentalRscRoadFrame:true,
                    initialCircuitA:circuit,initialBrakeHeat:rotor,initialFluidA:fluid,initialFluidB:fluid);
                var rig=session.Rig;
                double Heat()
                {
                    double q=rig.BrakeFluid(0).Heat+rig.BrakeFluid(1).Heat;
                    for(int w=0;w<4;w++)q+=rig.BrakeThermal((RefinedSuspensionSupport.Corner)w).Heat;
                    return q;
                }
                double initialHeat=Heat(),totalBrake=0,totalTire=0,totalCooling=0,peakMomentum=0,peakEngine=0,minFactor=1,peakSlip=0;
                double[] fill={rig.BrakeCircuit(0).Fill,rig.BrakeCircuit(1).Fill};
                var wear=new double[4];var treadWear=new double[4];var pressureLoss=new double[4];var heatDamage=new double[4];
                var previousRim=new double[4];var rim=new double[4];var times=new double[horizon];
                var phaseExcursion=new double[7];var phaseSpeed=new double[7];var speedVariation=new double[7];var rimVariation=new double[7];
                long contacts=0,passes=0,contactEvaluations=0,brakeEvaluations=0;
                int holdTicks=0,releaseTicks=0,parkingTicks=0,k=0;
                for(int cycle=0;cycle<cycles;cycle++)
                for(int phase=0;phase<lengths.Length;phase++)
                {
                    double phaseStart=session.Center.z;
                    double previousSpeed=session.ForwardSpeed;
                    for(int w=0;w<4;w++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)w;
                        previousRim[w]=rig.AngularSpeed(c)*rig.EffectiveTireRadius(c);
                    }
                    for(int n=0;n<lengths[phase];n++,k++)
                    {
                        bool parking=phase==2,braking=phase==0||phase==3||phase==5,gas=phase==4;
                        var input=new RefinedSpatialDrivingSession.Input(brake:braking,gas:gas,parkingBrake:parking);
                        double oldHeat=Heat();var before=rig.Momentum();
                        long start=System.Diagnostics.Stopwatch.GetTimestamp();
                        var tick=session.Step(input);
                        times[k]=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                        double error=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                        double axle=physical?0:Math.Abs(2*session.Powertrain.WheelTorque*dt-rig.LastEscRejectedAxleAngularImpulse-
                            rig.LastRscRejectedAxleAngularImpulse-tick.TcsRejectedAxleAngularImpulse-tick.RejectedAxleAngularImpulse-tick.RearInputAngularImpulse);
                        Require(Finite(error)&&error<.2&&axle<1e-6&&Math.Abs(tick.EngineEnergyResidual)<1e-4&&
                            tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&tick.BrakeLoss>=-1e-7&&
                            tick.TireLoss>=-1e-7&&tick.PressureRollingLoss>=-1e-7,"Low speed endurance mechanical ledger");
                        Require(session.LastParkingBrake==parking&&session.LastHillBrakeRequest>=0&&session.LastHillBrakeRequest<=900&&
                            session.HillHoldRemaining>=0&&session.HillHoldRemaining<=SpatialHillHold.HoldSeconds&&session.Ticks==k+1,
                            "Continuous hold state bounds");
                        if(parking)
                        {
                            Require(session.HillHoldState==SpatialHillHold.Phase.Off&&session.LastHillBrakeRequest==0,"Parking cancels hold");
                            parkingTicks++;
                        }
                        if(braking)Require(session.LastHillBrakeRequest==0,"Driver brake owns request");
                        if(phase==1&&n*dt>SpatialHillHold.HoldSeconds)
                            Require(session.LastHillBrakeRequest==0,"No hold beyond timeout");
                        if(session.HillHoldState==SpatialHillHold.Phase.Holding&&session.LastHillBrakeRequest>0)holdTicks++;
                        if(session.HillHoldState==SpatialHillHold.Phase.Releasing)releaseTicks++;
                        Require(rig.LastCoupledBrakeContacts<=rig.LastLowSpeedContacts&&rig.LastCoupledBrakePasses<=8*rig.LastCoupledBrakeContacts&&
                            (coupled||rig.LastCoupledBrakeContacts==0)&&Finite(rig.LastCoupledBrakePeakSlip),"Coupled iteration bounds");
                        contacts+=rig.LastCoupledBrakeContacts;passes+=rig.LastCoupledBrakePasses;
                        contactEvaluations+=rig.LastCoupledBrakeContactEvaluations;brakeEvaluations+=rig.LastCoupledBrakeEvaluations;
                        peakSlip=Math.Max(peakSlip,rig.LastCoupledBrakePeakSlip);
                        double cooled=0,heatInput=0,tickMin=1;
                        for(int w=0;w<4;w++)
                        {
                            var c=(RefinedSuspensionSupport.Corner)w;
                            var b=rig.LastBrakeThermal(c);var bw=rig.BrakeWear(c);var tread=rig.TireCondition(c);var pressure=rig.TirePressure(c);
                            double factor=rig.EffectiveBrakeFactor(c),caliper=rig.BrakePressure(c).Fraction;
                            int hydraulic=SpatialBrakeHydraulics.Circuit(w);
                            double ceiling=rig.BrakeCircuit(hydraulic).PressureFactor*rig.BrakeFluid(hydraulic).Factor;
                            Require(Finite(factor)&&factor>=0&&factor<=1&&caliper>=0&&caliper<=ceiling+1e-12&&
                                Finite(b.Stored.Heat)&&b.Stored.Heat>=0&&b.Cooled>=0&&
                                bw.Wear>=wear[w]&&bw.HeatDamage>=heatDamage[w]&&tread.Wear>=treadWear[w]&&pressure.PressureLoss>=pressureLoss[w],
                                "Endurance wheel health and monotonic wear");
                            if(failed&&hydraulic==0)Require(caliper==0&&factor==0&&b.Input==0,"Failed circuit cannot brake");
                            wear[w]=bw.Wear;heatDamage[w]=bw.HeatDamage;treadWear[w]=tread.Wear;pressureLoss[w]=pressure.PressureLoss;
                            cooled+=b.Cooled;heatInput+=b.Input;tickMin=Math.Min(tickMin,factor);
                            rim[w]=rig.AngularSpeed(c)*rig.EffectiveTireRadius(c);
                            Require(Finite(rim[w]),"Finite wheel rim speed");
                            rimVariation[phase]+=Math.Abs(rim[w]-previousRim[w]);previousRim[w]=rim[w];
                        }
                        for(int c=0;c<2;c++)
                        {
                            var state=rig.BrakeCircuit(c);var bf=rig.LastBrakeFluid(c);
                            Require(state.Fill>=0&&state.Fill<=fill[c]+1e-12&&Finite(bf.Stored.Heat)&&
                                bf.Stored.VaporFraction>=0&&bf.Stored.VaporFraction<=1&&bf.Cooled>=0,"Endurance circuit state");
                            fill[c]=state.Fill;cooled+=bf.Cooled;
                        }
                        double thermal=(Heat()-oldHeat)+cooled-tick.BrakeLoss;
                        Require(Math.Abs(heatInput-tick.BrakeLoss)<1e-5&&Math.Abs(thermal)<1e-5*Math.Max(1,tick.BrakeLoss),"Rotor/fluid energy balance");
                        totalBrake+=tick.BrakeLoss;totalTire+=tick.TireLoss;totalCooling+=cooled;
                        double cumulative=Heat()-initialHeat+totalCooling-totalBrake;
                        Require(Math.Abs(cumulative)<1e-5*Math.Max(1,totalBrake+horizon),"Cumulative thermal ledger");
                        double speed=session.ForwardSpeed,excursion=Math.Abs(session.Center.z-phaseStart);
                        Require(Finite(speed)&&Finite(excursion)&&Finite(Heat()),"Continuous motion finite");
                        phaseExcursion[phase]=Math.Max(phaseExcursion[phase],excursion);
                        phaseSpeed[phase]=Math.Max(phaseSpeed[phase],Math.Abs(speed));
                        speedVariation[phase]+=Math.Abs(speed-previousSpeed);previousSpeed=speed;
                        minFactor=Math.Min(minFactor,tickMin);peakMomentum=Math.Max(peakMomentum,error);
                        peakEngine=Math.Max(peakEngine,Math.Abs(tick.EngineEnergyResidual));
                        samples.WriteLine(Csv(scenario,physical?1:0,coupled?1:0,k+1,cycle+1,phase,session.Center.z,speed,excursion,
                            session.HillHoldState,session.HillHoldRemaining,session.LastHillBrakeRequest,parking?1:0,
                            rim[0],rim[1],rim[2],rim[3],rig.LastCoupledBrakePeakSlip,rig.LastCoupledBrakeContacts,rig.LastCoupledBrakePasses,
                            rig.LastCoupledBrakeFixedPoints,rig.LastCoupledBrakeBudgetStops,tick.BrakeLoss,tick.TireLoss,cumulative,
                            fill[0],fill[1],tickMin,error,tick.EngineEnergyResidual));
                        totalTicks++;
                    }
                }
                Require(k==horizon&&parkingTicks==lengths[2]*cycles&&totalBrake>=0&&totalTire>=0,"Endurance phase coverage");
                if(coupled){Require(contacts>0,"Actual coupled path");actualCoupled+=contacts;}
                if(scenario=="uphill-dry"||scenario=="downhill-dry")
                {Require(holdTicks>0&&totalBrake>0,"Healthy hold coverage");healthyHoldTrials++;}
                if(failed){Require(minFactor==0,"Failed brake capacity");failedTrials++;}
                if(hot){Require(fill[0]<circuit.Fill&&minFactor<1,"Hot leak persists");leakTrials++;}
                double sum=0;foreach(double t in times)sum+=t;Array.Sort(times);
                double mean=sum/horizon;
                int mode=coupled?1:0;
                var metrics=new[]{phaseExcursion[1],phaseExcursion[2],phaseSpeed[1],phaseSpeed[2],rimVariation[1],rimVariation[2],totalBrake,totalTire,mean};
                for(int m=0;m<metrics.Length;m++)comparison[mode,m]=metrics[m];
                double finalHeat=Heat()-initialHeat+totalCooling-totalBrake;
                summary.WriteLine(Csv(scenario,slope,grip,physical?1:0,mode,horizon,horizon*(double)dt,cycles,
                    phaseExcursion[1],phaseExcursion[2],phaseSpeed[1],phaseSpeed[2],speedVariation[1],speedVariation[2],rimVariation[1],rimVariation[2],
                    peakSlip,holdTicks,releaseTicks,parkingTicks,totalBrake,totalTire,totalCooling,finalHeat,fill[0],minFactor,
                    contacts,passes,contactEvaluations,brakeEvaluations,mean,times[(int)Math.Ceiling(.95*horizon)-1],times[horizon-1],peakMomentum,peakEngine));
                Console.WriteLine(Csv("VECTOR LAB LOW SPEED ENDURANCE TRIAL",scenario,physical?1:0,mode,horizon,phaseExcursion[1],phaseExcursion[2],contacts,finalHeat));
                session.Reset();
                Require(session.Ticks==0&&!session.LastParkingBrake&&session.HillHoldState==SpatialHillHold.Phase.Off&&
                    session.LastHillBrakeRequest==0&&rig.LastCoupledBrakeContacts==0&&rig.LastCoupledBrakePasses==0&&
                    Heat()==initialHeat&&rig.BrakeCircuit(0).Equals(circuit)&&rig.BrakeCircuit(1).Equals(default(SpatialBrakeHydraulics.State)),
                    "Endurance reset restores seed");
                trials++;summary.Flush();samples.Flush();
            }
            var delta=new object[11];delta[0]=scenario;delta[1]=physical?1:0;
            for(int m=0;m<9;m++)delta[m+2]=comparison[1,m]-comparison[0,m];
            paired.WriteLine(Csv(delta));paired.Flush();pairs++;
        }
        Require(trials==24&&pairs==12&&totalTicks==24*horizon&&actualCoupled>0&&healthyHoldTrials==8&&failedTrials==4&&leakTrials==4,
            "Low speed endurance scenario coverage");
        Console.WriteLine($"VECTOR LAB LOW SPEED ENDURANCE PASS | {trials} trials | {totalTicks} ticks | {prefix}-summary.csv");
    }

    private static void SpatialLowSpeedBrakePerformanceChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double h=1.0/480,inverse=1.0/40,radius=.33,inertia=1.2,rolling=inverse+radius*radius/inertia;
        int pure=0,fixedPoints=0,budgetStops=0;long fixedPasses=0,adaptivePasses=0,fixedCalls=0,adaptiveCalls=0;
        foreach(double u in new[]{-.3,-.1,0,.1,.3})
        foreach(double rim in new[]{-.3,-.1,0,.1,.3})
        foreach(double v in new[]{-.1,0,.1})
        foreach(double load in new[]{100d,3000})
        foreach(double surface in new[]{.15,1d})
        foreach(double budget in new[]{0d,.1,2,10})
        foreach(double weight in new[]{0d,.25,.5,1d})
        {
            double capX=load*surface*RefinedTireFriction.LongitudinalMu*h,capY=load*surface*RefinedTireFriction.LateralMu*h;
            var low=SpatialLowSpeedTraction.Evaluate(u,rim,v,0,0,load,surface,h,inverse,rolling);
            var a=SpatialLowSpeedBrakeCoupling.Evaluate(u,v,rim/radius,low.Longitudinal,low.Lateral,radius,inertia,inverse,capX,capY,budget,weight,false);
            var b=SpatialLowSpeedBrakeCoupling.Evaluate(u,v,rim/radius,low.Longitudinal,low.Lateral,radius,inertia,inverse,capX,capY,budget,weight,true);
            Require(a.Longitudinal==b.Longitudinal&&a.Lateral==b.Lateral&&a.Spin==b.Spin&&a.BrakeImpulse==b.BrakeImpulse&&
                a.ContactLoss==b.ContactLoss&&a.BrakeLoss==b.BrakeLoss&&a.FrictionUsed==b.FrictionUsed&&a.BrakeUsed==b.BrakeUsed&&
                a.RemainingSlip==b.RemainingSlip&&a.RemainingLateral==b.RemainingLateral,"Adaptive contact exact numeric parity");
            Require(a.Iterations==8&&b.Iterations<=8&&b.ContactEvaluations<=a.ContactEvaluations&&b.BrakeEvaluations<=a.BrakeEvaluations,"Adaptive call bounds");
            if(b.Reason==SpatialLowSpeedBrakeCoupling.StopReason.FixedPoint)
            {Require(b.Spin==0&&(weight==0||(b.RemainingSlip==0&&b.RemainingLateral==0)),"Fixed point qualification");fixedPoints++;}
            if(b.Reason==SpatialLowSpeedBrakeCoupling.StopReason.BudgetLimited)budgetStops++;
            fixedPasses+=a.Iterations;adaptivePasses+=b.Iterations;
            fixedCalls+=a.ContactEvaluations+a.BrakeEvaluations;adaptiveCalls+=b.ContactEvaluations+b.BrakeEvaluations;pure++;
        }
        Require(pure==4800&&fixedPoints>0&&budgetStops>0&&adaptivePasses<fixedPasses&&adaptiveCalls<fixedCalls,"Deterministic arithmetic savings");
        // Preserve the larger allowance of the final brake pass even if the
        // early brake calls have no effect. A nonzero slip may recreate spin.
        var recreated=SpatialLowSpeedBrakeCoupling.Evaluate(.1,0,0,0,0,radius,inertia,inverse,10,10,1,1);
        Require(recreated.Iterations>0&&recreated.BrakeUsed>0,"No premature stop with moving locked wheel");
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var report=new StreamWriter("Logs/ResearchHarness/spatial-low-speed-brake-performance.csv");
        report.WriteLine("slope,grip,physical,adaptive,ticks,mean_ms,p95_ms,max_ms,coupled_contacts,passes,contact_evaluations,brake_evaluations,fixed_points,budget_stops,peak_slip_m_s");
        int pairs=0,ticks=0;long runtimeContacts=0;
        const int horizon=48;
        foreach(float slope in new[]{-.1f,.1f})
        foreach(float grip in new[]{.2f,1f})
        foreach(bool physical in new[]{false,true})
        {
            RefinedSpatialDrivingSession Create(bool adaptive)
            {
                var road=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,slope,grip:grip,useClosestPointContact:true,useBodyTerrainContact:true,bodyTerrainFriction:.4f);
                var session=new RefinedSpatialDrivingSession(road:road,alignInitialRoad:true,settleInitialRoad:true,
                    experimentalHillHold:true,experimentalPhysicalPowertrain:physical,experimentalLowSpeedTraction:true,
                    experimentalLowSpeedBrakeCoupling:true,experimentalTireRelaxation:true,
                    experimentalBrakeThermal:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                    experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalTcs:true);
                session.Rig.AdaptiveLowSpeedBrakePasses=adaptive;return session;
            }
            var warmInput=new RefinedSpatialDrivingSession.Input(brake:true);
            Create(false).Step(warmInput);Create(true).Step(warmInput);
            var sessions=new[]{Create(false),Create(true)};
            var times=new[]{new double[horizon],new double[horizon]};
            var contacts=new long[2];var passes=new long[2];var contactCalls=new long[2];var brakeCalls=new long[2];
            var fixedCount=new long[2];var budgetCount=new long[2];var peak=new double[2];
            for(int k=0;k<horizon;k++)
            {
                var input=new RefinedSpatialDrivingSession.Input(brake:k<12,parkingBrake:k>=24&&k<36,gas:k>=36);
                for(int q=0;q<2;q++)
                {
                    int i=(q+k)%2;var session=sessions[i];var rig=session.Rig;var before=rig.Momentum();
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();var tick=session.Step(input);
                    times[i][k]=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                    double error=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    Require(error<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                        Math.Abs(tick.EngineEnergyResidual)<1e-4&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Adaptive physics audit");
                    contacts[i]+=rig.LastCoupledBrakeContacts;passes[i]+=rig.LastCoupledBrakePasses;
                    contactCalls[i]+=rig.LastCoupledBrakeContactEvaluations;brakeCalls[i]+=rig.LastCoupledBrakeEvaluations;
                    fixedCount[i]+=rig.LastCoupledBrakeFixedPoints;budgetCount[i]+=rig.LastCoupledBrakeBudgetStops;
                    peak[i]=Math.Max(peak[i],rig.LastCoupledBrakePeakSlip);ticks++;
                }
                var a=sessions[0];var b=sessions[1];var ar=a.Rig;var br=b.Rig;
                SpatialBenchmarkPlan.RequireAxialParity(a,b);
                Require(a.LastTick.Equals(b.LastTick)&&a.Center.Equals(b.Center)&&a.ForwardSpeed==b.ForwardSpeed&&
                    ar.LastCoupledBrakeContacts==br.LastCoupledBrakeContacts&&ar.LastCoupledBrakePeakSlip==br.LastCoupledBrakePeakSlip&&
                    ar.PhysicalEngineOmega==br.PhysicalEngineOmega,"Adaptive runtime exact tick parity");
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;
                    Require(ar.HubPosition(c).Equals(br.HubPosition(c))&&ar.HubVelocity(c).Equals(br.HubVelocity(c))&&
                        ar.AngularSpeed(c)==br.AngularSpeed(c)&&ar.BrakePressure(c).Equals(br.BrakePressure(c))&&
                        ar.BrakeThermal(c).Equals(br.BrakeThermal(c))&&ar.TireRelaxationState(c).Equals(br.TireRelaxationState(c)),"Adaptive wheel parity");
                }
            }
            Require(contacts[0]==contacts[1]&&contacts[0]>0&&passes[0]==8*contacts[0]&&passes[1]<=passes[0]&&
                contactCalls[1]<=contactCalls[0]&&brakeCalls[1]<=brakeCalls[0]&&peak[0]==peak[1],"Runtime work bounds");
            runtimeContacts+=contacts[0];
            for(int i=0;i<2;i++)
            {
                double sum=0;foreach(double t in times[i])sum+=t;Array.Sort(times[i]);
                report.WriteLine(FormattableString.Invariant($"{slope:R},{grip:R},{physical},{i==1},{horizon},{sum/horizon:R},{times[i][(int)Math.Ceiling(.95*horizon)-1]:R},{times[i][horizon-1]:R},{contacts[i]},{passes[i]},{contactCalls[i]},{brakeCalls[i]},{fixedCount[i]},{budgetCount[i]},{peak[i]:R}"));
                sessions[i].Reset();var rig=sessions[i].Rig;
                Require(rig.LastCoupledBrakePasses==0&&rig.LastCoupledBrakeContactEvaluations==0&&rig.LastCoupledBrakeEvaluations==0&&
                    rig.LastCoupledBrakeFixedPoints==0&&rig.LastCoupledBrakeBudgetStops==0&&rig.LastCoupledBrakePeakSlip==0,"Adaptive telemetry reset");
            }
            pairs++;
        }
        Require(pairs==8&&ticks==768&&runtimeContacts>0,"Adaptive runtime coverage");
        Console.WriteLine($"VECTOR LAB LOW SPEED BRAKE PERFORMANCE PASS | {pure} exact cases | passes {fixedPasses}->{adaptivePasses} | evaluations {fixedCalls}->{adaptiveCalls} | fixed {fixedPoints} | budget {budgetStops} | {ticks} ticks");
    }

    private static void SpatialLowSpeedBrakeCouplingChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double h=1.0/480,mass=40,inverse=1/mass,radius=.33,inertia=1.2,rolling=inverse+radius*radius/inertia;
        int pure=0;
        foreach(double u in new[]{-.3,-.1,0,.1,.3})
        foreach(double rim in new[]{-.3,-.1,0,.1,.3})
        foreach(double v in new[]{-.1,0,.1})
        foreach(double load in new[]{100d,3000})
        foreach(double surface in new[]{.15,1d})
        foreach(double budget in new[]{0d,.1,2,10})
        foreach(double weight in new[]{.25,.5,1d})
        {
            double omega=rim/radius,capX=load*surface*RefinedTireFriction.LongitudinalMu*h,capY=load*surface*RefinedTireFriction.LateralMu*h;
            var low=SpatialLowSpeedTraction.Evaluate(u,rim,v,0,0,load,surface,h,inverse,rolling);
            var result=SpatialLowSpeedBrakeCoupling.Evaluate(u,v,omega,low.Longitudinal,low.Lateral,radius,inertia,inverse,capX,capY,budget,weight);
            double nextU=u+result.Longitudinal*inverse,nextV=v+result.Lateral*inverse;
            double before=.5*mass*(u*u+v*v)+.5*inertia*omega*omega;
            double after=.5*mass*(nextU*nextU+nextV*nextV)+.5*inertia*result.Spin*result.Spin;
            Require(result.ContactLoss>=-1e-10&&result.BrakeLoss>=-1e-10&&
                Math.Abs(before-after-result.ContactLoss-result.BrakeLoss)<1e-9,"Coupled energy balance");
            Require(Math.Abs(inertia*(result.Spin-omega)-result.BrakeImpulse+radius*result.Longitudinal)<1e-10,"Coupled angular balance");
            Require(result.FrictionUsed<=1+1e-12&&result.BrakeUsed<=budget+1e-12&&
                Math.Abs(result.BrakeImpulse)<=result.BrakeUsed+1e-12&&
                Math.Pow(result.Longitudinal/capX,2)+Math.Pow(result.Lateral/capY,2)<=1+1e-10,"Shared impulse budgets");
            var mirror=SpatialLowSpeedBrakeCoupling.Evaluate(-u,-v,-omega,-low.Longitudinal,-low.Lateral,radius,inertia,inverse,capX,capY,budget,weight);
            Require(Math.Abs(mirror.Spin+result.Spin)<1e-10&&Math.Abs(mirror.Longitudinal+result.Longitudinal)<1e-10&&
                Math.Abs(mirror.Lateral+result.Lateral)<1e-10,"Signed coupled symmetry");
            pure++;
        }
        // With adequate grip and brake budget, repeated contact/brake
        // passes reduce the residual translation of a locked slow wheel.
        var initial=SpatialLowSpeedTraction.Evaluate(.1,0,0,0,0,10000,1,h,inverse,rolling);
        var stopped=SpatialLowSpeedBrakeCoupling.Evaluate(.1,0,0,initial.Longitudinal,initial.Lateral,radius,inertia,inverse,
            10000*RefinedTireFriction.LongitudinalMu*h,10000*RefinedTireFriction.LateralMu*h,20,1);
        Require(Math.Abs(.1+stopped.Longitudinal*inverse)<Math.Abs(.1+initial.Longitudinal*inverse)&&Math.Abs(stopped.Spin)<1e-10,"Locked wheel residual reduction");
        bool invalid=false;try{new RefinedSpatialDrivingSession(experimentalLowSpeedBrakeCoupling:true);}catch(ArgumentException){invalid=true;}
        Require(invalid,"Coupled brake dependency");
        int trials=0,ticks=0,contacts=0;
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var summary=new StreamWriter("Logs/ResearchHarness/spatial-coupled-brake-comparison.csv");
        summary.WriteLine("slope,grip,physical,coupled,hold_drift_m,peak_hold_speed_m_s,brake_loss_j,tire_loss_j,coupled_contacts");
        foreach(float slope in new[]{-.1f,.1f})
        foreach(float grip in new[]{.2f,1f})
        foreach(bool physical in new[]{false,true})
        foreach(bool enabled in new[]{false,true})
        {
            var road=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,slope,grip:grip,useClosestPointContact:true,useBodyTerrainContact:true,bodyTerrainFriction:.4f);
            var session=new RefinedSpatialDrivingSession(road:road,alignInitialRoad:true,settleInitialRoad:true,
                experimentalHillHold:true,experimentalPhysicalPowertrain:physical,experimentalLowSpeedTraction:true,
                experimentalLowSpeedBrakeCoupling:enabled,experimentalTireRelaxation:true,
                experimentalBrakeThermal:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalTcs:true);
            var rig=session.Rig;float start=session.Center.z,end=start;double peak=0,brake=0,tire=0;int count=0;
            for(int k=0;k<96;k++)
            {
                if(k==24)start=session.Center.z;
                if(k==72)end=session.Center.z;
                var before=rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(brake:k<24,parkingBrake:k>=48&&k<72,gas:k>=72));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    Math.Abs(tick.EngineEnergyResidual)<1e-4&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Coupled runtime ledger");
                double heat=0;for(int w=0;w<4;w++)heat+=rig.LastBrakeThermal((RefinedSuspensionSupport.Corner)w).Input;
                Require(Math.Abs(heat-tick.BrakeLoss)<1e-5,"Coupled brake heat");
                Require(rig.LastCoupledBrakeContacts<=rig.LastLowSpeedContacts&&(enabled||rig.LastCoupledBrakeContacts==0),"Coupled contact telemetry");
                if(k>=24&&k<72)peak=Math.Max(peak,Math.Abs(session.ForwardSpeed));
                count+=rig.LastCoupledBrakeContacts;brake+=tick.BrakeLoss;tire+=tick.TireLoss;ticks++;
            }
            if(enabled){Require(count>0,"Coupled branch exercised");contacts+=count;}
            summary.WriteLine(FormattableString.Invariant($"{slope:R},{grip:R},{physical},{enabled},{end-start:R},{peak:R},{brake:R},{tire:R},{count}"));
            session.Reset();Require(rig.LastCoupledBrakeContacts==0,"Coupled telemetry reset");trials++;
        }
        Require(pure==3600&&trials==16&&ticks==1536&&contacts>0,"Coupled brake coverage");
        Console.WriteLine("VECTOR LAB LOW SPEED BRAKE COUPLING PASS | "+pure+" pure | "+trials+" trials | "+ticks+" ticks");
    }

    private static void SpatialLowSpeedTractionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double h=1.0/480,inverse=1.0/40,radius=.33,rolling=inverse+radius*radius/1.2;
        int pure=0,sticking=0,saturated=0;
        foreach(double u in new[]{-.8,-.3,-.1,0,.1,.3,.8})
        foreach(double rim in new[]{-.8,-.3,-.1,0,.1,.3,.8})
        foreach(double v in new[]{-.5,-.1,0,.1,.5})
        foreach(double load in new[]{0d,100,3000})
        foreach(double grip in new[]{0d,.15,1,2})
        {
            var tire=RefinedTireFriction.Evaluate(u,v,rim/radius,load,radius,grip);
            double slip=rim-u;
            double x=Math.Sign(tire.LongitudinalForce)*Math.Min(Math.Abs(tire.LongitudinalForce*h),Math.Abs(slip)/rolling);
            double y=Math.Sign(tire.LateralForce)*Math.Min(Math.Abs(tire.LateralForce*h),Math.Abs(v)/inverse);
            var result=SpatialLowSpeedTraction.Evaluate(u,rim,v,x,y,load,grip,h,inverse,rolling);
            double jx=result.Longitudinal,jy=result.Lateral;
            double loss=jx*slip-jy*v-.5*(rolling*jx*jx+inverse*jy*jy);
            Require(loss>=-1e-10&&result.Weight>=0&&result.Weight<=1,"Passive low speed impulse");
            Require(Math.Abs(slip-jx*rolling)<=Math.Abs(slip)+1e-10&&Math.Abs(v+jy*inverse)<=Math.Abs(v)+1e-10,"No slip overshoot");
            if(load==0||grip==0)Require(jx==0&&jy==0,"No unsupported traction");
            else
            {
                double capX=load*grip*RefinedTireFriction.LongitudinalMu*h,capY=load*grip*RefinedTireFriction.LateralMu*h;
                Require(jx*jx/(capX*capX)+jy*jy/(capY*capY)<=1+1e-10,"Single friction budget");
                if(result.Weight==1&&!result.Saturated)
                {Require(Math.Abs(slip-jx*rolling)<1e-10&&Math.Abs(v+jy*inverse)<1e-10,"Unsaturated sticking");sticking++;}
                if(result.Weight>0&&result.Saturated)saturated++;
            }
            if(Math.Max(Math.Abs(v),Math.Max(Math.Abs(u),Math.Abs(rim)))>=SpatialLowSpeedTraction.ExitSpeed)
                Require(jx==x&&jy==y&&result.Weight==0,"High speed identity");
            var mirror=SpatialLowSpeedTraction.Evaluate(-u,-rim,-v,-x,-y,load,grip,h,inverse,rolling);
            Require(Math.Abs(mirror.Longitudinal+jx)<1e-12&&Math.Abs(mirror.Lateral+jy)<1e-12,"Signed mirror");
            pure++;
        }
        Require(pure==2940&&sticking>0&&saturated>0,"Pure low speed coverage");
        int pairs=0,ticks=0,active=0;
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var summary=new StreamWriter("Logs/ResearchHarness/spatial-low-speed-comparison.csv");
        summary.WriteLine("grade,grip,physical,low_speed,hold_drift_m,peak_hold_speed_m_s,launch_displacement_m,low_speed_contacts,saturated_contacts,brake_loss_j,tire_loss_j");
        foreach(float slope in new[]{-.1f,.1f})
        foreach(float grip in new[]{.2f,1f})
        foreach(bool physical in new[]{false,true})
        {
            RefinedSpatialDrivingSession Create(bool enabled)=>new RefinedSpatialDrivingSession(
                road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,slope,grip:grip,useClosestPointContact:true,useBodyTerrainContact:true,bodyTerrainFriction:.4f),
                alignInitialRoad:true,settleInitialRoad:true,experimentalHillHold:true,experimentalPhysicalPowertrain:physical,
                experimentalLowSpeedTraction:enabled,experimentalTireRelaxation:true,experimentalCamberTraction:true,
                experimentalBrakeThermal:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                experimentalAbs:true,experimentalAbsValve:true,experimentalTcs:true,experimentalEbd:true);
            foreach(bool enabled in new[]{false,true})
            {
                var session=Create(enabled);var rig=session.Rig;
                float holdStart=session.Center.z,launchStart=holdStart,holdEnd=holdStart;
                double peak=0,brake=0,tire=0;int count=0,sat=0;
                for(int k=0;k<96;k++)
                {
                    if(k==24)holdStart=session.Center.z;
                    if(k==60){holdEnd=session.Center.z;launchStart=holdEnd;}
                    var before=rig.Momentum();
                    var tick=session.Step(new RefinedSpatialDrivingSession.Input(brake:k<24,gas:k>=60));
                    double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                        Math.Abs(tick.EngineEnergyResidual)<1e-4&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Low speed physics audit");
                    double heat=0;for(int w=0;w<4;w++)heat+=rig.LastBrakeThermal((RefinedSuspensionSupport.Corner)w).Input;
                    Require(Math.Abs(heat-tick.BrakeLoss)<1e-5,"Low speed brake heat");
                    Require(rig.LastLowSpeedContacts>=rig.LastLowSpeedSaturated&&rig.LastLowSpeedPeakWeight>=0&&
                        rig.LastLowSpeedPeakWeight<=1&&(enabled||rig.LastLowSpeedContacts==0),"Low speed telemetry");
                    if(k>=24&&k<60)peak=Math.Max(peak,Math.Abs(session.ForwardSpeed));
                    count+=rig.LastLowSpeedContacts;sat+=rig.LastLowSpeedSaturated;
                    brake+=tick.BrakeLoss;tire+=tick.TireLoss;ticks++;
                }
                if(enabled){Require(count>0,"Actual low speed path");active+=count;}
                summary.WriteLine(FormattableString.Invariant($"{slope:R},{grip:R},{physical},{enabled},{holdEnd-holdStart:R},{peak:R},{session.Center.z-launchStart:R},{count},{sat},{brake:R},{tire:R}"));
                session.Reset();Require(rig.LastLowSpeedContacts==0&&rig.LastLowSpeedSaturated==0&&rig.LastLowSpeedPeakWeight==0,"Low speed reset");
            }
            pairs++;
        }
        Require(pairs==8&&ticks==1536&&active>0,"Low speed driving coverage");
        Console.WriteLine("VECTOR LAB LOW SPEED TRACTION PASS | "+pure+" pure | "+pairs+" pairs | "+ticks+" ticks");
    }

    private static void SpatialHillHoldChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        double dt=1.0/120;
        var hold=new SpatialHillHold();
        double Step(double slope=.1,double brake=0,double drive=0,double speed=0,bool usable=true,bool parking=false)=>
            hold.Step(dt,speed,slope,brake,drive,usable,parking);
        Require(Step(brake:.7)==0&&hold.State==SpatialHillHold.Phase.Armed,"Hill arm");
        Require(Step()==.7&&hold.State==SpatialHillHold.Phase.Holding,"Captured driver brake");
        double previous=Step(drive:1);
        Require(previous>0&&previous<.7&&hold.State==SpatialHillHold.Phase.Releasing,"Launch release");
        for(int i=0;i<48;i++){double next=Step(drive:1);Require(next<=previous+1e-12,"Monotonic launch release");previous=next;}
        Require(hold.State==SpatialHillHold.Phase.Off&&previous==0&&Step()==0,"No automatic rearm");
        Step(slope:-.1,brake:.5);
        for(int i=0;i<190;i++)Step(slope:-.1);
        Require(hold.State==SpatialHillHold.Phase.Off&&hold.Demand==0,"Hold timeout");
        foreach(int reason in new[]{0,1,2,3})
        {
            Step(brake:1);Step();
            Require(Step(slope:reason==0?0:.1,speed:reason==1?1:0,usable:reason!=2,parking:reason==3)==0&&
                hold.State==SpatialHillHold.Phase.Off,"Hill cancel guard");
        }
        int scenarios=0,ticks=0,activeTicks=0,parkingTicks=0;
        foreach(float slope in new[]{-.1f,.1f})
        foreach(bool physical in new[]{false,true})
        {
            var road=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,slope,useClosestPointContact:true,useBodyTerrainContact:true,bodyTerrainFriction:.4f);
            var session=new RefinedSpatialDrivingSession(road:road,alignInitialRoad:true,settleInitialRoad:true,
                experimentalHillHold:true,experimentalPhysicalPowertrain:physical,experimentalBrakeThermal:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalAbs:true,experimentalAbsValve:true,
                experimentalTcs:true,experimentalEbd:true,experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,
                experimentalEscRoadFrame:true,experimentalRscRoadFrame:true,experimentalAssistFailsafe:true);
            bool observed=false;
            for(int k=0;k<96;k++)
            {
                bool park=k>=72&&k<84;
                var rig=session.Rig;var before=rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:k>=36&&k<72,brake:k<24,parkingBrake:park));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    Math.Abs(tick.EngineEnergyResidual)<1e-4&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Hill drive ledger");
                double heat=0;for(int i=0;i<4;i++)heat+=rig.LastBrakeThermal((RefinedSuspensionSupport.Corner)i).Input;
                Require(Math.Abs(heat-tick.BrakeLoss)<1e-5,"Hill brake heat ledger");
                Require(session.LastParkingBrake==park&&session.LastHillBrakeRequest>=0&&session.LastHillBrakeRequest<=900,"Hold bounds");
                if(park){Require(session.LastHillBrakeRequest==0&&session.HillHoldState==SpatialHillHold.Phase.Off,"Parking priority");parkingTicks++;}
                if(k>=24&&k<36&&session.LastHillBrakeRequest>0){observed=true;activeTicks++;}
                ticks++;
            }
            Require(observed,"Actual hill hold after pedal release");
            session.Reset();Require(!session.LastParkingBrake&&session.LastHillBrakeRequest==0&&session.HillHoldState==SpatialHillHold.Phase.Off,"Hold reset");
            scenarios++;
        }
        Require(scenarios==4&&ticks==384&&activeTicks>0&&parkingTicks==48,"Hill coverage");
        Console.WriteLine("VECTOR LAB SPATIAL HILL HOLD PASS | "+activeTicks+" holding ticks | "+parkingTicks+" parking ticks");
    }

    private static void SpatialRoadEquilibriumChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool rejected=false;try{new RefinedSpatialDrivingSession(settleInitialRoad:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Settlement dependency");
        int trials=0,accepted=0,ticks=0;
        foreach(var shape in new[]{RefinedSpatialRoad.Profile.Grade,RefinedSpatialRoad.Profile.Bank,RefinedSpatialRoad.Profile.Ripple})
        foreach(float amplitude in new[]{-.05f,.05f,-.1f,.1f})
        {
            var road=new RefinedSpatialRoad(shape,amplitude,useClosestPointContact:true,useBodyTerrainContact:true,bodyTerrainFriction:.4f);
            var reference=new RefinedSpatialDrivingSession(road:road,alignInitialRoad:true);
            var session=new RefinedSpatialDrivingSession(road:road,alignInitialRoad:true,settleInitialRoad:true);
            var rig=session.Rig;var result=rig.InitialRoadEquilibrium;
            Require(result.Attempted&&result.Iterations<=SpatialRoadEquilibrium.MaxIterations&&
                result.InitialResidual>=0&&result.FinalResidual>=0&&result.FinalResidual<=result.InitialResidual,"Settlement bounded residual");
            // Independently evaluate committed physical spring and guide forces,
            // using the actual runtime road samples, not the Newton residual.
            double Measure(RefinedSpatialSuspension r)
            {
                var center=Vector3.zero;
                for(int n=0;n<r.Model.NodeCount;n++)center+=r.Solver.Position(n)*r.Model.Node(n).Mass;
                center/=r.SprungMass;
                var force=Vector3.down*(r.SprungMass*RefinedSuspensionSupport.Gravity);var moment=Vector3.zero;
                double sum=0;
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;var contact=r.EvaluateRoad(c,road);
                    var spring=contact.ForceOnBody;force+=spring;moment+=Vector3.Cross(contact.Mount-center,spring);
                    var hub=contact.GroundNormal*contact.GroundForce-spring+Vector3.down*(RefinedSpatialSuspension.WheelMass*RefinedSuspensionSupport.Gravity);
                    for(int j=0;j<2;j++)
                    {
                        var guide=r.EvaluateGuide(c,j);
                        hub+=guide.ForceOnHub;force-=guide.ForceOnHub;moment-=Vector3.Cross(guide.Anchor-center,guide.ForceOnHub);
                    }
                    sum+=hub.y*(double)hub.y;
                }
                return Math.Sqrt(sum+force.y*(double)force.y+.25*(moment.x*(double)moment.x+moment.z*(double)moment.z));
            }
            double before=Measure(reference.Rig),after=Measure(rig);
            Require(Math.Abs(before-result.InitialResidual)<.2&&Math.Abs(after-result.FinalResidual)<.2,"Independent static residual agreement");
            if(result.Accepted){Require(after<before*.98&&after<=.03*rig.TotalMass*RefinedSuspensionSupport.Gravity+.2,"Accepted settlement improvement");accepted++;}
            else SpatialBenchmarkPlan.RequireAxialParity(reference,session);
            var nodes=new Vector3[rig.Model.NodeCount];var hubs=new Vector3[4];
            for(int n=0;n<nodes.Length;n++)
            {
                nodes[n]=rig.Solver.Position(n);var sample=road.ContactAt(nodes[n]);
                Require(Vector3.Dot(nodes[n]-sample.Point,sample.Normal)>=rig.Model.Node(n).Radius+.004f,"Settled body clearance");
                Require(Math.Abs((nodes[n]-nodes[0]).magnitude-(reference.Rig.Solver.Position(n)-reference.Rig.Solver.Position(0)).magnitude)<1e-5,"Settled rigid body geometry");
            }
            for(int w=0;w<4;w++)
            {
                var c=(RefinedSuspensionSupport.Corner)w;hubs[w]=rig.HubPosition(c);
                for(int j=0;j<2;j++)Require(rig.EvaluateGuide(c,j).RestLength==reference.Rig.EvaluateGuide(c,j).RestLength,"Guide rest length unchanged");
            }
            for(int k=0;k<12;k++)
            {
                var momentum=rig.Momentum();var tick=session.Step(new RefinedSpatialDrivingSession.Input());
                double error=(rig.Momentum()-momentum-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(error<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&tick.TireLoss>=-1e-7,"Settled driving ledger");ticks++;
            }
            session.Reset();
            for(int n=0;n<nodes.Length;n++)Require((nodes[n]-rig.Solver.Position(n)).sqrMagnitude==0,"Settled node reset");
            for(int w=0;w<4;w++)Require((hubs[w]-rig.HubPosition((RefinedSuspensionSupport.Corner)w)).sqrMagnitude==0,"Settled hub reset");
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB ROAD EQUILIBRIUM | {shape} {amplitude:R} | accepted={result.Accepted} | before={before:R} | after={after:R}"));
            trials++;
        }
        Require(trials==12&&accepted>0&&ticks==144,"Static settlement coverage");
        Console.WriteLine("VECTOR LAB ROAD EQUILIBRIUM PASS | "+accepted+"/"+trials+" accepted | "+ticks+" ticks");
    }

    private static void SpatialRoadSpawnCameraChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var baseline=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        int placements=0,ticks=0,views=0;
        foreach(var shape in new[]{RefinedSpatialRoad.Profile.Grade,RefinedSpatialRoad.Profile.Bank,RefinedSpatialRoad.Profile.Ripple})
        foreach(float amplitude in new[]{-.1f,.1f})
        {
            var road=new RefinedSpatialRoad(shape,amplitude,useClosestPointContact:true,useBodyTerrainContact:true,bodyTerrainFriction:.4f);
            var session=new RefinedSpatialDrivingSession(road:road,alignInitialRoad:true);
            var rig=session.Rig;var solver=rig.Solver;
            var normal=road.At(Vector3.zero).Normal;
            Require(Vector3.Dot(rig.Attitude().Up,normal)>.9999f,"Body initially follows tangent");
            var positions=new Vector3[solver.NodeCount];var hubs=new Vector3[4];
            for(int i=0;i<positions.Length;i++)
            {
                positions[i]=solver.Position(i);
                var node=rig.Model.Node(i);var sample=road.ContactAt(positions[i]);
                Require(Vector3.Dot(positions[i]-sample.Point,sample.Normal)>=node.Radius+.008f,"Initial body clearance");
                Require(Math.Abs((positions[i]-solver.Position(0)).magnitude-(baseline.Rig.Solver.Position(i)-baseline.Rig.Solver.Position(0)).magnitude)<1e-5,"Rigid body geometry");
            }
            for(int w=0;w<4;w++)
            {
                var c=(RefinedSuspensionSupport.Corner)w;hubs[w]=rig.HubPosition(c);
                var sample=road.ContactAt(hubs[w]);
                Require(Vector3.Dot(hubs[w]-sample.Point,sample.Normal)>=baseline.Rig.HubPosition(c).y-.002f,"No added initial tire compression");
                for(int j=0;j<w;j++)Require(Math.Abs((hubs[w]-hubs[j]).magnitude-
                    (baseline.Rig.HubPosition(c)-baseline.Rig.HubPosition((RefinedSuspensionSupport.Corner)j)).magnitude)<1e-5,"Rigid hub geometry");
            }
            for(int k=0;k<8;k++)
            {
                var before=rig.Momentum();var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:k<4,brake:k>=4));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&tick.TireLoss>=-1e-7,"Road spawn physics audit");ticks++;
            }
            session.Reset();
            for(int i=0;i<positions.Length;i++)Require((positions[i]-solver.Position(i)).sqrMagnitude==0,"Road pose reset");
            for(int w=0;w<4;w++)Require((hubs[w]-rig.HubPosition((RefinedSuspensionSupport.Corner)w)).sqrMagnitude==0,"Road hub reset");
            placements++;
        }
        foreach(var road in new[]{new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,.5f),
            new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Bank,-.5f),
            new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Ripple,.3f,4),
            new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:6)})
        foreach(var mode in new[]{RefinedDrivingHandling.CameraMode.Chase,RefinedDrivingHandling.CameraMode.Near,RefinedDrivingHandling.CameraMode.Overhead})
        foreach(float heading in new[]{0f,90,180,270})
        {
            var center=road.At(new Vector3(2,0,5.9f)).Point+Vector3.up*.3f;
            var raw=RefinedDrivingHandling.CameraTarget(center,Quaternion.AngleAxis(heading,Vector3.up)*Vector3.forward,18,mode);
            // Deliberately emulate a below-terrain smoothed camera.
            raw=new RefinedDrivingHandling.CameraPose(raw.Position-Vector3.up*5,raw.Look,raw.Fov);
            var safe=RefinedDrivingHandling.ConstrainCamera(raw,road);
            Require(safe.Position.x==raw.Position.x&&safe.Position.z==raw.Position.z&&safe.Fov==raw.Fov&&
                safe.Position.y>=road.At(safe.Position).Point.y+RefinedDrivingHandling.CameraGroundClearance-1e-5,"Camera endpoint clearance");
            for(int i=0;i<=RefinedDrivingHandling.CameraSamples;i++)
            {
                var p=safe.Look+(safe.Position-safe.Look)*(i/(float)RefinedDrivingHandling.CameraSamples);
                Require(p.y>=road.At(p).Point.y+RefinedDrivingHandling.LookGroundClearance-1e-5,"Camera sampled line clearance");
            }
            views++;
        }
        var flatPose=RefinedDrivingHandling.CameraTarget(Vector3.zero,Vector3.forward,0,RefinedDrivingHandling.CameraMode.Chase);
        Require(RefinedDrivingHandling.ConstrainCamera(flatPose,null).Equals(flatPose),"No-road camera identity");
        Require(placements==6&&ticks==48&&views==48,"Road spawn/camera coverage");
        Console.WriteLine("VECTOR LAB ROAD SPAWN CAMERA PASS | "+placements+" placements | "+ticks+" ticks | "+views+" views");
    }

    private static void SpatialRoadPresetChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        Require(SpatialDrivingRoadPreset.Count==10&&SpatialDrivingRoadPreset.Create(SpatialDrivingRoadPreset.Mode.Legacy)==null&&
            SpatialDrivingRoadPreset.Create(SpatialDrivingRoadPreset.Mode.AdvancedFlat)==null,"Legacy flat solver retained");
        var curb=SpatialDrivingRoadPreset.Create(SpatialDrivingRoadPreset.Mode.Curb);
        Require(curb.Shape==RefinedSpatialRoad.Profile.Curb&&curb.UseCurbCcd&&curb.UseBodyTerrainContact&&curb.CurbStart==6&&curb.Amplitude==.15f,"Existing curb contract");
        int presets=0,triangles=0,ticks=0;
        for(int i=3;i<SpatialDrivingRoadPreset.Count;i++)
        {
            var mode=(SpatialDrivingRoadPreset.Mode)i;
            var road=SpatialDrivingRoadPreset.Create(mode);
            Require(road.UseBodyTerrainContact&&road.UseClosestPointContact&&!road.UseCurbCcd&&
                SpatialDrivingRoadPreset.Name(mode).Length>0&&SpatialDrivingRoadPreset.Instruction(mode).Length>0,"Road preset config");
            var mesh=SpatialDrivingRoadPreset.CreateMesh(road);
            Require(mesh.Vertices.Length==51681&&mesh.Normals.Length==mesh.Vertices.Length&&
                mesh.High.Length+mesh.Low.Length==307200,"Mesh topology and size");
            foreach(var group in new[]{mesh.High,mesh.Low})
            for(int j=0;j<group.Length;j+=3)
            {
                int ia=group[j],ib=group[j+1],ic=group[j+2];
                Require(ia>=0&&ia<mesh.Vertices.Length&&ib>=0&&ib<mesh.Vertices.Length&&ic>=0&&ic<mesh.Vertices.Length,"Mesh indices");
                var a=mesh.Vertices[ia];var b=mesh.Vertices[ib];var c=mesh.Vertices[ic];
                Require(Vector3.Cross(b-a,c-a).y>0,"Upward winding");
                var center=(a+b+c)/3f;
                Require((road.GripAt(center)<.5f)==ReferenceEquals(group,mesh.Low),"Triangle material agrees with physics");
                Require(Math.Abs(center.y-road.At(center).Point.y)<.005,"Analytic surface tessellation error");
                triangles++;
            }
            for(int j=0;j<mesh.Vertices.Length;j++)
            {
                var sample=road.At(mesh.Vertices[j]);
                Require((sample.Point-mesh.Vertices[j]).sqrMagnitude==0&&(sample.Normal-mesh.Normals[j]).sqrMagnitude==0,"Vertex and normal agree with analytic road");
            }
            if(mode==SpatialDrivingRoadPreset.Mode.LowGrip)Require(mesh.High.Length==0&&mesh.Low.Length>0,"Uniform low grip rendering");
            if(mode==SpatialDrivingRoadPreset.Mode.SplitGrip||mode==SpatialDrivingRoadPreset.Mode.GripStep||mode==SpatialDrivingRoadPreset.Mode.GripSwap)
                Require(mesh.High.Length>0&&mesh.Low.Length>0,"Mixed materials visible");
            var session=new RefinedSpatialDrivingSession(road:road,experimentalAbs:true,experimentalTcs:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalEbd:true,experimentalEsc:true,
                experimentalRsc:true,experimentalRscBrake:true,experimentalAssistFailsafe:true,experimentalAssistStabilization:true,
                experimentalEscRoadFrame:true,experimentalRscRoadFrame:true,experimentalTirePressure:true,experimentalPressureMechanics:true);
            for(int k=0;k<8;k++)
            {
                var before=session.Rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:k<4,brake:k>=4,steer:.15f));
                double residual=(session.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Preset drive ledger");
                ticks++;
            }
            session.Reset();Require(session.Ticks==0&&ReferenceEquals(session.Road,road),"Preset reset preserves road");
            presets++;
        }
        Require(presets==7&&triangles==716800&&ticks==56,"Preset coverage");
        Console.WriteLine("VECTOR LAB SPATIAL ROAD PRESETS PASS | "+presets+" | "+triangles+" triangles | "+ticks+" ticks");
    }

    private static void SpatialMixedGripChecks(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double d?d.ToString("R",CultureInfo.InvariantCulture):
            x is float f?f.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        var split=new RefinedSpatialRoad(grip:1,gripLayout:RefinedSpatialRoad.GripLayout.SplitX,alternateGrip:.2f);
        Require(split.GripAt(new Vector3(-1,0,0))==1&&Math.Abs(split.GripAt(Vector3.zero)-.2)<1e-6,"Hard split boundary");
        var swap=new RefinedSpatialRoad(grip:1,gripLayout:RefinedSpatialRoad.GripLayout.SplitThenSwap,alternateGrip:.2f,gripBlendWidth:2);
        Require(Math.Abs(swap.GripAt(Vector3.zero)-.6)<1e-6&&swap.GripAt(new Vector3(-2,0,-2))==1&&
            Math.Abs(swap.GripAt(new Vector3(-2,0,2))-.2)<1e-6,"Blended swap endpoints");
        var step=new RefinedSpatialRoad(grip:.2f,gripLayout:RefinedSpatialRoad.GripLayout.StepZ,alternateGrip:1);
        Require(step.GripAt(new Vector3(0,0,-1))==.2f&&step.GripAt(Vector3.zero)==1,"Longitudinal step");
        bool rejected=false;
        try{new RefinedSpatialRoad(gripLayout:RefinedSpatialRoad.GripLayout.SplitX,alternateGrip:-1);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Grip range guard");
        // Geometry and grip overlays are independent; projected point, not
        // hub coordinate, determines contact grip.
        foreach(var shape in new[]{RefinedSpatialRoad.Profile.Flat,RefinedSpatialRoad.Profile.Grade,RefinedSpatialRoad.Profile.Bank,RefinedSpatialRoad.Profile.Ripple,RefinedSpatialRoad.Profile.Curb})
        foreach(var layout in new[]{RefinedSpatialRoad.GripLayout.Uniform,RefinedSpatialRoad.GripLayout.SplitX,RefinedSpatialRoad.GripLayout.StepZ,RefinedSpatialRoad.GripLayout.SplitThenSwap})
        foreach(float width in new[]{0f,.4f,2f})
        {
            var road=new RefinedSpatialRoad(shape,shape==RefinedSpatialRoad.Profile.Flat?0:.15f,grip:1,
                useClosestPointContact:true,gripLayout:layout,alternateGrip:.2f,gripBlendWidth:width);
            var baseline=new RefinedSpatialRoad(shape,shape==RefinedSpatialRoad.Profile.Flat?0:.15f,grip:1,useClosestPointContact:true);
            foreach(float x in new[]{-2f,-.1f,0,.1f,2})
            foreach(float z in new[]{-2f,0,.1f,4})
            {
                var p=new Vector3(x,.7f,z);
                var a=road.ContactAt(p);var b=baseline.ContactAt(p);
                Require((a.Point-b.Point).sqrMagnitude==0&&(a.Normal-b.Normal).sqrMagnitude==0&&
                    a.Grip>=0&&a.Grip<=1,"Grip overlay preserves geometry");
                if(a.Normal.y==1||shape!=RefinedSpatialRoad.Profile.Curb)
                    Require(a.Grip==road.GripAt(a.Point),"Contact-point grip");
            }
        }
        var bank=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Bank,.3f,useClosestPointContact:true,
            gripLayout:RefinedSpatialRoad.GripLayout.SplitX,alternateGrip:.2f);
        var hub=new Vector3(-.05f,.7f,0);
        Require(bank.TryClosestPoint(hub,out var projected)&&projected.Point.x>0&&bank.GripAt(hub)==1&&
            Math.Abs(projected.Grip-.2)<1e-6,"Projected contact crosses material boundary");
        var curb=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,gripLayout:RefinedSpatialRoad.GripLayout.SplitX,alternateGrip:.2f);
        Require(Math.Abs(curb.ContactAt(new Vector3(1,.5f,4)).Grip-.2)<1e-6&&
            curb.TryAdditionalCurbContact(new Vector3(1,.1f,2.9f),out var wall)&&wall.Grip==0,"Curb top material and frictionless face");
        int horizon=extended?120:24,rows=0,mixedTicks=0,changedTicks=0,bankBypass=0;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-mixed-grip-"+(extended?"extended":"ci");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var ticks=new StreamWriter(prefix+"-ticks.csv");
        summary.WriteLine("scenario,mirror,physical,ticks,mixed_grip_ticks,material_change_ticks,peak_abs_yaw_deg,peak_abs_roll_deg,peak_lateral_m,abs_interventions,tcs_interventions,esc_ticks,rsc_ticks,peak_momentum_residual_ns,peak_axle_residual_nms,peak_engine_residual_j");
        ticks.WriteLine("scenario,mirror,physical,tick,grip_fl,grip_fr,grip_rl,grip_rr,forward_m_s,yaw_deg,roll_deg,lateral_m,abs_interventions,tcs_interventions,esc_mask,rsc_mask,rsc_risk,momentum_residual_ns,axle_residual_nms,engine_residual_j");
        foreach(string scenario in new[]{"split","step","swap","bank","grade","ripple","curb"})
        foreach(int mirror in new[]{0,1})
        foreach(bool physical in new[]{false,true})
        {
            var shape=scenario=="bank"?RefinedSpatialRoad.Profile.Bank:scenario=="grade"?RefinedSpatialRoad.Profile.Grade:
                scenario=="ripple"?RefinedSpatialRoad.Profile.Ripple:scenario=="curb"?RefinedSpatialRoad.Profile.Curb:RefinedSpatialRoad.Profile.Flat;
            float amplitude=scenario=="bank"?(mirror==0?.3f:-.3f):scenario=="grade"?.1f:scenario=="ripple"?.05f:scenario=="curb"?.15f:0;
            var layout=scenario=="step"?RefinedSpatialRoad.GripLayout.StepZ:scenario=="swap"?RefinedSpatialRoad.GripLayout.SplitThenSwap:RefinedSpatialRoad.GripLayout.SplitX;
            // Set the material boundary a short distance ahead of the
            // nominal front hub so both short and long trials encounter it.
            var seed=new RefinedSpatialDrivingSession();
            float boundary=seed.Rig.HubPosition(RefinedSuspensionSupport.Corner.FrontLeft).z+.2f;
            var road=new RefinedSpatialRoad(shape,amplitude,grip:mirror==0?1:.2f,
                useClosestPointContact:shape!=RefinedSpatialRoad.Profile.Curb,curbStart:boundary,useCurbCcd:shape==RefinedSpatialRoad.Profile.Curb,
                gripLayout:layout,alternateGrip:mirror==0?.2f:1,gripTransitionZ:boundary);
            var session=new RefinedSpatialDrivingSession(road:road,experimentalAbs:true,experimentalTcs:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalAbsValve:true,
                experimentalEbd:true,experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,
                experimentalAssistStabilization:true,experimentalAssistFailsafe:true,experimentalPhysicalPowertrain:physical,
                experimentalBrakeThermal:true,experimentalTirePressure:true,experimentalPressureMechanics:true);
            var rig=session.Rig;var origin=session.Center;var v=Vector3.forward*8;
            for(int i=0;i<rig.Model.NodeCount;i++)
            {
                var n=rig.Model.Node(i);
                if(!n.Fixed)rig.Solver.ApplyImpulse(i,v*n.Mass);
            }
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
            var previous=new float[4];
            for(int w=0;w<4;w++)previous[w]=rig.EvaluateRoad((RefinedSuspensionSupport.Corner)w,road).SurfaceGrip;
            int mixed=0,changes=0,absCount=0,tcsCount=0,escTicks=0,rscTicks=0;
            double peakYaw=0,peakRoll=0,peakLateral=0,peakMomentum=0,peakAxle=0,peakEngine=0;
            for(int k=0;k<horizon;k++)
            {
                var before=rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:k<horizon/2,brake:k>=horizon/2,
                    steer:scenario=="bank"?0:(mirror==0?.25f:-.25f)));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                double axle=physical?0:Math.Abs(2*session.Powertrain.WheelTorque*RefinedSpatialDrivingSession.Dt-
                    rig.LastEscRejectedAxleAngularImpulse-rig.LastRscRejectedAxleAngularImpulse-
                    tick.TcsRejectedAxleAngularImpulse-tick.RejectedAxleAngularImpulse-tick.RearInputAngularImpulse);
                Require(Finite(residual)&&residual<.2&&axle<1e-6&&Math.Abs(tick.EngineEnergyResidual)<1e-4&&
                    tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Mixed grip physics ledger");
                var grip=new float[4];bool changed=false;float min=2,max=0;double heat=0;
                bool steep=false,escBrake=false,rscBrake=false;
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;var contact=rig.EvaluateRoad(c,road);
                    grip[w]=contact.SurfaceGrip;
                    Require(grip[w]>=0&&grip[w]<=1,"Mixed grip sample bounds");
                    min=Math.Min(min,grip[w]);max=Math.Max(max,grip[w]);changed|=grip[w]!=previous[w];previous[w]=grip[w];
                    steep|=contact.GroundForce>0&&contact.GroundNormal.y<.98f;
                    heat+=rig.LastBrakeThermal(c).Input;
                    escBrake|=rig.LastEscAddedTorque(c)>0;rscBrake|=rig.LastRscAddedTorque(c)>0;
                }
                Require(Math.Abs(heat-tick.BrakeLoss)<1e-5,"Mixed grip heat ledger");
                if(max-min>.5f)mixed++;
                if(changed)changes++;
                // Bank plane has a constant steep normal; any positive
                // support is outside the qualified RSC estimator envelope.
                if(scenario=="bank")
                {
                    Require(!rig.LastRsc.Active&&!rig.LastRscBrake.Active&&rig.RscFilteredFactor==1&&
                        rig.LastRscRejectedAxleAngularImpulse==0&&!rscBrake,"Steep bank RSC bypass");
                    if(steep)bankBypass++;
                }
                double yaw=Math.Atan2(session.Heading.x,session.Heading.z)*180/Math.PI,
                    roll=rig.Attitude().RollDegrees,lateral=session.Center.x-origin.x;
                Require(Finite(yaw)&&Finite(roll)&&Finite(lateral)&&Finite(session.ForwardSpeed),"Mixed grip finite motion");
                peakYaw=Math.Max(peakYaw,Math.Abs(yaw));peakRoll=Math.Max(peakRoll,Math.Abs(roll));peakLateral=Math.Max(peakLateral,Math.Abs(lateral));
                peakMomentum=Math.Max(peakMomentum,residual);peakAxle=Math.Max(peakAxle,axle);peakEngine=Math.Max(peakEngine,Math.Abs(tick.EngineEnergyResidual));
                absCount+=tick.AbsInterventions;tcsCount+=tick.TcsInterventions;
                if(escBrake||rig.LastEscAppliedEngineFactor<1)escTicks++;
                if(rscBrake||rig.LastRscAppliedEngineFactor<1)rscTicks++;
                ticks.WriteLine(Csv(scenario,mirror,physical?1:0,k+1,grip[0],grip[1],grip[2],grip[3],session.ForwardSpeed,yaw,roll,lateral,
                    tick.AbsInterventions,tick.TcsInterventions,rig.LastEsc.WheelMask,rig.LastRscBrake.WheelMask,rig.LastRsc.Risk,residual,axle,tick.EngineEnergyResidual));
            }
            Require(mixed>0,"Mixed surface actually sampled");
            if(scenario=="step"||scenario=="swap")Require(changes>0,"Material transition actually sampled");
            mixedTicks+=mixed;changedTicks+=changes;rows++;
            summary.WriteLine(Csv(scenario,mirror,physical?1:0,horizon,mixed,changes,peakYaw,peakRoll,peakLateral,absCount,tcsCount,escTicks,rscTicks,peakMomentum,peakAxle,peakEngine));
            summary.Flush();ticks.Flush();
        }
        Require(rows==28&&mixedTicks>0&&changedTicks>0&&bankBypass>0,"Mixed road coverage");
        Console.WriteLine("VECTOR LAB SPATIAL MIXED GRIP PASS | "+rows+" trials | "+prefix+"-summary.csv");
    }

    private static void SpatialEscRoadFrameChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        int cases=0;
        foreach(float bank in new[]{-20f,-10,0,10,20})
        foreach(float heading in new[]{-90f,-30,0,45,150})
        foreach(float lateral in new[]{-3f,0,3})
        foreach(float yaw in new[]{-.8f,0,.8f})
        {
            var q=Quaternion.AngleAxis(heading,Vector3.up)*Quaternion.AngleAxis(bank,Vector3.forward);
            var forward=q*Vector3.forward;var right=q*Vector3.right;var normal=q*Vector3.up;
            var velocity=8*forward+lateral*right;
            var frame=SpatialEscRoadFrame.Estimate(2.6f*forward,velocity+right*(yaw*1.3f),velocity-right*(yaw*1.3f),normal);
            Require(frame.Valid&&Math.Abs(frame.Speed-8)<1e-5&&Math.Abs(frame.LateralSpeed-lateral)<1e-5&&
                Math.Abs(frame.Yaw-yaw)<1e-5&&Math.Abs(frame.Wheelbase-2.6)<1e-5&&
                Math.Abs(frame.LateralGravity+9.81*Math.Sin(bank*Math.PI/180))<1e-5&&
                Math.Abs(frame.NormalGravity-9.81*Math.Cos(bank*Math.PI/180))<1e-5,"ESC tangent projection and gravity");
            cases++;
        }
        Require(!SpatialEscRoadFrame.Estimate(Vector3.up,Vector3.zero,Vector3.zero,Vector3.up).Valid&&
            !SpatialEscRoadFrame.Estimate(Vector3.forward,Vector3.zero,Vector3.zero,Vector3.right).Valid,"Degenerate tangent and steep normal");
        foreach(double gravity in new[]{-3d,0,3})
        foreach(double grip in new[]{0d,.1,1})
        {
            var right=SpatialEscController.Evaluate(8,30,2.6,0,grip,15,0,gravity,9);
            var left=SpatialEscController.Evaluate(8,-30,2.6,0,grip,15,0,-gravity,9);
            Require(right.DesiredYaw>=0&&right.DesiredYaw<=Math.Max(0,(9*grip+gravity)/8)+1e-12&&
                right.DesiredYaw==-left.DesiredYaw&&right.Request==left.Request,"Directional grip bound and mirror");
            Require(SpatialEscController.Evaluate(8,0,2.6,0,grip,15,0,gravity,9).DesiredYaw==0,"No uncommanded turn");
        }
        bool rejected=false;try{new RefinedSpatialDrivingSession(experimentalEscRoadFrame:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"ESC road frame dependency");
        int flatTicks=0,bankTicks=0,steepTicks=0;
        foreach(float slope in new[]{0f,-.3f,.3f,.5f})
        foreach(bool physical in new[]{false,true})
        {
            RefinedSpatialDrivingSession Create(bool corrected)=>new RefinedSpatialDrivingSession(
                road:new RefinedSpatialRoad(slope==0?RefinedSpatialRoad.Profile.Flat:RefinedSpatialRoad.Profile.Bank,slope,useClosestPointContact:true),
                experimentalAbs:true,experimentalTcs:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                experimentalEbd:true,experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,
                experimentalAssistStabilization:true,experimentalAssistFailsafe:true,experimentalRscRoadFrame:corrected,
                experimentalEscRoadFrame:corrected,experimentalPhysicalPowertrain:physical,experimentalBrakeThermal:true);
            var reference=Create(false);var corrected=Create(true);
            foreach(var session in new[]{reference,corrected})
            {
                var rig=session.Rig;var v=Vector3.forward*8+Vector3.right*2;
                for(int i=0;i<rig.Model.NodeCount;i++)
                {
                    var node=rig.Model.Node(i);
                    if(!node.Fixed)rig.Solver.ApplyImpulse(i,node.Mass*v);
                }
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
            }
            for(int k=0;k<24;k++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:k<12,brake:k>=12,steer:k<12?.2f:-.2f);
                reference.Step(input);
                var rig=corrected.Rig;var before=rig.Momentum();var tick=corrected.Step(input);
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                double axle=physical?0:Math.Abs(2*corrected.Powertrain.WheelTorque*RefinedSpatialDrivingSession.Dt-
                    rig.LastEscRejectedAxleAngularImpulse-rig.LastRscRejectedAxleAngularImpulse-tick.TcsRejectedAxleAngularImpulse-
                    tick.RejectedAxleAngularImpulse-tick.RearInputAngularImpulse);
                Require(residual<.2&&axle<1e-6&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    Math.Abs(tick.EngineEnergyResidual)<1e-4&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"ESC road physics audit");
                var frame=rig.LastEscRoadFrame;
                if(slope==0)
                {
                    SpatialBenchmarkPlan.RequireAxialParity(reference,corrected);
                    Require(reference.LastTick.Equals(tick)&&reference.Rig.LastEsc.Equals(rig.LastEsc)&&
                        reference.Rig.LastRsc.Equals(rig.LastRsc),"Flat road exact parity");flatTicks++;
                }
                else if(Math.Abs(slope)<.4f&&frame.Valid)
                {
                    Require(Math.Sign(frame.LateralGravity)==-Math.Sign(slope)&&Math.Abs(frame.LateralGravity)>1&&
                        frame.NormalGravity<9.81,"Bank gravity telemetry");bankTicks++;
                }
                if(Math.Abs(slope)>.4f)
                {
                    Require(!frame.Valid&&rig.EscFilteredFactor==1&&!rig.LastEsc.Active&&rig.LastEscRejectedAxleAngularImpulse==0,
                        "Excess slope ESC bypass");steepTicks++;
                }
            }
            corrected.Reset();Require(!corrected.Rig.LastEscRoadFrame.Valid,"ESC road reset");
        }
        Require(cases==225&&flatTicks==48&&bankTicks>0&&steepTicks==48,"ESC road frame coverage");
        Console.WriteLine("VECTOR LAB SPATIAL ESC ROAD FRAME PASS | "+cases+" geometry cases | "+bankTicks+" bank-ready ticks");
    }

    private static void SpatialRscRoadFrameChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double h=1.0/480;
        Vector3 Normal(double angle)=>Quaternion.AngleAxis((float)angle,Vector3.forward)*Vector3.up;
        RefinedSpatialSuspension.BodyAttitude Attitude(double angle,double yaw)
        {
            var roll=Quaternion.AngleAxis((float)angle,Vector3.forward);
            var rotation=Quaternion.AngleAxis((float)yaw,Vector3.up);
            return RefinedSpatialSuspension.MeasureAttitude(rotation*Vector3.forward,Vector3.zero,
                rotation*(roll*Vector3.right),Vector3.zero);
        }
        int cases=0;
        foreach(double bank in new[]{-20d,-10,0,10,20})
        foreach(double relative in new[]{-30d,-15,0,15,30})
        foreach(double yaw in new[]{-90d,-30,0,45,150})
        {
            var rotation=Quaternion.AngleAxis((float)yaw,Vector3.up);
            var normal=rotation*Normal(bank);
            var a=Attitude(bank+relative,yaw);
            var first=SpatialRscRoadFrame.Estimate(a,normal,0,false,0,h);
            var result=SpatialRscRoadFrame.Estimate(a,normal,12,true,first.Bank,h);
            Require(result.Valid&&Math.Abs(result.RelativeRoll-relative)<1e-4&&Math.Abs(result.Bank-bank)<1e-4&&
                Math.Abs(result.RelativeRate-12)<1e-8,"Road relative signed roll and yaw invariance");
            if(relative==0)Require(SpatialRscController.Evaluate(8,result.RelativeRoll,0,5000,5000,10000).Risk==0,"Aligned bank is not excess roll");
            cases++;
        }
        var n=Normal(15);
        Require(SpatialRscRoadFrame.TryNormal(15,n,n,n,n,out var mean)==SpatialRscRoadFrame.Quality.Ready&&
            Vector3.Dot(mean,n)>.99999,"Coherent bank");
        Require(SpatialRscRoadFrame.TryNormal(1,n,n,n,n,out _)==SpatialRscRoadFrame.Quality.InsufficientSupport&&
            SpatialRscRoadFrame.TryNormal(3,n,Normal(-15),n,n,out _)==SpatialRscRoadFrame.Quality.InconsistentNormals&&
            SpatialRscRoadFrame.TryNormal(3,Normal(35),Normal(35),n,n,out _)==SpatialRscRoadFrame.Quality.ExcessSlope,"Invalid support and normal guards");
        var warm=SpatialRscRoadFrame.Estimate(Attitude(15,0),n,0,false,0,h);
        Require(warm.State==SpatialRscRoadFrame.Quality.Warming,"First bank sample has no rate history");
        var rapid=SpatialRscRoadFrame.Estimate(Attitude(15,0),n,0,true,0,h);
        Require(rapid.State==SpatialRscRoadFrame.Quality.RapidChange,"Rapid bank discontinuity bypass");
        var gradual=SpatialRscRoadFrame.Estimate(Attitude(15,0),n,60,true,warm.Bank-60*h,h);
        Require(gradual.Valid&&Math.Abs(gradual.RelativeRate)<1e-8,"Subtract changing bank rate");
        bool rejected=false;try{new RefinedSpatialDrivingSession(experimentalRscRoadFrame:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Road frame dependency");
        int readyBank=0,flatTicks=0;
        foreach(float slope in new[]{0f,-.3f,.3f})
        foreach(bool physical in new[]{false,true})
        {
            RefinedSpatialDrivingSession Create(bool corrected)=>new RefinedSpatialDrivingSession(
                road:new RefinedSpatialRoad(slope==0?RefinedSpatialRoad.Profile.Flat:RefinedSpatialRoad.Profile.Bank,slope,useClosestPointContact:true),
                experimentalAbs:true,experimentalTcs:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                experimentalEbd:true,experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,
                experimentalAssistStabilization:true,experimentalAssistFailsafe:true,experimentalRscRoadFrame:corrected,
                experimentalPhysicalPowertrain:physical,experimentalBrakeThermal:true);
            var reference=Create(false);var corrected=Create(true);
            foreach(var session in new[]{reference,corrected})
            {
                var rig=session.Rig;var v=Vector3.forward*8;
                for(int i=0;i<rig.Model.NodeCount;i++)
                {
                    var node=rig.Model.Node(i);
                    if(!node.Fixed)rig.Solver.ApplyImpulse(i,node.Mass*v);
                }
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
            }
            for(int k=0;k<24;k++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:k<12,brake:k>=12,steer:0);
                reference.Step(input);
                var rig=corrected.Rig;var before=rig.Momentum();var tick=corrected.Step(input);
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    Math.Abs(tick.EngineEnergyResidual)<1e-4&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Bank physics audit");
                var frame=rig.LastRscRoadFrame;
                if(slope==0)
                {
                    SpatialBenchmarkPlan.RequireAxialParity(reference,corrected);
                    Require(reference.LastTick.Equals(tick)&&reference.Rig.LastRsc.Equals(rig.LastRsc),"Flat road exact parity");
                    flatTicks++;
                }
                else if(frame.Valid)
                {
                    Require(Math.Sign(frame.Bank)==Math.Sign(slope)&&Math.Abs(frame.Bank)>10&&
                        Math.Abs(SpatialRscRoadFrame.Wrap(frame.WorldRoll-frame.RelativeRoll-frame.Bank))<1e-6&&
                        !reference.Rig.LastRsc.Active,"Bank relative estimate and legacy bypass");
                    readyBank++;
                }
                if(!frame.Valid)Require(rig.RscFilteredFactor==1&&!rig.LastRscBrake.Active,"Unqualified road frame bypass");
            }
            corrected.Reset();Require(corrected.Rig.LastRscRoadFrame.State==SpatialRscRoadFrame.Quality.NoSample,"Frame reset");
        }
        Require(cases==125&&flatTicks==48&&readyBank>0,"Road frame coverage");
        Console.WriteLine("VECTOR LAB SPATIAL RSC ROAD FRAME PASS | "+cases+" geometry cases | "+readyBank+" bank-ready ticks");
    }

    private static void SpatialRoadProjectionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        foreach(var shape in new[]{RefinedSpatialRoad.Profile.Flat,RefinedSpatialRoad.Profile.Grade,RefinedSpatialRoad.Profile.Bank})
        foreach(float slope in new[]{-.4f,0,.4f})
        {
            var road=new RefinedSpatialRoad(shape,slope,useClosestPointContact:true);
            var hub=new Vector3(1,.7f,1.5f);
            var vertical=road.At(hub);
            Require(road.TryClosestPoint(hub,out var projected),"Plane projection");
            Require(Vector3.Cross(hub-projected.Point,projected.Normal).magnitude<1e-5f,"Plane perpendicular");
            Require(Math.Abs(Vector3.Dot(hub-projected.Point,projected.Normal)-
                Vector3.Dot(hub-vertical.Point,vertical.Normal))<1e-6f,"Plane signed distance");
            Require(Same(projected.Point,road.At(projected.Point).Point),"Point on plane");
            if(shape==RefinedSpatialRoad.Profile.Flat||slope==0)
                Require(Same(projected.Point,vertical.Point)&&Same(projected.Normal,vertical.Normal),"Flat exact");
        }
        var curved=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Ripple,.2f,8,grip:.65f,useClosestPointContact:true);
        var legacy=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Ripple,.2f,8,grip:.65f);
        int converged=0,moved=0;
        foreach(float x in new[]{-2f,-.6f,0,.6f,2})
        foreach(float z in new[]{-3f,-1.3f,0,1.3f,3})
        foreach(float height in new[]{-.2f,0,.3f,.6f})
        {
            var point=curved.At(new Vector3(x,0,z)).Point;
            var hub=point+Vector3.up*height;
            var vertical=curved.At(hub);
            Require(Same(legacy.ContactAt(hub).Point,vertical.Point),"Legacy opt-in contract");
            if(!curved.TryClosestPoint(hub,out var result))
            {Require(Same(result.Point,vertical.Point)&&Same(result.Normal,vertical.Normal),"Safe fallback");continue;}
            converged++;
            Require(Same(result.Point,curved.At(result.Point).Point)&&result.Grip==.65f,"Surface membership and grip");
            Require(Math.Abs(result.Normal.magnitude-1)<1e-5f&&result.Normal.y>0,"Unit upward normal");
            Require(Vector3.Cross(hub-result.Point,result.Normal).magnitude<=1e-4f,"Stationary distance");
            Require((hub-result.Point).sqrMagnitude<=(hub-vertical.Point).sqrMagnitude+1e-7f,"Nonincreasing distance");
            if((result.Point-vertical.Point).sqrMagnitude>1e-6f)moved++;
        }
        Require(converged>=90&&moved>=20,"Ripple projection coverage");
        var far=new Vector3(0,10,0);
        Require(!curved.TryClosestPoint(far,out var fallback)&&Same(fallback.Point,curved.At(far).Point),"Far fallback");
        var a=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        var b=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(useClosestPointContact:true));
        var c=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Ripple,.05f,12,useClosestPointContact:true));
        for(int i=0;i<48;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:i<36,brake:i>=36,steer:i>=24&&i<36?.2f:0);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=c.Rig.Momentum();var t=c.Step(input);
            var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6&&residual.magnitude<.2f,"Curved road driving audit");
        }
        Console.WriteLine("VECTOR LAB SPATIAL ROAD PROJECTION PASS | planes, ripple, fallback, flat parity, driving");
    }

    private static void SpatialEscChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        SpatialEscController.Result Eval(double steer,double yaw,int mask=15,double speed=8,double grip=1)=>
            SpatialEscController.Evaluate(speed,steer,2.6,yaw,grip,mask);
        var right=Eval(15,0);var left=Eval(-15,0);
        Require(right.Active&&right.WheelMask==8&&left.WheelMask==4&&right.Request==left.Request,"Turn-in mirror");
        Require(Eval(15,right.DesiredYaw+1).WheelMask==1&&Eval(-15,left.DesiredYaw-1).WheelMask==2,"Excess yaw correction");
        Require(Eval(0,.8).WheelMask==1&&Eval(0,-.8).WheelMask==2,"Straight yaw correction");
        Require(Eval(15,right.DesiredYaw).Request==0&&Eval(15,0,speed:-8).Request==0&&
            Eval(15,0,grip:0).Request==0&&Eval(15,0,mask:0).Request==0,"Bypass and deadband");
        Require(Eval(15,0,mask:2).WheelMask==2&&Eval(15,0,mask:5).WheelMask==0,"Same-side fallback");
        foreach(double speed in new[]{-8d,0,3,8,20})
        foreach(double steer in new[]{-26d,-10,0,10,26})
        foreach(double yaw in new[]{-3d,-.5,0,.5,3})
        foreach(double grip in new[]{0d,.2,1,2})
        for(int mask=0;mask<16;mask++)
        {
            var result=Eval(steer,yaw,mask,speed,grip);
            Require(result.Request>=0&&result.Request<=SpatialEscController.MaximumRequest&&
                (result.WheelMask&~mask)==0&&(result.WheelMask&(result.WheelMask-1))==0,"ESC request bounds");
            if(result.Active)
            {
                bool positive=result.DesiredYaw>yaw;
                Require((result.WheelMask&(positive?10:5))!=0,"Correction sign");
            }
        }
        SpatialEscController.Result Slip(double degrees,double speed=8,int mask=15,double grip=1)=>
            SpatialEscController.Evaluate(speed,0,2.6,0,grip,mask,speed*Math.Tan(degrees*Math.PI/180));
        Require(default(SpatialEscController.Result).EngineFactor==1&&Slip(0).EngineFactor==1&&Slip(5).EngineFactor==1,"No sideslip cut");
        Require(Slip(15).TorqueIntervention&&!Slip(15).Active&&Slip(15).EngineFactor==Slip(-15).EngineFactor&&
            Math.Abs(Slip(15).SideslipRadians-15*Math.PI/180)<1e-12,"Mirrored independent slip intervention");
        Require(Math.Abs(Slip(30).EngineFactor-SpatialEscController.MinimumEngineFactor)<1e-12&&
            Slip(30,3).EngineFactor==1&&Slip(30,4).EngineFactor>Slip(30,8).EngineFactor&&
            Slip(30,-8).EngineFactor==1&&Slip(30,mask:0).EngineFactor==1&&Slip(30,grip:0).EngineFactor==1,"Slip gates and cap");
        foreach(double speed in new[]{-8d,0,3,4,6,8,20})
        for(int angle=-85;angle<=85;angle++)
        {
            var slip=Slip(angle,speed);
            Require(slip.EngineFactor>=SpatialEscController.MinimumEngineFactor&&slip.EngineFactor<=1&&
                Math.Abs(slip.EngineFactor-Slip(-angle,speed).EngineFactor)<1e-12,"Slip factor bounds and symmetry");
        }
        bool invalid=false;
        try{SpatialEscController.Evaluate(8,0,2.6,0,1,15,double.NaN);}catch(ArgumentException){invalid=true;}
        Require(invalid,"Nonfinite lateral velocity");
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalEsc:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"ESC dependency");
        RefinedSpatialDrivingSession Create(bool esc)=>new RefinedSpatialDrivingSession(experimentalAbs:true,
            experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalEbd:true,experimentalAbsValve:true,
            experimentalBrakeThermal:true,experimentalBrakeFluid:true,experimentalBrakeWear:true,experimentalEsc:esc);
        var active=Create(true);var inactive=Create(false);
        foreach(var session in new[]{active,inactive})
        {
            for(int i=0;i<session.Rig.Model.NodeCount;i++)
            {
                var n=session.Rig.Model.Node(i);
                if(!n.Fixed)session.Rig.Solver.ApplyImpulse(i,Vector3.forward*(n.Mass*8));
            }
            for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,
                Vector3.forward*(RefinedSpatialSuspension.WheelMass*8));
        }
        double peak=0,loss=0;
        for(int i=0;i<60;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(steer:i<40?.6f:0);
            inactive.Step(input);
            var before=active.Rig.Momentum();var tick=active.Step(input);
            var residual=active.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
            Require(residual.magnitude<.2f&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7,"ESC mechanical audit");
            double thermal=0;
            for(int w=0;w<4;w++)
            {
                var c=(RefinedSuspensionSupport.Corner)w;
                double extra=active.Rig.LastEscAddedTorque(c);
                Require(extra>=0&&extra<=SpatialEscController.MaximumRequest&&inactive.Rig.LastEscAddedTorque(c)==0,"ESC diagnostic bounds");
                peak=Math.Max(peak,extra);thermal+=active.Rig.LastBrakeThermal(c).Input;
            }
            Require(Math.Abs(thermal-tick.BrakeLoss)<1e-5,"ESC heat ledger");
            loss+=tick.BrakeLoss;
        }
        Require(peak>0&&loss>0,"Actual ESC request and brake work");
        Require(!inactive.Rig.LastEsc.Active,"Disabled ESC");
        active.Reset();Require(!active.Rig.LastEsc.Active&&active.Rig.LastEscAddedTorque(RefinedSuspensionSupport.Corner.FrontLeft)==0&&
            active.Rig.LastEscAppliedEngineFactor==1&&active.Rig.LastEsc.EngineFactor==1,"ESC reset");
        foreach(bool physical in new[]{false,true})
        {
            var sliding=new RefinedSpatialDrivingSession(experimentalAbs:true,experimentalBrakeHydraulics:true,
                experimentalBrakePressure:true,experimentalEbd:true,experimentalEsc:true,experimentalPhysicalPowertrain:physical);
            var v=Vector3.forward*8+Vector3.right*4;
            for(int i=0;i<sliding.Rig.Model.NodeCount;i++)
            {
                var n=sliding.Rig.Model.Node(i);
                if(!n.Fixed)sliding.Rig.Solver.ApplyImpulse(i,v*n.Mass);
            }
            for(int i=0;i<4;i++)sliding.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,v*RefinedSpatialSuspension.WheelMass);
            double minFactor=1;
            for(int i=0;i<12;i++)
            {
                var before=sliding.Rig.Momentum();var tick=sliding.Step(new RefinedSpatialDrivingSession.Input(gas:true));
                var residual=sliding.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
                Require(residual.magnitude<.2f&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7,"Slip intervention mechanical audit");
                minFactor=Math.Min(minFactor,sliding.Rig.LastEscAppliedEngineFactor);
                Require(minFactor>=SpatialEscController.MinimumEngineFactor,"Applied propulsion cap");
            }
            Require(minFactor<1,"Actual propulsion intervention "+physical);
            sliding.Step(new RefinedSpatialDrivingSession.Input());
            Require(sliding.Rig.LastEscAppliedEngineFactor==1,"No propulsion intervention without throttle");
            sliding.Reset();Require(sliding.Rig.LastEscAppliedEngineFactor==1,"Propulsion reset");
        }
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL ESC PASS | peak_request_nm={peak:R} | brake_loss={loss:R}"));
    }

    // Short matched-state diagnostics are mandatory; extended runs are opt-in.
    // The same independent body velocity/heading metric is used with ESC off.
    private static void SpatialRscChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        SpatialRscController.Result Eval(double roll,double rate,double left=5000,double right=5000,double speed=8)=>
            SpatialRscController.Evaluate(speed,roll,rate,left,right,10000);
        Require(default(SpatialRscController.Result).EngineFactor==1&&Eval(0,0).EngineFactor==1&&
            Eval(0,0,10000,0).EngineFactor==1,"RSC no static load-only cut");
        Require(Eval(8,60).Active&&Eval(8,60).Risk==Eval(-8,-60).Risk&&
            Eval(8,0,9900,100).Risk>Eval(8,0,100,9900).Risk,"RSC prediction and signed load transfer");
        Require(Eval(30,0).Risk==1&&Math.Abs(Eval(30,0).EngineFactor-.1)<1e-12&&
            Eval(30,0,speed:3).EngineFactor==1&&Eval(30,0,speed:-8).EngineFactor==1&&
            Eval(30,0,0,0).EngineFactor==1,"RSC limits/bypass");
        foreach(double speed in new[]{-8d,0,3,4,6,12})
        foreach(double roll in new[]{-45d,-15,-5,0,5,15,45})
        foreach(double rate in new[]{-200d,-60,0,60,200})
        foreach(double load in new[]{0d,.1,.5,.9,1})
        {
            var a=Eval(roll,rate,10000*load,10000*(1-load),speed);
            var b=Eval(-roll,-rate,10000*(1-load),10000*load,speed);
            Require(a.Risk>=0&&a.Risk<=1&&a.EngineFactor>=SpatialRscController.MinimumEngineFactor-1e-12&&
                a.EngineFactor<=1&&Math.Abs(a.Risk-b.Risk)<1e-12,"RSC bounds and symmetry");
        }
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalRsc:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"RSC dependency");
        foreach(bool physical in new[]{false,true})
        foreach(bool rsc in new[]{false,true})
        {
            var session=new RefinedSpatialDrivingSession(experimentalAbs:true,experimentalTcs:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalEbd:true,
                experimentalEsc:true,experimentalRsc:rsc,experimentalPhysicalPowertrain:physical);
            var center=session.Center;
            // Synthetic outward roll-rate seed on body nodes; no injected forces during the trial.
            for(int i=0;i<session.Rig.Model.NodeCount;i++)
            {
                var n=session.Rig.Model.Node(i);
                if(!n.Fixed)session.Rig.Solver.ApplyImpulse(i,n.Mass*(Vector3.forward*8+
                    Vector3.Cross(Vector3.forward,session.Rig.Solver.Position(i)-center)*2f));
            }
            for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,
                Vector3.forward*8*RefinedSpatialSuspension.WheelMass);
            double peak=0,min=1,cut=0;
            for(int i=0;i<12;i++)
            {
                var before=session.Rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:i<8));
                var rig=session.Rig;
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"RSC physics audit");
                double factor=rig.LastRscAppliedEngineFactor,removed=rig.LastRscRejectedAxleAngularImpulse;
                Require(factor>=SpatialRscController.MinimumEngineFactor-1e-12&&factor<=1&&removed>=0&&
                    (rsc||factor==1&&removed==0&&!rig.LastRsc.Active)&&(i<8||factor==1&&removed==0),"RSC option/pedal isolation");
                if(!physical)
                {
                    double raw=2*session.Powertrain.WheelTorque*RefinedSpatialDrivingSession.Dt;
                    Require(Math.Abs(raw-rig.LastEscRejectedAxleAngularImpulse-removed-tick.TcsRejectedAxleAngularImpulse-
                        tick.RejectedAxleAngularImpulse-tick.RearInputAngularImpulse)<1e-6,"RSC incremental axle accounting");
                }
                else Require(removed==0&&Math.Abs(tick.EngineEnergyResidual)<1e-4,"Physical throttle/energy accounting");
                peak=Math.Max(peak,rig.LastRsc.Risk);min=Math.Min(min,factor);cut+=removed;
            }
            if(rsc)Require(peak>0&&min<1&&(physical||cut>0),"Actual RSC intervention "+physical);
            session.Reset();
            Require(!session.Rig.LastRsc.Active&&session.Rig.LastRscAppliedEngineFactor==1&&session.Rig.LastRscRejectedAxleAngularImpulse==0,"RSC reset");
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB RSC TRIAL | physical={physical} enabled={rsc} risk={peak:R} factor={min:R} cut_nms={cut:R}"));
        }
        Console.WriteLine("VECTOR LAB SPATIAL RSC PASS");
    }

    private static void SpatialRscBrakeChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var left=SpatialRscController.Evaluate(8,24,30,9000,1000,10000);
        var right=SpatialRscController.Evaluate(8,-24,-30,1000,9000,10000);
        var a=SpatialRscController.SelectBrake(left,5,5);
        var b=SpatialRscController.SelectBrake(right,10,10);
        Require(a.Active&&a.WheelMask==1&&a.UnloadedMask==10&&b.WheelMask==2&&a.Request==b.Request,"Loaded front mirror");
        Require(!SpatialRscController.SelectBrake(left,5,4).Active&&
            !SpatialRscController.SelectBrake(left,10,10).Active&&
            !SpatialRscController.SelectBrake(default,0,0).Active,"Unavailable front/no risk bypass");
        var same=new SpatialEscController.Result(1,2,300,1);
        var different=new SpatialEscController.Result(1,2,300,2);
        var c=SpatialRscController.Coordinate(same,a);
        var d=SpatialRscController.Coordinate(different,a);
        Require(c.WheelMask==1&&Math.Abs(c.Esc+c.Rsc-Math.Max(300,a.Request))<1e-12&&
            d.WheelMask==1&&d.Esc==0&&d.Rsc==a.Request,"Brake priority and no double stacking");
        foreach(double roll in new[]{-30d,-15,0,15,30})
        foreach(double rate in new[]{-100d,0,100})
        foreach(double fraction in new[]{0d,.1,.5,.9,1})
        for(int support=0;support<16;support++)
        for(int available=0;available<16;available++)
        {
            if((available&~support)!=0)continue;
            var state=SpatialRscController.Evaluate(8,roll,rate,10000*fraction,10000*(1-fraction),10000);
            var result=SpatialRscController.SelectBrake(state,support,available);
            Require((result.WheelMask&~3)==0&&(result.WheelMask&~available)==0&&
                (result.WheelMask&(result.WheelMask-1))==0&&result.Request>=0&&
                result.Request<=SpatialRscController.MaximumBrakeRequest&&result.UnloadedMask==(15^support),"RSC brake bounds");
        }
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalRscBrake:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"RSC brake dependency");
        foreach(int side in new[]{-1,1})
        foreach(bool enabled in new[]{false,true})
        {
            var session=new RefinedSpatialDrivingSession(experimentalAbs:true,experimentalBrakeHydraulics:true,
                experimentalBrakePressure:true,experimentalAbsValve:true,experimentalEbd:true,experimentalEsc:true,
                experimentalRsc:true,experimentalRscBrake:enabled,experimentalBrakeThermal:true);
            var rig=session.Rig;
            var center=session.Center;
            for(int i=0;i<rig.Model.NodeCount;i++)
            {
                var n=rig.Model.Node(i);
                if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*(Vector3.forward*8+
                    Vector3.Cross(Vector3.forward,rig.Solver.Position(i)-center)*(2f*side)));
            }
            for(int i=0;i<4;i++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,
                Vector3.forward*8*RefinedSpatialSuspension.WheelMass);
            // Controlled normal-force removal, not a claim of a physical rollover.
            float[] heights=side>0?new[]{0f,-1f,0f,-1f}:new[]{-1f,0f,-1f,0f};
            var commands=new RefinedTireDrive.Command[4];
            for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(0,0);
            double peak=0,loss=0;
            for(int k=0;k<8;k++)
            {
                var before=rig.Momentum();
                var tick=rig.StepDriven(RefinedSpatialDrivingSession.Dt,session.Substeps,heights,commands);
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                double heat=0;
                for(int w=0;w<4;w++)
                {
                    var corner=(RefinedSuspensionSupport.Corner)w;
                    double extra=rig.LastRscAddedTorque(corner);
                    Require(extra>=0&&extra<=SpatialRscController.MaximumBrakeRequest&&
                        (enabled||extra==0),"RSC brake option/torque bounds");
                    peak=Math.Max(peak,extra);heat+=rig.LastBrakeThermal(corner).Input;
                }
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7&&
                    Math.Abs(heat-tick.BrakeLoss)<1e-5,"RSC brake physics/heat ledger");
                loss+=tick.BrakeLoss;
            }
            Require(!enabled||peak>0,"RSC brake integration exercised");
            rig.Step(RefinedSpatialDrivingSession.Dt,session.Substeps,heights);
            Require(!rig.LastRscBrake.Active&&rig.LastRscAddedTorque(RefinedSuspensionSupport.Corner.FrontLeft)==0&&
                rig.LastRscAddedTorque(RefinedSuspensionSupport.Corner.FrontRight)==0,"RSC no-command reset");
            session.Reset();Require(!rig.LastRscBrake.Active&&!rig.LastRscSuppressedEsc,"RSC brake reset");
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB RSC BRAKE TRIAL | side={side} enabled={enabled} peak_nm={peak:R} loss_j={loss:R}"));
        }
        Console.WriteLine("VECTOR LAB SPATIAL RSC BRAKE PASS");
    }

    // Paired deterministic sensitivity assay, not an ISO rollover test.
    private static void SpatialAssistReleaseChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double h=1d/480;
        var filter=new SpatialAssistRelease();
        Require(filter.Factor==1&&filter.Step(.25,true,h)==.25,"Immediate attack");
        for(int i=0;i<28;i++)Require(filter.Step(1,true,h)==.25,"Release hold");
        double previous=filter.Factor;
        for(int i=0;i<240;i++)
        {
            double actual=filter.Step(1,true,h);
            Require(actual>=previous&&actual<=Math.Min(1,previous+SpatialAssistRelease.RecoveryPerSecond*h)+1e-12,"Bounded recovery");
            previous=actual;
        }
        Require(filter.Factor==1,"Full release");
        for(int i=0;i<480;i++)
        {
            double target=i%2==0?.4:.45;
            double actual=filter.Step(target,true,h);
            Require(actual<=target+1e-12&&Math.Abs(actual-.4)<1e-12,"No boundary chatter");
        }
        Require(filter.Step(.1,true,h)<=.1+1e-12&&filter.Step(.1,false,h)==1&&filter.HoldRemaining==0,"Immediate attack/bypass");
        filter.Step(.2,true,h);filter.Reset();Require(filter.Factor==1,"Release reset");
        var enter=new SpatialRscController.Result(20,0,.9,20,.26);
        var boundary=new SpatialRscController.Result(20,0,.9,20,.22);
        var exit=new SpatialRscController.Result(20,0,.9,20,.17);
        var selected=SpatialRscController.SelectBrake(enter,5,5,true);
        Require(selected.Active&&selected.WheelMask==1&&
            !SpatialRscController.SelectBrake(boundary,5,5,true).Active&&
            SpatialRscController.SelectBrake(boundary,5,5,true,selected.WheelMask).Active&&
            !SpatialRscController.SelectBrake(exit,5,5,true,selected.WheelMask).Active,"RSC brake hysteresis");
        Require(!SpatialRscController.SelectBrake(boundary,5,4,true,1).Active&&
            !SpatialRscController.SelectBrake(new SpatialRscController.Result(-20,0,-.9,-20,.22),10,10,true,1).Active,
            "No retained unavailable or opposite wheel");
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalAssistStabilization:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Stabilization dependency");
        foreach(bool physical in new[]{false,true})
        {
            var session=new RefinedSpatialDrivingSession(experimentalAbs:true,experimentalTcs:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalEbd:true,
                experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,
                experimentalAssistStabilization:true,experimentalPhysicalPowertrain:physical);
            var v=Vector3.forward*8+Vector3.right*4;
            for(int i=0;i<session.Rig.Model.NodeCount;i++)
            {
                var n=session.Rig.Model.Node(i);
                if(!n.Fixed)session.Rig.Solver.ApplyImpulse(i,v*n.Mass);
            }
            for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,v*RefinedSpatialSuspension.WheelMass);
            double min=1;
            for(int i=0;i<16;i++)
            {
                var rig=session.Rig;var before=rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:i<12));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Filtered physics ledger");
                Require(rig.EscFilteredFactor<=rig.LastEsc.EngineFactor+1e-12||i>=12,"Filtered ESC no weaker than raw");
                Require(rig.RscFilteredFactor<=rig.LastRsc.EngineFactor+1e-12||i>=12,"Filtered RSC no weaker than raw");
                if(!physical)
                    Require(Math.Abs(2*session.Powertrain.WheelTorque*RefinedSpatialDrivingSession.Dt-rig.LastEscRejectedAxleAngularImpulse-
                        rig.LastRscRejectedAxleAngularImpulse-tick.TcsRejectedAxleAngularImpulse-tick.RejectedAxleAngularImpulse-tick.RearInputAngularImpulse)<1e-6,"Filtered axle ledger");
                else Require(Math.Abs(tick.EngineEnergyResidual)<1e-4,"Filtered engine energy");
                min=Math.Min(min,rig.LastEscAppliedEngineFactor);
                if(i>=12)Require(rig.EscFilteredFactor==1&&rig.RscFilteredFactor==1&&rig.LastEscAppliedEngineFactor==1&&rig.LastRscAppliedEngineFactor==1,"No throttle reset");
            }
            Require(min<1,"Filtered integration exercised");
            session.Reset();Require(session.Rig.EscFilteredFactor==1&&session.Rig.RscFilteredFactor==1&&
                session.Rig.EscReleaseHold==0&&session.Rig.RscReleaseHold==0,"Filtered session reset");
        }
        Console.WriteLine("VECTOR LAB SPATIAL ASSIST RELEASE PASS");
    }

    private static void SpatialAssistFailsafeChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        for(int support=0;support<16;support++)
        for(int traction=0;traction<16;traction++)
        for(int brake=0;brake<16;brake++)
        for(int flags=0;flags<16;flags++)
        {
            if((traction&~support)!=0)continue;
            bool command=(flags&1)!=0,detached=(flags&2)!=0,guide=(flags&4)!=0,references=(flags&8)!=0;
            var status=SpatialAssistFailsafe.Evaluate(command,detached,guide,references,support,brake,traction);
            bool geometry=command&&!detached&&!guide&&references;
            Require(status.GeometryValid==geometry&&status.EscAllowed==(geometry&&(brake&traction)!=0)&&
                status.RscAllowed==(geometry&&support!=0)&&status.AvailableMask==(brake&traction),"Failsafe mask policy");
        }
        Require(SpatialAssistFailsafe.ReferenceLengthValid(1,1)&&!SpatialAssistFailsafe.ReferenceLengthValid(.5,1)&&
            !SpatialAssistFailsafe.ReferenceLengthValid(1.5,1)&&!SpatialAssistFailsafe.ReferenceLengthValid(double.NaN,1),"Reference geometry guard");
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalAssistFailsafe:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Failsafe dependency");
        foreach(int failure in new[]{0,1,2})
        {
            var session=new RefinedSpatialDrivingSession(experimentalAbs:true,experimentalTcs:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalEbd:true,
                experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,experimentalAssistStabilization:true,
                experimentalAssistFailsafe:true,initialCircuitA:new SpatialBrakeHydraulics.State(failure>=1?1:0,0),
                initialCircuitB:new SpatialBrakeHydraulics.State(failure==2?1:0,0),experimentalBrakeThermal:true);
            var rig=session.Rig;var v=Vector3.forward*8+Vector3.right*4;
            for(int i=0;i<rig.Model.NodeCount;i++)
            {
                var n=rig.Model.Node(i);
                if(!n.Fixed)rig.Solver.ApplyImpulse(i,v*n.Mass);
            }
            for(int i=0;i<4;i++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,v*RefinedSpatialSuspension.WheelMass);
            int expected=failure==0?15:failure==1?6:0;
            for(int k=0;k<8;k++)
            {
                var before=rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:k<4,brake:k>=4,steer:.4f));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"Failsafe physics audit");
                Require((rig.LastAssistStatus.BrakeMask&~expected)==0&&
                    (failure==0||(rig.LastAssistFaults&SpatialAssistFault.BrakeDegraded)!=0),"Brake fault reporting");
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;
                    if((expected&(1<<w))==0)Require(rig.LastEscAddedTorque(c)==0&&rig.LastRscAddedTorque(c)==0&&rig.BrakePressure(c).Fraction==0,"No failed-circuit assist");
                }
                if(failure==2)Require(!rig.LastAssistStatus.EscAllowed&&rig.EscFilteredFactor==1&&
                    !rig.LastEsc.Active&&tick.BrakeLoss==0,"Total brake failure bypass");
                Require(Math.Abs(2*session.Powertrain.WheelTorque*RefinedSpatialDrivingSession.Dt-rig.LastEscRejectedAxleAngularImpulse-
                    rig.LastRscRejectedAxleAngularImpulse-tick.TcsRejectedAxleAngularImpulse-tick.RejectedAxleAngularImpulse-
                    tick.RearInputAngularImpulse)<1e-6,"Failsafe axle ledger");
            }
            session.Reset();Require(rig.LastAssistFaults==SpatialAssistFault.None&&rig.EscFilteredFactor==1,"Failsafe reset");
        }
        foreach(bool detach in new[]{false,true})
        {
            var session=new RefinedSpatialDrivingSession(breakable:true,experimentalAbs:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalEbd:true,experimentalEsc:true,
                experimentalRsc:true,experimentalRscBrake:true,experimentalAssistStabilization:true,experimentalAssistFailsafe:true);
            var rig=session.Rig;var corner=RefinedSuspensionSupport.Corner.FrontLeft;
            rig.BreakGuide(corner,0);if(detach)rig.BreakGuide(corner,1);
            session.Step(new RefinedSpatialDrivingSession.Input(gas:true));
            Require((rig.LastAssistFaults&SpatialAssistFault.GuideDamaged)!=0&&
                (!detach||(rig.LastAssistFaults&SpatialAssistFault.WheelDetached)!=0)&&
                !rig.LastAssistStatus.EscAllowed&&!rig.LastAssistStatus.RscAllowed&&
                rig.EscFilteredFactor==1&&rig.RscFilteredFactor==1&&!rig.LastRscBrake.Active,"Guide/detachment bypass");
            session.Reset();Require(rig.LastAssistFaults==SpatialAssistFault.None,"Damage reset");
        }
        Console.WriteLine("VECTOR LAB SPATIAL ASSIST FAILSAFE PASS");
    }

    private static void SpatialAssistHudChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        foreach(bool advanced in new[]{false,true})
        foreach(bool abs in new[]{false,true})
        for(int mask=0;mask<16;mask++)
        {
            var requested=(SpatialAssistOptions)mask;
            var settings=new SpatialAssistSettings(advanced,abs,requested);
            bool ebd=advanced&&abs&&(mask&1)!=0,esc=ebd&&(mask&2)!=0,
                rsc=esc&&(mask&4)!=0,brake=rsc&&(mask&8)!=0;
            Require(settings.Requested==requested&&settings.Has(SpatialAssistOptions.Ebd)==ebd&&
                settings.Has(SpatialAssistOptions.Esc)==esc&&settings.Has(SpatialAssistOptions.Rsc)==rsc&&
                settings.Has(SpatialAssistOptions.RscBrake)==brake,"Assist dependency matrix");
            foreach(var option in new[]{SpatialAssistOptions.Ebd,SpatialAssistOptions.Esc,SpatialAssistOptions.Rsc,SpatialAssistOptions.RscBrake})
                Require(settings.Label(option)==(settings.Has(option)?"ON":(requested&option)!=0?"WAIT":"OFF"),"Requested/effective label");
        }
        for(int i=0;i<16;i++)
        {
            bool enabled=(i&1)!=0,active=(i&2)!=0,unavailable=(i&4)!=0,failed=(i&8)!=0;
            var expected=!enabled?SpatialAssistHudData.Lamp.Off:failed?SpatialAssistHudData.Lamp.Fault:
                active?SpatialAssistHudData.Lamp.Active:unavailable?SpatialAssistHudData.Lamp.Limited:SpatialAssistHudData.Lamp.Ready;
            Require(SpatialAssistHudData.Resolve(enabled,active,unavailable,failed)==expected,"Lamp priority");
        }
        var legacy=new RefinedSpatialDrivingSession();
        var old=new SpatialAssistHudData(legacy);
        Require(old.Abs==SpatialAssistHudData.Lamp.Off&&old.Tcs==SpatialAssistHudData.Lamp.Off&&
            old.Ebd==SpatialAssistHudData.Lamp.Off&&old.Esc==SpatialAssistHudData.Lamp.Off&&old.Rsc==SpatialAssistHudData.Lamp.Off,"Legacy lamps");
        foreach(int failed in new[]{0,1,2})
        {
            var session=new RefinedSpatialDrivingSession(experimentalAbs:true,experimentalTcs:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalEbd:true,
                experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,experimentalAssistFailsafe:true,
                initialCircuitA:new SpatialBrakeHydraulics.State(failed>=1?1:0,0),
                initialCircuitB:new SpatialBrakeHydraulics.State(failed==2?1:0,0));
            var initial=new SpatialAssistHudData(session);
            Require(initial.BrakeMask==(failed==0?15:failed==1?6:0)&&initial.BrakeDegraded==(failed!=0)&&
                initial.BrakeFailed==(failed==2)&&initial.Faults==SpatialAssistFault.None,"Initial HUD capacity");
            session.Step(default);
            var current=new SpatialAssistHudData(session);
            Require(current.BrakeFailed==(failed==2)&&current.Abs==(failed==2?SpatialAssistHudData.Lamp.Fault:
                failed==1?SpatialAssistHudData.Lamp.Limited:SpatialAssistHudData.Lamp.Ready),"Brake fault lamp");
            Require(failed!=2||current.Esc==SpatialAssistHudData.Lamp.Fault&&current.Rsc!=SpatialAssistHudData.Lamp.Fault,"Independent RSC lamp");
            Require(session.Ticks==1&&new SpatialAssistHudData(session).Summary==current.Summary,"Read only snapshot");
            session.Reset();Require(new SpatialAssistHudData(session).Faults==SpatialAssistFault.None,"HUD reset");
        }
        Console.WriteLine("VECTOR LAB SPATIAL ASSIST HUD PASS");
    }

    // Continuous state across scripted phases. Initial heat and commanded
    // guide damage are explicit fault injections, not measured crash/heat cycles.
    private static void SpatialAssistEndurance(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double value)=>!double.IsNaN(value)&&!double.IsInfinity(value);
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double d?d.ToString("R",CultureInfo.InvariantCulture):
            x is float f?f.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        const float dt=RefinedSpatialDrivingSession.Dt;
        int phaseTicks=extended?40:8,cycles=extended?5:1,horizon=phaseTicks*6*cycles;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-assist-endurance-"+(extended?"extended":"ci");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var samples=new StreamWriter(prefix+"-ticks.csv");
        summary.WriteLine("scenario,physical,grip,ticks,seconds,cycles,peak_forward_m_s,peak_abs_roll_deg,peak_rotor_c,peak_vapor,minimum_brake_factor,final_fill_a,final_fill_b,brake_loss_j,drive_work_j,tire_loss_j,brake_cooled_j,heat_balance_residual_j,peak_momentum_residual_ns,peak_axle_residual_nms,peak_engine_residual_j,abs_interventions,tcs_interventions,esc_ticks,rsc_ticks,fault_union");
        samples.WriteLine("scenario,physical,tick,cycle,phase,guide_injected,forward_m_s,roll_deg,brake_loss_j,drive_work_j,tire_loss_j,total_brake_heat_j,brake_cooled_j,heat_balance_residual_j,peak_rotor_c,vapor_a,vapor_b,fill_a,fill_b,minimum_brake_factor,brake_mask,available_mask,esc_factor,rsc_factor,esc_brake_nm,rsc_brake_nm,abs_interventions,tcs_interventions,faults,final_faults,momentum_residual_ns,axle_residual_nms,engine_residual_j");
        int rows=0,guideTrials=0,hotTrials=0,brakeTrials=0;
        foreach(bool physical in new[]{false,true})
        foreach(string scenario in new[]{"healthy","hot-low-grip","leaking-hot","guide-loss"})
        {
            bool hot=scenario=="hot-low-grip"||scenario=="leaking-hot",leaking=scenario=="leaking-hot",guide=scenario=="guide-loss";
            float grip=hot?.25f:1f;
            var rotor=hot?new SpatialBrakeThermal.State((720-SpatialBrakeThermal.AmbientC)*SpatialBrakeThermal.HeatCapacity):default;
            var fluid=hot?new SpatialBrakeFluid.State(SpatialBrakeFluid.BoilEnergy+.4*SpatialBrakeFluid.LatentEnergy):default;
            var circuit=leaking?new SpatialBrakeHydraulics.State(.65,.25):default;
            var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),breakable:guide,
                experimentalAbs:true,experimentalTcs:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                experimentalAbsValve:true,experimentalEbd:true,experimentalEsc:true,experimentalRsc:true,
                experimentalRscBrake:true,experimentalAssistStabilization:true,experimentalAssistFailsafe:true,
                experimentalPhysicalPowertrain:physical,experimentalBrakeThermal:true,experimentalBrakeWear:true,
                experimentalBrakeFluid:true,experimentalLoadSensitivity:true,experimentalTireCondition:true,
                experimentalTireRelaxation:true,experimentalTirePressure:true,experimentalPressureMechanics:true,
                initialBrakeHeat:rotor,initialFluidA:fluid,initialFluidB:fluid,initialCircuitA:circuit);
            var rig=session.Rig;
            var v=Vector3.forward*8+Vector3.right*2;
            for(int i=0;i<rig.Model.NodeCount;i++)
            {
                var node=rig.Model.Node(i);
                if(!node.Fixed)rig.Solver.ApplyImpulse(i,v*node.Mass);
            }
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
            double Heat()
            {
                double total=rig.BrakeFluid(0).Heat+rig.BrakeFluid(1).Heat;
                for(int w=0;w<4;w++)total+=rig.BrakeThermal((RefinedSuspensionSupport.Corner)w).Heat;
                return total;
            }
            double initialHeat=Heat(),totalBrake=0,totalCooling=0,totalDrive=0,totalTire=0,
                peakMomentum=0,peakAxle=0,peakEngine=0,peakRoll=0,peakSpeed=0,peakRotor=0,peakVapor=0,minFactor=1;
            int absCount=0,tcsCount=0,escTicks=0,rscTicks=0;
            var allFaults=SpatialAssistFault.None;
            var wear=new double[4];var heatDamage=new double[4];var impactDamage=new double[4];var treadWear=new double[4];var pressureLoss=new double[4];
            double[] fill={rig.BrakeCircuit(0).Fill,rig.BrakeCircuit(1).Fill};
            var corner=RefinedSuspensionSupport.Corner.FrontLeft;
            for(int k=0;k<horizon;k++)
            {
                int phase=k/phaseTicks%6;
                bool injected=guide&&k==horizon/2;
                if(injected){Require(rig.BreakGuide(corner,0),"Commanded guide injection");}
                bool gas=phase==0||phase==2||phase==4,brake=phase==1||phase==3;
                float steer=phase==0?.35f:phase==2?-.35f:phase==4?.15f:0;
                double oldHeat=Heat();
                var before=rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:gas,brake:brake,steer:steer));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                double axle=physical?0:Math.Abs(2*session.Powertrain.WheelTorque*dt-rig.LastEscRejectedAxleAngularImpulse-
                    rig.LastRscRejectedAxleAngularImpulse-tick.TcsRejectedAxleAngularImpulse-tick.RejectedAxleAngularImpulse-tick.RearInputAngularImpulse);
                Require(Finite(residual)&&residual<.2&&axle<1e-6&&Math.Abs(tick.EngineEnergyResidual)<1e-4&&
                    tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&tick.DifferentialLoss>=-1e-7&&
                    tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7&&tick.PressureRollingLoss>=-1e-7,"Endurance mechanical ledger");
                double cooled=0,input=0,rotorPeak=0,factorMin=1,escRequest=0,rscRequest=0;
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;
                    var b=rig.LastBrakeThermal(c);var condition=rig.BrakeWear(c);var tread=rig.TireCondition(c);var pressure=rig.TirePressure(c);
                    var tc=rig.LastTireCondition(c);
                    double factor=rig.EffectiveBrakeFactor(c),caliper=rig.BrakePressure(c).Fraction;
                    double ceiling=rig.BrakeCircuit(SpatialBrakeHydraulics.Circuit(w)).PressureFactor*rig.BrakeFluid(SpatialBrakeHydraulics.Circuit(w)).Factor;
                    Require(Finite(factor)&&factor>=0&&factor<=1&&caliper>=0&&caliper<=ceiling+1e-12&&
                        Finite(b.Stored.Heat)&&b.Stored.Heat>=0&&b.Cooled>=0&&
                        Math.Abs(tc.Residual)<1e-7*Math.Max(1,tread.Heat+tc.ContactLoss),"Endurance wheel state");
                    Require(condition.Wear>=wear[w]&&condition.HeatDamage>=heatDamage[w]&&condition.ImpactDamage>=impactDamage[w]&&
                        tread.Wear>=treadWear[w]&&pressure.PressureLoss>=pressureLoss[w],"Irreversible damage monotonic");
                    wear[w]=condition.Wear;heatDamage[w]=condition.HeatDamage;impactDamage[w]=condition.ImpactDamage;
                    treadWear[w]=tread.Wear;pressureLoss[w]=pressure.PressureLoss;
                    cooled+=b.Cooled;input+=b.Input;rotorPeak=Math.Max(rotorPeak,b.Stored.TemperatureC);factorMin=Math.Min(factorMin,factor);
                    escRequest=Math.Max(escRequest,rig.LastEscAddedTorque(c));rscRequest=Math.Max(rscRequest,rig.LastRscAddedTorque(c));
                }
                for(int c=0;c<2;c++)
                {
                    var f=rig.LastBrakeFluid(c);var state=rig.BrakeCircuit(c);
                    Require(state.Fill<=fill[c]+1e-12&&state.Fill>=0&&f.Stored.VaporFraction>=0&&f.Stored.VaporFraction<=1&&
                        f.Cooled>=0&&Finite(f.Stored.Heat),"Endurance hydraulic state");
                    fill[c]=state.Fill;cooled+=f.Cooled;
                }
                double heatResidual=(Heat()-oldHeat)+cooled-tick.BrakeLoss;
                Require(Math.Abs(input-tick.BrakeLoss)<1e-5&&Math.Abs(heatResidual)<1e-5*Math.Max(1,tick.BrakeLoss),"Combined rotor/fluid energy");
                totalBrake+=tick.BrakeLoss;totalCooling+=cooled;totalDrive+=tick.DriveWork;totalTire+=tick.TireLoss;
                double cumulative=(Heat()-initialHeat)+totalCooling-totalBrake;
                Require(Math.Abs(cumulative)<1e-5*Math.Max(1,totalBrake+horizon),"Cumulative brake heat balance");
                var status=rig.LastAssistStatus;allFaults|=rig.LastAssistFaults;
                if(guide&&k>=horizon/2)
                {
                    Require((rig.LastAssistFaults&SpatialAssistFault.GuideDamaged)!=0&&!status.EscAllowed&&!status.RscAllowed&&
                        rig.EscFilteredFactor==1&&rig.RscFilteredFactor==1&&escRequest==0&&rscRequest==0,"Post-guide fault isolation");
                }
                if(!gas)Require(rig.EscFilteredFactor==1&&rig.RscFilteredFactor==1&&
                    rig.LastEscRejectedAxleAngularImpulse==0&&rig.LastRscRejectedAxleAngularImpulse==0,"Coast/brake no propulsion carryover");
                double forward=session.ForwardSpeed,roll=rig.Attitude().RollDegrees;
                Require(Finite(forward)&&Finite(roll)&&Finite(Heat())&&session.Ticks==k+1,"Continuous finite state");
                peakSpeed=Math.Max(peakSpeed,forward);peakRoll=Math.Max(peakRoll,Math.Abs(roll));
                peakRotor=Math.Max(peakRotor,rotorPeak);minFactor=Math.Min(minFactor,factorMin);
                double vaporA=rig.BrakeFluid(0).VaporFraction,vaporB=rig.BrakeFluid(1).VaporFraction;
                peakVapor=Math.Max(peakVapor,Math.Max(vaporA,vaporB));
                peakMomentum=Math.Max(peakMomentum,residual);peakAxle=Math.Max(peakAxle,axle);
                peakEngine=Math.Max(peakEngine,Math.Abs(tick.EngineEnergyResidual));
                absCount+=tick.AbsInterventions;tcsCount+=tick.TcsInterventions;
                if(escRequest>0||rig.LastEscAppliedEngineFactor<1)escTicks++;
                if(rscRequest>0||rig.LastRscAppliedEngineFactor<1)rscTicks++;
                samples.WriteLine(Csv(scenario,physical?1:0,k+1,k/(6*phaseTicks)+1,phase,injected?1:0,forward,roll,
                    tick.BrakeLoss,tick.DriveWork,tick.TireLoss,Heat(),cooled,cumulative,rotorPeak,vaporA,vaporB,fill[0],fill[1],factorMin,
                    status.BrakeMask,status.AvailableMask,rig.EscFilteredFactor,rig.RscFilteredFactor,escRequest,rscRequest,
                    tick.AbsInterventions,tick.TcsInterventions,rig.LastAssistFaults,status.Faults,residual,axle,tick.EngineEnergyResidual));
            }
            Require(totalBrake>0,"Endurance braking exercised");brakeTrials++;
            if(hot){Require(peakRotor>SpatialBrakeThermal.FadeStartC&&peakVapor>0&&minFactor<1,"Seeded hot/vapor coverage");hotTrials++;}
            if(leaking)Require(fill[0]<circuit.Fill,"Leaking circuit persistent loss");
            if(guide){Require((allFaults&SpatialAssistFault.GuideDamaged)!=0,"Guide event coverage");guideTrials++;}
            double finalBalance=(Heat()-initialHeat)+totalCooling-totalBrake;
            summary.WriteLine(Csv(scenario,physical?1:0,grip,horizon,horizon*(double)dt,cycles,peakSpeed,peakRoll,peakRotor,peakVapor,minFactor,
                fill[0],fill[1],totalBrake,totalDrive,totalTire,totalCooling,finalBalance,peakMomentum,peakAxle,peakEngine,
                absCount,tcsCount,escTicks,rscTicks,allFaults));
            Console.WriteLine(Csv("VECTOR LAB ASSIST ENDURANCE TRIAL",scenario,physical?1:0,horizon,totalBrake,finalBalance,allFaults));
            rows++;summary.Flush();samples.Flush();
            session.Reset();
            Require(session.Ticks==0&&rig.BrokenGuideCount==0&&rig.LastAssistFaults==SpatialAssistFault.None&&
                rig.EscFilteredFactor==1&&rig.RscFilteredFactor==1&&Heat()==initialHeat&&
                rig.BrakeCircuit(0).Equals(circuit)&&rig.BrakeCircuit(1).Equals(default(SpatialBrakeHydraulics.State)),"Endurance reset restores injected initial conditions");
        }
        Require(rows==8&&brakeTrials==8&&guideTrials==2&&hotTrials==4,"Endurance scenario coverage");
        Console.WriteLine("VECTOR LAB SPATIAL ASSIST ENDURANCE PASS | "+rows+" trials | "+prefix+"-summary.csv");
    }

    private static void SpatialAssistPerformance(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double d?d.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        int horizon=extended?120:12;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-assist-performance-"+(extended?"extended":"ci");
        using var report=new StreamWriter(prefix+".csv");
        report.WriteLine("grip,physical,failed_circuit,mode,ticks,mean_ms,p50_ms,p95_ms,max_ms,allocated_bytes,assist_surface_evaluations,nominal_length_evaluations,peak_momentum_residual_ns,peak_axle_residual_nms,peak_engine_residual_j,brake_loss_j");
        int comparisons=0;long oldCalls=0,newCalls=0,oldNominal=0;
        foreach(float grip in new[]{1f,.15f})
        foreach(bool physical in new[]{false,true})
        foreach(bool failed in new[]{false,true})
        {
            RefinedSpatialDrivingSession Create(int mode)
            {
                bool on=mode!=0;
                var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                    experimentalAbs:on,experimentalTcs:on,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                    experimentalAbsValve:on,experimentalEbd:on,experimentalEsc:on,experimentalRsc:on,
                    experimentalRscBrake:on,experimentalAssistStabilization:on,experimentalAssistFailsafe:on,
                    experimentalPhysicalPowertrain:physical,experimentalBrakeThermal:true,experimentalBrakeWear:true,
                    experimentalBrakeFluid:true,experimentalLoadSensitivity:true,experimentalTireCondition:true,
                    experimentalTireRelaxation:true,experimentalTirePressure:true,experimentalPressureMechanics:true,
                    initialCircuitA:new SpatialBrakeHydraulics.State(failed?1:0,0));
                session.Rig.ReuseAssistSamples=mode==2;
                var center=session.Center;
                var v=Vector3.forward*8+Vector3.right*3;
                for(int i=0;i<session.Rig.Model.NodeCount;i++)
                {
                    var n=session.Rig.Model.Node(i);
                    if(!n.Fixed)session.Rig.Solver.ApplyImpulse(i,n.Mass*(v+
                        Vector3.Cross(Vector3.forward,session.Rig.Solver.Position(i)-center)*1.5f));
                }
                for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,v*RefinedSpatialSuspension.WheelMass);
                return session;
            }
            // JIT warmup outside the timed trials. Each actual trial starts
            // from a new identical seeded state, including zero wheel spin.
            for(int i=0;i<3;i++)Create(i).Step(default);
            var sessions=new[]{Create(0),Create(1),Create(2)};
            SpatialBenchmarkPlan.RequireAxialParity(sessions[0],sessions[1]);
            SpatialBenchmarkPlan.RequireAxialParity(sessions[1],sessions[2]);
            var times=new[]{new double[horizon],new double[horizon],new double[horizon]};
            var allocated=new long[3];var calls=new long[3];var nominal=new long[3];
            var momentum=new double[3];var axle=new double[3];var energy=new double[3];var brake=new double[3];
            var order=new[]{0,1,2};
            for(int k=0;k<horizon;k++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:k<horizon/2,brake:k>=horizon/2,
                    steer:k<horizon/3?.5f:k<2*horizon/3?-.5f:0);
                for(int q=0;q<3;q++)
                {
                    // Rotate execution order to avoid a fixed first/last bias.
                    int i=order[(q+k)%3];var session=sessions[i];var rig=session.Rig;
                    var before=rig.Momentum();
                    long mem=GC.GetAllocatedBytesForCurrentThread(),start=System.Diagnostics.Stopwatch.GetTimestamp();
                    var tick=session.Step(input);
                    long elapsed=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                    allocated[i]+=GC.GetAllocatedBytesForCurrentThread()-mem;
                    times[i][k]=elapsed*1000.0/System.Diagnostics.Stopwatch.Frequency;
                    calls[i]+=rig.LastAssistSurfaceEvaluations;nominal[i]+=rig.LastAssistNominalEvaluations;
                    double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    double angular=Math.Abs(2*session.Powertrain.WheelTorque*RefinedSpatialDrivingSession.Dt-rig.LastEscRejectedAxleAngularImpulse-
                        rig.LastRscRejectedAxleAngularImpulse-tick.TcsRejectedAxleAngularImpulse-tick.RejectedAxleAngularImpulse-tick.RearInputAngularImpulse);
                    if(physical)angular=0; // physical path uses engine energy ledger, not external command.
                    double heat=0;for(int w=0;w<4;w++)heat+=rig.LastBrakeThermal((RefinedSuspensionSupport.Corner)w).Input;
                    Require(residual<.2&&angular<1e-6&&Math.Abs(tick.EngineEnergyResidual)<1e-4&&
                        tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7&&
                        Math.Abs(heat-tick.BrakeLoss)<1e-5,"Assist performance physics ledger");
                    momentum[i]=Math.Max(momentum[i],residual);axle[i]=Math.Max(axle[i],angular);
                    energy[i]=Math.Max(energy[i],Math.Abs(tick.EngineEnergyResidual));brake[i]+=tick.BrakeLoss;
                }
                var a=sessions[1];var b=sessions[2];var ra=a.Rig;var rb=b.Rig;
                SpatialBenchmarkPlan.RequireAxialParity(a,b);
                Require(a.LastTick.Equals(b.LastTick)&&ra.LastEsc.Equals(rb.LastEsc)&&ra.LastRsc.Equals(rb.LastRsc)&&
                    ra.LastRscBrake.Equals(rb.LastRscBrake)&&ra.LastAssistStatus.Equals(rb.LastAssistStatus)&&
                    ra.LastAssistFaults==rb.LastAssistFaults&&ra.LastRscSuppressedEsc==rb.LastRscSuppressedEsc&&
                    ra.EscFilteredFactor==rb.EscFilteredFactor&&ra.RscFilteredFactor==rb.RscFilteredFactor&&
                    ra.EscReleaseHold==rb.EscReleaseHold&&ra.RscReleaseHold==rb.RscReleaseHold&&
                    ra.LastEscRejectedAxleAngularImpulse==rb.LastEscRejectedAxleAngularImpulse&&
                    ra.LastRscRejectedAxleAngularImpulse==rb.LastRscRejectedAxleAngularImpulse&&
                    ra.LastEscAppliedEngineFactor==rb.LastEscAppliedEngineFactor&&ra.LastRscAppliedEngineFactor==rb.LastRscAppliedEngineFactor&&
                    ra.PhysicalEngineOmega==rb.PhysicalEngineOmega,"Assist optimization exact telemetry parity");
                for(int w=0;w<4;w++)
                {
                    var c=(RefinedSuspensionSupport.Corner)w;
                    Require(ra.LastEscAddedTorque(c)==rb.LastEscAddedTorque(c)&&ra.LastRscAddedTorque(c)==rb.LastRscAddedTorque(c)&&
                        ra.BrakePressure(c).Equals(rb.BrakePressure(c))&&ra.BrakeThermal(c).Equals(rb.BrakeThermal(c))&&
                        ra.BrakeWear(c).Equals(rb.BrakeWear(c))&&ra.TirePressure(c).Equals(rb.TirePressure(c))&&
                        ra.TireCondition(c).Equals(rb.TireCondition(c))&&ra.AbsValveMode(c)==rb.AbsValveMode(c),"Assist wheel state parity");
                }
                for(int c=0;c<2;c++)Require(ra.BrakeCircuit(c).Equals(rb.BrakeCircuit(c))&&ra.BrakeFluid(c).Equals(rb.BrakeFluid(c)),"Assist circuit parity");
                Require(rb.LastAssistSurfaceEvaluations<=ra.LastAssistSurfaceEvaluations&&rb.LastAssistNominalEvaluations==0,
                    "No redundant assist sample work");
                comparisons++;
            }
            for(int i=0;i<3;i++)
            {
                double sum=0,max=0;foreach(double ms in times[i]){sum+=ms;max=Math.Max(max,ms);}
                string mode=i==0?"off":i==1?"full-reference":"full-cached";
                report.WriteLine(Csv(grip,physical?1:0,failed?1:0,mode,horizon,sum/horizon,
                    SpatialBenchmarkPlan.Percentile(times[i],.5),SpatialBenchmarkPlan.Percentile(times[i],.95),max,
                    allocated[i],calls[i],nominal[i],momentum[i],axle[i],energy[i],brake[i]));
                Console.WriteLine(Csv("VECTOR LAB ASSIST PERFORMANCE",grip,physical?1:0,failed?1:0,mode,sum/horizon,calls[i],nominal[i]));
                sessions[i].Reset();
                Require(sessions[i].Rig.LastAssistSurfaceEvaluations==0&&sessions[i].Rig.LastAssistNominalEvaluations==0,"Assist counters reset");
            }
            oldCalls+=calls[1];newCalls+=calls[2];oldNominal+=nominal[1];report.Flush();
        }
        // Timing is diagnostic only: CI scheduling is noisy. Deterministic
        // reductions in duplicate work and exact parity are hard gates.
        Require(comparisons==8*horizon&&oldCalls>newCalls&&oldNominal>0,"Assist optimization coverage");
        Console.WriteLine("VECTOR LAB SPATIAL ASSIST PERFORMANCE PASS | "+comparisons+" paired ticks | surface evaluations "+oldCalls+" -> "+newCalls+" | "+prefix+".csv");
    }

    private static void SpatialRscComparison(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double a?a.ToString("R",CultureInfo.InvariantCulture):
            x is float b?b.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        const float dt=RefinedSpatialDrivingSession.Dt;
        int horizon=extended?120:16;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-rsc-"+(extended?"extended":"ci");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var samples=new StreamWriter(prefix+"-ticks.csv");
        using var pairs=new StreamWriter(prefix+"-paired.csv");
        summary.WriteLine("grip,scenario,side,mode,ticks,seconds,peak_abs_roll_deg,rms_roll_deg,peak_abs_roll_rate_deg_s,peak_abs_transfer,valid_load_ticks,low_load_wheel_samples,gap_wheel_samples,peak_gap_m,side_lift_ticks,all_gap_ticks,peak_abs_yaw_deg,peak_lateral_m,final_forward_m_s,peak_rsc_risk,power_ticks,brake_ticks,suppressed_esc_ticks,esc_cut_nms,rsc_cut_nms,tcs_cut_nms,peak_rsc_brake_nm,drive_work_j,brake_loss_j,tire_loss_j,peak_momentum_residual_ns,peak_axle_residual_nms");
        samples.WriteLine("grip,scenario,side,mode,tick,steer_deg,axle_request_nm,support_drop,roll_deg,roll_rate_deg_s,transfer,load_valid,low_load_mask,gap_mask,max_gap_m,yaw_deg,lateral_m,forward_m_s,rsc_risk,rsc_power_factor_min,rsc_brake_nm,esc_suppressed,esc_cut_nms,rsc_cut_nms,tcs_cut_nms,drive_work_j,brake_loss_j,tire_loss_j,momentum_residual_ns,axle_residual_nms");
        pairs.WriteLine("grip,scenario,side,mode,delta_peak_abs_roll_deg,delta_rms_roll_deg,delta_peak_abs_roll_rate_deg_s,delta_peak_abs_transfer,delta_low_load_wheel_samples,delta_gap_wheel_samples,delta_peak_gap_m,delta_side_lift_ticks,delta_peak_abs_yaw_deg,delta_final_forward_m_s,delta_brake_loss_j");
        int rows=0,pairRows=0,powerTotal=0,brakeTotal=0,gapTotal=0;
        foreach(float grip in new[]{1f,.15f})
        foreach(string scenario in new[]{"lane-reversal","powered-roll","support-drop"})
        foreach(int side in new[]{-1,1})
        {
            RefinedSpatialDrivingSession Create(int mode)
            {
                var session=new RefinedSpatialDrivingSession(experimentalAbs:true,experimentalTcs:true,
                    experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalAbsValve:true,
                    experimentalEbd:true,experimentalEsc:true,experimentalRsc:mode>0,experimentalRscBrake:mode==2,
                    experimentalBrakeThermal:true);
                var center=session.Center;
                for(int i=0;i<session.Rig.Model.NodeCount;i++)
                {
                    var n=session.Rig.Model.Node(i);
                    if(!n.Fixed)
                    {
                        var v=Vector3.forward*8;
                        if(scenario!="lane-reversal")v+=Vector3.Cross(Vector3.forward,session.Rig.Solver.Position(i)-center)*(2f*side);
                        session.Rig.Solver.ApplyImpulse(i,v*n.Mass);
                    }
                }
                for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,Vector3.forward*8*RefinedSpatialSuspension.WheelMass);
                return session;
            }
            var reference=Create(0);
            double[] baseline=null;
            for(int mode=0;mode<3;mode++)
            {
                var session=Create(mode);var rig=session.Rig;
                SpatialBenchmarkPlan.RequireAxialParity(reference,session);
                string name=mode==0?"off":mode==1?"power":"power-brake";
                var origin=session.Center;
                double lastRoll=rig.Attitude().RollDegrees;
                double peakRoll=0,rollSquares=0,peakRate=0,peakTransfer=0,peakGap=0,peakYaw=0,peakLateral=0,peakRisk=0,
                    escCut=0,rscCut=0,tcsCut=0,peakBrake=0,drive=0,brakeLoss=0,tireLoss=0,peakResidual=0,peakAxle=0;
                int loadTicks=0,lowSamples=0,gapSamples=0,sideLift=0,allGap=0,powerTicks=0,brakeTicks=0,suppressedTicks=0;
                double forward=0;
                var heights=new float[4];
                var commands=new RefinedTireDrive.Command[4];
                for(int k=0;k<horizon;k++)
                {
                    // Prescribed identical commands, not the session's automatic powertrain or steering filter.
                    bool drop=scenario=="support-drop"&&k<8;
                    for(int w=0;w<4;w++)heights[w]=drop&&((w&1)==(side>0?1:0))?-1f:0;
                    double steer=scenario=="lane-reversal"?side*(k<horizon/3?16:k<2*horizon/3?-16:0):0;
                    double driveTorque=scenario=="powered-roll"&&k<horizon/2?400:0;
                    for(int w=0;w<4;w++)commands[w]=new RefinedTireDrive.Command(w>=2?driveTorque:0,0,grip,w<2?steer:0);
                    var before=rig.Momentum();
                    var tick=rig.StepRearAxle(dt,session.Substeps,heights,commands,session.Differential);
                    double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    double escRemoved=rig.LastEscRejectedAxleAngularImpulse,rscRemoved=rig.LastRscRejectedAxleAngularImpulse;
                    double axle=Math.Abs(2*driveTorque*dt-escRemoved-rscRemoved-tick.TcsRejectedAxleAngularImpulse-
                        tick.RejectedAxleAngularImpulse-tick.RearInputAngularImpulse);
                    Require(Finite(residual)&&residual<.2&&Finite(axle)&&axle<1e-6&&tick.MaxAngularResidual<1e-6&&
                        tick.MaxDifferentialResidual<1e-6&&tick.DifferentialLoss>=-1e-7&&tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7,"RSC comparison physics ledger");
                    double heat=0,request=0,gap=0;
                    int lowMask=0,gapMask=0;
                    for(int w=0;w<4;w++)
                    {
                        var corner=(RefinedSuspensionSupport.Corner)w;
                        double additional=rig.LastRscAddedTorque(corner);
                        Require(additional>=0&&additional<=SpatialRscController.MaximumBrakeRequest&&(w<2||additional==0),"RSC wheel brake bounds");
                        request=Math.Max(request,additional);heat+=rig.LastBrakeThermal(corner).Input;
                        // Actual final sample, regardless of assist mode. Low load
                        // and positive geometric gap are separate observations.
                        var contact=rig.Evaluate(corner,heights[w]);
                        double clearance=rig.HubPosition(corner).y-rig.EffectiveTireRadius(corner)-heights[w];
                        Require(contact.Attached&&Finite(clearance)&&Finite(contact.GroundForce)&&contact.GroundForce>=0,"RSC contact sample");
                        gap=Math.Max(gap,clearance);
                        if(contact.GroundForce<=100){lowMask|=1<<w;lowSamples++;}
                        if(clearance>.01){gapMask|=1<<w;gapSamples++;}
                    }
                    Require(Math.Abs(heat-tick.BrakeLoss)<1e-5,"RSC thermal ledger");
                    double factor=rig.LastRscAppliedEngineFactor;
                    Require(factor>=SpatialRscController.MinimumEngineFactor-1e-12&&factor<=1&&rscRemoved>=0&&
                        escRemoved>=0&&escRemoved+rscRemoved<=2*driveTorque*dt+1e-6&&
                        (mode!=0||rscRemoved==0&&factor==1&&!rig.LastRsc.Active)&&
                        (mode==2||request==0&&!rig.LastRscSuppressedEsc)&&(driveTorque>0||rscRemoved==0&&factor==1),"RSC comparison option isolation");
                    var attitude=rig.Attitude();
                    double roll=attitude.RollDegrees,delta=roll-lastRoll;
                    if(delta>180)delta-=360;if(delta< -180)delta+=360;
                    double rate=delta/dt;lastRoll=roll;
                    var loads=tick.MeanLoads;
                    Require(Finite(loads.Left)&&Finite(loads.Right)&&loads.Left>=0&&loads.Right>=0,"RSC mean loads");
                    bool loadValid=loads.Total>.2*rig.TotalMass*9.81;
                    double transfer=loadValid?(loads.Left-loads.Right)/loads.Total:0;
                    var heading=session.Heading;
                    double yaw=Math.Atan2(heading.x,heading.z)*180/Math.PI;
                    forward=session.ForwardSpeed;
                    double lateral=session.Center.x-origin.x;
                    Require(Finite(roll)&&Finite(rate)&&Finite(yaw)&&Finite(forward)&&Finite(lateral)&&Finite(transfer)&&
                        Math.Abs(transfer)<=1.000001&&Finite(tick.DriveWork),"RSC independent motion metrics");
                    if(loadValid){peakTransfer=Math.Max(peakTransfer,Math.Abs(transfer));loadTicks++;}
                    peakRoll=Math.Max(peakRoll,Math.Abs(roll));rollSquares+=roll*roll;peakRate=Math.Max(peakRate,Math.Abs(rate));
                    peakGap=Math.Max(peakGap,gap);peakYaw=Math.Max(peakYaw,Math.Abs(yaw));peakLateral=Math.Max(peakLateral,Math.Abs(lateral));
                    if((gapMask&5)==5||(gapMask&10)==10)sideLift++;
                    if(gapMask==15)allGap++;
                    peakRisk=Math.Max(peakRisk,rig.LastRsc.Risk);
                    if(factor<1)powerTicks++;if(request>0)brakeTicks++;if(rig.LastRscSuppressedEsc)suppressedTicks++;
                    escCut+=escRemoved;rscCut+=rscRemoved;tcsCut+=tick.TcsCutAngularImpulse;
                    peakBrake=Math.Max(peakBrake,request);drive+=tick.DriveWork;brakeLoss+=tick.BrakeLoss;tireLoss+=tick.TireLoss;
                    peakResidual=Math.Max(peakResidual,residual);peakAxle=Math.Max(peakAxle,axle);
                    samples.WriteLine(Csv(grip,scenario,side,name,k+1,steer,2*driveTorque,drop?1:0,roll,rate,transfer,loadValid?1:0,
                        lowMask,gapMask,gap,yaw,lateral,forward,rig.LastRsc.Risk,factor,request,rig.LastRscSuppressedEsc?1:0,
                        escRemoved,rscRemoved,tick.TcsCutAngularImpulse,tick.DriveWork,tick.BrakeLoss,tick.TireLoss,residual,axle));
                }
                double rms=Math.Sqrt(rollSquares/horizon);
                summary.WriteLine(Csv(grip,scenario,side,name,horizon,horizon*(double)dt,peakRoll,rms,peakRate,peakTransfer,loadTicks,
                    lowSamples,gapSamples,peakGap,sideLift,allGap,peakYaw,peakLateral,forward,peakRisk,powerTicks,brakeTicks,suppressedTicks,
                    escCut,rscCut,tcsCut,peakBrake,drive,brakeLoss,tireLoss,peakResidual,peakAxle));
                var metrics=new[]{peakRoll,rms,peakRate,peakTransfer,(double)lowSamples,(double)gapSamples,peakGap,(double)sideLift,peakYaw,forward,brakeLoss};
                if(mode==0)baseline=metrics;
                else
                {
                    var delta=new object[15];delta[0]=grip;delta[1]=scenario;delta[2]=side;delta[3]=name;
                    for(int i=0;i<metrics.Length;i++)delta[4+i]=metrics[i]-baseline[i];
                    pairs.WriteLine(Csv(delta));pairRows++;
                }
                Console.WriteLine(Csv("VECTOR LAB RSC COMPARISON TRIAL",grip,scenario,side,name,peakRoll,peakGap,sideLift,powerTicks,brakeTicks,peakAxle));
                rows++;powerTotal+=powerTicks;brakeTotal+=brakeTicks;gapTotal+=gapSamples;
                summary.Flush();samples.Flush();pairs.Flush();
                session.Reset();
                Require(!rig.LastRsc.Active&&!rig.LastRscBrake.Active&&rig.LastRscAppliedEngineFactor==1&&
                    rig.LastRscRejectedAxleAngularImpulse==0&&!rig.LastRscSuppressedEsc,"RSC comparison reset");
            }
        }
        // Coverage and physical accounting, not a forced favorable outcome.
        Require(rows==36&&pairRows==24&&powerTotal>0&&brakeTotal>0&&gapTotal>0,"RSC comparison coverage");
        Console.WriteLine("VECTOR LAB SPATIAL RSC COMPARISON PASS | "+rows+" trials | "+pairRows+" pairs | "+prefix+"-summary.csv");
    }

    private static void SpatialStabilityComparison(bool extended)
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double a?a.ToString("R",CultureInfo.InvariantCulture):
            x is float b?b.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));
        const float dt=RefinedSpatialDrivingSession.Dt;
        int horizon=extended?240:24;
        Directory.CreateDirectory("Logs/ResearchHarness");
        string prefix="Logs/ResearchHarness/spatial-stability-"+(extended?"extended":"ci");
        using var summary=new StreamWriter(prefix+"-summary.csv");
        using var samples=new StreamWriter(prefix+"-ticks.csv");
        summary.WriteLine("grip,scenario,esc,tcs,ticks,seconds,peak_abs_body_slip_deg,rms_body_slip_deg,slip_samples,peak_abs_roll_deg,peak_lateral_m,final_forward_m_s,esc_brake_ticks,esc_power_ticks,tcs_interventions,abs_interventions,esc_cut_nms,tcs_cut_nms,drive_work_j,brake_loss_j,tire_loss_j,peak_momentum_residual_ns,peak_axle_residual_nms");
        samples.WriteLine("grip,scenario,esc,tcs,tick,steer,gas,brake,forward_m_s,body_slip_deg,slip_valid,roll_deg,lateral_m,esc_peak_brake_request_nm,esc_power_factor_min,esc_cut_nms,tcs_interventions,tcs_cut_nms,abs_interventions,drive_work_j,brake_loss_j,tire_loss_j,momentum_residual_ns,axle_residual_nms");
        int rows=0,escBrakeTotal=0,escPowerTotal=0,tcsTotal=0;
        bool combinedCut=false;
        foreach(float grip in new[]{1f,.15f})
        foreach(string scenario in new[]{"lane-reversal","corner-brake","sliding-throttle","launch"})
        {
            RefinedSpatialDrivingSession reference=null;
            foreach(int mode in new[]{0,1,2,3})
            {
                bool esc=(mode&1)!=0,tcs=(mode&2)!=0;
                var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                    experimentalAbs:true,experimentalTcs:tcs,experimentalBrakeHydraulics:true,
                    experimentalBrakePressure:true,experimentalAbsValve:true,experimentalEbd:true,
                    experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalBrakeFluid:true,experimentalEsc:esc);
                // Identical zero-spin initial condition for every option.
                var v=scenario=="launch"?Vector3.zero:Vector3.forward*8;
                if(scenario=="sliding-throttle")v+=Vector3.right*4;
                for(int i=0;i<session.Rig.Model.NodeCount;i++)
                {
                    var n=session.Rig.Model.Node(i);
                    if(!n.Fixed)session.Rig.Solver.ApplyImpulse(i,v*n.Mass);
                }
                for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,v*RefinedSpatialSuspension.WheelMass);
                // Create an unadvanced copy before the first trial.
                if(reference==null)
                {
                    reference=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                        experimentalAbs:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
                        experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeThermal:true,
                        experimentalBrakeWear:true,experimentalBrakeFluid:true);
                    for(int i=0;i<reference.Rig.Model.NodeCount;i++)
                    {
                        var n=reference.Rig.Model.Node(i);
                        if(!n.Fixed)reference.Rig.Solver.ApplyImpulse(i,v*n.Mass);
                    }
                    for(int i=0;i<4;i++)reference.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,v*RefinedSpatialSuspension.WheelMass);
                }
                SpatialBenchmarkPlan.RequireAxialParity(reference,session);
                var origin=session.Center;
                double peakSlip=0,slipSquares=0,peakRoll=0,peakLateral=0,escCut=0,tcsCut=0,drive=0,brakeLoss=0,tireLoss=0,peakResidual=0,peakAxle=0;
                int slipSamples=0,brakeTicks=0,powerTicks=0,tcsCount=0,absCount=0;
                for(int k=0;k<horizon;k++)
                {
                    float steer=scenario=="lane-reversal"?(k<horizon/3?.65f:k<2*horizon/3?-.65f:0):
                        scenario=="corner-brake"?.6f:scenario=="sliding-throttle"?.25f:0;
                    bool gas=scenario=="sliding-throttle"||scenario=="launch";
                    bool brake=scenario=="corner-brake"&&k>=horizon/3;
                    var before=session.Rig.Momentum();
                    var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:gas,brake:brake,steer:steer));
                    var rig=session.Rig;
                    double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    double removed=rig.LastEscRejectedAxleAngularImpulse;
                    double raw=2*session.Powertrain.WheelTorque*dt;
                    double axle=Math.Abs(raw-removed-tick.RearInputAngularImpulse-tick.RejectedAxleAngularImpulse-tick.TcsRejectedAxleAngularImpulse);
                    Require(Finite(residual)&&residual<.2&&Finite(axle)&&axle<1e-6&&tick.TireLoss>=-1e-7&&
                        tick.BrakeLoss>=-1e-7&&tick.MaxAngularResidual<1e-6&&tick.DifferentialLoss>=-1e-7&&tick.MaxDifferentialResidual<1e-6,"Stability physics/command ledger");
                    double factor=rig.LastEscAppliedEngineFactor,peakRequest=0,heat=0;
                    for(int w=0;w<4;w++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)w;
                        peakRequest=Math.Max(peakRequest,rig.LastEscAddedTorque(c));heat+=rig.LastBrakeThermal(c).Input;
                    }
                    Require(Math.Abs(heat-tick.BrakeLoss)<1e-5&&factor>=SpatialEscController.MinimumEngineFactor&&factor<=1&&
                        peakRequest>=0&&peakRequest<=SpatialEscController.MaximumRequest&&removed>=0&&removed<=Math.Max(0,raw)+1e-6,"Stability brake/ESC bounds");
                    Require((esc||removed==0&&factor==1&&peakRequest==0)&&
                        (tcs||tick.TcsInterventions==0&&tick.TcsCutAngularImpulse==0)&&
                        (gas||removed==0&&factor==1),"Stability option isolation");
                    // Independent sprung-mass velocity projected onto horizontal chassis axes.
                    var velocity=rig.Solver.Momentum()/rig.SprungMass;
                    var heading=session.Heading;
                    double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                    bool valid=forward>=SpatialEscController.MinimumSpeed;
                    double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                    double roll=rig.Attitude().RollDegrees,lateral=session.Center.x-origin.x;
                    Require(Finite(forward)&&Finite(side)&&Finite(slip)&&Finite(roll)&&Finite(lateral)&&Finite(tick.DriveWork),"Finite stability metrics");
                    if(valid){peakSlip=Math.Max(peakSlip,Math.Abs(slip));slipSquares+=slip*slip;slipSamples++;}
                    peakRoll=Math.Max(peakRoll,Math.Abs(roll));peakLateral=Math.Max(peakLateral,Math.Abs(lateral));
                    if(peakRequest>0)brakeTicks++;
                    if(factor<1)powerTicks++;
                    if(esc&&tcs&&removed>0&&tick.TcsCutAngularImpulse>0)combinedCut=true;
                    escCut+=removed;tcsCut+=tick.TcsCutAngularImpulse;tcsCount+=tick.TcsInterventions;absCount+=tick.AbsInterventions;
                    drive+=tick.DriveWork;brakeLoss+=tick.BrakeLoss;tireLoss+=tick.TireLoss;
                    peakResidual=Math.Max(peakResidual,residual);peakAxle=Math.Max(peakAxle,axle);
                    samples.WriteLine(Csv(grip,scenario,esc?1:0,tcs?1:0,k+1,steer,gas?1:0,brake?1:0,forward,slip,valid?1:0,roll,lateral,
                        peakRequest,factor,removed,tick.TcsInterventions,tick.TcsCutAngularImpulse,tick.AbsInterventions,
                        tick.DriveWork,tick.BrakeLoss,tick.TireLoss,residual,axle));
                }
                double rms=slipSamples==0?0:Math.Sqrt(slipSquares/slipSamples);
                summary.WriteLine(Csv(grip,scenario,esc?1:0,tcs?1:0,horizon,horizon*(double)dt,peakSlip,rms,slipSamples,peakRoll,peakLateral,
                    session.ForwardSpeed,brakeTicks,powerTicks,tcsCount,absCount,escCut,tcsCut,drive,brakeLoss,tireLoss,peakResidual,peakAxle));
                Console.WriteLine(Csv("VECTOR LAB STABILITY TRIAL",grip,scenario,esc?1:0,tcs?1:0,peakSlip,rms,slipSamples,brakeTicks,powerTicks,tcsCount,peakAxle));
                summary.Flush();samples.Flush();
                rows++;escBrakeTotal+=brakeTicks;escPowerTotal+=powerTicks;tcsTotal+=tcsCount;
                session.Reset();Require(rigReset(session),"Stability reset");
            }
        }
        bool rigReset(RefinedSpatialDrivingSession session)=>session.Rig.LastEscRejectedAxleAngularImpulse==0&&session.Rig.LastEscAppliedEngineFactor==1&&session.LastTick.TcsInterventions==0;
        Require(rows==32&&escBrakeTotal>0&&escPowerTotal>0&&tcsTotal>0,"Stability matrix/intervention coverage");
        // A simultaneous cut is reported, not assumed: depending on grip the
        // first limiter may satisfy the other controller's target already.
        Console.WriteLine("VECTOR LAB SPATIAL STABILITY COMPARISON PASS | "+rows+" trials | simultaneous_cut="+combinedCut+" | "+prefix+"-summary.csv");
    }

    private static void SpatialEbdChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double r=.33;
        double Limit(double request,double load,double grip=1,double lateral=0,double speed=8)=>
            SpatialEbdController.Limit(request,speed,load,grip,r,lateral);
        double cap=SpatialEbdController.Reserve*r*RefinedTireFriction.LongitudinalMu*1000;
        Require(Math.Abs(Limit(900,1000)-cap)<1e-10,"Load torque cap");
        Require(Limit(900,2000)>Limit(900,1000)&&Limit(900,1000,.2)<Limit(900,1000),"Load and grip sensitivity");
        double side=RefinedTireFriction.LateralMu*1000;
        Require(Math.Abs(Limit(900,1000,1,side*.6)-cap*.8)<1e-10&&
            Limit(900,1000,1,side)==0,"Lateral friction reserve");
        Require(Limit(900,0)==0&&Limit(900,1000,0)==0&&Limit(900,0,speed:1)==900&&
            Limit(900,0,speed:2.5)==450&&Limit(900,1000,speed:-8)==Limit(900,1000),"Speed blend and reverse");
        foreach(double load in new[]{0d,300,1000,3000,10000,20000})
        foreach(double grip in new[]{0d,.1,.5,1,2})
        foreach(double speed in new[]{-8d,-2.5,0,2.5,8})
        foreach(double fraction in new[]{0d,.5,1,2})
        foreach(double request in new[]{0d,100,900,5000})
        {
            double result=Limit(request,load,grip,fraction*load*grip*RefinedTireFriction.LateralMu,speed);
            Require(result>=0&&result<=request+1e-10,"EBD never adds brake demand");
            if(Math.Abs(speed)>=3)
                Require(result<=SpatialEbdController.Reserve*r*load*grip*RefinedTireFriction.LongitudinalMu+1e-10,"Traction bound");
        }
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalEbd:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"EBD dependency");
        RefinedSpatialDrivingSession Create(bool ebd)=>new RefinedSpatialDrivingSession(
            road:new RefinedSpatialRoad(grip:.35f),experimentalAbs:true,experimentalBrakeHydraulics:true,
            experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeFluid:true,
            experimentalBrakeWear:true,experimentalAbsValve:true,experimentalEbd:ebd);
        var a=Create(false);var b=Create(true);
        foreach(var session in new[]{a,b})
        {
            for(int i=0;i<session.Rig.Model.NodeCount;i++)
            {
                var n=session.Rig.Model.Node(i);
                if(!n.Fixed)session.Rig.Solver.ApplyImpulse(i,Vector3.forward*(n.Mass*8));
            }
            for(int i=0;i<4;i++)session.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,
                Vector3.forward*(RefinedSpatialSuspension.WheelMass*8));
        }
        double maxCut=0,loss=0;
        for(int i=0;i<60;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(brake:i<48,steer:i<48?.15f:0);
            a.Step(input);
            var before=b.Rig.Momentum();var tick=b.Step(input);
            var residual=b.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
            Require(residual.magnitude<.2f&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7,"Combined EBD audit");
            double thermalInput=0;
            for(int w=0;w<4;w++)
            {
                var c=(RefinedSuspensionSupport.Corner)w;
                double cut=b.Rig.LastEbdCutTorque(c);
                Require(cut>=0&&cut<=1080+1e-9&&a.Rig.LastEbdCutTorque(c)==0,"EBD diagnostic bound");
                if(i>=48)Require(cut==0,"No invented pedal demand");
                maxCut=Math.Max(maxCut,cut);
                thermalInput+=b.Rig.LastBrakeThermal(c).Input;
            }
            Require(Math.Abs(thermalInput-tick.BrakeLoss)<1e-5,"Brake heat unchanged ledger");
            loss+=tick.BrakeLoss;
        }
        Require(maxCut>0&&loss>0,"Actual low-grip EBD and braking");
        b.Reset();
        Require(b.Rig.LastEbdCutTorque(RefinedSuspensionSupport.Corner.FrontLeft)==0,"EBD reset");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL EBD PASS | peak_cut_nm={maxCut:R} | brake_loss={loss:R}"));
    }

    private static void SpatialAbsValveChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double radius=.33,speed=8,dt=.002;
        var initial=new SpatialBrakePressure.State(.6);
        double desired=SpatialAbsController.TargetSlip(1);
        SpatialAbsValve.Result Step(SpatialAbsValve.Mode mode,SpatialBrakePressure.State p,double slip,double demand=.8,double ceiling=1,double v=speed,bool contact=true)=>
            SpatialAbsValve.Step(mode,p,demand,ceiling,0,v,(1-slip)*v/radius,radius,1,contact,dt);
        var dump=Step(SpatialAbsValve.Mode.Apply,initial,desired+.05);
        Require(dump.Valve==SpatialAbsValve.Mode.Dump&&dump.Pressure.Stored.Fraction<initial.Fraction&&
            dump.Pressure.Mean<initial.Fraction,"Dump caliper pressure");
        var hold=Step(dump.Valve,dump.Pressure.Stored,desired-.005);
        Require(hold.Valve==SpatialAbsValve.Mode.Hold&&hold.Pressure.Stored.Fraction==dump.Pressure.Stored.Fraction,"Hold pressure");
        var apply=Step(hold.Valve,hold.Pressure.Stored,0);
        Require(apply.Valve==SpatialAbsValve.Mode.Apply&&apply.Pressure.Stored.Fraction>hold.Pressure.Stored.Fraction,"Reapply pressure");
        Require(Step(SpatialAbsValve.Mode.Apply,initial,desired+.05,v:-speed).Pressure.Stored.Fraction==dump.Pressure.Stored.Fraction,"Reverse symmetry");
        Require(Step(dump.Valve,initial,1,demand:0).Valve==SpatialAbsValve.Mode.Inactive&&
            Step(dump.Valve,initial,1,v:1).Valve==SpatialAbsValve.Mode.Inactive&&
            Step(dump.Valve,initial,1,contact:false).Valve==SpatialAbsValve.Mode.Inactive,"Bypass conditions");
        Require(Step(dump.Valve,initial,1,demand:0,ceiling:0).Pressure.Stored.Fraction==0,"Failed circuit");
        foreach(double grip in new[]{0d,.2,1,2})
        foreach(double slip in new[]{-.2,0,.03,.1,.5,1,2})
        foreach(double demand in new[]{0d,.2,.8})
        foreach(SpatialAbsValve.Mode mode in Enum.GetValues(typeof(SpatialAbsValve.Mode)))
        {
            var next=SpatialAbsValve.Step(mode,initial,demand,1,.5,speed,(1-slip)*speed/radius,radius,grip,true,dt);
            Require(next.Pressure.Stored.Fraction>=0&&next.Pressure.Stored.Fraction<=1&&
                next.Pressure.Mean>=0&&next.Pressure.Mean<=1&&next.Pressure.Target<=demand,"Valve pressure bounds");
        }
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalAbsValve:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Valve dependency");
        var active=new RefinedSpatialDrivingSession(experimentalAbs:true,experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
            experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalBrakeFluid:true,experimentalAbsValve:true);
        for(int i=0;i<active.Rig.Model.NodeCount;i++)
        {
            var n=active.Rig.Model.Node(i);
            if(!n.Fixed)active.Rig.Solver.ApplyImpulse(i,Vector3.forward*(n.Mass*8));
        }
        for(int i=0;i<4;i++)active.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,
            Vector3.forward*(RefinedSpatialSuspension.WheelMass*8));
        int dumps=0;double heat=0;
        for(int i=0;i<48;i++)
        {
            var before=active.Rig.Momentum();
            var tick=active.Step(new RefinedSpatialDrivingSession.Input(brake:i<36));
            var residual=active.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
            Require(residual.magnitude<.2f&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7,"Integrated valve audit");
            for(int w=0;w<4;w++)
            {
                var c=(RefinedSuspensionSupport.Corner)w;
                if(active.Rig.AbsValveMode(c)==SpatialAbsValve.Mode.Dump)dumps++;
                double p=active.Rig.BrakePressure(c).Fraction;
                Require(p>=0&&p<=1,"Integrated pressure bounds");
                if(i>=36)Require(active.Rig.AbsValveMode(c)==SpatialAbsValve.Mode.Inactive,"Pedal release disables valve");
            }
            heat+=tick.BrakeLoss;
        }
        Require(dumps>0&&heat>0,"Integrated valve activity and brake loss");
        active.Reset();
        for(int i=0;i<4;i++)
        {
            var c=(RefinedSuspensionSupport.Corner)i;
            Require(active.Rig.AbsValveMode(c)==SpatialAbsValve.Mode.Inactive&&active.Rig.BrakePressure(c).Fraction==0,"Valve reset");
        }
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL ABS VALVE PASS | dump_samples={dumps} | brake_loss={heat:R}"));
    }

    private static void SpatialBrakePressureChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var zero=default(SpatialBrakePressure.State);
        var rise=SpatialBrakePressure.Step(zero,.8,1,0,.06);
        Require(Math.Abs(rise.Stored.Fraction-.8*(1-Math.Exp(-1)))<1e-12&&
            rise.Mean>0&&rise.Mean<rise.Stored.Fraction,"Analytic pressure build");
        var vapor=SpatialBrakePressure.Step(zero,.8,1,1,.06);
        Require(vapor.Stored.Fraction<rise.Stored.Fraction&&vapor.Mean<rise.Mean,"Vapor compliance delay");
        var split=zero;double sum=0;
        for(int i=0;i<24;i++)
        {
            var tick=SpatialBrakePressure.Step(split,.8,1,0,.06/24);
            sum+=tick.Mean/24;split=tick.Stored;
        }
        Require(Math.Abs(split.Fraction-rise.Stored.Fraction)<1e-12&&Math.Abs(sum-rise.Mean)<1e-12,"Pressure and integrated mean subdivision");
        var released=SpatialBrakePressure.Step(rise.Stored,0,1,0,.035);
        Require(released.Stored.Fraction>0&&released.Stored.Fraction<released.Mean&&released.Mean<rise.Stored.Fraction,"Pressure release");
        var ruptured=SpatialBrakePressure.Step(rise.Stored,0,0,1,.002);
        Require(ruptured.Mean==0&&ruptured.Stored.Fraction==0,"Immediate rupture ceiling");
        foreach(double ceiling in new[]{0,.1,.5,1})
            foreach(double gas in new[]{0,.5,1})
                foreach(double start in new[]{0,.1,.5,1})
                    foreach(double target in new[]{0,ceiling*.5,ceiling})
                    {
                        var sample=SpatialBrakePressure.Step(new SpatialBrakePressure.State(start),target,ceiling,gas,.002);
                        double lo=Math.Min(Math.Min(start,ceiling),target),hi=Math.Max(Math.Min(start,ceiling),target);
                        Require(sample.Stored.Fraction>=lo-1e-12&&sample.Stored.Fraction<=hi+1e-12&&
                            sample.Mean>=lo-1e-12&&sample.Mean<=hi+1e-12,"Bounded pressure response");
                    }
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalBrakePressure:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Hydraulics dependency");
        var immediate=new RefinedSpatialDrivingSession(experimentalBrakeHydraulics:true);
        var delayed=new RefinedSpatialDrivingSession(experimentalBrakeHydraulics:true,experimentalBrakePressure:true);
        var failed=new RefinedSpatialDrivingSession(experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
            initialCircuitA:new SpatialBrakeHydraulics.State(1,0));
        var heights=new[]{-10f,-10f,-10f,-10f};var commands=new RefinedTireDrive.Command[4];
        for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(300);
        foreach(var v in new[]{immediate,delayed,failed})v.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,v.Substeps,heights,commands);
        var fl=RefinedSuspensionSupport.Corner.FrontLeft;var fr=RefinedSuspensionSupport.Corner.FrontRight;
        for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(0,100);
        var a=immediate.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,immediate.Substeps,heights,commands);
        var b=delayed.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,delayed.Substeps,heights,commands);
        failed.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,failed.Substeps,heights,commands);
        Require(a.BrakeLoss>b.BrakeLoss&&b.BrakeLoss>0&&b.MaxAngularResidual<1e-6&&
            delayed.Rig.BrakePressure(fl).Fraction>0,"Actual delayed brake application");
        Require(failed.Rig.BrakePressure(fl).Fraction==0&&failed.Rig.BrakePressure(fr).Fraction>0,"Circuit isolation");
        double before=delayed.Rig.BrakePressure(fl).Fraction;
        Array.Clear(commands,0,4);
        var release=delayed.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,delayed.Substeps,heights,commands);
        Require(release.BrakeLoss>0&&delayed.Rig.BrakePressure(fl).Fraction<before&&release.MaxAngularResidual<1e-6,"Actual residual pressure");
        delayed.Rig.Step(RefinedSpatialDrivingSession.Dt,delayed.Substeps,heights);
        Require(delayed.Rig.BrakePressure(fl).Fraction==0,"No-command pressure discard");
        var combined=new RefinedSpatialDrivingSession(experimentalBrakeHydraulics:true,experimentalBrakePressure:true,
            experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalBrakeFluid:true,experimentalAbs:true);
        double totalBrake=0;
        for(int i=0;i<84;i++)
        {
            var momentum=combined.Rig.Momentum();
            var tick=combined.Step(new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48&&i<72));
            var residual=combined.Rig.Momentum()-momentum-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
            Require(residual.magnitude<.2f&&tick.MaxAngularResidual<1e-6&&tick.BrakeLoss>=-1e-7,"Combined pressure audit");
            totalBrake+=tick.BrakeLoss;
        }
        Require(totalBrake>0,"Combined real brake heat");
        combined.Reset();
        Require(combined.Rig.BrakePressure(fl).Fraction==0,"Pressure reset");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL BRAKE PRESSURE PASS | immediate_loss={a.BrakeLoss:R} | delayed_loss={b.BrakeLoss:R} | release_loss={release.BrakeLoss:R}"));
    }

    private static void SpatialBrakeFluidChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var cold=default(SpatialBrakeFluid.State);
        var half=new SpatialBrakeFluid.State(SpatialBrakeFluid.BoilEnergy+.5*SpatialBrakeFluid.LatentEnergy);
        var vapor=new SpatialBrakeFluid.State(SpatialBrakeFluid.BoilEnergy+SpatialBrakeFluid.LatentEnergy+50000);
        Require(cold.Factor==1&&cold.TemperatureC==20&&half.TemperatureC==SpatialBrakeFluid.BoilingC&&
            Math.Abs(half.Factor-.55)<1e-12&&Math.Abs(vapor.Factor-.1)<1e-12,"Latent plateau and vapor fade");
        var rotor=new SpatialBrakeThermal.State((750-20)*SpatialBrakeThermal.HeatCapacity);
        var dry=SpatialBrakeFluid.Step(cold,rotor,default,0,0,1);
        Require(dry.First.Heat==rotor.Heat&&dry.Stored.Heat==0,"Empty circuit conduction disabled");
        var q=SpatialBrakeFluid.Step(cold,rotor,default,1,0,1);
        var mirrored=SpatialBrakeFluid.Step(cold,default,rotor,1,0,1);
        Require(q.FirstTransfer>0&&q.SecondTransfer==0&&q.Stored.Heat==mirrored.Stored.Heat&&
            Math.Abs(q.Residual)<1e-8,"Symmetric conservative transfer");
        var recover=SpatialBrakeFluid.Step(half,default,default,1,40,1);
        Require(recover.FirstTransfer<0&&recover.SecondTransfer<0&&recover.Stored.Factor>half.Factor&&
            recover.Cooled>0&&Math.Abs(recover.Residual)<1e-8,"Cooling and condensation");
        var node=cold;var aRotor=rotor;var bRotor=rotor;
        for(int i=0;i<600;i++)
        {
            var next=SpatialBrakeFluid.Step(node,aRotor,bRotor,1,0,.1);
            Require(Math.Abs(next.Residual)<1e-7&&next.Stored.Heat>=0&&next.First.Heat>=0&&next.Second.Heat>=0,"Fluid transfer energy");
            node=next.Stored;aRotor=next.First;bRotor=next.Second;
        }
        Require(node.VaporFraction>0,"Rotor heat can boil fluid");
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalBrakeFluid:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Fluid dependency");
        RefinedSpatialDrivingSession Create(SpatialBrakeFluid.State seed)=>
            new RefinedSpatialDrivingSession(experimentalBrakeThermal:true,experimentalBrakeHydraulics:true,experimentalBrakeFluid:true,initialFluidA:seed);
        var a=Create(cold);var b=Create(vapor);
        var heights=new[]{-10f,-10f,-10f,-10f};var commands=new RefinedTireDrive.Command[4];
        for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(300);
        a.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,a.Substeps,heights,commands);
        b.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,b.Substeps,heights,commands);
        for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(0,100);
        var at=a.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,a.Substeps,heights,commands);
        var bt=b.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,b.Substeps,heights,commands);
        var fl=RefinedSuspensionSupport.Corner.FrontLeft;var fr=RefinedSuspensionSupport.Corner.FrontRight;
        Require(at.BrakeLoss>bt.BrakeLoss&&bt.BrakeLoss>0&&b.Rig.AngularSpeed(fl)>a.Rig.AngularSpeed(fl)&&
            a.Rig.AngularSpeed(fr)==b.Rig.AngularSpeed(fr)&&bt.MaxAngularResidual<1e-6,"Vapor lock isolated actual brake");
        var active=new RefinedSpatialDrivingSession(experimentalBrakeThermal:true,experimentalBrakeHydraulics:true,
            experimentalBrakeFluid:true,experimentalBrakeWear:true,experimentalAbs:true,initialBrakeHeat:rotor);
        double SumHeat()
        {
            double total=active.Rig.BrakeFluid(0).Heat+active.Rig.BrakeFluid(1).Heat;
            for(int i=0;i<4;i++)total+=active.Rig.BrakeThermal((RefinedSuspensionSupport.Corner)i).Heat;
            return total;
        }
        for(int i=0;i<72;i++)
        {
            double before=SumHeat();var tick=active.Step(new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48));
            double cooled=0;
            for(int w=0;w<4;w++)
            {
                var c=(RefinedSuspensionSupport.Corner)w;var result=active.Rig.LastBrakeThermal(c);
                Require(result.Stored.Heat==active.Rig.BrakeThermal(c).Heat&&Math.Abs(result.Residual)<1e-7,"Rotor transfer ledger");
                cooled+=result.Cooled;
            }
            for(int j=0;j<2;j++)cooled+=active.Rig.LastBrakeFluid(j).Cooled;
            Require(Math.Abs(SumHeat()-before+cooled-tick.BrakeLoss)<1e-6,"Combined thermal ledger");
        }
        Require(active.Rig.BrakeFluid(0).Heat>0&&active.Rig.BrakeFluid(1).Heat>0,"Integrated conduction");
        active.Reset();b.Reset();
        Require(active.Rig.BrakeFluid(0).Heat==0&&b.Rig.BrakeFluid(0).Heat==vapor.Heat,"Fluid reset");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL BRAKE FLUID PASS | cold_loss={at.BrakeLoss:R} | vapor_loss={bt.BrakeLoss:R}"));
    }

    private static void SpatialBrakeHydraulicsChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var healthy=default(SpatialBrakeHydraulics.State);
        Require(SpatialBrakeHydraulics.Circuit(0)==0&&SpatialBrakeHydraulics.Circuit(3)==0&&
            SpatialBrakeHydraulics.Circuit(1)==1&&SpatialBrakeHydraulics.Circuit(2)==1,"Diagonal circuit mapping");
        double front=2*SpatialBrakeHydraulics.RequestedTorque(0,900,healthy);
        double rear=2*SpatialBrakeHydraulics.RequestedTorque(2,900,healthy);
        Require(Math.Abs(front/(front+rear)-.6)<1e-12&&Math.Abs(front+rear-3600)<1e-9,"Healthy bias and total");
        Require(SpatialBrakeHydraulics.RequestedTorque(0,5000,healthy)==5000,"Torque cap");
        var leaky=new SpatialBrakeHydraulics.State(.5,0);
        var whole=SpatialBrakeHydraulics.Step(leaky,0,.8,1);
        var split=leaky;
        for(int i=0;i<120;i++)split=SpatialBrakeHydraulics.Step(split,0,.8,1d/120);
        Require(Math.Abs(whole.Fill-split.Fill)<1e-12&&whole.Fill<leaky.Fill&&whole.PressureFactor<leaky.PressureFactor,"Leak subdivision");
        Require(SpatialBrakeHydraulics.Step(leaky,0,0,1).Fill<1&&
            SpatialBrakeHydraulics.Step(leaky,0,1,1).Fill<SpatialBrakeHydraulics.Step(leaky,0,0,1).Fill,"Demand dependent leak");
        var failed=new SpatialBrakeHydraulics.State(1,0);
        Require(SpatialBrakeHydraulics.RequestedTorque(0,900,failed)==0,"Severed circuit");
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(initialCircuitA:failed);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Initial circuit guard");
        var a=new RefinedSpatialDrivingSession(experimentalBrakeHydraulics:true);
        var b=new RefinedSpatialDrivingSession(experimentalBrakeHydraulics:true,initialCircuitA:failed);
        var heights=new[]{-10f,-10f,-10f,-10f};
        var commands=new RefinedTireDrive.Command[4];
        for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(300);
        a.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,a.Substeps,heights,commands);
        b.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,b.Substeps,heights,commands);
        var fl=RefinedSuspensionSupport.Corner.FrontLeft;var fr=RefinedSuspensionSupport.Corner.FrontRight;
        var rl=RefinedSuspensionSupport.Corner.RearLeft;var rr=RefinedSuspensionSupport.Corner.RearRight;
        double seed=b.Rig.AngularSpeed(fl);
        for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(0,100);
        var at=a.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,a.Substeps,heights,commands);
        var bt=b.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,b.Substeps,heights,commands);
        Require(a.Rig.AngularSpeed(fl)<a.Rig.AngularSpeed(rl),"Actual front bias");
        Require(b.Rig.AngularSpeed(fl)==seed&&b.Rig.AngularSpeed(rr)==seed&&
            b.Rig.AngularSpeed(fr)==a.Rig.AngularSpeed(fr)&&b.Rig.AngularSpeed(rl)==a.Rig.AngularSpeed(rl)&&
            bt.BrakeLoss>0&&bt.BrakeLoss<at.BrakeLoss&&bt.MaxAngularResidual<1e-6,"Actual isolated diagonal failure");
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        float edge=probe.Rig.HubPosition(fl).z+.5f;
        var hit=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:edge,useCurbCcd:true),
            experimentalBrakeHydraulics:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalAbs:true);
        hit.Rig.ApplyHubImpulse(fl,Vector3.forward*(RefinedSpatialSuspension.WheelMass*120));
        var before=hit.Rig.Momentum();var tick=hit.Step(default);
        var residual=hit.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
        Require(tick.CurbCcdHits>0&&hit.Rig.BrakeCircuit(0).Damage>0&&hit.Rig.BrakeCircuit(1).Damage==0&&
            hit.Rig.EffectiveBrakeFactor(rr)<1&&hit.Rig.EffectiveBrakeFactor(rl)==1&&residual.magnitude<.2f,"Actual curb circuit damage");
        var fill=hit.Rig.BrakeCircuit(0).Fill;
        hit.Step(default);Require(hit.Rig.BrakeCircuit(0).Fill<=fill,"Persistent leak");
        hit.Reset();b.Reset();
        Require(hit.Rig.BrakeCircuit(0).PressureFactor==1&&b.Rig.BrakeCircuit(0).PressureFactor==0,"Configured reset");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL BRAKE HYDRAULICS PASS | healthy_loss={at.BrakeLoss:R} | diagonal_loss={bt.BrakeLoss:R}"));
    }

    private static void SpatialBrakeWearChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var healthy=default(SpatialBrakeWear.State);
        Require(healthy.Factor==1,"Healthy brake");
        Require(SpatialBrakeWear.CollisionIncrement(500)==0&&SpatialBrakeWear.CollisionIncrement(1500)==.5&&
            SpatialBrakeWear.CollisionIncrement(2500)==1,"Impact thresholds");
        var state=healthy;
        for(int i=0;i<1000;i++)
        {
            var next=SpatialBrakeWear.Step(state,3000,850,0,.1);
            Require(next.Wear>=state.Wear&&next.HeatDamage>=state.HeatDamage&&next.Factor<=state.Factor&&next.Factor>=0,"Irreversible wear");
            state=next;
        }
        Require(state.Wear>0&&state.HeatDamage==1,"Overheat exposure and wear");
        var cool=SpatialBrakeWear.Step(state,0,20,0,1);
        Require(cool.Wear==state.Wear&&cool.HeatDamage==state.HeatDamage&&cool.Factor==state.Factor,"Cooling cannot repair damage");
        Require(SpatialBrakeWear.Step(healthy,1e9,20,1,1).Factor==0,"Saturated failure");
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalBrakeWear:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Thermal dependency");
        var worn=new SpatialBrakeWear.State(.5,.5,0);
        var a=new RefinedSpatialDrivingSession(experimentalBrakeThermal:true);
        var b=new RefinedSpatialDrivingSession(experimentalBrakeThermal:true,experimentalBrakeWear:true,initialBrakeWear:worn);
        var heights=new[]{-10f,-10f,-10f,-10f};
        var commands=new[]{new RefinedTireDrive.Command(300),new RefinedTireDrive.Command(0),
            new RefinedTireDrive.Command(0),new RefinedTireDrive.Command(0)};
        a.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,a.Substeps,heights,commands);
        b.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,b.Substeps,heights,commands);
        var c=RefinedSuspensionSupport.Corner.FrontLeft;
        commands[0]=new RefinedTireDrive.Command(0,100);
        var at=a.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,a.Substeps,heights,commands);
        var bt=b.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,b.Substeps,heights,commands);
        Require(at.BrakeLoss>bt.BrakeLoss&&bt.BrakeLoss>0&&b.Rig.AngularSpeed(c)>a.Rig.AngularSpeed(c)&&bt.MaxAngularResidual<1e-6,"Actual permanent capacity reduction");
        b.Reset();Require(b.Rig.BrakeWear(c).Wear==worn.Wear&&b.Rig.BrakeWear(c).Factor==worn.Factor,"Configured wear reset");
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        float edge=probe.Rig.HubPosition(c).z+.5f;
        var hit=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:edge,useCurbCcd:true),
            experimentalBrakeThermal:true,experimentalBrakeWear:true);
        hit.Rig.ApplyHubImpulse(c,Vector3.forward*(RefinedSpatialSuspension.WheelMass*120));
        var before=hit.Rig.Momentum();var tick=hit.Step(default);
        var residual=hit.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
        Require(tick.CurbCcdHits>0&&hit.Rig.BrakeWear(c).ImpactDamage>0&&
            hit.Rig.BrakeWear(RefinedSuspensionSupport.Corner.RearLeft).ImpactDamage==0&&residual.magnitude<.2f,"Committed per-wheel brake impact");
        Require(hit.Rig.EffectiveBrakeFactor(c)<1&&hit.Rig.LastBrakeThermal(c).Input==0,"Damage is not brake heat");
        hit.Reset();Require(hit.Rig.BrakeWear(c).Factor==1&&hit.Rig.EffectiveBrakeFactor(c)==1,"Healthy reset");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL BRAKE WEAR PASS | worn_factor={worn.Factor:R} | normal_loss={at.BrakeLoss:R} | worn_loss={bt.BrakeLoss:R}"));
    }

    private static void SpatialBrakeThermalChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var cold=default(SpatialBrakeThermal.State);
        var hot=new SpatialBrakeThermal.State((850-20)*SpatialBrakeThermal.HeatCapacity);
        Require(cold.TemperatureC==20&&cold.Factor==1&&Math.Abs(hot.Factor-.4)<1e-12,"Brake fade endpoints");
        double previous=1;
        for(int i=20;i<=900;i++)
        {
            var state=new SpatialBrakeThermal.State((i-20)*SpatialBrakeThermal.HeatCapacity);
            Require(state.Factor<=previous+1e-12&&state.Factor>=.4-1e-12,"Monotonic fade");
            previous=state.Factor;
        }
        var heated=cold;double input=0,cooled=0;
        for(int i=0;i<600;i++)
        {
            var result=SpatialBrakeThermal.Step(heated,6000,15,.1);
            input+=result.Input;cooled+=result.Cooled;heated=result.Stored;
            Require(Math.Abs(result.Residual)<1e-7&&result.Cooled>=0,"Brake heat ledger");
        }
        Require(heated.Factor<1&&Math.Abs(heated.Heat+cooled-input)<1e-5,"Repeated braking heats and fades");
        var slow=SpatialBrakeThermal.Step(hot,0,0,1);
        var fast=SpatialBrakeThermal.Step(hot,0,40,1);
        Require(fast.Stored.Heat<slow.Stored.Heat&&slow.Stored.Heat<hot.Heat,"Speed dependent cooling");
        var recovering=new SpatialBrakeThermal.State((550-20)*SpatialBrakeThermal.HeatCapacity);
        Require(SpatialBrakeThermal.Step(recovering,0,40,1).Stored.Factor>recovering.Factor,"Fade recovery");
        var split=hot;
        for(int i=0;i<120;i++)split=SpatialBrakeThermal.Step(split,0,40,1d/120).Stored;
        Require(Math.Abs(split.Heat-fast.Stored.Heat)<1e-5,"Cooling subdivision");
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(initialBrakeHeat:hot);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Initial heat requires enabled model");
        // Airborne isolated wheel: use actual rig drive/brake impulses but no
        // tread friction, so a hot brake cannot hide behind a tire/ABS limit.
        var c=new RefinedSpatialDrivingSession(experimentalBrakeThermal:true);
        var d=new RefinedSpatialDrivingSession(experimentalBrakeThermal:true,initialBrakeHeat:hot);
        var heights=new[]{-10f,-10f,-10f,-10f};
        var commands=new[]{new RefinedTireDrive.Command(300),new RefinedTireDrive.Command(0),
            new RefinedTireDrive.Command(0),new RefinedTireDrive.Command(0)};
        c.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,c.Substeps,heights,commands);
        d.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,d.Substeps,heights,commands);
        var corner=RefinedSuspensionSupport.Corner.FrontLeft;
        Require(c.Rig.AngularSpeed(corner)>0&&c.Rig.AngularSpeed(corner)==d.Rig.AngularSpeed(corner),"Airborne spin seed");
        commands[0]=new RefinedTireDrive.Command(0,100);
        var ct=c.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,c.Substeps,heights,commands);
        var ht=d.Rig.StepDriven(RefinedSpatialDrivingSession.Dt,d.Substeps,heights,commands);
        Require(ct.BrakeLoss>ht.BrakeLoss&&ht.BrakeLoss>0&&d.Rig.AngularSpeed(corner)>c.Rig.AngularSpeed(corner)&&
            ct.MaxAngularResidual<1e-6&&ht.MaxAngularResidual<1e-6,"Actual hot brake fade");
        Require(c.Rig.BrakeThermal(corner).Heat>0&&c.Rig.BrakeThermal(RefinedSuspensionSupport.Corner.FrontRight).Heat==0,"Independent rotor heat");
        var a=new RefinedSpatialDrivingSession(experimentalTireCondition:true,experimentalAbs:true);
        var b=new RefinedSpatialDrivingSession(experimentalTireCondition:true,experimentalAbs:true,experimentalBrakeThermal:false);
        var active=new RefinedSpatialDrivingSession(experimentalTireCondition:true,experimentalAbs:true,experimentalBrakeThermal:true);
        double brakeHeat=0;
        for(int i=0;i<72;i++)
        {
            var command=new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48);
            a.Step(command);b.Step(command);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=active.Rig.Momentum();var tick=active.Step(command);
            SpatialBenchmarkPlan.RequireAxialParity(a,active); // cold factor exactly 1
            var residual=active.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
            Require(residual.magnitude<.2f&&tick.MaxAngularResidual<1e-6,"Combined ABS brake audit");
            double brakeInput=0,tireInput=0;brakeHeat=0;
            for(int w=0;w<4;w++)
            {
                var p=(RefinedSuspensionSupport.Corner)w;
                var result=active.Rig.LastBrakeThermal(p);
                brakeInput+=result.Input;tireInput+=active.Rig.LastTireCondition(p).ContactLoss;
                brakeHeat+=result.Stored.Heat;
                Require(result.AppliedFactor==1&&Math.Abs(result.Residual)<1e-7,"Cold ABS factor");
            }
            Require(Math.Abs(brakeInput-tick.BrakeLoss)<1e-5&&Math.Abs(tireInput-tick.TireLoss)<1e-5,"Separate brake and tread ledgers");
        }
        Require(brakeHeat>0,"Integrated braking heats rotors");
        active.Reset();d.Reset();
        Require(active.Rig.BrakeThermal(corner).Heat==0&&active.Rig.LastBrakeThermal(corner).Input==0&&d.Rig.BrakeThermal(corner).Heat==hot.Heat,"Reset restores configured initial state");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL BRAKE THERMAL PASS | cold_loss={ct.BrakeLoss:R} | hot_loss={ht.BrakeLoss:R} | integrated_heat={brakeHeat:R}"));
    }

    private static void SpatialTireIntegrationChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var healthy=default(SpatialTirePressure.State);
        double radius=SpatialTirePressureMechanics.Radius(healthy);
        double rate=SpatialTirePressureMechanics.Rate(healthy);
        double cap=RefinedUnsprungSuspension.MaxTireForce;
        Require(SpatialTirePressureMechanics.ElasticEnergy(healthy,radius+.1)==0,"Airborne elastic energy");
        double distance=radius-.01;
        Require(Math.Abs(SpatialTirePressureMechanics.ElasticEnergy(healthy,distance)-.5*rate*.01*.01)<1e-8,"Quadratic energy");
        double depth=cap/rate+.05;
        Require(Math.Abs(SpatialTirePressureMechanics.ElasticEnergy(healthy,radius-depth)-
            (.5*cap*cap/rate+cap*.05))<1e-8,"Capped spring integral");
        foreach(double d in new[]{-.1,0,.15,.25,.28,.30,.32,.33,.4,1})
        {
            double previous=SpatialTirePressureMechanics.ElasticEnergy(healthy,d);
            for(int i=1;i<=100;i++)
            {
                var state=new SpatialTirePressure.State(1,i/100d);
                double next=SpatialTirePressureMechanics.ElasticEnergy(state,d);
                Require(next>=0&&next<=previous+1e-9,"Deflation does not add elastic potential");
                previous=next;
            }
        }
        RefinedSpatialDrivingSession Create(RefinedSpatialRoad road)=>
            new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,
                experimentalCamberTraction:true,experimentalAbs:true,experimentalTcs:true,
                experimentalLoadSensitivity:true,experimentalTireRelaxation:true,experimentalTireCondition:true,
                experimentalTirePressure:true,experimentalPressureMechanics:true);
        var flat=Create(new RefinedSpatialRoad());
        double heat=0,wear=0,release=0;
        void Audit(RefinedSpatialDrivingSession vehicle,RefinedSpatialDrivingSession.Input input)
        {
            var before=vehicle.Rig.Momentum();var t=vehicle.Step(input);
            var residual=vehicle.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(residual.magnitude<.2f&&t.TireLoss>=-1e-7&&t.BrakeLoss>=-1e-7&&
                t.PressureRollingLoss>=0&&t.MaxAngularResidual<1e-6,"Integrated tire mechanical audit");
            Require(t.PressureElasticBefore>=0&&t.PressureElasticAfter>=0&&t.PressureElasticRelease>=-1e-8,
                "Pressure energy commit audit");
            release+=t.PressureElasticRelease;
            double slipLoss=0;heat=0;wear=0;
            for(int i=0;i<4;i++)
            {
                var corner=(RefinedSuspensionSupport.Corner)i;
                var condition=vehicle.Rig.LastTireCondition(corner);
                slipLoss+=condition.ContactLoss;heat+=condition.Stored.Heat;wear+=condition.Stored.Wear;
                Require(Math.Abs(condition.Residual)<1e-7&&condition.Stored.Wear>=0&&condition.Stored.Wear<=1,"Independent tire heat audit");
            }
            Require(Math.Abs(slipLoss-t.TireLoss)<1e-5,"Slip heat excludes rolling and pressure release");
        }
        for(int i=0;i<96;i++)
            Audit(flat,new RefinedSpatialDrivingSession.Input(gas:i<64,brake:i>=64,steer:i>=32&&i<64?.5f:0));
        Require(heat>0&&wear>0&&release==0,"Healthy integrated tire run");
        var corner0=RefinedSuspensionSupport.Corner.FrontLeft;
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        float edge=probe.Rig.HubPosition(corner0).z+.5f;
        var hit=Create(new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:edge,useCurbCcd:true));
        hit.Rig.ApplyHubImpulse(corner0,Vector3.forward*(RefinedSpatialSuspension.WheelMass*120));
        Audit(hit,default);
        Require(hit.LastTick.CurbCcdHits>0&&hit.Rig.TirePressure(corner0).Damage>0,"All-options curb damage");
        for(int i=0;i<8;i++)Audit(hit,default);
        Require(hit.Rig.TirePressure(corner0).PressureRatio<1,"All-options leak persists");
        double pressure=hit.Rig.TirePressure(corner0).GaugeKPa;
        hit.Reset();
        for(int i=0;i<4;i++)
        {
            var c=(RefinedSuspensionSupport.Corner)i;
            Require(hit.Rig.TireCondition(c).Wear==0&&hit.Rig.TireCondition(c).Heat==0&&hit.Rig.TirePressure(c).PressureRatio==1&&
                hit.Rig.TireRelaxationState(c).Longitudinal==0&&hit.Rig.TireRelaxationState(c).Lateral==0,"Combined reset");
        }
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL TIRE INTEGRATION PASS | pressure={pressure:R} kPa | diagnostic elastic release={release:R} J | heat={heat:R} J"));
    }

    private static void SpatialPressureMechanicsChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var healthy=default(SpatialTirePressure.State);
        var flat=new SpatialTirePressure.State(1,1);
        Require(SpatialTirePressureMechanics.Radius(healthy)==RefinedUnsprungSuspension.Radius&&
            SpatialTirePressureMechanics.Rate(healthy)==RefinedUnsprungSuspension.TireRate&&
            SpatialTirePressureMechanics.Damping(healthy)==RefinedUnsprungSuspension.TireDamping,"Healthy geometry parity");
        Require(Math.Abs(SpatialTirePressureMechanics.Radius(flat)-RefinedUnsprungSuspension.Radius*.85)<1e-6&&
            Math.Abs(SpatialTirePressureMechanics.Rate(flat)-RefinedUnsprungSuspension.TireRate*.55)<.1,"Flat geometry");
        const double inertia=1.2,dt=1d/480;
        double prevR=SpatialTirePressureMechanics.Radius(healthy),prevK=SpatialTirePressureMechanics.Rate(healthy);
        for(int i=0;i<=100;i++)
        {
            var state=new SpatialTirePressure.State(1,i/100d);
            double radius=SpatialTirePressureMechanics.Radius(state),rate=SpatialTirePressureMechanics.Rate(state);
            Require(radius<=prevR&&rate<=prevK&&radius>0&&rate>0,"Monotonic geometry");
            prevR=radius;prevK=rate;
            foreach(double spin in new[]{-100d,-.0001,0,.0001,100})
            foreach(double load in new[]{0d,3000,20000})
            foreach(double grip in new[]{0d,.1,1})
            {
                var q=SpatialTirePressureMechanics.Apply(state,spin,load,grip,dt,inertia);
                Require(Math.Abs(q.Spin)<=Math.Abs(spin)+1e-12&&q.Spin*spin>=0&&q.Loss>=0&&
                    Math.Abs(inertia*(q.Spin-spin)-q.AngularImpulse)<1e-9&&
                    Math.Abs(.5*inertia*(spin*spin-q.Spin*q.Spin)-q.Loss)<1e-9,"Passive rolling torque audit");
                if(i==0||load==0||grip==0||spin==0)Require(q.Spin==spin&&q.Loss==0,"No extra rolling loss");
            }
        }
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalPressureMechanics:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Pressure dependency");
        var corner=RefinedSuspensionSupport.Corner.FrontLeft;
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        float edge=probe.Rig.HubPosition(corner).z+.5f;
        RefinedSpatialDrivingSession Create(bool mechanics)=>
            new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:edge,useCurbCcd:true),
                experimentalTirePressure:true,experimentalPressureMechanics:mechanics);
        var a=Create(false);var b=Create(true);
        foreach(var vehicle in new[]{a,b})vehicle.Rig.ApplyHubImpulse(corner,Vector3.forward*(RefinedSpatialSuspension.WheelMass*120));
        var initial=b.Step(default);a.Step(default);
        SpatialBenchmarkPlan.RequireAxialParity(a,b);
        Require(initial.CurbCcdHits>0&&initial.PressureRollingLoss==0&&b.Rig.TirePressure(corner).Damage>0&&
            b.Rig.EffectiveTireRadius(corner)<a.Rig.EffectiveTireRadius(corner),"Post-impact radius commit");
        var before=b.Rig.Momentum();var t=b.Step(default);a.Step(default);
        var residual=b.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
        Require(t.PressureRollingLoss>=0&&t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6&&residual.magnitude<.2f,"Post-impact wheel audit");
        Require(b.Rig.EffectiveTireRadius(RefinedSuspensionSupport.Corner.RearLeft)==RefinedUnsprungSuspension.Radius,"Independent radius");
        b.Reset();
        Require(b.Rig.EffectiveTireRadius(corner)==RefinedUnsprungSuspension.Radius,"Reset radius");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL PRESSURE MECHANICS PASS | flat radius={prevR:R} | flat stiffness={prevK:R} | post-impact rolling loss={t.PressureRollingLoss:R}"));
    }

    private static void SpatialTirePressureChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var healthy=default(SpatialTirePressure.State);
        Require(healthy.GaugeKPa==230&&healthy.GripFactor==1&&!healthy.Flat,"Healthy pressure");
        Require(SpatialTirePressure.ImpactDamage(0)==0&&SpatialTirePressure.ImpactDamage(200)==0&&
            SpatialTirePressure.ImpactDamage(700)==.5&&SpatialTirePressure.ImpactDamage(1200)==1,"Impact severity");
        for(int i=0;i<1200;i++)healthy=SpatialTirePressure.Step(healthy,SpatialTirePressure.ImpactDamage(199),1d/120);
        Require(healthy.PressureRatio==1&&healthy.Damage==0,"Small impacts cannot accumulate damage");
        var punctured=SpatialTirePressure.Step(healthy,.5,1d/120);
        Require(punctured.Damage==.5&&punctured.PressureRatio<1,"Leak begins");
        var whole=SpatialTirePressure.Step(punctured,0,1);
        var split=punctured;
        for(int i=0;i<120;i++)split=SpatialTirePressure.Step(split,0,1d/120);
        Require(Math.Abs(split.PressureRatio-whole.PressureRatio)<1e-12,"Leak time subdivision");
        var flat=SpatialTirePressure.Step(punctured,1,1);
        for(int i=0;i<20;i++)
        {
            var next=SpatialTirePressure.Step(flat,0,1);
            Require(next.PressureRatio<=flat.PressureRatio&&next.Damage==1&&next.GripFactor>=SpatialTirePressure.FlatGrip,"Irreversible bounded leak");
            flat=next;
        }
        Require(flat.Flat&&flat.GripFactor<.451,"Flat grip");
        foreach(double invalid in new[]{-1d,double.NaN,double.PositiveInfinity})
        {
            bool rejected=false;
            try{SpatialTirePressure.ImpactDamage(invalid);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Invalid impulse");
        }
        // Same integrated CCD fixture as spatial-curb-ccd. No direct
        // injection of pressure damage into the vehicle.
        var corner=RefinedSuspensionSupport.Corner.FrontLeft;
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        float edge=probe.Rig.HubPosition(corner).z+.5f;
        RefinedSpatialDrivingSession Create(bool enable)=>
            new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:edge,useCurbCcd:true),
                experimentalTirePressure:enable);
        var a=Create(false);var b=Create(false);var c=Create(true);
        foreach(var vehicle in new[]{a,b,c})vehicle.Rig.ApplyHubImpulse(corner,Vector3.forward*(RefinedSpatialSuspension.WheelMass*120));
        var before=c.Rig.Momentum();
        var t=c.Step(default);a.Step(default);b.Step(default);
        SpatialBenchmarkPlan.RequireAxialParity(a,b);
        SpatialBenchmarkPlan.RequireAxialParity(a,c); // state commit follows mechanical tick
        var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
        Require(t.CurbCcdHits>0&&t.CurbCcdLoss>0&&residual.magnitude<.2f,"Committed impact ledger");
        var damaged=c.Rig.TirePressure(corner);
        Require(damaged.Damage>0&&damaged.PressureRatio<1&&a.Rig.TirePressure(corner).Damage==0,"Actual CCD puncture");
        Require(c.Rig.TirePressure(RefinedSuspensionSupport.Corner.RearLeft).Damage==0,"Independent wheel damage");
        before=c.Rig.Momentum();t=c.Step(default);
        residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
        Require(c.Rig.TirePressure(corner).PressureRatio<=damaged.PressureRatio&&
            t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6&&residual.magnitude<.2f,"Post-impact mechanical audit");
        c.Reset();
        for(int i=0;i<4;i++)
        {
            var state=c.Rig.TirePressure((RefinedSuspensionSupport.Corner)i);
            Require(state.Damage==0&&state.PressureRatio==1,"Pressure reset");
        }
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL TIRE PRESSURE PASS | impact_damage={damaged.Damage:R} | pressure_kpa={damaged.GaugeKPa:R} | flat_factor={flat.GripFactor:R}"));
    }

    private static void SpatialTireConditionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var cold=default(SpatialTireCondition.State);
        Require(cold.TemperatureC==20&&cold.GripFactor==.85&&cold.Wear==0,"Cold tire");
        var warm=new SpatialTireCondition.State(50*SpatialTireCondition.HeatCapacity,0);
        var hot=new SpatialTireCondition.State(140*SpatialTireCondition.HeatCapacity,0);
        Require(warm.GripFactor==1&&Math.Abs(hot.GripFactor-.6)<1e-12,"Synthetic thermal grip curve");
        Require(new SpatialTireCondition.State(warm.Heat,1).GripFactor==.55,"Worn grip");
        var state=cold;
        double sumInput=0,sumRoad=0,sumCooling=0,totalLoss=0;
        for(int i=0;i<600;i++)
        {
            double loss=2000;
            var t=SpatialTireCondition.Step(state,loss,10,.1);
            Require(t.Stored.Heat>=0&&t.Stored.Wear>=state.Wear&&t.Stored.Wear<=1&&Math.Abs(t.Residual)<1e-7,"Heating ledger");
            sumInput+=t.TireHeat;sumRoad+=t.RoadHeat;sumCooling+=t.Cooled;totalLoss+=loss;state=t.Stored;
        }
        Require(state.TemperatureC>20&&state.Wear>0&&Math.Abs(sumInput+sumRoad-totalLoss)<1e-6&&
            Math.Abs(state.Heat+sumCooling-sumInput)<1e-6,"Accumulated heat and wear");
        var slow=SpatialTireCondition.Step(state,0,0,1);
        var fast=SpatialTireCondition.Step(state,0,40,1);
        Require(fast.Stored.Heat<slow.Stored.Heat&&slow.Stored.Heat<state.Heat&&fast.Stored.Wear==state.Wear,"Cooling does not restore wear");
        var split=state;for(int i=0;i<10;i++)split=SpatialTireCondition.Step(split,0,40,.1).Stored;
        Require(Math.Abs(split.Heat-fast.Stored.Heat)<1e-7,"Cooling subdivision");
        Require(SpatialTireCondition.Step(cold,SpatialTireCondition.WearEnergy*10,0,1).Stored.Wear==1,"Wear saturation");
        foreach(double invalid in new[]{-1d,double.NaN,double.PositiveInfinity})
        {
            bool rejected=false;try{SpatialTireCondition.Step(cold,invalid,0,1);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Invalid loss rejected");
        }
        var a=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalLoadSensitivity:true,experimentalTireRelaxation:true);
        var b=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalLoadSensitivity:true,experimentalTireRelaxation:true,experimentalTireCondition:false);
        var c=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalLoadSensitivity:true,experimentalTireRelaxation:true,experimentalTireCondition:true);
        Require(!a.Rig.ExperimentalTireCondition&&c.Rig.ExperimentalTireCondition,"Opt-in contract");
        double heat=0,wear=0,changed=0;
        for(int i=0;i<72;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48,steer:i>=24&&i<48?.5f:0);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=c.Rig.Momentum();var tick=c.Step(input);
            var residual=c.Rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse;
            Require(tick.TireLoss>=-1e-7&&tick.MaxAngularResidual<1e-6&&residual.magnitude<.2f,"Tire condition mechanical audit");
            double committed=0;heat=0;wear=0;
            for(int w=0;w<4;w++)
            {
                var corner=(RefinedSuspensionSupport.Corner)w;
                var t=c.Rig.LastTireCondition(corner);
                committed+=t.ContactLoss;heat+=t.Stored.Heat;wear+=t.Stored.Wear;
                Require(Math.Abs(t.Residual)<1e-7&&t.Stored.GripFactor>=.33-1e-12&&t.Stored.GripFactor<=1,"Wheel heat ledger");
            }
            Require(Math.Abs(committed-tick.TireLoss)<1e-5,"Only committed tire contact loss heats tread");
            changed+=(tick.TireImpulse-a.LastTick.TireImpulse).magnitude;
        }
        Require(heat>0&&wear>0&&changed>1e-6,"Integrated condition exercised");
        c.Reset();
        for(int w=0;w<4;w++)
        {
            var corner=(RefinedSuspensionSupport.Corner)w;
            Require(c.Rig.TireCondition(corner).Heat==0&&c.Rig.TireCondition(corner).Wear==0&&
                c.Rig.LastTireCondition(corner).ContactLoss==0,"Reset clears condition and audit");
        }
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL TIRE CONDITION PASS | heat={heat:R} J | wear={wear:R} | impulse_difference={changed:R}"));
    }

    private static void SpatialSlidingGripAssistChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        var state=new SpatialSlidingGrip();
        for(int k=0;k<48;k++)state.Step(10,0,3,3000,1,1.0/480);
        double saved=state.Sliding;
        double expected=state.CurrentFactor(10,3,3000,1);
        Require(expected<1&&expected>=SpatialSlidingGrip.MinimumFactor,"Prior sliding sample");
        for(int k=0;k<100;k++)
        {
            Require(state.CurrentFactor(10,3,3000,1)==expected&&state.CurrentFactor(-10,-3,3000,1)==expected&&
                state.CurrentFactor(0,0,3000,1)==1&&state.CurrentFactor(10,3,0,1)==1&&
                state.CurrentFactor(10,3,3000,0)==1&&state.Sliding==saved,"Read-only grip snapshot");
        }
        bool rejected=false;
        try{new RefinedSpatialDrivingSession(experimentalSlidingGripAssist:true);}catch(ArgumentException){rejected=true;}
        Require(rejected,"Grip assist dependency");
        const int horizon=96,release=48;
        const float dt=RefinedSpatialDrivingSession.Dt;
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var csv=new StreamWriter("Logs/ResearchHarness/spatial-grip-assist-ticks.csv");
        using var summary=new StreamWriter("Logs/ResearchHarness/spatial-grip-assist-summary.csv");
        csv.WriteLine("grip,turn_sign,mode,tick,parking,assist_factor,tcs_factor,rear_grip,slip_deg,slip_valid,yaw_deg_s,yaw_accel_deg_s2,rear_grip_rate_s,esc_request_nm,tcs_cut_nms,brake_loss_j,tire_loss_j");
        summary.WriteLine("grip,turn_sign,mode,post_peak_yaw_deg_s,post_peak_yaw_accel_deg_s2,post_peak_positive_regrip_rate_s,post_peak_slip_deg,post_valid_slip_ticks,min_assist_factor,min_tcs_factor");
        int trials=0,ticks=0;double sampledAssist=1,sampledTcs=1;
        foreach(float grip in new[]{1f,.25f})
        foreach(int sign in new[]{-1,1})
        {
            var reference=new double[horizon,13];
            foreach(int mode in new[]{0,1,2})
            {
                bool aware=mode!=0;
                var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                    experimentalSlidingGrip:true,experimentalSlidingGripAssist:aware,experimentalMechanicalParking:true,
                    experimentalTireRelaxation:true,experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,
                    experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalBrakeThermal:true,
                    experimentalBrakeWear:true,experimentalEsc:true,experimentalTcs:true,
                    experimentalAssistFailsafe:true,experimentalEscRoadFrame:true);
                var rig=session.Rig;rig.ReuseAssistSamples=mode!=2;
                var v=Vector3.forward*8+Vector3.right*(sign*2);
                for(int i=0;i<rig.Model.NodeCount;i++)
                {
                    var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*v);
                }
                for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
                var previousHeading=session.Heading;
                double previousYaw=0,previousGrip=1,peakYaw=0,peakAccel=0,peakRecovery=0,peakSlip=0,minAssist=1,minTcs=1;
                int validTicks=0;
                for(int k=0;k<horizon;k++)
                {
                    bool park=k>=24&&k<release;
                    var before=rig.Momentum();
                    var tick=session.Step(new RefinedSpatialDrivingSession.Input(gas:k<24||k>=72,steer:k<release?sign*.45f:k<72?-sign*.45f:0,parkingBrake:park));
                    double error=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                    var heading=session.Heading;var velocity=rig.Solver.Momentum()/rig.SprungMass;
                    double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                    bool valid=forward>=SpatialEscController.MinimumSpeed;
                    double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                    double yaw=Math.Atan2(Vector3.Dot(Vector3.Cross(previousHeading,heading),Vector3.up),
                        Vector3.Dot(previousHeading,heading))*180/Math.PI/dt;
                    double accel=(yaw-previousYaw)/dt;
                    previousHeading=heading;previousYaw=yaw;
                    double heat=0,escRequest=0,rearGrip=0;
                    for(int w=0;w<4;w++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)w;
                        heat+=rig.LastBrakeThermal(c).Input;escRequest=Math.Max(escRequest,rig.LastEscAddedTorque(c));
                        if(w>=2)rearGrip+=.5*rig.SlidingGripFactor(c);
                    }
                    double recovery=(rearGrip-previousGrip)/dt;previousGrip=rearGrip;
                    double assist=rig.LastAssistMinimumGripFactor,tcs=rig.LastTcsMinimumGripFactor;
                    Require(assist>=SpatialSlidingGrip.MinimumFactor&&assist<=1&&tcs>=SpatialSlidingGrip.MinimumFactor&&tcs<=1&&
                        (aware||assist==1&&tcs==1),"Grip prediction bounds and opt-in isolation");
                    Require(Finite(error)&&error<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                        tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7&&Math.Abs(heat-tick.BrakeLoss)<1e-5&&
                        rig.LastMechanicalParkingLoss<=tick.BrakeLoss+1e-8&&escRequest>=0&&escRequest<=SpatialEscController.MaximumRequest,
                        "Grip assist conservation");
                    Require(Finite(forward)&&Finite(side)&&Finite(slip)&&Finite(yaw)&&Finite(accel)&&Finite(recovery),"Finite regrip metrics");
                    double[] values={forward,side,yaw,accel,rearGrip,recovery,assist,tcs,escRequest,tick.TcsCutAngularImpulse,
                        tick.BrakeLoss,tick.TireLoss,rig.LastMechanicalParkingLoss};
                    for(int j=0;j<values.Length;j++)
                    {
                        if(mode==1)reference[k,j]=values[j];
                        if(mode==2)Require(Math.Abs(values[j]-reference[k,j])<=1e-8,"Grip sample reuse parity");
                    }
                    if(k>=release)
                    {
                        peakYaw=Math.Max(peakYaw,Math.Abs(yaw));peakAccel=Math.Max(peakAccel,Math.Abs(accel));
                        peakRecovery=Math.Max(peakRecovery,recovery);
                        if(valid){validTicks++;peakSlip=Math.Max(peakSlip,Math.Abs(slip));}
                    }
                    minAssist=Math.Min(minAssist,assist);minTcs=Math.Min(minTcs,tcs);
                    csv.WriteLine(FormattableString.Invariant($"{grip},{sign},{mode},{k+1},{(park?1:0)},{assist:R},{tcs:R},{rearGrip:R},{slip:R},{(valid?1:0)},{yaw:R},{accel:R},{recovery:R},{escRequest:R},{tick.TcsCutAngularImpulse:R},{tick.BrakeLoss:R},{tick.TireLoss:R}"));
                    ticks++;
                }
                summary.WriteLine(FormattableString.Invariant($"{grip},{sign},{mode},{peakYaw:R},{peakAccel:R},{peakRecovery:R},{peakSlip:R},{validTicks},{minAssist:R},{minTcs:R}"));
                sampledAssist=Math.Min(sampledAssist,minAssist);sampledTcs=Math.Min(sampledTcs,minTcs);
                session.Reset();
                Require(rig.LastAssistMinimumGripFactor==1&&rig.LastTcsMinimumGripFactor==1,"Grip assist reset");
                trials++;
            }
        }
        Require(trials==12&&ticks==1152&&sampledAssist<1,"Grip assist comparison coverage");
        // TCS sampling depends on delivered rear drive; report it independently.
        Console.WriteLine($"VECTOR LAB SLIDING GRIP ASSIST PASS | {trials} trials | {ticks} ticks | assist {sampledAssist:R} | tcs {sampledTcs:R}");
    }

    private static void SpatialSlidingGripChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double dt=1.0/480,load=3000;
        var state=new SpatialSlidingGrip();double last=1;
        for(int k=0;k<240;k++)
        {
            double factor=state.Step(10,0,3,load,1,dt);
            Require(factor<=last+1e-12&&factor>=SpatialSlidingGrip.MinimumFactor,"Monotonic grip loss");
            last=factor;
        }
        Require(last<.721,"Converges to sliding capacity");
        double reduced=last;
        for(int k=0;k<480;k++)
        {
            double factor=state.Step(10,10,0,load,1,dt);
            Require(factor>=last-1e-12&&factor<=1,"Monotonic grip recovery");last=factor;
            if(k==0)Require(factor<1&&factor>reduced,"No instantaneous regrip");
        }
        Require(last>.998,"Recovery convergence");
        var one=new SpatialSlidingGrip();var split=new SpatialSlidingGrip();
        double a=one.Step(10,0,3,load,1,dt),b=1;
        for(int k=0;k<4;k++)b=split.Step(10,0,3,load,1,dt/4);
        Require(Math.Abs(a-b)<1e-12,"Grip loss subdivision");
        a=one.Step(10,10,0,load,1,dt);
        for(int k=0;k<4;k++)b=split.Step(10,10,0,load,1,dt/4);
        Require(Math.Abs(a-b)<1e-12,"Grip recovery subdivision");
        int pure=0;
        foreach(double u in new[]{-20d,-5,-.1,0,.1,5,20})
        foreach(double rim in new[]{-25d,-5,0,5,25})
        foreach(double side in new[]{-8d,-.1,0,.1,8})
        foreach(double fz in new[]{0d,1000,3000})
        foreach(double grip in new[]{0d,.25,1,2})
        {
            var x=new SpatialSlidingGrip();var y=new SpatialSlidingGrip();
            double factor=x.Step(u,rim,side,fz,grip,dt);
            double mirror=y.Step(-u,-rim,-side,fz,grip,dt);
            Require(factor>=SpatialSlidingGrip.MinimumFactor&&factor<=1&&factor==mirror,"Grip capacity and signed symmetry");
            if(fz==0||grip==0||Math.Max(Math.Abs(u),Math.Abs(side))<=2)Require(factor==1,"No grip loss at crawl or no contact");
            var tire=RefinedTireFriction.Evaluate(u,side,rim/.33,fz,.33,grip*factor);
            Require(tire.ContactPower<=1e-7&&tire.Utilization>=0&&tire.Utilization<=1+1e-12,"Reduced ellipse remains passive");
            if(fz>0&&grip>0)
            {
                double nx=tire.LongitudinalForce/(fz*grip*factor*RefinedTireFriction.LongitudinalMu);
                double ny=tire.LateralForce/(fz*grip*factor*RefinedTireFriction.LateralMu);
                Require(nx*nx+ny*ny<=1+1e-10,"Reduced shared friction ellipse");
            }
            pure++;
        }
        one.Step(10,0,3,load,1,dt);
        Require(one.Step(10,0,3,0,1,dt)==1&&one.Sliding==0,"Airborne clears sliding state");
        one.Step(10,0,3,load,1,dt);
        Require(one.Step(10,0,3,load,0,dt)==1&&one.Sliding==0,"Frictionless clears sliding state");
        Directory.CreateDirectory("Logs/ResearchHarness");
        using var csv=new StreamWriter("Logs/ResearchHarness/spatial-sliding-grip.csv");
        csv.WriteLine("grip,esc,sliding_model,tick,parking,min_factor,max_state,body_slip_deg,slip_valid,brake_loss_j,tire_loss_j,momentum_residual_ns");
        int trials=0,ticks=0;double lowest=1;
        foreach(float grip in new[]{1f,.25f})
        foreach(bool esc in new[]{false,true})
        foreach(bool enabled in new[]{false,true})
        {
            var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(grip:grip),
                experimentalMechanicalParking:true,experimentalTireRelaxation:true,experimentalSlidingGrip:enabled,
                experimentalLowSpeedTraction:true,experimentalLowSpeedBrakeCoupling:true,
                experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,
                experimentalBrakeHydraulics:true,experimentalBrakePressure:true,experimentalBrakeThermal:true,
                experimentalBrakeWear:true,experimentalEsc:esc);
            var rig=session.Rig;var v=Vector3.forward*8+Vector3.right*2;
            Require(rig.ExperimentalSlidingGrip==enabled,"Sliding grip opt-in");
            for(int i=0;i<rig.Model.NodeCount;i++)
            {
                var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*v);
            }
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,v*RefinedSpatialSuspension.WheelMass);
            for(int k=0;k<72;k++)
            {
                bool park=k>=24&&k<48;
                var before=rig.Momentum();
                var tick=session.Step(new RefinedSpatialDrivingSession.Input(steer:k<48?.4f:0,parkingBrake:park));
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                double heat=0,min=1,max=0;
                for(int w=0;w<4;w++)
                {
                    var corner=(RefinedSuspensionSupport.Corner)w;
                    double factor=rig.SlidingGripFactor(corner),sliding=rig.SlidingGripState(corner);
                    Require(factor>=SpatialSlidingGrip.MinimumFactor&&factor<=1&&sliding>=0&&sliding<=1&&
                        (enabled||factor==1&&sliding==0),"Integrated grip capacity");
                    min=Math.Min(min,factor);max=Math.Max(max,sliding);heat+=rig.LastBrakeThermal(corner).Input;
                }
                Require(residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    tick.BrakeLoss>=-1e-7&&tick.TireLoss>=-1e-7&&Math.Abs(heat-tick.BrakeLoss)<1e-5&&
                    rig.LastMechanicalParkingLoss<=tick.BrakeLoss+1e-8,"Integrated grip energy and momentum");
                var velocity=rig.Solver.Momentum()/rig.SprungMass;var heading=session.Heading;
                double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                bool valid=forward>=SpatialEscController.MinimumSpeed;
                double slip=valid?Math.Atan2(side,forward)*180/Math.PI:0;
                csv.WriteLine(FormattableString.Invariant($"{grip},{(esc?1:0)},{(enabled?1:0)},{k+1},{(park?1:0)},{min:R},{max:R},{slip:R},{(valid?1:0)},{tick.BrakeLoss:R},{tick.TireLoss:R},{residual:R}"));
                if(enabled)lowest=Math.Min(lowest,min);ticks++;
            }
            session.Reset();
            for(int w=0;w<4;w++)
            {
                var corner=(RefinedSuspensionSupport.Corner)w;
                Require(rig.SlidingGripFactor(corner)==1&&rig.SlidingGripState(corner)==0,"Integrated grip reset");
            }
            trials++;
        }
        Require(pure==2100&&trials==8&&ticks==576&&lowest<1,"Sliding grip coverage");
        Console.WriteLine($"VECTOR LAB SLIDING GRIP PASS | {pure} pure | {trials} trials | {ticks} ticks | min factor {lowest:R}");
    }

    private static void SpatialTireRelaxationChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double dt=1.0/480,load=3000,inv=.025,rolling=.1;
        var state=new SpatialTireRelaxation();
        double capX=load*RefinedTireFriction.LongitudinalMu*dt,capY=load*RefinedTireFriction.LateralMu*dt;
        var first=state.Step(capX,0,10,12,0,load,1,dt,inv,rolling);
        Require(first.Longitudinal>0&&first.Longitudinal<capX&&first.Lateral==0,"Delayed force rise");
        double previous=first.Longitudinal;
        for(int i=0;i<100;i++)
        {
            var j=state.Step(capX,0,10,12,0,load,1,dt,inv,rolling);
            Require(j.Longitudinal>=previous-1e-12&&j.Longitudinal<=capX,"Monotonic relaxation");
            previous=j.Longitudinal;
        }
        Require(previous>capX*.999,"Steady state convergence");
        var reversed=state.Step(-capX,0,-10,-12,0,load,1,dt,inv,rolling);
        Require(reversed.Longitudinal<=0,"No stale forward impulse in reverse");
        var air=state.Step(capX,capY,10,12,-2,0,1,dt,inv,rolling);
        Require(air.Longitudinal==0&&air.Lateral==0&&state.Longitudinal==0&&state.Lateral==0,"Airborne reset");
        var one=new SpatialTireRelaxation();var split=new SpatialTireRelaxation();
        one.Step(capX,0,10,12,0,load,1,dt,inv,rolling);
        for(int k=0;k<4;k++)split.Step(capX/4,0,10,12,0,load,1,dt/4,inv,rolling);
        Require(Math.Abs(one.Longitudinal-split.Longitudinal)<1e-12,"Exponential subdivision");
        double maxLossError=0;
        foreach(double u in new[]{-20d,0,20})
        foreach(double slip in new[]{-3d,-.01,0,.01,3})
        foreach(double lateral in new[]{-2d,0,2})
        foreach(double fz in new[]{0d,750,3000,12000})
        foreach(double grip in new[]{0d,.1,1,2})
        {
            var j=state.Step(Math.Sign(slip)*capX,-Math.Sign(lateral)*capY,u,u+slip,lateral,fz,grip,dt,inv,rolling);
            double loss=j.Longitudinal*slip-j.Lateral*lateral-.5*(rolling*j.Longitudinal*j.Longitudinal+inv*j.Lateral*j.Lateral);
            Require(loss>=-1e-9&&Math.Abs(j.Longitudinal)<=Math.Abs(slip)/rolling+1e-12&&Math.Abs(j.Lateral)<=Math.Abs(lateral)/inv+1e-12,"Transient slip/energy audit");
            maxLossError=Math.Max(maxLossError,-loss);
            if(fz*grip==0)Require(j.Longitudinal==0&&j.Lateral==0,"Zero contact");
            else
            {
                double x=j.Longitudinal/(fz*RefinedTireFriction.LongitudinalMu*grip*dt);
                double y=j.Lateral/(fz*RefinedTireFriction.LateralMu*grip*dt);
                Require(x*x+y*y<=1+1e-10,"Transient friction ellipse");
            }
        }
        var a=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalLoadSensitivity:true,experimentalAbs:true,experimentalTcs:true);
        var b=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalLoadSensitivity:true,experimentalAbs:true,experimentalTcs:true,experimentalTireRelaxation:false);
        var c=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalLoadSensitivity:true,experimentalAbs:true,experimentalTcs:true,experimentalTireRelaxation:true);
        Require(!a.Rig.ExperimentalTireRelaxation&&c.Rig.ExperimentalTireRelaxation,"Opt-in contract");
        double changed=0;
        for(int i=0;i<60;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:i<42,brake:i>=42,steer:i>=24&&i<42?.5f:0);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=c.Rig.Momentum();var t=c.Step(input);
            var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6&&residual.magnitude<.2f,"Relaxation driving audit");
            changed+=(t.TireImpulse-a.LastTick.TireImpulse).magnitude;
        }
        Require(changed>1e-6,"Transient traction path exercised");
        c.Reset();
        for(int i=0;i<4;i++)
        {
            var reset=c.Rig.TireRelaxationState((RefinedSuspensionSupport.Corner)i);
            Require(reset.Longitudinal==0&&reset.Lateral==0,"Vehicle reset clears memory");
        }
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL TIRE RELAXATION PASS | first={first.Longitudinal:R} | steady={previous:R} | difference={changed:R} | max_negative_loss={maxLossError:R}"));
    }

    private static void SpatialTireLoadSensitivityChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        double previousFactor=2,previousCapacity=-1;
        for(int n=0;n<=256;n++)
        {
            double load=RefinedUnsprungSuspension.MaxTireForce*(n/256.0);
            double factor=SpatialTireLoadSensitivity.Factor(load);
            Require(factor>=.75&&factor<=1.2&&factor<=previousFactor+1e-12,"Load coefficient monotonic");
            Require(load*factor>=previousCapacity-1e-9,"Absolute capacity monotonic");
            previousFactor=factor;previousCapacity=load*factor;
            foreach(double surface in new[]{0d,.15,1,2})
            {
                double effective=SpatialTireLoadSensitivity.Surface(load,surface);
                Require(effective>=0&&effective<=2&&(surface!=0||effective==0),"Effective surface");
                var sample=RefinedTireFriction.Evaluate(10,3,15/RefinedUnsprungSuspension.Radius,load,RefinedUnsprungSuspension.Radius,effective);
                Require(sample.ContactPower<=1e-8&&sample.Utilization<=1+1e-12,"Combined grip audit");
                if(load>0&&effective>0)
                {
                    double x=sample.LongitudinalForce/(load*RefinedTireFriction.LongitudinalMu*effective);
                    double y=sample.LateralForce/(load*RefinedTireFriction.LateralMu*effective);
                    Require(x*x+y*y<=1+1e-10,"Load-sensitive friction ellipse");
                }
            }
        }
        double Cap(double load)=>load*SpatialTireLoadSensitivity.Surface(load,1);
        Require(SpatialTireLoadSensitivity.Factor(3000)==1&&Cap(1500)+Cap(4500)<2*Cap(3000),"Unequal axle load reduces total capacity");
        foreach(double invalid in new[]{-1d,double.NaN,double.PositiveInfinity,RefinedUnsprungSuspension.MaxTireForce+1d})
        {
            bool rejected=false;
            try{SpatialTireLoadSensitivity.Factor(invalid);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Invalid load rejected");
        }
        var a=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalAbs:true,experimentalTcs:true);
        var b=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalAbs:true,experimentalTcs:true,experimentalLoadSensitivity:false);
        var c=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalAbs:true,experimentalTcs:true,experimentalLoadSensitivity:true);
        Require(!a.Rig.ExperimentalLoadSensitivity&&c.Rig.ExperimentalLoadSensitivity,"Opt-in contract");
        double changed=0;
        for(int i=0;i<60;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:i<42,brake:i>=42,steer:i>=24&&i<42?.5f:0);
            a.Step(input);b.Step(input);SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=c.Rig.Momentum();var t=c.Step(input);
            var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6&&residual.magnitude<.2f,"Load-sensitive driving audit");
            changed+=(t.TireImpulse-a.LastTick.TireImpulse).magnitude;
        }
        Require(changed>1e-6,"Load-sensitive path exercised");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL TIRE LOAD SENSITIVITY PASS | balanced={2*Cap(3000):F3} N equivalent | shifted={Cap(1500)+Cap(4500):F3} | impulse_difference={changed:R}"));
    }

    private static void SpatialCamberTractionChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        const double load=3000,dt=1.0/480,inv=1.0/40,rollingInv=.1;
        double radius=RefinedUnsprungSuspension.Radius;
        SpatialCamberTraction.Impulses Calc(double u,double v,double slip,double lean,double surface=1)
        {
            var tire=RefinedTireFriction.Evaluate(u,v,(u+slip)/radius,load,radius,surface);
            var j=SpatialCamberTraction.Evaluate(u,v,slip,tire,load,surface,lean,dt,inv,rollingInv);
            double loss=j.Longitudinal*slip-j.Lateral*v-.5*(rollingInv*j.Longitudinal*j.Longitudinal+inv*j.Lateral*j.Lateral);
            Require(loss>=-1e-9,"Camber energy gain");
            if(surface>0)
            {
                double x=j.Longitudinal/(load*RefinedTireFriction.LongitudinalMu*surface*dt);
                double y=j.Lateral/(load*RefinedTireFriction.LateralMu*surface*dt);
                Require(x*x+y*y<=1+1e-10,"Camber friction ellipse");
            }
            return j;
        }
        var left=Calc(10,0,1,-.2);var right=Calc(10,0,1,.2);
        Require(left.Lateral<0&&right.Lateral>0&&left.Lateral==-right.Lateral&&left.Longitudinal==right.Longitudinal,"Signed camber thrust");
        Require(Calc(-10,0,-1,.2).Lateral>0,"Reverse camber direction");
        Require(Calc(10,0,0,.2).Lateral==0,"No free energy at pure rolling");
        Require(Calc(0,0,1,.2).Lateral==0,"No stationary camber");
        Require(Calc(10,0,1,.2,0).Lateral==0,"No friction on zero grip");
        foreach(double u in new[]{-20d,-1,0,1,20})
        foreach(double v in new[]{-5d,-.01,0,.01,5})
        foreach(double slip in new[]{-5d,-.01,0,.01,5})
        foreach(double lean in new[]{-.5,0,.5})
        foreach(double surface in new[]{0d,.01,1,2})
            Calc(u,v,slip,lean,surface);
        var a=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
        var b=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalCamberTraction:false);
        var c=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,experimentalCamberTraction:true);
        Require(!a.Rig.ExperimentalCamberTraction&&c.Rig.ExperimentalCamberTraction,"Opt-in contract");
        double change=0;
        for(int i=0;i<96;i++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:i<72,brake:i>=72,steer:i>=36&&i<72?.6f:0);
            a.Step(input);b.Step(input);
            SpatialBenchmarkPlan.RequireAxialParity(a,b);
            var before=c.Rig.Momentum();var t=c.Step(input);
            var residual=c.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse;
            Require(t.TireLoss>=-1e-7&&t.MaxAngularResidual<1e-6&&residual.magnitude<.2f,"Camber driving audit");
            change+=Math.Abs(c.LastTick.TireImpulse.x-a.LastTick.TireImpulse.x);
        }
        Require(change>1e-6,"Camber path not exercised");
        Console.WriteLine("VECTOR LAB SPATIAL CAMBER TRACTION PASS | signed lean, reverse, ellipse, energy, opt-in driving audit");
    }

    private static void SpatialWheelPoseChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Near(Vector3 a,Vector3 b)=>(a-b).sqrMagnitude<1e-8f;
        void Frame(SpatialWheelPose p)
        {
            Require(Math.Abs(p.Forward.magnitude-1)<1e-5&&Math.Abs(p.Up.magnitude-1)<1e-5&&
                Math.Abs(p.Right.magnitude-1)<1e-5&&Math.Abs(Vector3.Dot(p.Forward,p.Up))<1e-5&&
                Near(Vector3.Cross(p.Up,p.Forward),p.Right),"Orthonormal wheel frame");
        }
        var flat=SpatialWheelPose.FromGeometry(Vector3.forward,Vector3.up);
        Frame(flat);Require(Near(flat.Right,Vector3.right)&&flat.CamberDegrees(true)==0,"Flat camber");
        foreach(float roll in new[]{-15f,15f})
        {
            var q=Quaternion.AngleAxis(roll,Vector3.forward);
            var p=SpatialWheelPose.FromGeometry(q*Vector3.forward,q*Vector3.up);
            Frame(p);Require(Near(p.Up,q*Vector3.up)&&Math.Abs(p.CamberDegrees(true)+roll)<1e-4&&
                Math.Abs(p.CamberDegrees(false)-roll)<1e-4,"Signed camber");
            var yaw=Quaternion.AngleAxis(53,Vector3.up);
            var rotated=SpatialWheelPose.FromGeometry(yaw*p.Forward,yaw*p.Up);
            Require(Math.Abs(rotated.CamberDegrees(true)-p.CamberDegrees(true))<1e-4,"Yaw independent camber");
            Frame(SpatialWheelPose.Blend(flat,p,.5f));
            Require(Math.Abs(SpatialWheelPose.Blend(flat,p,.5f).CamberDegrees(true)+roll*.5f)<1e-4,"Midpoint camber");
            var rig=new RefinedSpatialSuspension(guided:true,groundContact:true,initialRollDegrees:roll,breakable:true);
            var corner=RefinedSuspensionSupport.Corner.FrontLeft;
            var live=rig.WheelPose(corner);Frame(live);
            Require(Math.Abs(live.CamberDegrees(false)-roll)<.01,"Rig roll geometry");
            rig.BreakGuide(corner,0);rig.BreakGuide(corner,1);
            var released=rig.WheelPose(corner);
            Require(rig.IsWheelDetached(corner)&&Near(released.Up,live.Up),"Detachment preserves pose");
            rig.ApplyHubImpulse(corner,Vector3.right*20);
            rig.Solver.ApplyImpulse(28,Vector3.up*2);
            rig.Solver.Step(1f/120,256,Vector3.zero);
            Require(Near(rig.WheelPose(corner).Up,released.Up)&&Near(rig.WheelPose(corner).Forward,released.Forward),"Detached pose independent of chassis");
            rig.Reset();Require(!rig.IsWheelDetached(corner)&&Near(rig.WheelPose(corner).Up,live.Up),"Reset pose");
        }
        foreach(var p in new[]{
            SpatialWheelPose.FromGeometry(Vector3.zero,Vector3.zero),
            SpatialWheelPose.FromGeometry(Vector3.forward,Vector3.forward),
            SpatialWheelPose.FromGeometry(new Vector3(float.NaN,0,0),Vector3.up),
            SpatialWheelPose.Blend(flat,SpatialWheelPose.FromGeometry(Vector3.back,Vector3.up),.5f)})
            Frame(p);
        Console.WriteLine("VECTOR LAB SPATIAL WHEEL POSE PASS | roll, yaw, signed camber, blend, fallback, detachment, reset");
    }

    private static void SpatialTireVisualChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        var geometry=RefinedDrivingVisualGeometry.CreateWheel();
        var buffer=new Vector3[geometry.Vertices.Length];
        RefinedDrivingVisualGeometry.DeformTire(geometry.Vertices,buffer,RefinedUnsprungSuspension.Radius);
        for(int i=0;i<buffer.Length;i++)Require(Same(buffer[i],geometry.Vertices[i]),"Healthy visual parity");
        float radius=SpatialTirePressureMechanics.Radius(new SpatialTirePressure.State(1,1));
        RefinedDrivingVisualGeometry.DeformTire(geometry.Vertices,buffer,radius);
        float max=0;
        for(int i=0;i<buffer.Length;i++)
        {
            var a=geometry.Vertices[i];var b=buffer[i];
            Require(a.x==b.x,"Axial width preserved");
            if(i>=RefinedDrivingVisualGeometry.TireVertexCount)Require(Same(a,b),"Metal geometry unchanged");
            else
            {
                float ar=(float)Math.Sqrt(a.y*a.y+a.z*a.z),br=(float)Math.Sqrt(b.y*b.y+b.z*b.z);
                Require(br<=ar+1e-6f,"Tire radial shrink");
                if(ar<.225001f)Require(Same(a,b)||(a-b).magnitude<1e-6f,"Bead preserved");
                max=Math.Max(max,br);
            }
        }
        Require(Math.Abs(max-radius)<1e-6,"Visual radius matches contact arm");
        var corner=RefinedSuspensionSupport.Corner.FrontLeft;
        var probe=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad());
        float edge=probe.Rig.HubPosition(corner).z+.5f;
        var session=new RefinedSpatialDrivingSession(road:new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,.15f,curbStart:edge,useCurbCcd:true),
            experimentalTirePressure:true,experimentalPressureMechanics:true);
        var snap=new SpatialRenderSnapshots(session.Rig.Solver.NodeCount);var spins=new float[4];
        snap.Capture(session,spins);
        session.Rig.ApplyHubImpulse(corner,Vector3.forward*(RefinedSpatialSuspension.WheelMass*120));
        session.Step(default);snap.Capture(session,spins);
        float now=session.Rig.EffectiveTireRadius(corner);
        Require(snap.HasPair&&now<RefinedUnsprungSuspension.Radius&&snap.WheelRadius(0,0)==RefinedUnsprungSuspension.Radius&&
            snap.WheelRadius(0,1)==now&&Math.Abs(snap.WheelRadius(0,.5f)-(now+RefinedUnsprungSuspension.Radius)*.5f)<1e-6,"Radius snapshot interpolation");
        session.Reset();snap.Capture(session,spins);
        Require(!snap.HasPair&&snap.WheelRadius(0,0)==RefinedUnsprungSuspension.Radius,"Radius reset snap");
        Console.WriteLine("VECTOR LAB SPATIAL TIRE VISUAL PASS | bead, metal, radius, interpolation, reset");
    }

    private static void SpatialRenderSnapshotChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        var a=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
        var b=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
        var solver=a.Rig.Solver;
        var snap=new SpatialRenderSnapshots(solver.NodeCount);
        var spins=new float[4];
        snap.Capture(a,spins);
        Require(snap.HasCurrent&&!snap.HasPair&&Same(snap.Node(14,0),solver.Position(14)),"Initial snap");
        for(int t=0;t<24;t++)
        {
            var old=solver.Position(14);var center=a.Center;
            var oldHub=a.Rig.HubPosition(RefinedSuspensionSupport.Corner.FrontLeft);
            float oldSpin=spins[0];
            var oldPose=a.Rig.WheelPose(RefinedSuspensionSupport.Corner.FrontLeft);
            var input=new RefinedSpatialDrivingSession.Input(gas:true,steer:t>=12?.3f:0);
            a.Step(input);b.Step(input);
            for(int i=0;i<4;i++)spins[i]=(spins[i]+(float)(a.Rig.AngularSpeed((RefinedSuspensionSupport.Corner)i)*RefinedSpatialDrivingSession.Dt*Mathf.Rad2Deg))%360f;
            snap.Capture(a,spins);
            Require(snap.HasPair,"Continuous snapshot pair");
            Require(Same(snap.Node(14,0),old)&&Same(snap.Node(14,1),solver.Position(14))&&
                Same(snap.Node(14,.5f),old+(solver.Position(14)-old)*.5f),"Body interpolation");
            Require(Same(snap.Center(0),center)&&Same(snap.Center(1),a.Center)&&
                Same(snap.Hub(0,0),oldHub)&&Same(snap.Hub(0,1),a.Rig.HubPosition(RefinedSuspensionSupport.Corner.FrontLeft)),"Camera and hub endpoints");
            Require(snap.WheelSpin(0,0)==oldSpin&&snap.WheelSpin(0,1)==spins[0],"Spin endpoints");
            Require(Same(snap.WheelPose(0,0).Up,oldPose.Up)&&Same(snap.WheelPose(0,1).Up,
                a.Rig.WheelPose(RefinedSuspensionSupport.Corner.FrontLeft).Up),"Wheel pose endpoints");
            Require(Same(snap.Node(14,-1),old)&&Same(snap.Node(14,2),solver.Position(14)),"Alpha clamped");
            SpatialBenchmarkPlan.RequireAxialParity(a,b);
        }
        a.Step(default);solver.BreakBeam(0);snap.Capture(a,spins);
        Require(!snap.HasPair&&Same(snap.Node(14,0),solver.Position(14)),"Fracture snap");
        a.Reset();Array.Clear(spins,0,4);snap.Capture(a,spins);
        Require(!snap.HasPair&&Same(snap.Center(0),a.Center),"Reset snap");
        snap.Invalidate();
        bool rejected=false;try{snap.Node(0,.5f);}catch(InvalidOperationException){rejected=true;}
        Require(rejected&&!snap.HasCurrent&&!snap.HasPair,"Invalidated snapshot");
        snap.Capture(a,spins);Require(!snap.HasPair,"Resume without old history");
        Console.WriteLine("VECTOR LAB SPATIAL RENDER SNAPSHOTS PASS | endpoints, midpoint, clamp, fracture, reset, physics parity");
    }

    private static void FixedTickClockChecks()
    {
        void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        foreach(int fps in new[]{30,60,120,144,240})
        {
            var clock=new FixedTickClock(120);int ticks=0;double dropped=0;
            for(int frame=0;frame<fps*2;frame++)
            {
                dropped+=clock.Advance(1.0/fps,1,4);
                while(clock.HasTick){clock.ConsumeTick();ticks++;}
            }
            Require(ticks==240&&Math.Abs(dropped)<1e-9&&clock.PendingSeconds<1e-9,"Frame-rate independence "+fps);
        }
        var c=new FixedTickClock(120);
        Require(c.Advance(.1,1,4)>.06&&c.HasTick&&c.Alpha==1,"Long frame cap");
        c.ConsumeTick();
        Require(c.HasTick&&c.PendingSeconds>2*c.TickSeconds,"CPU budget backlog");
        c.Advance(0,1,4);
        int remaining=0;while(c.HasTick){c.ConsumeTick();remaining++;}
        Require(remaining==3&&c.Alpha<1e-9,"Backlog drain");
        c.Advance(c.TickSeconds*.5,1,4);
        Require(!c.HasTick&&Math.Abs(c.Alpha-.5)<1e-9,"Fractional presentation alpha");
        c.Reset();Require(c.PendingSeconds==0&&c.Alpha==0&&!c.HasTick,"Pause/reset clears backlog");
        int slow=0;for(int i=0;i<60;i++)
        {c.Advance(1.0/60,.25,2);while(c.HasTick){c.ConsumeTick();slow++;}}
        Require(slow==30,"Quarter speed");
        c.Reset();
        double droppedWall=c.Advance(1,.25,2);
        Require(Math.Abs(droppedWall-(1-2*c.TickSeconds/.25))<1e-9,"Dropped wall seconds");
        c.Reset();bool rejected=false;
        try{c.ConsumeTick();}catch(InvalidOperationException){rejected=true;}
        Require(rejected,"Empty consume must fail");
        foreach(double bad in new[]{-1d,double.NaN,double.PositiveInfinity})
        {rejected=false;try{c.Advance(bad,1,4);}catch(ArgumentException){rejected=true;}Require(rejected&&c.PendingSeconds==0,"Invalid delta");}
        Console.WriteLine("VECTOR LAB FIXED TICK CLOCK PASS | 30-240 fps, cap, budget backlog, pause, quarter speed, alpha");
    }

    private static void SpatialBenchmarkPlanChecks()
    {
        var phases=SpatialBenchmarkPlan.CreatePhases();
        var names=new[]{"launch","steer","brake","reverse"};
        var counts=new[]{360,240,240,120};
        if(phases.Length!=4||SpatialBenchmarkPlan.WarmupTicks!=120)
            throw new InvalidOperationException("Benchmark phase count or warmup");
        int total=0;
        for(int i=0;i<phases.Length;i++)
        {
            var phase=phases[i];total+=phase.Ticks;
            if(phase.Name!=names[i]||phase.Ticks!=counts[i]||
                phase.Input.Gas!=(i<2)||phase.Input.Brake!=(i==2)||phase.Input.Reverse!=(i==3)||
                phase.Input.Steer!=(i==1?.6f:0f))
                throw new InvalidOperationException("Benchmark input contract");
        }
        if(total!=960||total!=SpatialBenchmarkPlan.TotalTicks)
            throw new InvalidOperationException("Benchmark total ticks");
        var order=SpatialBenchmarkPlan.AxialComparisonOrder();
        if(order.Length!=4||order[0]||!order[1]||!order[2]||order[3])
            throw new InvalidOperationException("Axial A/B order");
        order[0]=true;
        if(SpatialBenchmarkPlan.AxialComparisonOrder()[0])
            throw new InvalidOperationException("Axial A/B order leaked mutable state");
        var samples=new[]{9.0,1.0,4.0,2.0};
        if(SpatialBenchmarkPlan.Percentile(samples,.5)!=2||
            SpatialBenchmarkPlan.Percentile(samples,.95)!=9||samples[0]!=9||samples[1]!=1)
            throw new InvalidOperationException("Nearest rank or sample mutation");
        bool rejected=false;
        try{SpatialBenchmarkPlan.Percentile(new[]{double.NaN},.95);}
        catch(ArgumentException){rejected=true;}
        if(!rejected)throw new InvalidOperationException("Invalid benchmark duration accepted");
    }
    // In a share the results also tell how much work a check was.
    private static bool share;
    private const string Longitudinal="longitudinal-diagnostics";
    // All that the gate without arguments runs, by name.
    private static System.Collections.Generic.List<(string Name,Action Run)> Everything()
    {
        var all=new System.Collections.Generic.List<(string,Action)>();
        NodeBeamChecks.RunEach((name,check)=>{if(name!=nameof(LongitudinalPowertrainChecks))all.Add((name,check));});
        all.Add((Longitudinal,LongitudinalDiagnostics));
        foreach(var (name,run) in ResearchChecks())all.Add((name,run));
        return all;
    }
    // MACHINE/MACHINES/LANE/LANES. First the machines get equal work for their processors, since some checks keep several busy
    // at once; then the lanes of a machine, which run side by side, get equal time. Longest first, always to whoever has the least.
    // check-seconds.csv only balances: a check that is not in it is run all the same.
    private static int Shard(string text)
    {
        var part=Array.ConvertAll(text.Split('/'),x=>int.TryParse(x,out int n)?n:-1);
        if(part.Length!=4||part[1]<1||part[3]<1||part[0]<0||part[0]>=part[1]||part[2]<0||part[2]>=part[3])
        {Console.Error.WriteLine("Usage: --shard MACHINE/MACHINES/LANE/LANES, machine and lane from 0");return 2;}
        share=true;var all=Everything();var known=new System.Collections.Generic.Dictionary<string,(double Wall,double Work)>(StringComparer.Ordinal);
        foreach(string line in File.ReadAllLines("tools/ResearchHarness/check-seconds.csv"))
        {
            var cell=line.Split(',');if(cell.Length<2||!double.TryParse(cell[1],NumberStyles.Float,CultureInfo.InvariantCulture,out double wall))continue;
            known[cell[0]]=(wall,cell.Length>2&&double.TryParse(cell[2],NumberStyles.Float,CultureInfo.InvariantCulture,out double work)?work:wall);
        }
        (double Wall,double Work) Cost(string name)=>known.TryGetValue(name,out var c)?c:(10,10);
        var unique=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach(var item in all)if(!unique.Add(item.Name)){Console.Error.WriteLine("Two checks with one name: "+item.Name);return 2;}
        System.Collections.Generic.List<(string Name,Action Run)> Deal(System.Collections.Generic.List<(string Name,Action Run)> from,int count,int mine,Func<string,double> cost)
        {
            var order=new System.Collections.Generic.List<(string Name,Action Run)>(from);var load=new double[count];var got=new System.Collections.Generic.List<(string Name,Action Run)>();
            order.Sort((x,y)=>{int by=cost(y.Name).CompareTo(cost(x.Name));return by!=0?by:string.CompareOrdinal(x.Name,y.Name);});
            foreach(var item in order){int least=0;for(int i=1;i<count;i++)if(load[i]<load[least])least=i;load[least]+=cost(item.Name);if(least==mine)got.Add(item);}
            return got;
        }
        // A long check on a single processor holds up its machine as well, so it counts for at least what it blocks.
        var chosen=Deal(Deal(all,part[1],part[0],n=>Math.Max(Cost(n).Work,Cost(n).Wall)),part[3],part[2],n=>Cost(n).Wall);double about=0;foreach(var item in chosen)about+=Cost(item.Name).Wall;
        Directory.CreateDirectory("Logs/ResearchHarness");
        // For the last step, which makes sure that no check was left out.
        File.WriteAllLines("Logs/ResearchHarness/all-checks.txt",all.ConvertAll(x=>x.Name));
        Console.WriteLine(FormattableString.Invariant($"SHARE {text} | {chosen.Count} of {all.Count} checks, about {about:F0} s"));
        using(var results=new StreamWriter("Logs/ResearchHarness/shard-results.csv"))
        {
            results.WriteLine("fixture,status,duration_ms,processor_ms");
            foreach(var (name,run) in chosen)RecordCheck(results,name,run);
        }
        Console.WriteLine($"VECTOR LAB RESEARCH SHARE {text} | failures={failures}");
        return failures==0?0:1;
    }
    private static void LongitudinalDiagnostics()
    {
        // Diagnostic cases run before the assertion-driven suite so a
        // regression cannot prevent collection of later solver comparisons.
        using(var csv=new StreamWriter("Logs/ResearchHarness/longitudinal-summary.csv"))
        {
            csv.WriteLine("case,substeps,status,peak_ledger_relative,peak_raw_relative,min_gap_m,face_hits,face_loss_j,projection_j,material_j,drift_j,contact_j,crush_j,stage_sum_j,error,speed_m_s,frames,peak_penetration_m,peak_momentum_error_ns,broken_beams,energy_gate");
            foreach(string mode in new[]{"open","legacy","force","velocity","predictive"})
            foreach(int substeps in mode=="force"||mode=="predictive"?new[]{128,256,512,1024}:new[]{128,256})
                Check($"{mode}-{substeps}",()=>Diagnostic(csv,mode,substeps));
            foreach(int speed in new[]{6,8})
            foreach(string mode in new[]{"open","legacy","predictive"})
            foreach(int substeps in new[]{128,256})
                Check($"{mode}-{speed}mps-{substeps}",()=>Diagnostic(csv,mode,substeps,speed,speed==8?10:12));
        }
    }
    private static void RecordCheck(StreamWriter results,string name,Action action)
    {
        int before=failures;
        var self=System.Diagnostics.Process.GetCurrentProcess();var busy=self.TotalProcessorTime;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        Check(name,action);
        watch.Stop();self.Refresh();string work=share?FormattableString.Invariant($",{(self.TotalProcessorTime-busy).TotalMilliseconds:F0}"):"";
        results.WriteLine($"{name},{(failures==before?"PASS":"FAIL")},{watch.ElapsedMilliseconds}{work}");
        results.Flush();
    }
    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.WriteLine("VECTOR LAB .NET RESEARCH HARNESS (math shim; NOT Unity validation)");
        if(args.Length==1&&args[0]=="--spatial-assist-benchmark")
        {
            try{SpatialAssistComparison(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB ASSIST BENCHMARK FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-stability-benchmark")
        {
            try{SpatialStabilityComparison(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB STABILITY BENCHMARK FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-rsc-benchmark")
        {
            try{SpatialRscComparison(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB RSC BENCHMARK FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-assist-performance")
        {
            try{SpatialAssistPerformance(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB ASSIST PERFORMANCE FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-assist-endurance")
        {
            try{SpatialAssistEndurance(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB ASSIST ENDURANCE FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-endurance-drive")
        {
            try{SpatialEnduranceDriveChecks.Run(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB ENDURANCE DRIVE FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-low-speed-endurance")
        {
            try{SpatialLowSpeedEndurance(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB LOW SPEED ENDURANCE FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-drift-entry-tuning")
        {
            try{SpatialDriftEntryTuningChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB DRIFT ENTRY TUNING FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-drift-entry")
        {
            try{SpatialDriftEntryChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB DRIFT ENTRY FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-drift-feedback")
        {
            try{SpatialDriftFeedbackChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB DRIFT FEEDBACK FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-course-adaptive")
        {
            try{SpatialAdaptiveCourseChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB ADAPTIVE COURSE FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-course-driver")
        {
            try{SpatialCourseDriverChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB COURSE DRIVER FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-lsd-endurance")
        {
            try{SpatialLsdEnduranceChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB LSD ENDURANCE FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-adaptive-countersteer")
        {
            try{SpatialAdaptiveCountersteerChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB ADAPTIVE COUNTERSTEER FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-parking-recovery")
        {
            try{SpatialParkingRecoveryChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB PARKING RECOVERY FAIL | "+e);return 1;}
        }
        if(args.Length==1&&args[0]=="--spatial-mixed-grip")
        {
            try{SpatialMixedGripChecks(true);return 0;}
            catch(Exception e){Console.Error.WriteLine("VECTOR LAB MIXED GRIP FAIL | "+e);return 1;}
        }
        // One share of the whole gate, for several machines at once: --shard 3/16/0/3. Every share together is everything.
        if(args.Length==2&&args[0]=="--shard")return Shard(args[1]);
        // Local focused diagnostics are explicit and never replace the
        // no-argument full CI gate. Invalid invocations fail closed.
        if(args.Length>0)
        {
            var checks=new System.Collections.Generic.Dictionary<string,Action>(StringComparer.Ordinal);
            foreach(var (name,run) in ResearchChecks())checks.Add(name,run);
            if(args.Length==1&&args[0]=="--list-checks")
            {
                foreach(var name in checks.Keys)Console.WriteLine(name);
                return 0;
            }
            var selected=new System.Collections.Generic.List<string>();
            if(args.Length==1)
            {
                switch(args[0])
                {
                    case "--refined-workload-only": selected.Add("refined-workload");break;
                    case "--refined-roof-only": selected.Add("refined-roof-impact");break;
                    case "--refined-combined-roof-only": selected.Add("refined-combined-roof");break;
                }
            }
            else if(args[0]=="--check")
                for(int i=1;i<args.Length;i++)selected.Add(args[i]);
            var unique=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            if(selected.Count==0){Console.Error.WriteLine("Usage: ResearchHarness [--list-checks | --check NAME [NAME ...] | --spatial-assist-benchmark | --spatial-stability-benchmark | --spatial-rsc-benchmark | --spatial-assist-performance | --spatial-assist-endurance | --spatial-endurance-drive | --spatial-low-speed-endurance | --spatial-mixed-grip | --spatial-parking-recovery | --spatial-adaptive-countersteer | --spatial-lsd-endurance | --spatial-course-driver | --spatial-course-adaptive | --spatial-drift-feedback | --spatial-drift-entry | --spatial-drift-entry-tuning | --refined-workload-only | --refined-roof-only | --refined-combined-roof-only]");return 2;}
            foreach(string name in selected)
                if(!checks.ContainsKey(name)||!unique.Add(name))
                {Console.Error.WriteLine($"Unknown or duplicate research check: {name}");return 2;}
            Directory.CreateDirectory("Logs/ResearchHarness");
            // Several at once each set VECTOR_LAB_LANE, so that they do not write one file.
            Console.WriteLine("FOCUSED DIAGNOSTIC ONLY; full research suite not executed");
            using(var results=new StreamWriter("Logs/ResearchHarness/focused-fixture-results"+Environment.GetEnvironmentVariable("VECTOR_LAB_LANE")+".csv"))
            {
                results.WriteLine("fixture,status,duration_ms");
                foreach(string name in selected)RecordCheck(results,name,checks[name]);
            }
            Console.WriteLine($"VECTOR LAB FOCUSED DIAGNOSTIC | failures={failures}");
            return failures==0?0:1;
        }
        Directory.CreateDirectory("Logs/ResearchHarness");
        // Independent fixtures execute even if an earlier fixture fails.
        // Run all Unity research fixtures separately, even on failure.
        // Longitudinal is run once in strict mode below after diagnostics.
        using(var results=new StreamWriter("Logs/ResearchHarness/fixture-results.csv"))
        {
            results.WriteLine("fixture,status,duration_ms");
            NodeBeamChecks.RunEach((name,check)=>
            {
                if(name==nameof(LongitudinalPowertrainChecks))return;
                RecordCheck(results,name,check);
            });
        }
        LongitudinalDiagnostics();
        using(var results=new StreamWriter("Logs/ResearchHarness/research-fixture-results.csv"))
        {
            results.WriteLine("fixture,status,duration_ms");
            foreach(var (name,action) in ResearchChecks())
                RecordCheck(results,name,action);
        }
        Console.WriteLine($"VECTOR LAB RESEARCH HARNESS | failures={failures}");
        return failures==0?0:1;
    }
    // .NET shim baseline only. Wall-clock/allocation metrics are diagnostic;
    // no machine-dependent performance threshold is enforced by CI.
    // Density scaling of a synthetic deformable panel, not a full
    // refined vehicle or material-calibrated mesh. Local contact topology
    // deliberately stays bounded by the current 4096-spec research limit.
    // Compare mesh resolutions as physical diagnostics, not exact equality.
    // Identical original skeleton/powertrain IDs and obstacle clearance
    // make the common response measurements meaningful.
    // Prescribed small elastic deformations, independent of impact,
    // contact order, damping and mounts. Compare panel internal energy
    // at identical physical displacement fields on both grid resolutions.
    // Free vehicle plus a localized mobile striker. Compare open control,
    // original roof resolution, and matched optimized refined roof.
    // One-factor ablations against the full optimized 186-node model.
    // Compare only identical meshes and launches; timing across mesh
    // resolutions is diagnostic, not physical equivalence.
    private static void GroupedTravelGuards()
    {
        // Two query radii share one moving triangle vertex set. Exercise
        // certified, near-limit exact fallback, and rejected travel.
        NodeBeamSolver Make(bool grouped)
        {
            var nodes=new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(.3f,.3f,2),1,false,.4f),
                new NodeBeamSolver.NodeSpec(new Vector3(.3f,.3f,-2),1,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,1),
                new NodeBeamSolver.NodeSpec(Vector3.right,1),
                new NodeBeamSolver.NodeSpec(Vector3.up,1,true)};
            return new NodeBeamSolver(nodes,Array.Empty<NodeBeamSolver.BeamSpec>(),
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,2,3,4),new NodeFaceContact.Spec(1,2,3,4)},
                cacheFaceTravel:true,groupFaceTravel:grouped);
        }
        foreach(float speed in new[]{0f,2f,4.9f,5.1f})
        {
            var a=Make(false);var b=Make(true);
            bool Run(NodeBeamSolver s)
            {
                s.ApplyImpulse(2,Vector3.right*speed);
                try{s.Step(.01f,1,Vector3.zero);return true;}
                catch(InvalidOperationException e) when(e.Message.Contains("Face contact relative travel")){return false;}
            }
            bool passed=Run(a),groupPassed=Run(b);
            if(passed!=groupPassed||passed!=(speed<=4.9f))
                throw new InvalidOperationException("Grouped travel threshold mismatch");
            if(passed)
            {
                if(b.TravelGroupBoundsBuilds!=1||b.TravelGroupChecks!=2||
                    b.FaceTravelPairChecks+b.TravelGroupCertifiedPairs!=6||
                    b.TravelGroupCertifiedPairs!=(speed==4.9f?3:6))
                    throw new InvalidOperationException("Grouped travel certification or fallback coverage");
                for(int i=0;i<a.NodeCount;i++)
                {
                    var x=a.Position(i);var y=b.Position(i);var u=a.Velocity(i);var v=b.Velocity(i);
                    if(x.x!=y.x||x.y!=y.y||x.z!=y.z||u.x!=v.x||u.y!=v.y||u.z!=v.z)
                        throw new InvalidOperationException("Grouped travel state mismatch");
                }
            }
            b.Reset();
            if(b.TravelGroupChecks!=0||b.TravelGroupCertifiedPairs!=0||b.TravelGroupBoundsBuilds!=0)
                throw new InvalidOperationException("Grouped travel reset");
            b.Step(.01f,1,Vector3.zero);
            if(b.TravelGroupCertifiedPairs!=6)throw new InvalidOperationException("Grouped travel reset reuse");
        }
        Console.WriteLine("VECTOR LAB GROUPED TRAVEL PASS | shared vertices, distinct radii, near-limit fallback, rejection, reset");
    }

    private static void SharedPatchGuards(bool direct=false)
    {
        // Two triangles shared by three query nodes: the first is far,
        // second hits and moves vertices, third must see the new geometry.
        NodeBeamSolver Make(bool cache,bool degenerate=false)
        {
            var nodes=new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(.5f,.5f,2),2,false,.2f),
                new NodeBeamSolver.NodeSpec(new Vector3(.5f,.5f,.25f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(new Vector3(.5f,.5f,-.25f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,3),
                new NodeBeamSolver.NodeSpec(Vector3.right,3),
                new NodeBeamSolver.NodeSpec(Vector3.up,3),
                new NodeBeamSolver.NodeSpec(Vector3.right+Vector3.up,3)};
            var faces=new System.Collections.Generic.List<NodeFaceContact.Spec>();
            for(int i=0;i<3;i++)
            {
                faces.Add(new NodeFaceContact.Spec(i,3,4,5,patch:0));
                faces.Add(new NodeFaceContact.Spec(i,4,6,5,patch:0));
            }
            return new NodeBeamSolver(nodes,Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,
                surfaceContacts:faces.ToArray(),rejectDiscreteFaceBounds:true,cacheFaceBounds:true,cachePatchBounds:cache,directPatchValidation:cache&&direct);
        }
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        var a=Make(false);var b=Make(true);
        foreach(var s in new[]{a,b})
        {s.ApplyImpulse(1,Vector3.back*6);s.ApplyImpulse(2,Vector3.forward*5);}
        for(int frame=0;frame<12;frame++)
        {
            a.Step(1f/120,32,Vector3.zero);b.Step(1f/120,32,Vector3.zero);
            for(int i=0;i<a.NodeCount;i++)
                if(!Same(a.Position(i),b.Position(i))||!Same(a.Velocity(i),b.Velocity(i)))
                    throw new InvalidOperationException("Shared patch state mismatch");
            if(a.DiscreteFaceGeometryQueries!=b.DiscreteFaceGeometryQueries||
                a.DiscreteFaceBoundsRejected!=b.DiscreteFaceBoundsRejected||
                a.ContactProjectionEnergy!=b.ContactProjectionEnergy||a.FaceContactKineticLoss!=b.FaceContactKineticLoss)
                throw new InvalidOperationException("Shared patch ledger mismatch");
            for(int i=0;i<a.FaceContactCount;i++)
                if(a.FaceImpulseCount(i)!=b.FaceImpulseCount(i)||!Same(a.FaceQueryImpulse(i),b.FaceQueryImpulse(i)))
                    throw new InvalidOperationException("Shared patch attribution");
        }
        if(b.UniquePatchBounds!=1||b.PatchBoundsRejectedGroups<=0||b.PatchBoundsReuses<=0||
            b.PatchBoundsInvalidations<=0||b.PatchBoundsValidationFaces<=0||
            b.FaceBoundsBuilds+b.FaceBoundsReuses+b.PatchBoundsRejectedFaces!=12*32*4*6)
            throw new InvalidOperationException("Shared patch coverage");
        if(b.PatchDirectValidationFaces!=(direct?b.PatchBoundsValidationFaces:0))throw new InvalidOperationException("Direct patch validation coverage");
        Console.WriteLine($"VECTOR LAB SHARED PATCH PASS | direct {direct} groups {b.PatchBoundsRejectedGroups} faces {b.PatchBoundsRejectedFaces} validated {b.PatchBoundsValidationFaces} invalidations {b.PatchBoundsInvalidations}");
        b.Reset();
        if(b.PatchBoundsBuilds!=0||b.PatchBoundsReuses!=0||b.PatchBoundsRejectedFaces!=0||b.PatchBoundsValidationFaces!=0)
            throw new InvalidOperationException("Shared patch reset");
        b.Step(1f/120,1,Vector3.zero);
        if(b.PatchBoundsRejectedGroups==0)throw new InvalidOperationException("Shared patch reset usability");
        // Force a triangle to collapse on a single allowed drift while the
        // query is far away. Both paths must still reject degenerate geometry.
        foreach(bool cache in new[]{false,true})
        {
            var nodes=new[]{new NodeBeamSolver.NodeSpec(new Vector3(0,0,2),1,false,.8f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,1,true),
                new NodeBeamSolver.NodeSpec(Vector3.right*.1f,1),
                new NodeBeamSolver.NodeSpec(Vector3.up*.1f,1,true),
                new NodeBeamSolver.NodeSpec(Vector3.right*.1f+Vector3.up*.1f,1,true)};
            var s=new NodeBeamSolver(nodes,Array.Empty<NodeBeamSolver.BeamSpec>(),
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3,patch:0),new NodeFaceContact.Spec(0,2,4,3,patch:0)},
                rejectDiscreteFaceBounds:true,cacheFaceBounds:true,cachePatchBounds:cache,directPatchValidation:cache&&direct);
            s.ApplyImpulse(2,Vector3.left*.1f);
            bool rejected=false;
            try{s.Step(1,1,Vector3.zero);}catch(InvalidOperationException e)
            {rejected=e.Message.Contains("Degenerate triangle");}
            if(!rejected)throw new InvalidOperationException("Far degenerate patch accepted");
        }
    }

    private static void ParallelAxialGeometry()
    {
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        var model=new RefinedFrontChassis(refineCabinSkin:true);
        using var csv=new StreamWriter("Logs/ResearchHarness/parallel-axial.csv");
        csv.WriteLine("workers,speed_m_s,frames,substeps,ms_per_frame,caller_allocated_bytes,batches,fractures,ledger_relative,max_projection_difference_j");
        foreach(float speed in new[]{3f,6f})
        {
            const int frames=24,substeps=256;
            var reference=model.CreateSolver(frontalWall:true,optimized:true);
            void Launch(NodeBeamSolver s)
            {
                for(int i=0;i<model.NodeCount;i++)s.ApplyImpulse(i,Vector3.forward*(speed*model.Node(i).Mass));
            }
            Launch(reference);
            var pos=new Vector3[frames,model.NodeCount];var vel=new Vector3[frames,model.NodeCount];
            var rest=new float[frames,model.BeamCount];var broken=new bool[frames,model.BeamCount];
            var energy=new double[frames];var projection=new double[frames];
            for(int frame=0;frame<frames;frame++)
            {
                reference.Step(1f/120,substeps,Vector3.zero);
                for(int i=0;i<model.NodeCount;i++){pos[frame,i]=reference.Position(i);vel[frame,i]=reference.Velocity(i);}
                for(int i=0;i<model.BeamCount;i++){rest[frame,i]=reference.RestLength(i);broken[frame,i]=reference.IsBroken(i);}
                energy[frame]=reference.EnergyBalanceResidual();projection[frame]=reference.ContactProjectionEnergy;
            }
            foreach(int workers in new[]{1,2,4})
            {
                var s=model.CreateSolver(frontalWall:true,optimized:true,axialGeometryWorkers:workers);
                Launch(s);
                for(int frame=0;frame<frames;frame++)s.Step(1f/120,substeps,Vector3.zero);
                s.Reset();
                if(s.AxialGeometryBatches!=0)throw new InvalidOperationException("Axial batch reset");
                Launch(s);
                long ticks=0,allocated=0;double peak=0,diff=0;
                for(int frame=0;frame<frames;frame++)
                {
                    long before=GC.GetAllocatedBytesForCurrentThread(),start=System.Diagnostics.Stopwatch.GetTimestamp();
                    s.Step(1f/120,substeps,Vector3.zero);
                    ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
                    for(int i=0;i<model.NodeCount;i++)
                        if(!Same(s.Position(i),pos[frame,i])||!Same(s.Velocity(i),vel[frame,i]))
                            throw new InvalidOperationException("Parallel axial state mismatch");
                    for(int i=0;i<model.BeamCount;i++)
                        if(s.RestLength(i)!=rest[frame,i]||s.IsBroken(i)!=broken[frame,i])
                            throw new InvalidOperationException("Parallel axial material state mismatch");
                    double e=s.EnergyBalanceResidual();
                    peak=Math.Max(peak,Math.Abs(e)/s.AppliedImpulseWork);
                    diff=Math.Max(diff,Math.Abs(s.ContactProjectionEnergy-projection[frame]));
                    if(e!=energy[frame]||diff!=0)throw new InvalidOperationException("Parallel axial energy mismatch");
                }
                int fractures=0;
                for(int i=0;i<model.BeamCount;i++)
                {
                    var a=reference.Failure(i);var b=s.Failure(i);
                    if(a.Cause!=b.Cause||a.Time!=b.Time||a.Strain!=b.Strain||a.AxialForce!=b.AxialForce||a.EnergyLoss!=b.EnergyLoss)
                        throw new InvalidOperationException("Parallel axial fracture ledger mismatch");
                    if(s.IsBroken(i))fractures++;
                }
                if(s.AxialGeometryBatches!=(workers==1?0:frames*substeps)||s.AxialDampingLoss!=reference.AxialDampingLoss||
                    s.AxialPlasticLoss!=reference.AxialPlasticLoss||s.ContactImpulseCount!=reference.ContactImpulseCount||
                    s.FaceContactImpulseCount!=reference.FaceContactImpulseCount)
                    throw new InvalidOperationException("Parallel axial accounting");
                for(int i=0;i<s.FaceContactCount;i++)
                    if(s.FaceImpulseCount(i)!=reference.FaceImpulseCount(i)||s.FaceImpulseMagnitude(i)!=reference.FaceImpulseMagnitude(i))
                        throw new InvalidOperationException("Parallel axial face attribution");
                double ms=ticks*1000.0/System.Diagnostics.Stopwatch.Frequency/frames;
                csv.WriteLine(FormattableString.Invariant($"{workers},{speed},{frames},{substeps},{ms:R},{allocated},{s.AxialGeometryBatches},{fractures},{peak:R},{diff:R}"));
                Console.WriteLine(FormattableString.Invariant($"VECTOR LAB PARALLEL AXIAL | workers {workers} speed {speed} | frame {ms:F3} ms caller alloc {allocated} batches {s.AxialGeometryBatches} fractures {fractures} ledger {peak:P3} diff {diff:R} J"));
                csv.Flush();
            }
        }
        foreach(int invalid in new[]{0,9})
        {
            bool rejected=false;
            try{model.CreateSolver(axialGeometryWorkers:invalid);}catch(ArgumentOutOfRangeException){rejected=true;}
            if(!rejected)throw new InvalidOperationException("Axial worker validation");
        }
    }

    // Different substep counts intentionally have different trajectories.
    // Candidate thresholds are research screening criteria, not calibration.
    private static void RefinedSubstepEnvelope(bool independent=false,bool staticBounds=false,bool bendReuse=false)
    {
        var m=new RefinedFrontChassis(refineCabinSkin:true);
        string prefix="Logs/ResearchHarness/refined-"+(independent?"independent-":"")+(bendReuse?"bend-reuse-":staticBounds?"static-bounds-":"")+"substep-";
        string label=(independent?"independent":"baseline")+(bendReuse?"-bend-reuse":staticBounds?"-static-bounds":"");
        var preset=bendReuse?RefinedFrontChassis.SolverPreset.FastResearchBendReuse:staticBounds?RefinedFrontChassis.SolverPreset.FastResearchStaticBounds:RefinedFrontChassis.SolverPreset.FastResearch;
        using var csv=new StreamWriter(prefix+"envelope.csv");
        csv.WriteLine("scenario,substeps,frames_completed,status,mean_step_ms,p95_step_ms,peak_ledger,peak_raw,peak_momentum_error_ns,peak_penetration_m,max_position_delta_m,max_velocity_delta_m_s,crush_work_j,peak_compression_m,impulse_ns,peak_roof_dent_m,broken_beams,fracture_mismatches,box_hits,opposing_side_impulse_ns,coverage_pass,error");
        using var trace=new StreamWriter(prefix+"response-trace.csv");
        trace.WriteLine("scenario,substeps,frame,nominal_time_s,peak_node,peak_node_mass_kg,max_position_delta_m,max_velocity_delta_m_s,rms_velocity_delta_m_s,max_interval_average_velocity_delta_m_s,reference_peak_node_vx,reference_peak_node_vy,reference_peak_node_vz,candidate_peak_node_vx,candidate_peak_node_vy,candidate_peak_node_vz,reference_contact_impulses,candidate_contact_impulses,reference_face_impulses,candidate_face_impulses,reference_external_impulse_ns,candidate_external_impulse_ns");
        using var phase=new StreamWriter(prefix+"impulse-window.csv");
        phase.WriteLine("scenario,substeps,node,tick,nominal_time_s,reference_vx,reference_vy,reference_vz,candidate_vx,candidate_vy,candidate_vz,position_delta_m,velocity_delta_m_s,reference_velocity_jump_m_s,candidate_velocity_jump_m_s,reference_node_static_impulse_ns,candidate_node_static_impulse_ns,reference_node_constraint_impulse_ns,candidate_node_constraint_impulse_ns,reference_node_face_hits,candidate_node_face_hits,reference_external_impulse_ns,candidate_external_impulse_ns,reference_face_hits,candidate_face_hits,max_all_node_velocity_delta_m_s,max_all_node_position_delta_m,all_nodes_above_velocity_limit");
        using var transient=new StreamWriter(prefix+"transient-screen.csv");
        transient.WriteLine("scenario,substeps,strict_status,non_velocity_response_pass,full_run_samples,above_limit_samples,longest_above_limit_run,peak_position_delta_m,final_velocity_delta_m_s,max_interval_average_velocity_delta_m_s,exploratory_transient_eligible");
        // New preset repeats the reference and the previously eligible minimum; old sweeps remain unchanged.
        int[] resolutions=staticBounds?new[]{512,92}:independent?new[]{512,128,96,92}:new[]{512,256,128,112,96,92,64,32};
        int totalCases=independent?6:3;
        var invalidControls=new System.Collections.Generic.List<string>();
        var candidates=new System.Collections.Generic.Dictionary<int,(int Passed,int Completed,double WorstMean,double WorstP95)>();
        foreach(int n in resolutions)candidates.Add(n,(0,0,0,0));
        foreach(float speed in independent?new[]{2.5f,3.5f}:new[]{3f})
        foreach(string scenario in independent?new[]{"front","right","roof"}:new[]{"front","left","roof"})
        {
            string caseName=independent?FormattableString.Invariant($"{scenario}-{speed:R}mps"):scenario;
            bool roof=scenario=="roof";
            bool side=scenario=="left"||scenario=="right";
            float sideSign=scenario=="right"?1f:-1f;
            int frames=roof?30:24;
            int count=m.NodeCount+(roof?1:0);
            var referencePos=new Vector3[frames,count];var referenceVel=new Vector3[frames,count];
            var candidatePos=new Vector3[frames,count];var candidateVel=new Vector3[frames,count];
            var referenceBroken=new bool[m.BeamCount];
            var referenceContact=new long[frames];var referenceFace=new long[frames];
            var referenceImpulse=new Vector3[frames];
            var referenceStart=new Vector3[count];
            double refWork=0,refCompression=0,refImpulse=0,refDent=0;
            foreach(int substeps in resolutions)
            {
                var s=m.CreateSolverForPreset(preset,
                    frontalWall:scenario=="front",sideObstacle:scenario=="left"?-1:scenario=="right"?1:0,roofStriker:roof);
                void Launch()
                {
                    if(roof)s.ApplyImpulse(m.NodeCount,Vector3.down*(speed*PanelCoupon.StrikerMass));
                    else for(int i=0;i<m.NodeCount;i++)
                        s.ApplyImpulse(i,(scenario=="front"?Vector3.forward:scenario=="right"?Vector3.right:Vector3.left)*(speed*m.Node(i).Mass));
                }
                double Dent()
                {
                    int Id(int x,int y)=>m.PanelNode(MultiPanelChassis.Panel.Roof,x,y);
                    var center=s.Position(Id(2,2));
                    Vector3 u=s.Position(Id(4,0))-s.Position(Id(0,0))+s.Position(Id(4,4))-s.Position(Id(0,4));
                    Vector3 v=s.Position(Id(0,4))-s.Position(Id(0,0))+s.Position(Id(4,4))-s.Position(Id(4,0));
                    Vector3 rim=Vector3.zero;int n=0;
                    for(int y=0;y<5;y++)for(int x=0;x<5;x++)
                        if(x==0||y==0||x==4||y==4){rim+=s.Position(Id(x,y));n++;}
                    return Vector3.Dot(rim/n-center,Vector3.Cross(v,u).normalized);
                }
                double ledger=0,raw=0,momentum=0,penetration=0,position=0,velocity=0,compression=0,dent=0;
                double work=0,impulse=0,mean=0,p95=0;int broken=0,mismatches=0,completed=0;
                var times=new double[frames];string status="PASS",error="";
                bool nonVelocityResponsePass=false,coverage=false;
                long boxHits=0;double opposingSideImpulse=0;
                int peakFrame=0,peakNode=-1,overLimitFrames=0;
                double maxAverageVelocity=0,finalVelocity=0,secondFrameVelocity=0;
                var previous=new Vector3[count];
                long lastContact=0,lastFace=0;Vector3 lastImpulse=Vector3.zero;
                try
                {
                    Launch();s.Step(1f/120,substeps,Vector3.zero);s.Reset();Launch();
                    double initial=s.AppliedImpulseWork;Vector3 p0=s.Momentum();
                    for(int i=0;i<count;i++)
                    {previous[i]=s.Position(i);if(substeps==512)referenceStart[i]=previous[i];}
                    for(int frame=0;frame<frames;frame++)
                    {
                        long t=System.Diagnostics.Stopwatch.GetTimestamp();
                        s.Step(1f/120,substeps,Vector3.zero);
                        times[frame]=(System.Diagnostics.Stopwatch.GetTimestamp()-t)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                        completed++;
                        double e=s.EnergyBalanceResidual();
                        ledger=Math.Max(ledger,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(e+s.ContactProjectionEnergy)/initial);
                        momentum=Math.Max(momentum,(s.Momentum()-p0-s.ExternalContactImpulse).magnitude);
                        penetration=Math.Max(penetration,s.MaximumContactPenetration());
                        for(int i=0;i<s.CrushCount;i++)compression=Math.Max(compression,s.CrushCompression(i));
                        if(roof)dent=Math.Max(dent,Dent());
                        double framePosition=0,frameVelocity=0,frameAverage=0,velocitySq=0;
                        int frameNode=0;
                        for(int i=0;i<count;i++)
                        {
                            var x=s.Position(i);var v=s.Velocity(i);
                            if(substeps==128||substeps==256){candidatePos[frame,i]=x;candidateVel[frame,i]=v;}
                            if(substeps==512){referencePos[frame,i]=x;referenceVel[frame,i]=v;}
                            else
                            {
                                framePosition=Math.Max(framePosition,(x-referencePos[frame,i]).magnitude);
                                double dv=(v-referenceVel[frame,i]).magnitude;
                                velocitySq+=dv*dv;
                                if(dv>frameVelocity){frameVelocity=dv;frameNode=i;}
                                var refPrev=frame==0?referenceStart[i]:referencePos[frame-1,i];
                                frameAverage=Math.Max(frameAverage,((x-previous[i])-(referencePos[frame,i]-refPrev)).magnitude*120);
                            }
                            previous[i]=x;
                        }
                        long contact=s.ContactImpulseCount-lastContact,face=s.FaceContactImpulseCount-lastFace;
                        Vector3 intervalImpulse=s.ExternalContactImpulse-lastImpulse;
                        lastContact=s.ContactImpulseCount;lastFace=s.FaceContactImpulseCount;lastImpulse=s.ExternalContactImpulse;
                        if(substeps==512)
                        {referenceContact[frame]=contact;referenceFace[frame]=face;referenceImpulse[frame]=intervalImpulse;}
                        else
                        {
                            position=Math.Max(position,framePosition);
                            if(frameVelocity>velocity)
                            {secondFrameVelocity=velocity;velocity=frameVelocity;peakFrame=frame+1;peakNode=frameNode;}
                            else secondFrameVelocity=Math.Max(secondFrameVelocity,frameVelocity);
                            if(frameVelocity>.25)overLimitFrames++;
                            maxAverageVelocity=Math.Max(maxAverageVelocity,frameAverage);finalVelocity=frameVelocity;
                            var rv=referenceVel[frame,frameNode];var cv=s.Velocity(frameNode);
                            float mass=frameNode==m.NodeCount?PanelCoupon.StrikerMass:m.Node(frameNode).Mass;
                            trace.WriteLine(FormattableString.Invariant($"{caseName},{substeps},{frame+1},{(frame+1)/120.0:R},{frameNode},{mass:R},{framePosition:R},{frameVelocity:R},{Math.Sqrt(velocitySq/count):R},{frameAverage:R},{rv.x:R},{rv.y:R},{rv.z:R},{cv.x:R},{cv.y:R},{cv.z:R},{referenceContact[frame]},{contact},{referenceFace[frame]},{face},{referenceImpulse[frame].magnitude:R},{intervalImpulse.magnitude:R}"));
                        }
                    }
                    work=s.CrushAbsorbedWork();
                    impulse=roof?Math.Abs((s.Velocity(m.NodeCount).y+speed)*PanelCoupon.StrikerMass):s.ExternalContactImpulse.magnitude;
                    for(int i=0;i<s.BeamCount;i++)
                    {
                        bool failed=s.IsBroken(i);if(failed)broken++;
                        if(substeps==512)referenceBroken[i]=failed;
                        else if(failed!=referenceBroken[i])mismatches++;
                    }
                    if(substeps==512){refWork=work;refCompression=compression;refImpulse=impulse;refDent=dent;}
                    bool Near(double x,double y,double floor)=>Math.Abs(x-y)<=Math.Max(floor,.05*Math.Abs(y));
                    bool finite=double.IsFinite(ledger)&&double.IsFinite(raw)&&double.IsFinite(momentum)&&double.IsFinite(penetration)&&
                        double.IsFinite(position)&&double.IsFinite(velocity)&&double.IsFinite(work)&&double.IsFinite(impulse)&&
                        double.IsFinite(compression)&&double.IsFinite(dent);
                    boxHits=s.BoxContactImpulseCount;
                    opposingSideImpulse=side?-sideSign*s.ExternalContactImpulse.x:0;
                    // Front crush work is a longitudinal engagement proxy,
                    // not a necessary consequence of a low-speed side impact.
                    // For new independent side cases require actual box hits
                    // and opposing lateral impulse instead. Preserve baseline.
                    coverage=impulse>1&&(roof?dent>.0001:
                        independent&&side?boxHits>0&&opposingSideImpulse>1:work>100);
                    if(!finite||ledger>=.05||raw>=.05||momentum>=(roof?1:3)||penetration>=.002)
                        status="NUMERICAL_LIMIT";
                    else if(!coverage)status="COVERAGE_LIMIT";
                    else
                    {
                        nonVelocityResponsePass=position<=.01&&mismatches==0&&
                            Near(work,refWork,1)&&Near(compression,refCompression,.002)&&
                            Near(impulse,refImpulse,1)&&Near(dent,refDent,.002);
                        if(substeps!=512&&(!nonVelocityResponsePass||velocity>.25))
                            status="RESPONSE_LIMIT";
                    }
                }
                catch(ArgumentException ex) when(ex.Message.Contains("Substep too large"))
                {status="STIFFNESS_GUARD";error=ex.Message;}
                catch(InvalidOperationException ex) when(ex.Message.Contains("relative travel exceeds")||
                    ex.Message.Contains("travel exceeds")||ex.Message.Contains("collapsed")||ex.Message.Contains("Non-finite")||
                    ex.Message.Contains("Nonfinite")||ex.Message.Contains("Degenerate triangle")||ex.Message.Contains("Ambiguous closest"))
                {status="SOLVER_GUARD";error=ex.Message;}
                if(completed>0)
                {
                    double sum=0;for(int i=0;i<completed;i++)sum+=times[i];mean=sum/completed;
                    Array.Sort(times,0,completed);p95=times[(int)Math.Ceiling(.95*completed)-1];
                }
                // Escape CSV fields independently of numeric formatting.
                string quote=((char)34).ToString();
                string escapedError=quote+error.Replace(quote,quote+quote)+quote;
                csv.WriteLine(FormattableString.Invariant($"{caseName},{substeps},{completed},{status},{mean:R},{p95:R},{ledger:R},{raw:R},{momentum:R},{penetration:R},{position:R},{velocity:R},{work:R},{compression:R},{impulse:R},{dent:R},{broken},{mismatches},{boxHits},{opposingSideImpulse:R},{coverage},{escapedError}"));
                csv.Flush();
                Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SUBSTEP ENVELOPE | {label} {caseName} {substeps} | {status} {completed}/{frames} | mean {mean:F3} p95 {p95:F3} ms | ledger {ledger:P3} raw {raw:P3} | pos {position:F6} m vel {velocity:F6} m/s | work {work:F3} J impulse {impulse:F3} Ns dent {dent:F6} m | momentum {momentum:F6} Ns pen {penetration:F6} m box hits {boxHits} opposing {opposingSideImpulse:F3} Ns coverage {coverage}"));
                trace.Flush();
                if(substeps!=512&&completed>0)
                    Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SUBSTEP RESPONSE | {caseName} {substeps} | peak frame {peakFrame} node {peakNode} velocity {velocity:F6} m/s | second frame {secondFrameVelocity:F6} final {finalVelocity:F6} over limit frames {overLimitFrames}/{completed} | max interval average {maxAverageVelocity:F6} m/s"));
                if((substeps==128||substeps==256)&&completed==frames&&peakNode>=0&&velocity>.25)
                {
                    var replay=ReplaySubstepImpulseWindow(phase,m,scenario,caseName,speed,substeps,peakFrame,peakNode,frames,
                        referencePos,referenceVel,candidatePos,candidateVel);
                    // Separate exploratory screen, NOT a replacement for the
                    // strict maximum-velocity requirement or runtime selection.
                    // At most two sampled excursions in the entire trajectory,
                    // isolated, bounded displacement, settled final response.
                    bool eligible=nonVelocityResponsePass&&status=="RESPONSE_LIMIT"&&
                        replay.Above<=2&&replay.Longest<=1&&replay.Position<=.01&&
                        replay.Final<=.25&&maxAverageVelocity<=.25;
                    transient.WriteLine(FormattableString.Invariant($"{caseName},{substeps},{status},{nonVelocityResponsePass},{frames*128},{replay.Above},{replay.Longest},{replay.Position:R},{replay.Final:R},{maxAverageVelocity:R},{eligible}"));
                    transient.Flush();
                    Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SUBSTEP TRANSIENT SCREEN | {caseName} {substeps} | nonvelocity {nonVelocityResponsePass} | full samples {frames*128} above {replay.Above} longest {replay.Longest} | eligible {eligible} | exploratory only"));
                }
                var tally=candidates[substeps];
                if(status=="PASS")tally.Passed++;
                if(completed==frames)tally.Completed++;
                tally.WorstMean=Math.Max(tally.WorstMean,mean);
                tally.WorstP95=Math.Max(tally.WorstP95,p95);
                candidates[substeps]=tally;
                // The high-resolution control must remain valid. Lower
                // resolutions are classified, not promoted or silently clamped.
                if(substeps==512&&status!="PASS")
                {
                    // Fail closed for this scenario; do not compare to an
                    // invalid reference, but retain independent case evidence.
                    invalidControls.Add($"{caseName} {status} {error}");
                    Console.WriteLine($"VECTOR LAB SUBSTEP INVALID CONTROL | {caseName} {status} | remaining resolutions not evaluated");
                    break;
                }
            }
        }
        // Only candidates that pass every scenario can be recommended.
        // Timings are diagnostic, never a machine-dependent CI gate.
        using var summary=new StreamWriter(prefix+"selection.csv");
        summary.WriteLine("substeps,scenarios_passed,scenarios_completed,worst_mean_ms,worst_p95_ms,accuracy_eligible,within_120hz_step_budget");
        int lowestPassing=0,budgetCandidate=0;
        foreach(int n in resolutions)
        {
            var result=candidates[n];
            bool eligible=result.Passed==totalCases&&result.Completed==totalCases;
            bool budget=eligible&&result.WorstP95<=1000.0/120;
            if(eligible)lowestPassing=n;
            if(budget)budgetCandidate=n;
            summary.WriteLine(FormattableString.Invariant($"{n},{result.Passed},{result.Completed},{result.WorstMean:R},{result.WorstP95:R},{eligible},{budget}"));
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SUBSTEP SELECTION | {label} {n} | passed {result.Passed}/{totalCases} complete {result.Completed}/{totalCases} | worst mean {result.WorstMean:F3} p95 {result.WorstP95:F3} ms | eligible {eligible} budget {budget}"));
        }
        Console.WriteLine($"VECTOR LAB SUBSTEP CANDIDATE | {label} lowest passing {lowestPassing} | lowest passing within 120Hz p95 budget {budgetCandidate} | 0 means none; diagnostic only");
        if(invalidControls.Count>0)throw new InvalidOperationException("Substep envelope controls failed: "+string.Join("; ",invalidControls));
        if(staticBounds&&(candidates[92].Passed!=totalCases||candidates[92].Completed!=totalCases))
            throw new InvalidOperationException("Previously eligible 92-substep response regressed with static bounds preset.");
    }

    // Splitting a Step into power-of-two groups preserves the actual h.
    // Assert exact replay at every original frame boundary; do not retime
    // or interpolate the actual solver state to explain a velocity spike.
    private static (int Above,int Longest,double Position,double Final) ReplaySubstepImpulseWindow(StreamWriter csv,RefinedFrontChassis m,string scenario,string caseName,float speed,
        int substeps,int peakFrame,int node,int frames,Vector3[,] referencePos,Vector3[,] referenceVel,
        Vector3[,] candidatePos,Vector3[,] candidateVel)
    {
        const int ticksPerFrame=128;
        float dt=1f/120;
        bool roof=scenario=="roof";
        NodeBeamSolver Make()
        {
            var s=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearch,
                frontalWall:scenario=="front",sideObstacle:scenario=="left"?-1:scenario=="right"?1:0,roofStriker:roof);
            if(roof)s.ApplyImpulse(m.NodeCount,Vector3.down*(speed*PanelCoupon.StrikerMass));
            else for(int i=0;i<m.NodeCount;i++)
                s.ApplyImpulse(i,(scenario=="front"?Vector3.forward:scenario=="right"?Vector3.right:Vector3.left)*(speed*m.Node(i).Mass));
            return s;
        }
        var a=Make();var b=Make();
        bool Same(Vector3 x,Vector3 y)=>x.x==y.x&&x.y==y.y&&x.z==y.z;
        void CheckBoundary(int frame)
        {
            for(int i=0;i<a.NodeCount;i++)
                if(!Same(a.Position(i),referencePos[frame,i])||!Same(a.Velocity(i),referenceVel[frame,i])||
                   !Same(b.Position(i),candidatePos[frame,i])||!Same(b.Velocity(i),candidateVel[frame,i]))
                    throw new InvalidOperationException($"Impulse window replay changed frame {frame+1} node {i}");
        }
        int begin=Math.Max(0,peakFrame-2),end=Math.Min(frames,peakFrame+1);
        double peak=0,after=0,allPeak=0,allPosition=0,allAfter=0;
        double fullPeak=0,fullPosition=0,fullFinal=0;
        int peakTick=0,largeTicks=0,allLargeTicks=0,mostNodes=0,firstLarge=0,lastLarge=0;
        int fullAbove=0,consecutive=0,longest=0,outside=0;
        for(int frame=0;frame<frames;frame++)
        {
            for(int tick=1;tick<=ticksPerFrame;tick++)
            {
                var av=a.Velocity(node);var bv=b.Velocity(node);
                var ast=a.NodeStaticImpulse(node);var bst=b.NodeStaticImpulse(node);
                var ac=a.NodeConstraintImpulse(node);var bc=b.NodeConstraintImpulse(node);
                var ae=a.ExternalContactImpulse;var be=b.ExternalContactImpulse;
                long an=a.NodeFaceImpulseCount(node),bn=b.NodeFaceImpulseCount(node);
                long af=a.FaceContactImpulseCount,bf=b.FaceContactImpulseCount;
                a.Step(dt/ticksPerFrame,4,Vector3.zero);b.Step(dt/ticksPerFrame,substeps/ticksPerFrame,Vector3.zero);
                var va=a.Velocity(node);var vb=b.Velocity(node);
                double dv=(va-vb).magnitude;
                int index=frame*ticksPerFrame+tick;
                bool inWindow=frame>=begin&&frame<end;
                if(inWindow)
                {
                    if(dv>peak){peak=dv;peakTick=index;}
                    if(dv>.25)largeTicks++;
                    after=dv;
                }
                double tickVelocity=0,tickPosition=0;int affected=0;
                for(int i=0;i<a.NodeCount;i++)
                {
                    double v=(a.Velocity(i)-b.Velocity(i)).magnitude;
                    double x=(a.Position(i)-b.Position(i)).magnitude;
                    if(!double.IsFinite(v)||!double.IsFinite(x))
                        throw new InvalidOperationException("Nonfinite impulse replay sample");
                    tickVelocity=Math.Max(tickVelocity,v);tickPosition=Math.Max(tickPosition,x);
                    if(v>.25)affected++;
                }
                fullPeak=Math.Max(fullPeak,tickVelocity);fullPosition=Math.Max(fullPosition,tickPosition);fullFinal=tickVelocity;
                if(affected>0)
                {
                    fullAbove++;consecutive++;longest=Math.Max(longest,consecutive);
                    if(!inWindow)outside++;
                }
                else consecutive=0;
                if(inWindow)
                {
                    allPeak=Math.Max(allPeak,tickVelocity);allPosition=Math.Max(allPosition,tickPosition);
                    mostNodes=Math.Max(mostNodes,affected);allAfter=tickVelocity;
                    if(affected>0){allLargeTicks++;if(firstLarge==0)firstLarge=index;lastLarge=index;}
                }
                // Preserve detailed window data and expose any unexpected
                // out-of-window excursion, without bloating the CSV.
                if(inWindow||affected>0)csv.WriteLine(FormattableString.Invariant($"{caseName},{substeps},{node},{index},{index/(120.0*ticksPerFrame):R},{va.x:R},{va.y:R},{va.z:R},{vb.x:R},{vb.y:R},{vb.z:R},{(a.Position(node)-b.Position(node)).magnitude:R},{dv:R},{(va-av).magnitude:R},{(vb-bv).magnitude:R},{(a.NodeStaticImpulse(node)-ast).magnitude:R},{(b.NodeStaticImpulse(node)-bst).magnitude:R},{(a.NodeConstraintImpulse(node)-ac).magnitude:R},{(b.NodeConstraintImpulse(node)-bc).magnitude:R},{a.NodeFaceImpulseCount(node)-an},{b.NodeFaceImpulseCount(node)-bn},{(a.ExternalContactImpulse-ae).magnitude:R},{(b.ExternalContactImpulse-be).magnitude:R},{a.FaceContactImpulseCount-af},{b.FaceContactImpulseCount-bf},{tickVelocity:R},{tickPosition:R},{affected}"));
            }
            CheckBoundary(frame);
        }
        csv.Flush();
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SUBSTEP IMPULSE WINDOW | {caseName} {substeps} node {node} frames {begin+1}-{end} | peak {peak:F6} m/s tick {peakTick} over limit {largeTicks}/{(end-begin)*ticksPerFrame} final {after:F6} m/s | exact replay"));
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SUBSTEP ALL NODE WINDOW | {caseName} {substeps} | peak {allPeak:F6} m/s pos {allPosition:F6} m | ticks above limit {allLargeTicks}/{(end-begin)*ticksPerFrame} first {firstLarge} last {lastLarge} most nodes {mostNodes} | final {allAfter:F6} m/s"));
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SUBSTEP FULL REPLAY | {caseName} {substeps} | samples {frames*ticksPerFrame} above {fullAbove} longest {longest} outside {outside} | peak {fullPeak:F6} m/s pos {fullPosition:F6} m final {fullFinal:F6} m/s | exact replay"));
        return (fullAbove,longest,fullPosition,fullFinal);
    }

    private static void StaticBoxBoundsGuards()
    {
        var box=new StaticBoxContact(Vector3.zero,new Vector3(1,1,1));
        const float radius=.25f;
        Vector3 v=Vector3.right;
        foreach(var p in new[]{new Vector3(-.251f,.5f,.5f),new Vector3(1.251f,.5f,.5f),
            new Vector3(.5f,-.251f,.5f),new Vector3(.5f,1.251f,.5f),
            new Vector3(.5f,.5f,-.251f),new Vector3(.5f,.5f,1.251f)})
        {
            if(!box.RejectSeparated(p,v,1,radius,true,p)||box.Clearance(p,radius)<=0)
                throw new InvalidOperationException("Separated box not certified");
        }
        foreach(var p in new[]{new Vector3(-.25f,.5f,.5f),new Vector3(-.249f,.5f,.5f),
            new Vector3(-.2f,-.2f,.5f),new Vector3(.5f,.5f,.5f),new Vector3(float.NaN,0,0),
            new Vector3(float.MaxValue,0,0)})
            if(box.RejectSeparated(p,v,1,radius,true,p))
                throw new InvalidOperationException("Box fallback required");
        var far=new Vector3(-2,.5f,.5f);
        if(box.RejectSeparated(far,v,1,radius,true,new Vector3(float.MaxValue,0,0))||
            box.RejectSeparated(far,new Vector3(float.NaN,0,0),1,radius,false,Vector3.zero)||
            box.RejectSeparated(far,v,0,radius,false,Vector3.zero)||
            box.RejectSeparated(far,v,1,-1,false,Vector3.zero))
            throw new InvalidOperationException("Invalid box input must use exact path");
        var random=new Random(1931);int rejected=0;
        for(int i=0;i<8192;i++)
        {
            var p=new Vector3((float)(random.NextDouble()*4-1.5),(float)(random.NextDouble()*4-1.5),
                (float)(random.NextDouble()*4-1.5));
            float rad=(float)random.NextDouble();
            if(!box.RejectSeparated(p,v,1,rad,true,p))continue;
            rejected++;
            var result=box.Resolve(p,v,1,rad);
            if(box.Clearance(p,rad)<=0||result.Position.x!=p.x||result.Position.y!=p.y||result.Position.z!=p.z||
                result.Velocity.x!=v.x||result.Velocity.y!=v.y||result.Velocity.z!=v.z||
                result.Impulse.sqrMagnitude!=0||result.Correction!=0||result.KineticLoss!=0)
                throw new InvalidOperationException("False static box rejection");
        }
        if(rejected==0)throw new InvalidOperationException("No static box rejection coverage");
        Console.WriteLine($"VECTOR LAB STATIC BOX BOUNDS PASS | {rejected}/8192 certified; exact fallback");
    }

    private static void StaticPlaneSeparatedGuards()
    {
        var plane=new StaticPlaneContact(Vector3.up,0,0);
        var v=Vector3.down;
        if(!plane.RejectSeparated(new Vector3(0,.251f,0),v,1,.25f)||
            plane.RejectSeparated(new Vector3(0,.25f,0),v,1,.25f)||
            plane.RejectSeparated(new Vector3(0,.249f,0),v,1,.25f)||
            plane.RejectSeparated(new Vector3(0,float.NaN,0),v,1,.25f)||
            plane.RejectSeparated(Vector3.up,new Vector3(float.PositiveInfinity,0,0),1,.25f)||
            plane.RejectSeparated(Vector3.up,v,0,.25f)||
            plane.RejectSeparated(Vector3.up,v,1,-1))
            throw new InvalidOperationException("Plane separated predicate boundary");
        var random=new Random(2273);int rejected=0;
        foreach(var normal in new[]{Vector3.up,Vector3.back,new Vector3(1,2,3)})
        {
            var p=new StaticPlaneContact(normal,.1f,.4f,staticFriction:.5f,kineticFriction:.3f);
            for(int i=0;i<2048;i++)
            {
                var x=new Vector3((float)(random.NextDouble()*4-2),(float)(random.NextDouble()*4-2),
                    (float)(random.NextDouble()*4-2));
                float radius=(float)random.NextDouble();
                if(!p.RejectSeparated(x,v,1,radius))continue;
                rejected++;
                var q=p.Resolve(x,v,1,radius);
                if(p.Clearance(x,radius)<=0||q.Position.x!=x.x||q.Position.y!=x.y||q.Position.z!=x.z||
                    q.Velocity.x!=v.x||q.Velocity.y!=v.y||q.Velocity.z!=v.z||
                    q.Impulse.sqrMagnitude!=0||q.FrictionImpulse.sqrMagnitude!=0||q.Correction!=0||q.KineticLoss!=0)
                    throw new InvalidOperationException("False plane rejection");
            }
        }
        if(rejected==0)throw new InvalidOperationException("No plane separation coverage");
        Console.WriteLine($"VECTOR LAB STATIC PLANE GUARDS PASS | {rejected}/6144 certified");
    }

    private static void RefinedStaticBoxWorkload(bool plane=false)
    {
        using var csv=new StreamWriter(plane?"Logs/ResearchHarness/refined-static-plane-workload.csv":"Logs/ResearchHarness/refined-static-box-workload.csv");
        csv.WriteLine("side,substeps,reference_ms,optimized_ms,reference_static_ms,optimized_static_ms,reference_queries,optimized_queries,rejected,contact_hits");
        var m=new RefinedFrontChassis(refineCabinSkin:true);
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        foreach(int side in plane?new[]{0}:new[]{-1,1})
        foreach(int substeps in new[]{92,128})
        {
            NodeBeamSolver Make(RefinedFrontChassis.SolverPreset preset)=>m.CreateSolverForPreset(preset,frontalWall:plane,sideObstacle:side);
            void Launch(NodeBeamSolver s)
            {for(int i=0;i<m.NodeCount;i++)s.ApplyImpulse(i,(plane?Vector3.forward:Vector3.right*side)*(3*m.Node(i).Mass));}
            var a=Make(RefinedFrontChassis.SolverPreset.FastResearch);
            var b=Make(plane?RefinedFrontChassis.SolverPreset.FastResearch:RefinedFrontChassis.SolverPreset.FastResearchStaticBox);
            b.RejectSeparatedStaticPlanes=plane;
            long Queries(NodeBeamSolver s)=>plane?s.StaticPlaneExactQueries:s.StaticBoxExactQueries;
            long Rejected(NodeBeamSolver s)=>plane?s.StaticPlaneSeparatedRejected:s.StaticBoxBoundsRejected;
            long Hits(NodeBeamSolver s)=>plane?s.ContactImpulseCount:s.BoxContactImpulseCount;
            foreach(var s in new[]{a,b})
            {
                s.StageProfilingEnabled=true;
                Launch(s);s.Step(1f/120,substeps,Vector3.zero);s.Reset();Launch(s);
                if(Rejected(s)!=0||Queries(s)!=0)
                    throw new InvalidOperationException("Box query reset");
            }
            long ta=0,tb=0;const int frames=24;
            for(int frame=0;frame<frames;frame++)
            {
                long t=System.Diagnostics.Stopwatch.GetTimestamp();
                a.Step(1f/120,substeps,Vector3.zero);
                ta+=System.Diagnostics.Stopwatch.GetTimestamp()-t;
                t=System.Diagnostics.Stopwatch.GetTimestamp();
                b.Step(1f/120,substeps,Vector3.zero);
                tb+=System.Diagnostics.Stopwatch.GetTimestamp()-t;
                for(int i=0;i<a.NodeCount;i++)
                    if(!Same(a.Position(i),b.Position(i))||!Same(a.Velocity(i),b.Velocity(i))||
                        !Same(a.NodeStaticImpulse(i),b.NodeStaticImpulse(i))||
                        !Same(a.NodeConstraintImpulse(i),b.NodeConstraintImpulse(i)))
                        throw new InvalidOperationException("Box rejection changed node state or impulse");
                for(int i=0;i<a.BeamCount;i++)if(a.IsBroken(i)!=b.IsBroken(i))
                    throw new InvalidOperationException("Box rejection changed fracture");
                if(a.EnergyBalanceResidual()!=b.EnergyBalanceResidual()||
                    a.ContactProjectionEnergy!=b.ContactProjectionEnergy||
                    a.ContactKineticLoss!=b.ContactKineticLoss||a.ContactFrictionLoss!=b.ContactFrictionLoss||
                    a.RestingConstraintNormalLoss!=b.RestingConstraintNormalLoss||
                    a.ContactCorrectionDistance!=b.ContactCorrectionDistance||
                    !Same(a.ExternalContactImpulse,b.ExternalContactImpulse)||
                    a.BoxContactImpulseCount!=b.BoxContactImpulseCount||a.ContactImpulseCount!=b.ContactImpulseCount)
                    throw new InvalidOperationException("Box rejection changed energy/contact ledger");
            }
            for(int i=0;i<a.FaceContactCount;i++)
                if(a.FaceImpulseCount(i)!=b.FaceImpulseCount(i)||a.FaceImpulseMagnitude(i)!=b.FaceImpulseMagnitude(i))
                    throw new InvalidOperationException("Box rejection changed face attribution");
            if(Rejected(a)!=0||Rejected(b)<=0||Queries(b)<=0||
                Queries(a)!=Queries(b)+Rejected(b)||Hits(b)<=0)
                throw new InvalidOperationException("Box query accounting");
            double Ms(long t)=>t*1000.0/System.Diagnostics.Stopwatch.Frequency/frames;
            double sa=Ms(a.ProfileTicks(NodeBeamSolver.ProfileStage.StaticSweep)),
                sb=Ms(b.ProfileTicks(NodeBeamSolver.ProfileStage.StaticSweep));
            csv.WriteLine(FormattableString.Invariant($"{side},{substeps},{Ms(ta):R},{Ms(tb):R},{sa:R},{sb:R},{Queries(a)},{Queries(b)},{Rejected(b)},{Hits(b)}"));
            csv.Flush();
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB STATIC {(plane?"PLANE":"BOX")} WORKLOAD | side {side} {substeps} | step {Ms(ta):F3}->{Ms(tb):F3} ms static {sa:F3}->{sb:F3} ms | exact {Queries(a)}->{Queries(b)} rejected {Rejected(b)} hits {Hits(b)} | exact parity"));
        }
    }

    private static void RefinedStageProfile(bool staticBounds=false,bool bendReuse=false)
    {
        string label=bendReuse?"bend-reuse":staticBounds?"static-bounds":"baseline";
        using var csv=new StreamWriter(bendReuse?"Logs/ResearchHarness/refined-bend-geometry-workload.csv":staticBounds?"Logs/ResearchHarness/refined-static-bounds-stage-profile.csv":"Logs/ResearchHarness/refined-stage-profile.csv");
        csv.WriteLine("scenario,substeps,plain_ms_per_frame,profiled_ms_per_frame,material_ms,resting_ms,travel_ms,drift_ms,contact_ms,ledger_ms,static_sweep_ms,face_sweep_ms,self_sweep_ms,material_setup_ms,axial_forces_ms,crush_forces_ms,bend_forces_ms,twist_forces_ms,material_audit_ms,face_queries,patch_rejected_faces,box_hits,static_constraint_count,self_candidates,face_impulses,reference_bend_ms,bend_geometry_reuses");
        var m=new RefinedFrontChassis(refineCabinSkin:true);
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        foreach(string scenario in new[]{"front","left","right","roof"})
        foreach(int substeps in new[]{92,128})
        {
            bool roof=scenario=="roof";int frames=roof?30:24;
            NodeBeamSolver Make(bool reuse=false)=>m.CreateSolverForPreset(reuse?RefinedFrontChassis.SolverPreset.FastResearchBendReuse:staticBounds?RefinedFrontChassis.SolverPreset.FastResearchStaticBounds:RefinedFrontChassis.SolverPreset.FastResearch,
                frontalWall:scenario=="front",sideObstacle:scenario=="left"?-1:scenario=="right"?1:0,roofStriker:roof);
            void Launch(NodeBeamSolver s)
            {
                if(roof)s.ApplyImpulse(m.NodeCount,Vector3.down*(3*PanelCoupon.StrikerMass));
                else for(int i=0;i<m.NodeCount;i++)
                    s.ApplyImpulse(i,(scenario=="front"?Vector3.forward:scenario=="left"?Vector3.left:Vector3.right)*(3*m.Node(i).Mass));
            }
            var a=Make();var b=Make(bendReuse);b.StageProfilingEnabled=true;
            a.StageProfilingEnabled=bendReuse;
            foreach(var s in new[]{a,b})
            {
                Launch(s);s.Step(1f/120,substeps,Vector3.zero);s.Reset();Launch(s);
                for(int i=0;i<15;i++)if(s.ProfileTicks((NodeBeamSolver.ProfileStage)i)!=0)
                    throw new InvalidOperationException("Profile reset");
                if(s.BendGeometryReuses!=0)throw new InvalidOperationException("Bend reuse reset");
            }
            long ta=0,tb=0;
            for(int frame=0;frame<frames;frame++)
            {
                long t=System.Diagnostics.Stopwatch.GetTimestamp();
                a.Step(1f/120,substeps,Vector3.zero);
                ta+=System.Diagnostics.Stopwatch.GetTimestamp()-t;
                t=System.Diagnostics.Stopwatch.GetTimestamp();
                b.Step(1f/120,substeps,Vector3.zero);
                tb+=System.Diagnostics.Stopwatch.GetTimestamp()-t;
                for(int i=0;i<a.NodeCount;i++)
                    if(!Same(a.Position(i),b.Position(i))||!Same(a.Velocity(i),b.Velocity(i))||
                        !Same(a.NodeStaticImpulse(i),b.NodeStaticImpulse(i))||!Same(a.NodeConstraintImpulse(i),b.NodeConstraintImpulse(i))||
                        a.NodeFaceImpulseCount(i)!=b.NodeFaceImpulseCount(i))
                        throw new InvalidOperationException("Profiling changed node state or impulse");
                for(int i=0;i<a.BeamCount;i++)if(a.IsBroken(i)!=b.IsBroken(i))
                    throw new InvalidOperationException("Profiling changed fracture");
                if(a.EnergyBalanceResidual()!=b.EnergyBalanceResidual()||
                    a.ContactProjectionEnergy!=b.ContactProjectionEnergy||
                    a.AxialDampingLoss!=b.AxialDampingLoss||a.AxialPlasticLoss!=b.AxialPlasticLoss||
                    a.FractureEnergyLoss!=b.FractureEnergyLoss||a.CrushAbsorbedWork()!=b.CrushAbsorbedWork()||
                    a.ContactKineticLoss!=b.ContactKineticLoss||a.ContactFrictionLoss!=b.ContactFrictionLoss||
                    a.RestingConstraintNormalLoss!=b.RestingConstraintNormalLoss||a.StaticConstraintWork!=b.StaticConstraintWork||
                    a.FaceContactKineticLoss!=b.FaceContactKineticLoss||a.ContactImpulseCount!=b.ContactImpulseCount||
                    a.BoxContactImpulseCount!=b.BoxContactImpulseCount||a.StaticConstraintCount!=b.StaticConstraintCount||
                    !Same(a.ExternalContactImpulse,b.ExternalContactImpulse))
                    throw new InvalidOperationException("Profiling changed ledger");
            }
            for(int i=0;i<a.FaceContactCount;i++)
                if(a.FaceImpulseCount(i)!=b.FaceImpulseCount(i)||a.FaceImpulseMagnitude(i)!=b.FaceImpulseMagnitude(i)||
                    !Same(a.FaceQueryImpulse(i),b.FaceQueryImpulse(i))||a.FaceKineticLoss(i)!=b.FaceKineticLoss(i))
                    throw new InvalidOperationException("Profiling changed contact attribution");
            var values=new double[15];long total=0,nested=0,materialNested=0;
            double Ms(long ticks)=>ticks*1000.0/System.Diagnostics.Stopwatch.Frequency/frames;
            for(int i=0;i<values.Length;i++)
            {
                var stage=(NodeBeamSolver.ProfileStage)i;
                long ticks=b.ProfileTicks(stage);
                if((!bendReuse&&a.ProfileTicks(stage)!=0)||ticks<0)throw new InvalidOperationException("Invalid profile ticks");
                if(i<6)total+=ticks;else if(i<9)nested+=ticks;else materialNested+=ticks;
                values[i]=Ms(ticks);
            }
            if(total<=0||total>tb||nested>b.ProfileTicks(NodeBeamSolver.ProfileStage.Contact)||
                materialNested<=0||materialNested>b.ProfileTicks(NodeBeamSolver.ProfileStage.Material))
                throw new InvalidOperationException("Profile stage accounting");
            if(a.BendGeometryReuses!=0||(!bendReuse&&b.BendGeometryReuses!=0)||
                (bendReuse&&(b.BendGeometryReuses<=0||b.BendGeometryReuses>(long)frames*substeps*b.BendCount)))
                throw new InvalidOperationException("Bend geometry reuse accounting");
            double referenceBend=Ms(a.ProfileTicks(NodeBeamSolver.ProfileStage.BendForces));
            string stageCsv=string.Join(",",Array.ConvertAll(values,v=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
            csv.WriteLine(FormattableString.Invariant($"{scenario},{substeps},{Ms(ta):R},{Ms(tb):R},{stageCsv},{b.DiscreteFaceGeometryQueries},{b.PatchBoundsRejectedFaces},{b.BoxContactImpulseCount},{b.StaticConstraintCount},{b.TotalSelfCandidateChecks},{b.FaceContactImpulseCount},{referenceBend:R},{b.BendGeometryReuses}"));
            csv.Flush();
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB STAGE PROFILE | {label} {scenario} {substeps} | plain {Ms(ta):F3} profiled {Ms(tb):F3} ms | material {values[0]:F3} resting {values[1]:F3} travel {values[2]:F3} drift {values[3]:F3} contact {values[4]:F3} ledger {values[5]:F3} | static {values[6]:F3} face {values[7]:F3} self {values[8]:F3} | material setup {values[9]:F3} axial {values[10]:F3} crush {values[11]:F3} bend {values[12]:F3} twist {values[13]:F3} audit {values[14]:F3} | reference bend {referenceBend:F3} reuses {b.BendGeometryReuses} | exact parity"));
        }
    }

    // Compare the optional fast path against the original division on every
    // step, including plastic relaxation, fracture, a slack cable and reset.
    private static void PristineAxialStrainParity()
    {
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        NodeBeamSolver Make(bool fast,bool cable)
        {
            var nodes=new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,2,true),
                new NodeBeamSolver.NodeSpec(Vector3.right,2)};
            // Tension-only links cannot have damping or plasticity (solver contract).
            var beams=new[]{cable
                ?new NodeBeamSolver.BeamSpec(0,1,2000,0,.01f,.25f,0,0,true)
                :new NodeBeamSolver.BeamSpec(0,1,2000,10,.01f,.25f,40,.15f)};
            return new NodeBeamSolver(nodes,beams,trackEnergy:true){ReusePristineAxialStrain=fast};
        }
        foreach(bool cable in new[]{false,true})
        {
            var a=Make(false,cable);var b=Make(true,cable);
            void Compare()
            {
                if(!Same(a.Position(1),b.Position(1))||!Same(a.Velocity(1),b.Velocity(1))||
                    a.RestLength(0)!=b.RestLength(0)||a.IsBroken(0)!=b.IsBroken(0)||
                    a.AxialPlasticLoss!=b.AxialPlasticLoss||a.AxialDampingLoss!=b.AxialDampingLoss||
                    a.FractureEnergyLoss!=b.FractureEnergyLoss||a.EnergyBalanceResidual()!=b.EnergyBalanceResidual())
                    throw new InvalidOperationException("Pristine strain state or energy mismatch");
                var x=a.Failure(0);var y=b.Failure(0);
                if(x.Cause!=y.Cause||x.Time!=y.Time||x.Strain!=y.Strain||x.AxialForce!=y.AxialForce||x.EnergyLoss!=y.EnergyLoss)
                    throw new InvalidOperationException("Pristine strain fracture mismatch");
            }
            void Step(int ticks)
            {
                for(int i=0;i<ticks;i++){a.Step(1f/120,16,Vector3.zero);b.Step(1f/120,16,Vector3.zero);Compare();}
            }
            if(cable)
            {
                a.ApplyImpulse(1,Vector3.left);b.ApplyImpulse(1,Vector3.left);
                Step(2);
                if(a.Position(1).x>=1||a.RestLength(0)!=1||a.IsBroken(0))
                    throw new InvalidOperationException("Slack cable not exercised");
                a.Reset();b.Reset();Compare();
            }
            a.ApplyImpulse(1,Vector3.right*4);b.ApplyImpulse(1,Vector3.right*4);
            Step(2);
            if(a.Position(1).x<=1||a.BeamAxialForce(0)<=0||a.IsBroken(0))
                throw new InvalidOperationException("Tensile elastic response not exercised");
            Step(10);
            if(cable)
            {
                if(a.RestLength(0)!=a.OriginalLength(0)||a.IsBroken(0)||
                    a.AxialPlasticLoss!=0||a.AxialDampingLoss!=0)
                    throw new InvalidOperationException("Elastic cable material contract");
            }
            else if(a.RestLength(0)==a.OriginalLength(0)||a.IsBroken(0)||a.AxialPlasticLoss<=0)
                throw new InvalidOperationException("Plastic relaxation not exercised");
            a.ApplyImpulse(1,Vector3.right*100);b.ApplyImpulse(1,Vector3.right*100);
            Step(12);
            if(!a.IsBroken(0)||a.Failure(0).Cause!=NodeBeamSolver.FailureCause.StrainLimit)
                throw new InvalidOperationException("Strain fracture not exercised");
            a.Reset();b.Reset();Compare();Step(2);
        }
        var reference=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
        var fast=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,reusePristineAxialStrain:true);
        SpatialBenchmarkPlan.RequireAxialParity(reference,fast);
        for(int t=0;t<96;t++)
        {
            var input=new RefinedSpatialDrivingSession.Input(gas:t<72,brake:t>=72,steer:t>=36&&t<72?.6f:0);
            reference.Step(input);fast.Step(input);
            SpatialBenchmarkPlan.RequireAxialParity(reference,fast);
        }
        // Negative control: verify a real state mismatch is rejected.
        fast.Rig.Solver.ApplyImpulse(15,Vector3.right*10);
        bool rejected=false;
        try{SpatialBenchmarkPlan.RequireAxialParity(reference,fast);}
        catch(InvalidOperationException){rejected=true;}
        if(!rejected)throw new InvalidOperationException("Axial parity missed deliberate state mismatch");
        Console.WriteLine("VECTOR LAB PRISTINE AXIAL STRAIN PARITY PASS | elastic, plastic, fracture, cable, reset, driving");
    }

    private static void BendGeometryReuseGuards()
    {
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        foreach(int workers in new[]{1,2})
        foreach(bool reverse in new[]{false,true})
        {
            var nodes=new[]{new NodeBeamSolver.NodeSpec(Vector3.left,2,true),
                new NodeBeamSolver.NodeSpec(Vector3.zero,2,true),new NodeBeamSolver.NodeSpec(Vector3.right,2)};
            var beams=new[]{new NodeBeamSolver.BeamSpec(reverse?1:0,reverse?0:1,2000,0,.02f,.9f,0,0,true),
                new NodeBeamSolver.BeamSpec(reverse?2:1,reverse?1:2,2000,0,.02f,.08f,0,0)};
            NodeBeamSolver Make()=>new NodeBeamSolver(nodes,beams,new[]{new NodeBeamSolver.BendSpec(0,1,40)},
                trackEnergy:true,axialGeometryWorkers:workers);
            var a=Make();var b=Make();b.ReuseBendGeometry=true;
            void Compare()
            {
                for(int i=0;i<3;i++)if(!Same(a.Position(i),b.Position(i))||!Same(a.Velocity(i),b.Velocity(i)))
                    throw new InvalidOperationException("Bend geometry guard state mismatch");
                for(int i=0;i<2;i++)if(a.IsBroken(i)!=b.IsBroken(i)||a.RestLength(i)!=b.RestLength(i))
                    throw new InvalidOperationException("Bend geometry guard fracture mismatch");
                if(a.BendingEnergy()!=b.BendingEnergy()||a.EnergyBalanceResidual()!=b.EnergyBalanceResidual()||a.FractureEnergyLoss!=b.FractureEnergyLoss)
                    throw new InvalidOperationException("Bend geometry guard energy mismatch");
            }
            foreach(var s in new[]{a,b})s.ApplyImpulse(2,Vector3.up*2);
            for(int i=0;i<12;i++){a.Step(1f/120,16,Vector3.zero);b.Step(1f/120,16,Vector3.zero);Compare();}
            if(b.BendGeometryReuses!=192||a.BendGeometryReuses!=0||!b.BendActive(0))throw new InvalidOperationException("Active bend reuse count");
            foreach(var s in new[]{a,b})s.ApplyImpulse(2,Vector3.right*20);
            for(int i=0;i<120&&a.BendActive(0);i++){a.Step(1f/120,16,Vector3.zero);b.Step(1f/120,16,Vector3.zero);Compare();}
            if(b.BendActive(0)||!b.IsBroken(1))throw new InvalidOperationException("Bend fracture not exercised");
            long before=b.BendGeometryReuses;
            a.Step(1f/120,16,Vector3.zero);b.Step(1f/120,16,Vector3.zero);Compare();
            if(b.BendGeometryReuses!=before)throw new InvalidOperationException("Inactive bend reused stale geometry");
            a.Reset();b.Reset();Compare();
            if(b.BendGeometryReuses!=0||!b.BendActive(0))throw new InvalidOperationException("Bend reuse reset");
            a.Step(1f/120,16,Vector3.zero);b.Step(1f/120,16,Vector3.zero);Compare();
            if(b.BendGeometryReuses!=16)throw new InvalidOperationException("Bend geometry not rebuilt after reset");
        }
        Console.WriteLine("VECTOR LAB BEND GEOMETRY GUARDS PASS | orientations, tension-only, fracture, reset, serial/parallel");
    }

    private static void RefinedMaterialGuard()
    {
        using var csv=new StreamWriter("Logs/ResearchHarness/refined-material-guard.csv");
        csv.WriteLine("nodes,rate_hz,minimum_substeps,frequency_bound_per_s,damping_rate_per_s,stiffness_node,damping_node");
        foreach(bool cabin in new[]{false,true})
        {
            var m=new RefinedFrontChassis(refineCabinSkin:cabin);
            var s=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearch);
            if(s.StiffnessGuardNode<0||s.StiffnessGuardNode>=s.NodeCount||
                s.DampingGuardNode<0||s.DampingGuardNode>=s.NodeCount||
                s.GuardFrequencyBound<=0||s.GuardDampingRate<=0)
                throw new InvalidOperationException("Material guard diagnostics invalid");
            foreach(int hz in new[]{60,120,240})
            {
                float dt=1f/hz;
                int minimum=s.MinimumMaterialSubsteps(dt);
                if(minimum<2||minimum>1024)
                    throw new InvalidOperationException("Unexpected material guard range");
                double elapsed=s.ElapsedTime;
                bool rejected=false;
                try{s.Step(dt,minimum-1,Vector3.zero);}
                catch(ArgumentException ex) when(ex.Message.Contains("Substep too large")){rejected=true;}
                if(!rejected||s.ElapsedTime!=elapsed)
                    throw new InvalidOperationException("Material guard lower boundary");
                s.Step(dt,minimum,Vector3.zero);
                if(s.ElapsedTime<=elapsed)throw new InvalidOperationException("Material guard accepted step");
                s.Reset();
                csv.WriteLine(FormattableString.Invariant($"{s.NodeCount},{hz},{minimum},{s.GuardFrequencyBound:R},{s.GuardDampingRate:R},{s.StiffnessGuardNode},{s.DampingGuardNode}"));
                Console.WriteLine(FormattableString.Invariant($"VECTOR LAB MATERIAL GUARD | {s.NodeCount} nodes {hz} Hz | minimum {minimum} | frequency {s.GuardFrequencyBound:F3} node {s.StiffnessGuardNode} | damping {s.GuardDampingRate:F3} node {s.DampingGuardNode}"));
            }
            if(s.MinimumMaterialSubsteps(float.MaxValue)!=0)
                throw new InvalidOperationException("Impossible material guard duration accepted");
            foreach(float invalid in new[]{0f,-1f,float.NaN,float.PositiveInfinity})
            {
                bool rejected=false;
                try{s.MinimumMaterialSubsteps(invalid);}catch(ArgumentException){rejected=true;}
                if(!rejected)throw new InvalidOperationException("Invalid guard duration accepted");
            }
        }
    }

    private static void RefinedPresetContract()
    {
        foreach(bool cabin in new[]{false,true})
        {
            var m=new RefinedFrontChassis(refineCabinSkin:cabin);
            foreach(var preset in new[]{RefinedFrontChassis.SolverPreset.Reference,
                RefinedFrontChassis.SolverPreset.OptimizedSerial,RefinedFrontChassis.SolverPreset.FastResearch,
                RefinedFrontChassis.SolverPreset.FastResearchStaticBox,RefinedFrontChassis.SolverPreset.FastResearchStaticBounds,
                RefinedFrontChassis.SolverPreset.FastResearchBendReuse})
            {
                bool optimized=preset!=RefinedFrontChassis.SolverPreset.Reference;
                bool bendFast=preset==RefinedFrontChassis.SolverPreset.FastResearchBendReuse;
                bool planeFast=preset==RefinedFrontChassis.SolverPreset.FastResearchStaticBounds||bendFast;
                bool boxFast=preset==RefinedFrontChassis.SolverPreset.FastResearchStaticBox||planeFast;
                bool fast=preset==RefinedFrontChassis.SolverPreset.FastResearch||boxFast;
                var a=m.CreateSolver(optimized:optimized,cachePatchBounds:fast,groupFaceTravel:fast);
                a.RejectSeparatedStaticBoxes=boxFast;
                a.RejectSeparatedStaticPlanes=planeFast;
                a.ReuseBendGeometry=bendFast;
                var b=m.CreateSolverForPreset(preset);
                if(b.RejectSeparatedStaticBoxes!=boxFast||b.RejectSeparatedStaticPlanes!=planeFast||b.ReuseBendGeometry!=bendFast)
                    throw new InvalidOperationException("Preset static rejection flags");
                if(a.NodeCount!=b.NodeCount||a.BeamCount!=b.BeamCount||a.FaceContactCount!=b.FaceContactCount||
                    a.UniqueFaceBounds!=b.UniqueFaceBounds||a.UniqueFaceTravelPairs!=b.UniqueFaceTravelPairs||
                    a.UniquePatchBounds!=b.UniquePatchBounds||b.AxialGeometryWorkers!=1)
                    throw new InvalidOperationException("Preset topology or settings mismatch");
                foreach(var s in new[]{a,b})
                {
                    s.Step(1f/120,128,Vector3.zero);
                    if((s.DiscreteFaceBoundsRejected>0)!=optimized||
                        (s.PatchBoundsRejectedFaces>0)!=fast||(s.TravelGroupCertifiedPairs>0)!=fast||
                        s.PatchDirectValidationFaces!=0||s.AxialGeometryBatches!=0||(s.BendGeometryReuses>0)!=bendFast)
                        throw new InvalidOperationException("Preset algorithm engagement");
                }
                for(int i=0;i<a.NodeCount;i++)
                {
                    var x=a.Position(i);var y=b.Position(i);var v=a.Velocity(i);var w=b.Velocity(i);
                    if(x.x!=y.x||x.y!=y.y||x.z!=y.z||v.x!=w.x||v.y!=w.y||v.z!=w.z)
                        throw new InvalidOperationException("Preset factory state mismatch");
                }
                if(a.EnergyBalanceResidual()!=b.EnergyBalanceResidual()||a.DiscreteFaceGeometryQueries!=b.DiscreteFaceGeometryQueries)
                    throw new InvalidOperationException("Preset diagnostic mismatch");
            }
            bool rejected=false;
            try{m.CreateSolverForPreset((RefinedFrontChassis.SolverPreset)99);}catch(ArgumentOutOfRangeException){rejected=true;}
            if(!rejected)throw new InvalidOperationException("Invalid preset accepted");
        }
        Console.WriteLine("VECTOR LAB REFINED PRESET PASS | reference, optimized serial, fast research, static box, combined static bounds and bend reuse research, both densities");
    }

    private static void RefinedWorkload()
    {
        const int frames=24;
        bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        var coarse=new IntegratedPowertrainChassis();
        var front=new RefinedFrontChassis();
        var cabin=new RefinedFrontChassis(refineCabinSkin:true);
        const RefinedFrontChassis.SolverOptimizations all=RefinedFrontChassis.SolverOptimizations.All;
        using var csv=new StreamWriter("Logs/ResearchHarness/refined-workload.csv");
        csv.WriteLine("nodes,substeps,mode,frames,beams,bends,face_specs,step_ms,ms_per_frame,allocated_bytes,queries,rejected,bounds_builds,bounds_reuses,bounds_invalidations,travel_pairs,velocity_evals,frozen_potential,local_face_evals,local_face_terms,local_static_evals,local_static_terms,face_impulses,peak_ledger,peak_raw,peak_momentum,max_projection_difference_j,patch_builds,patch_reuses,patch_invalidations,patch_rejected_groups,patch_rejected_faces,patch_validation_faces,travel_group_checks,travel_certified_pairs,travel_group_builds,patch_direct_validation_faces");
        foreach(int substeps in new[]{256,512})
        foreach(int density in new[]{106,138,186})
        {
            var model=density==138?front:cabin;
            var options=new System.Collections.Generic.List<(string,RefinedFrontChassis.SolverOptimizations)>{("all",all)};
            if(density!=106){options.Add(("patch",all));options.Add(("group_travel",all));options.Add(("combined",all));}
            if(density==186)options.Add(("patch_direct",all));
            if(density==186&&substeps==256)
            {
                options.Add(("none",RefinedFrontChassis.SolverOptimizations.None));
                options.Add(("no_bounds",all&~(RefinedFrontChassis.SolverOptimizations.Bounds|RefinedFrontChassis.SolverOptimizations.BoundsCache)));
                options.Add(("no_bounds_cache",all&~RefinedFrontChassis.SolverOptimizations.BoundsCache));
                options.Add(("no_travel_cache",all&~RefinedFrontChassis.SolverOptimizations.TravelCache));
                options.Add(("no_local_face",all&~RefinedFrontChassis.SolverOptimizations.LocalFaceEnergy));
                options.Add(("no_local_static",all&~RefinedFrontChassis.SolverOptimizations.LocalStaticSelfEnergy));
            }
            NodeBeamSolver Make(RefinedFrontChassis.SolverOptimizations flags,bool patch=false,bool groupTravel=false,bool direct=false)=>density==106?
                coarse.CreateSolver(frontalWall:true,engineHood:true,engineUnderbody:true,engineFascia:true,
                    rejectDiscreteFaceBounds:true,localFaceProjectionEnergy:true,localStaticSelfProjectionEnergy:true,
                    cacheFaceTravel:true,cacheFaceBounds:true):
                model.CreateSolver(frontalWall:true,optimizationOverride:flags,cachePatchBounds:patch,groupFaceTravel:groupTravel,directPatchValidation:direct);
            void Launch(NodeBeamSolver s)
            {
                for(int i=0;i<s.NodeCount;i++)
                    s.ApplyImpulse(i,Vector3.forward*(3*(density==106?coarse.Node(i).Mass:model.Node(i).Mass)));
            }
            var reference=Make(all);Launch(reference);
            var positions=new Vector3[frames,density];var velocities=new Vector3[frames,density];
            var projection=new double[frames];var residual=new double[frames];
            for(int frame=0;frame<frames;frame++)
            {
                reference.Step(1f/120,substeps,Vector3.zero);
                for(int i=0;i<density;i++){positions[frame,i]=reference.Position(i);velocities[frame,i]=reference.Velocity(i);}
                projection[frame]=reference.ContactProjectionEnergy;residual[frame]=reference.EnergyBalanceResidual();
            }
            foreach(var (mode,flags) in options)
            {
                var s=mode=="combined"?model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearch,frontalWall:true):
                    Make(flags,mode=="patch"||mode=="patch_direct",mode=="group_travel",mode=="patch_direct");Launch(s);
                for(int frame=0;frame<frames;frame++)s.Step(1f/120,substeps,Vector3.zero);
                s.Reset();Launch(s);
                var p0=s.Momentum();double initial=s.AppliedImpulseWork;
                long ticks=0,allocated=0;double peak=0,raw=0,momentum=0,diff=0;
                for(int frame=0;frame<frames;frame++)
                {
                    long before=GC.GetAllocatedBytesForCurrentThread();
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
                    s.Step(1f/120,substeps,Vector3.zero);
                    ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                    allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
                    for(int i=0;i<density;i++)
                        if(!Same(s.Position(i),positions[frame,i])||!Same(s.Velocity(i),velocities[frame,i]))
                            throw new InvalidOperationException($"Refined workload state mismatch {density}/{mode}/{frame}");
                    double e=s.EnergyBalanceResidual();
                    diff=Math.Max(diff,Math.Abs(s.ContactProjectionEnergy-projection[frame]));
                    peak=Math.Max(peak,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(e+s.ContactProjectionEnergy)/initial);
                    momentum=Math.Max(momentum,(s.Momentum()-p0-s.ExternalContactImpulse).magnitude);
                    if(diff>1e-6||Math.Abs(e-residual[frame])>1e-6||peak>=.05||raw>=.05||momentum>=3||s.MaximumContactPenetration()>=.002)
                        throw new InvalidOperationException($"Refined workload numerical envelope {density}/{mode}");
                }
                long visits=(long)frames*substeps,queries=visits*4*s.FaceContactCount;
                if(s.DiscreteFaceGeometryQueries+s.DiscreteFaceBoundsRejected!=queries||
                    s.FaceContactImpulseCount!=reference.FaceContactImpulseCount||s.ContactImpulseCount!=reference.ContactImpulseCount||
                    s.CrushAbsorbedWork()!=reference.CrushAbsorbedWork()||s.ContactImpulseCount==0)
                    throw new InvalidOperationException("Refined workload closure");
                if((flags&RefinedFrontChassis.SolverOptimizations.BoundsCache)!=0&&s.FaceBoundsBuilds+s.FaceBoundsReuses+s.PatchBoundsRejectedFaces!=queries)
                    throw new InvalidOperationException("Refined bounds accounting");
                if((flags&RefinedFrontChassis.SolverOptimizations.TravelCache)!=0&&s.FaceTravelPairChecks+s.TravelGroupCertifiedPairs!=visits*s.UniqueFaceTravelPairs)
                    throw new InvalidOperationException("Refined travel accounting");
                for(int i=0;i<s.BeamCount;i++)
                    if(s.IsBroken(i)!=reference.IsBroken(i)||s.Failure(i).EnergyLoss!=reference.Failure(i).EnergyLoss)
                        throw new InvalidOperationException("Refined workload fracture");
                for(int i=0;i<s.FaceContactCount;i++)
                    if(s.FaceImpulseCount(i)!=reference.FaceImpulseCount(i)||s.FaceImpulseMagnitude(i)!=reference.FaceImpulseMagnitude(i))
                        throw new InvalidOperationException("Refined workload attribution");
                if((mode=="group_travel"||mode=="combined")&&(s.TravelGroupCertifiedPairs<=0||s.TravelGroupChecks<=0||s.TravelGroupBoundsBuilds<=0))
                    throw new InvalidOperationException("Grouped travel workload coverage");
                if((mode=="patch"||mode=="combined"||mode=="patch_direct")&&(s.PatchBoundsRejectedFaces<=0||s.PatchBoundsReuses<=0||s.PatchBoundsValidationFaces>=s.PatchBoundsRejectedFaces))
                    throw new InvalidOperationException("Shared patch workload coverage");
                if(s.PatchDirectValidationFaces!=(mode=="patch_direct"?s.PatchBoundsValidationFaces:0))
                    throw new InvalidOperationException("Direct patch workload coverage");
                double ms=ticks*1000.0/System.Diagnostics.Stopwatch.Frequency;
                csv.WriteLine(FormattableString.Invariant($"{density},{substeps},{mode},{frames},{s.BeamCount},{s.BendCount},{s.FaceContactCount},{ms:R},{ms/frames:R},{allocated},{s.DiscreteFaceGeometryQueries},{s.DiscreteFaceBoundsRejected},{s.FaceBoundsBuilds},{s.FaceBoundsReuses},{s.FaceBoundsInvalidations},{s.FaceTravelPairChecks},{s.FaceTravelVelocityEvaluations},{s.FrozenPotentialEvaluations},{s.LocalFacePotentialEvaluations},{s.LocalFacePotentialTerms},{s.LocalStaticPotentialEvaluations},{s.LocalStaticPotentialTerms},{s.FaceContactImpulseCount},{peak:R},{raw:R},{momentum:R},{diff:R},{s.PatchBoundsBuilds},{s.PatchBoundsReuses},{s.PatchBoundsInvalidations},{s.PatchBoundsRejectedGroups},{s.PatchBoundsRejectedFaces},{s.PatchBoundsValidationFaces},{s.TravelGroupChecks},{s.TravelGroupCertifiedPairs},{s.TravelGroupBoundsBuilds},{s.PatchDirectValidationFaces}"));
                Console.WriteLine(FormattableString.Invariant($"VECTOR LAB REFINED WORKLOAD | {density} nodes {substeps} {mode} | frame {ms/frames:F3} ms alloc {allocated} | exact {s.DiscreteFaceGeometryQueries} rejected {s.DiscreteFaceBoundsRejected} builds {s.FaceBoundsBuilds} reuse {s.FaceBoundsReuses} | patch groups/faces/validated {s.PatchBoundsRejectedGroups}/{s.PatchBoundsRejectedFaces}/{s.PatchBoundsValidationFaces} direct {s.PatchDirectValidationFaces} | travel {s.FaceTravelPairChecks}/{s.FaceTravelVelocityEvaluations} certified {s.TravelGroupCertifiedPairs} | potential {s.FrozenPotentialEvaluations} local {s.LocalFacePotentialTerms}/{s.LocalStaticPotentialTerms} | ledger {peak:P3} raw {raw:P3} diff {diff:R} J"));
                csv.Flush();
            }
        }
    }

    private static void RefinedRoofImpact(bool combined=false)
    {
        using var csv=new StreamWriter(combined?"Logs/ResearchHarness/refined-roof-impact-combined.csv":"Logs/ResearchHarness/refined-roof-impact.csv");
        csv.WriteLine("mode,substeps,time_s,striker_momentum_y_ns,vehicle_momentum_y_ns,roof_center_gap_m,roof_dent_m,striker_hits,roof_internal_hits,broken_beams,ledger_relative,raw_relative,momentum_error_ns,penetration_m");
        foreach(int substeps in new[]{256,512})
        {
            var models=new[]{new RefinedFrontChassis(),new RefinedFrontChassis(refineCabinSkin:true)};
            var solvers=new[]{models[1].CreateSolver(optimized:true,roofStriker:true,strikerContact:false),
                models[0].CreateSolver(optimized:true,roofStriker:true),
                models[1].CreateSolver(roofStriker:true),
                models[1].CreateSolverForPreset(combined?RefinedFrontChassis.SolverPreset.FastResearch:RefinedFrontChassis.SolverPreset.OptimizedSerial,roofStriker:true)};
            var modes=new[]{"open","3x3","5x5_reference","5x5_optimized"};
            var initial=new double[4];var momentum0=new Vector3[4];
            var peak=new double[4];var raw=new double[4];var dent=new double[4];var minGap=new double[]{1,1,1,1};
            for(int k=0;k<4;k++)
            {
                var m=k==1?models[0]:models[1];var s=solvers[k];
                int extra=k==0?0:k==1?8:32;
                if(s.NodeCount!=m.NodeCount+1||s.FaceContactCount!=m.FaceCount+extra)
                    throw new InvalidOperationException("Roof striker topology");
                s.ApplyImpulse(m.NodeCount,Vector3.down*(3*PanelCoupon.StrikerMass));
                initial[k]=s.AppliedImpulseWork;momentum0[k]=s.Momentum();
            }
            double diff=0;
            for(int frame=0;frame<=30;frame++)
            {
                for(int k=0;k<4;k++)
                {
                    var m=k==1?models[0]:models[1];var s=solvers[k];
                    int n=m.RefineCabinSkin?5:3;
                    int Id(int x,int y)=>m.RefineCabinSkin?m.PanelNode(MultiPanelChassis.Panel.Roof,x,y):
                        MultiPanelChassis.Start(MultiPanelChassis.Panel.Roof)+y*3+x;
                    var center=s.Position(Id(n/2,n/2));
                    Vector3 u=s.Position(Id(n-1,0))-s.Position(Id(0,0))+s.Position(Id(n-1,n-1))-s.Position(Id(0,n-1));
                    Vector3 v=s.Position(Id(0,n-1))-s.Position(Id(0,0))+s.Position(Id(n-1,n-1))-s.Position(Id(n-1,0));
                    Vector3 normal=Vector3.Cross(v,u).normalized;
                    Vector3 rim=Vector3.zero;int count=0;long hits=0;
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                    {
                        int id=Id(x,y);hits+=s.NodeFaceImpulseCount(id);
                        if(x==0||y==0||x==n-1||y==n-1){rim+=s.Position(id);count++;}
                    }
                    double d=Vector3.Dot(rim/count-center,normal);
                    double gap=Vector3.Dot(center-s.Position(MultiPanelChassis.Donor(MultiPanelChassis.Panel.Roof,4)),normal);
                    dent[k]=Math.Max(dent[k],d);minGap[k]=Math.Min(minGap[k],gap);
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    peak[k]=Math.Max(peak[k],Math.Abs(e)/initial[k]);raw[k]=Math.Max(raw[k],Math.Abs(r)/initial[k]);
                    double error=(s.Momentum()-momentum0[k]).magnitude,penetration=s.MaximumContactPenetration();
                    double strikerMomentum=s.Velocity(m.NodeCount).y*PanelCoupon.StrikerMass;
                    int broken=0;for(int i=0;i<s.BeamCount;i++)if(s.IsBroken(i))broken++;
                    if(double.IsNaN(e)||double.IsInfinity(e)||peak[k]>=.05||raw[k]>=.05||error>=1||penetration>=.002)
                        throw new InvalidOperationException($"Roof impact numerical envelope {modes[k]}/{substeps}/{frame}");
                    csv.WriteLine(FormattableString.Invariant($"{modes[k]},{substeps},{s.ElapsedTime:R},{strikerMomentum:R},{s.Momentum().y-strikerMomentum:R},{gap:R},{d:R},{s.NodeFaceImpulseCount(m.NodeCount)},{hits},{broken},{e/initial[k]:R},{r/initial[k]:R},{error:R},{penetration:R}"));
                }
                var a=solvers[2];var b=solvers[3];
                for(int i=0;i<a.NodeCount;i++)
                {
                    var x=a.Position(i);var y=b.Position(i);var u=a.Velocity(i);var v=b.Velocity(i);
                    if(x.x!=y.x||x.y!=y.y||x.z!=y.z||u.x!=v.x||u.y!=v.y||u.z!=v.z)
                        throw new InvalidOperationException("Refined roof state mismatch");
                }
                for(int i=0;i<a.BeamCount;i++)if(a.IsBroken(i)!=b.IsBroken(i)||a.Failure(i).EnergyLoss!=b.Failure(i).EnergyLoss)
                    throw new InvalidOperationException("Refined roof fracture mismatch");
                for(int i=0;i<a.FaceContactCount;i++)if(a.FaceImpulseCount(i)!=b.FaceImpulseCount(i)||a.FaceImpulseMagnitude(i)!=b.FaceImpulseMagnitude(i))
                    throw new InvalidOperationException("Refined roof attribution mismatch");
                diff=Math.Max(diff,Math.Abs(a.ContactProjectionEnergy-b.ContactProjectionEnergy));
                if(diff>1e-6||Math.Abs(a.EnergyBalanceResidual()-b.EnergyBalanceResidual())>1e-6)
                    throw new InvalidOperationException("Refined roof energy mismatch");
                if(frame<30)foreach(var s in solvers)s.Step(1f/120,substeps,Vector3.zero);
            }
            for(int k=0;k<4;k++)
            {
                var m=k==1?models[0]:models[1];var s=solvers[k];
                double transfer=-18-s.Velocity(m.NodeCount).y*PanelCoupon.StrikerMass;
                long hits=s.NodeFaceImpulseCount(m.NodeCount);
                if(k==0?(hits!=0||Math.Abs(transfer)>.001):(hits==0||Math.Abs(transfer)<=1||dent[k]<=.0001))
                    throw new InvalidOperationException("Roof impact engagement");
                Console.WriteLine(FormattableString.Invariant($"VECTOR LAB REFINED ROOF | {modes[k]} {substeps} | transfer {Math.Abs(transfer):F4} Ns dent {dent[k]:F6} m gap {minGap[k]:F6} m hits {hits} | ledger {peak[k]:P3} raw {raw[k]:P3} diff {diff:R} J"));
            }
            var reference=solvers[2];var optimized=solvers[3];
            long expected=30L*substeps*4*optimized.FaceContactCount;
            long exact=optimized.DiscreteFaceGeometryQueries,rejected=optimized.DiscreteFaceBoundsRejected;
            long builds=optimized.FaceBoundsBuilds,reuses=optimized.FaceBoundsReuses,patch=optimized.PatchBoundsRejectedFaces;
            long pairs=optimized.FaceTravelPairChecks,certified=optimized.TravelGroupCertifiedPairs;
            Console.WriteLine($"VECTOR LAB ROOF WORKLOAD | combined {combined} {substeps} | expected {expected} reference {reference.DiscreteFaceGeometryQueries} exact {exact} rejected {rejected} builds {builds} reuse {reuses} patch {patch} patch reuse {optimized.PatchBoundsReuses} travel {pairs}/{certified}");
            if(reference.DiscreteFaceGeometryQueries!=expected||exact+rejected!=expected)
                throw new InvalidOperationException("Refined roof logical candidate closure");
            if(builds+reuses+patch!=expected)
                throw new InvalidOperationException("Refined roof cache accounting closure");
            if(combined)
            {
                // Whole-patch rejection can legitimately eliminate all
                // repeated triangle-bound lookups in localized roof impacts.
                if(patch<=0||optimized.PatchBoundsReuses<=0||certified<=0||
                    pairs+certified!=30L*substeps*optimized.UniqueFaceTravelPairs)
                    throw new InvalidOperationException("Combined roof optimization coverage");
            }
            else if(reuses<=0||patch!=0||certified!=0)
                throw new InvalidOperationException("Refined roof triangle cache coverage");
            csv.Flush();
        }
    }

    private static void RefinedCabinTopology()
    {
        var baseline=new RefinedFrontChassis();
        var m=new RefinedFrontChassis(refineCabinSkin:true);
        double mass=0;Vector3 center=Vector3.zero,oldCenter=Vector3.zero;
        for(int i=0;i<m.NodeCount;i++)
        {
            var n=m.Node(i);mass+=n.Mass;center+=n.Position*n.Mass;
            if(i<baseline.NodeCount)
            {
                var old=baseline.Node(i);oldCenter+=old.Position*old.Mass;
                if(n.Position.x!=old.Position.x||n.Position.y!=old.Position.y||n.Position.z!=old.Position.z||
                    ((i<43||i>=70)&&n.Mass!=old.Mass))
                    throw new InvalidOperationException("Cabin refinement changed retained node");
            }
        }
        if(m.NodeCount!=186||m.BeamCount!=714||m.BendCount!=165||m.CrushCount!=8||m.FaceCount!=1260||
            Math.Abs(mass-1500)>.001||(center-oldCenter).magnitude/1500>1e-5)
            throw new InvalidOperationException("Cabin refinement topology/mass");
        foreach(var panel in new[]{MultiPanelChassis.Panel.Roof,MultiPanelChassis.Panel.Left,MultiPanelChassis.Panel.Right})
        {
            var ids=new System.Collections.Generic.HashSet<int>();double panelMass=0;
            for(int y=0;y<5;y++)for(int x=0;x<5;x++)
            {
                int id=m.PanelNode(panel,x,y);
                if(!ids.Add(id)||(x%2==0&&y%2==0&&id!=MultiPanelChassis.Start(panel)+(y/2)*3+x/2))
                    throw new InvalidOperationException("Cabin panel mapping");
                panelMass+=m.Node(id).Mass;
            }
            if(Math.Abs(panelMass-13.5)>1e-5)throw new InvalidOperationException("Cabin panel mass");
            int internalLinks=0,mounts=0;
            for(int i=0;i<m.BeamCount;i++)
            {
                var b=m.Beam(i);
                if(ids.Contains(b.A)&&ids.Contains(b.B))internalLinks++;
                if((ids.Contains(b.A)&&b.B<43)||(ids.Contains(b.B)&&b.A<43))mounts++;
            }
            if(internalLinks!=72||mounts!=24)throw new InvalidOperationException("Cabin panel links/mounts");
            for(int i=0;i<96;i+=3)
            {
                int a=m.TriangleIndex(panel,i),b=m.TriangleIndex(panel,i+1),c=m.TriangleIndex(panel,i+2);
                if(!ids.Contains(a)||!ids.Contains(b)||!ids.Contains(c)||
                    Vector3.Dot(Vector3.Cross(m.Node(b).Position-m.Node(a).Position,m.Node(c).Position-m.Node(a).Position),
                        MultiPanelChassis.Outward(panel))<=0)
                    throw new InvalidOperationException("Cabin panel winding");
            }
        }
        // Preserve every non-replaced beam, including the 104 skin mounts.
        int index=0;
        for(int i=0;i<baseline.BeamCount;i++)
        {
            var a=baseline.Beam(i);
            if(a.A>=43&&a.A<70&&a.B>=43&&a.B<70&&(a.A-43)/9==(a.B-43)/9)continue;
            // Refined front links appear after retained coarse links in both models.
            var b=m.Beam(index++);
            if(a.A!=b.A||a.B!=b.B||a.Stiffness!=b.Stiffness||a.Damping!=b.Damping||
                a.YieldStrain!=b.YieldStrain||a.BreakStrain!=b.BreakStrain||a.PlasticRate!=b.PlasticRate||
                a.MaxPlasticStrain!=b.MaxPlasticStrain||a.TensionOnly!=b.TensionOnly)
                throw new InvalidOperationException("Cabin refinement changed retained link");
        }
        if(index!=498)throw new InvalidOperationException("Cabin retained beam count");
        var s=m.CreateSolver(optimized:true);
        if(s.FaceContactCount!=1260||s.FacePatchCount!=157)throw new InvalidOperationException("Cabin face group topology");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB REFINED CABIN TOPOLOGY PASS | nodes {m.NodeCount} beams {m.BeamCount} bends {m.BendCount} faces {m.FaceCount} mass {mass:F4} kg"));
    }

    private static void RefinedCabinImpact(int side,bool combined=false)
    {
        var m=new RefinedFrontChassis(refineCabinSkin:true);
        var a=m.CreateSolver(frontalWall:side==0,sideObstacle:side);
        var b=m.CreateSolverForPreset(combined?RefinedFrontChassis.SolverPreset.FastResearch:RefinedFrontChassis.SolverPreset.OptimizedSerial,
            frontalWall:side==0,sideObstacle:side);
        Vector3 v=side==0?Vector3.forward*3:Vector3.right*(side*3);
        foreach(var s in new[]{a,b})
            for(int i=0;i<m.NodeCount;i++)s.ApplyImpulse(i,v*m.Node(i).Mass);
        Vector3 p0=b.Momentum();double initial=b.AppliedImpulseWork;
        double peak=0,raw=0,diff=0;
        using var csv=new StreamWriter($"Logs/ResearchHarness/refined-cabin-impact-{side}{(combined?"-combined":"")}.csv");
        csv.WriteLine("time_s,wall_impulse_ns,crush_j,roof_hits,left_hits,right_hits,broken_beams,ledger_relative,raw_relative,momentum_error_ns,penetration_m");
        for(int frame=0;frame<24;frame++)
        {
            a.Step(1f/120,256,Vector3.zero);b.Step(1f/120,256,Vector3.zero);
            for(int i=0;i<m.NodeCount;i++)
            {
                var x=a.Position(i);var y=b.Position(i);var u=a.Velocity(i);var w=b.Velocity(i);
                if(x.x!=y.x||x.y!=y.y||x.z!=y.z||u.x!=w.x||u.y!=w.y||u.z!=w.z)
                    throw new InvalidOperationException("Refined cabin optimized state");
            }
            int broken=0;
            for(int i=0;i<m.BeamCount;i++)
            {
                if(a.IsBroken(i)!=b.IsBroken(i))throw new InvalidOperationException("Refined cabin fracture equivalence");
                if(b.IsBroken(i))broken++;
            }
            for(int i=0;i<b.FaceContactCount;i++)
                if(a.FaceImpulseCount(i)!=b.FaceImpulseCount(i)||a.FaceImpulseMagnitude(i)!=b.FaceImpulseMagnitude(i))
                    throw new InvalidOperationException("Refined cabin attribution");
            diff=Math.Max(diff,Math.Abs(a.ContactProjectionEnergy-b.ContactProjectionEnergy));
            double e=b.EnergyBalanceResidual(),momentum=(b.Momentum()-p0-b.ExternalContactImpulse).magnitude,
                penetration=b.MaximumContactPenetration();
            peak=Math.Max(peak,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(e+b.ContactProjectionEnergy)/initial);
            if(diff>1e-6||Math.Abs(a.EnergyBalanceResidual()-e)>1e-6||peak>=.05||raw>=.05||momentum>=3||penetration>=.002)
                throw new InvalidOperationException("Refined cabin numerical envelope");
            long Hits(MultiPanelChassis.Panel p)
            {
                long n=0;for(int y=0;y<5;y++)for(int x=0;x<5;x++)n+=b.NodeFaceImpulseCount(m.PanelNode(p,x,y));
                return n;
            }
            csv.WriteLine(FormattableString.Invariant($"{b.ElapsedTime:R},{b.ExternalContactImpulse.magnitude:R},{b.CrushAbsorbedWork():R},{Hits(MultiPanelChassis.Panel.Roof)},{Hits(MultiPanelChassis.Panel.Left)},{Hits(MultiPanelChassis.Panel.Right)},{broken},{e/initial:R},{(e+b.ContactProjectionEnergy)/initial:R},{momentum:R},{penetration:R}"));
        }
        if(b.ContactImpulseCount==0||b.ExternalContactImpulse.magnitude<=1||
            a.DiscreteFaceGeometryQueries!=b.DiscreteFaceGeometryQueries+b.DiscreteFaceBoundsRejected||b.FaceBoundsReuses==0)
            throw new InvalidOperationException("Refined cabin impact coverage");
        if(combined&&(b.PatchBoundsRejectedFaces<=0||b.TravelGroupCertifiedPairs<=0||
            b.FaceTravelPairChecks+b.TravelGroupCertifiedPairs!=24L*256*b.UniqueFaceTravelPairs||
            b.FaceBoundsBuilds+b.FaceBoundsReuses+b.PatchBoundsRejectedFaces!=24L*256*4*b.FaceContactCount))
            throw new InvalidOperationException("Combined cabin workload closure");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB REFINED CABIN IMPACT PASS | combined {combined} side {side} | impulse {b.ExternalContactImpulse.magnitude:F3} Ns | crush {b.CrushAbsorbedWork():F3} J | ledger {peak:P3} raw {raw:P3} diff {diff:R} J"));
    }

    private static void FrontPanelElasticAssay()
    {
        var coarse=new FrontPanelChassis();
        var refined=new RefinedFrontChassis();
        var matched=new RefinedFrontChassis(matchPanelElasticEnergy:true);
        using var csv=new StreamWriter("Logs/ResearchHarness/front-panel-elastic-assay.csv");
        csv.WriteLine("panel,field,mesh,axial_j,bending_j,total_j,axial_ratio_to_coarse,bending_ratio_to_coarse");
        foreach(var panel in new[]{FrontPanelChassis.Panel.Hood,FrontPanelChassis.Panel.Bumper})
        {
            int start=FrontPanelChassis.Start(panel);
            Vector3 origin=coarse.Node(start).Position;
            Vector3 u=(coarse.Node(start+2).Position-origin).normalized;
            Vector3 v=(coarse.Node(start+6).Position-origin).normalized;
            Vector3 normal=Vector3.Cross(u,v).normalized;
            float width=Vector3.Distance(origin,coarse.Node(start+2).Position);
            float length=Vector3.Distance(origin,coarse.Node(start+6).Position);
            if(width<=0||length<=0||Math.Abs(Vector3.Dot(u,v))>1e-5)
                throw new InvalidOperationException("Elastic assay requires rectangular front panel");
            foreach(string field in new[]{"extension_u","extension_v","shear","bend_u","bend_v"})
            {
                double baseAxial=0,baseBend=0;
                foreach(int mode in new[]{0,1,2})
                {
                    bool fine=mode>0;
                    var model=mode==2?matched:refined;
                    string mesh=mode==2?"5x5_matched":fine?"5x5":"3x3";
                    int n=fine?5:3;
                    var ids=new System.Collections.Generic.HashSet<int>();
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                        ids.Add(fine?model.PanelNode(panel,x,y):start+y*3+x);
                    Vector3 Rest(int i)=>fine?model.Node(i).Position:coarse.Node(i).Position;
                    Vector3 Deformed(int i)
                    {
                        var p=Rest(i);float x=Vector3.Dot(p-origin,u),y=Vector3.Dot(p-origin,v);
                        // 0.1% extension/shear; parabolic 2 mm centre deflection
                        // relative to the edge chord for pure bending probes.
                        switch(field)
                        {
                            case "extension_u":return p+u*(.001f*x);
                            case "extension_v":return p+v*(.001f*y);
                            case "shear":return p+u*(.001f*y);
                            case "bend_u":return p+normal*(.008f*(x/width)*(1-x/width));
                            default:return p+normal*(.008f*(y/length)*(1-y/length));
                        }
                    }
                    NodeBeamSolver.BeamSpec Beam(int i)=>fine?model.Beam(i):coarse.Beam(i);
                    double axial=0,bend=0;
                    int links=0,joints=0;
                    for(int i=0;i<(fine?model.BeamCount:coarse.BeamCount);i++)
                    {
                        var b=Beam(i);if(!ids.Contains(b.A)||!ids.Contains(b.B))continue;
                        double rest=Vector3.Distance(Rest(b.A),Rest(b.B)),extension=Vector3.Distance(Deformed(b.A),Deformed(b.B))-rest;
                        if(Math.Abs(extension/rest)>=b.YieldStrain)
                            throw new InvalidOperationException("Elastic assay exceeded yield");
                        axial+=.5*b.Stiffness*extension*extension;links++;
                    }
                    for(int i=0;i<(fine?model.BendCount:coarse.BendCount);i++)
                    {
                        var j=fine?model.Bend(i):coarse.Bend(i);
                        var a=Beam(j.LeftBeam);var b=Beam(j.RightBeam);
                        if(!ids.Contains(a.A)||!ids.Contains(a.B)||!ids.Contains(b.A)||!ids.Contains(b.B))continue;
                        int shared=a.A==b.A||a.A==b.B?a.A:a.B;
                        if(shared!=b.A&&shared!=b.B)throw new InvalidOperationException("Elastic assay joint");
                        int left=a.A==shared?a.B:a.A,right=b.A==shared?b.B:b.A;
                        var x=(Deformed(left)-Deformed(shared)).normalized;
                        var y=(Deformed(right)-Deformed(shared)).normalized;
                        bend+=.5*j.Stiffness*(x+y).sqrMagnitude;joints++;
                    }
                    if(links!=(fine?72:20)||joints!=(fine?30:6)||axial<=0||
                        double.IsNaN(axial+bend)||double.IsInfinity(axial+bend))
                        throw new InvalidOperationException("Elastic assay topology or energy");
                    if(field.StartsWith("bend")&&bend<=0)throw new InvalidOperationException("Elastic assay bending engagement");
                    if(!fine){baseAxial=axial;baseBend=bend;}
                    double axialRatio=axial/baseAxial,bendRatio=baseBend>1e-12?bend/baseBend:0;
                    if(mode==2&&(field.StartsWith("bend")?Math.Abs(bendRatio-1)>.005:Math.Abs(axialRatio-1)>.005))
                        throw new InvalidOperationException("Matched elastic coefficient envelope");
                    csv.WriteLine(FormattableString.Invariant($"{panel},{field},{mesh},{axial:R},{bend:R},{axial+bend:R},{axialRatio:R},{bendRatio:R}"));
                    Console.WriteLine(FormattableString.Invariant($"VECTOR LAB PANEL ELASTIC | {panel} {field} {mesh} | axial {axial:R} J bend {bend:R} J | ratios {axialRatio:F4}/{bendRatio:F4}"));
                }
            }
        }
    }

    private static void RefinedFrontResponse(bool sweep=false,bool matched=false)
    {
        var coarse=new IntegratedPowertrainChassis();
        using var csv=new StreamWriter(matched?"Logs/ResearchHarness/refined-front-elastic-matched-response.csv":sweep?"Logs/ResearchHarness/refined-front-bend-sensitivity.csv":"Logs/ResearchHarness/refined-front-response.csv");
        csv.WriteLine("mesh,front_bend_scale,speed_m_s,substeps,time_s,crush_work_j,peak_crush_m,engine_gap_m,hood_center_relative_y_m,fascia_center_relative_z_m,engine_momentum_z_ns,transmission_momentum_z_ns,wall_impulse_ns,engine_fascia_impulse_ns,max_front_mount_strain,intact_front_mounts,broken_beams,fracture_j,ledger_relative,raw_relative,momentum_error_ns,penetration_m");
        foreach(float speed in new[]{3f,4f})
        foreach(int substeps in new[]{256,512})
        foreach(float scale in matched?new[]{1f}:sweep?(substeps==256?new[]{0f,1f,2f,4f}:new[]{2f,4f}):new[]{0f,1f})
        {
            bool fine=scale>0;
            var refined=fine?new RefinedFrontChassis(scale,matched):null;
            var s=fine?refined.CreateSolver(true,true):coarse.CreateSolver(frontalWall:true,
                engineHood:true,engineUnderbody:true,engineFascia:true,rejectDiscreteFaceBounds:true,
                localFaceProjectionEnergy:true,localStaticSelfProjectionEnergy:true,cacheFaceTravel:true,cacheFaceBounds:true);
            NodeBeamSolver.NodeSpec Node(int i)=>fine?refined.Node(i):coarse.Node(i);
            for(int i=0;i<s.NodeCount;i++)s.ApplyImpulse(i,Vector3.forward*(speed*Node(i).Mass));
            Vector3 p0=s.Momentum();double energy=s.AppliedImpulseWork;
            double peakLedger=0,peakRaw=0,peakCompression=0,minGap=coarseGap(),peakHood=0,peakFascia=0,peakMount=0,first=-1;
            int intactMounts=32;
            double coarseGap()
            {
                Vector3 front=Vector3.zero,middle=Vector3.zero;
                for(int j=0;j<4;j++){front+=s.Position(28+j)*.25f;middle+=s.Position(14+j)*.25f;}
                Vector3 axis=(front-middle).normalized;float gap=float.PositiveInfinity;
                for(int i=IntegratedPowertrainChassis.EngineStart;i<IntegratedPowertrainChassis.TransmissionStart;i++)
                    gap=Mathf.Min(gap,Vector3.Dot(s.Position(i)-front,axis)-Node(i).Radius);
                return gap;
            }
            double Relative(FrontPanelChassis.Panel panel)
            {
                int center=FrontPanelChassis.Start(panel)+4;
                int[] anchors=panel==FrontPanelChassis.Panel.Hood?new[]{30,31,41,42}:new[]{39,40,41,42};
                Vector3 rest=Vector3.zero,current=Vector3.zero;
                foreach(int i in anchors){rest+=Node(i).Position*.25f;current+=s.Position(i)*.25f;}
                Vector3 axis=FrontPanelChassis.Outward(panel);
                return Vector3.Dot((s.Position(center)-current)-(Node(center).Position-rest),axis);
            }
            double MomentumZ(int start)
            {
                double sum=0;for(int i=start;i<start+8;i++)sum+=Node(i).Mass*s.Velocity(i).z;return sum;
            }
            for(int frame=0;frame<=36;frame++)
            {
                double e=s.EnergyBalanceResidual(),raw=e+s.ContactProjectionEnergy;
                peakLedger=Math.Max(peakLedger,Math.Abs(e)/energy);peakRaw=Math.Max(peakRaw,Math.Abs(raw)/energy);
                for(int i=0;i<s.CrushCount;i++)peakCompression=Math.Max(peakCompression,s.CrushCompression(i));
                double gap=coarseGap(),hood=Relative(FrontPanelChassis.Panel.Hood),fascia=Relative(FrontPanelChassis.Panel.Bumper);
                minGap=Math.Min(minGap,gap);peakHood=Math.Max(peakHood,Math.Abs(hood));peakFascia=Math.Max(peakFascia,Math.Abs(fascia));
                if(first<0&&s.ContactImpulseCount>0)first=s.ElapsedTime;
                double impulse=0;int broken=0;
                for(int i=0;i<s.FaceContactCount;i++)
                {
                    var f=s.FaceContactSpec(i);
                    if(f.Node>=IntegratedPowertrainChassis.EngineStart&&f.Node<IntegratedPowertrainChassis.TransmissionStart&&f.Patch==3)
                        impulse+=s.FaceImpulseMagnitude(i);
                }
                double fracture=0;intactMounts=0;
                for(int i=0;i<s.BeamCount;i++)
                {
                    if(s.IsBroken(i))broken++;
                    fracture+=s.Failure(i).EnergyLoss;
                    var link=fine?refined.Beam(i):coarse.Beam(i);
                    bool mount=(link.A>=70&&link.A<88&&link.B<43)||(link.B>=70&&link.B<88&&link.A<43);
                    if(mount&&!s.IsBroken(i))
                    {intactMounts++;peakMount=Math.Max(peakMount,Math.Abs(Vector3.Distance(s.Position(link.A),s.Position(link.B))/s.OriginalLength(i)-1));}
                }
                if(frame==0&&intactMounts!=32)throw new InvalidOperationException("Front mount topology");
                double momentum=(s.Momentum()-p0-s.ExternalContactImpulse).magnitude,penetration=s.MaximumContactPenetration();
                if(double.IsNaN(e)||double.IsInfinity(e)||momentum>=3||penetration>=.002||
                    peakLedger>=.05||peakRaw>=.05||gap<-.02||Math.Abs(fracture-s.FractureEnergyLoss)>.05)
                    throw new InvalidOperationException($"Refined response numerical envelope {fine}/{speed}/{substeps}/{frame}");
                csv.WriteLine(FormattableString.Invariant($"{(fine?"5x5":"3x3")},{scale},{speed},{substeps},{s.ElapsedTime:R},{s.CrushAbsorbedWork():R},{peakCompression:R},{gap:R},{hood:R},{fascia:R},{MomentumZ(IntegratedPowertrainChassis.EngineStart):R},{MomentumZ(IntegratedPowertrainChassis.TransmissionStart):R},{-s.ExternalContactImpulse.z:R},{impulse:R},{peakMount:R},{intactMounts},{broken},{fracture:R},{e/energy:R},{raw/energy:R},{momentum:R},{penetration:R}"));
                if(frame<36)s.Step(1f/120,substeps,Vector3.zero);
            }
            if(first<0||Math.Abs(first-.15/speed)>1.0/120+.001||s.CrushAbsorbedWork()<=100||s.CrushAbsorbedWork()>=energy)
                throw new InvalidOperationException("Refined response wall engagement");
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB {(matched?"REFINED ELASTIC MATCHED":sweep?"REFINED BEND SWEEP":"REFINED RESPONSE")} | {(fine?"5x5":"3x3")} scale {scale} {speed}m/s {substeps} | work {s.CrushAbsorbedWork():F2} J | compression {peakCompression:F5} m gap {minGap:F5} m | hood {peakHood:F5} m fascia {peakFascia:F5} m | mounts {intactMounts}/32 peak {peakMount:P3} | wall {-s.ExternalContactImpulse.z:F2} Ns | ledger {peakLedger:P3} raw {peakRaw:P3}"));
            csv.Flush();
        }
    }

    private static void RefinedFrontTopology()
    {
        var coarse=new IntegratedPowertrainChassis();
        var m=new RefinedFrontChassis();
        double mass=0;Vector3 cm=Vector3.zero,oldCm=Vector3.zero;
        for(int i=0;i<m.NodeCount;i++)
        {
            var n=m.Node(i);mass+=n.Mass;cm+=n.Position*n.Mass;
            if(i<coarse.NodeCount)
            {
                var old=coarse.Node(i);oldCm+=old.Position*old.Mass;
                if(n.Position.x!=old.Position.x||n.Position.y!=old.Position.y||n.Position.z!=old.Position.z||
                    ((i<70||i>=88)&&n.Mass!=old.Mass))
                    throw new InvalidOperationException("Original chassis node changed");
            }
        }
        if(Math.Abs(mass-1500)>.001||(cm-oldCm).magnitude/1500>1e-5)
            throw new InvalidOperationException("Refined front mass or centre of mass");
        foreach(var p in new[]{FrontPanelChassis.Panel.Hood,FrontPanelChassis.Panel.Bumper})
        {
            double panelMass=0;var ids=new System.Collections.Generic.HashSet<int>();
            for(int y=0;y<5;y++)for(int x=0;x<5;x++)
            {
                int i=m.PanelNode(p,x,y);panelMass+=m.Node(i).Mass;
                if(!ids.Add(i)||(x%2==0&&y%2==0&&i!=FrontPanelChassis.Start(p)+(y/2)*3+x/2))
                    throw new InvalidOperationException("Refined panel node map");
            }
            if(Math.Abs(panelMass-13.5)>1e-5)throw new InvalidOperationException("Refined panel mass");
            for(int j=0;j<96;j+=3)
            {
                int a=m.TriangleIndex(p,j),b=m.TriangleIndex(p,j+1),c=m.TriangleIndex(p,j+2);
                if(!ids.Contains(a)||!ids.Contains(b)||!ids.Contains(c)||
                    Vector3.Dot(Vector3.Cross(m.Node(b).Position-m.Node(a).Position,m.Node(c).Position-m.Node(a).Position),
                        FrontPanelChassis.Outward(p))<=0)
                    throw new InvalidOperationException("Refined triangle winding");
            }
        }
        // A bend-only parameter must not modify the retained skeleton or any axial link.
        var stiff=new RefinedFrontChassis(2);
        if(stiff.FrontBendScale!=2||stiff.NodeCount!=m.NodeCount||stiff.BeamCount!=m.BeamCount||
            stiff.BendCount!=m.BendCount||stiff.FaceCount!=m.FaceCount)throw new InvalidOperationException("Bend sensitivity topology");
        for(int i=0;i<m.BendCount;i++)
        {
            var x=m.Bend(i);var y=stiff.Bend(i);
            if(x.LeftBeam!=y.LeftBeam||x.RightBeam!=y.RightBeam||y.Stiffness!=x.Stiffness*(i<33?1:2))
                throw new InvalidOperationException("Bend sensitivity isolation");
        }
        for(int i=0;i<m.BeamCount;i++)
        {
            var x=m.Beam(i);var y=stiff.Beam(i);
            if(x.A!=y.A||x.B!=y.B||x.Stiffness!=y.Stiffness||x.Damping!=y.Damping||
                x.YieldStrain!=y.YieldStrain||x.BreakStrain!=y.BreakStrain||x.PlasticRate!=y.PlasticRate||
                x.MaxPlasticStrain!=y.MaxPlasticStrain||x.TensionOnly!=y.TensionOnly)
                throw new InvalidOperationException("Bend sensitivity modified axial link");
        }
        foreach(float invalid in new[]{0f,5f,float.NaN,float.PositiveInfinity})
        {
            bool rejected=false;
            try{new RefinedFrontChassis(invalid);}catch(ArgumentOutOfRangeException){rejected=true;}
            if(!rejected)throw new InvalidOperationException("Bend scale validation");
        }
        // The unchanged beams must retain all endpoints and material data.
        int index=0;
        for(int i=0;i<coarse.BeamCount;i++)
        {
            if((i>=305&&i<325)||(i>=341&&i<361))continue;
            var x=coarse.Beam(i);var y=m.Beam(index++);
            if(x.A!=y.A||x.B!=y.B||x.Stiffness!=y.Stiffness||x.Damping!=y.Damping||
                x.YieldStrain!=y.YieldStrain||x.BreakStrain!=y.BreakStrain||x.PlasticRate!=y.PlasticRate||
                x.MaxPlasticStrain!=y.MaxPlasticStrain||x.TensionOnly!=y.TensionOnly)
                throw new InvalidOperationException("Refined front retained beam mismatch");
        }
        if(index!=414)throw new InvalidOperationException("Refined front retained beam count");
        // Compare the two implementations of the refined topology, NOT
        // numerical equivalence of different mesh resolutions.
        var a0=m.CreateSolver(true,false);var b0=m.CreateSolver(true,true);
        foreach(var solver in new[]{a0,b0})
            for(int i=0;i<m.NodeCount;i++)solver.ApplyImpulse(i,Vector3.forward*(3*m.Node(i).Mass));
        double peak=0,raw=0,diff=0;
        for(int frame=0;frame<24;frame++)
        {
            a0.Step(1f/120,256,Vector3.zero);b0.Step(1f/120,256,Vector3.zero);
            for(int i=0;i<m.NodeCount;i++)
            {
                var x=a0.Position(i);var y=b0.Position(i);var u=a0.Velocity(i);var v=b0.Velocity(i);
                if(x.x!=y.x||x.y!=y.y||x.z!=y.z||u.x!=v.x||u.y!=v.y||u.z!=v.z)
                    throw new InvalidOperationException("Refined front state equivalence");
            }
            for(int i=0;i<m.BeamCount;i++)if(a0.IsBroken(i)!=b0.IsBroken(i))
                throw new InvalidOperationException("Refined front fracture equivalence");
            diff=Math.Max(diff,Math.Abs(a0.ContactProjectionEnergy-b0.ContactProjectionEnergy));
            double e=b0.EnergyBalanceResidual();
            peak=Math.Max(peak,Math.Abs(e)/b0.AppliedImpulseWork);
            raw=Math.Max(raw,Math.Abs(e+b0.ContactProjectionEnergy)/b0.AppliedImpulseWork);
            if(diff>1e-6||Math.Abs(a0.EnergyBalanceResidual()-e)>1e-6||peak>=.05||raw>=.05||
                b0.MaximumContactPenetration()>=.002||a0.FaceContactImpulseCount!=b0.FaceContactImpulseCount)
                throw new InvalidOperationException("Refined front numerical envelope");
        }
        if(b0.ContactImpulseCount==0||b0.FaceBoundsReuses==0||
            a0.DiscreteFaceGeometryQueries!=b0.DiscreteFaceGeometryQueries+b0.DiscreteFaceBoundsRejected)
            throw new InvalidOperationException("Refined front workload coverage");
        Console.WriteLine(FormattableString.Invariant($"VECTOR LAB REFINED FRONT PASS | nodes {m.NodeCount} beams {m.BeamCount} bends {m.BendCount} faces {m.FaceCount} mass {mass:F4} kg | ledger {peak:P3} raw {raw:P3} diff {diff:R} J"));
    }

    private static void PanelDensityScaling()
    {
        const int frames=12,substeps=64;
        using var csv=new StreamWriter("Logs/ResearchHarness/panel-density.csv");
        csv.WriteLine("grid,mode,nodes,beams,triangles,face_specs,substeps,frames,step_ms,ms_per_frame,allocated_bytes,geometry_queries,rejected,bounds_builds,bounds_reuses,bounds_invalidations,travel_pairs,velocity_evals,face_impulses,peak_ledger_relative,peak_raw_relative,max_projection_difference_j");
        foreach(int n in new[]{3,5,9,13})
        {
            int cells=n-1,panelNodes=n*n,spheres=cells*cells;
            float spacing=2f/cells,radius=.15f*spacing;
            var nodes=new System.Collections.Generic.List<NodeBeamSolver.NodeSpec>();
            var beams=new System.Collections.Generic.List<NodeBeamSolver.BeamSpec>();
            var faces=new System.Collections.Generic.List<NodeFaceContact.Spec>();
            int Id(int x,int y)=>y*n+x;
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
                nodes.Add(new NodeBeamSolver.NodeSpec(new Vector3(x*spacing,y*spacing,0),80f/panelNodes,
                    x==0||y==0||x==n-1||y==n-1));
            void Link(int a,int b)=>beams.Add(new NodeBeamSolver.BeamSpec(a,b,100,0,.15f,.9f,0,0));
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                if(x<cells)Link(Id(x,y),Id(x+1,y));
                if(y<cells)Link(Id(x,y),Id(x,y+1));
                if(x<cells&&y<cells)
                {Link(Id(x,y),Id(x+1,y+1));Link(Id(x+1,y),Id(x,y+1));}
            }
            for(int y=0;y<cells;y++)
            for(int x=0;x<cells;x++)
            {
                int query=nodes.Count;
                nodes.Add(new NodeBeamSolver.NodeSpec(new Vector3((x+.5f)*spacing,(y+.5f)*spacing,radius+.06f),
                    20f/spheres,false,radius));
                for(int yy=Math.Max(0,y-1);yy<=Math.Min(cells-1,y+1);yy++)
                for(int xx=Math.Max(0,x-1);xx<=Math.Min(cells-1,x+1);xx++)
                {
                    faces.Add(new NodeFaceContact.Spec(query,Id(xx,yy),Id(xx+1,yy),Id(xx+1,yy+1),patch:0));
                    faces.Add(new NodeFaceContact.Spec(query,Id(xx,yy),Id(xx+1,yy+1),Id(xx,yy+1),patch:0));
                }
            }
            if(faces.Count!=2*(3*cells-2)*(3*cells-2)||faces.Count>4096)
                throw new InvalidOperationException("Panel density topology");
            NodeBeamSolver Make(bool optimized)=>new NodeBeamSolver(nodes.ToArray(),beams.ToArray(),
                trackEnergy:true,surfaceContacts:faces.ToArray(),rejectDiscreteFaceBounds:optimized,
                localFaceProjectionEnergy:optimized,cacheFaceTravel:optimized,cacheFaceBounds:optimized);
            void Launch(NodeBeamSolver s)
            {
                for(int i=panelNodes;i<nodes.Count;i++)s.ApplyImpulse(i,Vector3.back*(2*nodes[i].Mass));
            }
            var a=Make(false);var b=Make(true);
            foreach(var solver in new[]{a,b})
            {
                Launch(solver);for(int frame=0;frame<4;frame++)solver.Step(1f/120,substeps,Vector3.zero);
                solver.Reset();Launch(solver);
            }
            long[] ticks=new long[2],allocated=new long[2];
            double[] peak=new double[2],raw=new double[2];
            double maxDifference=0;
            var variants=new[]{a,b};
            for(int frame=0;frame<frames;frame++)
            {
                for(int k=0;k<2;k++)
                {
                    var s=variants[k];long mem=GC.GetAllocatedBytesForCurrentThread();
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
                    s.Step(1f/120,substeps,Vector3.zero);
                    ticks[k]+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                    allocated[k]+=GC.GetAllocatedBytesForCurrentThread()-mem;
                    double e=s.EnergyBalanceResidual();
                    peak[k]=Math.Max(peak[k],Math.Abs(e)/s.AppliedImpulseWork);
                    raw[k]=Math.Max(raw[k],Math.Abs(e+s.ContactProjectionEnergy)/s.AppliedImpulseWork);
                    if(s.MaximumContactPenetration()>=.002||peak[k]>=.05||raw[k]>=.05)
                        throw new InvalidOperationException($"Panel density numerical envelope {n}/{k}");
                }
                for(int i=0;i<nodes.Count;i++)
                {
                    var x=a.Position(i);var y=b.Position(i);var u=a.Velocity(i);var v=b.Velocity(i);
                    if(x.x!=y.x||x.y!=y.y||x.z!=y.z||u.x!=v.x||u.y!=v.y||u.z!=v.z)
                        throw new InvalidOperationException($"Panel density state mismatch {n}/{frame}/{i}");
                    // Short fixture only: keep lateral motion small relative
                    // to the explicit one-ring candidate neighborhood.
                    var d=x-nodes[i].Position;
                    if(Math.Abs(d.x)>.25f*spacing||Math.Abs(d.y)>.25f*spacing)
                        throw new InvalidOperationException("Panel density neighborhood envelope");
                }
                maxDifference=Math.Max(maxDifference,Math.Abs(a.ContactProjectionEnergy-b.ContactProjectionEnergy));
                if(maxDifference>1e-6||Math.Abs(a.EnergyBalanceResidual()-b.EnergyBalanceResidual())>1e-6||
                    a.FaceContactImpulseCount!=b.FaceContactImpulseCount||a.FaceContactKineticLoss!=b.FaceContactKineticLoss)
                    throw new InvalidOperationException("Panel density ledger mismatch");
                for(int i=0;i<beams.Count;i++)if(a.IsBroken(i)||b.IsBroken(i))
                    throw new InvalidOperationException("Panel density unexpected fracture");
            }
            long expected=(long)faces.Count*4*frames*substeps;
            if(a.FaceContactImpulseCount==0||a.DiscreteFaceGeometryQueries!=expected||
                b.DiscreteFaceGeometryQueries+b.DiscreteFaceBoundsRejected!=expected||
                b.FaceBoundsBuilds+b.FaceBoundsReuses!=expected||b.FaceBoundsReuses==0||
                b.FaceTravelPairChecks>=a.FaceTravelPairChecks||b.FaceTravelVelocityEvaluations>=a.FaceTravelVelocityEvaluations)
                throw new InvalidOperationException("Panel density contact/workload closure");
            for(int k=0;k<2;k++)
            {
                var s=variants[k];double ms=ticks[k]*1000.0/System.Diagnostics.Stopwatch.Frequency;
                csv.WriteLine(FormattableString.Invariant($"{n},{(k==0?"reference":"optimized")},{s.NodeCount},{s.BeamCount},{2*spheres},{s.FaceContactCount},{substeps},{frames},{ms:R},{ms/frames:R},{allocated[k]},{s.DiscreteFaceGeometryQueries},{s.DiscreteFaceBoundsRejected},{s.FaceBoundsBuilds},{s.FaceBoundsReuses},{s.FaceBoundsInvalidations},{s.FaceTravelPairChecks},{s.FaceTravelVelocityEvaluations},{s.FaceContactImpulseCount},{peak[k]:R},{raw[k]:R},{maxDifference:R}"));
                Console.WriteLine(FormattableString.Invariant($"VECTOR LAB PANEL DENSITY | {n}x{n} {(k==0?"reference":"optimized")} nodes {s.NodeCount} beams {s.BeamCount} faces {s.FaceContactCount} | frame {ms/frames:F3} ms | allocated {allocated[k]} | queries {s.DiscreteFaceGeometryQueries} reused {s.FaceBoundsReuses} | ledger {peak[k]:P3} raw {raw[k]:P3} diff {maxDifference:R} J"));
            }
            csv.Flush();
        }
    }

    private static void IntegratedWorkloadBaseline()
    {
        const int frames=36;
        var model=new IntegratedPowertrainChassis();
        using var csv=new StreamWriter("Logs/ResearchHarness/integrated-workload.csv");
        {
            csv.WriteLine("case,substeps,frames,nodes,beams,bends,crush,face_specs,face_groups,step_ms,ms_per_frame,simulated_seconds_per_wall_second,allocated_bytes,discrete_geometry_queries,frozen_potential_evaluations,face_impulses,peak_ledger_relative,peak_raw_relative,peak_momentum_error_ns,bounds_rejection,bounds_rejected,local_energy,local_potential_evaluations,local_potential_terms,local_static_self,static_eval,static_terms,self_eval,self_terms,travel_cache,travel_pairs,travel_velocity_evals,bounds_cache,unique_triangles,bounds_builds,bounds_reuses,bounds_invalidations");
            foreach(string mode in new[]{"none","base","full"})
            foreach(int substeps in new[]{128,256})
            {
                // Warm the exact same workload with a fresh solver, then
                // measure a separate run. No CSV, construction or diagnostics
                // inside the timed Step calls.
                Measure(mode,substeps,false);
                Measure(mode,substeps,true);
                if(mode!="none"){Measure(mode,substeps,false,true);Measure(mode,substeps,true,true);}
                if(mode=="full"){Measure(mode,substeps,false,true,true);Measure(mode,substeps,true,true,true);
                    Measure(mode,substeps,false,true,true,true);Measure(mode,substeps,true,true,true,true);
                    Measure(mode,substeps,false,true,true,true,true);Measure(mode,substeps,true,true,true,true,true);
                    Measure(mode,substeps,false,true,true,true,true,true);Measure(mode,substeps,true,true,true,true,true,true);}
            }
        }
        void Measure(string mode,int substeps,bool record,bool reject=false,bool local=false,bool staticSelf=false,bool travelCache=false,bool boundsCache=false)
        {
            var s=model.CreateSolver(frontalWall:true,skinContact:mode!="none",firewall:mode!="none",
                engineHood:mode=="full",engineUnderbody:mode=="full",engineFascia:mode=="full",rejectDiscreteFaceBounds:reject,localFaceProjectionEnergy:local,localStaticSelfProjectionEnergy:staticSelf,cacheFaceTravel:travelCache,cacheFaceBounds:boundsCache);
            int expected=mode=="none"?0:mode=="base"?268:428;
            if(s.FaceContactCount!=expected)throw new InvalidOperationException("Workload topology mismatch");
            for(int i=0;i<model.NodeCount;i++)s.ApplyImpulse(i,Vector3.forward*(4*model.Node(i).Mass));
            Vector3 p0=s.Momentum();double initial=s.AppliedImpulseWork;
            long ticks=0,allocated=0;double peak=0,raw=0,momentum=0;
            for(int frame=0;frame<frames;frame++)
            {
                long before=GC.GetAllocatedBytesForCurrentThread();
                long start=System.Diagnostics.Stopwatch.GetTimestamp();
                s.Step(1f/120,substeps,Vector3.zero);
                ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
                double e=s.EnergyBalanceResidual();
                peak=Math.Max(peak,Math.Abs(e)/initial);
                raw=Math.Max(raw,Math.Abs(e+s.ContactProjectionEnergy)/initial);
                momentum=Math.Max(momentum,(s.Momentum()-p0-s.ExternalContactImpulse).magnitude);
                if(s.MaximumContactPenetration()>=.002)throw new InvalidOperationException("Workload penetration envelope");
            }
            long expectedQueries=(long)expected*4*frames*substeps;
            if(s.DiscreteFaceGeometryQueries+s.DiscreteFaceBoundsRejected!=expectedQueries||(!reject&&s.DiscreteFaceBoundsRejected!=0)||(reject&&s.DiscreteFaceBoundsRejected<=expectedQueries/2)||peak>=.05||raw>=.05||momentum>=3||s.ContactImpulseCount==0)
                throw new InvalidOperationException($"Workload verification failed: queries {s.DiscreteFaceGeometryQueries}/{expectedQueries}, ledger {peak:P3}, raw {raw:P3}, momentum {momentum:R}");
            long visits=(long)frames*substeps;
            if(s.FaceTravelPairChecks!=visits*(travelCache?s.UniqueFaceTravelPairs:expected*3L)||
                (!travelCache&&s.FaceTravelVelocityEvaluations!=visits*expected*4L)||
                (travelCache&&s.FaceTravelVelocityEvaluations>=visits*expected*4L))
                throw new InvalidOperationException("Travel guard workload accounting");
            if(boundsCache&&(s.FaceBoundsBuilds+s.FaceBoundsReuses!=expectedQueries||s.FaceBoundsReuses<=0||s.FaceBoundsInvalidations<=0))
                throw new InvalidOperationException("Shared bounds cache workload accounting");
            double ms=ticks*1000.0/System.Diagnostics.Stopwatch.Frequency;
            if(record)
            {
                csv.WriteLine(FormattableString.Invariant($"{mode},{substeps},{frames},{s.NodeCount},{s.BeamCount},{s.BendCount},{s.CrushCount},{s.FaceContactCount},{s.FacePatchCount},{ms:R},{ms/frames:R},{(frames/120.0)/(ms/1000):R},{allocated},{s.DiscreteFaceGeometryQueries},{s.FrozenPotentialEvaluations},{s.FaceContactImpulseCount},{peak:R},{raw:R},{momentum:R},{reject},{s.DiscreteFaceBoundsRejected},{local},{s.LocalFacePotentialEvaluations},{s.LocalFacePotentialTerms},{staticSelf},{s.LocalStaticPotentialEvaluations},{s.LocalStaticPotentialTerms},{s.LocalSelfPotentialEvaluations},{s.LocalSelfPotentialTerms},{travelCache},{s.FaceTravelPairChecks},{s.FaceTravelVelocityEvaluations},{boundsCache},{s.UniqueFaceBounds},{s.FaceBoundsBuilds},{s.FaceBoundsReuses},{s.FaceBoundsInvalidations}"));
                csv.Flush();
                Console.WriteLine(FormattableString.Invariant($"VECTOR LAB WORKLOAD | {mode} {substeps} bounds {reject} local {local} staticSelf {staticSelf} travel {travelCache} boundsCache {boundsCache} | step {ms:F2} ms frame {ms/frames:F3} ms | allocated {allocated} bytes | queries {s.DiscreteFaceGeometryQueries} rejected {s.DiscreteFaceBoundsRejected} potential {s.FrozenPotentialEvaluations} local eval {s.LocalFacePotentialEvaluations} terms {s.LocalFacePotentialTerms} static {s.LocalStaticPotentialEvaluations}/{s.LocalStaticPotentialTerms} travel pairs {s.FaceTravelPairChecks} velocities {s.FaceTravelVelocityEvaluations} triangle builds {s.FaceBoundsBuilds} reuses {s.FaceBoundsReuses} invalidations {s.FaceBoundsInvalidations} impulses {s.FaceContactImpulseCount} | ledger {peak:P3} raw {raw:P3}"));
            }
            s.Reset();
            if(s.DiscreteFaceGeometryQueries!=0||s.DiscreteFaceBoundsRejected!=0||s.FrozenPotentialEvaluations!=0||s.LocalFacePotentialEvaluations!=0||s.LocalFacePotentialTerms!=0||s.LocalStaticPotentialEvaluations!=0||s.LocalSelfPotentialEvaluations!=0||s.LocalStaticPotentialTerms!=0||s.LocalSelfPotentialTerms!=0||s.FaceTravelPairChecks!=0||s.FaceTravelVelocityEvaluations!=0||s.FaceBoundsBuilds!=0||s.FaceBoundsReuses!=0||s.FaceBoundsInvalidations!=0)
                throw new InvalidOperationException("Workload counters reset");
        }
    }
    private static void IntegratedBoundsEquivalence(bool local,bool staticSelf=false,bool travelCache=false,bool boundsCache=false)
    {
        var m=new IntegratedPowertrainChassis();
        foreach(string mode in new[]{"wall","side","offset","oblique","underbody","fascia"})
        foreach(int substeps in new[]{128,256})
        {
            NodeBeamSolver Make(bool reject,bool localEnergy,bool localStatic=false,bool cache=false,bool bounds=false)=>m.CreateSolver(frontalWall:mode=="wall",engineHood:true,
                engineUnderbody:true,engineFascia:true,sideObstacle:mode=="side"?-1:0,
                offsetFront:mode=="offset"?-1:0,obliqueWall:mode=="oblique"?-1:0,
                localizedUnderbodyObstacle:mode=="underbody",rejectDiscreteFaceBounds:reject,localFaceProjectionEnergy:localEnergy,localStaticSelfProjectionEnergy:localStatic,cacheFaceTravel:cache,cacheFaceBounds:bounds);
            var a=Make(local,staticSelf,travelCache,boundsCache);var b=Make(true,local,staticSelf,travelCache,boundsCache);
            Vector3 velocity=mode=="side"?Vector3.left*3:mode=="underbody"?Vector3.down*20:Vector3.forward*(mode=="wall"?6:3);
            if(mode=="fascia"){m.ReleaseEngine(a);m.ReleaseEngine(b);}
            for(int i=0;i<m.NodeCount;i++)
            {
                if(mode=="fascia"&&(i<IntegratedPowertrainChassis.EngineStart||i>=IntegratedPowertrainChassis.TransmissionStart))continue;
                a.ApplyImpulse(i,velocity*m.Node(i).Mass);b.ApplyImpulse(i,velocity*m.Node(i).Mass);
            }
            int frames=mode=="underbody"?8:36;
            double maxProjectionDifference=0;
            for(int frame=0;frame<frames;frame++)
            {
                a.Step(1f/120,substeps,Vector3.zero);b.Step(1f/120,substeps,Vector3.zero);
                for(int i=0;i<a.NodeCount;i++)
                    if(!Same(a.Position(i),b.Position(i))||!Same(a.Velocity(i),b.Velocity(i)))
                        throw new InvalidOperationException($"Bounds state mismatch {mode}/{substeps} frame {frame} node {i}");
                for(int i=0;i<a.BeamCount;i++)
                    if(a.IsBroken(i)!=b.IsBroken(i)||a.Failure(i).EnergyLoss!=b.Failure(i).EnergyLoss)
                        throw new InvalidOperationException("Bounds fracture mismatch");
                for(int i=0;i<a.FaceContactCount;i++)
                    if(a.FaceImpulseCount(i)!=b.FaceImpulseCount(i)||a.FaceImpulseMagnitude(i)!=b.FaceImpulseMagnitude(i)||
                        a.FaceKineticLoss(i)!=b.FaceKineticLoss(i)||!Same(a.FaceQueryImpulse(i),b.FaceQueryImpulse(i)))
                        throw new InvalidOperationException("Bounds contact attribution mismatch");
                maxProjectionDifference=Math.Max(maxProjectionDifference,Math.Abs(a.ContactProjectionEnergy-b.ContactProjectionEnergy));
                double tolerance=local?1e-6:0;
                if(Math.Abs(a.EnergyBalanceResidual()-b.EnergyBalanceResidual())>tolerance||maxProjectionDifference>tolerance||
                    a.CrushAbsorbedWork()!=b.CrushAbsorbedWork()||!Same(a.ExternalContactImpulse,b.ExternalContactImpulse)||
                    a.FrozenPotentialEvaluations+a.LocalFacePotentialEvaluations+a.LocalStaticPotentialEvaluations+a.LocalSelfPotentialEvaluations!=b.FrozenPotentialEvaluations+b.LocalFacePotentialEvaluations+b.LocalStaticPotentialEvaluations+b.LocalSelfPotentialEvaluations||
                    a.DiscreteFaceGeometryQueries+a.DiscreteFaceBoundsRejected!=b.DiscreteFaceGeometryQueries+b.DiscreteFaceBoundsRejected)
                    throw new InvalidOperationException("Bounds ledger/workload mismatch");
            }
            if(travelCache&&!boundsCache&&(b.FaceTravelPairChecks>=a.FaceTravelPairChecks||b.FaceTravelVelocityEvaluations>=a.FaceTravelVelocityEvaluations||maxProjectionDifference!=0))
                throw new InvalidOperationException("Travel cache equivalence/reduction");
            if(boundsCache&&(b.FaceBoundsBuilds+b.FaceBoundsReuses!=a.DiscreteFaceGeometryQueries+a.DiscreteFaceBoundsRejected||
                b.FaceBoundsReuses<=0||b.DiscreteFaceGeometryQueries!=a.DiscreteFaceGeometryQueries||
                b.FaceTravelPairChecks!=a.FaceTravelPairChecks||maxProjectionDifference!=0))
                throw new InvalidOperationException("Bounds cache equivalence/accounting");
            if(b.DiscreteFaceBoundsRejected==0)throw new InvalidOperationException("Bounds rejection not exercised");
            if(local&&b.LocalFacePotentialEvaluations>0&&b.LocalFacePotentialTerms>=b.LocalFacePotentialEvaluations*(b.BeamCount+b.CrushCount+b.BendCount+b.TwistCount))
                throw new InvalidOperationException("Local projection did not reduce element visits");
            Console.WriteLine($"VECTOR LAB {(boundsCache?"BOUNDS CACHE":travelCache?"TRAVEL CACHE":staticSelf?"LOCAL ALL ENERGY":local?"LOCAL ENERGY":"BOUNDS")} EQUIVALENCE PASS | {mode} {substeps} | exact {b.DiscreteFaceGeometryQueries}/{a.DiscreteFaceGeometryQueries} | rejected {b.DiscreteFaceBoundsRejected} | local eval {b.LocalFacePotentialEvaluations} terms {b.LocalFacePotentialTerms} | static {b.LocalStaticPotentialEvaluations}/{b.LocalStaticPotentialTerms} | travel pairs {b.FaceTravelPairChecks}/{a.FaceTravelPairChecks} velocities {b.FaceTravelVelocityEvaluations}/{a.FaceTravelVelocityEvaluations} | triangle builds {b.FaceBoundsBuilds} reuses {b.FaceBoundsReuses} invalidations {b.FaceBoundsInvalidations} | max projection difference {maxProjectionDifference:R} J");
        }
        static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
    }
    private static void BoundsPredicateChecks()
    {
        // Direct predicate checks are in this harness because the helper is
        // internal to the research assembly. Seeded inputs are reproducible.
        var rng=new Random(51023);
        int rejected=0,retained=0;
        for(int i=0;i<4096;i++)
        {
            var origin=new Vector3((float)(rng.NextDouble()*1990-995),
                (float)(rng.NextDouble()*1990-995),(float)(rng.NextDouble()*1990-995));
            var a=origin;
            var b=origin+new Vector3(1.2f,.2f,.1f);
            var c=origin+new Vector3(.1f,1.1f,.3f);
            var p=origin+new Vector3((float)(rng.NextDouble()*4-2),
                (float)(rng.NextDouble()*4-2),(float)(rng.NextDouble()*4-2));
            float radius=(float)(.02+rng.NextDouble()*.5);
            bool skip=NodeFaceContact.RejectDiscreteBounds(p,a,b,c,radius);
            var exact=NodeFaceContact.ClosestGeometry(p,a,b,c);
            if(skip)
            {
                rejected++;
                if(exact.Distance<=radius)
                    throw new InvalidOperationException("Bounds false rejection");
            }
            else retained++;
        }
        if(rejected==0||retained==0)throw new InvalidOperationException("Bounds predicate coverage");
        bool failed=false;
        try
        {
            NodeFaceContact.RejectDiscreteBounds(Vector3.up*5,Vector3.zero,Vector3.right,Vector3.right*2,.2f);
        }
        catch(InvalidOperationException){failed=true;}
        if(!failed)throw new InvalidOperationException("Bounds must not hide degenerate far triangle");
        if(NodeFaceContact.RejectDiscreteBounds(new Vector3(float.NaN,0,0),Vector3.zero,
            Vector3.right,Vector3.up,.2f))
            throw new InvalidOperationException("Nonfinite input must fall back to exact geometry");
        Console.WriteLine($"VECTOR LAB BOUNDS PREDICATE PASS | rejected {rejected} retained {retained} | degeneracy and nonfinite fallback");
    }
    private static void Check(string name,Action action)
    {
        try { action();Console.WriteLine($"PASS {name}"); }
        catch(Exception ex){failures++;Console.Error.WriteLine($"FAIL {name}: {ex}");}
    }
    private static void Diagnostic(StreamWriter csv,string mode,int substeps,int speed=4,int frames=12)
    {
        var model=new CasedPowertrainChassis();
        var s=model.CreateLongitudinalImpactSolver(true,mode!="open",mode=="force",mode=="velocity",mode=="predictive");
        model.Launch(s,Vector3.forward*speed);
        Vector3 initialMomentum=s.Momentum();
        double peakPenetration=0,peakMomentumError=0;
        double initial=s.AppliedImpulseWork,peak=0,raw=0,gap=model.EngineReferenceGap(s);
        string name=speed==4?$"{mode}-{substeps}":$"{mode}-{speed}mps-{substeps}";
        try
        {
            using(var trace=new StreamWriter($"Logs/ResearchHarness/{name}.csv"))
            {
                trace.WriteLine("time_s,gap_m,energy_residual_j,raw_residual_j,projection_j,material_j,drift_j,contact_j,crush_j,face_hits,velocity_rows,force_rows,max_penetration_m");
                for(int k=0;k<=frames*substeps;k++)
                {
                    double e=s.EnergyBalanceResidual(),unadjusted=e+s.ContactProjectionEnergy;
                    gap=Math.Min(gap,model.EngineReferenceGap(s));
                    peak=Math.Max(peak,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(unadjusted)/initial);
                    peakPenetration=Math.Max(peakPenetration,s.MaximumContactPenetration());
                    peakMomentumError=Math.Max(peakMomentumError,(s.Momentum()-initialMomentum-s.ExternalContactImpulse).magnitude);
                    if(k%substeps==0)
                        trace.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{model.EngineReferenceGap(s):R},{e:R},{unadjusted:R},{s.ContactProjectionEnergy:R},{s.ConstitutiveStageResidual:R},{s.DriftStageResidual:R},{s.ContactStageResidual:R},{s.CrushStageResidual:R},{s.FaceContactImpulseCount},{s.VelocityConstraintRows},{s.CoupledRestingRowCount},{s.MaximumContactPenetration():R}"));
                    if(k<frames*substeps)s.Step(1f/120/substeps,1,Vector3.zero);
                }
            }
            // The acceptance envelope is limited to these prescribed
            // localized fixtures, not arbitrary crash configurations.
            if(mode=="predictive"&&(substeps==128||substeps==256))
            {
                int broken=0;for(int i=0;i<s.BeamCount;i++)if(s.IsBroken(i))broken++;
                double gapLimit=speed==4?-.012:speed==6?-.018:-.025;
                if(!(peak<.02&&raw<.02&&gap>gapLimit&&s.FaceContactImpulseCount>0&&
                    peakMomentumError<1&&peakPenetration<.001&&broken==0&&
                    Math.Abs(s.StageResidualSum-s.EnergyBalanceResidual())<2))
                    throw new InvalidOperationException(FormattableString.Invariant(
                        $"Predictive envelope failed: ledger={peak:P4}, raw={raw:P4}, gap={gap:R}, momentum={peakMomentumError:R}, penetration={peakPenetration:R}, broken={broken}"));
                Console.WriteLine($"VECTOR LAB PREDICTIVE ENVELOPE PASS | {speed} m/s | {substeps} substeps");
            }
            WriteRow("RECORDED","");
            Console.WriteLine(FormattableString.Invariant($"DIAGNOSTIC {name} ledger={peak:P4} raw={raw:P4} gap={gap:F6} m stages={s.ConstitutiveStageResidual:F3}/{s.DriftStageResidual:F3}/{s.ContactStageResidual:F3}/{s.CrushStageResidual:F3} J | momentum={peakMomentumError:F3} Ns penetration={peakPenetration:F6} m"));
        }
        catch(Exception ex){WriteRow("ERROR",ex.Message);throw;}
        void WriteRow(string status,string error)
        {
            int broken=0;for(int i=0;i<s.BeamCount;i++)if(s.IsBroken(i))broken++;
            string gate=status=="ERROR"?"ERROR":peak<.02?"PASS":"FAIL";
            csv.WriteLine(FormattableString.Invariant($"{mode},{substeps},{status},{peak:R},{raw:R},{gap:R},{s.FaceContactImpulseCount},{s.FaceContactKineticLoss:R},{s.ContactProjectionEnergy:R},{s.ConstitutiveStageResidual:R},{s.DriftStageResidual:R},{s.ContactStageResidual:R},{s.CrushStageResidual:R},{s.StageResidualSum:R},\"{error.Replace("\"","\"\"")}\",{speed},{frames},{peakPenetration:R},{peakMomentumError:R},{broken},{gate}"));
            csv.Flush();
        }
    }
}
