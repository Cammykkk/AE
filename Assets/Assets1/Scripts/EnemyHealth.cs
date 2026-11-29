using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public float maxHealth = 60f;
    public bool isBossElNul = false;
    public GameObject unlockBarrierOnDeath;

    private float currentHealth;
    private Animator anim;
    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;
        anim = GetComponentInChildren<Animator>();
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth -= amount;
        if (anim) anim.SetTrigger("Hit");

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        if (anim) anim.SetTrigger("Die");

        if (isBossElNul && unlockBarrierOnDeath != null)
        {
            unlockBarrierOnDeath.SetActive(false);
        }

        // Desactivar colisiones y eliminar tras animación
        if (TryGetComponent<Collider>(out var col)) col.enabled = false;
        Destroy(gameObject, 2.5f);
    }
}