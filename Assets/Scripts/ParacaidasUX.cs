using UnityEngine;

public class ParacaidasUX : MonoBehaviour
{
    [Header("Referencia de vuelo")]
    public ControlParacaidas controlador;

    [Header("Cámara dinámica (FOV)")]
    public Camera camaraPOV;
    public float fovNormal = 60f;
    public float fovRapido = 78f;          // Al acelerar (mandos abajo / más velocidad)
    public float fovParacaidas = 50f;      // Al abrir la vela (se acerca un poco)
    public float suavizadoFOV = 4f;

    [Header("Manos POV (hijos de la cámara)")]
    public Transform manoIzq;
    public Transform manoDer;
    [Tooltip("Cuánto sube en Y cuando la tirada llega a 1")]
    public float desplazamientoSubidaMano = 0.25f;
    public float suavizadoManos = 10f;

    [Header("Giro de manos (tipo mando)")]
    public float inclinacionLateralGiro = 18f; // Inclinación lateral al girar
    public float giroHaciaCentro = 10f;         // Ligero giro hacia dentro al subir
    public bool invertirSubida = false;         // Marcar si al poner 1 bajan en vez de subir
    public bool invertirGiroLateral = false;    // Marcar si se inclinan al lado contrario

    [Header("Paracaídas en el borde y viento")]
    public GameObject paracaidasVisual;
    public float velocidadEscalaParacaidas = 5f;
    public ParticleSystem particulasViento;
    public float maxParticulasViento = 50f;

    private Vector3 posInicialManoIzq;
    private Vector3 posInicialManoDer;
    private Quaternion rotInicialManoIzq;
    private Quaternion rotInicialManoDer;
    private Vector3 escalaInicialParacaidas;

    void Start()
    {
        if (controlador == null) controlador = GetComponentInParent<ControlParacaidas>();
        if (camaraPOV == null) camaraPOV = Camera.main;

        if (manoIzq != null)
        {
            posInicialManoIzq = manoIzq.localPosition;
            rotInicialManoIzq = manoIzq.localRotation;
        }

        if (manoDer != null)
        {
            posInicialManoDer = manoDer.localPosition;
            rotInicialManoDer = manoDer.localRotation;
        }

        if (paracaidasVisual != null)
        {
            escalaInicialParacaidas = paracaidasVisual.transform.localScale;
            paracaidasVisual.transform.localScale = Vector3.zero;
            paracaidasVisual.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (controlador == null) return;

        ActualizarFOV();
        ActualizarManos();
        ActualizarParacaidasVisual();
        ActualizarViento();
    }

    void ActualizarFOV()
    {
        if (camaraPOV == null) return;

        float velMax = Mathf.Max(0.01f, controlador.velocidadBase + controlador.extraVelocidadAbajo);
        float factorVel = Mathf.InverseLerp(controlador.velocidadBase, velMax, controlador.VelocidadActual);

        float fovObjetivo = controlador.ParacaidasDesplegado
            ? fovParacaidas
            : Mathf.Lerp(fovNormal, fovRapido, factorVel);

        float t = 1f - Mathf.Exp(-suavizadoFOV * Time.deltaTime);
        camaraPOV.fieldOfView = Mathf.Lerp(camaraPOV.fieldOfView, fovObjetivo, t);
    }

    void ActualizarManos()
    {
        // 0 = posición base (foto) | 1 = arriba
        float factorIzq = Mathf.Clamp01(controlador.tiradaIzq);
        float factorDer = Mathf.Clamp01(controlador.tiradaDer);

        if (invertirSubida)
        {
            factorIzq = 1f - factorIzq;
            factorDer = 1f - factorDer;
        }

        float dirLateral = invertirGiroLateral ? -1f : 1f;
        float giroDiferencial = Mathf.Clamp(factorDer - factorIzq, -1f, 1f) * dirLateral;
        float t = 1f - Mathf.Exp(-suavizadoManos * Time.deltaTime);

        AplicarMano(manoIzq, posInicialManoIzq, rotInicialManoIzq, factorIzq, giroDiferencial, 1f, t);
        AplicarMano(manoDer, posInicialManoDer, rotInicialManoDer, factorDer, giroDiferencial, -1f, t);
    }

    void AplicarMano(
        Transform pivot,
        Vector3 posBase,
        Quaternion rotBase,
        float factorArriba,
        float giroDiferencial,
        float ladoSigno,
        float t)
    {
        if (pivot == null) return;

        Vector3 posObjetivo = posBase + Vector3.up * (factorArriba * desplazamientoSubidaMano);
        pivot.localPosition = Vector3.Lerp(pivot.localPosition, posObjetivo, t);

        float roll = giroDiferencial * inclinacionLateralGiro;
        float yaw = ladoSigno * giroHaciaCentro * factorArriba;
        Quaternion rotObjetivo = rotBase * Quaternion.Euler(0f, yaw, roll);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, rotObjetivo, t);
    }

    void ActualizarParacaidasVisual()
    {
        if (paracaidasVisual == null) return;

        bool desplegado = controlador.ParacaidasDesplegado;
        if (desplegado && !paracaidasVisual.activeSelf)
            paracaidasVisual.SetActive(true);

        Vector3 escalaObj = desplegado ? escalaInicialParacaidas : Vector3.zero;
        float t = 1f - Mathf.Exp(-velocidadEscalaParacaidas * Time.deltaTime);
        paracaidasVisual.transform.localScale = Vector3.Lerp(
            paracaidasVisual.transform.localScale,
            escalaObj,
            t
        );

        if (!desplegado && paracaidasVisual.transform.localScale.sqrMagnitude < 0.001f && paracaidasVisual.activeSelf)
            paracaidasVisual.SetActive(false);
    }

    void ActualizarViento()
    {
        if (particulasViento == null) return;

        var emission = particulasViento.emission;
        float velMax = Mathf.Max(0.01f, controlador.velocidadBase + controlador.extraVelocidadAbajo);
        float factorViento = Mathf.InverseLerp(0f, velMax, controlador.VelocidadActual);
        emission.rateOverTime = factorViento * maxParticulasViento;
    }
}