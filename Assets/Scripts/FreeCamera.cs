using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FreeCamera : MonoBehaviour
{
    [Header("Look")]
    [SerializeField] private float sensitivity = 2f;
    [SerializeField] private float pitchMin = -89f;
    [SerializeField] private float pitchMax = 89f;

    [Header("Move")]
    [SerializeField] private float minSpeed = 2f;
    [SerializeField] private float normalSpeed = 6f;
    [SerializeField] private float maxSpeed = 20f;

    private float yaw;
    private float pitch;
    private bool freelook;

    void Start()
    {
        Vector3 euler = transform.eulerAngles;
        pitch = euler.x;
        yaw = euler.y;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            freelook = true;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        if (Input.GetMouseButtonUp(1))
        {
            freelook = false;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        if (!freelook)
            return;

        Look();
        Move();
    }

    void OnDisable()
    {
        // Make sure the cursor is restored if the object is disabled.
        freelook = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void Look()
    {
        float mouseX = Input.GetAxisRaw("Mouse X") * sensitivity;
        float mouseY = Input.GetAxisRaw("Mouse Y") * sensitivity;

        yaw += mouseX;
        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, pitchMin, pitchMax);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void Move()
    {
        float speed = normalSpeed;

        if (Input.GetKey(KeyCode.LeftShift))
            speed = maxSpeed;
        else if (Input.GetKey(KeyCode.LeftAlt))
            speed = minSpeed;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 direction = transform.right * horizontal + transform.forward * vertical;

        if (Input.GetKey(KeyCode.E))
            direction += Vector3.up;

        if (Input.GetKey(KeyCode.Q))
            direction += Vector3.down;

        // Stop diagonal movement from becoming faster.
        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        transform.position += direction * speed * Time.deltaTime;
    }
}