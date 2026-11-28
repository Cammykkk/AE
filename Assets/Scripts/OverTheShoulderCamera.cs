using UnityEngine;

public class OverTheShoulderCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 shoulderOffset = new Vector3(0.65f, 1.6f, -2.4f);
    public float mouseSensitivity = 2.5f;
    public float smoothSpeed = 15f;
    public LayerMask collisionLayers;

    private float rotX = 0f;
    private float rotY = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Vector3 rot = transform.eulerAngles;
        rotX = rot.x;
        rotY = rot.y;
    }

    void LateUpdate()
    {
        if (!target) return;

        // Si hay una cinemática/menú activo, omitir control de mouse
        if (Cursor.lockState != CursorLockMode.Locked) return;

        rotY += Input.GetAxis("Mouse X") * mouseSensitivity;
        rotX -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        rotX = Mathf.Clamp(rotX, -35f, 60f);

        Quaternion targetRotation = Quaternion.Euler(rotX, rotY, 0);

        Vector3 desiredPosition = target.position + targetRotation * shoulderOffset;

        // Anti-clipping contra muros de la mazmorra
        Vector3 origin = target.position + Vector3.up * shoulderOffset.y;
        if (Physics.Linecast(origin, desiredPosition, out RaycastHit hit, collisionLayers))
        {
            desiredPosition = hit.point + hit.normal * 0.2f;
        }

        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.rotation = targetRotation;
    }
}