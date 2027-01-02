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
    public float desplazamientoBajadaMano = 0.25f;
    public float suavizadoManos = 8f;

    [Header("Paracaídas en el borde y viento")]
    public GameObject paracaidasVisual;
    public float velocidadEscalaParacaidas = 5f;
    public ParticleSystem particulasViento;
    public float maxParticulasViento = 50f;

    private Vector3 posInicialManoIzq;
    private Vector3 posInicialManoDer;
    private Vector3 escalaInicialParacaidas;

    void Start()
    {
        if (controlador == null) controlador = GetComponentInParent<ControlParacaidas>();
        if (camaraPOV == null) camaraPOV = Camera.main;

        if (manoIzq != null) posInicialManoIzq = manoIzq.localPosition;
        if (manoDer != null) posInicialManoDer = manoDer.localPosition;

        if (paracaidasVisual != null)
        {
            escalaInicialParacaidas = paracaidasVisual.transform.localScale;
            paracaidasVisual.transform.localScale = Vector3.zero;
            paracaidasVisual.SetActive(false);
        }
    }

    void Update()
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

        camaraPOV.fieldOfView = Mathf.Lerp(camaraPOV.fieldOfView, fovObjetivo, Time.deltaTime * suavizadoFOV);
    }

    void ActualizarManos()
    {
        if (manoIzq != null)
        {
            Vector3 objIzq = posInicialManoIzq + Vector3.down * ((1f - controlador.tiradaIzq) * desplazamientoBajadaMano);
            manoIzq.localPosition = Vector3.Lerp(manoIzq.localPosition, objIzq, Time.deltaTime * suavizadoManos);
        }

        if (manoDer != null)
        {
            Vector3 objDer = posInicialManoDer + Vector3.down * ((1f - controlador.tiradaDer) * desplazamientoBajadaMano);
            manoDer.localPosition = Vector3.Lerp(manoDer.localPosition, objDer, Time.deltaTime * suavizadoManos);
        }
    }

    void ActualizarParacaidasVisual()
    {
        if (paracaidasVisual == null) return;

        bool desplegado = controlador.ParacaidasDesplegado;
        if (desplegado && !paracaidasVisual.activeSelf)
            paracaidasVisual.SetActive(true);

        Vector3 escalaObj = desplegado ? escalaInicialParacaidas : Vector3.zero;
        paracaidasVisual.transform.localScale = Vector3.Lerp(
            paracaidasVisual.transform.localScale,
            escalaObj,
            Time.deltaTime * velocidadEscalaParacaidas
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