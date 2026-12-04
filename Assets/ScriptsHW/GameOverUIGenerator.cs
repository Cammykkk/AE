using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverUIGenerator : MonoBehaviour
{
    [Header("Configuración de Escena y Textos")]
    [Tooltip("Nombre exacto de tu escena del menú de inicio")]
    public string nombreEscenaMenu = "MainMenu";
    public string textoTituloGameOver = "HAS MUERTO";
    public string textoBotonMenu = "VOLVER AL MENÚ";

    [Header("Animación de Muerte del Personaje")]
    [Tooltip("Nombre del Trigger en el Animator del Player (ej. Morir o Die)")]
    public string paramTriggerMuerte = "Morir";
    [Tooltip("Nombre del Bool en el Animator del Player si usas Bool en vez de Trigger (ej. Muerto)")]
    public string paramBoolMuerte = "Muerto";
    [Tooltip("Segundos de espera tras morir para que se reproduzca completa la animación antes de mostrar el Canvas")]
    public float retardoAntesDeMostrar = 2.2f;
    [Tooltip("Segundos que tarda en aparecer suavemente la pantalla")]
    public float duracionFadeIn = 1.0f;

    [Header("Música de Derrota")]
    [Tooltip("Arrastra aquí tu pista de música de Game Over / derrota")]
    public AudioClip musicaDerrota;
    [Range(0f, 1f)]
    public float volumenMusicaDerrota = 0.6f;

    [Header("Tipografía y Colores")]
    [Tooltip("Arrastra aquí tu Font Asset de TextMeshPro")]
    public TMP_FontAsset tipografiaGameOver;
    public Color colorFondo = new Color(0.05f, 0.01f, 0.01f, 0.88f);
    public Color colorTitulo = new Color(0.82f, 0.14f, 0.14f, 1f);
    public Color colorBoton = new Color(0.16f, 0.16f, 0.20f, 0.95f);
    public Color colorTextoBoton = Color.white;

    [Header("Referencias Generadas (Se llenan solas)")]
    public Canvas canvasGameOver;
    public CanvasGroup grupoFade;
    public TextMeshProUGUI textoTitulo;
    public Button botonVolverMenu;

    private PlayerInputs player;
    private Animator animatorPlayer;
    private AudioSource audioDerrota;
    private bool gameOverActivado;

    void Reset()
    {
        GenerarCanvasGameOver();
    }

    void Awake()
    {
        if (canvasGameOver == null)
        {
            GenerarCanvasGameOver();
        }
        else if (tipografiaGameOver != null)
        {
            AplicarTipografiaATodos();
        }

        if (botonVolverMenu != null)
        {
            botonVolverMenu.onClick.RemoveAllListeners();
            botonVolverMenu.onClick.AddListener(VolverAlMenuPrincipal);
        }

        if (canvasGameOver != null)
        {
            canvasGameOver.gameObject.SetActive(false);
        }
        if (grupoFade != null)
        {
            grupoFade.alpha = 0f;
            grupoFade.interactable = false;
            grupoFade.blocksRaycasts = false;
        }
    }

    void Update()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerInputs>();
            if (player != null)
            {
                animatorPlayer = player.GetComponentInChildren<Animator>();
            }
            return;
        }

        if (!gameOverActivado && player.vidaActual <= 0f)
        {
            gameOverActivado = true;
            ForzarEstadoMuerteEnPlayer();
            StartCoroutine(SecuenciaGameOver());
        }
    }

    void ForzarEstadoMuerteEnPlayer()
    {
        // 1. Detener scripts de movimiento/input para que no devuelvan el Animator a Idle
        player.enabled = false;
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        // 2. Asegurar que el Animator entre y permanezca en la animación de morir
        if (animatorPlayer != null)
        {
            animatorPlayer.applyRootMotion = false;

            foreach (AnimatorControllerParameter param in animatorPlayer.parameters)
            {
                if (param.type == AnimatorControllerParameterType.Float)
                    animatorPlayer.SetFloat(param.name, 0f);
                else if (param.type == AnimatorControllerParameterType.Bool && param.name != paramBoolMuerte)
                    animatorPlayer.SetBool(param.name, false);

                if (param.name == paramBoolMuerte && param.type == AnimatorControllerParameterType.Bool)
                    animatorPlayer.SetBool(paramBoolMuerte, true);

                if (param.name == paramTriggerMuerte && param.type == AnimatorControllerParameterType.Trigger)
                    animatorPlayer.SetTrigger(paramTriggerMuerte);
            }
        }

        // 3. Detener la música actual del AudioManager y reproducir música de derrota
        if (AudioManager.Instancia != null)
        {
            foreach (AudioSource src in AudioManager.Instancia.GetComponents<AudioSource>())
            {
                src.Stop();
            }
            AudioManager.Instancia.enabled = false;
        }

        if (musicaDerrota != null)
        {
            audioDerrota = gameObject.AddComponent<AudioSource>();
            audioDerrota.clip = musicaDerrota;
            audioDerrota.loop = true;
            audioDerrota.playOnAwake = false;
            audioDerrota.spatialBlend = 0f;
            audioDerrota.volume = volumenMusicaDerrota;
            audioDerrota.Play();
        }
    }

    IEnumerator SecuenciaGameOver()
    {
        yield return new WaitForSeconds(retardoAntesDeMostrar);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (canvasGameOver != null)
        {
            canvasGameOver.gameObject.SetActive(true);
        }

        float tiempo = 0f;
        while (tiempo < duracionFadeIn)
        {
            tiempo += Time.unscaledDeltaTime;
            if (grupoFade != null)
            {
                grupoFade.alpha = Mathf.Clamp01(tiempo / duracionFadeIn);
            }
            yield return null;
        }

        if (grupoFade != null)
        {
            grupoFade.alpha = 1f;
            grupoFade.interactable = true;
            grupoFade.blocksRaycasts = true;
        }
    }

    public void VolverAlMenuPrincipal()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(nombreEscenaMenu);
    }

    [ContextMenu("Aplicar Tipografía Ahora")]
    public void AplicarTipografiaATodos()
    {
        if (canvasGameOver == null || tipografiaGameOver == null) return;

        TextMeshProUGUI[] textos = canvasGameOver.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI tmp in textos)
        {
            tmp.font = tipografiaGameOver;
        }
    }

    [ContextMenu("Regenerar Canvas Game Over Ahora")]
    public void GenerarCanvasGameOver()
    {
        if (canvasGameOver != null)
        {
            if (Application.isPlaying) Destroy(canvasGameOver.gameObject);
            else DestroyImmediate(canvasGameOver.gameObject);
        }

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        GameObject canvasObj = new GameObject("Canvas_GameOver");
        canvasGameOver = canvasObj.AddComponent<Canvas>();
        canvasGameOver.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGameOver.sortingOrder = 20;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        grupoFade = canvasObj.AddComponent<CanvasGroup>();
        grupoFade.alpha = 1f;

        GameObject fondoObj = new GameObject("Panel_FondoGameOver");
        fondoObj.transform.SetParent(canvasObj.transform, false);
        Image imgFondo = fondoObj.AddComponent<Image>();
        imgFondo.color = colorFondo;

        RectTransform rtFondo = fondoObj.GetComponent<RectTransform>();
        rtFondo.anchorMin = Vector2.zero;
        rtFondo.anchorMax = Vector2.one;
        rtFondo.offsetMin = Vector2.zero;
        rtFondo.offsetMax = Vector2.zero;

        GameObject tituloObj = new GameObject("Titulo_GameOver");
        tituloObj.transform.SetParent(canvasObj.transform, false);
        textoTitulo = tituloObj.AddComponent<TextMeshProUGUI>();
        if (tipografiaGameOver != null) textoTitulo.font = tipografiaGameOver;
        textoTitulo.text = textoTituloGameOver;
        textoTitulo.fontSize = 104;
        textoTitulo.fontStyle = FontStyles.Bold;
        textoTitulo.alignment = TextAlignmentOptions.Center;
        textoTitulo.color = colorTitulo;

        RectTransform rtTitulo = tituloObj.GetComponent<RectTransform>();
        rtTitulo.anchorMin = new Vector2(0.5f, 0.62f);
        rtTitulo.anchorMax = new Vector2(0.5f, 0.62f);
        rtTitulo.sizeDelta = new Vector2(1100f, 160f);
        rtTitulo.anchoredPosition = Vector2.zero;

        GameObject btnObj = new GameObject("Btn_VolverMenu");
        btnObj.transform.SetParent(canvasObj.transform, false);

        Image imgBtn = btnObj.AddComponent<Image>();
        imgBtn.color = colorBoton;

        botonVolverMenu = btnObj.AddComponent<Button>();
        ColorBlock colores = botonVolverMenu.colors;
        colores.highlightedColor = new Color(0.35f, 0.14f, 0.14f, 1f);
        colores.pressedColor = new Color(0.10f, 0.10f, 0.12f, 1f);
        botonVolverMenu.colors = colores;

        RectTransform rtBtn = btnObj.GetComponent<RectTransform>();
        rtBtn.anchorMin = new Vector2(0.5f, 0.40f);
        rtBtn.anchorMax = new Vector2(0.5f, 0.40f);
        rtBtn.sizeDelta = new Vector2(440f, 88f);
        rtBtn.anchoredPosition = Vector2.zero;

        GameObject txtBtnObj = new GameObject("Texto");
        txtBtnObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI tmpBtn = txtBtnObj.AddComponent<TextMeshProUGUI>();
        if (tipografiaGameOver != null) tmpBtn.font = tipografiaGameOver;
        tmpBtn.text = textoBotonMenu;
        tmpBtn.fontSize = 36;
        tmpBtn.fontStyle = FontStyles.Bold;
        tmpBtn.alignment = TextAlignmentOptions.Center;
        tmpBtn.color = colorTextoBoton;

        RectTransform rtTxtBtn = txtBtnObj.GetComponent<RectTransform>();
        rtTxtBtn.anchorMin = Vector2.zero;
        rtTxtBtn.anchorMax = Vector2.one;
        rtTxtBtn.offsetMin = Vector2.zero;
        rtTxtBtn.offsetMax = Vector2.zero;
    }
}