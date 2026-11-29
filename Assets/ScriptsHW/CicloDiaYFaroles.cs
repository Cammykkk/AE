using UnityEngine;
using UnityEngine.InputSystem;

public class CicloDiaYFaroles : MonoBehaviour
{
    [Header("Luz Direccional (Sol / Luna)")]
    public Light luzDireccional;

    [Header("Configuración Día")]
    public Material skyboxDia;
    public Vector3 rotacionDia = new Vector3(50f, -30f, 0f);
    public Color colorDia = new Color(1f, 0.95f, 0.82f);
    public float intensidadDia = 1.2f;
    public Color ambienteDia = new Color(0.38f, 0.44f, 0.54f);

    [Header("Configuración Noche / Crepúsculo")]
    public Material skyboxNoche;
    public Vector3 rotacionNoche = new Vector3(14f, -30f, 0f);
    public Color colorNoche = new Color(0.45f, 0.55f, 0.85f);
    public float intensidadNoche = 0.35f;
    public Color ambienteNoche = new Color(0.08f, 0.09f, 0.14f);

    [Header("Antorchitas y 2 Faroles de Zona 1")]
    public Light[] lucesFarolesYAntorchas;
    public ParticleSystem[] fuegoAntorchas;
    public float intensidadFarolesNoche = 2.4f;
    public float velocidadParpadeoAntorchas = 5f;

    private bool esDeDia = true;
    private float[] semillasRuido;

    void Start()
    {
        if (lucesFarolesYAntorchas != null)
        {
            semillasRuido = new float[lucesFarolesYAntorchas.Length];
            for (int i = 0; i < semillasRuido.Length; i++)
                semillasRuido[i] = Random.Range(0f, 100f);
        }
        AplicarCiclo();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
        {
            esDeDia = !esDeDia;
            AplicarCiclo();
        }

        // Parpadeo sutil en los faroles y antorchas cuando es de noche
        if (!esDeDia && lucesFarolesYAntorchas != null)
        {
            for (int i = 0; i < lucesFarolesYAntorchas.Length; i++)
            {
                if (lucesFarolesYAntorchas[i] != null && lucesFarolesYAntorchas[i].enabled)
                {
                    float ruido = Mathf.PerlinNoise(semillasRuido[i], Time.time * velocidadParpadeoAntorchas);
                    lucesFarolesYAntorchas[i].intensity = Mathf.Lerp(intensidadFarolesNoche * 0.75f, intensidadFarolesNoche * 1.15f, ruido);
                }
            }
        }
    }

    void AplicarCiclo()
    {
        // Cambiar Skybox según la hora del día
        Material skyboxActivo = esDeDia ? skyboxDia : skyboxNoche;
        if (skyboxActivo != null)
        {
            RenderSettings.skybox = skyboxActivo;
            DynamicGI.UpdateEnvironment(); // Actualiza la luz ambiental y reflejos del cielo
        }

        // Rotación, color e intensidad de la Directional Light
        if (luzDireccional != null)
        {
            luzDireccional.transform.rotation = Quaternion.Euler(esDeDia ? rotacionDia : rotacionNoche);
            luzDireccional.color = esDeDia ? colorDia : colorNoche;
            luzDireccional.intensity = esDeDia ? intensidadDia : intensidadNoche;
        }

        RenderSettings.ambientLight = esDeDia ? ambienteDia : ambienteNoche;

        // Encender faroles y antorchas de noche, apagarlos de día
        bool encenderFaroles = !esDeDia;

        if (lucesFarolesYAntorchas != null)
        {
            foreach (Light l in lucesFarolesYAntorchas)
            {
                if (l != null) l.enabled = encenderFaroles;
            }
        }

        if (fuegoAntorchas != null)
        {
            foreach (ParticleSystem ps in fuegoAntorchas)
            {
                if (ps == null) continue;
                if (encenderFaroles) ps.Play();
                else ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}