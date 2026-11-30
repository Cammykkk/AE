using UnityEngine;

public class CicloDiaYFaroles : MonoBehaviour
{
    [Header("Sol (Directional Light) y Skyboxes")]
    public Light luzDireccional;
    public Material skyboxDia;
    public Material skyboxNoche;

    [Header("Ajustes Día")]
    public Vector3 rotacionDia = new Vector3(50f, -30f, 0f);
    public Color colorDia = new Color(1f, 0.95f, 0.85f, 1f);
    public float intensidadDia = 1.2f;
    public Color ambienteDia = new Color(0.55f, 0.6f, 0.7f, 1f);

    [Header("Ajustes Noche")]
    public Vector3 rotacionNoche = new Vector3(14f, -30f, 0f);
    public Color colorNoche = new Color(0.25f, 0.35f, 0.65f, 1f);
    public float intensidadNoche = 0.35f;
    public Color ambienteNoche = new Color(0.08f, 0.09f, 0.16f, 1f);

    [Header("Antorchitas y 2 Faroles de Zona 1")]
    public Light[] lucesFarolesYAntorchas;
    public ParticleSystem[] fuegoAntorchas;
    public float intensidadFaroles = 2.5f;
    public float intensidadSpot = 30f;
    public float velocidadParpadeo = 2f;

    private bool esDeNoche = false;

    void Start()
    {
        AplicarEstadoCiclo();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            esDeNoche = !esDeNoche;
            AplicarEstadoCiclo();
        }

        if (esDeNoche && lucesFarolesYAntorchas != null)
        {
            float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
            foreach (Light luz in lucesFarolesYAntorchas)
            {
                if (luz == null || !luz.enabled) continue;
                float baseInt = (luz.type == LightType.Spot) ? intensidadSpot : intensidadFaroles;
                luz.intensity = baseInt * Mathf.Lerp(0.85f, 1.15f, ruido);
            }
        }
    }

    void AplicarEstadoCiclo()
    {
        if (luzDireccional != null)
        {
            luzDireccional.transform.rotation = Quaternion.Euler(esDeNoche ? rotacionNoche : rotacionDia);
            luzDireccional.color = esDeNoche ? colorNoche : colorDia;
            luzDireccional.intensity = esDeNoche ? intensidadNoche : intensidadDia;
        }

        RenderSettings.skybox = esDeNoche ? skyboxNoche : skyboxDia;
        RenderSettings.ambientLight = esDeNoche ? ambienteNoche : ambienteDia;
        DynamicGI.UpdateEnvironment();

        if (lucesFarolesYAntorchas != null)
        {
            foreach (Light luz in lucesFarolesYAntorchas)
            {
                if (luz == null) continue;
                luz.gameObject.SetActive(esDeNoche);
                luz.enabled = esDeNoche;
                if (esDeNoche)
                    luz.intensity = (luz.type == LightType.Spot) ? intensidadSpot : intensidadFaroles;
            }
        }

        if (fuegoAntorchas != null)
        {
            foreach (ParticleSystem ps in fuegoAntorchas)
            {
                if (ps == null) continue;
                if (esDeNoche) ps.Play();
                else ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}