using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameSpawner : MonoBehaviour
{
    [Header("Spawner del Player (Inicio del Juego)")]
    public GameObject prefabPlayer;
    public Transform puntoSpawnPlayer;
    [Tooltip("Opcional: Si tu cámara tiene un script que sigue un Target, arrástrala o deja que se asigne por Tag")]
    public Transform camaraPrincipal;

    [Header("Spawner de Mobs")]
    public GameObject prefabMob;
    public Transform[] puntosSpawnMobs;
    public int cantidadInicialMobs = 3;
    public int maximoMobsVivos = 5;
    public bool reaparecerMobs = true;
    public float tiempoReaparicion = 10f;

    public static Transform PlayerInstanciado { get; private set; }
    private readonly List<GameObject> mobsVivos = new List<GameObject>();

    void Awake()
    {
        SpawnearPlayer();
    }

    void Start()
    {
        for (int i = 0; i < cantidadInicialMobs; i++)
        {
            SpawnearMob();
        }

        if (reaparecerMobs)
        {
            StartCoroutine(RutinaReaparicionMobs());
        }
    }

    public GameObject SpawnearPlayer()
    {
        if (prefabPlayer == null)
        {
            Debug.LogError("[GameSpawner] Falta asignar el Prefab del Player.");
            return null;
        }

        // Si ya existe un Player en escena, lo reutiliza; si no, lo instancia en el punto elegido
        GameObject existente = GameObject.FindGameObjectWithTag("Player");
        if (existente != null)
        {
            PlayerInstanciado = existente.transform;
            if (puntoSpawnPlayer != null)
            {
                CharacterController cc = existente.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                existente.transform.SetPositionAndRotation(puntoSpawnPlayer.position, puntoSpawnPlayer.rotation);
                if (cc != null) cc.enabled = true;
            }
            return existente;
        }

        Vector3 pos = puntoSpawnPlayer != null ? puntoSpawnPlayer.position : transform.position;
        Quaternion rot = puntoSpawnPlayer != null ? puntoSpawnPlayer.rotation : Quaternion.identity;

        GameObject nuevoPlayer = Instantiate(prefabPlayer, pos, rot);
        nuevoPlayer.tag = "Player";
        PlayerInstanciado = nuevoPlayer.transform;

        PlayerInputs inputs = nuevoPlayer.GetComponent<PlayerInputs>();
        if (inputs != null && camaraPrincipal != null)
        {
            inputs.camaraTransform = camaraPrincipal;
        }

        return nuevoPlayer;
    }

    public GameObject SpawnearMob()
    {
        if (prefabMob == null || puntosSpawnMobs == null || puntosSpawnMobs.Length == 0)
        {
            Debug.LogWarning("[GameSpawner] Falta asignar prefabMob o puntosSpawnMobs.");
            return null;
        }

        LimpiarMobsMuertos();
        if (mobsVivos.Count >= maximoMobsVivos) return null;

        Transform punto = puntosSpawnMobs[Random.Range(0, puntosSpawnMobs.Length)];
        GameObject nuevoMob = Instantiate(prefabMob, punto.position, punto.rotation);

        MobIA ia = nuevoMob.GetComponent<MobIA>();
        if (ia != null && PlayerInstanciado != null)
        {
            ia.objetivoJugador = PlayerInstanciado;
        }

        mobsVivos.Add(nuevoMob);
        return nuevoMob;
    }

    IEnumerator RutinaReaparicionMobs()
    {
        while (true)
        {
            yield return new WaitForSeconds(tiempoReaparicion);
            LimpiarMobsMuertos();
            if (mobsVivos.Count < maximoMobsVivos)
            {
                SpawnearMob();
            }
        }
    }

    void LimpiarMobsMuertos()
    {
        mobsVivos.RemoveAll(m => m == null);
    }

    void OnDrawGizmos()
    {
        if (puntoSpawnPlayer != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(puntoSpawnPlayer.position, 0.7f);
        }

        if (puntosSpawnMobs != null)
        {
            Gizmos.color = Color.red;
            foreach (Transform p in puntosSpawnMobs)
            {
                if (p != null) Gizmos.DrawWireSphere(p.position, 0.7f);
            }
        }
    }
}