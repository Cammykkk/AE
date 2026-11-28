using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class FixPhysicsAndWeapons : MonoBehaviour
{
    void Start()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        Collider col = GetComponent<Collider>();

        // 1. Configuración robusta del Rigidbody
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        // 2. Configuración del Collider
        if (col != null)
        {
            col.isTrigger = false; 
        }

        // 3. Añadir WeaponPickup de forma segura si no lo tiene
        if (GetComponent<WeaponPickup>() == null)
        {
            gameObject.AddComponent<WeaponPickup>();
        }
    }
}
