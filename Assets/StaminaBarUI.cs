using UnityEngine;
using UnityEngine.UI;

public class StaminaBarUI : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private FloatVariableSO currentStamina;
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private GameEventSO onStaminaChanged;

    [Header("UI")]
    [SerializeField] private Slider slider;

    private void OnEnable()
    {
        if (onStaminaChanged != null)
        {
            onStaminaChanged.RegisterListener(SyncSlider);
        }

        SyncSlider();
    }

    private void OnDisable()
    {
        if (onStaminaChanged != null)
        {
            onStaminaChanged.UnregisterListener(SyncSlider);
        }
    }

    private void SyncSlider()
    {
        if (slider == null || currentStamina == null || maxStamina <= 0f)
        {
            return;
        }

        slider.value = Mathf.Clamp01(currentStamina.value / maxStamina);
    }
}