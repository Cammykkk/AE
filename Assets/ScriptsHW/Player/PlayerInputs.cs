using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerCombateController : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;
    public Transform camaraPrincipal;

    [Header("Salud y Escudo")]
    public float vidaMaxima = 100f;
    [Range(0f, 1f)] public float reduccionDanoEscudo = 0.8f;
    private float vidaActual;

    [Header("Movimiento")]
    public float velocidadCaminar = 3.5f;
    public float velocidadCorrer = 6.5f;
    public float velocidadRotacion = 12f;
    public float fuerzaSalto = 6.5f;
    public float gravedad = -18f;

    [Header("Combate Espada (Combo de 4 golpes)")]
    public float danoEspada = 30f;
    public float alcanceEspada = 2.5f;
    public float enfriamientoAtaque = 0.65f;
    public float tiempoReinicioCombo = 1.6f;
    public float impulsoAtaque4 = 5.5f;
    public float duracionImpulso4 = 0.35f;

    private CharacterController controller;
    private Vector3 velocidadVertical;
    private float tiempoEnSuelo;
    private float siguienteAtaque;
    private float tiempoUltimoAtaque;
    private float tiempoImpulsoRestante;
    private int indiceCombo;
    private bool estaCubriendo;
    private bool estaMuerto;

    private static readonly int HashMoveX = Animator.StringToHash("MoveX");
    private static readonly int HashMoveY = Animator.StringToHash("MoveY");
    private static readonly int HashCubriendo = Animator.StringToHash("Cubriendo");
    private static readonly int HashAtacar = Animator.StringToHash("Atacar");
    private static readonly int HashTipoAtaque = Animator.StringToHash("TipoAtaque");
    private static readonly int HashSaltar = Animator.StringToHash("Saltar");
    private static readonly int HashRecibirDano = Animator.StringToHash("RecibirDano");
    private static readonly int HashMorir = Animator.StringToHash("Morir");

    void Start()
    {
        vidaActual = vidaMaxima;
        controller = GetComponent<CharacterController>();

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (camaraPrincipal == null && Camera.main != null) camaraPrincipal = Camera.main.transform;
    }

    void Update()
    {
        if (estaMuerto) return;

        Keyboard teclado = Keyboard.current;
        Mouse raton = Mouse.current;
        if (teclado == null || raton == null) return;

        // 1. Lectura de teclas (WASD / Flechas)
        float h = 0f;
        float v = 0f;
        if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) h -= 1f;
        if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) h += 1f;
        if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) v += 1f;
        if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) v -= 1f;

        Vector3 inputDir = new Vector3(h, 0f, v).normalized;
        bool corriendo = teclado.leftShiftKey.isPressed && !estaCubriendo;

        // 2. Escudo (Clic Derecho mantenido)
        estaCubriendo = raton.rightButton.isPressed;
        animator.SetBool(HashCubriendo, estaCubriendo);

        // 3. Combo de 4 Ataques (Clic Izquierdo)
        if (raton.leftButton.wasPressedThisFrame && !estaCubriendo && Time.time >= siguienteAtaque)
        {
            if (Time.time - tiempoUltimoAtaque > tiempoReinicioCombo)
                indiceCombo = 0;

            animator.SetInteger(HashTipoAtaque, indiceCombo);
            animator.SetTrigger(HashAtacar);
            EjecutarGolpeEspada();

            // Si es el 4to ataque (índice 3), activa el avance físico
            if (indiceCombo == 3)
                tiempoImpulsoRestante = duracionImpulso4;

            indiceCombo = (indiceCombo + 1) % 4;
            tiempoUltimoAtaque = Time.time;
            siguienteAtaque = Time.time + enfriamientoAtaque;
        }

        // 4. Desplazamiento y Rotación (5 clips: Idle, Walk adelante/atrás y Strafe der/izq)
        float animX = 0f;
        float animY = 0f;

        if (inputDir.magnitude >= 0.1f)
        {
            float anguloCamara = camaraPrincipal != null ? camaraPrincipal.eulerAngles.y : 0f;

            if (estaCubriendo)
            {
                // Con el escudo arriba: mira al frente de la cámara y usa los 4 ejes (Strafe + atrás/adelante)
                Quaternion rotacionFrente = Quaternion.Euler(0f, anguloCamara, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotacionFrente, Time.deltaTime * velocidadRotacion);

                Vector3 dirStrafe = (rotacionFrente * new Vector3(h, 0f, v)).normalized;
                controller.Move(dirStrafe * (velocidadCaminar * 0.65f * Time.deltaTime));

                animX = h; // +1 derecha (D), -1 izquierda (A)
                animY = v; // +1 adelante (W), -1 atrás (S)
            }
            else if (v < -0.1f && Mathf.Abs(h) < 0.1f)
            {
                // Presionando solo S sin cubrirse: retrocede mirando al frente usando Walk (1)
                Quaternion rotacionFrente = Quaternion.Euler(0f, anguloCamara, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotacionFrente, Time.deltaTime * velocidadRotacion);

                Vector3 dirAtras = -transform.forward;
                controller.Move(dirAtras * (velocidadCaminar * 0.8f * Time.deltaTime));

                animX = 0f;
                animY = -1f;
            }
            else
            {
                // Movimiento libre adelante/diagonales: gira hacia donde avanza
                float anguloObjetivo = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + anguloCamara;
                Quaternion rotacionSuave = Quaternion.Euler(0f, anguloObjetivo, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotacionSuave, Time.deltaTime * velocidadRotacion);

                Vector3 dirMovimiento = (rotacionSuave * Vector3.forward).normalized;
                float velocidadActual = corriendo ? velocidadCorrer : velocidadCaminar;

                controller.Move(dirMovimiento * (velocidadActual * Time.deltaTime));
                animX = 0f;
                animY = 1f;
            }
        }

        // Aplicar el avance físico durante el Ataque 4 para que se quede en la nueva posición
        if (tiempoImpulsoRestante > 0f)
        {
            controller.Move(transform.forward * (impulsoAtaque4 * Time.deltaTime));
            tiempoImpulsoRestante -= Time.deltaTime;
        }

        animator.SetFloat(HashMoveX, animX, 0.1f, Time.deltaTime);
        animator.SetFloat(HashMoveY, animY, 0.1f, Time.deltaTime);

        // 5. Salto y Gravedad (Espacio con margen de suelo)
        if (controller.isGrounded)
        {
            tiempoEnSuelo = 0.15f;
            if (velocidadVertical.y < 0f)
                velocidadVertical.y = -2f;
        }
        else
        {
            tiempoEnSuelo -= Time.deltaTime;
        }

        if (teclado.spaceKey.wasPressedThisFrame && tiempoEnSuelo > 0f)
        {
            velocidadVertical.y = fuerzaSalto;
            tiempoEnSuelo = 0f;
            animator.SetTrigger(HashSaltar);
        }

        velocidadVertical.y += gravedad * Time.deltaTime;
        controller.Move(velocidadVertical * Time.deltaTime);
    }

    void EjecutarGolpeEspada()
    {
        Vector3 puntoGolpe = transform.position + Vector3.up * 1f + transform.forward * (alcanceEspada * 0.6f);
        Collider[] golpeados = Physics.OverlapSphere(puntoGolpe, alcanceEspada * 0.7f);

        foreach (Collider col in golpeados)
        {
            if (col.transform.root == transform.root) continue;
            col.SendMessageUpwards("RecibirDano", danoEspada, SendMessageOptions.DontRequireReceiver);
        }
    }

    public void RecibirDano(float cantidad)
    {
        if (estaMuerto) return;

        float danoFinal = estaCubriendo ? cantidad * (1f - reduccionDanoEscudo) : cantidad;
        vidaActual -= danoFinal;

        if (vidaActual <= 0f)
        {
            vidaActual = 0f;
            Morir();
        }
        else if (!estaCubriendo)
        {
            animator.SetTrigger(HashRecibirDano);
        }
    }

    void Morir()
    {
        estaMuerto = true;
        animator.SetFloat(HashMoveX, 0f);
        animator.SetFloat(HashMoveY, 0f);
        animator.SetTrigger(HashMorir);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 puntoGolpe = transform.position + Vector3.up * 1f + transform.forward * (alcanceEspada * 0.6f);
        Gizmos.DrawWireSphere(puntoGolpe, alcanceEspada * 0.7f);
    }
}