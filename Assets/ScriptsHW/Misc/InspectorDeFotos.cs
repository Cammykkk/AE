using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(MeshRenderer))]
public class InspeccionarFoto : MonoBehaviour
{
    [Header("Imagen del Plano")]
    [Tooltip("Arrastra aquí tu imagen (Texture2D) para aplicarla automáticamente al plano")]
    public Texture2D imagenFoto;
    [Tooltip("Ajusta la escala del plano automáticamente a la proporción de la foto")]
    public bool ajustarProporcionAutomatica = true;
    [Tooltip("Si la imagen sale de cabeza o volteada, márcalo")]
    public bool invertirImagen180 = false;

    [Header("Efecto de Flotación")]
    public bool habilitarFlotacion = true;
    [Tooltip("Qué tanto sube y baja (en metros, ej. 0.05 = 5 cm)")]
    public float amplitudFlotacion = 0.05f;
    [Tooltip("Rapidez del vaivén")]
    public float velocidadFlotacion = 2.0f;
    [Tooltip("Leve inclinación balanceándose al flotar (en grados, 0 para desactivar)")]
    public float inclinacionFlotacion = 1.5f;

    [Header("Rotación durante la Inspección")]
    public bool permitirRotarConMouse = true;
    [Tooltip("Sensibilidad al arrastrar con Clic Izquierdo mientras inspeccionas")]
    public float velocidadRotacionInspeccion = 220f;
    [Tooltip("Límite máximo de inclinación arriba/abajo al rotar (en grados)")]
    public float limiteRotacionVertical = 65f;
    [Tooltip("Tecla para devolver la foto a su ángulo original durante la inspección")]
    public KeyCode teclaCentrarRotacion = KeyCode.R;

    [Header("Cámara en Primera Persona")]
    [Tooltip("Punto exacto frente al plano donde se colocará la cámara al inspeccionar")]
    public Transform puntoVistaCamara;
    [Tooltip("Distancia automática frente al plano si no asignas puntoVistaCamara")]
    public float distanciaAuto = 0.85f;
    public float velocidadTransicion = 6f;

    [Header("Interacción con E")]
    public KeyCode teclaInteractuar = KeyCode.E;
    public KeyCode teclaSalir = KeyCode.Escape;
    [Tooltip("Distancia máxima para poder interactuar con E")]
    public float distanciaRaycast = 3.0f;

    [Header("UI y Audio Opcionales")]
    public GameObject avisoInteractuarUI;
    public GameObject panelLecturaUI;
    public AudioSource audioSource;
    public AudioClip sonidoInspeccionar;

    private Camera camaraPrincipal;
    private PlayerInputs playerInputs;
    private MonoBehaviour[] scriptsCamaraJugador;
    private Renderer[] renderersJugador;

    private Vector3 posInicialObjeto;
    private Quaternion rotInicialObjeto;
    private float desfaseAleatorio;

    private float rotInspeccionY;
    private float rotInspeccionX;
    private CursorLockMode estadoCursorPrevio;
    private bool visibilidadCursorPrevia;

    private Vector3 posCamaraOriginal;
    private Quaternion rotCamaraOriginal;
    private Transform padreCamaraOriginal;

    private bool jugadorEnTrigger;
    private bool inspeccionando;
    private bool enTransicion;

    void Awake()
    {
        AplicarImagenAlPlano();
    }

    void OnValidate()
    {
        if (imagenFoto != null)
        {
            AplicarImagenAlPlano();
        }
    }

    public void AplicarImagenAlPlano()
    {
        if (imagenFoto == null) return;

        MeshRenderer rend = GetComponent<MeshRenderer>();
        if (rend == null) return;

        Material mat = Application.isPlaying ? rend.material : new Material(rend.sharedMaterial);

        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", imagenFoto);
        if (mat.HasProperty("_MainTex"))
            mat.SetTexture("_MainTex", imagenFoto);

        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.1f);

        if (invertirImagen180)
        {
            mat.mainTextureScale = new Vector2(-1f, -1f);
            mat.mainTextureOffset = new Vector2(1f, 1f);
        }
        else
        {
            mat.mainTextureScale = Vector2.one;
            mat.mainTextureOffset = Vector2.zero;
        }

        if (Application.isPlaying)
            rend.material = mat;
        else
            rend.sharedMaterial = mat;

        if (ajustarProporcionAutomatica && imagenFoto.height > 0)
        {
            float ratio = (float)imagenFoto.width / imagenFoto.height;
            Vector3 escalaActual = transform.localScale;
            transform.localScale = new Vector3(escalaActual.y * ratio, escalaActual.y, escalaActual.z);
        }
    }

    void Start()
    {
        camaraPrincipal = Camera.main;

        posInicialObjeto = transform.localPosition;
        rotInicialObjeto = transform.localRotation;
        desfaseAleatorio = Random.Range(0f, Mathf.PI * 2f);

        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        if (avisoInteractuarUI != null) avisoInteractuarUI.SetActive(false);
        if (panelLecturaUI != null) panelLecturaUI.SetActive(false);
    }

    void Update()
    {
        ManejarFlotacionYRotacion();

        if (enTransicion) return;

        if (playerInputs == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerInputs = p.GetComponent<PlayerInputs>();
        }

        bool puedeInteractuar = jugadorEnTrigger || EstaCercaDelJugador();

        if (!inspeccionando)
        {
            if (avisoInteractuarUI != null && avisoInteractuarUI.activeSelf != puedeInteractuar)
                avisoInteractuarUI.SetActive(puedeInteractuar);

            if (puedeInteractuar && Input.GetKeyDown(teclaInteractuar))
            {
                StartCoroutine(EntrarModoInspeccion());
            }
        }
        else
        {
            if (Input.GetKeyDown(teclaInteractuar) || Input.GetKeyDown(teclaSalir) || Input.GetMouseButtonDown(1))
            {
                StartCoroutine(SalirModoInspeccion());
            }
        }
    }

    void ManejarFlotacionYRotacion()
    {
        if (inspeccionando)
        {
            // Mantener la foto centrada en su altura base mientras se inspecciona
            transform.localPosition = Vector3.Lerp(transform.localPosition, posInicialObjeto, Time.deltaTime * 8f);

            if (permitirRotarConMouse && !enTransicion)
            {
                // Arrastrar con Clic Izquierdo para rotar la foto
                if (Input.GetMouseButton(0))
                {
                    float mouseX = Input.GetAxis("Mouse X") * velocidadRotacionInspeccion * Time.deltaTime;
                    float mouseY = Input.GetAxis("Mouse Y") * velocidadRotacionInspeccion * Time.deltaTime;

                    rotInspeccionY -= mouseX;
                    rotInspeccionX = Mathf.Clamp(rotInspeccionX + mouseY, -limiteRotacionVertical, limiteRotacionVertical);
                }

                // Tecla R para restablecer la orientación original
                if (Input.GetKeyDown(teclaCentrarRotacion))
                {
                    rotInspeccionX = 0f;
                    rotInspeccionY = 0f;
                }
            }

            Quaternion rotObjetivo = rotInicialObjeto * Quaternion.Euler(rotInspeccionX, rotInspeccionY, 0f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, rotObjetivo, Time.deltaTime * 12f);
            return;
        }

        if (!habilitarFlotacion) return;

        float tiempo = (Time.time * velocidadFlotacion) + desfaseAleatorio;
        float desplazamientoY = Mathf.Sin(tiempo) * amplitudFlotacion;
        transform.localPosition = posInicialObjeto + new Vector3(0f, desplazamientoY, 0f);

        if (inclinacionFlotacion > 0f)
        {
            float balanceoZ = Mathf.Cos(tiempo * 0.8f) * inclinacionFlotacion;
            transform.localRotation = rotInicialObjeto * Quaternion.Euler(0f, 0f, balanceoZ);
        }
    }

    bool EstaCercaDelJugador()
    {
        if (playerInputs == null) return false;
        return Vector3.Distance(transform.position, playerInputs.transform.position) <= distanciaRaycast;
    }

    IEnumerator EntrarModoInspeccion()
    {
        if (camaraPrincipal == null) camaraPrincipal = Camera.main;
        if (camaraPrincipal == null) yield break;

        enTransicion = true;
        inspeccionando = true;
        rotInspeccionX = 0f;
        rotInspeccionY = 0f;

        if (avisoInteractuarUI != null) avisoInteractuarUI.SetActive(false);
        if (sonidoInspeccionar != null && audioSource != null) audioSource.PlayOneShot(sonidoInspeccionar);

        // Liberar cursor para poder arrastrar y rotar cómodamente con el mouse
        estadoCursorPrevio = Cursor.lockState;
        visibilidadCursorPrevia = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (playerInputs != null)
        {
            playerInputs.enabled = false;
            renderersJugador = playerInputs.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in renderersJugador) r.enabled = false;
        }

        DesactivarScriptsCamara();

        padreCamaraOriginal = camaraPrincipal.transform.parent;
        posCamaraOriginal = camaraPrincipal.transform.position;
        rotCamaraOriginal = camaraPrincipal.transform.rotation;
        camaraPrincipal.transform.SetParent(null);

        Vector3 posBaseMundo = transform.parent != null
            ? transform.parent.TransformPoint(posInicialObjeto)
            : posInicialObjeto;

        Vector3 posDestino = puntoVistaCamara != null
            ? puntoVistaCamara.position
            : posBaseMundo - transform.forward * distanciaAuto;

        Quaternion rotDestino = puntoVistaCamara != null
            ? puntoVistaCamara.rotation
            : Quaternion.LookRotation((posBaseMundo - posDestino).normalized);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * velocidadTransicion;
            camaraPrincipal.transform.position = Vector3.Lerp(posCamaraOriginal, posDestino, t);
            camaraPrincipal.transform.rotation = Quaternion.Slerp(rotCamaraOriginal, rotDestino, t);
            yield return null;
        }

        camaraPrincipal.transform.position = posDestino;
        camaraPrincipal.transform.rotation = rotDestino;

        if (panelLecturaUI != null) panelLecturaUI.SetActive(true);
        enTransicion = false;
    }

    IEnumerator SalirModoInspeccion()
    {
        enTransicion = true;
        if (panelLecturaUI != null) panelLecturaUI.SetActive(false);

        // Restablecer rotación del objeto antes de volver a flotar
        rotInspeccionX = 0f;
        rotInspeccionY = 0f;

        Vector3 posActual = camaraPrincipal.transform.position;
        Quaternion rotActual = camaraPrincipal.transform.rotation;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * velocidadTransicion;
            camaraPrincipal.transform.position = Vector3.Lerp(posActual, posCamaraOriginal, t);
            camaraPrincipal.transform.rotation = Quaternion.Slerp(rotActual, rotCamaraOriginal, t);
            yield return null;
        }

        camaraPrincipal.transform.SetParent(padreCamaraOriginal);
        camaraPrincipal.transform.position = posCamaraOriginal;
        camaraPrincipal.transform.rotation = rotCamaraOriginal;

        ReactivarScriptsCamara();

        if (renderersJugador != null)
        {
            foreach (Renderer r in renderersJugador) r.enabled = true;
        }

        if (playerInputs != null) playerInputs.enabled = true;

        // Restaurar el estado original del cursor de tu juego
        Cursor.lockState = estadoCursorPrevio;
        Cursor.visible = visibilidadCursorPrevia;

        inspeccionando = false;
        enTransicion = false;
    }

    void DesactivarScriptsCamara()
    {
        MonoBehaviour[] todos = camaraPrincipal.GetComponents<MonoBehaviour>();
        List<MonoBehaviour> activos = new List<MonoBehaviour>();

        foreach (MonoBehaviour mb in todos)
        {
            if (mb.enabled)
            {
                mb.enabled = false;
                activos.Add(mb);
            }
        }
        scriptsCamaraJugador = activos.ToArray();
    }

    void ReactivarScriptsCamara()
    {
        if (scriptsCamaraJugador == null) return;
        foreach (MonoBehaviour mb in scriptsCamaraJugador)
        {
            if (mb != null) mb.enabled = true;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponentInParent<PlayerInputs>() != null)
            jugadorEnTrigger = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponentInParent<PlayerInputs>() != null)
            jugadorEnTrigger = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 destino = puntoVistaCamara != null
            ? puntoVistaCamara.position
            : transform.position - transform.forward * distanciaAuto;
        Gizmos.DrawWireSphere(destino, 0.12f);
        Gizmos.DrawLine(destino, transform.position);
    }
}