using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class WorldUIBinding : MonoBehaviour
{
    [SerializeField] private World world;
    [SerializeField] private float debounceSeconds = 0.12f;

    private IntegerField sizeField;
    private IntegerField seedField;

    private Toggle useFbmToggle;
    private IntegerField fbmOctaves;
    private FloatField fbmLacunarity;
    private Slider fbmPersistence;

    private Toggle warpToggle;
    private FloatField warpFrequency;
    private FloatField warpAmplitude;

    private Slider noiseScaleSlider;
    private SliderInt groundHeightSlider;
    private SliderInt heightMultiplierSlider;
    private DropdownField noiseAlgoDropdown;
    private DropdownField noiseStyleDropdown;

    private Button exportButton;
    private Button saveButton;
    private Button loadButton;

    private float lastChangeTime = -999f;
    private bool pendingRegen;

    void Awake()
    {
        if (!world)
            world = FindFirstObjectByType<World>();

        var root = GetComponent<UIDocument>().rootVisualElement;

        // Main fields
        sizeField = root.Q<IntegerField>("World_Size");
        seedField = root.Q<IntegerField>("Seed");
        noiseScaleSlider = root.Q<Slider>("Noise_Scale");
        groundHeightSlider = root.Q<SliderInt>("Ground_Height");
        heightMultiplierSlider = root.Q<SliderInt>("Height_Multiplier");
        noiseAlgoDropdown = root.Q<DropdownField>("Noise_Algorithm");
        noiseStyleDropdown = root.Q<DropdownField>("Noise_Style");

        // fBm
        useFbmToggle = root.Q<Toggle>("Use_FBM");
        fbmOctaves = root.Q<IntegerField>("Octaves");
        fbmLacunarity = root.Q<FloatField>("Lacunarity");
        fbmPersistence = root.Q<Slider>("Persistence");

        // Domain warp
        warpToggle = root.Q<Toggle>("Use_Warp");
        warpFrequency = root.Q<FloatField>("Warp_Frequency");
        warpAmplitude = root.Q<FloatField>("Warp_Amplitude");

        // Buttons
        exportButton = root.Q<Button>("Export_Button");
        saveButton = root.Q<Button>("Save_Button");
        loadButton = root.Q<Button>("Load_Button");

        if (world == null)
        {
            Debug.LogError("WorldUIBinding: World reference is missing.");
            return;
        }

        if (seedField == null || noiseScaleSlider == null || groundHeightSlider == null || heightMultiplierSlider == null)
        {
            Debug.LogError("WorldUIBinding: Missing one or more UI fields. Check the UXML name values.");
        }

        SetupDropdowns();
        PullFromWorld();
        BindCallbacks();
    }

    void Update()
    {
        if (pendingRegen && Time.unscaledTime - lastChangeTime >= debounceSeconds)
        {
            world.RegenerateWorld();
            pendingRegen = false;
        }
    }

    private void SetupDropdowns()
    {
        if (noiseAlgoDropdown != null)
        {
            noiseAlgoDropdown.choices = new List<string>
            {
                "Perlin",
                "Simplex",
                "Value"
            };
        }

        if (noiseStyleDropdown != null)
        {
            noiseStyleDropdown.choices = new List<string>
            {
                "Normal",
                "Ridged",
                "WorleyMask"
            };
        }
    }

    private void BindCallbacks()
    {
        if (sizeField != null)
        {
            sizeField.RegisterValueChangedCallback(evt =>
            {
                int newSize = Mathf.Max(1, evt.newValue);

                if (newSize == world.worldSize)
                    return;

                world.worldSize = newSize;
                world.GenerateWorld();
            });
        }

        if (seedField != null)
            seedField.RegisterValueChangedCallback(evt =>
            {
                world.seed = evt.newValue;
                ScheduleRegen();
            });

        if (noiseScaleSlider != null)
            noiseScaleSlider.RegisterValueChangedCallback(evt =>
            {
                world.noiseScale = evt.newValue;
                ScheduleRegen();
            });

        if (groundHeightSlider != null)
            groundHeightSlider.RegisterValueChangedCallback(evt =>
            {
                world.groundHeight = evt.newValue;
                ScheduleRegen();
            });

        if (heightMultiplierSlider != null)
            heightMultiplierSlider.RegisterValueChangedCallback(evt =>
            {
                world.heightMultiplier = evt.newValue;
                ScheduleRegen();
            });

        if (noiseAlgoDropdown != null)
            noiseAlgoDropdown.RegisterValueChangedCallback(evt =>
            {
                if (Enum.TryParse(evt.newValue, true, out NoiseAlgorithm algo))
                {
                    world.noiseAlgorithm = algo;
                    ScheduleRegen();
                }
            });

        if (noiseStyleDropdown != null)
            noiseStyleDropdown.RegisterValueChangedCallback(evt =>
            {
                if (Enum.TryParse(evt.newValue, true, out NoiseStyle style))
                {
                    world.noiseStyle = style;
                    ScheduleRegen();
                }
            });

        if (useFbmToggle != null)
            useFbmToggle.RegisterValueChangedCallback(evt =>
            {
                world.useFBM = evt.newValue;
                ScheduleRegen();
            });

        if (fbmOctaves != null)
            fbmOctaves.RegisterValueChangedCallback(evt =>
            {
                world.octaves = evt.newValue;
                ScheduleRegen();
            });

        if (fbmLacunarity != null)
            fbmLacunarity.RegisterValueChangedCallback(evt =>
            {
                world.lacunarity = evt.newValue;
                ScheduleRegen();
            });

        if (fbmPersistence != null)
            fbmPersistence.RegisterValueChangedCallback(evt =>
            {
                world.persistence = evt.newValue;
                ScheduleRegen();
            });

        if (warpToggle != null)
            warpToggle.RegisterValueChangedCallback(evt =>
            {
                world.useDomainWarp = evt.newValue;
                ScheduleRegen();
            });

        if (warpFrequency != null)
            warpFrequency.RegisterValueChangedCallback(evt =>
            {
                world.warpFrequency = evt.newValue;
                ScheduleRegen();
            });

        if (warpAmplitude != null)
            warpAmplitude.RegisterValueChangedCallback(evt =>
            {
                world.warpAmplitude = evt.newValue;
                ScheduleRegen();
            });

        if (exportButton != null)
            exportButton.clicked += OnExportClicked;

        if (saveButton != null)
            saveButton.clicked += OnSaveClicked;

        if (loadButton != null)
            loadButton.clicked += OnLoadClicked;
    }

    private void ScheduleRegen()
    {
        lastChangeTime = Time.unscaledTime;
        pendingRegen = true;
    }

    private void OnExportClicked()
    {
        PushToWorld();
        world.RegenerateWorld();
        HeightmapExporter.ExportPng(world);
    }

    private void OnSaveClicked()
    {
        PushToWorld();
        TerrainSettingsIO.Save(world);
    }

    private void OnLoadClicked()
    {
        int oldWorldSize = world.worldSize;

        if (TerrainSettingsIO.Load(world))
        {
            PullFromWorld();

            if (world.worldSize != oldWorldSize)
                world.GenerateWorld();
            else
                world.RegenerateWorld();
        }
    }

    private void PullFromWorld()
    {
        sizeField?.SetValueWithoutNotify(world.worldSize);
        seedField?.SetValueWithoutNotify(world.seed);
        noiseScaleSlider?.SetValueWithoutNotify(world.noiseScale);
        groundHeightSlider?.SetValueWithoutNotify(world.groundHeight);
        heightMultiplierSlider?.SetValueWithoutNotify(world.heightMultiplier);

        noiseAlgoDropdown?.SetValueWithoutNotify(world.noiseAlgorithm.ToString());
        noiseStyleDropdown?.SetValueWithoutNotify(world.noiseStyle.ToString());

        useFbmToggle?.SetValueWithoutNotify(world.useFBM);
        fbmOctaves?.SetValueWithoutNotify(world.octaves);
        fbmLacunarity?.SetValueWithoutNotify(world.lacunarity);
        fbmPersistence?.SetValueWithoutNotify(world.persistence);

        warpToggle?.SetValueWithoutNotify(world.useDomainWarp);
        warpFrequency?.SetValueWithoutNotify(world.warpFrequency);
        warpAmplitude?.SetValueWithoutNotify(world.warpAmplitude);
    }

    private void PushToWorld()
    {
        if (sizeField != null)
            world.worldSize = Mathf.Max(1, sizeField.value);

        if (seedField != null)
            world.seed = seedField.value;

        if (noiseScaleSlider != null)
            world.noiseScale = noiseScaleSlider.value;

        if (groundHeightSlider != null)
            world.groundHeight = groundHeightSlider.value;

        if (heightMultiplierSlider != null)
            world.heightMultiplier = heightMultiplierSlider.value;

        if (noiseAlgoDropdown != null && Enum.TryParse(noiseAlgoDropdown.value, true, out NoiseAlgorithm algo))
            world.noiseAlgorithm = algo;

        if (noiseStyleDropdown != null && Enum.TryParse(noiseStyleDropdown.value, true, out NoiseStyle style))
            world.noiseStyle = style;

        if (useFbmToggle != null)
            world.useFBM = useFbmToggle.value;

        if (fbmOctaves != null)
            world.octaves = fbmOctaves.value;

        if (fbmLacunarity != null)
            world.lacunarity = fbmLacunarity.value;

        if (fbmPersistence != null)
            world.persistence = fbmPersistence.value;

        if (warpToggle != null)
            world.useDomainWarp = warpToggle.value;

        if (warpFrequency != null)
            world.warpFrequency = warpFrequency.value;

        if (warpAmplitude != null)
            world.warpAmplitude = warpAmplitude.value;
    }
}