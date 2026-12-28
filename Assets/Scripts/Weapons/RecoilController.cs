using UnityEngine;

public class RecoilController : MonoBehaviour
{
    [Header("Tuning")]
    public float verticalDegreesPerUnit = 0.1f;
    
    // 1. Converted to a Vector2 range to allow realistic left/right twitching
    [Tooltip("X is max left kick (negative), Y is max right kick (positive)")]
    public Vector2 horizontalDegreesRange = new Vector2(-0.05f, 0.1f); 

    [Header("Kick Limits (per burst, since last reset)")]
    public float maxVerticalKick = 40f;
    public float maxHorizontalKick = 20f; // This now acts as a +/- boundary from center

    public CameraMovement cameraMovement;

    private float accumulatedVertical;
    private float accumulatedHorizontal;

    public void ApplyRecoil(float verticalRecoilStat, float horizontalRecoilStat)
    {
        // Vertical Recoil
        float vertStep = verticalRecoilStat * verticalDegreesPerUnit * (1f - accumulatedVertical / maxVerticalKick);
        accumulatedVertical = Mathf.Clamp(accumulatedVertical + vertStep, 0f, maxVerticalKick);

        // Horizontal Recoil
        // Pick a random value within the defined left/right range
        float randomHorizontalFactor = Random.Range(horizontalDegreesRange.x, horizontalDegreesRange.y);
        
        // Calculate the raw step (removed Mathf.Abs so it can be negative/left)
        float horizStep = horizontalRecoilStat * randomHorizontalFactor;

        // Allowed accumulatedHorizontal to go negative so the gun can zig-zag left and right
        accumulatedHorizontal = Mathf.Clamp(accumulatedHorizontal + horizStep, -maxHorizontalKick, maxHorizontalKick);

        // --- Send to Camera ---
        if (cameraMovement != null)
        {
            cameraMovement.ApplyVerticalKick(vertStep);
            cameraMovement.ApplyHorizontalKick(horizStep);
        }
    }

    public void ResetRecoil()
    {
        accumulatedVertical = 0f;
        accumulatedHorizontal = 0f;
    }
}
