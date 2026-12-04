using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuPausa : MonoBehaviour
{
    [Header("Tecla y Escenas")]
    public KeyCode teclaPausa = KeyCode.Escape;
    [Tooltip("Nombre exacto de tu escena de menú principal")]
    public string nombreEscenaMenu = "MenuPrincipal";

    [Header("Canvas y UI Generados")]
    public Canvas canvasPausa;
    public GameObject panelPausa;
    public Button botonReanudar;
    public Button botonReiniciar;
    public Button botonMenuPrincipal;

    [Header("Configuración del Canvas")]
    public Vector2 resolucionReferencia = new Vector2(1920f, 1080f);
    public int ordenRenderCanvas = 999;

    [Header("Personalización Visual del Fondo y Contenedor")]
    public Sprite spriteFondoPanel;
    public Color colorFondoPanel = new Color(0.04f, 0.04f, 0.06f, 0.82f);
    public Sprite spriteCajaCentral;
    public Color colorCajaCentral = new Color(0.10f, 0.10f, 0.14f, 0.92f);
    public Vector2 tamanoCajaCentral = new Vector2(440f, 430f);

    [Header("Personalización de Textos y Tipografía")]
    public TMP_FontAsset fuentePersonalizada;
    public string textoTitulo = "PAUSA";
    public float tamanoTitulo = 46f;
    public Color colorTitulo = Color.white;
    public string etiquetaReanudar = "REANUDAR";
    public string etiquetaReiniciar = "REINICIAR";
    public string etiquetaMenuPrincipal = "MENÚ PRINCIPAL";

    [Header("Personalización de Botones")]
    public Sprite spriteBoton;
    public Vector2 tamanoBotones = new Vector2(280f, 54f);
    public float espaciadoBotones = 18f;
    public float tamanoTextoBotones = 22f;
    public Color colorBotonNormal = new Color(0.18f, 0.19f, 0.25f, 1f);
    public Color colorBotonHover = new Color(0.32f, 0.34f, 0.44f, 1f);
    public Color colorBotonPresionado = new Color(0.12f, 0.13f, 0.18f, 1f);
    public Color colorTextoBotones = Color.white;

    [Header("Audio de Interfaz (Opcional)")]
    public AudioSource audioUI;
    public AudioClip sonidoAbrirPausa;
    public AudioClip sonidoCerrarPausa;
    public AudioClip sonidoClickBoton;

    [Header("Comportamiento del Juego")]
    public bool pausarAudioGlobal = true;
    public bool bloquearCursorAlReanudar = true;

    public static bool JuegoPausado { get; private set; }

    private PlayerInputs playerActual;

    void Awake()
    {
        JuegoPausado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Start()
    {
        if (audioUI != null)
        {
            audioUI.ignoreListenerPause = true;
        }

        AsegurarEventSystem();

        if (panelPausa == null)
        {
            GenerarCanvasYMenuPausa();
        }
        else
        {
            if (canvasPausa == null)
                canvasPausa = panelPausa.GetComponentInParent<Canvas>();

            if (canvasPausa != null)
            {
                canvasPausa.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasPausa.sortingOrder = ordenRenderCanvas;
                if (canvasPausa.GetComponent<GraphicRaycaster>() == null)
                    canvasPausa.gameObject.AddComponent<GraphicRaycaster>();
            }

            ConectarEventosBotones();
            panelPausa.SetActive(false);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(teclaPausa))
        {
            if (!JuegoPausado && JugadorEstaMuerto()) return;

            if (JuegoPausado)
                Reanudar();
            else
                Pausar();
        }
    }

    void LateUpdate()
    {
        // Garantiza que ningún otro script reactive el tiempo o vuelva a ocultar el cursor durante la pausa
        if (JuegoPausado)
        {
            if (Time.timeScale != 0f) Time.timeScale = 0f;
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }
    }

    [ContextMenu("Generar Canvas de Pausa en Escena")]
    public void GenerarCanvasYMenuPausa()
    {
        if (canvasPausa != null)
        {
            if (Application.isPlaying)
                Destroy(canvasPausa.gameObject);
            else
                DestroyImmediate(canvasPausa.gameObject);
        }

        AsegurarEventSystem();

        // 1. Canvas independiente en primer plano
        GameObject canvasObj = new GameObject("CanvasPausa", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.transform.SetParent(transform, false);

        canvasPausa = canvasObj.GetComponent<Canvas>();
        canvasPausa.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasPausa.sortingOrder = ordenRenderCanvas;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = resolucionReferencia;
        scaler.matchWidthOrHeight = 0.5f;

        // 2. Panel de fondo
        panelPausa = new GameObject("PanelPausa", typeof(RectTransform), typeof(Image));
        panelPausa.transform.SetParent(canvasObj.transform, false);
        RectTransform rtPanel = panelPausa.GetComponent<RectTransform>();
        rtPanel.anchorMin = Vector2.zero;
        rtPanel.anchorMax = Vector2.one;
        rtPanel.offsetMin = Vector2.zero;
        rtPanel.offsetMax = Vector2.zero;

        Image imgFondo = panelPausa.GetComponent<Image>();
        imgFondo.color = colorFondoPanel;
        imgFondo.raycastTarget = true;
        if (spriteFondoPanel != null)
        {
            imgFondo.sprite = spriteFondoPanel;
            imgFondo.type = Image.Type.Sliced;
        }

        // 3. Contenedor central
        GameObject cajaObj = new GameObject("CajaCentralPausa", typeof(RectTransform), typeof(Image));
        cajaObj.transform.SetParent(panelPausa.transform, false);
        RectTransform rtCaja = cajaObj.GetComponent<RectTransform>();
        rtCaja.anchoredPosition = Vector2.zero;
        rtCaja.sizeDelta = tamanoCajaCentral;

        Image imgCaja = cajaObj.GetComponent<Image>();
        imgCaja.color = colorCajaCentral;
        imgCaja.raycastTarget = false;
        if (spriteCajaCentral != null)
        {
            imgCaja.sprite = spriteCajaCentral;
            imgCaja.type = Image.Type.Sliced;
        }

        // 4. Título
        GameObject tituloObj = new GameObject("TextoTituloPausa", typeof(RectTransform), typeof(TextMeshProUGUI));
        tituloObj.transform.SetParent(cajaObj.transform, false);
        RectTransform rtTitulo = tituloObj.GetComponent<RectTransform>();
        rtTitulo.anchoredPosition = new Vector2(0f, (tamanoCajaCentral.y * 0.5f) - 65f);
        rtTitulo.sizeDelta = new Vector2(tamanoCajaCentral.x - 40f, 75f);

        TextMeshProUGUI tmpTitulo = tituloObj.GetComponent<TextMeshProUGUI>();
        tmpTitulo.text = textoTitulo;
        tmpTitulo.fontSize = tamanoTitulo;
        tmpTitulo.fontStyle = FontStyles.Bold;
        tmpTitulo.alignment = TextAlignmentOptions.Center;
        tmpTitulo.color = colorTitulo;
        tmpTitulo.raycastTarget = false;
        if (fuentePersonalizada != null) tmpTitulo.font = fuentePersonalizada;

        // 5. Botones
        float pasoY = tamanoBotones.y + espaciadoBotones;
        float inicioY = 25f;

        botonReanudar = CrearBotonPersonalizado(cajaObj.transform, "BtnReanudar", etiquetaReanudar, new Vector2(0f, inicioY));
        botonReiniciar = CrearBotonPersonalizado(cajaObj.transform, "BtnReiniciar", etiquetaReiniciar, new Vector2(0f, inicioY - pasoY));
        botonMenuPrincipal = CrearBotonPersonalizado(cajaObj.transform, "BtnMenuPrincipal", etiquetaMenuPrincipal, new Vector2(0f, inicioY - (pasoY * 2f)));

        ConectarEventosBotones();

        panelPausa.SetActive(!Application.isPlaying);
    }

    void ConectarEventosBotones()
    {
        if (botonReanudar != null)
        {
            botonReanudar.interactable = true;
            botonReanudar.onClick.RemoveAllListeners();
            botonReanudar.onClick.AddListener(() =>
            {
                ReproducirSonidoUI(sonidoClickBoton);
                Reanudar();
            });
        }
        if (botonReiniciar != null)
        {
            botonReiniciar.interactable = true;
            botonReiniciar.onClick.RemoveAllListeners();
            botonReiniciar.onClick.AddListener(() =>
            {
                ReproducirSonidoUI(sonidoClickBoton);
                ReiniciarEscena();
            });
        }
        if (botonMenuPrincipal != null)
        {
            botonMenuPrincipal.interactable = true;
            botonMenuPrincipal.onClick.RemoveAllListeners();
            botonMenuPrincipal.onClick.AddListener(() =>
            {
                ReproducirSonidoUI(sonidoClickBoton);
                IrAMenuPrincipal();
            });
        }
    }

    void AsegurarEventSystem()
    {
        EventSystem existente = FindFirstObjectByType<EventSystem>();
        if (existente != null)
        {
            // Si hay un EventSystem con StandaloneInputModule pero el proyecto usa el nuevo Input System, reemplazar el módulo
            Type tipoNuevoInputModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (tipoNuevoInputModule != null && existente.GetComponent(tipoNuevoInputModule) == null)
            {
                StandaloneInputModule viejo = existente.GetComponent<StandaloneInputModule>();
                if (viejo != null)
                {
                    if (Application.isPlaying) Destroy(viejo);
                    else DestroyImmediate(viejo);
                }
                existente.gameObject.AddComponent(tipoNuevoInputModule);
            }
            return;
        }

        GameObject eventSystemObj = new GameObject("EventSystem", typeof(EventSystem));
        Type tipoModulo = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (tipoModulo != null)
            eventSystemObj.AddComponent(tipoModulo);
        else
            eventSystemObj.AddComponent<StandaloneInputModule>();
    }

    bool JugadorEstaMuerto()
    {
        if (playerActual == null)
            playerActual = FindFirstObjectByType<PlayerInputs>();

        return playerActual != null && playerActual.vidaActual <= 0f;
    }

    public void Pausar()
    {
        AsegurarEventSystem();

        if (panelPausa == null)
            GenerarCanvasYMenuPausa();

        JuegoPausado = true;
        Time.timeScale = 0f;

        if (pausarAudioGlobal)
            AudioListener.pause = true;

        ReproducirSonidoUI(sonidoAbrirPausa);

        if (panelPausa != null)
        {
            panelPausa.SetActive(true);
            panelPausa.transform.SetAsLastSibling();
        }

        ConectarEventosBotones();

        if (playerActual == null)
            playerActual = FindFirstObjectByType<PlayerInputs>();

        if (playerActual != null)
            playerActual.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Reanudar()
    {
        JuegoPausado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        ReproducirSonidoUI(sonidoCerrarPausa);

        if (panelPausa != null)
            panelPausa.SetActive(false);

        if (playerActual == null)
            playerActual = FindFirstObjectByType<PlayerInputs>();

        if (playerActual != null)
            playerActual.enabled = true;

        if (bloquearCursorAlReanudar)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void ReiniciarEscena()
    {
        JuegoPausado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void IrAMenuPrincipal()
    {
        JuegoPausado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (!string.IsNullOrEmpty(nombreEscenaMenu) && Application.CanStreamedLevelBeLoaded(nombreEscenaMenu))
            SceneManager.LoadScene(nombreEscenaMenu);
        else
            SceneManager.LoadScene(0);
    }

    void ReproducirSonidoUI(AudioClip clip)
    {
        if (clip == null) return;

        if (audioUI == null)
        {
            audioUI = gameObject.AddComponent<AudioSource>();
            audioUI.playOnAwake = false;
            audioUI.ignoreListenerPause = true;
        }

        audioUI.PlayOneShot(clip);
    }

    void OnDestroy()
    {
        JuegoPausado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    Button CrearBotonPersonalizado(Transform padre, string nombre, string etiqueta, Vector2 pos)
    {
        GameObject btnObj = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(padre, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = tamanoBotones;

        Image img = btnObj.GetComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = true;
        if (spriteBoton != null)
        {
            img.sprite = spriteBoton;
            img.type = Image.Type.Sliced;
        }

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock colores = btn.colors;
        colores.normalColor = colorBotonNormal;
        colores.highlightedColor = colorBotonHover;
        colores.pressedColor = colorBotonPresionado;
        colores.selectedColor = colorBotonHover;
        btn.colors = colores;

        GameObject txtObj = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform rtTxt = txtObj.GetComponent<RectTransform>();
        rtTxt.anchorMin = Vector2.zero;
        rtTxt.anchorMax = Vector2.one;
        rtTxt.offsetMin = new Vector2(10f, 0f);
        rtTxt.offsetMax = new Vector2(-10f, 0f);

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = etiqueta;
        tmp.fontSize = tamanoTextoBotones;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = colorTextoBotones;
        tmp.raycastTarget = false;
        if (fuentePersonalizada != null) tmp.font = fuentePersonalizada;

        return btn;
    }
}