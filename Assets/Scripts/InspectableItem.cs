using UnityEngine;

public class InspectableItem : MonoBehaviour, IInteractable
{
    public string itemTitle = "Reliquia Antigua";
    [TextArea(2, 4)]
    public string itemDescription = "Un objeto dejado atrás por los guardianes de la mazmorra...";
    public GameObject inspectPrefab;

    public void Interact()
    {
        if (ResidentEvilInspector.Instance != null)
        {
            ResidentEvilInspector.Instance.OpenInspection(inspectPrefab ? inspectPrefab : gameObject, itemTitle, itemDescription);
        }
    }
}