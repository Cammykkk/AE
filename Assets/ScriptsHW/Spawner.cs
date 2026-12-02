using System.Collections.Generic;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("3 Prefabs de Enemigos (Selección Aleatoria)")]
    public GameObject enemigoPrefab1;
    public GameObject enemigoPrefab2;
    public GameObject enemigoPrefab3;

    [Header("Puntos de Aparición y VFX")]
    public Transform[] puntosSpawn;
    public ParticleSystem efectoAparicionPrefab; // Opcional (humo/chispas al aparecer)

    [Header("Control de Oleadas y Límites")]
    public int maxEnemigosVivos = 4;
    public int totalEnemigosSpawner = 10; // 0 = infinito mientras el jugador esté cerca
    public float intervaloSpawn = 4.5f;
    public bool spawnearAlEntrar = true;

    [Header("Detección de Jugador (Optimizado)")]
    public float radioActivacion = 18f;
    public float radioSeguridadJugador = 3.5f; // Evita que aparezcan encima del jugador

    private Transform jugador;
    private readonly List<GameObject> listaPrefabsValidos = new List<GameObject>(3);
    private readonly List<GameObject> enemigosActivos = new List<GameObject>();
    private float temporizadorSpawn;
    private float siguienteChequeoProximidad;
    private float radioActivacionSqr;
    private float radioSeguridadSqr;
    private int totalGenerados;
    private bool jugadorEnZona;

    void Start()
    {
        radioActivacionSqr = radioActivacion * radioActivacion;
        radioSeguridadSqr = radioSeguridadJugador * radioSeguridadJugador;

        // Registrar los prefabs asignados en las 3 casillas
        ActualizarListaPrefabs();

        GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
        if (objJugador != null) jugador = objJugador.transform;

        temporizadorSpawn = intervaloSpawn;
    }

    void ActualizarListaPrefabs()
    {
        listaPrefabsValidos.Clear();
        if (enemigoPrefab1 != null) listaPrefabsValidos.Add(enemigoPrefab1);
        if (enemigoPrefab2 != null) listaPrefabsValidos.Add(enemigoPrefab2);
        if (enemigoPrefab3 != null) listaPrefabsValidos.Add(enemigoPrefab3);
    }

    void Update()
    {
        if (jugador == null || listaPrefabsValidos.Count == 0) return;

        // 1. Chequeo de proximidad cada 0.3s para ahorrar CPU
        if (Time.time >= siguienteChequeoProximidad)
        {
            siguienteChequeoProximidad = Time.time + 0.3f;
            float distSqr = (transform.position - jugador.position).sqrMagnitude;
            bool estabaEnZona = jugadorEnZona;
            jugadorEnZona = distSqr <= radioActivacionSqr;

            if (jugadorEnZona && !estabaEnZona && spawnearAlEntrar)
            {
                temporizadorSpawn = intervaloSpawn;
            }
        }

        if (!jugadorEnZona) return;

        // 2. Limpiar referencias de enemigos ya derrotados
        LimpiarEnemigosMuertos();

        // 3. Verificar límites de cantidad viva y total de la zona
        if (enemigosActivos.Count >= maxEnemigosVivos) return;
        if (totalEnemigosSpawner > 0 && totalGenerados >= totalEnemigosSpawner) return;

        // 4. Temporizador de aparición
        temporizadorSpawn += Time.deltaTime;
        if (temporizadorSpawn >= intervaloSpawn)
        {
            if (IntentarSpawnearEnemigo())
            {
                temporizadorSpawn = 0f;
            }
        }
    }

    bool IntentarSpawnearEnemigo()
    {
        Transform puntoElegido = ObtenerPuntoValido();
        if (puntoElegido == null) return false;

        // Elegir uno de los 3 prefabs de forma aleatoria
        int indiceAleatorio = Random.Range(0, listaPrefabsValidos.Count);
        GameObject prefabElegido = listaPrefabsValidos[indiceAleatorio];

        GameObject nuevoEnemigo = Instantiate(prefabElegido, puntoElegido.position, puntoElegido.rotation);
        enemigosActivos.Add(nuevoEnemigo);
        totalGenerados++;

        if (efectoAparicionPrefab != null)
        {
            ParticleSystem vfx = Instantiate(efectoAparicionPrefab, puntoElegido.position, Quaternion.identity);
            vfx.Play();
            Destroy(vfx.gameObject, vfx.main.duration + vfx.main.startLifetime.constantMax);
        }

        return true;
    }

    Transform ObtenerPuntoValido()
    {
        if (puntosSpawn == null || puntosSpawn.Length == 0)
        {
            bool muyCerca = (transform.position - jugador.position).sqrMagnitude < radioSeguridadSqr;
            return muyCerca ? null : transform;
        }

        int intentos = puntosSpawn.Length * 2;
        for (int i = 0; i < intentos; i++)
        {
            Transform candidato = puntosSpawn[Random.Range(0, puntosSpawn.Length)];
            if (candidato == null) continue;

            if ((candidato.position - jugador.position).sqrMagnitude >= radioSeguridadSqr)
            {
                return candidato;
            }
        }

        return null;
    }

    void LimpiarEnemigosMuertos()
    {
        for (int i = enemigosActivos.Count - 1; i >= 0; i--)
        {
            if (enemigosActivos[i] == null)
            {
                enemigosActivos.RemoveAt(i);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.9f, 0.2f, 0.2f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, radioActivacion);

        Gizmos.color = new Color(1f, 0.8f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radioSeguridadJugador);

        if (puntosSpawn != null)
        {
            Gizmos.color = Color.red;
            foreach (Transform p in puntosSpawn)
            {
                if (p != null) Gizmos.DrawSphere(p.position, 0.35f);
            }
        }
    }
}