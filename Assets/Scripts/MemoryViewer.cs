using UnityEngine;
using UnityEngine.UI;

public class MemoryViewer : MonoBehaviour, IInteractable
{
    [Header("Datos del Recuerdo")]
    public string titulo = "Día 1";
    [TextArea(2, 5)]
    public string descripcion = "Un recuerdo especial guardado aquí.";
    public Texture2D fotoRecuerdo;

    [Header("UI del Visor")]
    public static GameObject panelRecuerdoGlobal;
    public static RawImage imagenSlot;
    public static Text textoTituloSlot;
    public static Text textoDescSlot;

    public void Interact()
    {
        if (!panelRecuerdoGlobal) return;

        panelRecuerdoGlobal.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (imagenSlot && fotoRecuerdo) imagenSlot.texture = fotoRecuerdo;
        if (textoTituloSlot) textoTituloSlot.text = titulo;
        if (textoDescSlot) textoDescSlot.text = descripcion;
    }

    void Update()
    {
        if (panelRecuerdoGlobal && panelRecuerdoGlobal.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
            {
                panelRecuerdoGlobal.SetActive(false);
                Time.timeScale = 1f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
}