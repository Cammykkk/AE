using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuInicioGenerator : MonoBehaviour
{
    [Header("Configuración del Menú")]
    public string tituloJuego = "AETHERGARLD";
    [Tooltip("Nombre exacto de tu escena de juego (debe estar en Build Profiles / Build Settings)")]
    public string nombreEscenaJuego = "SampleScene";

    [Header("Música del Menú")]
    [Tooltip("Música ambiental que suena solo en esta escena de inicio")]
    public AudioClip musicaMenu;
    [Range(0f, 1f)]
    public float volumenMusica = 0.5f;

    [Header("Estilos Base (Puedes editarlos luego directo en los objetos del Canvas)")]
    public Color colorFondo = new Color(0.08f, 0.08f, 0.11f, 1f);
    public Color colorTitulo = new Color(0.95f, 0.85f, 0.65f, 1f);
    public Color colorBoton = new Color(0.18f, 0.18f, 0.24f, 0.95f);
    public Color colorTextoBoton = Color.white;

    [Header("Referencias del Canvas (Se conectan automáticamente)")]
    public Canvas canvasGenerado;
    public TextMeshProUGUI textoTitulo;
    public Button botonPlay;
    public Button botonExit;

    private AudioSource audioMenu;

    // Se ejecuta automáticamente en el Editor en cuanto arrastras el script a un objeto
    void Reset()
    {
        GenerarUICompleta();
    }

    void Awake()
    {
        if (canvasGenerado == null)
        {
            GenerarUICompleta();
        }

        ConfigurarEventosYMusica();
    }

    [ContextMenu("Regenerar Canvas Ahora")]
    public void GenerarUICompleta()
    {
        // Si ya existía un Canvas generado previamente por este script, lo limpia para no duplicarlo
        if (canvasGenerado != null)
        {
            if (Application.isPlaying) Destroy(canvasGenerado.gameObject);
            else DestroyImmediate(canvasGenerado.gameObject);
        }

        // 1. Asegurar EventSystem para que los botones reciban clics
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        // 2. Crear Canvas principal escalable a 1920x1080
        GameObject canvasObj = new GameObject("Canvas_MenuInicio");
        canvasGenerado = canvasObj.AddComponent<Canvas>();
        canvasGenerado.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // 3. Panel de Fondo
        GameObject fondoObj = new GameObject("Panel_Fondo");
        fondoObj.transform.SetParent(canvasObj.transform, false);
        Image imgFondo = fondoObj.AddComponent<Image>();
        imgFondo.color = colorFondo;

        RectTransform rtFondo = fondoObj.GetComponent<RectTransform>();
        rtFondo.anchorMin = Vector2.zero;
        rtFondo.anchorMax = Vector2.one;
        rtFondo.offsetMin = Vector2.zero;
        rtFondo.offsetMax = Vector2.zero;

        // 4. Título del Juego
        GameObject tituloObj = new GameObject("Titulo_Juego");
        tituloObj.transform.SetParent(canvasObj.transform, false);
        textoTitulo = tituloObj.AddComponent<TextMeshProUGUI>();
        textoTitulo.text = tituloJuego;
        textoTitulo.fontSize = 96;
        textoTitulo.fontStyle = FontStyles.Bold;
        textoTitulo.alignment = TextAlignmentOptions.Center;
        textoTitulo.color = colorTitulo;

        RectTransform rtTitulo = tituloObj.GetComponent<RectTransform>();
        rtTitulo.anchorMin = new Vector2(0.5f, 0.72f);
        rtTitulo.anchorMax = new Vector2(0.5f, 0.72f);
        rtTitulo.sizeDelta = new Vector2(1100f, 160f);
        rtTitulo.anchoredPosition = Vector2.zero;

        // 5. Botón PLAY
        botonPlay = CrearBoton("Btn_Play", "PLAY", canvasObj.transform, new Vector2(0f, -20f));

        // 6. Botón EXIT
        botonExit = CrearBoton("Btn_Exit", "EXIT", canvasObj.transform, new Vector2(0f, -145f));
    }

    Button CrearBoton(string nombreObj, string etiqueta, Transform padre, Vector2 posicion)
    {
        GameObject btnObj = new GameObject(nombreObj);
        btnObj.transform.SetParent(padre, false);

        Image img = btnObj.AddComponent<Image>();
        img.color = colorBoton;

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock colores = btn.colors;
        colores.highlightedColor = new Color(0.32f, 0.32f, 0.42f, 1f);
        colores.pressedColor = new Color(0.12f, 0.12f, 0.16f, 1f);
        btn.colors = colores;

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(360f, 85f);
        rt.anchoredPosition = posicion;

        GameObject txtObj = new GameObject("Texto");
        txtObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = etiqueta;
        tmp.fontSize = 40;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = colorTextoBoton;

        RectTransform rtTxt = txtObj.GetComponent<RectTransform>();
        rtTxt.anchorMin = Vector2.zero;
        rtTxt.anchorMax = Vector2.one;
        rtTxt.offsetMin = Vector2.zero;
        rtTxt.offsetMax = Vector2.zero;

        return btn;
    }

    void ConfigurarEventosYMusica()
    {
        if (botonPlay != null)
        {
            botonPlay.onClick.RemoveAllListeners();
            botonPlay.onClick.AddListener(IniciarJuego);
        }

        if (botonExit != null)
        {
            botonExit.onClick.RemoveAllListeners();
            botonExit.onClick.AddListener(SalirDelJuego);
        }

        if (musicaMenu != null)
        {
            audioMenu = gameObject.AddComponent<AudioSource>();
            audioMenu.clip = musicaMenu;
            audioMenu.loop = true;
            audioMenu.playOnAwake = false;
            audioMenu.spatialBlend = 0f;
            audioMenu.volume = volumenMusica;
            audioMenu.Play();
        }
    }

    public void IniciarJuego()
    {
        if (audioMenu != null && audioMenu.isPlaying)
        {
            audioMenu.Stop();
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(nombreEscenaJuego);
    }

    public void SalirDelJuego()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}