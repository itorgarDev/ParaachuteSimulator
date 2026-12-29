using System.Collections.Generic;
using UnityEngine;

public class ControlParacaidas : MonoBehaviour
{
    private List<Joycon> joycons;
    private Joycon joyconIzq;
    private Joycon joyconDer;

    [Header("Ajustes de Vuelo")]
    public float velocidadBase = 18f;      // Velocidad normal hacia adelante
    public float velocidadCaida = 6f;      // Velocidad constante hacia abajo
    public float sensibilidadGiro = 70f;   // Rapidez de giro al comparar mandos
    public float potenciaFreno = 10f;      // Cuánto frena al bajar ambos mandos
    public float zonaMuerta = 0.08f;       // Evita giros involuntarios por temblor

    [Header("Lectura en vivo (0 = Arriba, 1 = Tirado)")]
    [Range(0, 1)] public float tiradaIzq;
    [Range(0, 1)] public float tiradaDer;

    void Start()
    {
        joycons = JoyconManager.Instance.j;

        foreach (Joycon j in joycons)
        {
            if (j.isLeft) joyconIzq = j;
            else joyconDer = j;
        }
    }

    void Update()
    {
        if (joyconIzq == null || joyconDer == null) return;

        // Pulsa cualquier joystick hacia adentro para calibrar la posición inicial
        if (joyconIzq.GetButtonDown(Joycon.Button.STICK) || joyconDer.GetButtonDown(Joycon.Button.STICK))
        {
            joyconIzq.Recenter();
            joyconDer.Recenter();
            Debug.Log("Mandos calibrados al centro");
        }

        // 1. Medir cuánto has inclinado cada mando respecto al centro (0 a 1)
        tiradaIzq = ObtenerNivelInclinacion(joyconIzq);
        tiradaDer = ObtenerNivelInclinacion(joyconDer);

        // 2. Comparar ambos mandos para girar (positivo = derecha, negativo = izquierda)
        float diferenciaGiro = tiradaDer - tiradaIzq;
        if (Mathf.Abs(diferenciaGiro) < zonaMuerta) diferenciaGiro = 0f;

        // 3. Calcular cuánto frena en conjunto (si tiras de ambos a la vez)
        float frenoAmbos = Mathf.Min(tiradaIzq, tiradaDer);

        // 4. Mover el paracaidista
        AplicarVuelo(diferenciaGiro, frenoAmbos);
    }

    float ObtenerNivelInclinacion(Joycon j)
    {
        Quaternion rot = j.GetVector();
        float angulo = Quaternion.Angle(Quaternion.identity, rot);
        // 0 grados = 0 (manos arriba) | 70 grados o más = 1 (tirando al máximo)
        return Mathf.Clamp01(angulo / 70f);
    }

    void AplicarVuelo(float giro, float freno)
    {
        // Girar a izquierda o derecha
        transform.Rotate(0f, giro * sensibilidadGiro * Time.deltaTime, 0f);

        // Inclinar visualmente el cuerpo hacia el lado del giro
        Vector3 rotActual = transform.localEulerAngles;
        transform.localEulerAngles = new Vector3(rotActual.x, rotActual.y, -giro * 25f);

        // Calcular velocidad hacia adelante (acelera con manos arriba, frena al bajar ambos)
        float velocidadActual = Mathf.Max(3f, velocidadBase - (freno * potenciaFreno));

        // Aplicar movimiento hacia adelante y descenso
        Vector3 movimiento = (transform.forward * velocidadActual) + (Vector3.down * velocidadCaida);
        transform.position += movimiento * Time.deltaTime;
    }
}