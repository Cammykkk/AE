using UnityEngine;

public class NullIA : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;

    [Header("Salud")]
    public float vidaMaxima = 100f;
    private float vidaActual;

    [Header("Movimiento y Distancias")]
    public float velocidadCaminar = 2.6f;
    public float velocidadRotacion = 7f;
    public float rangoDeteccion = 8f;
    public float rangoHechizo = 4f;       // Distancia para spellcast1 (TipoAtaque = 2)
    public float rangoCuerpoACuerpo = 2f;  // Distancia para atack1 (0) y atack2 (1)

    [Header("Tiempos de Ataque")]
    public float enfriamientoCuerpoACuerpo = 2.0f;
    public float enfriamientoHechizo = 4.5f;

    private Transform jugador;
    private float siguienteAtaqueCuerpo;
    private float siguienteHechizo;
    private float tiempoBloqueoMovimiento;
    private bool estaMuerto;

    private static readonly int HashVelocidad = Animator.StringToHash("Velocidad");
    private static readonly int HashTipoAtaque = Animator.StringToHash("TipoAtaque");
    private static readonly int HashAtacar = Animator.StringToHash("Atacar");
    private static readonly int HashRecibirDano = Animator.StringToHash("RecibirDano");
    private static readonly int HashMorir = Animator.StringToHash("Morir");

    void Start()
    {
        vidaActual = vidaMaxima;

        if (animator == null) animator = GetComponentInChildren<Animator>();

        GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
        if (objJugador != null) jugador = objJugador.transform;
    }

    void Update()
    {
        if (estaMuerto || jugador == null || animator == null) return;

        // Pausa el avance mientras ejecuta un golpe o recibe daño
        if (Time.time < tiempoBloqueoMovimiento)
        {
            animator.SetFloat(HashVelocidad, 0f);
            return;
        }

        Vector3 direccion = jugador.position - transform.position;
        direccion.y = 0f;
        float distancia = direccion.magnitude;

        if (distancia <= rangoDeteccion)
        {
            // Rotar suavemente hacia el jugador
            if (direccion.sqrMagnitude > 0.01f)
            {
                Quaternion rotObjetivo = Quaternion.LookRotation(direccion);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, Time.deltaTime * velocidadRotacion);
            }

            // 1. Ataque cuerpo a cuerpo aleatorio (atack1 o atack2)
            if (distancia <= rangoCuerpoACuerpo)
            {
                animator.SetFloat(HashVelocidad, 0f);

                if (Time.time >= siguienteAtaqueCuerpo)
                {
                    int ataqueElegido = Random.Range(0, 2); // 0 = atack1, 1 = atack2
                    animator.SetInteger(HashTipoAtaque, ataqueElegido);
                    animator.SetTrigger(HashAtacar);

                    siguienteAtaqueCuerpo = Time.time + enfriamientoCuerpoACuerpo;
                    tiempoBloqueoMovimiento = Time.time + 1.1f;
                }
            }
            // 2. Ataque de hechizo a media distancia (spellcast1)
            else if (distancia <= rangoHechizo && Time.time >= siguienteHechizo)
            {
                animator.SetFloat(HashVelocidad, 0f);
                animator.SetInteger(HashTipoAtaque, 2); // 2 = spellcast1
                animator.SetTrigger(HashAtacar);

                siguienteHechizo = Time.time + enfriamientoHechizo;
                tiempoBloqueoMovimiento = Time.time + 1.4f;
            }
            // 3. Perseguir caminando al jugador
            else
            {
                transform.position += transform.forward * (velocidadCaminar * Time.deltaTime);
                animator.SetFloat(HashVelocidad, velocidadCaminar);
            }
        }
        else
        {
            animator.SetFloat(HashVelocidad, 0f);
        }
    }

    public void RecibirDano(float cantidad)
    {
        if (estaMuerto) return;

        vidaActual -= cantidad;

        if (vidaActual <= 0f)
        {
            vidaActual = 0f;
            Morir();
        }
        else
        {
            animator.SetTrigger(HashRecibirDano);
            tiempoBloqueoMovimiento = Time.time + 0.5f;
        }
    }

    void Morir()
    {
        estaMuerto = true;
        animator.SetFloat(HashVelocidad, 0f);
        animator.SetTrigger(HashMorir);

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Destroy(gameObject, 5f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);

        Gizmos.color = new Color(0.6f, 0.2f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, rangoHechizo);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoCuerpoACuerpo);
    }
}