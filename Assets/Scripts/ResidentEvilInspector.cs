using UnityEngine;
using UnityEngine.UI;

public class ResidentEvilInspector : MonoBehaviour
{
    public static ResidentEvilInspector Instance;

    [Header("UI")]
    public GameObject inspectPanel;
    public Text titleText;
    public Text descriptionText;
    public Transform inspectAnchor;

    [Header("Sensibilidad")]
    public float rotateSpeed = 5.0f;

    private GameObject currentInspectedObject;
    private bool isInspecting = false;

    void Awake()
    {
        Instance = this;
        if (inspectPanel) inspectPanel.SetActive(false);
    }

    void Update()
    {
        if (!isInspecting) return;

        // Rotación con el ratón (estilo RE)
        if (Input.GetMouseButton(0) && currentInspectedObject)
        {
            float rotX = Input.GetAxis("Mouse X") * rotateSpeed;
            float rotY = Input.GetAxis("Mouse Y") * rotateSpeed;
            currentInspectedObject.transform.Rotate(Vector3.up, -rotX, Space.World);
            currentInspectedObject.transform.Rotate(Vector3.right, rotY, Space.World);
        }

        // Salir de la inspección
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
        {
            CloseInspection();
        }
    }

    public void OpenInspection(GameObject modelPrefab, string title, string desc)
    {
        isInspecting = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (inspectPanel) inspectPanel.SetActive(true);
        if (titleText) titleText.text = title;
        if (descriptionText) descriptionText.text = desc;

        if (currentInspectedObject) Destroy(currentInspectedObject);
        if (modelPrefab && inspectAnchor)
        {
            currentInspectedObject = Instantiate(modelPrefab, inspectAnchor.position, inspectAnchor.rotation, inspectAnchor);
            currentInspectedObject.transform.localScale = Vector3.one;
        }
    }

    public void CloseInspection()
    {
        isInspecting = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (inspectPanel) inspectPanel.SetActive(false);
        if (currentInspectedObject) Destroy(currentInspectedObject);
    }
}