using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FreeCamera : MonoBehaviour
{
    [Header("Look")]
    public float sensitivity = 2f;
    public float pitchMin = -89f;
    public float pitchMax = 89f;

    [Header("Move")]
    public float minSpeed = 2f;
    public float normalSpeed = 6f;
    public float maxSpeed = 20f;

    float yaw;
    float pitch;
    bool freelook;

    void Start()
    {
        var e = transform.eulerAngles;
        pitch = e.x;
        yaw = e.y;
    }

    void Update()
    {
        // lock/unlock once 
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

        if (!freelook) return;

        Look();
        Move();
    }

    void Look()
    {
        float mx = Input.GetAxisRaw("Mouse X") * sensitivity;
        float my = Input.GetAxisRaw("Mouse Y") * sensitivity;

        yaw += mx;
        pitch -= my;
        pitch = Mathf.Clamp(pitch, pitchMin, pitchMax);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void Move()
    {
        float speed = normalSpeed;
        if (Input.GetKey(KeyCode.LeftShift)) speed = maxSpeed;
        else if (Input.GetKey(KeyCode.LeftAlt)) speed = minSpeed;

        // WASD in local space
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 dir = (transform.right * h + transform.forward * v);
        if (dir.sqrMagnitude > 1f) dir.Normalize(); // avoid faster diagonal

        // optional vertical controls
        if (Input.GetKey(KeyCode.E)) dir += Vector3.up;
        if (Input.GetKey(KeyCode.Q)) dir += Vector3.down;

        transform.position += dir * speed * Time.deltaTime;
    }
}
