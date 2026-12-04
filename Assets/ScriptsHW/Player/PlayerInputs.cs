using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerInputs : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;
    public Transform camaraTransform;

    [Header("Antorcha en Mano (Linterna en Tiempo Real)")]
    public KeyCode teclaAntorcha = KeyCode.F;
    public GameObject objetoAntorchaMano;
    public Light spotLightAntorcha;
    public ParticleSystem fuegoAntorcha;
    public ParticleSystem humoAntorcha;
    public float retardoAparicionModelo = 0.25f;
    public float retardoPrenderLlama = 1.15f;
    public float duracionTotalEquiparAntorcha = 1.85f;
    public float retardoGuardarModelo = 0.55f;
    public float duracionTotalGuardarAntorcha = 1.15f;
    public bool iniciarConAntorcha = false;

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
    public AudioClip sonidoSacarAntorcha;
    public AudioClip sonidoPrenderAntorcha;
    public AudioClip sonidoFuegoAntorcha;
    public AudioClip sonidoGuardarAntorcha;

    [Header("Recorte Exacto de Duración (Segundos)")]
    public float duracionSonidoEspada = 0.85f;
    public float duracionSonidoEscudo = 0.80f;
    public float duracionSonidoDano = 0.90f;
    public float adelantoInicioPasos = 0f;
    public float adelantoInicioEspada = 0f;

    [Header("Movimiento y Salto")]
    public float velocidadCaminar = 3.5f;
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
    public string boolMuerto = "Muerto";
    [Tooltip("Nombre exacto del estado de morir en tu Animator (ej. Morir, Die o Death)")]
    public string nombreEstadoMuerte = "Morir";
    public string boolTieneAntorcha = "TieneAntorcha";
    public string triggerEquiparAntorcha = "EquiparAntorcha";
    public string triggerDesequiparAntorcha = "DesequiparAntorcha";

    private CharacterController controller;
    private Coroutine corrutinaCorteCombate;
    private Coroutine corrutinaAntorcha;
    private Vector3 velocidadVertical;
    private float siguienteAtaque;
    private int pasoCombo;
    private float tiempoUltimoCombo;
    private bool estaBloqueando;
    private bool estabaBloqueando;
    private bool estaAtacando;
    private bool estaMuerto;
    private bool antorchaEquipada;
    private bool cambiandoAntorcha;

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

        antorchaEquipada = iniciarConAntorcha;
        if (objetoAntorchaMano != null) objetoAntorchaMano.SetActive(antorchaEquipada);
        EncenderLuzYFuego(antorchaEquipada);
        SetBoolSeguro(boolTieneAntorcha, antorchaEquipada);

        if (antorchaEquipada) IniciarLoopFuegoAntorcha();
    }

    void Update()
    {
        // Verificación continua: si la vida llega a 0 por cualquier motivo, muere de inmediato
        if (vidaActual <= 0f && !estaMuerto)
        {
            vidaActual = 0f;
            MorirJugador();
            return;
        }

        if (estaMuerto)
        {
            CortarPasosAhora();
            return;
        }

        ManejarAntorcha();
        ManejarBloqueo();
        ManejarAtaque();
        ManejarMovimientoYSalto();
    }

    void ManejarAntorcha()
    {
        if (Input.GetKeyDown(teclaAntorcha) && !estaAtacando && !cambiandoAntorcha && !estaBloqueando && controller.isGrounded)
        {
            if (corrutinaAntorcha != null) StopCoroutine(corrutinaAntorcha);

            if (!antorchaEquipada)
                corrutinaAntorcha = StartCoroutine(SecuenciaEquiparYPrenderAntorcha());
            else
                corrutinaAntorcha = StartCoroutine(SecuenciaGuardarAntorcha());
        }
    }

    IEnumerator SecuenciaEquiparYPrenderAntorcha()
    {
        cambiandoAntorcha = true;
        antorchaEquipada = true;
        float tiempoInicio = Time.time;

        CortarPasosAhora();
        SetBoolSeguro(boolTieneAntorcha, true);
        SetTriggerSeguro(triggerEquiparAntorcha);

        if (sonidoSacarAntorcha != null)
            TocarSonidoCombate(sonidoSacarAntorcha, 0.7f, 0f, 0.85f);

        yield return new WaitForSeconds(retardoAparicionModelo);
        if (objetoAntorchaMano != null) objetoAntorchaMano.SetActive(true);
        EncenderLuzYFuego(false);

        float esperaRestante = Mathf.Max(0.05f, retardoPrenderLlama - retardoAparicionModelo);
        yield return new WaitForSeconds(esperaRestante);

        EncenderLuzYFuego(true);

        if (sonidoPrenderAntorcha != null)
        {
            float duracionPrender = Mathf.Min(sonidoPrenderAntorcha.length, 0.9f);
            TocarSonidoCombate(sonidoPrenderAntorcha, duracionPrender, 0f, 1f);
            yield return new WaitForSeconds(duracionPrender);
        }

        if (antorchaEquipada)
        {
            IniciarLoopFuegoAntorcha();
        }

        float tiempoTranscurrido = Time.time - tiempoInicio;
        float tiempoRestanteAnim = duracionTotalEquiparAntorcha - tiempoTranscurrido;
        if (tiempoRestanteAnim > 0f)
        {
            yield return new WaitForSeconds(tiempoRestanteAnim);
        }

        cambiandoAntorcha = false;
    }

    IEnumerator SecuenciaGuardarAntorcha()
    {
        cambiandoAntorcha = true;
        antorchaEquipada = false;
        float tiempoInicio = Time.time;

        CortarPasosAhora();
        EncenderLuzYFuego(false);
        DetenerLoopFuegoAntorcha();

        SetBoolSeguro(boolTieneAntorcha, false);
        SetTriggerSeguro(triggerDesequiparAntorcha);

        if (sonidoGuardarAntorcha != null)
            TocarSonidoCombate(sonidoGuardarAntorcha, 0.7f, 0f, 0.85f);

        yield return new WaitForSeconds(retardoGuardarModelo);
        if (objetoAntorchaMano != null) objetoAntorchaMano.SetActive(false);

        float tiempoTranscurrido = Time.time - tiempoInicio;
        float tiempoRestanteAnim = duracionTotalGuardarAntorcha - tiempoTranscurrido;
        if (tiempoRestanteAnim > 0f)
        {
            yield return new WaitForSeconds(tiempoRestanteAnim);
        }

        cambiandoAntorcha = false;
    }

    void IniciarLoopFuegoAntorcha()
    {
        if (audioCombate == null || sonidoFuegoAntorcha == null) return;

        if (corrutinaCorteCombate != null)
            StopCoroutine(corrutinaCorteCombate);

        audioCombate.Stop();
        audioCombate.clip = sonidoFuegoAntorcha;
        audioCombate.loop = true;
        audioCombate.volume = 0.5f;
        audioCombate.time = 0f;
        audioCombate.Play();
    }

    void DetenerLoopFuegoAntorcha()
    {
        if (audioCombate != null && audioCombate.clip == sonidoFuegoAntorcha)
        {
            audioCombate.Stop();
            audioCombate.loop = false;
            audioCombate.time = 0f;
        }
    }

    void EncenderLuzYFuego(bool encendida)
    {
        if (spotLightAntorcha != null)
            spotLightAntorcha.enabled = encendida;

        if (fuegoAntorcha != null)
        {
            if (encendida) fuegoAntorcha.Play();
            else fuegoAntorcha.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (humoAntorcha != null)
        {
            if (encendida) humoAntorcha.Play();
            else humoAntorcha.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void ManejarMovimientoYSalto()
    {
        bool tocandoSuelo = controller.isGrounded;
        bool movimientoBloqueado = estaAtacando || cambiandoAntorcha || estaBloqueando;

        if (tocandoSuelo && velocidadVertical.y < 0f)
        {
            velocidadVertical.y = -3f;
        }

        if (Input.GetButtonDown("Jump") && tocandoSuelo && !movimientoBloqueado)
        {
            velocidadVertical.y = Mathf.Sqrt(alturaSalto * -2f * gravedad);
            CortarPasosAhora();
            SetTriggerSeguro(triggerSaltar);
            if (sonidoSaltar != null)
            {
                TocarSonidoCombate(sonidoSaltar, 0.5f, 0f, 0.85f);
            }
        }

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

        if (!movimientoBloqueado)
        {
            if (direccionMovimiento.sqrMagnitude > 0.01f)
            {
                Quaternion rotacionObjetivo = Quaternion.LookRotation(forward);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * suavizadoGiro);
            }

            controller.Move((direccionMovimiento * velocidadCaminar + velocidadVertical) * Time.deltaTime);

            bool hayInputMovimiento = Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f;
            ControlarPasos(hayInputMovimiento && tocandoSuelo);
        }
        else
        {
            if (estaBloqueando)
            {
                Quaternion rotacionObjetivo = Quaternion.LookRotation(forward);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * suavizadoGiro);
            }

            controller.Move(velocidadVertical * Time.deltaTime);
            CortarPasosAhora();
        }

        Vector3 dirLocal = transform.InverseTransformDirection(direccionMovimiento);
        float magnitudMov = movimientoBloqueado ? 0f : dirLocal.magnitude;

        SetBoolSeguro(boolEnSuelo, tocandoSuelo);
        SetFloatSeguro(paramMoveX, movimientoBloqueado ? 0f : dirLocal.x);
        SetFloatSeguro(paramMoveY, movimientoBloqueado ? 0f : dirLocal.z);
        SetFloatSeguro(paramVelocidad, magnitudMov);
    }

    void ControlarPasos(bool caminandoAhora)
    {
        if (audioPasos == null || sonidoCaminar == null) return;

        if (caminandoAhora)
        {
            if (audioPasos.clip != sonidoCaminar)
                audioPasos.clip = sonidoCaminar;

            audioPasos.pitch = 1.0f;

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

        if (antorchaEquipada && !estaMuerto)
        {
            IniciarLoopFuegoAntorcha();
        }
    }

    void ManejarBloqueo()
    {
        estaBloqueando = Input.GetMouseButton(1) && !estaAtacando && !antorchaEquipada && !cambiandoAntorcha;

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

        if (Input.GetMouseButtonDown(0) && Time.time >= siguienteAtaque && !estaBloqueando && !cambiandoAntorcha)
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
        if (estaMuerto || vidaActual <= 0f) return;

        if (animator == null) animator = GetComponentInChildren<Animator>();

        if (estaBloqueando)
        {
            float danoMitigado = cantidad * (1f - reduccionConEscudo);
            AplicarDanoArmaduraYVida(danoMitigado, bloqueado: true);
            TocarSonidoCombate(sonidoEscudoCubrir, duracionSonidoEscudo, 0f, 1f);
        }
        else
        {
            AplicarDanoArmaduraYVida(cantidad, bloqueado: false);
        }

        // Si este golpe bajó la vida a 0, morir INMEDIATAMENTE sin disparar triggerImpacto
        if (vidaActual <= 0f)
        {
            vidaActual = 0f;
            MorirJugador();
            return;
        }

        if (!estaBloqueando && animator != null && TieneParametro(triggerImpacto, AnimatorControllerParameterType.Trigger))
        {
            animator.SetTrigger(triggerImpacto);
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

            if (!bloqueado && vidaActual > 0f)
                TocarSonidoCombate(sonidoDanoArmadura, duracionSonidoDano, 0f, 1f);
        }
        else
        {
            vidaActual -= cantidad;
            if (!bloqueado && vidaActual > 0f)
                TocarSonidoCombate(sonidoRecibirDano, duracionSonidoDano, 0f, 0.9f);
        }
    }

    public void MorirJugador()
    {
        if (estaMuerto) return;
        estaMuerto = true;
        vidaActual = 0f;
        cambiandoAntorcha = false;
        estaBloqueando = false;
        estaAtacando = false;

        CortarPasosAhora();
        EncenderLuzYFuego(false);
        DetenerLoopFuegoAntorcha();
        if (objetoAntorchaMano != null) objetoAntorchaMano.SetActive(false);
        StopAllCoroutines();

        if (controller != null) controller.enabled = false;

        if (animator != null)
        {
            // Limpiar cualquier trigger o bool pendiente para que no regrese a Idle
            if (TieneParametro(triggerImpacto, AnimatorControllerParameterType.Trigger))
                animator.ResetTrigger(triggerImpacto);
            if (TieneParametro(triggerAtacar, AnimatorControllerParameterType.Trigger))
                animator.ResetTrigger(triggerAtacar);
            if (TieneParametro(triggerSaltar, AnimatorControllerParameterType.Trigger))
                animator.ResetTrigger(triggerSaltar);

            SetBoolSeguro(boolBloqueando, false);
            SetBoolSeguro(boolMuerto, true);
            SetTriggerSeguro(triggerMuerte);

            // Fuerza la entrada al estado de muerte incluso si estaba en medio de una transición de golpe
            if (!string.IsNullOrEmpty(nombreEstadoMuerte) && animator.HasState(0, Animator.StringToHash(nombreEstadoMuerte)))
            {
                animator.CrossFadeInFixedTime(nombreEstadoMuerte, 0.1f, 0);
            }
        }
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