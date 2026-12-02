using UnityEngine;

public class NpcIA : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;

    [Header("Parámetros del Animator (ajusta los nombres si usaste otros)")]
    public string paramVelocidad = "Velocidad";
    public string paramAtacar = "Atacar";
    public string paramMorir = "Morir";

    [Header("Salud y Combate")]
    public float vidaMaxima = 80f;
    public float danoAtaque = 15f;
    public float enfriamientoAtaque = 1.8f;

    [Header("Movimiento y Detección")]
    public float velocidadCaminar = 2.8f;
    public float velocidadRotacion = 8f;
    public float rangoDeteccion = 12f;
    public float rangoAtaque = 2.0f;

    private float vidaActual;
    private Transform jugador;
    private float siguienteAtaque;
    private float tiempoBloqueoMovimiento;
    private bool estaMuerto;

    void Start()
    {
        vidaActual = vidaMaxima;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
        if (objJugador != null)
            jugador = objJugador.transform;
    }

    void Update()
    {
        if (estaMuerto || jugador == null || animator == null) return;

        // Pausa el desplazamiento mientras ejecuta el golpe
        if (Time.time < tiempoBloqueoMovimiento)
        {
            SetVelocidadSafe(0f);
            return;
        }

        Vector3 direccion = jugador.position - transform.position;
        direccion.y = 0f;
        float distancia = direccion.magnitude;

        if (distancia <= rangoDeteccion)
        {
            // Girar suavemente hacia el jugador
            if (direccion.sqrMagnitude > 0.01f)
            {
                Quaternion rotObjetivo = Quaternion.LookRotation(direccion);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, Time.deltaTime * velocidadRotacion);
            }

            // 1. En rango de ataque: detenerse y golpear
            if (distancia <= rangoAtaque)
            {
                SetVelocidadSafe(0f);

                if (Time.time >= siguienteAtaque)
                {
                    TriggerSafe(paramAtacar);
                    AplicarDanoAlJugador();

                    siguienteAtaque = Time.time + enfriamientoAtaque;
                    tiempoBloqueoMovimiento = Time.time + 0.9f;
                }
            }
            // 2. En rango de detección pero lejos: caminar hacia el jugador
            else
            {
                transform.position += transform.forward * (velocidadCaminar * Time.deltaTime);
                SetVelocidadSafe(velocidadCaminar);
            }
        }
        else
        {
            // Fuera de rango: quedarse en Idle (Take 001)
            SetVelocidadSafe(0f);
        }
    }

    void AplicarDanoAlJugador()
    {
        if (jugador == null) return;

        // Envía el daño si el jugador tiene un método RecibirDano(float)
        jugador.SendMessage("RecibirDano", danoAtaque, SendMessageOptions.DontRequireReceiver);
        Debug.Log($"[PugaloIA] Atacó al jugador causando {danoAtaque} de daño.");
    }

    // Método público para cuando Carolynn o Maki golpeen a Rig_Pugalo
    public void RecibirDano(float cantidad)
    {
        if (estaMuerto) return;

        vidaActual -= cantidad;

        if (vidaActual <= 0f)
        {
            vidaActual = 0f;
            Morir();
        }
    }

    void Morir()
    {
        estaMuerto = true;
        SetVelocidadSafe(0f);
        TriggerSafe(paramMorir);

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // Libera el cupo del Spawner después de 4 segundos
        Destroy(gameObject, 4f);
    }

    // Evita errores en consola si algún parámetro tiene otro nombre en NpcController
    void SetVelocidadSafe(float valor)
    {
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == paramVelocidad && p.type == AnimatorControllerParameterType.Float)
            {
                animator.SetFloat(paramVelocidad, valor);
                return;
            }
        }
    }

    void TriggerSafe(string nombreTrigger)
    {
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == nombreTrigger && p.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(nombreTrigger);
                return;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoAtaque);
    }
}