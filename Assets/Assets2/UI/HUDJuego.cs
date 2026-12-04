using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class HUDJuego : MonoBehaviour
{
    [System.Serializable]
    public struct IndicadorTecla
    {
        public string tecla;
        public string accion;
    }

    [Header("Tipografía")]
    [Tooltip("Arrastra aquí tu Font Asset de TextMeshPro (si lo dejas vacío usa la fuente por defecto)")]
    public TMP_FontAsset tipografiaHUD;

    [Header("Controles Mostrados en Pantalla")]
    public IndicadorTecla[] listaControles = new IndicadorTecla[]
    {
        new IndicadorTecla { tecla = "F", accion = "Antorcha" },
        new IndicadorTecla { tecla = "E", accion = "Interactuar" },
        new IndicadorTecla { tecla = "T", accion = "Habilidad" }
    };

    [Header("Colores Base (Editables luego en el Canvas)")]
    public Color colorFondoBarra = new Color(0.1f, 0.1f, 0.12f, 0.85f);
    public Color colorVida = new Color(0.78f, 0.16f, 0.18f, 1f);
    public Color colorArmadura = new Color(0.22f, 0.58f, 0.88f, 1f);
    public Color colorFondoTecla = new Color(0.14f, 0.14f, 0.18f, 0.9f);
    public Color colorBordeTecla = new Color(0.85f, 0.72f, 0.45f, 1f);

    [Header("Referencias Generadas (Se llenan solas)")]
    public Canvas canvasHUD;
    public Image rellenoVida;
    public TextMeshProUGUI textoVida;
    public Image rellenoArmadura;
    public TextMeshProUGUI textoArmadura;

    private PlayerInputs player;

    void Reset()
    {
        GenerarHUDCompleto();
    }

    void Awake()
    {
        if (canvasHUD == null)
        {
            GenerarHUDCompleto();
        }
        else if (tipografiaHUD != null)
        {
            AplicarTipografiaATodos();
        }
    }

    void Update()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerInputs>();
            if (player == null) return;
        }

        ActualizarBarras();
    }

    void ActualizarBarras()
    {
        if (rellenoVida != null && player.vidaMaxima > 0f)
        {
            rellenoVida.fillAmount = Mathf.Clamp01(player.vidaActual / player.vidaMaxima);
        }

        if (textoVida != null)
        {
            textoVida.text = $"{Mathf.CeilToInt(player.vidaActual)} / {Mathf.CeilToInt(player.vidaMaxima)}";
        }

        if (rellenoArmadura != null && player.armaduraMaxima > 0f)
        {
            rellenoArmadura.fillAmount = Mathf.Clamp01(player.armaduraActual / player.armaduraMaxima);
        }

        if (textoArmadura != null)
        {
            textoArmadura.text = $"{Mathf.CeilToInt(player.armaduraActual)} / {Mathf.CeilToInt(player.armaduraMaxima)}";
        }
    }

    [ContextMenu("Aplicar Tipografía Ahora")]
    public void AplicarTipografiaATodos()
    {
        if (canvasHUD == null || tipografiaHUD == null) return;

        TextMeshProUGUI[] todosLosTextos = canvasHUD.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI tmp in todosLosTextos)
        {
            tmp.font = tipografiaHUD;
        }
    }

    [ContextMenu("Regenerar Canvas HUD Ahora")]
    public void GenerarHUDCompleto()
    {
        if (canvasHUD != null)
        {
            if (Application.isPlaying) Destroy(canvasHUD.gameObject);
            else DestroyImmediate(canvasHUD.gameObject);
        }

        // 1. Asegurar EventSystem
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        // 2. Crear Canvas HUD escalable a 1920x1080
        GameObject canvasObj = new GameObject("Canvas_HUD");
        canvasHUD = canvasObj.AddComponent<Canvas>();
        canvasHUD.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasHUD.sortingOrder = 5;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // 3. Contenedor de Barras (Esquina Superior Izquierda)
        GameObject panelBarras = new GameObject("Panel_EstadoJugador", typeof(RectTransform));
        panelBarras.transform.SetParent(canvasObj.transform, false);
        RectTransform rtPanel = panelBarras.GetComponent<RectTransform>();
        rtPanel.anchorMin = new Vector2(0f, 1f);
        rtPanel.anchorMax = new Vector2(0f, 1f);
        rtPanel.pivot = new Vector2(0f, 1f);
        rtPanel.anchoredPosition = new Vector2(45f, -45f);
        rtPanel.sizeDelta = new Vector2(420f, 110f);

        // Barra de Armadura (Arriba)
        CrearBarra("Barra_Armadura", "ARMADURA", panelBarras.transform, new Vector2(0f, 0f), new Vector2(340f, 26f), colorArmadura, out rellenoArmadura, out textoArmadura);

        // Barra de Vida (Debajo de Armadura)
        CrearBarra("Barra_Vida", "VIDA", panelBarras.transform, new Vector2(0f, -42f), new Vector2(400f, 36f), colorVida, out rellenoVida, out textoVida);

        // 4. Contenedor de Indicadores de Teclas (Esquina Inferior Derecha)
        GameObject panelControles = new GameObject("Panel_IndicadoresTeclas", typeof(RectTransform));
        panelControles.transform.SetParent(canvasObj.transform, false);
        RectTransform rtControles = panelControles.GetComponent<RectTransform>();
        rtControles.anchorMin = new Vector2(1f, 0f);
        rtControles.anchorMax = new Vector2(1f, 0f);
        rtControles.pivot = new Vector2(1f, 0f);
        rtControles.anchoredPosition = new Vector2(-45f, 45f);
        rtControles.sizeDelta = new Vector2(320f, 260f);

        VerticalLayoutGroup layout = panelControles.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.LowerRight;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        if (listaControles != null)
        {
            foreach (IndicadorTecla item in listaControles)
            {
                CrearFilaTecla(item.tecla, item.accion, panelControles.transform);
            }
        }
    }

    void CrearBarra(string nombreObj, string etiqueta, Transform padre, Vector2 pos, Vector2 tamano, Color colorRelleno, out Image imgRelleno, out TextMeshProUGUI txtValor)
    {
        GameObject fondoObj = new GameObject(nombreObj);
        fondoObj.transform.SetParent(padre, false);
        Image imgFondo = fondoObj.AddComponent<Image>();
        imgFondo.color = colorFondoBarra;

        RectTransform rtFondo = fondoObj.GetComponent<RectTransform>();
        rtFondo.anchorMin = new Vector2(0f, 1f);
        rtFondo.anchorMax = new Vector2(0f, 1f);
        rtFondo.pivot = new Vector2(0f, 1f);
        rtFondo.anchoredPosition = pos;
        rtFondo.sizeDelta = tamano;

        GameObject fillObj = new GameObject("Relleno");
        fillObj.transform.SetParent(fondoObj.transform, false);
        imgRelleno = fillObj.AddComponent<Image>();
        imgRelleno.sprite = CrearSpriteBlanco();
        imgRelleno.color = colorRelleno;
        imgRelleno.type = Image.Type.Filled;
        imgRelleno.fillMethod = Image.FillMethod.Horizontal;
        imgRelleno.fillOrigin = (int)Image.OriginHorizontal.Left;
        imgRelleno.fillAmount = 1f;

        RectTransform rtFill = fillObj.GetComponent<RectTransform>();
        rtFill.anchorMin = Vector2.zero;
        rtFill.anchorMax = Vector2.one;
        rtFill.offsetMin = new Vector2(3f, 3f);
        rtFill.offsetMax = new Vector2(-3f, -3f);

        GameObject labelObj = new GameObject("Etiqueta");
        labelObj.transform.SetParent(fondoObj.transform, false);
        TextMeshProUGUI tmpLabel = labelObj.AddComponent<TextMeshProUGUI>();
        if (tipografiaHUD != null) tmpLabel.font = tipografiaHUD;
        tmpLabel.text = etiqueta;
        tmpLabel.fontSize = 16;
        tmpLabel.fontStyle = FontStyles.Bold;
        tmpLabel.alignment = TextAlignmentOptions.MidlineLeft;
        tmpLabel.color = Color.white;

        RectTransform rtLabel = labelObj.GetComponent<RectTransform>();
        rtLabel.anchorMin = Vector2.zero;
        rtLabel.anchorMax = Vector2.one;
        rtLabel.offsetMin = new Vector2(12f, 0f);
        rtLabel.offsetMax = new Vector2(-12f, 0f);

        GameObject valObj = new GameObject("Texto_Valor");
        valObj.transform.SetParent(fondoObj.transform, false);
        txtValor = valObj.AddComponent<TextMeshProUGUI>();
        if (tipografiaHUD != null) txtValor.font = tipografiaHUD;
        txtValor.text = "100 / 100";
        txtValor.fontSize = 16;
        txtValor.fontStyle = FontStyles.Bold;
        txtValor.alignment = TextAlignmentOptions.MidlineRight;
        txtValor.color = Color.white;

        RectTransform rtVal = valObj.GetComponent<RectTransform>();
        rtVal.anchorMin = Vector2.zero;
        rtVal.anchorMax = Vector2.one;
        rtVal.offsetMin = new Vector2(12f, 0f);
        rtVal.offsetMax = new Vector2(-12f, 0f);
    }

    void CrearFilaTecla(string tecla, string accion, Transform padre)
    {
        GameObject filaObj = new GameObject($"Hint_{tecla}_{accion}");
        filaObj.transform.SetParent(padre, false);

        Image fondoFila = filaObj.AddComponent<Image>();
        fondoFila.color = new Color(0.06f, 0.06f, 0.08f, 0.65f);

        RectTransform rtFila = filaObj.GetComponent<RectTransform>();
        rtFila.sizeDelta = new Vector2(250f, 48f);

        GameObject keyBoxObj = new GameObject("Cuadro_Tecla");
        keyBoxObj.transform.SetParent(filaObj.transform, false);
        Image imgKey = keyBoxObj.AddComponent<Image>();
        imgKey.color = colorFondoTecla;

        Outline borde = keyBoxObj.AddComponent<Outline>();
        borde.effectColor = colorBordeTecla;
        borde.effectDistance = new Vector2(2f, -2f);

        RectTransform rtKey = keyBoxObj.GetComponent<RectTransform>();
        rtKey.anchorMin = new Vector2(0f, 0.5f);
        rtKey.anchorMax = new Vector2(0f, 0.5f);
        rtKey.pivot = new Vector2(0f, 0.5f);
        rtKey.anchoredPosition = new Vector2(8f, 0f);
        rtKey.sizeDelta = new Vector2(36f, 36f);

        GameObject txtKeyObj = new GameObject("Texto_Tecla");
        txtKeyObj.transform.SetParent(keyBoxObj.transform, false);
        TextMeshProUGUI tmpKey = txtKeyObj.AddComponent<TextMeshProUGUI>();
        if (tipografiaHUD != null) tmpKey.font = tipografiaHUD;
        tmpKey.text = tecla;
        tmpKey.fontSize = 20;
        tmpKey.fontStyle = FontStyles.Bold;
        tmpKey.alignment = TextAlignmentOptions.Center;
        tmpKey.color = colorBordeTecla;

        RectTransform rtTxtKey = txtKeyObj.GetComponent<RectTransform>();
        rtTxtKey.anchorMin = Vector2.zero;
        rtTxtKey.anchorMax = Vector2.one;
        rtTxtKey.offsetMin = Vector2.zero;
        rtTxtKey.offsetMax = Vector2.zero;

        GameObject accObj = new GameObject("Texto_Accion");
        accObj.transform.SetParent(filaObj.transform, false);
        TextMeshProUGUI tmpAcc = accObj.AddComponent<TextMeshProUGUI>();
        if (tipografiaHUD != null) tmpAcc.font = tipografiaHUD;
        tmpAcc.text = accion;
        tmpAcc.fontSize = 20;
        tmpAcc.fontStyle = FontStyles.Normal;
        tmpAcc.alignment = TextAlignmentOptions.MidlineLeft;
        tmpAcc.color = Color.white;

        RectTransform rtAcc = accObj.GetComponent<RectTransform>();
        rtAcc.anchorMin = Vector2.zero;
        rtAcc.anchorMax = Vector2.one;
        rtAcc.offsetMin = new Vector2(56f, 0f);
        rtAcc.offsetMax = new Vector2(-10f, 0f);
    }

    Sprite CrearSpriteBlanco()
    {
        Texture2D tex = Texture2D.whiteTexture;
        return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
    }
}