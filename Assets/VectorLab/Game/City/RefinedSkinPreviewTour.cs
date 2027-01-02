#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace VectorLab.Research
{
    // The same places of the game again and again, to compare the picture before and after a change:
    //   -vector-render-tour <folder> [name,name,...]
    // Time stands still while a picture is taken: the traffic is where so many ticks have brought it, always the same.
    public sealed partial class RefinedSkinPreview
    {
        private sealed class Stop
        {
            public string Name,Place="Seoul";public SpatialMap Map=SpatialMap.City;public Vector3 Eye,Aim;public double Hour=SpatialSkyClock.DayHour,Rain;
            // From the driver's seat, beside the car or in the car park: eye and aim are then in the car's own frame, or from its street edge (x) and middle (z).
            public bool Seat,Car,Park;
            // In the cabin, in the frame of the car's own model, with the front wheels turned so far.
            public bool Cabin;public float Turned;
            // The eye goes this far first, as fast as a car at 150 km/h; how long the pictures took is written down.
            public Vector3 Fly;
            // The car lies on its side.
            public bool Rolled;
            // Somebody stands here and looks from the eye, as in the game.
            public Vector3? Person;
            // The eye swings about what it looks at and comes back; then nothing may go on changing.
            public bool Swing;
            // The first lamp of the map stands beside the car; the lamps throw no shadows.
            public bool Lamp,Plain;
            // What it costs to look into each of eight directions from there, one after the other. Only when asked for by name.
            public bool Round;
            // The eye turns in its place: see RefinedSkinPreviewTurns. Only when asked for by name.
            public bool Turns;
            // Tunnel camera preset index (>= 0) resolved dynamically from SpatialCityScenery.TunnelCamera.
            public int Tunnel=-1;
        }
        private static readonly Stop[] Stops=
        {
            // The big city: from high above, the road up the hill, the place at its top and where the old town begins.
            new Stop{Name="40-hill",Map=SpatialMap.Seoul,Eye=new Vector3(-14.85f,60,330),Aim=new Vector3(-50,60,800)},
            new Stop{Name="41-mouth",Map=SpatialMap.Seoul,Eye=new Vector3(-12,2.2f,436),Aim=new Vector3(-12,8,520)},
            new Stop{Name="42-climb",Map=SpatialMap.Seoul,Eye=new Vector3(120,75,560),Aim=new Vector3(60,30,680)},
            new Stop{Name="43-top",Map=SpatialMap.Seoul,Eye=new Vector3(-130,135,920),Aim=new Vector3(-66,118,845)},
            new Stop{Name="44-tower",Map=SpatialMap.Seoul,Eye=new Vector3(-108,107.8f,846),Aim=new Vector3(-70,124,850)},
            new Stop{Name="45-view",Map=SpatialMap.Seoul,Eye=new Vector3(-66,109,812),Aim=new Vector3(-20,60,400)},
            new Stop{Name="46-old-town",Map=SpatialMap.Seoul,Eye=new Vector3(470,45,60),Aim=new Vector3(760,0,120)},
            new Stop{Name="47-old-centre",Map=SpatialMap.Seoul,Eye=new Vector3(976,1.8f,60),Aim=new Vector3(974,3,130)},
            new Stop{Name="48-road-up",Map=SpatialMap.Seoul,Eye=new Vector3(229.5f,31.5f,800),Aim=new Vector3(222,35,870)},
            new Stop{Name="49-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(-108,107.8f,846),Aim=new Vector3(-84,109,858)},
            // The shopping street of the old town, made over with models; -vector-old-street shows it as it was.
            new Stop{Name="50-street",Map=SpatialMap.Seoul,Eye=new Vector3(907,2.3f,-59.4f),Aim=new Vector3(940,4.6f,-56)},
            new Stop{Name="51-street-front",Map=SpatialMap.Seoul,Eye=new Vector3(936,1.8f,-58.6f),Aim=new Vector3(921,4.6f,-70)},
            new Stop{Name="52-street-walk",Map=SpatialMap.Seoul,Eye=new Vector3(905.5f,1.75f,-51.4f),Aim=new Vector3(930,2.6f,-51.2f)},
            new Stop{Name="53-street-tree",Map=SpatialMap.Seoul,Eye=new Vector3(908.5f,1.7f,-58),Aim=new Vector3(913,4.6f,-53)},
            new Stop{Name="54-street-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(907,2.3f,-59.4f),Aim=new Vector3(940,4.6f,-56)},
            new Stop{Name="56-lane",Map=SpatialMap.Seoul,Eye=new Vector3(618,1.7f,-44),Aim=new Vector3(619.5f,4,0)},
            new Stop{Name="57-homes",Map=SpatialMap.Seoul,Eye=new Vector3(680,1.8f,-44),Aim=new Vector3(684,4,0)},
            new Stop{Name="58-offices",Map=SpatialMap.Seoul,Eye=new Vector3(1159,2.2f,-44),Aim=new Vector3(1163,5,10)},
            new Stop{Name="59-centre",Map=SpatialMap.Seoul,Eye=new Vector3(996,2,25),Aim=new Vector3(1040,5,28)},
            new Stop{Name="60-lanes",Map=SpatialMap.Seoul,Eye=new Vector3(630,1.7f,176),Aim=new Vector3(665,4,177.5f)},
            new Stop{Name="61-drive",Map=SpatialMap.Seoul,Eye=new Vector3(560,1.7f,23),Aim=new Vector3(600,2.5f,23.6f),Fly=new Vector3(830,0,0)},
            new Stop{Name="70-round-start",Map=SpatialMap.Seoul,Round=true,Car=true,Eye=new Vector3(0,2,-6),Aim=new Vector3(0,2,0)},
            new Stop{Name="71-round-avenue",Map=SpatialMap.Seoul,Round=true,Eye=new Vector3(-12,2.2f,200),Aim=new Vector3(-12,2.2f,260)},
            new Stop{Name="72-round-hill",Map=SpatialMap.Seoul,Round=true,Eye=new Vector3(-12,2.2f,436),Aim=new Vector3(-12,2.2f,520)},
            new Stop{Name="73-round-old-west",Map=SpatialMap.Seoul,Round=true,Eye=new Vector3(560,2,23),Aim=new Vector3(600,2,23)},
            new Stop{Name="74-round-old-centre",Map=SpatialMap.Seoul,Round=true,Eye=new Vector3(976,2,60),Aim=new Vector3(976,2,130)},
            new Stop{Name="75-round-old-street",Map=SpatialMap.Seoul,Round=true,Eye=new Vector3(907,2.3f,-58),Aim=new Vector3(940,2.3f,-58)},
            new Stop{Name="80-turn-start",Map=SpatialMap.Seoul,Turns=true,Car=true,Eye=new Vector3(0,2,-6),Aim=new Vector3(0,1.4f,6)},
            new Stop{Name="81-turn-avenue",Map=SpatialMap.Seoul,Turns=true,Eye=new Vector3(-12,2.2f,200),Aim=new Vector3(-12,2.2f,260)},
            new Stop{Name="82-turn-street",Map=SpatialMap.Seoul,Turns=true,Eye=new Vector3(907,2.3f,-59.4f),Aim=new Vector3(940,3,-56)},
            new Stop{Name="83-turn-lane",Map=SpatialMap.Seoul,Turns=true,Eye=new Vector3(618,1.7f,-44),Aim=new Vector3(619.5f,2.5f,0)},
            new Stop{Name="84-turn-store",Turns=true,Eye=new Vector3(-335,1.7f,-70),Aim=new Vector3(-318,2.6f,-55)},
            new Stop{Name="85-turn-dusk",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.EveningHour,Turns=true,Eye=new Vector3(907,2.3f,-59.4f),Aim=new Vector3(940,3,-56)},
            new Stop{Name="86-turn-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Turns=true,Eye=new Vector3(907,2.3f,-59.4f),Aim=new Vector3(940,3,-56)},
            new Stop{Name="87-turn-rain",Map=SpatialMap.Seoul,Rain=.8,Turns=true,Eye=new Vector3(907,2.3f,-59.4f),Aim=new Vector3(940,3,-56)},
            // The look of the big city as the player sees it, for comparing before and after: the boulevard, its trees, the shops, an estate, and other hours and weather.
            new Stop{Name="90-boulevard",Map=SpatialMap.Seoul,Car=true,Eye=new Vector3(0,2.1f,-6.4f),Aim=new Vector3(0,1.9f,4)},
            new Stop{Name="91-boulevard-walk",Map=SpatialMap.Seoul,Eye=new Vector3(8.4f,1.75f,40),Aim=new Vector3(9.2f,2.5f,66)},
            new Stop{Name="92-boulevard-tree",Map=SpatialMap.Seoul,Eye=new Vector3(9,1.7f,60),Aim=new Vector3(14,4,72)},
            new Stop{Name="93-boulevard-fronts",Map=SpatialMap.Seoul,Eye=new Vector3(2,1.8f,70),Aim=new Vector3(26,5,84)},
            new Stop{Name="94-estate",Map=SpatialMap.Seoul,Eye=new Vector3(-12,2.2f,200),Aim=new Vector3(-60,14,260)},
            new Stop{Name="95-boulevard-dusk",Map=SpatialMap.Seoul,Car=true,Hour=SpatialSkyClock.EveningHour,Eye=new Vector3(0,2.1f,-6.4f),Aim=new Vector3(0,1.9f,4)},
            new Stop{Name="96-boulevard-night",Map=SpatialMap.Seoul,Car=true,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(0,2.1f,-6.4f),Aim=new Vector3(0,1.9f,4)},
            new Stop{Name="97-boulevard-rain",Map=SpatialMap.Seoul,Car=true,Rain=.8,Eye=new Vector3(0,2.1f,-6.4f),Aim=new Vector3(0,1.9f,4)},
            new Stop{Name="98-boulevard-grey",Map=SpatialMap.Seoul,Car=true,Rain=.35,Eye=new Vector3(0,2.1f,-6.4f),Aim=new Vector3(0,1.9f,4)},
            new Stop{Name="99-seat",Map=SpatialMap.Seoul,Seat=true},
            // The great places of the centre, from where people see them, by day, at dusk, at night and in rain.
            new Stop{Name="A0-gate",Map=SpatialMap.Seoul,Eye=new Vector3(1873,2.2f,96),Aim=new Vector3(1880,9,154)},
            new Stop{Name="A1-gate-near",Map=SpatialMap.Seoul,Eye=new Vector3(1866,1.7f,130),Aim=new Vector3(1880,5.2f,148)},
            new Stop{Name="A2-haetae",Map=SpatialMap.Seoul,Eye=new Vector3(1896.5f,1.7f,136),Aim=new Vector3(1902,2,144.6f)},
            new Stop{Name="A3-gate-inside",Map=SpatialMap.Seoul,Eye=new Vector3(1880,1.7f,172),Aim=new Vector3(1880,7,202)},
            new Stop{Name="A4-throne",Map=SpatialMap.Seoul,Eye=new Vector3(1871,1.7f,222),Aim=new Vector3(1880,8.5f,268)},
            new Stop{Name="A5-pavilion",Map=SpatialMap.Seoul,Eye=new Vector3(1823.5f,1.9f,277),Aim=new Vector3(1802,6,298)},
            new Stop{Name="A8-throne-room",Map=SpatialMap.Seoul,Eye=new Vector3(1877.5f,5.1f,265.5f),Aim=new Vector3(1880.5f,6.6f,282)},
            new Stop{Name="A9-guard",Map=SpatialMap.Seoul,Eye=new Vector3(1883.5f,1.7f,143.9f),Aim=new Vector3(1885.0f,1.25f,146.4f)},
            new Stop{Name="C5-traveller",Map=SpatialMap.Seoul,Eye=new Vector3(1801,1.6f,-196),Aim=new Vector3(1790,1.2f,-193)},
            new Stop{Name="B6-lobby",Map=SpatialMap.Seoul,Eye=new Vector3(1824,1.8f,90),Aim=new Vector3(1817,2.4f,76)},
            new Stop{Name="C4-concourse",Map=SpatialMap.Seoul,Eye=new Vector3(1805,1.8f,-199),Aim=new Vector3(1779,5,-216)},
            new Stop{Name="A6-palace-above",Map=SpatialMap.Seoul,Eye=new Vector3(1835,52,84),Aim=new Vector3(1885,0,225)},
            new Stop{Name="A7-gate-eaves",Map=SpatialMap.Seoul,Eye=new Vector3(1893,1.7f,136),Aim=new Vector3(1886,12,150)},
            new Stop{Name="B0-hall",Map=SpatialMap.Seoul,Eye=new Vector3(1826,1.7f,-44),Aim=new Vector3(1822,13,28)},
            new Stop{Name="B1-hall-near",Map=SpatialMap.Seoul,Eye=new Vector3(1812,1.7f,8),Aim=new Vector3(1822,8,21)},
            new Stop{Name="B2-square",Map=SpatialMap.Seoul,Eye=new Vector3(1908,1.7f,-47),Aim=new Vector3(1921,6,-20)},
            new Stop{Name="B3-king",Map=SpatialMap.Seoul,Eye=new Vector3(1914,1.7f,22),Aim=new Vector3(1920,6,42)},
            new Stop{Name="B4-theatre",Map=SpatialMap.Seoul,Eye=new Vector3(1936,1.7f,-14),Aim=new Vector3(1950,10,24)},
            new Stop{Name="B5-centre-above",Map=SpatialMap.Seoul,Eye=new Vector3(1878,58,-105),Aim=new Vector3(1880,0,30)},
            new Stop{Name="C0-station",Map=SpatialMap.Seoul,Eye=new Vector3(1862,2.2f,-222),Aim=new Vector3(1814,9,-214)},
            new Stop{Name="C1-station-doors",Map=SpatialMap.Seoul,Eye=new Vector3(1822,1.7f,-222),Aim=new Vector3(1806,4,-210)},
            new Stop{Name="C2-old-station",Map=SpatialMap.Seoul,Eye=new Vector3(1836,1.7f,-306),Aim=new Vector3(1810,9,-292)},
            new Stop{Name="C3-old-near",Map=SpatialMap.Seoul,Eye=new Vector3(1822,1.7f,-284),Aim=new Vector3(1811,5,-296)},
            new Stop{Name="D0-university",Map=SpatialMap.Seoul,Eye=new Vector3(2231,1.7f,-326),Aim=new Vector3(2231.5f,14,-189)},
            new Stop{Name="D1-school",Map=SpatialMap.Seoul,Eye=new Vector3(2251,1.7f,170),Aim=new Vector3(2311,6,176)},
            new Stop{Name="D2-school-gate",Map=SpatialMap.Seoul,Eye=new Vector3(2163,1.7f,238),Aim=new Vector3(2172,5,300)},
            new Stop{Name="D3-metro-palace",Map=SpatialMap.Seoul,Eye=new Vector3(1917,1.7f,130),Aim=new Vector3(1922.3f,1.4f,139)},
            new Stop{Name="D4-metro-back",Map=SpatialMap.Seoul,Eye=new Vector3(1770,1.7f,-24),Aim=new Vector3(1779,1.4f,-28)},
            new Stop{Name="E0-gate-dusk",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.EveningHour,Eye=new Vector3(1873,2.2f,96),Aim=new Vector3(1880,9,154)},
            new Stop{Name="E1-gate-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(1873,2.2f,96),Aim=new Vector3(1880,9,154)},
            new Stop{Name="E2-gate-rain",Map=SpatialMap.Seoul,Rain=.8,Eye=new Vector3(1873,2.2f,96),Aim=new Vector3(1880,9,154)},
            new Stop{Name="E3-hall-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(1826,1.7f,-44),Aim=new Vector3(1822,13,28)},
            new Stop{Name="E4-square-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(1914,1.7f,22),Aim=new Vector3(1920,6,42)},
            new Stop{Name="E5-station-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(1862,2.2f,-222),Aim=new Vector3(1814,9,-214)},
            new Stop{Name="E6-throne-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(1871,1.7f,222),Aim=new Vector3(1880,8.5f,268)},
            // Through the districts, on foot and from above: what looks bare, repeated or unfinished.
            new Stop{Name="F00-east-school",Map=SpatialMap.Seoul,Eye=new Vector3(1520,1.7f,-250),Aim=new Vector3(1545,5,-225)},
            new Stop{Name="F01-east-shops",Map=SpatialMap.Seoul,Eye=new Vector3(1575,1.7f,-153),Aim=new Vector3(1600,6,-130)},
            new Stop{Name="F02-east-towers",Map=SpatialMap.Seoul,Eye=new Vector3(1690,1.7f,-62),Aim=new Vector3(1718,9,-90)},
            new Stop{Name="F03-east-north",Map=SpatialMap.Seoul,Eye=new Vector3(1690,1.7f,110),Aim=new Vector3(1718,7,140)},
            new Stop{Name="F04-east-homes",Map=SpatialMap.Seoul,Eye=new Vector3(1570,1.7f,232),Aim=new Vector3(1592,5,256)},
            new Stop{Name="F05-east-flats",Map=SpatialMap.Seoul,Eye=new Vector3(1570,1.7f,300),Aim=new Vector3(1600,12,335)},
            new Stop{Name="F06-flats-south",Map=SpatialMap.Seoul,Eye=new Vector3(2050,1.7f,-155),Aim=new Vector3(2080,8,-190)},
            new Stop{Name="F07-park",Map=SpatialMap.Seoul,Eye=new Vector3(2050,1.7f,112),Aim=new Vector3(2068,3,150)},
            new Stop{Name="F08-homes-north",Map=SpatialMap.Seoul,Eye=new Vector3(2050,1.7f,232),Aim=new Vector3(2072,5,256)},
            new Stop{Name="F09-shops-far",Map=SpatialMap.Seoul,Eye=new Vector3(2170,1.7f,-62),Aim=new Vector3(2196,6,-90)},
            new Stop{Name="F10-garden",Map=SpatialMap.Seoul,Eye=new Vector3(2170,1.7f,112),Aim=new Vector3(2190,3,150)},
            new Stop{Name="F11-homes-far",Map=SpatialMap.Seoul,Eye=new Vector3(2280,1.7f,-62),Aim=new Vector3(2300,5,-88)},
            new Stop{Name="F12-flats-far",Map=SpatialMap.Seoul,Eye=new Vector3(2280,1.7f,108),Aim=new Vector3(2300,12,70)},
            new Stop{Name="F13-homes-end",Map=SpatialMap.Seoul,Eye=new Vector3(2280,1.7f,300),Aim=new Vector3(2298,5,328)},
            new Stop{Name="F14-roofs-east",Map=SpatialMap.Seoul,Eye=new Vector3(1690,62,-125),Aim=new Vector3(1760,0,60)},
            new Stop{Name="F15-roofs-far",Map=SpatialMap.Seoul,Eye=new Vector3(2240,70,-60),Aim=new Vector3(2090,0,150)},
            new Stop{Name="F16-roofs-old",Map=SpatialMap.Seoul,Eye=new Vector3(700,48,0),Aim=new Vector3(850,0,95)},
            new Stop{Name="F17-gate-east",Map=SpatialMap.Seoul,Eye=new Vector3(2484,2.5f,112),Aim=new Vector3(2620,6,112)},
            new Stop{Name="F18-gate-west",Map=SpatialMap.Seoul,Eye=new Vector3(-644,2.5f,112),Aim=new Vector3(-780,6,112)},
            new Stop{Name="F19-edge-north",Map=SpatialMap.Seoul,Eye=new Vector3(1000,3,430),Aim=new Vector3(1050,10,520)},
            new Stop{Name="F20-edge-south",Map=SpatialMap.Seoul,Eye=new Vector3(1000,3,-370),Aim=new Vector3(1050,10,-460)},
            new Stop{Name="F21-from-high",Map=SpatialMap.Seoul,Eye=new Vector3(1700,130,-330),Aim=new Vector3(2150,0,150)},
            new Stop{Name="F22-shops-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(1575,1.7f,-153),Aim=new Vector3(1600,6,-130)},
            new Stop{Name="F23-homes-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(2280,1.7f,-62),Aim=new Vector3(2300,5,-88)},
            new Stop{Name="F24-towers-rain",Map=SpatialMap.Seoul,Rain=.8,Eye=new Vector3(1690,1.7f,-62),Aim=new Vector3(1718,9,-90)},
            new Stop{Name="F25-park-dusk",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.EveningHour,Eye=new Vector3(2050,1.7f,112),Aim=new Vector3(2068,3,150)},
            // Close up: the courts of an estate and the parks.
            new Stop{Name="G0-court-play",Map=SpatialMap.Seoul,Eye=new Vector3(-466f,1.8f,-325.5f),Aim=new Vector3(-472f,1.2f,-319f)},
            new Stop{Name="G1-court-train",Map=SpatialMap.Seoul,Eye=new Vector3(-458f,1.8f,-286f),Aim=new Vector3(-464f,1.2f,-293f)},
            new Stop{Name="G2-court-door",Map=SpatialMap.Seoul,Eye=new Vector3(-461f,1.7f,-321f),Aim=new Vector3(-466f,1.6f,-312f)},
            new Stop{Name="G3-court-sorting",Map=SpatialMap.Seoul,Eye=new Vector3(-377f,1.7f,-325f),Aim=new Vector3(-381f,1f,-318f)},
            new Stop{Name="G4-court-shelter",Map=SpatialMap.Seoul,Eye=new Vector3(-449f,1.8f,-326f),Aim=new Vector3(-455f,1.2f,-319f)},
            new Stop{Name="G5-park-flowers",Map=SpatialMap.Seoul,Eye=new Vector3(773f,1.7f,263f),Aim=new Vector3(781f,0.5f,257f)},
            new Stop{Name="G6-park-far",Map=SpatialMap.Seoul,Eye=new Vector3(1562f,1.8f,328f),Aim=new Vector3(1570f,1.2f,336f)},
            new Stop{Name="G7-court-night",Map=SpatialMap.Seoul,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(-461f,1.7f,-321f),Aim=new Vector3(-466f,1.6f,-312f)},
            new Stop{Name="H0-gable-near",Map=SpatialMap.Seoul,Eye=new Vector3(99f,9f,-334f),Aim=new Vector3(118f,11f,-325f)},
            new Stop{Name="H2-gable-roofs",Map=SpatialMap.Seoul,Eye=new Vector3(160f,30f,-162f),Aim=new Vector3(166f,14f,-123f)},
            new Stop{Name="55-street-far",Map=SpatialMap.Seoul,Eye=new Vector3(850,2,-61.6f),Aim=new Vector3(930,5,-60)},
            new Stop{Name="01-store",Eye=new Vector3(-335,1.7f,-70),Aim=new Vector3(-318,3.6f,-55)},
            new Stop{Name="02-avenue",Eye=new Vector3(-9.5f,1.7f,30),Aim=new Vector3(-13,2,45)},
            new Stop{Name="03-park",Eye=new Vector3(-50,1.7f,63),Aim=new Vector3(-50,1.1f,76)},
            new Stop{Name="04-tree",Eye=new Vector3(-50,1.7f,66),Aim=new Vector3(-46.5f,2.6f,71)},
            new Stop{Name="05-station",Eye=new Vector3(290,5,-66),Aim=new Vector3(268,1.8f,-39)},
            new Stop{Name="06-carpark",Eye=new Vector3(9.4f,1.6f,-13),Aim=new Vector3(8,1.2f,6),Park=true},
            new Stop{Name="07-seat",Seat=true},
            new Stop{Name="08-car",Car=true,Eye=new Vector3(-2.7f,.75f,4.1f),Aim=new Vector3(.1f,.25f,.9f)},
            // The paint: in rain, at dusk, close by, and on the cars of the town.
            new Stop{Name="08-car-rain",Car=true,Rain=.8,Eye=new Vector3(-2.7f,.75f,4.1f),Aim=new Vector3(.1f,.25f,.9f)},
            new Stop{Name="08-car-dusk",Car=true,Hour=SpatialSkyClock.EveningHour,Eye=new Vector3(-2.7f,.75f,4.1f),Aim=new Vector3(.1f,.25f,.9f)},
            new Stop{Name="08-lacquer",Car=true,Eye=new Vector3(-1.5f,.95f,2.6f),Aim=new Vector3(-.4f,.35f,1.4f)},
            new Stop{Name="08-lacquer-rain",Car=true,Rain=.8,Eye=new Vector3(-1.5f,.95f,2.6f),Aim=new Vector3(-.4f,.35f,1.4f)},
            new Stop{Name="12-parked",Eye=new Vector3(-335,1.7f,-70),Aim=new Vector3(-326,.7f,-62)},
            new Stop{Name="09-dirt",Map=SpatialMap.Meadow,Car=true,Eye=new Vector3(1.4f,.5f,4),Aim=new Vector3(1,0,12)},
            new Stop{Name="10-meadow",Map=SpatialMap.Meadow,Car=true,Eye=new Vector3(-6,1.2f,2),Aim=new Vector3(-24,.6f,22)},
            new Stop{Name="11-night",Hour=SpatialSkyClock.NightHour,Eye=new Vector3(-9.5f,1.7f,30),Aim=new Vector3(-13,2,45)},
            new Stop{Name="12-rain",Rain=.8,Eye=new Vector3(-335,1.7f,-70),Aim=new Vector3(-318,2.2f,-55)},
            new Stop{Name="13-shops",Eye=new Vector3(-184,1.7f,-150),Aim=new Vector3(-192,1.8f,-157)},
            new Stop{Name="14-towers",Eye=new Vector3(2,1.7f,20),Aim=new Vector3(-13,3.5f,40)},
            new Stop{Name="15-dusk",Hour=SpatialSkyClock.EveningHour,Eye=new Vector3(2,1.7f,-60),Aim=new Vector3(0,3,-20)},
            // Far away: along the avenue, from over the roofs, and along it at night.
            new Stop{Name="30-far",Eye=new Vector3(-3,2.4f,-60),Aim=new Vector3(0,2,100)},
            new Stop{Name="31-roofs",Eye=new Vector3(-20,75,-330),Aim=new Vector3(20,0,60)},
            new Stop{Name="32-far-night",Hour=SpatialSkyClock.NightHour,Eye=new Vector3(-20,60,-200),Aim=new Vector3(0,2,100)},
            new Stop{Name="17-cabin",Cabin=true,Eye=new Vector3(.02f,1.10f,-.42f),Aim=new Vector3(.10f,.72f,.66f)},
            new Stop{Name="18-wheel",Cabin=true,Turned=-7,Eye=new Vector3(-.10f,1.08f,-.10f),Aim=new Vector3(-.36f,.79f,.50f)},
            new Stop{Name="19-door",Cabin=true,Eye=new Vector3(.12f,1.06f,.10f),Aim=new Vector3(.84f,.68f,.24f)},
            new Stop{Name="20-cabin-night",Cabin=true,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(.02f,1.10f,-.42f),Aim=new Vector3(.10f,.72f,.66f)},
            new Stop{Name="16-night-rain",Hour=SpatialSkyClock.NightHour,Rain=.8,Eye=new Vector3(-184,1.7f,-150),Aim=new Vector3(-192,1.8f,-157)},
            new Stop{Name="21-rolled",Map=SpatialMap.Runway,Car=true,Rolled=true,Eye=new Vector3(3.4f,1.1f,-2.6f),Aim=new Vector3(0,.35f,0)},
            // The same garage from beside a red post and from its middle: the walls keep their colour.
            new Stop{Name="23-garage-post",Swing=true,Eye=new Vector3(261.1f,2.1f,-24.8f),Aim=new Vector3(252.4f,1.5f,-28),Person=new Vector3(256.6f,.9f,-26.5f)},
            new Stop{Name="24-garage-middle",Eye=new Vector3(258.6f,1.9f,-26.4f),Aim=new Vector3(252.4f,1.5f,-28),Person=new Vector3(256.6f,.9f,-26.5f)},
            new Stop{Name="27-swing",Car=true,Swing=true,Eye=new Vector3(-3.4f,.9f,-3.2f),Aim=new Vector3(-.2f,.1f,.3f),Person=new Vector3(0,0,0)},
            // The lamps at night, with and without their shadows: a flood lamp of the hangars brought to the car, and the street.
            new Stop{Name="28-yard",Map=SpatialMap.Runway,Car=true,Lamp=true,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(6,3.4f,-6),Aim=new Vector3(.8f,0,0)},
            new Stop{Name="28-yard-plain",Map=SpatialMap.Runway,Car=true,Lamp=true,Plain=true,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(6,3.4f,-6),Aim=new Vector3(.8f,0,0)},
            new Stop{Name="29-street-night",Car=true,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(-5.5f,2.4f,-5),Aim=new Vector3(-.8f,0,.3f)},
            new Stop{Name="29-street-plain",Car=true,Plain=true,Hour=SpatialSkyClock.NightHour,Eye=new Vector3(-5.5f,2.4f,-5),Aim=new Vector3(-.8f,0,.3f)},
            new Stop{Name="22-rolled-below",Map=SpatialMap.Runway,Car=true,Eye=new Vector3(-3.6f,1.0f,1.6f),Aim=new Vector3(0,.35f,0)},
            new Stop{Name="T1-mountain-tunnel",Map=SpatialMap.Seoul,Tunnel=0},
            new Stop{Name="T2-urban-tunnel",Map=SpatialMap.Seoul,Tunnel=1},
            new Stop{Name="T3-urban-tunnel-road",Map=SpatialMap.Seoul,Tunnel=2},
            new Stop{Name="T4-mountain-exit",Map=SpatialMap.Seoul,Tunnel=3},
            new Stop{Name="T5-overpass",Map=SpatialMap.Seoul,Tunnel=4},
        };
        private static readonly string[] Counted={"Draw Calls Count","Batches Count","SetPass Calls Count","Triangles Count","Shadow Casters Count","Used Textures Bytes","Render Textures Bytes","Video Memory Bytes","GC Allocated In Frame"};
        private System.Collections.IEnumerator Tour(string folder,string only)
        {
            Application.runInBackground=true;Directory.CreateDirectory(folder);showDrivingHud=false;int vsync=QualitySettings.vSyncCount;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            var wanted=only==null?null:new HashSet<string>(only.Split(','));int bad=0,shown=0;SpatialMap? ready=null;string readyAt=null;var stops=StopsGiven()??Stops;
            var recorders=new List<ProfilerRecorder>();foreach(string name in Counted)recorders.Add(ProfilerRecorder.StartNew(name=="GC Allocated In Frame"||name.EndsWith("Bytes",StringComparison.Ordinal)&&name[0]=='V'?ProfilerCategory.Memory:ProfilerCategory.Render,name));
            foreach(var stop in stops)
            {
                if(wanted!=null&&!wanted.Contains(stop.Name)&&!wanted.Contains(stop.Name.Substring(0,2))||wanted==null&&(stop.Round||stop.Turns))continue;
                if(ready!=stop.Map||readyAt!=stop.Place)
                {
                    readyAt=stop.Place;spatialMap=stop.Map;if(stop.Map==SpatialMap.Seoul)ChoosePlace(stop.Place);ResetPreview();PausePreview();for(int i=0;i<480;i++)StepDrivingForSmoke(false,false,false,0,null,null);
                    PausePreview();Refresh();ready=stop.Map;
                }
                if(stop.Rolled)LayDown();
                weather.Settle(stop.Rain>0?Weather.Rain:Weather.Clear);if(stop.Rain>0)weather.Set(SpatialWeather.FrontFor(stop.Rain),1,stop.Rain);
                hour=stop.Hour;WeatherJumped();SetHeadlights(WantsLamps);
                cameraMode=stop.Seat?RefinedDrivingHandling.CameraMode.Driver:RefinedDrivingHandling.CameraMode.Chase;cityFixed=!stop.Seat;
                cityEye=stop.Eye;cityAim=stop.Aim;if(stop.Tunnel==4&&SpatialCityScenery.OverpassCamera(out var oEye,out var oAim)){cityEye=oEye;cityAim=oAim;}else if(stop.Tunnel>=0&&SpatialCityScenery.TunnelCamera(stop.Tunnel,out var tEye,out var tAim)){cityEye=tEye;cityAim=tAim;}tourPerson=stop.Person;if(stop.Car&&stop.Person!=null)tourPerson=DrivingCenter+Vector3.Cross(Vector3.up,DrivingHeading)*-1.6f;
                if(stop.Car){var turn=Quaternion.LookRotation(new Vector3(DrivingHeading.x,0,DrivingHeading.z));cityEye=DrivingCenter+turn*stop.Eye;cityAim=DrivingCenter+turn*stop.Aim;if(MeadowActive)MeadowSpot();}
                if(stop.Park){var site=Array.Find(SpatialCityParking.Sites,s=>s.Tall);cityEye=site.At(stop.Eye.x,stop.Eye.z,SpatialCityParking.Height(0)+stop.Eye.y);cityAim=site.At(stop.Aim.x,stop.Aim.z,SpatialCityParking.Height(0)+stop.Aim.y);}
                steering=stop.Turned;if(stop.Cabin&&carView!=null){carView.Cabin(out var at,out var turned);cityEye=at+turned*stop.Eye;cityAim=at+turned*stop.Aim;}
                if(stop.Lamp&&mapLights.Count>0){mapLights[0].transform.position=DrivingCenter+new Vector3(-9,9.5f,2);mapLights[0].transform.rotation=Quaternion.LookRotation(new Vector3(1.4f,-1,0));}
                DaytimeRenderer.LampsShade(!stop.Plain);
                cameraSnap=true;
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-walk-benchmark")>=0)
                {
                    yield return WalkBenchmark(stop,folder);shown++;
                    continue;
                }
                // The sky, the exposure and everything that looks back at earlier frames settle.
                // Optional rear-light comparison with the same exposure and pose.
                bool checkBrake=stop.Car&&Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-tour-brake")>=0;
                float priorBrake=lastBrake;
                bool flash=checkBrake&&!controls.Hazards;
                if(checkBrake){lastBrake=1;if(flash)controls.ToggleHazards();}
                for(int i=0;i<150;i++)yield return null;
                double gpu=0,cpu=0;int told=0;float time=0;const int measured=60;
                for(int i=0;i<measured;i++)
                {
                    yield return null;time+=Time.unscaledDeltaTime;FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,frameTimings)>0&&frameTimings[0].gpuFrameTime>0){gpu+=frameTimings[0].gpuFrameTime;cpu+=frameTimings[0].cpuMainThreadFrameTime;told++;}
                }
                if(GraphicsMemory.Wanted)Debug.Log(stop.Name+"\n"+GraphicsMemory.Report());
                if(stop.Round&&CostsAsked() is string trials)yield return CompareCosts(stop.Name,trials);else if(stop.Round)yield return LookRound(stop.Name,recorders);
                if(stop.Fly!=Vector3.zero)yield return FlyAlong(stop.Name,stop.Fly);
                if(stop.Turns)yield return LookTurned(stop.Name,folder);
                if(stop.Swing)yield return SwingRound(stop.Name);
                WhatIsAt(stop.Name);
                yield return new WaitForEndOfFrame();
                var look=RenderCapture.Screen(Path.Combine(folder,stop.Name+".png")).Look;string fault=look.Fault(stop.Hour==SpatialSkyClock.NightHour);shown++;if(fault!=null)bad++;
                if(checkBrake){lastBrake=priorBrake;if(flash)controls.ToggleHazards();}
                var counts=new System.Text.StringBuilder();for(int i=0;i<Counted.Length;i++)if(recorders[i].Valid&&recorders[i].LastValue>0)counts.Append(FormattableString.Invariant($" {Counted[i].Replace(" Count","").Replace(" Bytes"," MB")} {(Counted[i].EndsWith("Bytes",StringComparison.Ordinal)?recorders[i].LastValue/1048576.0:recorders[i].LastValue):F0},"));
                Debug.Log(FormattableString.Invariant($"VECTOR LAB TOUR | {stop.Name} | {(fault==null?"good":"BAD: "+fault)} | {look} | frame ms {time*1000/measured:F2} gpu {gpu/Math.Max(1,told):F2} main {cpu/Math.Max(1,told):F2} |{counts}"));
            }
            foreach(var recorder in recorders)recorder.Dispose();QualitySettings.vSyncCount=vsync;
            Debug.Log(FormattableString.Invariant($"VECTOR LAB TOUR {(bad==0&&shown>0?"PASS":"FAIL")} | {shown} pictures, {bad} bad | {gameSettings.Graphics}, {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}"));
            Application.Quit(bad==0&&shown>0?0:1);
        }
        // -vector-render-tour <folder> 52 -vector-walk-benchmark -vector-graphics High
        // Repeat the same fixed-step walk. Keep allocations and image readbacks out of timed laps.
        private System.Collections.IEnumerator WalkBenchmark(Stop stop,string folder)
        {
            const int frames=360;
            var end=new WaitForEndOfFrame();
            var watch=new System.Diagnostics.Stopwatch();
            var wall=new double[frames];var times=new FrameTiming[frames];var collections=new int[frames];
            var faces=new int[frames];var reflected=Shader.PropertyToID("_VectorAroundNew");
            var other=Shader.PropertyToID("_VectorAroundBNew");
            var east=new VectorLab.Game.Traffic.TrafficVector(1,0);
            var hull=new FootWorld.Hull{At=east*900,HalfLength=2.45,HalfWidth=.96,Own=true};
            var rows=new System.Text.StringBuilder("lap,frame,ms,cpu,render,gpu,gc,face\n");
            for(int lap=0;lap<=4;lap++)
            {
                var player=new FootPlayer(default,0);var world=new FootWorld();
                var cam=new FootCamera();cam.Put(true);cam.Yaw=90;cam.Pitch=0;
                bool capture=lap==4;
                for(int j=-90;j<frames;j++)
                {
                    for(int tick=0;tick<2;tick++)
                    {
                        world.Gather(player.Position,hull);
                        player.Step(j>=0&&j<270?east:default,false,world);
                    }
                    var pos=stop.Eye+Vector3.right*(float)player.Position.X;
                    cam.Step(1f/60,pos-Vector3.up*1.6f,0,player.Speed,null,(x,z)=>0,pos);
                    cityEye=cam.Eye;cityAim=cam.Look;
                    yield return end;
                    double elapsed=watch.Elapsed.TotalMilliseconds;watch.Restart();
                    if(j<0)continue;
                    if(capture)
                    {
                        if(j%12==0||j>=336)RenderCapture.Screen(Path.Combine(folder,stop.Name+j+".png"));
                        continue;
                    }
                    wall[j]=elapsed;collections[j]=GC.CollectionCount(0);
                    faces[j]=(int)Mathf.Max(Shader.GetGlobalVector(reflected).w,Shader.GetGlobalVector(other).w);
                    FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,frameTimings)>0)times[j]=frameTimings[0];
                }
                if(capture)continue;
                for(int i=0;i<frames;i++)
                {
                    var t=times[i];
                    rows.Append(FormattableString.Invariant($"{lap},{i},{wall[i]:F3},{t.cpuMainThreadFrameTime:F3},{t.cpuRenderThreadFrameTime:F3},{t.gpuFrameTime:F3},{collections[i]},{faces[i]}\n"));
                }
                File.WriteAllText(Path.Combine(folder,stop.Name+".csv"),rows.ToString());
                Debug.Log($"WALK LAP {lap} {Screen.width}x{Screen.height} {DlssNow} {gameSettings.Graphics}");
            }
        }
        // -vector-tour-stops FILE: stops of one's own in the world, a line for each: name D|E|N place C|W eye(3) aim(3). C: seen from the car.
        private static Stop[] StopsGiven()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-tour-stops");if(at<0||at+1>=args.Length)return null;var list=new List<Stop>();
            foreach(string line in File.ReadAllLines(args[at+1]))
            {
                var p=line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);if(p.Length!=10||p[0][0]=='#')continue;float N(int i)=>float.Parse(p[i],System.Globalization.CultureInfo.InvariantCulture);
                list.Add(new Stop{Name=p[0],Map=SpatialMap.Seoul,Place=p[2],Car=p[3]=="C",Hour=p[1]=="N"?SpatialSkyClock.NightHour:p[1]=="E"?SpatialSkyClock.EveningHour:SpatialSkyClock.DayHour,Eye=new Vector3(N(4),N(5),N(6)),Aim=new Vector3(N(7),N(8),N(9))});
            }
            return list.ToArray();
        }
        // -vector-tour-pick x,y,x,y...: names the faces of the car behind these points of the 1920 by 1080 picture, the nearest first.
        private void WhatIsAt(string name)
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-tour-pick");if(at<0||at+1>=args.Length)return;
            var spots=args[at+1].Split(',');
            for(int s=0;s+1<spots.Length;s+=2)
            {
                float Number(string t)=>float.Parse(t,System.Globalization.CultureInfo.InvariantCulture);
                var ray=drivingCamera.ViewportPointToRay(new Vector3(Number(spots[s])/1920,1-Number(spots[s+1])/1080));var hits=new List<(float,string)>();
                foreach(var filter in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    var r=filter.GetComponent<MeshRenderer>();var mesh=filter.sharedMesh;if(r==null||mesh==null||!mesh.isReadable||!r.enabled||mesh.vertexCount>200000||(r.bounds.center-DrivingCenter).magnitude>5||!r.bounds.IntersectRay(ray))continue;
                    Vector3 o=filter.transform.InverseTransformPoint(ray.origin),d=filter.transform.InverseTransformVector(ray.direction);var v=mesh.vertices;var n=mesh.normals;var looks=r.sharedMaterials;
                    for(int k=0;k<mesh.subMeshCount;k++)
                    {
                        var t=mesh.GetTriangles(k);
                        for(int i=0;i<t.Length;i+=3)
                        {
                            Vector3 a=v[t[i]],e=v[t[i+1]]-a,f=v[t[i+2]]-a,h=Vector3.Cross(d,f);float det=Vector3.Dot(e,h);if(Mathf.Abs(det)<1e-14f)continue;
                            var q=o-a;float x=Vector3.Dot(q,h)/det;if(x<0||x>1)continue;var c=Vector3.Cross(q,e);float y=Vector3.Dot(d,c)/det;if(y<0||x+y>1)continue;float far=Vector3.Dot(f,c)/det;if(far<=0)continue;
                            hits.Add((far,FormattableString.Invariant($"\n  {far:F4} m {filter.name} / {(k<looks.Length&&looks[k]!=null?looks[k].name:"-")} face {Vector3.Cross(e,f).normalized:F2} normal {(n.Length>t[i]?n[t[i]]:default):F2} at {a:F3} {a+e:F3} {a+f:F3}")));
                        }
                    }
                }
                hits.Sort((a,b)=>a.Item1.CompareTo(b.Item1));var text=new System.Text.StringBuilder($"VECTOR LAB TOUR PICK | {name} {spots[s]},{spots[s+1]}");for(int i=0;i<Math.Min(6,hits.Count);i++)text.Append(hits[i].Item2);Debug.Log(text);
            }
        }
        private System.Collections.IEnumerator LookRound(string name,List<ProfilerRecorder> recorders)
        {
            var eye=cityEye;var way=cityAim-cityEye;
            for(int k=0;k<8;k++)
            {
                cityAim=eye+Quaternion.Euler(0,k*45,0)*way;float turned=0;for(int i=0;i<24;i++){yield return null;turned=Mathf.Max(turned,Time.unscaledDeltaTime*1000);}
                double gpu=0,main=0,render=0,sum=0;int told=0;var markers=FrameMarkers.FromCommandLine();
                for(int i=0;i<36;i++)
                {
                    yield return null;sum+=Time.unscaledDeltaTime*1000;markers?.Frame();FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,frameTimings)>0&&frameTimings[0].gpuFrameTime>0){gpu+=frameTimings[0].gpuFrameTime;main+=frameTimings[0].cpuMainThreadFrameTime-frameTimings[0].cpuMainThreadPresentWaitTime;render+=frameTimings[0].cpuRenderThreadFrameTime;told++;}
                }
                var d=(cityAim-eye).normalized;string counts="";for(int i=0;i<Counted.Length;i++)if(recorders[i].Valid&&recorders[i].LastValue>0)counts+=FormattableString.Invariant($" {Counted[i].Replace(" Count","").Replace(" Bytes"," MB")} {(Counted[i].EndsWith("Bytes",StringComparison.Ordinal)?recorders[i].LastValue/1048576.0:recorders[i].LastValue):F0}");
                Debug.Log(FormattableString.Invariant($"VECTOR LAB TOUR ROUND | {name} | towards {d.x:F1} {d.z:F1} | ms {sum/36:F2} gpu {gpu/Math.Max(1,told):F2} main {main/Math.Max(1,told):F2} render {render/Math.Max(1,told):F2}, longest while turning {turned:F0} | card holds {(VideoMemory.Look(out var held)?held.Used/1048576.0:0):F0} MB, computer {VideoMemory.Outside/1048576.0:F0} MB |{counts}"));
                if(markers!=null){Debug.Log(markers.Report());markers.Dispose();}
            }
            cityAim=eye+way;
        }
        // Swings the eye round and back, and tells how much the still picture then goes on changing: at most in one frame, and in all.
        private System.Collections.IEnumerator FlyAlong(string name,Vector3 way)
        {
            var eye=cityEye;var aim=cityAim;var times=new List<float>();float gone=0,far=way.magnitude;string late="";
            while(gone<far)
            {
                yield return null;float dt=Time.unscaledDeltaTime;times.Add(dt*1000);if(dt>.033f)late+=FormattableString.Invariant($" {dt*1000:F0} at {gone:F0} m");
                gone=Mathf.Min(far,gone+Mathf.Min(dt,.1f)*41.7f);cityEye=eye+way*(gone/far);cityAim=aim+way*(gone/far);
            }
            times.Sort();int n=times.Count;double sum=0;foreach(float t in times)sum+=t;
            Debug.Log(FormattableString.Invariant($"VECTOR LAB TOUR FLY | {name} | {far:F0} m, {n} pictures, ms mean {sum/n:F2} p50 {times[n/2]:F2} p95 {times[n*95/100]:F2} p99 {times[n*99/100]:F2} longest {times[n-1]:F2} | over 33 ms:{(late==""?" none":late)}"));
        }
        private System.Collections.IEnumerator SwingRound(string name)
        {
            var size=new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){useMipMap=true,autoGenerateMips=false};
            var end=new WaitForEndOfFrame();var home=cityEye;byte[] first=null,before=null;float step=0,all=0;int late=0,where=0,wide=1;byte[] jumped=null;
            for(int turn=0;turn<2;turn++)
            {
                for(int i=1;i<=60;i++){float a=Mathf.Sin(i/60f*Mathf.PI)*55;cityEye=cityAim+Quaternion.Euler(0,a,0)*(home-cityAim);yield return null;}
                cityEye=home;first=before=null;
                // The picture of the last frames fades out of the smoothing first.
                for(int i=0;i<20;i++)yield return null;
                for(int i=0;i<60;i++)
                {
                    yield return end;ScreenCapture.CaptureScreenshotIntoRenderTexture(size);size.GenerateMips();
                    var asked=UnityEngine.Rendering.AsyncGPUReadback.Request(size,5,TextureFormat.RGBA32);asked.WaitForCompletion();if(asked.hasError)break;var now=asked.GetData<byte>().ToArray();
                    if(first==null)first=now;else
                    {
                        wide=asked.width;int spot=0;
                        float Most(byte[] a){float most=0;for(int k=0;k<now.Length;k+=4){float d=(Math.Abs(now[k]-a[k])+Math.Abs(now[k+1]-a[k+1])+Math.Abs(now[k+2]-a[k+2]))/3f;if(d>most){most=d;spot=k/4;}}return most;}
                        float s=Most(before);if(s>step){step=s;late=i;where=spot;}
                        jumped??=new byte[now.Length/4];for(int k=0;k<jumped.Length;k++){int d=(Math.Abs(before[k*4]-now[k*4])+Math.Abs(before[k*4+1]-now[k*4+1])+Math.Abs(before[k*4+2]-now[k*4+2]))/3;if(d>jumped[k])jumped[k]=(byte)d;}all=Mathf.Max(all,Most(first));
                    }
                    before=now;
                }
            }
            size.Release();Destroy(size);Debug.Log(FormattableString.Invariant($"VECTOR LAB TOUR | {name} after a swing | jumps {step:F1} of 255 at frame {late}, changes {all:F1} in all, most at {(where%wide+.5f)/wide:F2} from the left and {1-(where/wide+.5f)*wide/(float)(jumped==null?1:jumped.Length):F2} from the bottom"));
            // The largest jump of every place in all these frames: leaves in the wind, but no paint and no glass.
            if(jumped!=null){var map=new System.Text.StringBuilder("VECTOR LAB TOUR SWING "+name);for(int k=0;k<jumped.Length;k++){if(k%wide==0)map.Append('\n');map.Append(jumped[k]>9?'#':jumped[k]<1?'.':(char)('0'+jumped[k]));}Debug.Log(map.ToString());}
        }
        // Throws the car up and turns it about its length, then waits until it lies.
        private void LayDown()
        {
            var body=spatialSession.Rig.Solver;var way=DrivingHeading;
            for(int t=0;t<12;t++)
            {
                var m=spatialSession.Center;for(int i=0;i<body.NodeCount;i++){float k=body.InverseNodeMass(i);if(k>0)body.ApplyImpulse(i,(Vector3.up*3.2f+Vector3.Cross(way*-2.2f,body.Position(i)-m))*(1/(k*12)));}
                StepDrivingForSmoke(false,false,false,0,null,null);
            }
            for(int t=0;t<600;t++)StepDrivingForSmoke(false,false,true,0,null,null);
            PausePreview();Refresh();
        }
        // Eyes on uneven land stay above it.
        private void MeadowSpot()
        {
            float over=cityEye.y-DrivingCenter.y+.45f,aim=cityAim.y-DrivingCenter.y+.45f;
            cityEye.y=(float)SpatialMeadow.Height(cityEye.x,cityEye.z,out _,out _)+over;cityAim.y=(float)SpatialMeadow.Height(cityAim.x,cityAim.z,out _,out _)+aim;
        }
    }
}
#endif
