#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // -vector-menu-check FOLDER -vector-menu-pictures: the pictures of the cars and maps for the menu.
    // Reads FOLDER/shots.txt, a line for each picture (tools/MenuPictures/shots.txt):
    //   name map car time weather C|W eye(3) look(3) lens
    // Lengths in metres; C: right, up and ahead of the car, W: of the map itself.
    public sealed partial class RefinedSkinPreview
    {
        private (Vector3 Eye,Vector3 Look,float Lens,bool World)? menuShoot;
        private bool ShootMenu(Vector3 center,Vector3 heading)
        {
            if(!menuShoot.HasValue)return false;
            var s=menuShoot.Value;heading.y=0;var turn=Quaternion.LookRotation(heading.normalized);
            drivingCamera.transform.position=transform.TransformPoint(s.World?s.Eye:center+turn*s.Eye);
            drivingCamera.transform.LookAt(transform.TransformPoint(s.World?s.Look:center+turn*s.Look));drivingCamera.fieldOfView=s.Lens;cameraSnap=true;return true;
        }
        private IEnumerator MenuPictures()
        {
            var args=Environment.GetCommandLineArgs();string folder=args[Array.IndexOf(args,MenuCheckFlag)+1];Application.runInBackground=true;
            while(Travelling)yield return null;
            gameSettings.SetGraphics(GraphicsPreset.Ultra);ApplyMenuSettings();
            foreach(string line in File.ReadAllLines(Path.Combine(folder,"shots.txt")))
            {
                var p=line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);if(p.Length!=13||p[0][0]=='#')continue;
                float N(int i)=>float.Parse(p[i],CultureInfo.InvariantCulture);
                gameSettings.LastMap=p[1];gameSettings.LastCar=p[2];gameSettings.LastTime=p[3];gameSettings.LastWeather=p[4];
                if(MapName(spatialMap)!=p[1]||carName!=p[2]){ChangeSceneBehindMenu();while(BuildingScene)yield return null;}
                FollowMenuSky();menuShoot=(new Vector3(N(6),N(7),N(8)),new Vector3(N(9),N(10),N(11)),N(12),p[5]=="W");
                // Shadows, exposure and reflections settle.
                for(int i=0;i<90;i++)yield return null;
                yield return MenuCheckPicture(folder,p[0]);
                Debug.Log(FormattableString.Invariant($"VECTOR LAB MENU PICTURE | {p[0]} car at {DrivingCenter} heading {DriveForward()}"));
            }
            Application.Quit(failed?1:0);
        }
    }
}
#endif
