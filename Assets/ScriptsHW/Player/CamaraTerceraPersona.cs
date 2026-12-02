using UnityEngine;
using UnityEngine.InputSystem;

public class CamaraTerceraPersona : MonoBehaviour
{
    [Header("Objetivo")]
    public Transform objetivo; // Arrastra aquí a tu Player (Sword And Shield Idle / Paladin)
    public Vector3 offsetAltura = new Vector3(0f, 1.6f, 0f); // Altura del pecho/hombros

    [Header("Distancia y Zoom")]
    public float distancia = 4.5f;
    public float distanciaMin = 2.0f;
    public float distanciaMax = 8.0f;
    public float velocidadZoom = 2.0f;

    [Header("Rotación con Ratón")]
    public float sensibilidadX = 0.2f;
    public float sensibilidadY = 0.15f;
    public float limiteVerticalMin = -25f; // Qué tanto puedes mirar hacia arriba
    public float limiteVerticalMax = 65f;  // Qué tanto puedes mirar desde arriba
    public bool bloquearCursor = true;

    [Header("Colisión con Paredes")]
    public LayerMask capasObstaculos; // Selecciona Default / Terrain / Environment (NO Player)
    public float margenPared = 0.25f;

    private float rotacionX;
    private float rotacionY = 15f;

    void Start()
    {
        if (objetivo == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) objetivo = playerObj.transform;
        }

        if (objetivo != null)
            rotacionX = objetivo.eulerAngles.y;

        if (bloquearCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void LateUpdate()
    {
        if (objetivo == null) return;

        Mouse raton = Mouse.current;
        Keyboard teclado = Keyboard.current;

        // Permitir liberar/bloquear cursor con la tecla Escape
        if (teclado != null && teclado.escapeKey.wasPressedThisFrame)
        {
            bool estaBloqueado = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = estaBloqueado ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = estaBloqueado;
        }

        if (raton != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 deltaRaton = raton.delta.ReadValue();
            rotacionX += deltaRaton.x * sensibilidadX;
            rotacionY -= deltaRaton.y * sensibilidadY;
            rotacionY = Mathf.Clamp(rotacionY, limiteVerticalMin, limiteVerticalMax);

            // Zoom con la rueda del ratón
            float scroll = raton.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                distancia -= Mathf.Sign(scroll) * velocidadZoom * 0.5f;
                distancia = Mathf.Clamp(distancia, distanciaMin, distanciaMax);
            }
        }

        Quaternion rotacion = Quaternion.Euler(rotacionY, rotacionX, 0f);
        Vector3 puntoPivote = objetivo.position + offsetAltura;
        Vector3 direccionCamara = rotacion * Vector3.back;

        // Evitar que la cámara atraviese muros o el suelo
        float distanciaFinal = distancia;
        if (Physics.Raycast(puntoPivote, direccionCamara, out RaycastHit hit, distancia, capasObstaculos))
        {
            distanciaFinal = Mathf.Max(0.5f, hit.distance - margenPared);
        }

        transform.position = puntoPivote + direccionCamara * distanciaFinal;
        transform.LookAt(puntoPivote);
    }
}