using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MobIA : MonoBehaviour
{
    private static readonly List<MobIA> mobsActivos = new List<MobIA>();

    [Header("Referencias")]
    public Animator animator;
    public Transform objetivoJugador;

    [Header("Canales de Audio (Arrastrar 2 AudioSource distintos)")]
    public AudioSource audioPasos;
    public AudioSource audioCombate;

    [Header("VFX de Muerte")]
    public ParticleSystem particulasHumoMuerte;
    [Tooltip("Segundos que el humo emite partículas tras morir el mob")]
    public float duracionHumoMuerte = 0.8f;

    [Header("Clips de Audio del Mob")]
    public AudioClip sonidoCaminar;
    public AudioClip sonidoRugir;
    public AudioClip sonidoSaltar;
    public AudioClip sonidoRecibirGolpe;
    public AudioClip sonidoMorir;

    [Header("Recorte Exacto de Duración (Segundos)")]
    [Tooltip("Tiempo máximo que suena el rugido antes de cortarse (0 = entero)")]
    public float duracionSonidoRugir = 0.85f;
    [Tooltip("Tiempo máximo que suena el salto antes de cortarse (0 = entero)")]
    public float duracionSonidoSalto = 0.65f;
    [Tooltip("Tiempo máximo que suena el golpe recibido antes de cortarse (0 = entero)")]
    public float duracionSonidoGolpe = 0.60f;
    [Tooltip("Tiempo máximo que suena la muerte antes de cortarse (0 = entero)")]
    public float duracionSonidoMuerte = 1.20f;
    [Tooltip("Si el audio de pasos tiene silencio al inicio, adelántalo aquí (ej. 0.15)")]
    public float adelantoInicioPasos = 0f;

    [Header("Combate y Rangos")]
    public float vidaMaxima = 200f;
    public float danoAtaque = 25f;
    public float rangoDeteccion = 20f;
    public float rangoSaltoEmbestida = 8.5f;
    public float rangoAtaque = 2.1f;
    public float enfriamientoAtaque = 1.4f;
    public float retardoImpacto = 0.4f;
    public float tiempoDesaparicion = 3.5f;

    [Header("Estrategia, Flanqueo y Rugido")]
    [Tooltip("Duración completa de la animación de rugido (el mob no caminará hasta que termine)")]
    public float duracionAnimacionRugir = 1.6f;
    [Tooltip("Nombre del estado de rugido en el Animator para esperar a que termine")]
    public string nombreEstadoRugido = "Rugir";
    [Tooltip("Distancia a la que rodean al jugador antes de cerrar para golpear")]
    public float radioFlanqueo = 3.2f;
    [Tooltip("Distancia mínima entre mobs para que no se amontonen en bola")]
    public float distanciaSeparacionMobs = 2.0f;
    public float fuerzaSeparacion = 3.0f;

    [Header("Velocidades y Gravedad")]
    public float velocidadPatrulla = 2.0f;
    public float velocidadPersecucion = 5.5f;
    public float radioPatrulla = 7f;
    public float gravedad = -25f;

    private CharacterController controller;
    private Coroutine corrutinaCorteCombate;
    private Vector3 puntoOrigen;
    private Vector3 destinoPatrulla;
    private float velocidadY;
    private float vidaActual;
    private float siguienteAtaque;
    private float siguienteSalto;
    private float temporizadorPatrulla;
    private bool enAlerta;
    private bool estaRugiendo;
    private float finRugidoTimer;
    private bool ocupandoAccion;
    private bool estaMuerto;

    private static readonly int HashMoveX = Animator.StringToHash("MoveX");
    private static readonly int HashMoveY = Animator.StringToHash("MoveY");
    private static readonly int HashAtacar = Animator.StringToHash("Atacar");
    private static readonly int HashTipoAtaque = Animator.StringToHash("TipoAtaque");
    private static readonly int HashRecibirDano = Animator.StringToHash("RecibirDano");
    private static readonly int HashTipoHit = Animator.StringToHash("TipoHit");
    private static readonly int HashRugir = Animator.StringToHash("Rugir");
    private static readonly int HashSaltar = Animator.StringToHash("Saltar");
    private static readonly int HashMorir = Animator.StringToHash("Morir");

    void OnEnable()
    {
        if (!mobsActivos.Contains(this))
            mobsActivos.Add(this);
    }

    void OnDisable()
    {
        mobsActivos.Remove(this);
    }

    void Start()
    {
        vidaActual = vidaMaxima;
        puntoOrigen = transform.position;
        destinoPatrulla = puntoOrigen;
        controller = GetComponent<CharacterController>();

        AudioSource[] fuentes = GetComponents<AudioSource>();
        if (audioPasos == null && fuentes.Length > 0) audioPasos = fuentes[0];
        if (audioCombate == null && fuentes.Length > 1) audioCombate = fuentes[1];

        if (audioPasos != null)
        {
            audioPasos.Stop();
            audioPasos.playOnAwake = false;
            audioPasos.loop = true;
            audioPasos.spatialBlend = 1f;
            audioPasos.clip = sonidoCaminar;
        }

        if (audioCombate != null)
        {
            audioCombate.Stop();
            audioCombate.playOnAwake = false;
            audioCombate.loop = false;
            audioCombate.spatialBlend = 1f;
        }

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (objetivoJugador == null)
        {
            if (GameSpawner.PlayerInstanciado != null)
                objetivoJugador = GameSpawner.PlayerInstanciado;
            else
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) objetivoJugador = p.transform;
            }
        }
    }

    void Update()
    {
        if (estaMuerto)
        {
            CortarPasosAhora();
            return;
        }

        if (objetivoJugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) objetivoJugador = p.transform;
            else return;
        }

        if (controller.isGrounded && velocidadY < 0f)
            velocidadY = -2f;
        else
            velocidadY += gravedad * Time.deltaTime;

        Vector3 posMobPlana = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 posPlayerPlana = new Vector3(objetivoJugador.position.x, 0f, objetivoJugador.position.z);
        float distancia = Vector3.Distance(posMobPlana, posPlayerPlana);

        float animX = 0f;
        float animY = 0f;
        Vector3 avanceHorizontal = Vector3.zero;
        bool estaCaminando = false;

        if (distancia <= rangoDeteccion)
        {
            // 1. Primer contacto: iniciar rugido y quedarse completamente quieto
            if (!enAlerta)
            {
                enAlerta = true;
                estaRugiendo = true;
                ocupandoAccion = true;
                finRugidoTimer = Time.time + duracionAnimacionRugir;

                CortarPasosAhora();
                if (animator != null) animator.SetTrigger(HashRugir);
                TocarSonidoCombate(sonidoRugir, duracionSonidoRugir, 1f);
                siguienteSalto = Time.time + duracionAnimacionRugir + 1.5f;
            }

            // Girar siempre suavemente hacia el jugador (incluso mientras ruge)
            Vector3 direccionAlJugador = (posPlayerPlana - posMobPlana).normalized;
            if (direccionAlJugador.sqrMagnitude > 0.001f)
            {
                Quaternion rotObjetivo = Quaternion.LookRotation(direccionAlJugador);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, Time.deltaTime * 10f);
            }

            // 2. Mientras ruge: bloqueo total de movimiento hasta que termine la animación
            if (SigueRugiendo())
            {
                avanceHorizontal = Vector3.zero;
                animY = 0f;
                estaCaminando = false;
            }
            else if (ocupandoAccion)
            {
                animY = 0f;
            }
            else
            {
                // 3. Estrategia de flanqueo + separación entre mobs
                int rolTactico = ObtenerRolTactico(posPlayerPlana);
                Vector3 puntoObjetivoTactico = CalcularDestinoFlanqueo(posPlayerPlana, rolTactico);
                Vector3 separacion = CalcularVectorSeparacion(posMobPlana);

                Vector3 vectorHaciaTactico = (puntoObjetivoTactico - posMobPlana);
                float distATactico = vectorHaciaTactico.magnitude;

                // Solo el atacante frontal (rol 0) o quienes ya rodearon por su flanco saltan/embisten
                if (rolTactico <= 1 && distancia <= rangoSaltoEmbestida && distancia > rangoAtaque + 2.2f && Time.time >= siguienteSalto)
                {
                    siguienteSalto = Time.time + 6.5f;
                    if (animator != null) animator.SetTrigger(HashSaltar);
                    TocarSonidoCombate(sonidoSaltar, duracionSonidoSalto, 1f);
                    StartCoroutine(ImpulsoSalto(direccionAlJugador));
                }
                else if (distancia <= rangoAtaque)
                {
                    // En rango de golpe: mantener separación lateral leve y atacar
                    avanceHorizontal = separacion * 0.4f;
                    animY = 0f;

                    if (Time.time >= siguienteAtaque)
                    {
                        // Pequeño desfase según el rol para que no peguen todos en el mismo frame
                        siguienteAtaque = Time.time + enfriamientoAtaque + (rolTactico * 0.25f);
                        StartCoroutine(EjecutarAtaque());
                    }
                }
                else
                {
                    // Avanzar hacia su flanco asignado sumando la repulsión para no encimarse
                    Vector3 dirMovimiento = (vectorHaciaTactico.normalized + separacion).normalized;
                    float factorVelocidad = (rolTactico > 0 && distATactico < 1.2f) ? 0.75f : 1f;

                    avanceHorizontal = dirMovimiento * (velocidadPersecucion * factorVelocidad);
                    animY = factorVelocidad;
                    estaCaminando = true;

                    // Si se desplaza lateralmente rodeando al jugador, reflejarlo en MoveX del BlendTree
                    Vector3 dirLocal = transform.InverseTransformDirection(dirMovimiento);
                    animX = Mathf.Clamp(dirLocal.x, -1f, 1f);
                }
            }
        }
        else
        {
            enAlerta = false;
            estaRugiendo = false;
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
                estaCaminando = true;
            }
        }

        ControlarPasos(estaCaminando, animY > 0.8f ? 1.25f : 0.9f);

        Vector3 antesXZ = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 movimientoTotal = avanceHorizontal + Vector3.up * velocidadY;
        controller.Move(movimientoTotal * Time.deltaTime);
        Vector3 despuesXZ = new Vector3(transform.position.x, 0f, transform.position.z);

        // Solo aplica empuje manual de respaldo si NO está rugiendo ni ocupado en una acción
        if (!estaRugiendo && !ocupandoAccion && avanceHorizontal.sqrMagnitude > 0.01f && Vector3.Distance(antesXZ, despuesXZ) < 0.0005f)
        {
            transform.position += avanceHorizontal * Time.deltaTime;
        }

        if (animator != null)
        {
            animator.SetFloat(HashMoveX, animX, 0.1f, Time.deltaTime);
            animator.SetFloat(HashMoveY, animY, 0.1f, Time.deltaTime);
        }
    }

    bool SigueRugiendo()
    {
        if (!estaRugiendo) return false;

        bool estadoAnimatorActivo = false;
        if (animator != null && !string.IsNullOrEmpty(nombreEstadoRugido))
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.IsName(nombreEstadoRugido) && info.normalizedTime < 0.95f)
            {
                estadoAnimatorActivo = true;
            }
        }

        if (Time.time < finRugidoTimer || estadoAnimatorActivo)
        {
            return true;
        }

        estaRugiendo = false;
        ocupandoAccion = false;
        return false;
    }

    int ObtenerRolTactico(Vector3 posPlayerPlana)
    {
        // El mob más cercano al jugador toma el rol 0 (ataque frontal);
        // los siguientes toman roles 1, 2, 3... para abrirse hacia los flancos y la espalda.
        int rol = 0;
        float miDistSqr = (new Vector3(transform.position.x, 0f, transform.position.z) - posPlayerPlana).sqrMagnitude;

        foreach (MobIA otro in mobsActivos)
        {
            if (otro == null || otro == this || otro.estaMuerto || !otro.enAlerta) continue;

            float distOtroSqr = (new Vector3(otro.transform.position.x, 0f, otro.transform.position.z) - posPlayerPlana).sqrMagnitude;
            if (distOtroSqr < miDistSqr)
            {
                rol++;
            }
        }
        return rol;
    }

    Vector3 CalcularDestinoFlanqueo(Vector3 posPlayerPlana, int rolTactico)
    {
        // 0° = frente | +85° = flanco derecho | -85° = flanco izquierdo | ±145° = espalda
        float[] angulos = { 0f, 85f, -85f, 145f, -145f, 180f };
        float anguloAsignado = angulos[rolTactico % angulos.Length];

        Vector3 frenteJugador = objetivoJugador.forward;
        frenteJugador.y = 0f;
        if (frenteJugador.sqrMagnitude < 0.001f) frenteJugador = Vector3.forward;
        frenteJugador.Normalize();

        Vector3 direccionFlanco = Quaternion.Euler(0f, anguloAsignado, 0f) * frenteJugador;
        Vector3 puntoFlancoExterior = posPlayerPlana + direccionFlanco * radioFlanqueo;

        // Si es el atacante frontal (rol 0) o ya rodeó hasta su costado, cierra distancia para golpear
        float distAlFlanco = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), puntoFlancoExterior);
        if (rolTactico == 0 || distAlFlanco < 1.25f)
        {
            return posPlayerPlana + direccionFlanco * (rangoAtaque * 0.8f);
        }

        return puntoFlancoExterior;
    }

    Vector3 CalcularVectorSeparacion(Vector3 miPosPlana)
    {
        Vector3 repulsion = Vector3.zero;
        int vecinos = 0;

        foreach (MobIA otro in mobsActivos)
        {
            if (otro == null || otro == this || otro.estaMuerto) continue;

            Vector3 posOtro = new Vector3(otro.transform.position.x, 0f, otro.transform.position.z);
            Vector3 diff = miPosPlana - posOtro;
            float dist = diff.magnitude;

            if (dist > 0.01f && dist < distanciaSeparacionMobs)
            {
                repulsion += diff.normalized * ((distanciaSeparacionMobs - dist) / distanciaSeparacionMobs);
                vecinos++;
            }
        }

        if (vecinos > 0)
        {
            repulsion = (repulsion / vecinos) * fuerzaSeparacion;
        }

        return repulsion;
    }

    void ControlarPasos(bool caminandoAhora, float pitch)
    {
        if (audioPasos == null || sonidoCaminar == null) return;

        if (caminandoAhora)
        {
            if (audioPasos.clip != sonidoCaminar)
                audioPasos.clip = sonidoCaminar;

            audioPasos.pitch = pitch;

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

    void TocarSonidoCombate(AudioClip clip, float duracionMaxima, float volumen = 1f)
    {
        if (clip == null || audioCombate == null) return;

        if (corrutinaCorteCombate != null)
            StopCoroutine(corrutinaCorteCombate);

        audioCombate.Stop();
        audioCombate.loop = false;
        audioCombate.clip = clip;
        audioCombate.volume = volumen;
        audioCombate.time = 0f;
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

    IEnumerator ImpulsoSalto(Vector3 dir)
    {
        ocupandoAccion = true;
        CortarPasosAhora();
        float t = 0f;
        while (t < 0.5f)
        {
            controller.Move((dir * (velocidadPersecucion * 1.5f) + Vector3.up * velocidadY) * Time.deltaTime);
            t += Time.deltaTime;
            yield return null;
        }
        ocupandoAccion = false;
    }

    IEnumerator EjecutarAtaque()
    {
        ocupandoAccion = true;
        CortarPasosAhora();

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
                PlayerInputs playerScript = objetivoJugador.GetComponentInParent<PlayerInputs>();
                if (playerScript == null) playerScript = objetivoJugador.GetComponentInChildren<PlayerInputs>();

                if (playerScript != null)
                    playerScript.RecibirDano(danoAtaque);
                else
                    objetivoJugador.root.BroadcastMessage("RecibirDano", danoAtaque, SendMessageOptions.DontRequireReceiver);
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
        estaRugiendo = false;
        TocarSonidoCombate(sonidoRecibirGolpe, duracionSonidoGolpe, 1f);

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
        mobsActivos.Remove(this);
        CortarPasosAhora();
        StopAllCoroutines();
        TocarSonidoCombate(sonidoMorir, duracionSonidoMuerte, 1f);

        if (particulasHumoMuerte != null)
        {
            ParticleSystem humo = Instantiate(particulasHumoMuerte, transform.position + Vector3.up * 0.8f, Quaternion.identity);
            humo.Play();
            StartCoroutine(DetenerYLimpiarHumo(humo, duracionHumoMuerte));
        }

        if (animator != null)
        {
            animator.SetFloat(HashMoveX, 0f);
            animator.SetFloat(HashMoveY, 0f);
            animator.SetTrigger(HashMorir);
        }
        controller.enabled = false;

        StartCoroutine(DesvanecerYDestruir());
    }

    IEnumerator DetenerYLimpiarHumo(ParticleSystem humo, float tiempoEmision)
    {
        yield return new WaitForSeconds(tiempoEmision);
        if (humo != null)
        {
            humo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(humo.gameObject, 1.0f);
        }
    }

    IEnumerator DesvanecerYDestruir()
    {
        float duracionFade = 1.2f;
        float esperaPrevia = Mathf.Max(0.5f, tiempoDesaparicion - duracionFade);
        yield return new WaitForSeconds(esperaPrevia);

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        List<Material> materiales = new List<Material>();

        foreach (Renderer rend in renderers)
        {
            foreach (Material mat in rend.materials)
            {
                ConfigurarMaterialTransparente(mat);
                materiales.Add(mat);
            }
        }

        float tiempo = 0f;
        while (tiempo < duracionFade)
        {
            tiempo += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, tiempo / duracionFade);

            foreach (Material mat in materiales)
            {
                if (mat.HasProperty("_BaseColor"))
                {
                    Color c = mat.GetColor("_BaseColor");
                    c.a = alpha;
                    mat.SetColor("_BaseColor", c);
                }
                else if (mat.HasProperty("_Color"))
                {
                    Color c = mat.GetColor("_Color");
                    c.a = alpha;
                    mat.SetColor("_Color", c);
                }
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    void ConfigurarMaterialTransparente(Material mat)
    {
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        else if (mat.HasProperty("_Mode"))
        {
            mat.SetFloat("_Mode", 2f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoAtaque);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, distanciaSeparacionMobs);
    }
}