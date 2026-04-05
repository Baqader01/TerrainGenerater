using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class WorldUIBinding : MonoBehaviour
{
    [SerializeField] private World world;
    IntegerField sizeField;
    IntegerField seedField;

    Toggle useFbmToggle;
    IntegerField fbmOctaves;
    FloatField fbmLacunarity;
    Slider fbmPersistance;

    Toggle warpToggle;
    FloatField warpFrequency;
    FloatField warpAmplitude;

    Slider noiseScaleSlider;
    SliderInt groundHeightSlider;
    SliderInt heightMultiplierSlider;
    DropdownField noiseAlgoDropdown;
    DropdownField noiseStyleDropdown;

    Button exportButton;
    Button saveButton;
    Button loadButton;

    [SerializeField] private float debounceSeconds = 0.12f;

    float lastChangeTime = -999f;
    bool pendingRegen;

    void Awake()
    {
        if (!world) world = FindFirstObjectByType<World>();

        var root = GetComponent<UIDocument>().rootVisualElement;

        // Query UI
        sizeField = root.Q<IntegerField>("World_Size");
        seedField = root.Q<IntegerField>("Seed");
        noiseScaleSlider = root.Q<Slider>("Noise_Scale");
        groundHeightSlider = root.Q<SliderInt>("Ground_Height");
        heightMultiplierSlider = root.Q<SliderInt>("Height_Multiplier");
        noiseAlgoDropdown = root.Q<DropdownField>("Noise_Algorithm");
        noiseStyleDropdown = root.Q<DropdownField>("Noise_Style");

        useFbmToggle = root.Q<Toggle>("Use_FBM");
        fbmOctaves = root.Q<IntegerField>("Octaves");
        fbmLacunarity = root.Q<FloatField>("Lacunarity");
        fbmPersistance = root.Q<Slider>("Persistance");

        warpToggle = root.Q<Toggle>("Use_Warp");
        warpFrequency = root.Q<FloatField>("Warp_Frequency");
        warpAmplitude = root.Q<FloatField>("Warp_Amplitude");

        exportButton = root.Q<Button>("Export_Button");
        saveButton = root.Q<Button>("Save_Button");
        loadButton = root.Q<Button>("Load_Button");

        // Safety
        if (seedField == null || noiseScaleSlider == null || groundHeightSlider == null || heightMultiplierSlider == null)
            Debug.LogError("WorldUIBinding: Missing one or more fields/sliders (check UXML name=).");

        if (groundHeightSlider != null)
            groundHeightSlider.highValue = Mathf.Max(1, VoxelData.ChunkHeight - 2);

        // noise algorithm
        if (noiseAlgoDropdown != null)
        {
            noiseAlgoDropdown.choices = new List<string>
            {
                "Perlin",
                "Simplex",
                "Value"
            };
            noiseAlgoDropdown.SetValueWithoutNotify(world.noiseAlgorithm.ToString());
            noiseAlgoDropdown.RegisterValueChangedCallback(evt =>
            {
                switch (evt.newValue)
                {
                    case "Perlin":
                        world.noiseAlgorithm = NoiseAlgorithm.Perlin;
                        break;

                    case "Simplex":
                        world.noiseAlgorithm = NoiseAlgorithm.Simplex;
                        break;

                    case "Value":
                        world.noiseAlgorithm = NoiseAlgorithm.Value;
                        break;
                }

                useFbmToggle?.SetValueWithoutNotify(world.useFBM);

                ScheduleRegen();
            });
        }
      

        //noise style
        noiseStyleDropdown.choices = new List<string>
        {
            "Normal",
            "Ridged",
            "Worley Mask"
        };

        noiseStyleDropdown.SetValueWithoutNotify(world.noiseAlgorithm.ToString());
        noiseStyleDropdown.RegisterValueChangedCallback(evt =>
        {
            switch (evt.newValue)
            {
                case "Normal":
                    world.noiseStyle = NoiseStyle.Normal;
                    break;

                case "Ridged":
                    world.noiseStyle = NoiseStyle.Ridged;
                    break;

                case "Worley Mask":
                    world.noiseStyle = NoiseStyle.WorleyMask;
                    break;
            }

            useFbmToggle?.SetValueWithoutNotify(world.useFBM);

            ScheduleRegen();
        });

        // fBm on/off
        if (useFbmToggle != null)
        {
            useFbmToggle.SetValueWithoutNotify(world.useFBM);
            useFbmToggle.RegisterValueChangedCallback(e =>
            {
                world.useFBM = e.newValue;
                ScheduleRegen();
            });
        }

        // Init UI from world
        PullFromWorld();

        warpToggle.SetValueWithoutNotify(world.useDomainWarp);
        warpToggle.RegisterValueChangedCallback(e => { world.useDomainWarp = e.newValue; ScheduleRegen(); });

        noiseAlgoDropdown.SetValueWithoutNotify("Perlin");
        noiseStyleDropdown.SetValueWithoutNotify("Normal");

        // Sliders/fields callbacks
        if (sizeField != null)
            sizeField.RegisterValueChangedCallback(evt => {
                
                world.worldSize = (int)MathF.Max(1, evt.newValue); 
                world.GenerateWorld();
            });

        if (seedField != null)
            seedField.RegisterValueChangedCallback(evt => { world.seed = evt.newValue; ScheduleRegen(); });

        if (noiseScaleSlider != null)
            noiseScaleSlider.RegisterValueChangedCallback(evt => { world.noiseScale = evt.newValue; ScheduleRegen(); });

        if (groundHeightSlider != null)
            groundHeightSlider.RegisterValueChangedCallback(evt => { world.groundHeight = evt.newValue; ScheduleRegen(); });

        if (heightMultiplierSlider != null)
            heightMultiplierSlider.RegisterValueChangedCallback(evt =>
            {
                world.heightMultiplier = evt.newValue;

                if (groundHeightSlider != null)
                    groundHeightSlider.highValue = Mathf.Max(1, VoxelData.ChunkHeight - 1 - world.heightMultiplier);

                ScheduleRegen();
            });

        fbmOctaves.RegisterValueChangedCallback(evt => {world.octaves = evt.newValue; ScheduleRegen();});
        fbmPersistance.RegisterValueChangedCallback(evt => {world.persistence = evt.newValue; ScheduleRegen();});
        fbmLacunarity.RegisterValueChangedCallback(evt => {world.lacunarity = evt.newValue; ScheduleRegen();});

        warpAmplitude.RegisterValueChangedCallback(evt => {world.warpAmplitude = evt.newValue; ScheduleRegen();});
        warpFrequency.RegisterValueChangedCallback(evt => {world.warpFrequency = evt.newValue; ScheduleRegen();});

        // Buttons
        if (exportButton != null)
            exportButton.clicked += OnExportClicked;

        if (saveButton != null)
            saveButton.clicked += OnSaveClicked;

        if (loadButton != null)
            loadButton.clicked += OnLoadClicked;
    }

    void Update()
    {
        if (pendingRegen && Time.unscaledTime - lastChangeTime >= debounceSeconds)
        {
            world.RegenerateWorld();
            pendingRegen = false;
        }
    }

    void ScheduleRegen()
    {
        lastChangeTime = Time.unscaledTime;
        pendingRegen = true;
    }

    void OnExportClicked()
    {
        PushToWorld();
        world.RegenerateWorld();
        HeightmapExporter.ExportPng(world); 
    }

    void OnSaveClicked()
    {
        PushToWorld();
        TerrainSettingsIO.Save(world);
    }

    void OnLoadClicked()
    {
        if (TerrainSettingsIO.Load(world))
        {
            PullFromWorld();
            world.RegenerateWorld();
        }
    }

    void PullFromWorld()
    {
        sizeField?.SetValueWithoutNotify(world.worldSize);
        seedField?.SetValueWithoutNotify(world.seed);
        noiseScaleSlider?.SetValueWithoutNotify(world.noiseScale);
        groundHeightSlider?.SetValueWithoutNotify(world.groundHeight);
        heightMultiplierSlider?.SetValueWithoutNotify(world.heightMultiplier);

        fbmOctaves?.SetValueWithoutNotify(world.octaves);
        fbmLacunarity?.SetValueWithoutNotify(world.lacunarity);
        fbmPersistance?.SetValueWithoutNotify(world.persistence);

        warpAmplitude.SetValueWithoutNotify(world.warpAmplitude);
        warpFrequency.SetValueWithoutNotify(world.warpFrequency);

        noiseAlgoDropdown?.SetValueWithoutNotify(world.noiseAlgorithm.ToString());
        useFbmToggle?.SetValueWithoutNotify(world.useFBM);
    }

    void PushToWorld()
    {
        if (seedField != null) world.worldSize = sizeField.value;
        if (seedField != null) world.seed = seedField.value;
        if (noiseScaleSlider != null) world.noiseScale = noiseScaleSlider.value;
        if (groundHeightSlider != null) world.groundHeight = groundHeightSlider.value;
        if (heightMultiplierSlider != null) world.heightMultiplier = heightMultiplierSlider.value;

        if (fbmLacunarity != null) world.lacunarity = fbmLacunarity.value;
        if (fbmOctaves != null) world.octaves = fbmOctaves.value;
        if (fbmPersistance != null) world.persistence = fbmPersistance.value;

        if (warpFrequency != null) world.warpFrequency = warpFrequency.value;
        if (warpAmplitude != null) world.warpAmplitude = warpAmplitude.value;

        if (noiseAlgoDropdown != null && Enum.TryParse(noiseAlgoDropdown.value, true, out NoiseAlgorithm algo))
            world.noiseAlgorithm = algo;

        if (useFbmToggle != null)
            world.useFBM = useFbmToggle.value;


        if (warpToggle != null)
            world.useDomainWarp = warpToggle.value;
    }
}