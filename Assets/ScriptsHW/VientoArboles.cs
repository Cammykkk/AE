using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class VientoArbol : MonoBehaviour
{
    [Header("Ajustes de Brisa")]
    public float anguloMaximo = 0.9f;   // Grados de inclinación (1° a 2.5°)
    public float velocidadViento = 1f;
    public Vector3 direccionViento = new Vector3(1f, 0f, 0.5f);

    [Header("Audio 3D y Ahorro de Memoria")]
    public AudioClip sonidoHojasViento;
    [Range(0f, 1f)] public float volumenMinimo = 0.15f;
    [Range(0f, 1f)] public float volumenMaximo = 0.55f;
    public float distanciaMinimaAudio = 2.5f;  // Volumen máximo al estar junto al árbol
    public float distanciaMaximaAudio = 16f;   // Distancia donde deja de sonar y se apaga

    private AudioSource audioSource;
    private Transform jugador;
    private Quaternion rotacionInicial;
    private float desfaseAleatorio;
    private float siguienteChequeoDistancia;

    void Start()
    {
        rotacionInicial = transform.localRotation;
        desfaseAleatorio = Random.Range(0f, 10f);

        // Buscar a Carolynn automáticamente por su Tag "Player"
        GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
        if (objJugador != null)
        {
            jugador = objJugador.transform;
        }

        // Configurar AudioSource en modo 3D espacial
        audioSource = GetComponent<AudioSource>();
        audioSource.clip = sonidoHojasViento;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1.0f; // 100% 3D espacial
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.minDistance = distanciaMinimaAudio;
        audioSource.maxDistance = distanciaMaximaAudio;
        audioSource.enabled = false; // Inicia apagado hasta que el jugador entre en rango
    }

    void Update()
    {
        // 1. Movimiento visual de brisa en el árbol
        float seno = Mathf.Sin((Time.time * velocidadViento) + desfaseAleatorio);
        float rafaga = Mathf.PerlinNoise(Time.time * 0.5f, desfaseAleatorio);
        float onda = seno + (rafaga - 0.5f);

        Vector3 eje = direccionViento.normalized;
        Quaternion balanceo = Quaternion.Euler(eje.z * onda * anguloMaximo, 0f, -eje.x * onda * anguloMaximo);
        transform.localRotation = rotacionInicial * balanceo;

        // 2. Gestión de audio por proximidad (chequeo cada 0.25s para ahorrar CPU)
        if (sonidoHojasViento == null || jugador == null) return;

        if (Time.time >= siguienteChequeoDistancia)
        {
            siguienteChequeoDistancia = Time.time + 0.25f;
            float distancia = Vector3.Distance(transform.position, jugador.position);

            if (distancia <= distanciaMaximaAudio)
            {
                if (!audioSource.enabled)
                {
                    audioSource.enabled = true;
                    audioSource.Play();
                }
            }
            else
            {
                if (audioSource.enabled)
                {
                    audioSource.Stop();
                    audioSource.enabled = false; // Libera el canal de voz de audio al salir de la zona
                }
            }
        }

        // 3. Modular volumen y tono según la ráfaga solo mientras el audio está activo
        if (audioSource.enabled && audioSource.isPlaying)
        {
            audioSource.volume = Mathf.Lerp(volumenMinimo, volumenMaximo, rafaga);
            audioSource.pitch = Mathf.Lerp(0.92f, 1.08f, rafaga);
        }
    }
}