using UnityEngine;

public class WeaponPickup : MonoBehaviour, IInteractable
{
    public enum WeaponType { Espada, Lanza, Escudo }

    [Header("Tipo de Arma")]
    public WeaponType tipoArma = WeaponType.Espada;

    [Header("Animación de flotación")]
    public float rotSpeed = 50f;
    public float floatSpeed = 2f;
    public float floatHeight = 0.1f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
        Collider col = GetComponent<Collider>();
        if (col == null) col = gameObject.AddComponent<BoxCollider>();
        col.isTrigger = true;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotSpeed * Time.deltaTime, Space.World);
        transform.position = startPos + new Vector3(0, Mathf.Sin(Time.time * floatSpeed) * floatHeight, 0);
    }

    public void Interact()
    {
        Equipar();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Equipar();
        }
    }

    private void Equipar()
    {
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            player.EquipWeapon(tipoArma);
            Destroy(gameObject);
        }
    }
}