using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private Rigidbody playerRb;
    private CapsuleCollider capsule;
    private float speed = 10.0f;
    private float horizontalInput;
    private float forwardInput;
    private float jumpForce = 12f;
    private float gravityModifier = 1.5f;

    public bool isOnGround = true;
    public bool uiBlocksMove;

    void Start()
    {
        playerRb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
    }

    void Update()
    {
        if (uiBlocksMove)
        {
            horizontalInput = 0f;
            forwardInput = 0f;
            return;
        }

        horizontalInput = Input.GetKey(KeyCode.D) ? 1 : Input.GetKey(KeyCode.A) ? -1 : 0;
        forwardInput = Input.GetKey(KeyCode.W) ? 1 : Input.GetKey(KeyCode.S) ? -1 : 0;

        Vector3 input = new Vector3(horizontalInput, 0f, forwardInput);
        if (input.sqrMagnitude > 1f)
            input.Normalize();

        transform.Translate(input * speed * Time.deltaTime, Space.Self);

        if (Input.GetKeyDown(KeyCode.Space) && isOnGround)
        {
            playerRb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isOnGround = false;
        }
    }

    void FixedUpdate()
    {
        if (playerRb != null)
        {
            Vector3 extraGravity = Physics.gravity * (gravityModifier - 1f);
            playerRb.AddForce(extraGravity, ForceMode.Acceleration);
        }

        isOnGround = CheckGrounded();
    }

    private bool CheckGrounded()
    {
        float radius = capsule != null ? Mathf.Max(0.05f, capsule.radius * 0.85f) : 0.4f;
        float halfHeight = capsule != null ? capsule.height * 0.5f : 1f;
        Vector3 origin = transform.position + (capsule != null ? capsule.center : Vector3.zero);
        float castDistance = halfHeight - radius + 0.14f;

        if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, castDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null && hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform))
                return hit.normal.y >= 0.4f;
        }

        return Physics.Raycast(origin, Vector3.down, halfHeight + 0.12f, ~0, QueryTriggerInteraction.Ignore);
    }
}
