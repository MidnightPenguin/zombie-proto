using UnityEngine;

/// <summary>
/// First-person mouse look. Yaw rotates the player body (so movement follows
/// where you look); pitch rotates the camera only, clamped to avoid flipping.
/// Put this on the player root and assign the child camera transform.
/// </summary>
public class PlayerLook : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    [Header("Sensitivity")]
    [SerializeField] private float sensitivity = 2f;
    [SerializeField] private bool invertY = false;

    [Header("Pitch clamp (degrees)")]
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;

    private float _pitch;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        // Cheap escape hatch so you can click out of play mode in the editor.
        if (Input.GetKeyDown(KeyCode.Escape))
            Cursor.lockState = CursorLockMode.None;

        float mouseX = Input.GetAxisRaw("Mouse X") * sensitivity;
        float mouseY = Input.GetAxisRaw("Mouse Y") * sensitivity * (invertY ? 1f : -1f);

        // Yaw on the body.
        transform.Rotate(Vector3.up * mouseX);

        // Pitch on the camera, clamped.
        _pitch = Mathf.Clamp(_pitch + mouseY, minPitch, maxPitch);
        cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }
}
