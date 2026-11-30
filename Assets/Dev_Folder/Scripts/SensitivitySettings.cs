using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;

public class SensitivitySettings : MonoBehaviour
{
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private CinemachineInputAxisController cameraInputController;
    [SerializeField] private BowAndAimController bowController;

    private float[] initialGains;
    private float initialAimSensitivity;
    private const string PrefKey = "MouseSensitivity";

    private void Start()
    {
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

    public void ApplySensitivity(float multiplier)
    {
        PlayerPrefs.SetFloat(PrefKey, multiplier);

        if (cameraInputController != null && initialGains != null)
        {
            for (int i = 0; i < cameraInputController.Controllers.Count; i++)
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
