using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerInputs : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;
    public Transform camaraTransform;

    [Header("Movimiento")]
    public float velocidadCaminar = 3.5f;
    public float velocidadBloqueo = 1.8f;
    public float gravedad = -20f;
    public float suavizadoGiro = 12f;

    [Header("Combate Espada y Escudo")]
    public float danoEspada = 35f;
    public float rangoEspada = 2.4f;
    public float retardoGolpeEspada = 0.35f;
    public float enfriamientoAtaque = 0.7f;
    public LayerMask capasEnemigos;

    [Header("Salud y Reacción al Daño")]
    public float vidaMaxima = 100f;
    public float vidaActual = 100f;
    [Range(0f, 1f)]
    public float reduccionConEscudo = 0.85f;

    [Header("Parámetros del Animator")]
    public string paramMoveX = "MoveX";
    public string paramMoveY = "MoveY";
    public string paramVelocidad = "Velocidad";
    public string triggerAtacar = "Atacar";
    public string intCombo = "Combo";
    public string boolBloqueando = "Bloqueando";
    public string triggerImpacto = "Impacto";
    public string triggerMuerte = "Morir";

    private CharacterController controller;
    private Vector3 velocidadVertical;
    private float siguienteAtaque;
    private int pasoCombo;
    private float tiempoUltimoCombo;
    private bool estaBloqueando;
    private bool estaAtacando;
    private bool estaMuerto;

    void Start()
    {
        vidaActual = vidaMaxima;
        controller = GetComponent<CharacterController>();

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (camaraTransform == null && Camera.main != null) camaraTransform = Camera.main.transform;
    }

    void Update()
    {
        if (estaMuerto) return;

        ManejarBloqueo();
        ManejarAtaque();
        ManejarMovimiento();
    }

    void ManejarMovimiento()
    {
        if (controller.isGrounded && velocidadVertical.y < 0f)
            velocidadVertical.y = -3f;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        // Orientar movimiento respecto a la cámara
        Vector3 forward = camaraTransform != null ? camaraTransform.forward : transform.forward;
        Vector3 right = camaraTransform != null ? camaraTransform.right : transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 direccionMovimiento = (forward * v + right * h).normalized;
        float velocidadActual = estaBloqueando ? velocidadBloqueo : velocidadCaminar;

        if (!estaAtacando)
        {
            if (direccionMovimiento.sqrMagnitude > 0.01f || estaBloqueando)
            {
                Quaternion rotacionObjetivo = Quaternion.LookRotation(forward);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * suavizadoGiro);
            }

            controller.Move((direccionMovimiento * velocidadActual + velocidadVertical) * Time.deltaTime);
        }
        else
        {
            controller.Move(velocidadVertical * Time.deltaTime);
        }

        // Enviar ejes locales y Velocidad al Animator del Player
        Vector3 dirLocal = transform.InverseTransformDirection(direccionMovimiento);
        float magnitudMov = estaAtacando ? 0f : dirLocal.magnitude;

        SetFloatSeguro(paramMoveX, estaAtacando ? 0f : dirLocal.x);
        SetFloatSeguro(paramMoveY, estaAtacando ? 0f : dirLocal.z);
        SetFloatSeguro(paramVelocidad, magnitudMov);
    }

    void ManejarBloqueo()
    {
        estaBloqueando = Input.GetMouseButton(1) && !estaAtacando;
        SetBoolSeguro(boolBloqueando, estaBloqueando);
    }

    void ManejarAtaque()
    {
        if (Time.time - tiempoUltimoCombo > 1.5f) pasoCombo = 0;

        if (Input.GetMouseButtonDown(0) && Time.time >= siguienteAtaque && !estaBloqueando)
        {
            siguienteAtaque = Time.time + enfriamientoAtaque;
            tiempoUltimoCombo = Time.time;

            SetIntSeguro(intCombo, pasoCombo);
            SetTriggerSeguro(triggerAtacar);

            pasoCombo = (pasoCombo + 1) % 3;
            StartCoroutine(EjecutarGolpeEspada());
        }
    }

    IEnumerator EjecutarGolpeEspada()
    {
        estaAtacando = true;
        yield return new WaitForSeconds(retardoGolpeEspada);

        Vector3 origenGolpe = transform.position + Vector3.up * 1.0f + transform.forward * (rangoEspada * 0.5f);
        Collider[] golpeados = (capasEnemigos.value != 0)
            ? Physics.OverlapSphere(origenGolpe, rangoEspada * 0.75f, capasEnemigos)
            : Physics.OverlapSphere(origenGolpe, rangoEspada * 0.75f);

        foreach (Collider col in golpeados)
        {
            if (col.transform.root == transform.root) continue;
            col.transform.root.BroadcastMessage("RecibirDano", danoEspada, SendMessageOptions.DontRequireReceiver);
        }

        yield return new WaitForSeconds(0.35f);
        estaAtacando = false;
    }

    public void RecibirDano(float cantidad)
    {
        if (estaMuerto) return;

        if (animator == null) animator = GetComponentInChildren<Animator>();

        if (estaBloqueando)
        {
            float danoMitigado = cantidad * (1f - reduccionConEscudo);
            vidaActual -= danoMitigado;
            Debug.Log($"[Player] Golpe bloqueado. Daño: {danoMitigado} | Vida: {vidaActual}");
        }
        else
        {
            vidaActual -= cantidad;

            if (animator != null)
            {
                if (TieneParametro(triggerImpacto, AnimatorControllerParameterType.Trigger))
                {
                    animator.SetTrigger(triggerImpacto);
                    Debug.Log($"[Player] ¡Impacto recibido! Trigger '{triggerImpacto}' activado. Vida: {vidaActual}");
                }
                else
                {
                    Debug.LogError($"[Player] El Animator NO tiene un Trigger llamado '{triggerImpacto}'. Revisa la pestaña Parameters de tu Player.");
                }
            }
        }

        if (vidaActual <= 0f)
        {
            vidaActual = 0f;
            MorirJugador();
        }
    }

    void MorirJugador()
    {
        estaMuerto = true;
        StopAllCoroutines();
        SetTriggerSeguro(triggerMuerte);
        Debug.Log("[Player] El personaje ha muerto.");
    }

    void SetFloatSeguro(string nombre, float valor)
    {
        if (animator != null && TieneParametro(nombre, AnimatorControllerParameterType.Float))
            animator.SetFloat(nombre, valor, 0.08f, Time.deltaTime);
    }

    void SetBoolSeguro(string nombre, bool valor)
    {
        if (animator != null && TieneParametro(nombre, AnimatorControllerParameterType.Bool))
            animator.SetBool(nombre, valor);
    }

    void SetIntSeguro(string nombre, int valor)
    {
        if (animator != null && TieneParametro(nombre, AnimatorControllerParameterType.Int))
            animator.SetInteger(nombre, valor);
    }

    void SetTriggerSeguro(string nombre)
    {
        if (animator != null && TieneParametro(nombre, AnimatorControllerParameterType.Trigger))
            animator.SetTrigger(nombre);
    }

    bool TieneParametro(string nombre, AnimatorControllerParameterType tipo)
    {
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == nombre && p.type == tipo) return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 origenGolpe = transform.position + Vector3.up * 1.0f + transform.forward * (rangoEspada * 0.5f);
        Gizmos.DrawWireSphere(origenGolpe, rangoEspada * 0.75f);
    }
}