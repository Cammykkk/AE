using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class HeartGemFinalTrigger : MonoBehaviour
{
    [Header("Carta de Aniversario")]
    [TextArea(10, 25)]
    public string textoCarta = "730 DÍAS A TU LADO\n\nParece increíble que hayan pasado ya dos años desde aquel momento. 730 días llenos de risas, de aprender el uno del otro, de superar días difíciles y de compartir instantes que guardo en el corazón.\n\nEsta mazmorra la diseñé para ti, como un reflejo de que no importa qué laberinto o dificultad tengamos enfrente, siempre encontramos la manera de avanzar y salir adelante juntos.\n\nGracias por ser mi refugio, mi cómplice y mi lugar seguro.\n\nFeliz 2º Aniversario. Te amo.";

    private bool jugadorEnZona = false;
    private bool activado = false;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
        {
            jugadorEnZona = true;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
        {
            jugadorEnZona = false;
        }
    }

    void Update()
    {
        if (jugadorEnZona && !activado && Input.GetMouseButtonDown(0))
        {
            activado = true;
            StartCoroutine(IniciarSecuenciaFinal());
        }
    }

    private IEnumerator IniciarSecuenciaFinal()
    {
        var player = FindObjectOfType<PlayerController>();
        if (player) player.enabled = false;

        GameObject canvasObj = new GameObject("Canvas_Final");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject fadeObj = new GameObject("FadeWhite");
        fadeObj.transform.SetParent(canvasObj.transform, false);
        Image fadeImg = fadeObj.AddComponent<Image>();
        fadeImg.color = new Color(1, 1, 1, 0);
        RectTransform rtFade = fadeImg.rectTransform;
        rtFade.anchorMin = Vector2.zero;
        rtFade.anchorMax = Vector2.one;
        rtFade.sizeDelta = Vector2.zero;

        float t = 0;
        while (t < 2.0f)
        {
            t += Time.deltaTime;
            fadeImg.color = new Color(1, 1, 1, Mathf.Clamp01(t / 2.0f));
            yield return null;
        }

        yield return new WaitForSeconds(0.5f);

        GameObject textObj = new GameObject("Texto_Carta");
        textObj.transform.SetParent(canvasObj.transform, false);
        Text txt = textObj.AddComponent<Text>();
        
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 78; 
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = new Color(0.24f, 0.14f, 0.08f, 1f); // Café pergamino
        txt.text = textoCarta;

        ContentSizeFitter sizeFitter = textObj.AddComponent<ContentSizeFitter>();
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        RectTransform rtText = txt.rectTransform;
        rtText.anchorMin = new Vector2(0.5f, 0f);
        rtText.anchorMax = new Vector2(0.5f, 0f);
        rtText.pivot = new Vector2(0.5f, 0f); 
        
        rtText.sizeDelta = new Vector2(1600, 0);

        Canvas.ForceUpdateCanvases();

        float textHeight = rtText.rect.height;

        // --- CORRECCIÓN DE POSICIÓN ---
        // Hacemos que empiece justo debajo de la pantalla (ej. -900 o -1000) 
        // para que las primeras líneas aparezcan desde abajo con calma.
        float startY = -1000f; 
        
        // El punto final se calcula sumando la altura del texto más espacio suficiente para que desaparezca arriba.
        float endY = startY + textHeight + 1400f; 
        
        float elapsed = 0f;
        float duration = 58f; 

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float curY = Mathf.Lerp(startY, endY, elapsed / duration);
            rtText.anchoredPosition = new Vector2(0, curY);
            yield return null;
        }
    }
}