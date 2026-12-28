using UnityEngine;

public class DayNightController : MonoBehaviour
{
    public Light sun;
    public float dayIntensity = 1.45f;
    public float nightIntensity = 0.72f;

    private void Start()
    {
        if (sun == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var light in lights)
            {
                if (light.type == LightType.Directional)
                {
                    sun = light;
                    break;
                }
            }
        }

        if (GunsmithGameManager.Instance != null)
            GunsmithGameManager.Instance.PhaseChanged += OnPhaseChanged;

        ApplyDayLighting();
    }

    private void OnDestroy()
    {
        if (GunsmithGameManager.Instance != null)
            GunsmithGameManager.Instance.PhaseChanged -= OnPhaseChanged;
    }

    private void OnPhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.NightDefense)
            ApplyNightLighting();
        else
            ApplyDayLighting();
    }

    public void ApplyDayLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = CampaignBalance.DayAmbientSky;
        RenderSettings.ambientEquatorColor = CampaignBalance.DayAmbientEquator;
        RenderSettings.ambientGroundColor = CampaignBalance.DayAmbientGround;
        RenderSettings.ambientIntensity = 1.15f;
        if (sun != null)
        {
            sun.color = CampaignBalance.DaySunColor;
            sun.intensity = dayIntensity;
            sun.useColorTemperature = false;
        }
    }

    public void ApplyNightLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = CampaignBalance.NightAmbientSky;
        RenderSettings.ambientEquatorColor = new Color(0.22f, 0.30f, 0.46f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.10f, 0.14f, 0.22f, 1f);
        RenderSettings.ambientIntensity = 0.95f;
        if (sun != null)
        {
            sun.color = CampaignBalance.NightSunColor;
            sun.intensity = nightIntensity;
            sun.useColorTemperature = false;
        }
    }
}
