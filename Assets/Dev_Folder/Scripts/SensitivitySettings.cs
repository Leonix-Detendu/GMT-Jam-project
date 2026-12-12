using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Persists and applies a sensitivity multiplier to orbital camera axes
/// and bow aiming sensitivity.
/// </summary>
public class SensitivitySettings : MonoBehaviour
{
    [Header("UI & Targets")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private CinemachineInputAxisController cameraInputController;
    [SerializeField] private BowAndAimController bowController;

    private const string PrefKey = "MouseSensitivity";

    private float[] initialGains;
    private float initialAimSensitivity;

    private void Start()
    {
        // Cache baseline axis gains so slider adjustments scale cleanly from initial values
        if (cameraInputController != null)
        {
            int count = cameraInputController.Controllers.Count;
            initialGains = new float[count];

            for (int i = 0; i < count; i++)
            {
                initialGains[i] = cameraInputController.Controllers[i].Input.Gain;
            }
        }

        if (bowController != null)
        {
            initialAimSensitivity = bowController.aimSensitivity;
        }

        float savedSens = PlayerPrefs.GetFloat(PrefKey, 1f);

        if (sensitivitySlider != null)
        {
            sensitivitySlider.value = savedSens;
            sensitivitySlider.onValueChanged.AddListener(ApplySensitivity);
        }

        ApplySensitivity(savedSens);
    }

    private void OnDestroy()
    {
        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(ApplySensitivity);
        }
    }

    /// <summary>
    /// Applies a sensitivity multiplier to camera and aiming settings and saves it.
    /// </summary>
    public void ApplySensitivity(float multiplier)
    {
        PlayerPrefs.SetFloat(PrefKey, multiplier);

        if (cameraInputController != null && initialGains != null)
        {
            int count = Mathf.Min(initialGains.Length, cameraInputController.Controllers.Count);
            for (int i = 0; i < count; i++)
            {
                cameraInputController.Controllers[i].Input.Gain = initialGains[i] * multiplier;
            }
        }

        if (bowController != null)
        {
            bowController.aimSensitivity = initialAimSensitivity * multiplier;
        }
    }
}