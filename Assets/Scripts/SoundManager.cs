using UnityEngine;
using System.Collections;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;   // Para música general y canción final
    public AudioSource ambientSource; // Para el viento continuo
    public AudioSource sfxSource;     // Para los pasos

    [Header("Clips de Audio")]
    public AudioClip musicaGeneral;
    public AudioClip cancionFinal;
    public AudioClip sonidoViento;
    public AudioClip sonidoPasos;

    private CharacterController playerController;
    private bool pasosReproduciendose = false;
    private bool musicaFinalActivada = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Encontrar al jugador para vigilar si camina
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerController = player.GetComponent<CharacterController>();
        }

        // Iniciar viento en bucle ambiental
        if (ambientSource != null && sonidoViento != null)
        {
            ambientSource.clip = sonidoViento;
            ambientSource.loop = true;
            ambientSource.volume = 0.4f;
            ambientSource.Play();
        }

        // Reproducir música general al empezar
        if (musicSource != null && musicaGeneral != null)
        {
            musicSource.clip = musicaGeneral;
            musicSource.loop = true;
            musicSource.volume = 0.5f;
            musicSource.Play();
        }
    }

    void Update()
    {
        GestionarPasos();
    }

    void GestionarPasos()
    {
        if (playerController == null) return;

        // Detectar si el jugador se está moviendo por el suelo
        bool estaMoviendose = playerController.isGrounded && playerController.velocity.magnitude > 0.1f;

        if (estaMoviendose && !pasosReproduciendose)
        {
            StartCoroutine(ReproducirBuclePasos());
        }
        else if (!estaMoviendose && pasosReproduciendose)
        {
            StopAllCoroutines(); // Detiene el bucle de pasos al parar
            pasosReproduciendose = false;
        }
    }

    IEnumerator ReproducirBuclePasos()
    {
        pasosReproduciendose = true;
        while (playerController != null && playerController.isGrounded && playerController.velocity.magnitude > 0.1f)
        {
            sfxSource.PlayOneShot(sonidoPasos, 0.6f);
            // Espera ajustable según la velocidad de la caminata de Mixamo
            yield return new WaitForSeconds(0.45f); 
        }
        pasosReproduciendose = false;
    }

    // Método público para activar el Fade Out de la música general y el Fade In de la canción final
    public void ActivarCancionFinal()
    {
        if (!musicaFinalActivada)
        {
            musicaFinalActivada = true;
            StartCoroutine(RutinaFadeMusicaFinal(2.5f));
        }
    }

    IEnumerator RutinaFadeMusicaFinal(float duracionFade)
    {
        float tiempo = 0f;
        float volumenInicial = musicSource.volume;

        // 1. Desvanecer la música general (Fade Out)
        while (tiempo < duracionFade)
        {
            tiempo += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(volumenInicial, 0f, tiempo / duracionFade);
            yield return null;
        }

        musicSource.Stop();
        musicSource.clip = cancionFinal;
        musicSource.Play();

        // 2. Subir el volumen de la canción final (Fade In)
        tiempo = 0f;
        while (tiempo < duracionFade)
        {
            tiempo += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(0f, 0.7f, tiempo / duracionFade);
            yield return null;
        }
    }
}