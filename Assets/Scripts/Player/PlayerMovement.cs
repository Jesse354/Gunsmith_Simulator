using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    // Private variables
    private Rigidbody playerRb;
    private float speed = 10.0f;
    private float horizontalInput;
    private float forwardInput;
    private float jumpForce = 12f;
    private float gravityModifier = 1.5f;
    
    // Public variables
    public bool isOnGround = true;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerRb = GetComponent<Rigidbody>();
        Physics.gravity *= gravityModifier;
    }

    // Update is called once per frame
    void LateUpdate()
    {   
        

        // Player input
        horizontalInput = Input.GetKey(KeyCode.D) ? 1 : Input.GetKey(KeyCode.A) ? -1 : 0;
        forwardInput = Input.GetKey(KeyCode.W) ? 1 : Input.GetKey(KeyCode.S) ? -1 : 0;

        // Player forward
        transform.Translate(Vector3.forward * Time.deltaTime * speed * forwardInput);
        // Player strafe
        transform.Translate(Vector3.right * Time.deltaTime * speed * horizontalInput);
        // Player jump
        if (Input.GetKeyDown(KeyCode.Space) && isOnGround)
        {
            playerRb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isOnGround = false;
        }
    }

    // On the ground detection
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isOnGround = true;
        }
    }
}
