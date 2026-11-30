using System.Collections;
using UnityEngine;

public class FogataInteractiva : MonoBehaviour
{
    [Header("Sistemas de Partículas de la Fogata")]
    public ParticleSystem psFuego;
    public ParticleSystem psHumo;
    public ParticleSystem psChispas;

    [Header("Interacción (Tecla E)")]
    public KeyCode teclaInteractuar = KeyCode.E;
    public float radioInteraccion = 3.0f;
    public bool iniciarEncendida = true;
    public float segundosHumoResidual = 3.0f;

    [Header("Brisa Muy Leve (Opcional)")]
    public bool activarVientoLeve = true;
    public Vector3 direccionViento = new Vector3(1f, 0f, 0.5f);
    public float fuerzaVientoFuego = 0.08f;   // Muy sutil para no deformar la llama
    public float fuerzaVientoHumo = 0.28f;    // Inclinación suave en el humo
    public float velocidadRafagas = 0.9f;

    [Header("Luz de la Fogata")]
    public Light luzFogata;
    public float intensidadMinima = 2.4f;
    public float intensidadMaxima = 3.4f;

    [Header("Audio 3D (Encendida y Apagado)")]
    public AudioClip sonidoFogataEncendida;
    public AudioClip sonidoApagarFogata;
    [Range(0f, 1f)] public float volumenMinimo = 0.25f;
    [Range(0f, 1f)] public float volumenMaximo = 0.8f;
    [Range(0f, 1f)] public float volumenApagado = 0.9f;
    public float distanciaMinimaAudio = 2.5f;
    public float distanciaMaximaAudio = 16f;

    private AudioSource audioLoop;
    private Transform jugador;
    private bool estaEncendida;
    private float semillaRuido;
    private float siguienteChequeoAudio;
    private float radioInteraccionSqr;
    private float distanciaMaxAudioSqr;
    private Coroutine rutinaApagado;

    void Start()
    {
        semillaRuido = Random.Range(0f, 100f);
        radioInteraccionSqr = radioInteraccion * radioInteraccion;
        distanciaMaxAudioSqr = distanciaMaximaAudio * distanciaMaximaAudio;

        GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
        if (objJugador != null) jugador = objJugador.transform;

        ConfigurarAudioLoop();

        estaEncendida = iniciarEncendida;
        AplicarEstadoInicial(estaEncendida);
    }

    void ConfigurarAudioLoop()
    {
        audioLoop = GetComponent<AudioSource>();
        if (audioLoop == null) audioLoop = gameObject.AddComponent<AudioSource>();

        audioLoop.clip = sonidoFogataEncendida;
        audioLoop.loop = true;
        audioLoop.playOnAwake = false;
        audioLoop.spatialBlend = 1.0f;
        audioLoop.rolloffMode = AudioRolloffMode.Logarithmic;
        audioLoop.minDistance = distanciaMinimaAudio;
        audioLoop.maxDistance = distanciaMaximaAudio;
        audioLoop.enabled = false;
    }

    void Update()
    {
        // 1. Interacción con E dentro del radio de la fogata
        if (jugador != null && Input.GetKeyDown(teclaInteractuar))
        {
            float distSqr = (transform.position - jugador.position).sqrMagnitude;
            if (distSqr <= radioInteraccionSqr)
            {
                estaEncendida = !estaEncendida;
                if (rutinaApagado != null) StopCoroutine(rutinaApagado);

                if (estaEncendida) EncenderFogata();
                else rutinaApagado = StartCoroutine(ApagarFogata());
            }
        }

        // 2. Brisa muy leve (o cero empuje si desmarcas Activar Viento Leve)
        float rafaga = Mathf.PerlinNoise(semillaRuido, Time.time * velocidadRafagas);
        Vector3 dir = direccionViento.normalized;

        if (activarVientoLeve)
        {
            if (estaEncendida)
            {
                Vector3 empujeFuego = dir * (fuerzaVientoFuego * (0.5f + rafaga * 0.5f));
                AplicarEmpujeSuave(psFuego, empujeFuego);
                AplicarEmpujeSuave(psChispas, empujeFuego * 1.1f);
            }

            if (psHumo != null && psHumo.isEmitting)
            {
                Vector3 empujeHumo = dir * (fuerzaVientoHumo * (0.5f + rafaga * 0.5f));
                AplicarEmpujeSuave(psHumo, empujeHumo);
            }
        }
        else
        {
            DesactivarEmpuje(psFuego);
            DesactivarEmpuje(psChispas);
            DesactivarEmpuje(psHumo);
        }

        // 3. Parpadeo cálido y natural de la luz
        if (estaEncendida && luzFogata != null && luzFogata.enabled)
        {
            float parpadeo = Mathf.PerlinNoise(semillaRuido + 20f, Time.time * 8f);
            luzFogata.intensity = Mathf.Lerp(intensidadMinima, intensidadMaxima, Mathf.Lerp(rafaga, parpadeo, 0.5f));
        }

        // 4. Audio continuo solo si está encendida y cerca del jugador
        GestionarAudioContinuo(rafaga);
    }

    void AplicarEmpujeSuave(ParticleSystem ps, Vector3 empuje)
    {
        if (ps == null) return;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(empuje.x);
        vel.y = new ParticleSystem.MinMaxCurve(empuje.y);
        vel.z = new ParticleSystem.MinMaxCurve(empuje.z);
    }

    void DesactivarEmpuje(ParticleSystem ps)
    {
        if (ps == null) return;
        var vel = ps.velocityOverLifetime;
        if (vel.enabled) vel.enabled = false;
    }

    void AplicarEstadoInicial(bool encendida)
    {
        if (psFuego != null) { if (encendida) psFuego.Play(); else psFuego.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        if (psHumo != null) { if (encendida) psHumo.Play(); else psHumo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        if (psChispas != null) { if (encendida) psChispas.Play(); else psChispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }

        if (luzFogata != null)
        {
            luzFogata.enabled = encendida;
            if (encendida) luzFogata.intensity = intensidadMaxima;
        }
    }

    void EncenderFogata()
    {
        if (psFuego != null) psFuego.Play();
        if (psHumo != null) psHumo.Play();
        if (psChispas != null) psChispas.Play();

        if (luzFogata != null)
        {
            luzFogata.enabled = true;
            luzFogata.intensity = intensidadMaxima;
        }
    }

    IEnumerator ApagarFogata()
    {
        if (psFuego != null) psFuego.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (psChispas != null) psChispas.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        if (audioLoop != null && audioLoop.enabled)
        {
            audioLoop.Stop();
            audioLoop.enabled = false;
        }

        if (sonidoApagarFogata != null)
        {
            ReproducirSonidoApagado3D();
        }

        if (luzFogata != null)
        {
            float inicio = luzFogata.intensity;
            float t = 0f;
            while (t < 1.0f)
            {
                t += Time.deltaTime;
                luzFogata.intensity = Mathf.Lerp(inicio, 0f, t / 1.0f);
                yield return null;
            }
            luzFogata.enabled = false;
        }

        yield return new WaitForSeconds(segundosHumoResidual);
        if (psHumo != null && !estaEncendida)
        {
            psHumo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void ReproducirSonidoApagado3D()
    {
        GameObject tempAudio = new GameObject("AudioApagadoFogata");
        tempAudio.transform.position = transform.position;

        AudioSource src = tempAudio.AddComponent<AudioSource>();
        src.clip = sonidoApagarFogata;
        src.volume = volumenApagado;
        src.spatialBlend = 1.0f;
        src.minDistance = distanciaMinimaAudio;
        src.maxDistance = distanciaMaximaAudio;
        src.Play();

        Destroy(tempAudio, sonidoApagarFogata.length + 0.1f);
    }

    void GestionarAudioContinuo(float rafaga)
    {
        if (!estaEncendida || sonidoFogataEncendida == null || audioLoop == null || jugador == null)
        {
            if (audioLoop != null && audioLoop.enabled)
            {
                audioLoop.Stop();
                audioLoop.enabled = false;
            }
            return;
        }

        if (Time.time >= siguienteChequeoAudio)
        {
            siguienteChequeoAudio = Time.time + 0.25f;
            float distSqr = (transform.position - jugador.position).sqrMagnitude;

            if (distSqr <= distanciaMaxAudioSqr)
            {
                if (!audioLoop.enabled)
                {
                    audioLoop.enabled = true;
                    audioLoop.Play();
                }
            }
            else if (audioLoop.enabled)
            {
                audioLoop.Stop();
                audioLoop.enabled = false;
            }
        }

        if (audioLoop.enabled && audioLoop.isPlaying)
        {
            audioLoop.volume = Mathf.Lerp(volumenMinimo, volumenMaximo, rafaga);
            audioLoop.pitch = Mathf.Lerp(0.95f, 1.05f, rafaga);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.45f, 0f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, radioInteraccion);
    }
}