using System.Collections.Generic;
using UnityEngine;

public class ControlParacaidas : MonoBehaviour
{
    private List<Joycon> joycons;
    private Joycon joyconIzq;
    private Joycon joyconDer;

    [Header("Ajustes de Vuelo")]
    public float velocidadBase = 18f;          // Velocidad normal hacia adelante (mandos arriba = 1)
    public float velocidadCaida = 6f;          // Caída normal hacia abajo (mandos arriba = 1)
    public float extraVelocidadAbajo = 12f;    // Cuánto acelera al bajar ambos mandos a 0
    public float extraCaidaAbajo = 8f;         // Cuánto más cae al bajar ambos mandos a 0
    public float sensibilidadGiro = 70f;       // Rapidez de giro al comparar mandos
    public float zonaMuerta = 0.08f;           // Evita giros involuntarios por temblor

    [Header("Lectura en vivo (1 = Arriba, 0 = abajo)")]
    [Range(0, 1)] public float tiradaIzq;
    [Range(0, 1)] public float tiradaDer;

    [Header("Despliegue por giro")]
    public float umbralGiroDespliegue = 35f;   // Grados hacia adentro para abrir
    public float tiempoConfirmacionGiro = 0.35f;
    private float acumuladorGiro = 0f;
    private Quaternion refIzq = Quaternion.identity;
    private Quaternion refDer = Quaternion.identity;
    private bool paracaidasDesplegado = false;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;

    [Header("Debug en vivo")]
    public float debugGiroIzq;
    public float debugGiroDer;
    public float debugAcumuladorGiro;
    public bool debugParacaidasDesplegado;
    public bool debugLogsConsola = false;
    private float tiempoSiguienteLog = 0f;

    public float VelocidadActual { get; private set; }
    public bool ParacaidasDesplegado => paracaidasDesplegado;

    void Start()
    {
        joycons = JoyconManager.Instance.j;

        foreach (Joycon j in joycons)
        {
            if (j.isLeft) joyconIzq = j;
            else joyconDer = j;
        }

        if (joyconIzq != null) refIzq = joyconIzq.GetVector();
        if (joyconDer != null) refDer = joyconDer.GetVector();
        posicionInicial = transform.position;
        rotacionInicial = transform.rotation;
    }

    void Update()
    {
        if (joyconIzq == null || joyconDer == null) return;

        // Pulsa ZL o ZR para calibrar la posición inicial
        if (joyconIzq.GetButtonDown(Joycon.Button.SHOULDER_2) || joyconDer.GetButtonDown(Joycon.Button.SHOULDER_2))
        {
            joyconIzq.Recenter();
            joyconDer.Recenter();
            refIzq = joyconIzq.GetVector();
            refDer = joyconDer.GetVector();
            acumuladorGiro = 0f;
            paracaidasDesplegado = false;
            Debug.Log("Mandos calibrados al centro (ZL/ZR)");
        }

        // Pulsa L1 (SHOULDER_1 en el Joy-Con izquierdo) para volver arriba
        if (joyconIzq.GetButtonDown(Joycon.Button.SHOULDER_1))
        {
            transform.position = posicionInicial;
            transform.rotation = rotacionInicial;
            paracaidasDesplegado = false;
            acumuladorGiro = 0f;
            Debug.Log("Personaje reiniciado arriba (L1)");
        }

        // 1. Medir inclinación de cada mando (0 = abajo, 1 = arriba)
        tiradaIzq = ObtenerNivelInclinacion(joyconIzq);
        tiradaDer = ObtenerNivelInclinacion(joyconDer);

        // 2. Comprobar despliegue por giro una sola vez por frame
        if (!paracaidasDesplegado && DetectarGiroParacaidas(joyconIzq, joyconDer, refIzq, refDer))
        {
            paracaidasDesplegado = true;
            Debug.Log($"Paracaídas desplegado | giroIzq={debugGiroIzq:F1} giroDer={debugGiroDer:F1}");
        }

        // 3. Comparar ambos mandos para girar (positivo = derecha, negativo = izquierda)
        float diferenciaGiro = tiradaDer - tiradaIzq;
        if (Mathf.Abs(diferenciaGiro) < zonaMuerta) diferenciaGiro = 0f;

        // 4. Cuánto están abajo ambos mandos (1 = ambos en 0, 0 = ambos en 1)
        float factorAbajo = 1f - Mathf.Min(tiradaIzq, tiradaDer);

        // 5. Mover el paracaidista
        AplicarVuelo(diferenciaGiro, factorAbajo);

        debugParacaidasDesplegado = paracaidasDesplegado;

        if (debugLogsConsola && Time.time >= tiempoSiguienteLog)
        {
            tiempoSiguienteLog = Time.time + 0.25f;
            Debug.Log($"Izq={debugGiroIzq:F1} | Der={debugGiroDer:F1} | Acum={debugAcumuladorGiro:F2} | Desplegado={paracaidasDesplegado}");
        }
    }

    float ObtenerNivelInclinacion(Joycon j)
    {
        Quaternion rot = j.GetVector();
        float angulo = Quaternion.Angle(Quaternion.identity, rot);
        // 0 grados = 0 (abajo) | 70 grados o más = 1 (arriba)
        return Mathf.Clamp01(angulo / 70f);
    }

    void AplicarVuelo(float giro, float factorAbajo)
    {
        // Girar a izquierda o derecha
        transform.Rotate(0f, giro * sensibilidadGiro * Time.deltaTime, 0f);

        // Inclinar visualmente el cuerpo hacia el lado del giro
        Vector3 rotActual = transform.localEulerAngles;
        transform.localEulerAngles = new Vector3(rotActual.x, rotActual.y, -giro * 25f);

        // Velocidad: 1 (arriba) = normal | 0 (abajo) = acelera y cae más rápido
        float velocidadActual = velocidadBase + (factorAbajo * extraVelocidadAbajo);
        float caidaActual = velocidadCaida + (factorAbajo * extraCaidaAbajo);

        // Con paracaídas desplegado, ambas velocidades van a la mitad
        if (paracaidasDesplegado)
        {
            velocidadActual *= 0.5f;
            caidaActual *= 0.5f;
        }

        // Frenar la caída si el plano está justo debajo
        float margenSuelo = 0.5f;
        float distanciaRayo = (caidaActual * Time.deltaTime) + margenSuelo;

        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, distanciaRayo))
        {
            transform.position = new Vector3(transform.position.x, hit.point.y + margenSuelo, transform.position.z);
            caidaActual = 0f;
            velocidadActual = 0f; // Quita esta línea si quieres seguir deslizando en suelo
        }

        // Aplicar movimiento hacia adelante y descenso
        Vector3 movimiento = (transform.forward * velocidadActual) + (Vector3.down * caidaActual);
        transform.position += movimiento * Time.deltaTime;

        if (debugLogsConsola)
        {
            Debug.Log($"vel={velocidadActual:F1} | caida={caidaActual:F1} | factorAbajo={factorAbajo:F2}");
        }

        VelocidadActual = velocidadActual;
    }

    float ObtenerGiroRelativo(Joycon j, Quaternion referencia)
    {
        Quaternion delta = Quaternion.Inverse(referencia) * j.GetVector();
        Vector3 euler = delta.eulerAngles;
        // Normaliza de 0..360 a -180..180
        float yaw = euler.y > 180f ? euler.y - 360f : euler.y;
        return yaw;
    }

    bool DetectarGiroParacaidas(Joycon izq, Joycon der, Quaternion refIzq, Quaternion refDer)
    {
        float giroIzq = ObtenerGiroRelativo(izq, refIzq);
        float giroDer = ObtenerGiroRelativo(der, refDer);

        debugGiroIzq = giroIzq;
        debugGiroDer = giroDer;

        // Izquierdo girando a la derecha (+), derecho girando a la izquierda (-) -> se cierran hacia dentro
        bool ambosHaciaAdentro = giroIzq > umbralGiroDespliegue && giroDer < -umbralGiroDespliegue;

        if (ambosHaciaAdentro)
        {
            acumuladorGiro += Time.deltaTime;
            debugAcumuladorGiro = acumuladorGiro;
            if (acumuladorGiro >= tiempoConfirmacionGiro)
                return true;
        }
        else
        {
            acumuladorGiro = Mathf.Max(0f, acumuladorGiro - Time.deltaTime * 2f);
            debugAcumuladorGiro = acumuladorGiro;
        }

        return false;
    }
}