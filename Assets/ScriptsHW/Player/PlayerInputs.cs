using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerInputs : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;
    public Transform camaraTransform;

    [Header("Canales de Audio (Arrastrar 2 AudioSource distintos)")]
    public AudioSource audioPasos;
    public AudioSource audioCombate;

    [Header("Clips de Audio del Player")]
    public AudioClip sonidoCaminar;
    public AudioClip sonidoSaltar;
    public AudioClip sonidoEspadaAire;
    public AudioClip sonidoEspadaChoque;
    public AudioClip sonidoEscudoCubrir;
    public AudioClip sonidoRecibirDano;
    public AudioClip sonidoDanoArmadura;

    [Header("Recorte Exacto de Duración (Segundos)")]
    [Tooltip("Tiempo máximo que suena cada golpe de espada antes de cortarse (0 = entero)")]
    public float duracionSonidoEspada = 0.85f;
    [Tooltip("Tiempo máximo que suena el escudo al cubrirse (0 = entero)")]
    public float duracionSonidoEscudo = 0.80f;
    [Tooltip("Tiempo máximo que suena el impacto al recibir daño (0 = entero)")]
    public float duracionSonidoDano = 0.90f;
    [Tooltip("Si el audio de pasos tiene silencio al inicio, adelántalo aquí (ej. 0.15)")]
    public float adelantoInicioPasos = 0f;
    [Tooltip("Si el audio de espada tiene silencio al inicio, adelántalo aquí (ej. 0.1)")]
    public float adelantoInicioEspada = 0f;

    [Header("Movimiento y Salto")]
    public float velocidadCaminar = 3.5f;
    public float velocidadBloqueo = 1.8f;
    public float alturaSalto = 1.4f;
    public float gravedad = -20f;
    public float suavizadoGiro = 12f;

    [Header("Combate Espada y Escudo")]
    public float danoEspada = 35f;
    public float rangoEspada = 2.4f;
    public float retardoGolpeEspada = 0.30f;
    public float enfriamientoAtaque = 0.70f;
    public LayerMask capasEnemigos;

    [Header("Salud y Armadura")]
    public float vidaMaxima = 100f;
    public float vidaActual = 100f;
    public float armaduraMaxima = 50f;
    public float armaduraActual = 50f;
    [Range(0f, 1f)]
    public float reduccionConEscudo = 0.85f;

    [Header("Parámetros del Animator")]
    public string paramMoveX = "MoveX";
    public string paramMoveY = "MoveY";
    public string paramVelocidad = "Velocidad";
    public string triggerSaltar = "Saltar";
    public string boolEnSuelo = "EnSuelo";
    public string triggerAtacar = "Atacar";
    public string intCombo = "Combo";
    public string boolBloqueando = "Bloqueando";
    public string triggerImpacto = "Impacto";
    public string triggerMuerte = "Morir";

    private CharacterController controller;
    private Coroutine corrutinaCorteCombate;
    private Vector3 velocidadVertical;
    private float siguienteAtaque;
    private int pasoCombo;
    private float tiempoUltimoCombo;
    private bool estaBloqueando;
    private bool estabaBloqueando;
    private bool estaAtacando;
    private bool estaMuerto;

    void Start()
    {
        vidaActual = vidaMaxima;
        armaduraActual = armaduraMaxima;
        controller = GetComponent<CharacterController>();

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (camaraTransform == null && Camera.main != null) camaraTransform = Camera.main.transform;

        AudioSource[] fuentes = GetComponents<AudioSource>();
        if (audioPasos == null && fuentes.Length > 0) audioPasos = fuentes[0];
        if (audioCombate == null && fuentes.Length > 1) audioCombate = fuentes[1];

        if (audioPasos != null)
        {
            audioPasos.Stop();
            audioPasos.playOnAwake = false;
            audioPasos.loop = true;
            audioPasos.clip = sonidoCaminar;
        }

        if (audioCombate != null)
        {
            audioCombate.Stop();
            audioCombate.playOnAwake = false;
            audioCombate.loop = false;
        }
    }

    void Update()
    {
        if (estaMuerto)
        {
            CortarPasosAhora();
            return;
        }

        ManejarBloqueo();
        ManejarAtaque();
        ManejarMovimientoYSalto();
    }

    void ManejarMovimientoYSalto()
    {
        bool tocandoSuelo = controller.isGrounded;

        if (tocandoSuelo && velocidadVertical.y < 0f)
        {
            velocidadVertical.y = -3f;
        }

        // Salto con Barra Espaciadora (Input "Jump")
        if (Input.GetButtonDown("Jump") && tocandoSuelo && !estaAtacando && !estaBloqueando)
        {
            velocidadVertical.y = Mathf.Sqrt(alturaSalto * -2f * gravedad);
            CortarPasosAhora();
            SetTriggerSeguro(triggerSaltar);
            if (sonidoSaltar != null)
            {
                TocarSonidoCombate(sonidoSaltar, 0.5f, 0f, 0.85f);
            }
        }

        // Aplicar gravedad en cada frame
        velocidadVertical.y += gravedad * Time.deltaTime;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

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

            bool hayInputMovimiento = Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f;
            ControlarPasos(hayInputMovimiento && tocandoSuelo);
        }
        else
        {
            controller.Move(velocidadVertical * Time.deltaTime);
            CortarPasosAhora();
        }

        Vector3 dirLocal = transform.InverseTransformDirection(direccionMovimiento);
        float magnitudMov = estaAtacando ? 0f : dirLocal.magnitude;

        SetBoolSeguro(boolEnSuelo, tocandoSuelo);
        SetFloatSeguro(paramMoveX, estaAtacando ? 0f : dirLocal.x);
        SetFloatSeguro(paramMoveY, estaAtacando ? 0f : dirLocal.z);
        SetFloatSeguro(paramVelocidad, magnitudMov);
    }

    void ControlarPasos(bool caminandoAhora)
    {
        if (audioPasos == null || sonidoCaminar == null) return;

        if (caminandoAhora)
        {
            if (audioPasos.clip != sonidoCaminar)
                audioPasos.clip = sonidoCaminar;

            audioPasos.pitch = estaBloqueando ? 0.8f : 1.0f;

            if (!audioPasos.isPlaying)
            {
                audioPasos.time = Mathf.Clamp(adelantoInicioPasos, 0f, Mathf.Max(0f, sonidoCaminar.length - 0.05f));
                audioPasos.Play();
            }
        }
        else
        {
            CortarPasosAhora();
        }
    }

    void CortarPasosAhora()
    {
        if (audioPasos != null && audioPasos.isPlaying)
        {
            audioPasos.Stop();
            audioPasos.time = 0f;
        }
    }

    void TocarSonidoCombate(AudioClip clip, float duracionMaxima, float adelantoInicio = 0f, float volumen = 1f)
    {
        if (clip == null || audioCombate == null) return;

        if (corrutinaCorteCombate != null)
            StopCoroutine(corrutinaCorteCombate);

        audioCombate.Stop();
        audioCombate.loop = false;
        audioCombate.clip = clip;
        audioCombate.volume = volumen;
        audioCombate.time = Mathf.Clamp(adelantoInicio, 0f, Mathf.Max(0f, clip.length - 0.05f));
        audioCombate.Play();

        if (duracionMaxima > 0f)
        {
            corrutinaCorteCombate = StartCoroutine(DetenerCombateEn(duracionMaxima));
        }
    }

    IEnumerator DetenerCombateEn(float segundos)
    {
        yield return new WaitForSeconds(segundos);
        if (audioCombate != null && audioCombate.isPlaying)
        {
            audioCombate.Stop();
            audioCombate.time = 0f;
        }
    }

    void ManejarBloqueo()
    {
        estaBloqueando = Input.GetMouseButton(1) && !estaAtacando;

        if (estaBloqueando && !estabaBloqueando)
        {
            TocarSonidoCombate(sonidoEscudoCubrir, duracionSonidoEscudo, 0f, 0.9f);
        }
        estabaBloqueando = estaBloqueando;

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
        CortarPasosAhora();

        TocarSonidoCombate(sonidoEspadaAire, duracionSonidoEspada, adelantoInicioEspada, 0.85f);

        yield return new WaitForSeconds(retardoGolpeEspada);

        Vector3 origenGolpe = transform.position + Vector3.up * 1.0f + transform.forward * (rangoEspada * 0.5f);
        Collider[] golpeados = (capasEnemigos.value != 0)
            ? Physics.OverlapSphere(origenGolpe, rangoEspada * 0.75f, capasEnemigos)
            : Physics.OverlapSphere(origenGolpe, rangoEspada * 0.75f);

        bool impactoAlgo = false;
        foreach (Collider col in golpeados)
        {
            if (col.transform.root == transform.root) continue;
            impactoAlgo = true;
            col.transform.root.BroadcastMessage("RecibirDano", danoEspada, SendMessageOptions.DontRequireReceiver);
        }

        if (impactoAlgo)
        {
            TocarSonidoCombate(sonidoEspadaChoque, duracionSonidoEspada, 0f, 1f);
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
            AplicarDanoArmaduraYVida(danoMitigado, bloqueado: true);
            TocarSonidoCombate(sonidoEscudoCubrir, duracionSonidoEscudo, 0f, 1f);
            return;
        }

        AplicarDanoArmaduraYVida(cantidad, bloqueado: false);

        if (animator != null && TieneParametro(triggerImpacto, AnimatorControllerParameterType.Trigger))
        {
            animator.SetTrigger(triggerImpacto);
        }

        if (vidaActual <= 0f)
        {
            vidaActual = 0f;
            MorirJugador();
        }
    }

    void AplicarDanoArmaduraYVida(float cantidad, bool bloqueado)
    {
        if (armaduraActual > 0f)
        {
            float absorbido = Mathf.Min(armaduraActual, cantidad);
            armaduraActual -= absorbido;
            float sobrante = cantidad - absorbido;
            vidaActual -= sobrante;

            if (!bloqueado) TocarSonidoCombate(sonidoDanoArmadura, duracionSonidoDano, 0f, 1f);
        }
        else
        {
            vidaActual -= cantidad;
            if (!bloqueado) TocarSonidoCombate(sonidoRecibirDano, duracionSonidoDano, 0f, 0.9f);
        }
    }

    void MorirJugador()
    {
        estaMuerto = true;
        CortarPasosAhora();
        StopAllCoroutines();
        SetTriggerSeguro(triggerMuerte);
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