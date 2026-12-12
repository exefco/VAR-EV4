using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class EnergyPosterRecharge : MonoBehaviour
{
    [Header("AR Foundation")]
    [SerializeField] private ARTrackedImageManager imageManager;
    [Tooltip("Nombre exacto del póster de energía en la Reference Image Library")]
    [SerializeField] private string nombreImagenEnergia = "PosterEnergia";

    [Header("Configuración de Energía")]
    [SerializeField] private float energiaMaxima = 100f;
    [SerializeField] private float energiaActual = 50f; // Inicia en 50 para probar la recarga en Testing #1
    [SerializeField] private float tasaRecargaPorSegundo = 15f;

    [Header("Detección de Mirada Continua")]
    [Tooltip("Qué tan centrado debe estar el póster en pantalla (0.85 = cono de ~30° frente a la cámara)")]
    [Range(0.5f, 0.99f)]
    [SerializeField] private float precisionMirada = 0.85f;
    [Tooltip("Distancia máxima en metros a la que el póster recarga energía")]
    [SerializeField] private float distanciaMaxima = 3.0f;

    [Header("Feedback Opcional")]
    [Tooltip("Prefab o efecto visual que aparece sobre el póster mientras recarga")]
    [SerializeField] private GameObject efectoRecargaPrefab;

    [Header("Eventos (Para conectar al HUD más adelante)")]
    public UnityEvent<float> onEnergiaNormalizadaCambiada; // Envía valor entre 0 y 1
    public UnityEvent<bool> onEstadoRecargaCambiado;      // True cuando está recargando

    private ARTrackedImage posterEnergiaTracked;
    private GameObject instanciaEfecto;
    private bool estaRecargando = false;

    public float EnergiaActual => energiaActual;
    public float EnergiaMaxima => energiaMaxima;
    public bool EstaRecargando => estaRecargando;

    private void OnEnable()
    {
        if (imageManager != null)
            imageManager.trackedImagesChanged += OnTrackedImagesChanged;
    }

    private void OnDisable()
    {
        if (imageManager != null)
            imageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    private void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs args)
    {
        foreach (var image in args.added)
        {
            if (image.referenceImage.name == nombreImagenEnergia)
                posterEnergiaTracked = image;
        }

        foreach (var image in args.updated)
        {
            if (image.referenceImage.name == nombreImagenEnergia)
                posterEnergiaTracked = image;
        }
    }

    private void Update()
    {
        bool mirandoContinuamente = EvaluarMiradaContinua();

        // Actualizar estado visual y eventos si cambió
        if (mirandoContinuamente != estaRecargando)
        {
            estaRecargando = mirandoContinuamente;
            onEstadoRecargaCambiado?.Invoke(estaRecargando);

            if (instanciaEfecto != null)
                instanciaEfecto.SetActive(estaRecargando);

            Debug.Log(estaRecargando ? "[Energía] Recargando..." : "[Energía] Recarga detenida.");
        }

        // Aplicar recarga continua frame a frame
        if (estaRecargando && energiaActual < energiaMaxima)
        {
            energiaActual = Mathf.Min(energiaMaxima, energiaActual + tasaRecargaPorSegundo * Time.deltaTime);
            onEnergiaNormalizadaCambiada?.Invoke(energiaActual / energiaMaxima);
        }
    }

    private bool EvaluarMiradaContinua()
    {
        if (posterEnergiaTracked == null) return false;
        if (posterEnergiaTracked.trackingState != TrackingState.Tracking) return false;
        if (Camera.main == null) return false;

        Transform cam = Camera.main.transform;
        Vector3 vectorHaciaPoster = posterEnergiaTracked.transform.position - cam.position;
        float distancia = vectorHaciaPoster.magnitude;

        if (distancia > distanciaMaxima || distancia < 0.05f) return false;

        // Producto punto: 1.0 significa que la cámara apunta exactamente al centro del póster
        float alineacion = Vector3.Dot(cam.forward, vectorHaciaPoster.normalized);

        if (alineacion >= precisionMirada)
        {
            ActualizarEfectoVisual(posterEnergiaTracked.transform);
            return true;
        }

        return false;
    }

    private void ActualizarEfectoVisual(Transform targetTransform)
    {
        if (efectoRecargaPrefab == null) return;

        if (instanciaEfecto == null)
        {
            instanciaEfecto = Instantiate(efectoRecargaPrefab, targetTransform.position, targetTransform.rotation);
        }
        else
        {
            instanciaEfecto.transform.SetPositionAndRotation(targetTransform.position, targetTransform.rotation);
        }
    }

    // Métodos públicos listos para cuando los monstruos ataquen al jugador (Hito 4)
    public void RecibirDanio(float cantidad)
    {
        energiaActual = Mathf.Max(0f, energiaActual - cantidad);
        onEnergiaNormalizadaCambiada?.Invoke(energiaActual / energiaMaxima);
    }
}
