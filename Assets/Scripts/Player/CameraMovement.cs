using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    private float lookVertical;
    private float lookHorizontal;
    private float visualPitch;
    private float pendingHorizontalKick;

    public float mouseSensitivity = 200f;
    public float xRotation = 0f;
    public Transform playerBody;
    public RecoilController recoilController;
    public PlayerHealth playerHealth;

    public float kickSnapSpeed = 100f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        /*
        if(playerHealth.IsDead == true) return;
        if(playerHealth.IsDead == false)
        */
        {
            lookHorizontal = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
            lookVertical = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

            playerBody.Rotate(Vector3.up * lookHorizontal);

            xRotation -= lookVertical;
            xRotation = Mathf.Clamp(xRotation, -85f, 85f);

            visualPitch = Mathf.MoveTowards(visualPitch, xRotation, kickSnapSpeed * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(visualPitch, 0f, 0f);
        }

        if (Mathf.Abs(pendingHorizontalKick) > 0.001f)
        {
            float step = Mathf.MoveTowards(0f, pendingHorizontalKick, kickSnapSpeed * Time.deltaTime);
            playerBody.Rotate(Vector3.up * step);
            pendingHorizontalKick -= step;
        }

        recoilController.ResetRecoil();
    }

    // Called by RecoilController when a shot fires — permanently commits the kick
    // as the new "zero," rather than an overlay that has to be separately reconciled.
    public void ApplyVerticalKick(float degrees)
    {
        xRotation -= degrees;
        xRotation = Mathf.Clamp(xRotation, -85f, 85f);
    }

    public void ApplyHorizontalKick(float degrees)
    {
        pendingHorizontalKick += degrees; // consumed smoothly over the next few frames in LateUpdate
    }
}