using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class WorldUIBinding : MonoBehaviour
{
    [SerializeField] private World world;

    IntegerField seedField;
    Slider noiseScaleSlider;
    SliderInt groundHeightSlider;
    SliderInt heightMultiplierSlider;
    DropdownField noiseAlgoDropdown;
    Toggle useFbmToggle;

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
        seedField = root.Q<IntegerField>("Seed");
        noiseScaleSlider = root.Q<Slider>("Noise_Scale");
        groundHeightSlider = root.Q<SliderInt>("Ground_Height");
        heightMultiplierSlider = root.Q<SliderInt>("Height_Multiplier");
        noiseAlgoDropdown = root.Q<DropdownField>("Noise_Algorithm");
        useFbmToggle = root.Q<Toggle>("Use_FBM");

        exportButton = root.Q<Button>("Export_Button");
        saveButton = root.Q<Button>("Save_Button");
        loadButton = root.Q<Button>("Load_Button");

        // Safety
        if (seedField == null || noiseScaleSlider == null || groundHeightSlider == null || heightMultiplierSlider == null)
            Debug.LogError("WorldUIBinding: Missing one or more fields/sliders (check UXML name=).");

        // Prevent keyboard from nudging sliders
        if (noiseScaleSlider != null) noiseScaleSlider.focusable = false;
        if (groundHeightSlider != null) groundHeightSlider.focusable = false;
        if (heightMultiplierSlider != null) heightMultiplierSlider.focusable = false;

        if (groundHeightSlider != null)
            groundHeightSlider.highValue = Mathf.Max(1, VoxelData.ChunkHeight - 2);

        // Dropdown: noise algorithm
        if (noiseAlgoDropdown != null)
        {
            noiseAlgoDropdown.choices = new List<string> { "Perlin", "Simplex" };
            noiseAlgoDropdown.SetValueWithoutNotify(world.noiseAlgorithm.ToString());

            noiseAlgoDropdown.RegisterValueChangedCallback(evt =>
            {
                if (Enum.TryParse(evt.newValue, true, out NoiseAlgorithm algo))
                    world.noiseAlgorithm = algo;

                ScheduleRegen(); // debounced
            });
        }

        // Toggle: fBm on/off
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

        // Sliders/fields callbacks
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

        // Buttons (bind ONCE)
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
        if (seedField != null) seedField.SetValueWithoutNotify(world.seed);
        if (noiseScaleSlider != null) noiseScaleSlider.SetValueWithoutNotify(world.noiseScale);
        if (groundHeightSlider != null) groundHeightSlider.SetValueWithoutNotify(world.groundHeight);
        if (heightMultiplierSlider != null) heightMultiplierSlider.SetValueWithoutNotify(world.heightMultiplier);

        if (noiseAlgoDropdown != null) noiseAlgoDropdown.SetValueWithoutNotify(world.noiseAlgorithm.ToString());
        if (useFbmToggle != null) useFbmToggle.SetValueWithoutNotify(world.useFBM);
    }

    void PushToWorld()
    {
        if (seedField != null) world.seed = seedField.value;
        if (noiseScaleSlider != null) world.noiseScale = noiseScaleSlider.value;
        if (groundHeightSlider != null) world.groundHeight = groundHeightSlider.value;
        if (heightMultiplierSlider != null) world.heightMultiplier = heightMultiplierSlider.value;

        if (noiseAlgoDropdown != null && Enum.TryParse(noiseAlgoDropdown.value, true, out NoiseAlgorithm algo))
            world.noiseAlgorithm = algo;

        if (useFbmToggle != null)
            world.useFBM = useFbmToggle.value;
    }
}