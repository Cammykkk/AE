using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    public float mouseSensitivity = 3.0f;
    private float rotX = 0f;
    private Transform playerBody;

    void Start()
    {
        // Encontrar al padre automáticamente si es hijo del jugador
        playerBody = transform.parent;
        
        // Bloquear y ocultar el cursor obligatoriamente al iniciar
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Forzar bloqueo si se hace clic en la pantalla por si se liberó por error
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Obtener movimiento del mouse horizontal y vertical
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        rotX -= mouseY;
        rotX = Mathf.Clamp(rotX, -80f, 80f);

        // Rotar la cámara en el eje vertical (mirar arriba y abajo)
        transform.localRotation = Quaternion.Euler(rotX, 0f, 0f);

        // Rotar todo el cuerpo del jugador en el eje horizontal (girar a los lados)
        if (playerBody != null)
        {
            playerBody.Rotate(Vector3.up * mouseX);
        }
    }
}