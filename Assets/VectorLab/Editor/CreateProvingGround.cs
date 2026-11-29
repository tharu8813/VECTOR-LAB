using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace VectorLab
{
    public static class CreateProvingGround
    {
        public const string ScenePath = "Assets/VectorLab/ProvingGround.unity";
        private const string Generated = "Assets/VectorLab/TrackAssets";

        [System.Serializable]
        private sealed class SedanModel
        {
            public Vector3[] vertices;
            public SedanPanel[] panels;
        }

        [System.Serializable]
        private sealed class SedanPanel
        {
            public Color color;
            public int[] indices;
        }

        public static void Generate()
        {
            if (File.Exists(ScenePath))
                throw new System.InvalidOperationException("Proving Ground scene already exists.");

            AssetDatabase.CreateFolder("Assets/VectorLab", "TrackAssets");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.50f, .55f, .62f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.54f, .66f, .73f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 430f;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .93f, .80f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(43f, -36f, 0f);

            CreateTrack();
            var car = CreateCar();
            var camera = new GameObject("Chase Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.fieldOfView = 57f;
            camera.farClipPlane = 520f;
            camera.transform.position = car.transform.position + new Vector3(0f, 4f, -8f);
            camera.transform.LookAt(car.transform.position + Vector3.forward * 2f);

            var session = new GameObject("Test Session").AddComponent<ProvingGround>();
            session.Car = car;
            session.ChaseCamera = camera;
            RenderPipelineSetup.ApplySceneLighting(scene, sun, camera);
            CreateHud(session);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Vector Lab";
            PlayerSettings.productName = "Vector Lab";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            AssetDatabase.SaveAssets();
        }

        private static void CreateTrack()
        {
            var asphalt = Material("Asphalt", new Color(.20f, .23f, .25f));
            var lane = Material("Lane Paint", new Color(.85f, .86f, .78f));
            var terrain = Material("Verge", new Color(.34f, .39f, .32f));
            var concrete = Material("Concrete", new Color(.57f, .60f, .61f));
            var warning = Material("Safety Orange", new Color(.90f, .35f, .10f));
            var track = new GameObject("Proving Ground").transform;
            Cube("Runoff", track, new Vector3(0f, -.65f, 47f), new Vector3(840f, 1f, 840f), terrain, true);
            Cube("Test Pad", track, new Vector3(0f, -.2f, 45f), new Vector3(99f, .4f, 285f), asphalt, true);

            foreach (float x in new[] { -35f, 0f, 18f, 35f })
            {
                foreach (float edge in new[] { -3.5f, 3.5f })
                    Cube("Edge Line", track, new Vector3(x + edge, .005f, 43f), new Vector3(.10f, .01f, 154f), lane);
                for (int z = -32; z < 120; z += 8)
                    Cube("Centre Dash", track, new Vector3(x, .005f, z), new Vector3(.09f, .01f, 3f), lane);
            }

            foreach (float x in new[] { 0f, 18f })
            {
                float width = x == 0f ? 12f : 10f;
                Cube("Concrete Barrier", track, new Vector3(x, 1.3f, 75f), new Vector3(width, 2.6f, 1.3f), concrete, true);
                for (float stripe = -width / 2f + .5f; stripe < width / 2f; stripe += 1f)
                {
                    var panel = Cube("Barrier Marking", track, new Vector3(x + stripe, 1.9f, 74.345f),
                        new Vector3(.3f, .66f, .01f), warning);
                    panel.transform.localRotation = Quaternion.Euler(0f, 0f, -32f);
                }
            }

            for (int index = 0; index < 9; index++)
            {
                float x = 35f + (index % 2 == 0 ? -1.8f : 1.8f);
                var marker = Cube("Slalom Marker", track, new Vector3(x, .28f, 12f + index * 8f),
                    new Vector3(.32f, .56f, .32f), warning, true);
                var body = marker.AddComponent<Rigidbody>();
                body.mass = 6f;
                body.linearDamping = 1f;
            }
        }

        private static SedanDynamics CreateCar()
        {
            var root = new GameObject("Vector Sedan") { layer = 2 };
            root.transform.position = ProvingGround.Starts[0];
            var car = root.AddComponent<SedanDynamics>();
            car.Body = root.GetComponent<Rigidbody>();
            car.Body.mass = 1500f;
            car.Body.centerOfMass = new Vector3(0f, .04f, .08f);
            car.Body.interpolation = RigidbodyInterpolation.Interpolate;
            car.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, -.05f, 0f);
            collider.size = new Vector3(1.79f, .59f, 4.45f);
            var roof = root.AddComponent<BoxCollider>();
            roof.center = new Vector3(0f, .43f, -.22f);
            roof.size = new Vector3(1.30f, .48f, 1.96f);

            var source = JsonUtility.FromJson<SedanModel>(File.ReadAllText("Assets/VectorLab/Sedan.json"));
            var mesh = new Mesh { name = "Vector Sedan", vertices = source.vertices, subMeshCount = source.panels.Length };
            var materials = new Material[source.panels.Length];
            for (int index = 0; index < materials.Length; index++)
            {
                mesh.SetTriangles(source.panels[index].indices, index);
                materials[index] = Material($"Sedan Paint {index}", source.panels[index].color, .42f);
            }
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, $"{Generated}/Sedan.asset");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = materials;

            var rubber = Material("Rubber", new Color(.062f, .067f, .072f));
            var alloy = Material("Alloy", new Color(.45f, .50f, .54f), .5f);
            car.Wheels = new WheelCollider[4];
            car.WheelMeshes = new Transform[4];
            for (int index = 0; index < 4; index++)
            {
                int side = index % 2 == 0 ? -1 : 1;
                string name = new[] { "FL", "FR", "RL", "RR" }[index];
                var mount = new GameObject(name + " Suspension") { layer = 2 };
                mount.transform.SetParent(root.transform, false);
                mount.transform.localPosition = new Vector3(.79f * side, -.04f, index < 2 ? 1.24f : -1.24f);
                var wheel = mount.AddComponent<WheelCollider>();
                wheel.radius = .33f;
                wheel.mass = 22f;
                wheel.suspensionDistance = .23f;
                wheel.forceAppPointDistance = .23f;
                wheel.wheelDampingRate = .35f;
                wheel.suspensionSpring = new JointSpring { spring = 33000f, damper = 4600f, targetPosition = .5f };
                car.Wheels[index] = wheel;

                var wheelVisual = new GameObject(name + " Wheel").transform;
                wheelVisual.SetParent(root.transform, false);
                wheelVisual.localPosition = mount.transform.localPosition + Vector3.down * .115f;
                Cylinder("Tyre", wheelVisual, Vector3.zero, .66f, .25f, rubber);
                Cylinder("Rim", wheelVisual, Vector3.right * (.13f * side), .41f, .026f, alloy);
                car.WheelMeshes[index] = wheelVisual;
            }
            car.Wheels[0].ConfigureVehicleSubsteps(5f, 4, 2);
            return car;
        }

        private static void CreateHud(ProvingGround session)
        {
            var canvas = new GameObject("Driving HUD").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            var panel = new GameObject("Telemetry Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(20f, -20f);
            rect.sizeDelta = new Vector2(680f, 153f);
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(.045f, .08f, .10f, .92f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Text("VECTOR LAB", 18, 10, rect, font, new Color(.42f, .91f, .79f));
            session.Status = Text("FREE DRIVE / DRY / ABS ON", 16, 36, rect, font, Color.white);
            session.SpeedReadout = Text("0 km/h    1    850 RPM", 26, 62, rect, font, Color.white);
            session.Result = Text("", 16, 94, rect, font, new Color(.42f, .91f, .79f));
            Text("WASD  Drive    Space  Handbrake    1–8  Test    R  Reset    L  80 km/h    T  Grip    B  ABS    C  Camera",
                13, 122, rect, font, Color.white);
        }

        private static UnityEngine.UI.Text Text(string value, int size, int y, Transform parent, Font font, Color color)
        {
            var text = new GameObject(value.Length == 0 ? "Result" : value).AddComponent<UnityEngine.UI.Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(0f, 1f);
            text.rectTransform.anchoredPosition = new Vector2(13f, -y);
            text.rectTransform.sizeDelta = new Vector2(654f, 33f);
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.text = value;
            return text;
        }

        private static Material Material(string name, Color color, float smoothness = .08f)
        {
            var material = VectorLab.Research.RenderMaterials.Create(VectorLab.Research.RenderMaterials.Surface(), name, color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            RenderPipelineSetup.ResetKeywords(material);
            AssetDatabase.CreateAsset(material, $"{Generated}/{name}.mat");
            return material;
        }

        private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale,
            Material material, bool collider = false)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(cube.GetComponent<Collider>());
            return cube;
        }

        private static void Cylinder(string name, Transform parent, Vector3 position, float diameter, float width, Material material)
        {
            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.localPosition = position;
            cylinder.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            cylinder.transform.localScale = new Vector3(diameter, width / 2f, diameter);
            cylinder.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(cylinder.GetComponent<Collider>());
        }

        public static void BuildWindows() => BuildPlayer("Builds/Windows", BuildOptions.StrictMode);

        public static void BuildImpactChecks() =>
            BuildPlayer("Builds/ImpactChecks", BuildOptions.StrictMode | BuildOptions.Development);

        private static void BuildPlayer(string directory, BuildOptions options)
        {
            CreateRefinedResearchScene.ResetBuildFolder(directory);
            Directory.CreateDirectory(directory);
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, directory + "/VectorLab.exe",
                BuildTarget.StandaloneWindows64, options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.InvalidOperationException($"Windows build failed with {report.summary.totalErrors} errors.");
        }
    }
}
