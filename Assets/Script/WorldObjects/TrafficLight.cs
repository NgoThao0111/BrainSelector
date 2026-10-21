using UnityEngine;

public class TrafficLight : MonoBehaviour
{
    public enum LightState { Red, Green }

    [Header("Durations (Seconds)")]
    [SerializeField] private float redDuration = 5f;
    [SerializeField] private float greenDuration = 5f;

    private LightState currentState = LightState.Red;
    private float timer;
    private Renderer colorMeshRenderer;

    void Start()
    {
        // Find the child object named "Color" and get its Renderer component
        Transform colorChild = transform.Find("Color");
        if (colorChild != null)
        {
            colorMeshRenderer = colorChild.GetComponent<Renderer>();
        }
        else
        {
            Debug.LogWarning("Could not find a child named 'Color' under " + gameObject.name);
        }

        // Initialize timer and set the starting visual state
        timer = redDuration;
        ApplyLightColor();
    }

    void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            SwitchLight();
        }
    }

    private void SwitchLight()
    {
        if (currentState == LightState.Red)
        {
            currentState = LightState.Green;
            timer = greenDuration;
        }
        else
        {
            currentState = LightState.Red;
            timer = redDuration;
        }

        ApplyLightColor();
    }

    private void ApplyLightColor()
    {
        if (colorMeshRenderer == null) return;

        // Change the material color of the child object
        if (currentState == LightState.Red)
        {
            colorMeshRenderer.material.color = Color.red;
        }
        else
        {
            colorMeshRenderer.material.color = Color.green;
        }
    }

    /// <summary>
    /// Returns the current UnityEngine.Color of the traffic light.
    /// </summary>
    public string GetCurrentColor()
    {
        return currentState == LightState.Red ? "red" : "green";
    }

    private void OnTriggerEnter(Collider other)
    {
        CarSensor sensor = other.GetComponent<CarSensor>();

        if (sensor != null)
        {
            sensor.SetCurrentTrafficLight(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        CarSensor sensor = other.GetComponent<CarSensor>();

        if (sensor != null)
        {
            sensor.ClearCurrentTrafficLight(this);
        }
    }
}