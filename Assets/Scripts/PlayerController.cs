using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    public float walkSpeed = 4.0f;
    public float sprintSpeed = 7.0f;
    public float rotationSpeed = 12f;
    public float gravity = -18f;

    [Header("Esquive / Roll")]
    public float rollSpeed = 10f;
    public float rollDuration = 0.45f;

    [Header("Combate Hack 'n Slash")]
    public Transform hitOrigin;
    public float attackRadius = 1.8f;
    public float attackDamage = 35f;
    public LayerMask enemyLayer;

    [Header("Sockets / Armas Equipadas")]
    public Transform rightHandSocket;
    public GameObject equippedSword;
    public GameObject equippedSpear;
    public GameObject equippedShield;

    [Header("Interacción")]
    public float interactDistance = 3.0f;
    public LayerMask interactLayer;

    private CharacterController cc;
    private Animator anim;
    private Camera cam;
    private Vector3 verticalVel;
    private bool isRolling = false;
    private float rollTimer = 0f;
    private bool isAttacking = false;
    private int comboCounter = 0;
    private float comboTimer = 0f;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        anim = GetComponentInChildren<Animator>();
        cam = Camera.main;
        
        if (!hitOrigin) hitOrigin = transform;

        if (equippedSword) equippedSword.SetActive(false);
        if (equippedSpear) equippedSpear.SetActive(false);
        if (equippedShield) equippedShield.SetActive(false);
    }

    void Update()
    {
        if (isRolling)
        {
            cc.Move(transform.forward * rollSpeed * Time.deltaTime);
            rollTimer -= Time.deltaTime;
            if (rollTimer <= 0f) isRolling = false;
            return;
        }

        HandleCombat();
        HandleInteraction();

        if (!isAttacking)
        {
            HandleMovement();
        }
    }

    void HandleMovement()
    {
        // Usar Input clásico de forma segura con try-catch o comprobación de ejes
        float h = 0f;
        float v = 0f;
        bool sprint = false;

        try
        {
            h = Input.GetAxis("Horizontal");
            v = Input.GetAxis("Vertical");
            sprint = Input.GetKey(KeyCode.LeftShift);
        }
        catch
        {
            // Fallback directo por teclado si el Input Manager da conflicto
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            sprint = Input.GetKey(KeyCode.LeftShift);
        }

        Vector3 fwd = cam != null ? Vector3.Scale(cam.transform.forward, new Vector3(1, 0, 1)).normalized : Vector3.forward;
        Vector3 rgt = cam != null ? Vector3.Scale(cam.transform.right, new Vector3(1, 0, 1)).normalized : Vector3.right;
        Vector3 move = (fwd * v + rgt * h).normalized;

        float curSpeed = sprint ? sprintSpeed : walkSpeed;

        if (move.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            cc.Move(move * curSpeed * Time.deltaTime);
        }

        // Gravedad y suelo
        if (cc.isGrounded && verticalVel.y < 0)
        {
            verticalVel.y = -2f;
        }
        verticalVel.y += gravity * Time.deltaTime;
        cc.Move(verticalVel * Time.deltaTime);

        // Animaciones
        if (anim != null)
        {
            float speedVal = move.magnitude * (sprint ? 2f : 1f);
            anim.SetFloat("Speed", speedVal, 0.1f, Time.deltaTime);
        }

        // Esquive / Roll
        if (Input.GetKeyDown(KeyCode.Space) && cc.isGrounded)
        {
            isRolling = true;
            rollTimer = rollDuration;
            Vector3 rollDir = move.sqrMagnitude > 0.01f ? move : transform.forward;
            transform.rotation = Quaternion.LookRotation(rollDir);
            if (anim != null) anim.SetTrigger("Roll");
        }
    }

    void HandleCombat()
    {
        if (comboTimer > 0f)
        {
            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0f) comboCounter = 0;
        }

        if (Input.GetMouseButtonDown(0))
        {
            isAttacking = true;
            comboCounter = (comboCounter % 3) + 1;
            comboTimer = 1.1f;

            if (anim != null)
            {
                anim.SetInteger("ComboStep", comboCounter);
                anim.SetTrigger("Attack");
            }

            Collider[] hits = Physics.OverlapSphere(hitOrigin.position + transform.forward * 1.0f, attackRadius, enemyLayer);
            foreach (var h in hits)
            {
                if (h.TryGetComponent<EnemyHealth>(out var enemy))
                {
                    enemy.TakeDamage(attackDamage);
                }
            }

            CancelInvoke(nameof(StopAttack));
            Invoke(nameof(StopAttack), 0.5f);
        }
    }

    void StopAttack()
    {
        isAttacking = false;
    }

    void HandleInteraction()
    {
        if (Input.GetKeyDown(KeyCode.E) && cam != null)
        {
            Ray r = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(r, out RaycastHit hit, interactDistance + 1.5f, interactLayer))
            {
                IInteractable obj = hit.collider.GetComponent<IInteractable>();
                if (obj != null)
                {
                    obj.Interact();
                }
            }
        }
    }

    public void EquipWeapon(WeaponPickup.WeaponType tipo)
    {
        if (equippedSword) equippedSword.SetActive(false);
        if (equippedSpear) equippedSpear.SetActive(false);

        switch (tipo)
        {
            case WeaponPickup.WeaponType.Espada:
                if (equippedSword) equippedSword.SetActive(true);
                attackDamage = 35f;
                break;
            case WeaponPickup.WeaponType.Lanza:
                if (equippedSpear) equippedSpear.SetActive(true);
                attackDamage = 45f;
                break;
            case WeaponPickup.WeaponType.Escudo:
                if (equippedShield) equippedShield.SetActive(true);
                break;
        }

        if (anim != null) anim.SetTrigger("Equip");
    }

    private void OnDrawGizmosSelected()
    {
        if (!hitOrigin) hitOrigin = transform;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(hitOrigin.position + transform.forward * 1.0f, attackRadius);
    }
}