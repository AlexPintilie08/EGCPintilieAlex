// Varianta A: bulevard de noapte
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class MidnightBoulevardScene : Scene
{
    private const int LampCount = 4;
    private const string ToggleLamps = "felinare: aprindere pe rand";
    private const string ToggleWindows = "ferestre: aprindere / stingere lina";
    private const string ToggleSpot = "lanterna: pornire / oprire lina";
    private static readonly string[] LampPosUniforms = { "uLampPos[0]", "uLampPos[1]", "uLampPos[2]", "uLampPos[3]" };
    private static readonly string[] LampPowerUniforms = { "uLampPower[0]", "uLampPower[1]", "uLampPower[2]", "uLampPower[3]" };
    private static readonly string[] ThemeFrameUniforms =
    {
        "uAmbient", "uMoonDir", "uMoonColor", "uMoonStrength", "uLampColor", "uLampIntensity",
        "uLampPos[0]", "uLampPos[1]", "uLampPos[2]", "uLampPos[3]",
        "uLampPower[0]", "uLampPower[1]", "uLampPower[2]", "uLampPower[3]",
        "uWindowPower", "uWindowIntensity", "uFogDensity", "uFogColor", "uWetness",
        "uSpotPos", "uSpotDir", "uSpotPower", "uSpotAngle",
    };

    private Material _controls = null!;
    private Material _asphalt = null!, _stone = null!, _plaster = null!, _roof = null!;
    private Material _metal = null!, _polished = null!, _wood = null!, _water = null!, _foliage = null!;
    private Material _windowsLit = null!, _windowsDark = null!;
    private readonly Material[] _bulbMaterials = new Material[LampCount];
    private readonly Vector3[] _lampPositions = new Vector3[LampCount];
    private readonly Tween[] _lampTweens = new Tween[LampCount];
    private readonly float[] _lampDelays = new float[LampCount];
    private readonly bool[] _lampFadesStarted = new bool[LampCount];
    private readonly float[] _lampPhases = { 0.2f, 1.7f, 3.1f, 4.8f };
    private static readonly Vector3 MoonDirection = new Vector3(0.30f, -0.18f, 0.88f).Normalized();
    private static readonly Vector3 MoonColor = new(0.42f, 0.54f, 0.78f);
    private static readonly Vector3 LampColor = new(1.0f, 0.68f, 0.36f);
    private static readonly Vector3 FogColor = new(0.045f, 0.065f, 0.12f);
    private static readonly Vector3 DefaultSpotDirection = new Vector3(0.0f, -0.2f, -1.0f).Normalized();

    private Tween _windowTween = null!;
    private Tween _spotTween = null!;
    private bool _lampsOn = true;
    private bool _windowsOn = true;
    private bool _spotOn = true;
    private float _gameTime;

    public override string Name => "Midnight Boulevard";

    public override string Status =>
        $"felinare {(_lampsOn ? "aprinse" : "stinse")}; ferestre {(_windowsOn ? "aprinse" : "stinse")}; " +
        $"lanterna {(_spotOn ? "pornita" : "oprita")}";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleWindows, ToggleSpot };

    protected override void Load(Input input)
    {
        AllowOptionalNormalFrameUniforms(ThemeFrameUniforms);
        CameraPosition = new Vector3(3.4f, 5.2f, 20.0f);
        CameraTarget = new Vector3(0.0f, 2.4f, -7.0f);

        input.Bind(ToggleLamps, Keys.Q);
        input.Bind(ToggleWindows, Keys.E);
        input.Bind(ToggleSpot, Keys.J);

        Shader nightShader = Shaders.Get("phong.vert", "night.frag");
        nightShader.RequireUniforms("uModel", "uView", "uProjection", "uNormalMatrix", "uTint",
            "uViewPos", "uBlinn", "uAttenuation", "uAmbient", "uMoonDir", "uMoonColor", "uMoonStrength",
            "uLampPos[0]", "uLampPos[1]", "uLampPos[2]", "uLampPos[3]",
            "uLampPower[0]", "uLampPower[1]", "uLampPower[2]", "uLampPower[3]",
            "uLampColor", "uLampIntensity", "uSpotPos", "uSpotDir", "uSpotPower", "uSpotAngle",
            "uKa", "uKd", "uKs", "uShininess", "uSpecularTint", "uSurface", "uEmissionMode", "uLampIndex",
            "uWindowPower", "uWindowIntensity", "uFogDensity", "uFogColor", "uWetness");
        _controls = new Material("lumini si atmosfera", nightShader)
            .Param("uMoonStrength", 0.0f, 1.4f, 0.48f)
            .Param("uLampIntensity", 0.0f, 4.0f, 1.65f)
            .Param("uSpotPower", 0.0f, 3.0f, 0.72f)
            .Param("uSpotAngle", 8.0f, 48.0f, 25.0f)
            .Param("uAmbientStrength", 0.2f, 1.5f, 0.82f)
            .Param("uFogDensity", 0.0f, 0.06f, 0.018f)
            .Param("uWetness", 0.0f, 1.0f, 0.78f)
            .Param("uWindowIntensity", 0.0f, 3.0f, 1.35f);
        Materials.Add(_controls);

        _asphalt = Surface("asfalt umed", 1, 0.30f, 0.72f, 0.88f, 76.0f);
        _stone = Surface("piatra", 2, 0.42f, 0.78f, 0.22f, 24.0f);
        _plaster = Surface("tencuiala", 0, 0.48f, 0.78f, 0.16f, 20.0f);
        _roof = Surface("tigla inchisa", 5, 0.36f, 0.78f, 0.28f, 32.0f);
        _metal = Surface("metal vopsit", 3, 0.26f, 0.70f, 0.62f, 52.0f);
        _metal.Uniforms.Set("uSpecularTint", new Vector3(0.82f, 0.66f, 0.44f));
        _polished = Surface("metal lustruit", 3, 0.18f, 0.68f, 0.96f, 96.0f);
        _polished.Uniforms.Set("uSpecularTint", new Vector3(0.92f, 0.78f, 0.55f));
        _wood = Surface("lemn", 4, 0.38f, 0.78f, 0.18f, 20.0f);
        _water = Surface("apa fantanii", 6, 0.28f, 0.48f, 0.82f, 92.0f);
        _foliage = Surface("frunzis", 7, 0.42f, 0.76f, 0.08f, 12.0f);
        _windowsLit = Surface("ferestre aprinse", 0, 0.10f, 0.32f, 0.12f, 18.0f);
        _windowsDark = Surface("ferestre stinse", 0, 0.24f, 0.46f, 0.18f, 24.0f);
        _windowsLit.Uniforms.Set("uEmissionMode", 2);

        for (int i = 0; i < LampCount; i++)
        {
            _bulbMaterials[i] = Surface($"bec {i + 1}", 0, 0.0f, 0.0f, 0.0f, 1.0f);
            _bulbMaterials[i].Uniforms.Set("uEmissionMode", 1);
            _bulbMaterials[i].Uniforms.Set("uLampIndex", i);
            _lampTweens[i] = Tween.Float(0.9f, 0.9f, 0.7f, Easing.EaseInOut);
            _lampFadesStarted[i] = true;
        }
        _windowTween = Tween.Float(1.0f, 1.0f, 1.1f, Easing.EaseInOut);
        _spotTween = Tween.Float(0.72f, 0.72f, 0.65f, Easing.EaseInOut);

        Material skyMaterial = AddMaterial("cer nocturn", "sky.vert", "sky.frag");
        skyMaterial.Shader.RequireUniforms("uModel", "uView", "uProjection", "uViewPos", "uMoonDir", "uTime");
        skyMaterial.Shader.AllowOptionalUniforms(ThemeFrameUniforms);
        Mesh sky = AddMesh(Shapes.Sphere(90.0f, 64, 32));
        SceneObject skyObject = AddObject("cer procedural", sky, skyMaterial);
        skyObject.ShowNormals = false;

        using Mesh cube = Shapes.Cube();
        using Mesh cylinder = Shapes.Cylinder(1.0f, 1.0f, 24);
        Mesh sphere = AddMesh(Shapes.Sphere(1.0f, 20, 12));
        using Mesh torus = Shapes.Torus(1.0f, 0.08f, 40, 10);

        MeshBuilder asphalt = new();
        MeshBuilder stone = new();
        MeshBuilder plaster = new();
        MeshBuilder roofs = new();
        MeshBuilder metal = new();
        MeshBuilder polished = new();
        MeshBuilder wood = new();
        MeshBuilder litWindows = new();
        MeshBuilder darkWindows = new();
        MeshBuilder foliage = new();
        MeshBuilder paint = new();

        BuildStreet(asphalt, stone, paint);
        BuildBuildings(plaster, roofs, stone, metal, polished, wood, litWindows, darkWindows, sphere);
        BuildLampPosts(cube, cylinder, metal);
        BuildFurniture(cube, cylinder, sphere, torus, stone, metal, polished, wood, foliage);

        AddGroup("asfalt si urme de ploaie", asphalt, _asphalt);
        AddGroup("trotuare si borduri", stone, _stone);
        AddGroup("fatade si pilastri", plaster, _plaster);
        AddGroup("acoperisuri", roofs, _roof);
        AddGroup("feronerie", metal, _metal);
        AddGroup("detalii din bronz lustruit", polished, _polished);
        AddGroup("usi si banci", wood, _wood);
        AddGroup("ferestre aprinse", litWindows, _windowsLit);
        AddGroup("ferestre stinse", darkWindows, _windowsDark);
        AddGroup("vegetatie", foliage, _foliage);
        AddGroup("marcaje stradale", paint, _stone);

        Mesh waterDisk = AddMesh(Shapes.Cylinder(1.0f, 1.0f, 24));
        SceneObject fountainWater = AddObject("apa fantanii", waterDisk, _water);
        fountainWater.Transform.Position = new Vector3(0, 0.425f, -11.5f);
        // Pastrez scalarea neuniforma in model pentru matricea normalelor.
        fountainWater.Transform.Scale = new Vector3(1.15f, 0.035f, 1.15f);
        fountainWater.Tint = new Color4(0.10f, 0.30f, 0.48f, 1.0f);

        for (int i = 0; i < LampCount; i++)
        {
            SceneObject bulb = AddObject($"bec felinar {i + 1}", sphere, _bulbMaterials[i]);
            bulb.Transform.Position = _lampPositions[i];
            bulb.Transform.Scale = new Vector3(0.13f);
            bulb.Tint = new Color4(1.0f, 0.73f, 0.42f, 1.0f);
            bulb.ShowNormals = false;
        }
    }

    private Material Surface(string name, int surface, float ka, float kd, float ks, float shininess)
    {
        Material material = AddMaterial(name, "phong.vert", "night.frag");
        material.Uniforms.Set("uSurface", surface);
        material.Uniforms.Set("uEmissionMode", 0);
        material.Uniforms.Set("uLampIndex", 0);
        material.Uniforms.Set("uKa", ka);
        material.Uniforms.Set("uKd", kd);
        material.Uniforms.Set("uKs", ks);
        material.Uniforms.Set("uShininess", shininess);
        material.Uniforms.Set("uSpecularTint", Vector3.One);
        return material;
    }

    private void BuildStreet(MeshBuilder asphalt, MeshBuilder stone, MeshBuilder paint)
    {
        Color4 road = new(0.18f, 0.22f, 0.29f, 1.0f);
        Color4 paving = new(0.40f, 0.42f, 0.48f, 1.0f);
        asphalt.AddBox(new Vector3(0, -0.18f, -2.5f), new Vector3(10.4f, 0.34f, 36.0f), road);
        for (int side = -1; side <= 1; side += 2)
        {
            stone.AddBox(new Vector3(side * 6.15f, 0.02f, -2.5f), new Vector3(1.46f, 0.42f, 36.0f), paving);
            stone.AddBox(new Vector3(side * 5.31f, 0.02f, -2.5f), new Vector3(0.22f, 0.42f, 36.0f), new Color4(0.55f, 0.56f, 0.60f, 1.0f));
        }

        for (int z = 12; z >= -18; z -= 4)
        {
            paint.AddBox(new Vector3(0.0f, -0.006f, z), new Vector3(0.12f, 0.012f, 1.35f), new Color4(0.64f, 0.48f, 0.25f, 1.0f));
        }

        using Mesh cube = Shapes.Cube();
        for (int i = 0; i < 7; i++)
        {
            float z = 12.0f - i * 4.5f;
            stone.AddMesh(cube, BoxMatrix(new Vector3(0, -0.005f, z), new Vector3(0.025f, 0.01f, 2.2f)), new Color4(0.24f, 0.28f, 0.34f, 1.0f));
        }
    }

    private void BuildBuildings(MeshBuilder plaster, MeshBuilder roofs, MeshBuilder stone, MeshBuilder metal,
                                MeshBuilder polished, MeshBuilder wood, MeshBuilder litWindows, MeshBuilder darkWindows,
                                Mesh knob)
    {
        float[] sections = { 10.0f, 2.0f, -6.0f, -14.0f };
        Color4[] facades =
        {
            new(0.39f, 0.31f, 0.27f, 1), new(0.34f, 0.37f, 0.43f, 1),
            new(0.43f, 0.35f, 0.29f, 1), new(0.32f, 0.34f, 0.40f, 1),
        };
        for (int side = -1; side <= 1; side += 2)
        {
            for (int b = 0; b < sections.Length; b++)
            {
                float zc = sections[b];
                float faceX = side * 7.0f;
                Color4 facade = facades[b];
                plaster.AddBox(new Vector3(side * 9.4f, 4.75f, zc), new Vector3(4.8f, 9.0f, 6.6f), facade);
                roofs.AddGableRoof(side * 9.4f, 9.20f, 11.1f, zc, 4.95f, 6.9f, new Color4(0.24f, 0.20f, 0.22f, 1.0f));

                for (int band = 0; band < 3; band++)
                {
                    float y = 3.35f + band * 2.75f;
                    stone.AddBox(new Vector3(faceX - side * 0.06f, y, zc), new Vector3(0.20f, 0.16f, 6.55f), new Color4(0.57f, 0.50f, 0.42f, 1));
                }
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    stone.AddBox(new Vector3(faceX - side * 0.08f, 4.8f, zc + edge * 3.08f), new Vector3(0.24f, 8.8f, 0.24f), new Color4(0.56f, 0.48f, 0.40f, 1));
                }

                for (int floor = 0; floor < 3; floor++)
                {
                    float y = 2.05f + floor * 2.65f;
                    for (int bay = 0; bay < 3; bay++)
                    {
                        float z = zc + (bay - 1) * 1.95f;
                        if (floor == 0 && bay == 1)
                        {
                            AddDoor(wood, stone, polished, knob, side, faceX, y, z);
                            continue;
                        }

                        float h = Hash01((b + 1) * 317 + (floor + 2) * 73 + (bay + 4) * 29 + (side + 2) * 11);
                        Color4 tint = new(0.9f + 0.08f * h, 0.58f + 0.16f * h, 0.32f + 0.12f * h, 1.0f);
                        MeshBuilder glass = h > 0.42f ? litWindows : darkWindows;
                        Color4 glassColor = h > 0.42f ? tint : new Color4(0.12f, 0.18f, 0.25f, 1.0f);
                        AddWindow(glass, stone, side, faceX, y, z, glassColor);
                    }
                }

                // Balcoane discrete și parapete, pe nivelul întâi al străzii.
                for (int bay = 0; bay < 3; bay++)
                {
                    float z = zc + (bay - 1) * 1.95f;
                    metal.AddBox(new Vector3(faceX - side * 0.22f, 3.02f, z), new Vector3(0.48f, 0.08f, 1.20f), new Color4(0.20f, 0.24f, 0.30f, 1));
                    metal.AddBox(new Vector3(faceX - side * 0.42f, 3.25f, z), new Vector3(0.05f, 0.42f, 1.14f), new Color4(0.24f, 0.28f, 0.34f, 1));
                    for (int rail = -1; rail <= 1; rail++)
                    {
                        metal.AddBox(new Vector3(faceX - side * 0.42f, 3.25f, z + rail * 0.34f), new Vector3(0.07f, 0.42f, 0.045f), new Color4(0.30f, 0.33f, 0.38f, 1));
                    }
                }
            }
        }
    }

    private void AddWindow(MeshBuilder glass, MeshBuilder frame, int side, float faceX, float y, float z, Color4 tint)
    {
        float x = faceX - side * 0.04f;
        glass.AddBox(new Vector3(x, y, z), new Vector3(0.08f, 1.25f, 0.90f), tint);
        Color4 trim = new(0.53f, 0.46f, 0.38f, 1.0f);
        float railX = faceX - side * 0.12f;
        frame.AddBox(new Vector3(railX, y, z - 0.49f), new Vector3(0.12f, 1.42f, 0.075f), trim);
        frame.AddBox(new Vector3(railX, y, z + 0.49f), new Vector3(0.12f, 1.42f, 0.075f), trim);
        frame.AddBox(new Vector3(railX, y - 0.68f, z), new Vector3(0.18f, 0.08f, 1.08f), trim);
        frame.AddBox(new Vector3(railX, y + 0.68f, z), new Vector3(0.15f, 0.09f, 1.08f), trim);
        frame.AddBox(new Vector3(railX - side * 0.02f, y, z), new Vector3(0.06f, 1.30f, 0.045f), new Color4(0.30f, 0.28f, 0.26f, 1.0f));
        frame.AddBox(new Vector3(railX - side * 0.02f, y, z), new Vector3(0.06f, 0.045f, 0.94f), new Color4(0.30f, 0.28f, 0.26f, 1.0f));
    }

    private void AddDoor(MeshBuilder wood, MeshBuilder stone, MeshBuilder polished, Mesh knob,
                         int side, float faceX, float y, float z)
    {
        float x = faceX - side * 0.06f;
        float doorY = y - 0.82f;
        wood.AddBox(new Vector3(x, doorY, z), new Vector3(0.12f, 2.0f, 1.12f), new Color4(0.25f, 0.16f, 0.12f, 1));
        wood.AddBox(new Vector3(x - side * 0.08f, doorY, z - 0.28f), new Vector3(0.06f, 1.25f, 0.35f), new Color4(0.38f, 0.23f, 0.15f, 1));
        wood.AddBox(new Vector3(x - side * 0.08f, doorY, z + 0.28f), new Vector3(0.06f, 1.25f, 0.35f), new Color4(0.38f, 0.23f, 0.15f, 1));
        stone.AddBox(new Vector3(x - side * 0.12f, doorY + 1.08f, z), new Vector3(0.20f, 0.16f, 1.38f), new Color4(0.60f, 0.51f, 0.41f, 1));
        polished.AddMesh(knob, Matrix4.CreateScale(0.045f) * Matrix4.CreateTranslation(x - side * 0.12f, doorY, z + 0.36f), new Color4(0.78f, 0.55f, 0.22f, 1));
    }

    private void BuildLampPosts(Mesh cube, Mesh cylinder, MeshBuilder metal)
    {
        int index = 0;
        foreach (int side in new[] { -1, 1 })
        {
            foreach (float z in new[] { 8.0f, -7.5f })
            {
                float x = side * 5.55f;
                _lampPositions[index] = new Vector3(x - side * 0.83f, 4.58f, z);
                Color4 paint = new(0.12f, 0.16f, 0.22f, 1.0f);
                metal.AddBox(new Vector3(x, 0.38f, z), new Vector3(0.52f, 0.24f, 0.52f), paint);
                metal.AddMesh(cylinder, Matrix4.CreateScale(0.105f, 4.0f, 0.105f) * Matrix4.CreateTranslation(x, 2.45f, z), paint);
                metal.AddBox(new Vector3(x, 4.47f, z), new Vector3(0.48f, 0.14f, 0.48f), paint);
                metal.AddBox(new Vector3(x, 4.70f, z), new Vector3(0.34f, 0.34f, 0.34f), new Color4(0.16f, 0.19f, 0.24f, 1));
                metal.AddBox(new Vector3(x, 4.91f, z), new Vector3(0.40f, 0.08f, 0.40f), paint);
                metal.AddMesh(cube, BoxMatrix(new Vector3(x - side * 0.48f, 4.60f, z), new Vector3(0.90f, 0.08f, 0.08f)), paint);
                index++;
            }
        }
    }

    private void BuildFurniture(Mesh cube, Mesh cylinder, Mesh sphere, Mesh torus,
                                MeshBuilder stone, MeshBuilder metal, MeshBuilder polished, MeshBuilder wood,
                                MeshBuilder foliage)
    {
        // Fantana centrala: soclu de piatra, luciu albastru si coronament circular.
        stone.AddMesh(cylinder, Matrix4.CreateScale(1.38f, 0.42f, 1.38f) * Matrix4.CreateTranslation(0, 0.20f, -11.5f), new Color4(0.37f, 0.42f, 0.49f, 1));
        polished.AddMesh(torus, Matrix4.CreateScale(1.27f, 0.85f, 1.27f) * Matrix4.CreateTranslation(0, 0.45f, -11.5f), new Color4(0.60f, 0.52f, 0.40f, 1));
        stone.AddMesh(cylinder, Matrix4.CreateScale(0.25f, 1.12f, 0.25f) * Matrix4.CreateTranslation(0, 1.0f, -11.5f), new Color4(0.53f, 0.48f, 0.42f, 1));
        stone.AddMesh(sphere, Matrix4.CreateScale(0.34f, 0.40f, 0.34f) * Matrix4.CreateTranslation(0, 1.67f, -11.5f), new Color4(0.66f, 0.58f, 0.48f, 1));

        // Doua banci orientate spre fantana, cu sipci si picioare distincte.
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * 6.15f;
            float z = -11.5f;
            for (int slat = -2; slat <= 2; slat++)
                wood.AddBox(new Vector3(x, 0.96f, z + slat * 0.18f), new Vector3(1.45f, 0.10f, 0.14f), new Color4(0.34f + 0.02f * (slat + 2), 0.19f, 0.11f, 1));
            for (int leg = -1; leg <= 1; leg += 2)
            {
                metal.AddBox(new Vector3(x + leg * 0.54f, 0.57f, z), new Vector3(0.11f, 0.68f, 0.65f), new Color4(0.18f, 0.22f, 0.28f, 1));
                wood.AddBox(new Vector3(x, 1.29f, z + leg * 0.25f), new Vector3(1.42f, 0.58f, 0.09f), new Color4(0.30f, 0.17f, 0.10f, 1));
            }
        }

        // Copaci cu trunchiuri cilindrice si coronamente din volume suprapuse.
        foreach (int side in new[] { -1, 1 })
        {
            foreach (float z in new[] { -10.0f, -16.0f })
            {
                float x = side * 6.5f;
                wood.AddMesh(cylinder, Matrix4.CreateScale(0.22f, 1.75f, 0.22f) * Matrix4.CreateTranslation(x, 1.03f, z), new Color4(0.25f, 0.15f, 0.10f, 1));
                foliage.AddMesh(sphere, Matrix4.CreateScale(0.78f, 0.88f, 0.78f) * Matrix4.CreateTranslation(x, 2.65f, z), new Color4(0.12f, 0.25f, 0.20f, 1));
                foliage.AddMesh(sphere, Matrix4.CreateScale(0.56f, 0.66f, 0.58f) * Matrix4.CreateTranslation(x - 0.38f, 2.35f, z + 0.20f), new Color4(0.16f, 0.31f, 0.23f, 1));
                foliage.AddMesh(sphere, Matrix4.CreateScale(0.56f, 0.64f, 0.58f) * Matrix4.CreateTranslation(x + 0.35f, 2.42f, z - 0.18f), new Color4(0.11f, 0.22f, 0.18f, 1));
                stone.AddBox(new Vector3(x, 0.19f, z), new Vector3(1.0f, 0.34f, 1.0f), new Color4(0.35f, 0.36f, 0.39f, 1));
            }
        }

        // Socluri mici si bolarzi care inchid elegant marginea pietei.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 5; i++)
            {
                float z = -9.0f - i * 1.65f;
                metal.AddMesh(cylinder, Matrix4.CreateScale(0.12f, 0.52f, 0.12f) * Matrix4.CreateTranslation(side * 4.45f, 0.39f, z), new Color4(0.20f, 0.23f, 0.29f, 1));
                stone.AddMesh(sphere, Matrix4.CreateScale(0.14f, 0.12f, 0.14f) * Matrix4.CreateTranslation(side * 4.45f, 0.70f, z), new Color4(0.56f, 0.49f, 0.39f, 1));
            }
        }
    }

    private void AddGroup(string name, MeshBuilder builder, Material material)
    {
        if (builder.VertexCount == 0) return;
        Mesh mesh = AddMesh(builder.Build());
        SceneObject obj = AddObject(name, mesh, material);
        obj.ShowNormals = true;
    }

    private void ToggleLampSequence()
    {
        _lampsOn = !_lampsOn;
        for (int i = 0; i < LampCount; i++)
        {
            _lampTweens[i].GoTo(_lampTweens[i].Scalar, 0.02f);
            _lampDelays[i] = 0.32f * i;
            _lampFadesStarted[i] = false;
        }
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);
        _gameTime += dt;

        if (input.WasPressed(ToggleLamps)) ToggleLampSequence();
        if (input.WasPressed(ToggleWindows))
        {
            _windowsOn = !_windowsOn;
            _windowTween.GoTo(_windowsOn ? 1.0f : 0.0f, 1.0f);
        }
        if (input.WasPressed(ToggleSpot))
        {
            _spotOn = !_spotOn;
            _spotTween.GoTo(_spotOn ? 1.0f : 0.0f, 0.55f);
        }

        for (int i = 0; i < LampCount; i++)
        {
            if (!_lampFadesStarted[i])
            {
                _lampDelays[i] = MathF.Max(0.0f, _lampDelays[i] - dt);
                if (_lampDelays[i] <= 0.0f)
                {
                    _lampTweens[i].GoTo(_lampsOn ? 0.9f : 0.0f, 0.75f);
                    _lampFadesStarted[i] = true;
                }
            }
            _lampTweens[i].Update(dt);
        }
        _windowTween.Update(dt);
        _spotTween.Update(dt);
    }

    public override void SetFrameUniforms(UniformSet frame)
    {
        base.SetFrameUniforms(frame);
        frame.Set("uAmbient", new Vector3(0.075f, 0.095f, 0.15f) * _controls.Uniforms.Get<float>("uAmbientStrength"));
        frame.Set("uMoonDir", MoonDirection);
        frame.Set("uMoonColor", MoonColor);
        frame.Set("uMoonStrength", _controls.Uniforms.Get<float>("uMoonStrength"));
        frame.Set("uLampColor", LampColor);
        frame.Set("uWindowPower", _windowTween.Scalar);
        frame.Set("uWindowIntensity", _controls.Uniforms.Get<float>("uWindowIntensity"));
        frame.Set("uFogDensity", _controls.Uniforms.Get<float>("uFogDensity"));
        frame.Set("uFogColor", FogColor);
        frame.Set("uWetness", _controls.Uniforms.Get<float>("uWetness"));

        for (int i = 0; i < LampCount; i++)
        {
            float flicker = 1.0f + 0.012f * MathF.Sin(_gameTime * (7.0f + i * 0.7f) + _lampPhases[i])
                            + 0.006f * MathF.Sin(_gameTime * (13.0f + i * 0.4f) + 2.0f * _lampPhases[i]);
            frame.Set(LampPosUniforms[i], _lampPositions[i]);
            frame.Set(LampPowerUniforms[i], MathF.Max(0.0f, _lampTweens[i].Scalar * flicker));
        }

        Vector3 spotDirection = Camera.Target - Camera.Position;
        if (spotDirection.LengthSquared > 1e-10f) spotDirection.Normalize();
        else spotDirection = DefaultSpotDirection;
        frame.Set("uSpotPos", Camera.Position);
        frame.Set("uSpotDir", spotDirection);
        frame.Set("uSpotPower", _spotTween.Scalar * _controls.Uniforms.Get<float>("uSpotPower"));
        frame.Set("uSpotAngle", _controls.Uniforms.Get<float>("uSpotAngle"));
    }

    public override IEnumerable<string> Describe()
    {
        yield return $"Geometrie      : {Objects.Count} obiecte, {Materials.Count} materiale";
        yield return $"Felinare       : {(_lampsOn ? "aprinse" : "stinse")}, putere medie {_lampTweens.Average(t => t.Scalar):0.00}";
        yield return $"Ferestre       : {(_windowsOn ? "aprinse" : "stinse")}, tranzitie {_windowTween.Scalar:0.00}";
        yield return $"Lanterna       : {(_spotOn ? "pornita" : "oprita")}, con {_controls.Uniforms.Get<float>("uSpotAngle"):0.0} grade";
        yield return $"Luna / ceata   : {_controls.Uniforms.Get<float>("uMoonStrength"):0.00} / {_controls.Uniforms.Get<float>("uFogDensity"):0.000}";
        yield return $"Asfalt umed    : {_controls.Uniforms.Get<float>("uWetness"):0.00}";
        yield return "Lumini: Q felinare in secventa, E ferestre, J lanterna; B/G schimba modelul si atenuarea.";
    }

    private static Matrix4 BoxMatrix(Vector3 position, Vector3 size) =>
        Matrix4.CreateScale(size) * Matrix4.CreateTranslation(position);

    private static float Hash01(int value)
    {
        uint x = unchecked((uint)value);
        x ^= x >> 16;
        x *= 0x7feb352d;
        x ^= x >> 15;
        x *= 0x846ca68b;
        x ^= x >> 16;
        return (x & 0x00ffffff) / 16777216.0f;
    }

    private sealed class MeshBuilder
    {
        private readonly List<float> _vertices = new();
        private readonly List<uint> _indices = new();
        public int VertexCount => _vertices.Count / Mesh.FloatsPerVertex;

        public void AddBox(Vector3 center, Vector3 size, Color4 color)
        {
            Vector3 h = size * 0.5f;
            Vector3 lbf = center + new Vector3(-h.X, -h.Y, h.Z);
            Vector3 rbf = center + new Vector3(h.X, -h.Y, h.Z);
            Vector3 rtf = center + new Vector3(h.X, h.Y, h.Z);
            Vector3 ltf = center + new Vector3(-h.X, h.Y, h.Z);
            Vector3 lbb = center + new Vector3(-h.X, -h.Y, -h.Z);
            Vector3 rbb = center + new Vector3(h.X, -h.Y, -h.Z);
            Vector3 rtb = center + new Vector3(h.X, h.Y, -h.Z);
            Vector3 ltb = center + new Vector3(-h.X, h.Y, -h.Z);
            AddQuad(lbf, rbf, rtf, ltf, Vector3.UnitZ, color);
            AddQuad(rbf, rbb, rtb, rtf, Vector3.UnitX, color);
            AddQuad(rbb, lbb, ltb, rtb, -Vector3.UnitZ, color);
            AddQuad(lbb, lbf, ltf, ltb, -Vector3.UnitX, color);
            AddQuad(ltf, rtf, rtb, ltb, Vector3.UnitY, color);
            AddQuad(lbb, rbb, rbf, lbf, -Vector3.UnitY, color);
        }

        public void AddGableRoof(float x, float baseY, float peakY, float z, float width, float depth, Color4 color)
        {
            float left = x - width * 0.5f, right = x + width * 0.5f;
            float zf = z + depth * 0.5f, zb = z - depth * 0.5f;
            Vector3 a = new(left, baseY, zf), b = new(right, baseY, zf), c = new(x, peakY, zf);
            Vector3 ab = new(left, baseY, zb), bb = new(right, baseY, zb), cb = new(x, peakY, zb);
            AddTriangle(a, b, c, color);
            AddTriangle(ab, cb, bb, color);
            AddQuad(a, c, cb, ab, new Vector3(-depth * (peakY - baseY), depth * (width * 0.5f), 0).Normalized(), color);
            AddQuad(c, b, bb, cb, new Vector3(depth * (peakY - baseY), depth * (width * 0.5f), 0).Normalized(), color);
        }

        public void AddMesh(Mesh source, Matrix4 model, Color4 tint)
        {
            uint first = (uint)VertexCount;
            Matrix3 normalMatrix = Scene.NormalMatrix(model);
            for (int i = 0; i < source.VertexCount; i++)
            {
                int offset = i * Mesh.FloatsPerVertex;
                Vector3 position = Vector3.TransformPosition(source.GetPosition(i), model);
                Vector3 normal = MultiplyRow(source.GetNormal(i), normalMatrix);
                float length = normal.Length;
                normal = float.IsFinite(length) && length > 1e-8f ? normal / length : Vector3.UnitY;
                Color4 color = new(source.Vertices[offset + Mesh.ColorOffset] * tint.R,
                                   source.Vertices[offset + Mesh.ColorOffset + 1] * tint.G,
                                   source.Vertices[offset + Mesh.ColorOffset + 2] * tint.B,
                                   tint.A);
                AddVertex(position, color, source.Vertices[offset + Mesh.UVOffset],
                          source.Vertices[offset + Mesh.UVOffset + 1], normal);
            }
            foreach (uint index in source.Indices) _indices.Add(first + index);
        }

        public Mesh Build() => new(_vertices.ToArray(), _indices.ToArray());

        private void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Color4 color)
        {
            Vector3 cross = Vector3.Cross(b - a, c - a);
            float length = cross.Length;
            Vector3 normal = float.IsFinite(length) && length > 1e-10f ? cross / length : Vector3.UnitY;
            uint first = (uint)VertexCount;
            AddVertex(a, color, 0, 0, normal);
            AddVertex(b, color, 1, 0, normal);
            AddVertex(c, color, 0.5f, 1, normal);
            _indices.Add(first); _indices.Add(first + 1); _indices.Add(first + 2);
        }

        private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color4 color)
        {
            uint first = (uint)VertexCount;
            AddVertex(a, color, 0, 0, normal);
            AddVertex(b, color, 1, 0, normal);
            AddVertex(c, color, 1, 1, normal);
            AddVertex(d, color, 0, 1, normal);
            _indices.Add(first); _indices.Add(first + 1); _indices.Add(first + 2);
            _indices.Add(first + 2); _indices.Add(first + 3); _indices.Add(first);
        }

        private void AddVertex(Vector3 p, Color4 c, float u, float v, Vector3 n)
        {
            _vertices.Add(p.X); _vertices.Add(p.Y); _vertices.Add(p.Z);
            _vertices.Add(c.R); _vertices.Add(c.G); _vertices.Add(c.B);
            _vertices.Add(u); _vertices.Add(v);
            _vertices.Add(n.X); _vertices.Add(n.Y); _vertices.Add(n.Z);
        }

        private static Vector3 MultiplyRow(Vector3 v, Matrix3 m) => new(
            v.X * m.M11 + v.Y * m.M21 + v.Z * m.M31,
            v.X * m.M12 + v.Y * m.M22 + v.Z * m.M32,
            v.X * m.M13 + v.Y * m.M23 + v.Z * m.M33);
    }
}
