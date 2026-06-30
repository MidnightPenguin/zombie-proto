using UnityEngine;

/// <summary>
/// First-person movement built on CharacterController.
/// Walk / sprint / crouch + gravity, and exposes a MoveState that the
/// noise system reads. Intentionally grounded (no jump) for a horror feel.
///
/// Sprint is gated by stamina so that "loud" movement is also a finite
/// resource — this is the seam the noise economy plugs into later.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    public enum MoveState { Idle, Crouching, Walking, Sprinting }

    [Header("Speeds (m/s)")]
    [SerializeField] private float walkSpeed = 3.0f;
    [SerializeField] private float sprintSpeed = 5.5f;
    [SerializeField] private float crouchSpeed = 1.4f;

    [Header("Crouch")]
    [SerializeField] private float standHeight = 1.8f;
    [SerializeField] private float crouchHeight = 1.1f;
    [SerializeField] private float crouchLerpSpeed = 10f;
    [SerializeField] private KeyCode crouchKey = KeyCode.LeftControl;

    [Header("Sprint")]
    [SerializeField] private KeyCode sprintKey = KeyCode.LeftShift;
    [SerializeField] private float maxStamina = 5f;       // seconds of continuous sprint
    [SerializeField] private float staminaDrain = 1f;     // per second while sprinting
    [SerializeField] private float staminaRegen = 0.75f;  // per second while not sprinting

    [Header("Gravity")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundedStick = -2f;   // keeps the controller pinned to the floor

    /// <summary>Current movement state. The noise system reads this.</summary>
    public MoveState State { get; private set; } = MoveState.Idle;

    /// <summary>0..1 remaining sprint stamina, for a future UI / debug readout.</summary>
    public float StaminaNormalized => _currentStamina / maxStamina;

    private CharacterController _cc;
    private float _verticalVelocity;
    private float _currentStamina;
    private bool _isCrouching;

    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _currentStamina = maxStamina;
        _cc.height = standHeight;
    }

    private void Update()
    {
        UpdateCrouch();
        Vector3 horizontalMove = ComputeMovement();
        ApplyGravity();
        _cc.Move((horizontalMove + Vector3.up * _verticalVelocity) * Time.deltaTime);
    }

    private void UpdateCrouch()
    {
        _isCrouching = Input.GetKey(crouchKey);
        float targetHeight = _isCrouching ? crouchHeight : standHeight;
        // Smoothly lerp the controller height so crouch isn't a hard snap.
        _cc.height = Mathf.Lerp(_cc.height, targetHeight, crouchLerpSpeed * Time.deltaTime);
    }

    private Vector3 ComputeMovement()
    {
        // Read WASD explicitly rather than the "Horizontal"/"Vertical" axes.
        // Those legacy axes aggregate keyboard AND joystick input, so any plugged-in
        // stick with axis drift would push the player on its own. Reading keys
        // directly means no controller can ever contribute to movement.
        float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        float z = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        Vector3 input = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1f);
        bool isMoving = input.sqrMagnitude > 0.01f;

        // Sprint is only valid when moving forward, not crouching, and with stamina left.
        bool wantsSprint = Input.GetKey(sprintKey) && isMoving && !_isCrouching && z > 0f;
        bool isSprinting = wantsSprint && _currentStamina > 0f;

        UpdateStamina(isSprinting);

        float speed = _isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);
        UpdateState(isMoving, isSprinting);

        return input * speed;
    }

    private void UpdateStamina(bool isSprinting)
    {
        _currentStamina += (isSprinting ? -staminaDrain : staminaRegen) * Time.deltaTime;
        _currentStamina = Mathf.Clamp(_currentStamina, 0f, maxStamina);
    }

    private void UpdateState(bool isMoving, bool isSprinting)
    {
        if (!isMoving) State = _isCrouching ? MoveState.Crouching : MoveState.Idle;
        else if (_isCrouching) State = MoveState.Crouching;
        else if (isSprinting) State = MoveState.Sprinting;
        else State = MoveState.Walking;
    }

    private void ApplyGravity()
    {
        if (_cc.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = groundedStick; // small downward stick instead of accumulating
        else
            _verticalVelocity += gravity * Time.deltaTime;
    }
}
