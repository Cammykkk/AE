using UnityEngine;

public class PuertaInteractiva : MonoBehaviour
{
    [Header("Configuración")]
    public KeyCode teclaInteractuar = KeyCode.E;
    public Animator animatorPuerta;
    public string paramBoolAbierta = "Abierta";
    public bool puedeCerrarse = true;

    [Header("Zona de Detección")]
    [Tooltip("Distancia máxima a la que el jugador puede abrir la puerta")]
    public float radioInteraccion = 2.5f;
    public Vector3 desplazamientoCentro = new Vector3(0.65f, 1.0f, 0f);

    [Header("Audio Opcional")]
    public AudioSource audioPuerta;
    public AudioClip sonidoAbrir;
    public AudioClip sonidoCerrar;

    [Header("UI Opcional (Texto 'Pulsa E')")]
    public GameObject avisoInteraccionUI;

    private bool jugadorCerca;
    private bool estaAbierta;

    void Start()
    {
        if (animatorPuerta == null)
            animatorPuerta = GetComponentInChildren<Animator>();

        if (audioPuerta == null)
            audioPuerta = GetComponent<AudioSource>();

        if (avisoInteraccionUI != null)
            avisoInteraccionUI.SetActive(false);

        if (animatorPuerta != null)
            animatorPuerta.SetBool(paramBoolAbierta, estaAbierta);
    }

    void Update()
    {
        Vector3 centro = transform.TransformPoint(desplazamientoCentro);
        Collider[] cercanos = Physics.OverlapSphere(centro, radioInteraccion);

        bool encontrado = false;
        foreach (Collider col in cercanos)
        {
            if (col.GetComponentInParent<PlayerInputs>() != null)
            {
                encontrado = true;
                break;
            }
        }

        jugadorCerca = encontrado;

        if (avisoInteraccionUI != null)
            avisoInteraccionUI.SetActive(jugadorCerca && (!estaAbierta || puedeCerrarse));

        if (!jugadorCerca) return;

        if (Input.GetKeyDown(teclaInteractuar))
        {
            if (estaAbierta && !puedeCerrarse) return;

            estaAbierta = !estaAbierta;

            if (animatorPuerta != null)
                animatorPuerta.SetBool(paramBoolAbierta, estaAbierta);

            ReproducirSonido(estaAbierta ? sonidoAbrir : sonidoCerrar);
        }
    }

    void ReproducirSonido(AudioClip clip)
    {
        if (audioPuerta != null && clip != null)
        {
            audioPuerta.Stop();
            audioPuerta.clip = clip;
            audioPuerta.Play();
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.TransformPoint(desplazamientoCentro), radioInteraccion);
    }
}