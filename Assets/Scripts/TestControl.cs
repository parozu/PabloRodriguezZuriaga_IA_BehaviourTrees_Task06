using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TestControl : MonoBehaviour
{
    [Header("Objetos del mundo")]
    [SerializeField] GameObject gem;
    [SerializeField] GameObject monaLisa;
    [SerializeField] Alarm alarm; //Solo para mostrar su estado en pantalla

    [SerializeField] GameObject guard;
    [SerializeField] bool guardEnabledOnStart = true;   // desmárcalo para evaluar los escenarios base

    [Header("Teclas")]
    [SerializeField] Key toggleGemKey = Key.G;
    [SerializeField] Key toggleMonaLisaKey = Key.M;
    [SerializeField] Key restartKey = Key.R;
    [SerializeField] Key toggleGuardKey = Key.H;


    void Start()
    {
        if (guard != null) guard.SetActive(guardEnabledOnStart);
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard[toggleGemKey].wasPressedThisFrame) Toggle(gem);
        if (keyboard[toggleMonaLisaKey].wasPressedThisFrame) Toggle(monaLisa);
        if (keyboard[toggleGuardKey].wasPressedThisFrame) Toggle(guard);
        if (keyboard[restartKey].wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    static void Toggle(GameObject obj)
    {
        if (obj == null) return;
        obj.SetActive(!obj.activeSelf);
        Debug.Log($"[Test] {obj.name}: {(obj.activeSelf ? "ACTIVADO" : "DESACTIVADO")}");
    }

    // Panel de ayuda en la esquina superior derecha.
    void OnGUI()
    {
        const float width = 230f;
        GUILayout.BeginArea(new Rect(Screen.width - width - 10f, 10f, width, 155f), GUI.skin.box);
        GUILayout.Label("<b>CONTROLES</b>", RichLabel());
        GUILayout.Label($"G  Gema:      {OnOff(gem)}");
        GUILayout.Label($"M  Mona Lisa: {OnOff(monaLisa)}");
        GUILayout.Label($"A  Alarma:    {(alarm != null && alarm.IsActive ? "ON" : "OFF")}");
        GUILayout.Label($"H  Guardia:   {OnOff(guard)}");
        GUILayout.Label("R  Reiniciar escena");
        GUILayout.EndArea();
    }

    static string OnOff(GameObject obj) => obj != null && obj.activeSelf ? "ON" : "OFF";
    static GUIStyle RichLabel() => new GUIStyle(GUI.skin.label) { richText = true };
}
