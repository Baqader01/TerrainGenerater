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
    Button exportButton;


    //Rebuild after user stops moving sliders for a short moment
    [SerializeField] private float debounceSeconds = 0.12f;

    float lastChangeTime = -999f;
    bool pendingRegen;

    void Awake()
    {
        if (!world) world = FindFirstObjectByType<World>();

        var root = GetComponent<UIDocument>().rootVisualElement;

        noiseAlgoDropdown = root.Q<DropdownField>("Noise_Algorithm");
        seedField = root.Q<IntegerField>("Seed");
        noiseScaleSlider = root.Q<Slider>("Noise_Scale");
        groundHeightSlider = root.Q<SliderInt>("Ground_Height");
        heightMultiplierSlider = root.Q<SliderInt>("Height_Multiplier");
        exportButton = root.Q<Button>("Export_Button");

        //noise algorithms
        noiseAlgoDropdown.choices = new List<string> { "Perlin", "Simplex" };
        noiseAlgoDropdown.SetValueWithoutNotify(world.noiseAlgorithm.ToString());
        noiseAlgoDropdown.RegisterValueChangedCallback(evt =>
        {
            if (Enum.TryParse(evt.newValue, out NoiseAlgorithm algo))
                world.noiseAlgorithm = algo;

            // Force regen immediately
            world.RegenerateWorld();
        });

        // keyboard cant mess up sliders
        noiseScaleSlider.focusable = false;
        groundHeightSlider.focusable = false;
        heightMultiplierSlider.focusable = false;

        PullFromWorld();

        // Hook events
        seedField.RegisterValueChangedCallback(evt =>
        {
            world.seed = evt.newValue;
            ScheduleRegen();
        });

        noiseScaleSlider.RegisterValueChangedCallback(evt =>
        {
            world.noiseScale = evt.newValue;
            ScheduleRegen();
        });

        groundHeightSlider.RegisterValueChangedCallback(evt =>
        {
            world.groundHeight = evt.newValue;
            ScheduleRegen();
        });

        heightMultiplierSlider.RegisterValueChangedCallback(evt =>
        {
            world.heightMultiplier = evt.newValue;
            ScheduleRegen();
        });


        exportButton.clicked += () =>
        {
            PushToWorld();
            world.RegenerateWorld();
            HeightmapExporter.ExportPng(world);
        };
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

    void PullFromWorld()
    {
        // Avoid triggering callbacks during initial set
        seedField.SetValueWithoutNotify(world.seed);
        noiseScaleSlider.SetValueWithoutNotify(world.noiseScale);
        groundHeightSlider.SetValueWithoutNotify(world.groundHeight);
        heightMultiplierSlider.SetValueWithoutNotify(world.heightMultiplier);
    }

    void PushToWorld()
    {
        world.seed = seedField.value;
        world.noiseScale = noiseScaleSlider.value;
        world.groundHeight = groundHeightSlider.value;
        world.heightMultiplier = heightMultiplierSlider.value;
    }
}