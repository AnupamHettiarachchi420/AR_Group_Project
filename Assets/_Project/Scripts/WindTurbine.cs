using System.Resources;
using UnityEngine;

public class WindTurbine : MonoBehaviour
{
    [SerializeField] Transform rotor;
    [SerializeField] float maxEnergyPerSecond = 1.2f;
    [SerializeField, Range(0f, 1f)] float minWind = 0.25f;
    [SerializeField] float maxSpinDegreesPerSecond = 300f;
    [SerializeField] float gustSpeed = 0.15f;

    float seed;

    void Start()
    {
        seed = UnityEngine.Random.Range(0f, 100f);
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(Time.time * gustSpeed, seed);
        float wind = Mathf.Lerp(minWind, 1f, noise);

        if (rotor != null)
            rotor.Rotate(0f, 0f, wind * maxSpinDegreesPerSecond * Time.deltaTime, Space.Self);

        if (ResourceManager.Instance != null)
            ResourceManager.Instance.AddEnergy(wind * maxEnergyPerSecond * Time.deltaTime);
    }
}