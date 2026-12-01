using UnityEngine;
using UnityEngine.InputSystem;

public class Alarm : MonoBehaviour
{
    [SerializeField] bool isActive;
    [SerializeField] Key toggleKey = Key.A;

    [Header("Feedback visual")]
    [SerializeField] Light alarmLight;
    [SerializeField] float blinkSpeed = 4f;

    float baseIntensity;

    public bool IsActive => isActive;

    public void Activate()
    {
        isActive = true;
        Debug.Log("[Alarma] activada");
    }

    public void Deactivate()
    {
        isActive = false;
        Debug.Log("[Alarma] Desactivada");
    }

    public void Toggle()
    {
        if (isActive) Deactivate();
        else Activate();
    }

    void Awake()
    {
        if (alarmLight != null) baseIntensity = alarmLight.intensity;
    }

    void Update()
    {
        // Input de prueba (no es lógica de decisión del NPC).
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            Toggle();

        UpdateVisuals();
    }

    // Luz roja parpadeando mientras la alarma está activa.
    void UpdateVisuals()
    {
        if (alarmLight == null) return;

        alarmLight.enabled = isActive;
        if (isActive)
            alarmLight.intensity = baseIntensity * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.time * blinkSpeed)));
    }
}
