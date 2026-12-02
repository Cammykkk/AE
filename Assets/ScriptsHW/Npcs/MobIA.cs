using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MobIA : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;
    public Transform objetivoJugador;

    [Header("Combate y Rangos")]
    public float vidaMaxima = 200f;
    public float danoAtaque = 25f;
    public float rangoDeteccion = 20f;
    public float rangoAtaque = 2.1f;
    public float enfriamientoAtaque = 1.4f;
    public float retardoImpacto = 0.4f;
    public float tiempoDesaparicion = 3.5f;

    [Header("Velocidades y Gravedad")]
    public float velocidadPatrulla = 2.0f;
    public float velocidadPersecucion = 5.5f;
    public float radioPatrulla = 7f;
    public float gravedad = -25f;

    private CharacterController controller;
    private Vector3 puntoOrigen;
    private Vector3 destinoPatrulla;
    private float velocidadY;
    private float vidaActual;
    private float siguienteAtaque;
    private float temporizadorPatrulla;
    private bool enAlerta;
    private bool ocupandoAccion;
    private bool estaMuerto;

    private static readonly int HashMoveX = Animator.StringToHash("MoveX");
    private static readonly int HashMoveY = Animator.StringToHash("MoveY");
    private static readonly int HashAtacar = Animator.StringToHash("Atacar");
    private static readonly int HashTipoAtaque = Animator.StringToHash("TipoAtaque");
    private static readonly int HashRecibirDano = Animator.StringToHash("RecibirDano");
    private static readonly int HashTipoHit = Animator.StringToHash("TipoHit");
    private static readonly int HashRugir = Animator.StringToHash("Rugir");
    private static readonly int HashMorir = Animator.StringToHash("Morir");

    void Start()
    {
        vidaActual = vidaMaxima;
        puntoOrigen = transform.position;
        destinoPatrulla = puntoOrigen;
        controller = GetComponent<CharacterController>();

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (objetivoJugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) objetivoJugador = p.transform;
        }
    }

    void Update()
    {
        if (estaMuerto || objetivoJugador == null) return;

        // Gravedad vertical independiente
        if (controller.isGrounded && velocidadY < 0f)
            velocidadY = -2f;
        else
            velocidadY += gravedad * Time.deltaTime;

        Vector3 posMobPlana = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 posPlayerPlana = new Vector3(objetivoJugador.position.x, 0f, objetivoJugador.position.z);
        float distancia = Vector3.Distance(posMobPlana, posPlayerPlana);

        float animY = 0f;
        Vector3 avanceHorizontal = Vector3.zero;

        if (distancia <= rangoDeteccion)
        {
            if (!enAlerta)
            {
                enAlerta = true;
                if (animator != null) animator.SetTrigger(HashRugir);
                StartCoroutine(BloquearPorSegundos(0.75f));
                return;
            }

            // Girar hacia el jugador en el plano XZ
            Vector3 direccion = (posPlayerPlana - posMobPlana).normalized;
            if (direccion.sqrMagnitude > 0.001f)
            {
                Quaternion rotObjetivo = Quaternion.LookRotation(direccion);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, Time.deltaTime * 10f);
            }

            if (ocupandoAccion)
            {
                animY = 0f;
            }
            else if (distancia > rangoAtaque)
            {
                // Avanzar hacia el jugador
                avanceHorizontal = direccion * velocidadPersecucion;
                animY = 1f;
            }
            else
            {
                // Atacar al estar dentro de rangoAtaque
                animY = 0f;
                if (Time.time >= siguienteAtaque)
                {
                    siguienteAtaque = Time.time + enfriamientoAtaque;
                    StartCoroutine(EjecutarAtaque());
                }
            }
        }
        else
        {
            enAlerta = false;
            temporizadorPatrulla -= Time.deltaTime;

            Vector3 dirDestino = destinoPatrulla - transform.position;
            dirDestino.y = 0f;

            if (temporizadorPatrulla <= 0f || dirDestino.magnitude < 1.0f)
            {
                Vector2 circulo = Random.insideUnitCircle * radioPatrulla;
                destinoPatrulla = puntoOrigen + new Vector3(circulo.x, 0f, circulo.y);
                temporizadorPatrulla = Random.Range(3f, 6f);
            }
            else
            {
                Vector3 dirNorm = dirDestino.normalized;
                Quaternion rot = Quaternion.LookRotation(dirNorm);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 8f);
                avanceHorizontal = dirNorm * velocidadPatrulla;
                animY = 0.5f;
            }
        }

        // Aplicar movimiento y verificar desplazamiento horizontal real
        Vector3 antesXZ = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 movimientoTotal = avanceHorizontal + Vector3.up * velocidadY;
        controller.Move(movimientoTotal * Time.deltaTime);
        Vector3 despuesXZ = new Vector3(transform.position.x, 0f, transform.position.z);

        // Si el CharacterController bloqueó el avance horizontal (por colliders del escenario/suelo), forzar el desplazamiento XZ
        if (avanceHorizontal.sqrMagnitude > 0.01f && Vector3.Distance(antesXZ, despuesXZ) < 0.0005f)
        {
            transform.position += avanceHorizontal * Time.deltaTime;
        }

        if (animator != null)
        {
            animator.SetFloat(HashMoveX, 0f, 0.1f, Time.deltaTime);
            animator.SetFloat(HashMoveY, animY, 0.1f, Time.deltaTime);
        }
    }

    IEnumerator BloquearPorSegundos(float segundos)
    {
        ocupandoAccion = true;
        yield return new WaitForSeconds(segundos);
        ocupandoAccion = false;
    }

    IEnumerator EjecutarAtaque()
    {
        ocupandoAccion = true;

        int ataque = Random.Range(0, 6);
        if (animator != null)
        {
            animator.SetInteger(HashTipoAtaque, ataque);
            animator.SetTrigger(HashAtacar);
        }

        yield return new WaitForSeconds(retardoImpacto);

        if (!estaMuerto && objetivoJugador != null)
        {
            Vector3 posMobPlana = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 posPlayerPlana = new Vector3(objetivoJugador.position.x, 0f, objetivoJugador.position.z);

            if (Vector3.Distance(posMobPlana, posPlayerPlana) <= rangoAtaque + 0.8f)
            {
                // Busca el componente PlayerInputs en toda la jerarquía del jugador y llama directo a RecibirDano
                PlayerInputs playerScript = objetivoJugador.GetComponentInParent<PlayerInputs>();
                if (playerScript == null) playerScript = objetivoJugador.GetComponentInChildren<PlayerInputs>();

                if (playerScript != null)
                {
                    playerScript.RecibirDano(danoAtaque);
                }
                else
                {
                    objetivoJugador.root.BroadcastMessage("RecibirDano", danoAtaque, SendMessageOptions.DontRequireReceiver);
                    Debug.LogWarning("[Mob] No se encontró PlayerInputs en el jugador; se envió BroadcastMessage.");
                }
            }
        }

        yield return new WaitForSeconds(0.55f);
        ocupandoAccion = false;
    }

    public void RecibirDano(float cantidad)
    {
        if (estaMuerto) return;

        vidaActual -= cantidad;
        enAlerta = true;

        if (vidaActual <= 0f)
        {
            vidaActual = 0f;
            Morir();
        }
        else if (animator != null)
        {
            int hitAleatorio = Random.Range(0, 3);
            animator.SetInteger(HashTipoHit, hitAleatorio);
            animator.SetTrigger(HashRecibirDano);
        }
    }

    void Morir()
    {
        estaMuerto = true;
        StopAllCoroutines();
        if (animator != null)
        {
            animator.SetFloat(HashMoveX, 0f);
            animator.SetFloat(HashMoveY, 0f);
            animator.SetTrigger(HashMorir);
        }
        controller.enabled = false;
        Destroy(gameObject, tiempoDesaparicion);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoAtaque);
    }
}