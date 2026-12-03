using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instancia { get; private set; }

    [Header("Pistas de Música")]
    [Tooltip("Música tranquila de exploración")]
    public AudioClip musicaTranquila;
    [Tooltip("Música intensa cuando hay mobs cerca o en combate")]
    public AudioClip musicaCombate;

    [Header("Volumen y Transición (Crossfade)")]
    [Range(0f, 1f)]
    public float volumenMaximo = 0.5f;
    [Tooltip("Segundos que tarda en desvanecerse una música y entrar la otra")]
    public float duracionTransicion = 1.5f;

    [Header("Detección Automática de Combate")]
    [Tooltip("Distancia a la que un mob activo dispara la música de combate")]
    public float radioDeteccionCombate = 14f;
    [Tooltip("Segundos de espera antes de volver a música tranquila tras eliminar/alejarse de los mobs")]
    public float retardoSalidaCombate = 3.0f;
    [Tooltip("Capas donde están tus enemigos (si lo dejas en Nothing, buscará por Tag)")]
    public LayerMask capasEnemigos;
    [Tooltip("Tag alternativo de tus mobs si no usas LayerMask")]
    public string tagEnemigo = "Enemy";

    private AudioSource canalTranquilo;
    private AudioSource canalCombate;
    private Transform jugadorTransform;
    private Coroutine corrutinaCrossfade;

    private bool enCombate;
    private float tiempoSinMobs;
    private float siguienteChequeo;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;

        canalTranquilo = gameObject.AddComponent<AudioSource>();
        canalCombate = gameObject.AddComponent<AudioSource>();

        ConfigurarCanal(canalTranquilo, musicaTranquila);
        ConfigurarCanal(canalCombate, musicaCombate);
    }

    void Start()
    {
        if (musicaTranquila != null)
        {
            canalTranquilo.volume = volumenMaximo;
            canalTranquilo.Play();
        }
    }

    void ConfigurarCanal(AudioSource fuente, AudioClip clip)
    {
        fuente.clip = clip;
        fuente.loop = true;
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f; // Música 2D global
        fuente.volume = 0f;
    }

    void Update()
    {
        // Busca al Player aunque se haya instanciado desde SpawnPlayer
        if (jugadorTransform == null)
        {
            PlayerInputs player = FindFirstObjectByType<PlayerInputs>();
            if (player != null) jugadorTransform = player.transform;
            else return;
        }

        // Revisa cada 0.35s para no gastar rendimiento en cada frame
        if (Time.time >= siguienteChequeo)
        {
            siguienteChequeo = Time.time + 0.35f;
            bool hayMobsCerca = DetectarMobsActivos();

            if (hayMobsCerca)
            {
                tiempoSinMobs = 0f;
                if (!enCombate)
                {
                    CambiarEstadoCombate(true);
                }
            }
            else if (enCombate)
            {
                tiempoSinMobs += 0.35f;
                if (tiempoSinMobs >= retardoSalidaCombate)
                {
                    CambiarEstadoCombate(false);
                }
            }
        }
    }

    bool DetectarMobsActivos()
    {
        Collider[] cercanos = (capasEnemigos.value != 0)
            ? Physics.OverlapSphere(jugadorTransform.position, radioDeteccionCombate, capasEnemigos)
            : Physics.OverlapSphere(jugadorTransform.position, radioDeteccionCombate);

        foreach (Collider col in cercanos)
        {
            if (col.transform.root == jugadorTransform.root) continue;

            // Si no usaste LayerMask, filtra por Tag
            if (capasEnemigos.value == 0 && !col.CompareTag(tagEnemigo) && !col.transform.root.CompareTag(tagEnemigo))
                continue;

            // Ignora colliders desactivados o mobs ya muertos (si su collider se desactiva al morir)
            if (col.enabled && col.gameObject.activeInHierarchy)
            {
                return true;
            }
        }
        return false;
    }

    public void CambiarEstadoCombate(bool activarCombate)
    {
        if (enCombate == activarCombate) return;
        enCombate = activarCombate;

        if (corrutinaCrossfade != null)
            StopCoroutine(corrutinaCrossfade);

        corrutinaCrossfade = StartCoroutine(HacerCrossfade(enCombate));
    }

    IEnumerator HacerCrossfade(bool haciaCombate)
    {
        AudioSource entrante = haciaCombate ? canalCombate : canalTranquilo;
        AudioSource saliente = haciaCombate ? canalTranquilo : canalCombate;

        if (entrante.clip != null && !entrante.isPlaying)
        {
            entrante.Play();
        }

        float volInicialEntrante = entrante.volume;
        float volInicialSaliente = saliente.volume;
        float tiempo = 0f;

        while (tiempo < duracionTransicion)
        {
            tiempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tiempo / duracionTransicion);

            entrante.volume = Mathf.Lerp(volInicialEntrante, volumenMaximo, t);
            saliente.volume = Mathf.Lerp(volInicialSaliente, 0f, t);

            yield return null;
        }

        entrante.volume = volumenMaximo;
        saliente.volume = 0f;

        if (saliente.isPlaying)
        {
            saliente.Pause(); // Pausa para que al volver no siempre empiece desde el segundo 0
        }
    }

    void OnDrawGizmosSelected()
    {
        if (jugadorTransform != null)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.4f);
            Gizmos.DrawWireSphere(jugadorTransform.position, radioDeteccionCombate);
        }
    }
}