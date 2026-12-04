using UnityEngine;

public class CicloDiaYFaroles : MonoBehaviour
{
    [Header("Sol (Directional Light) y Skyboxes")]
    public Light luzDireccional;
    public Material skyboxDia;
    public Material skyboxNoche;

    [Header("Ciclo Automático y Transición Suave")]
    [Tooltip("Si está activo, el día y la noche giran continuamente solos")]
    public bool avanzarCicloAutomatico = true;
    [Tooltip("Minutos reales que dura un ciclo completo de día y noche")]
    public float duracionCicloEnMinutos = 3f;
    [Tooltip("Segundos que tarda el giro realista al presionar la tecla T")]
    public float duracionTransicionTeclaT = 3.5f;

    [Header("Ajustes Día")]
    public Vector3 rotacionDia = new Vector3(50f, -35f, 0f);
    public Color colorDia = new Color(1f, 0.95f, 0.85f, 1f);
    public float intensidadDia = 1.2f;
    public Color ambienteDia = new Color(0.55f, 0.6f, 0.7f, 1f);

    [Header("Ajustes Atardecer / Amanecer (Paso Intermedio Realista)")]
    public Color colorCrepusculo = new Color(0.98f, 0.50f, 0.25f, 1f);
    public Color ambienteCrepusculo = new Color(0.42f, 0.28f, 0.26f, 1f);

    [Header("Ajustes Noche")]
    public Vector3 rotacionNoche = new Vector3(28f, -35f, 0f);
    public Color colorNoche = new Color(0.25f, 0.35f, 0.65f, 1f);
    public float intensidadNoche = 0.35f;
    public Color ambienteNoche = new Color(0.08f, 0.09f, 0.16f, 1f);

    [Header("Sombras Anti-Rayado (Muros)")]
    [Tooltip("Altura mínima del sol en grados para proyectar sombras sin rayar paredes")]
    [Range(15f, 40f)]
    public float anguloMinimoSombras = 24f;
    [Range(0f, 1f)]
    public float fuerzaSombrasDia = 0.8f;

    [Header("Antorchitas y 2 Faroles de Zona 1")]
    public Light[] lucesFarolesYAntorchas;
    public ParticleSystem[] fuegoAntorchas;
    [Range(0f, 1f)]
    [Tooltip("Umbral de oscuridad en el que empiezan a encenderse los faroles (0.55 = atardecer)")]
    public float inicioEncendidoFaroles = 0.55f;

    private bool esDeNoche = false;
    private bool estadoNocheAplicado = false;

    // 0.25 = Mediodía | 0.50 = Atardecer | 0.75 = Medianoche | 0.00/1.00 = Amanecer
    private float faseCiclo = 0.25f;
    private bool acelerandoManual;
    private float faseInicio;
    private float faseDestino;
    private float progresoManual;

    private float[] intensidadesOriginalesFaroles;
    private float ultimoUpdateGI;

    void Awake()
    {
        // Guardamos desde Awake (antes de desactivar cualquier luz) la intensidad exacta que configuraste en cada farol/antorcha
        if (lucesFarolesYAntorchas != null && lucesFarolesYAntorchas.Length > 0)
        {
            intensidadesOriginalesFaroles = new float[lucesFarolesYAntorchas.Length];
            for (int i = 0; i < lucesFarolesYAntorchas.Length; i++)
            {
                if (lucesFarolesYAntorchas[i] != null)
                {
                    intensidadesOriginalesFaroles[i] = lucesFarolesYAntorchas[i].intensity > 0f
                        ? lucesFarolesYAntorchas[i].intensity
                        : 1.5f;
                }
            }
        }
    }

    void Start()
    {
        faseCiclo = esDeNoche ? 0.75f : 0.25f;
        estadoNocheAplicado = !esDeNoche;
        ActualizarCicloVisual();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            bool actualmenteDia = (faseCiclo < 0.5f);
            float meta = actualmenteDia ? 0.75f : 0.25f;

            faseInicio = faseCiclo;
            faseDestino = (meta > faseInicio) ? meta : meta + 1f;
            progresoManual = 0f;
            acelerandoManual = true;
        }

        if (acelerandoManual)
        {
            progresoManual += Time.deltaTime / Mathf.Max(0.25f, duracionTransicionTeclaT);
            float tSuave = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progresoManual));
            faseCiclo = Mathf.Lerp(faseInicio, faseDestino, tSuave) % 1f;

            if (progresoManual >= 1f)
            {
                faseCiclo = faseDestino % 1f;
                acelerandoManual = false;
            }
        }
        else if (avanzarCicloAutomatico && duracionCicloEnMinutos > 0f)
        {
            faseCiclo += Time.deltaTime / (duracionCicloEnMinutos * 60f);
            if (faseCiclo >= 1f) faseCiclo -= 1f;
        }

        ActualizarCicloVisual();
    }

    void ActualizarCicloVisual()
    {
        float anguloRadianes = faseCiclo * Mathf.PI * 2f;

        // factorDia: 1.0 = mediodía (0.25), 0.0 = medianoche (0.75)
        float factorDia = Mathf.Clamp01((Mathf.Sin(anguloRadianes) + 1f) * 0.5f);
        float factorNoche = 1f - factorDia;

        // factorCrepusculo: máximo al amanecer y atardecer
        float factorCrepusculo = Mathf.Pow(Mathf.Abs(Mathf.Cos(anguloRadianes)), 2.5f);

        // 1. Sol giratorio con protección anti-rayado en muros
        if (luzDireccional != null)
        {
            float anguloX = faseCiclo * 360f;
            float anguloY = Mathf.Lerp(rotacionNoche.y, rotacionDia.y, factorDia);
            float anguloZ = Mathf.Lerp(rotacionNoche.z, rotacionDia.z, factorDia);

            // Evitar que el sol apunte desde debajo del suelo (180°-360°) o rasante contra paredes (< anguloMinimoSombras)
            float anguloXSeguro = anguloX;
            if (anguloXSeguro > 180f)
            {
                // De noche mantenemos una inclinación suave desde arriba (luz de luna) en vez de iluminar desde abajo del piso
                anguloXSeguro = Mathf.Lerp(180f - anguloMinimoSombras, anguloMinimoSombras, (anguloXSeguro - 180f) / 180f);
            }
            anguloXSeguro = Mathf.Clamp(anguloXSeguro, anguloMinimoSombras, 180f - anguloMinimoSombras);

            luzDireccional.transform.rotation = Quaternion.Euler(anguloXSeguro, anguloY, anguloZ);

            Color colorBase = Color.Lerp(colorNoche, colorDia, factorDia);
            luzDireccional.color = Color.Lerp(colorBase, colorCrepusculo, factorCrepusculo * 0.85f);
            luzDireccional.intensity = Mathf.Lerp(intensidadNoche, intensidadDia, factorDia);

            // Sombras activas solo cuando el sol está lo bastante alto (evita shadow acne al presionar T)
            bool alturaSegura = anguloX >= anguloMinimoSombras && anguloX <= (180f - anguloMinimoSombras) && factorNoche < 0.65f;
            luzDireccional.shadows = alturaSegura ? LightShadows.Soft : LightShadows.None;
            if (alturaSegura)
            {
                luzDireccional.shadowStrength = Mathf.Lerp(0f, fuerzaSombrasDia, factorDia);
            }
        }

        // 2. Luz ambiental
        Color ambBase = Color.Lerp(ambienteNoche, ambienteDia, factorDia);
        RenderSettings.ambientLight = Color.Lerp(ambBase, ambienteCrepusculo, factorCrepusculo * 0.75f);

        // 3. Skybox y partículas de antorchitas al cruzar el horizonte
        esDeNoche = (faseCiclo >= 0.5f);

        if (esDeNoche != estadoNocheAplicado)
        {
            estadoNocheAplicado = esDeNoche;
            Material skyObjetivo = esDeNoche ? skyboxNoche : skyboxDia;
            if (skyObjetivo != null)
            {
                RenderSettings.skybox = skyObjetivo;
                DynamicGI.UpdateEnvironment();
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

        // 4. Encendido gradual vinculado a qué tan avanzada está la noche (0% al atardecer -> 100% en medianoche)
        float progresoBrilloFaroles = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicioEncendidoFaroles, 0.96f, factorNoche));

        if (lucesFarolesYAntorchas != null && intensidadesOriginalesFaroles != null)
        {
            for (int i = 0; i < lucesFarolesYAntorchas.Length; i++)
            {
                Light luz = lucesFarolesYAntorchas[i];
                if (luz == null) continue;

                float intensidadActual = intensidadesOriginalesFaroles[i] * progresoBrilloFaroles;
                luz.intensity = intensidadActual;

                bool debeEstarActiva = intensidadActual > 0.01f;
                if (luz.gameObject.activeSelf != debeEstarActiva)
                {
                    luz.gameObject.SetActive(debeEstarActiva);
                }
                luz.enabled = debeEstarActiva;
            }
        }

        if (Time.time - ultimoUpdateGI > 0.5f)
        {
            ultimoUpdateGI = Time.time;
            DynamicGI.UpdateEnvironment();
        }
    }
}