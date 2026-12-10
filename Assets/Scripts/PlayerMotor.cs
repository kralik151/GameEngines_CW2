using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(0)]
public class PlayerMotor : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private CharacterController ctrl;
    [SerializeField] private Animator animator;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private Transform movementCamera;
    [SerializeField] private Transform visual;
    [SerializeField] private float visualYawOffset = 90f;
    [SerializeField] private float cameraDistance = 0.5f;
    [SerializeField] private float cameraHeight = 2f;
    [SerializeField] private float cameraPitch = 25f;

    [Header("Movement (metres and seconds)")]
    [SerializeField, Min(0f)] private float walkSpeed = 4.7f;
    [SerializeField, Min(0f)] private float runSpeed = 6f;
    [SerializeField, Min(0f)] private float turnSpeed = 180f;
    [SerializeField] private float gravity = -20f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.5f;
    [SerializeField, Min(0f)] private float sprintHearingRadius = 7f;
    [SerializeField, Min(0f)] private float footstepInterval = 0.7f;

    [Header("Crouch")]
    [SerializeField, Min(0.1f)] private float crouchHeight = 1.1f;
    [SerializeField, Min(0f)] private float crouchSpeed = 2.5f;
    [SerializeField] private Key crouchKey = Key.LeftCtrl;
    [SerializeField] private bool preventStandingUnderCeiling = false;

    public bool MovementLocked { get; set; }
    public float CurrentSpeed { get; private set; }
    public bool IsCrouching { get; private set; }
    public Animator Animator => animator;
    public Camera GameplayCamera => gameplayCamera;

    private float verticalSpeed;
    private float standingHeight;
    private Vector3 standingCenter;
    private float nextFootstep;
    private bool crouchLoopStarted;
    private bool warnedMissingKeyboard;
    private static readonly int SpeedId = UnityEngine.Animator.StringToHash("Speed");
    private static readonly int CrouchStartId = UnityEngine.Animator.StringToHash("CrouchStart");
    private static readonly int IsCrouchingId = UnityEngine.Animator.StringToHash("IsCrouching");

    private void Reset()
    {
        ctrl = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        if (Camera.main != null) movementCamera = Camera.main.transform;
    }

    private void Awake()
    {
        if (ctrl == null) ctrl = GetComponent<CharacterController>();
        PlayerController legacyController = GetComponent<PlayerController>();
        if (legacyController != null) legacyController.enabled = false;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (gameplayCamera == null) gameplayCamera = GetComponentInChildren<Camera>(true);
        if (gameplayCamera != null)
        {
            movementCamera = gameplayCamera.transform;
            gameplayCamera.enabled = true;
            gameplayCamera.tag = "MainCamera";
            foreach (Camera sceneCamera in FindObjectsOfType<Camera>())
            {
                if (sceneCamera != gameplayCamera && sceneCamera.CompareTag("MainCamera"))
                    sceneCamera.enabled = false;
            }
        }
        else if (movementCamera == null && Camera.main != null)
        {
            movementCamera = Camera.main.transform;
        }
        if (visual == null && animator != null) visual = animator.transform;

        if (visual != null)
        {
            Vector3 visualAngles = visual.localEulerAngles;
            visual.localRotation = Quaternion.Euler(visualAngles.x,
                                                     visualAngles.y + visualYawOffset,
                                                     visualAngles.z);
        }

        standingHeight = ctrl.height;
        standingCenter = ctrl.center;
        AlignVisualToController();

        if (movementCamera != null)
        {
            movementCamera.localPosition = new Vector3(0f, cameraHeight, -cameraDistance);
            float initialYaw = movementCamera.localEulerAngles.y;
            if (initialYaw > 180f) initialYaw -= 360f;
            if (Mathf.Abs(initialYaw) > 0.01f)
            {
                transform.Rotate(Vector3.up, initialYaw, Space.Self);
            }
            movementCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
        else
        {
            Debug.LogError("PlayerMotor requires a camera on the player prefab or an assigned movement camera.", this);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || ctrl == null || !ctrl.enabled) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null && !warnedMissingKeyboard)
        {
            Debug.LogWarning("No keyboard device is available to PlayerMotor. Check the active Input System and connected devices.", this);
            warnedMissingKeyboard = true;
        }
        float forwardInput = 0f;
        float turnInput = 0f;
        bool running = false;
        bool wantsToCrouch = IsCrouching;
        GameSettings settings = GameSettings.Instance;
        Key forwardKey = settings != null ? settings.ForwardKey : Key.W;
        Key backwardKey = settings != null ? settings.BackwardKey : Key.S;
        if (!MovementLocked && !PanelInputBlocker.IsBlocking && keyboard != null)
        {
            bool leftTurnPressed = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool rightTurnPressed = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            if (settings != null && settings.LeftHandedMode)
            {
                leftTurnPressed |= keyboard.kKey.isPressed;
                rightTurnPressed |= keyboard.semicolonKey.isPressed;
            }
            turnInput = (rightTurnPressed ? 1f : 0f) - (leftTurnPressed ? 1f : 0f);
            forwardInput = (keyboard[forwardKey].isPressed || keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                          - (keyboard[backwardKey].isPressed || keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
            running = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            wantsToCrouch = keyboard[crouchKey].isPressed || keyboard.cKey.isPressed;

            if (keyboard.spaceKey.wasPressedThisFrame && ctrl.isGrounded && !IsCrouching)
                verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        if (turnInput != 0f)
            transform.Rotate(Vector3.up, turnInput * turnSpeed * dt, Space.Self);

        UpdateCrouch(wantsToCrouch);

        Vector3 forward = movementCamera != null ? movementCamera.forward : transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 direction = forward * Mathf.Clamp(forwardInput, -1f, 1f);
        float requestedSpeed = IsCrouching ? crouchSpeed : (running ? runSpeed : walkSpeed);

        if (ctrl.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed += gravity * dt;

        Vector3 before = transform.position;
        Vector3 velocity = direction * requestedSpeed + Vector3.up * verticalSpeed;
        ctrl.Move(velocity * dt);

        Vector3 travelled = transform.position - before;
        travelled.y = 0f;
        CurrentSpeed = travelled.magnitude / dt;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetFloat(SpeedId, CurrentSpeed, 0.10f, dt);
            AdvanceCrouchStartAnimation();
        }

        if (running && direction.sqrMagnitude > 0.001f && Time.time >= nextFootstep)
        {
            NoiseBus.Emit(transform.position, sprintHearingRadius);
            nextFootstep = Time.time + footstepInterval;
        }
    }

    private void AlignVisualToController()
    {
        if (visual == null) return;

        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds visualBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            visualBounds.Encapsulate(renderers[i].bounds);

        float controllerBottom = transform.position.y + ctrl.center.y - ctrl.height * 0.5f;
        visual.position += Vector3.up * (controllerBottom - visualBounds.min.y);
    }

    private void UpdateCrouch(bool wantsToCrouch)
    {
        if (wantsToCrouch || !CanStand())
        {
            SetCrouched(true);
        }
        else if (IsCrouching)
        {
            SetCrouched(false);
        }
    }

    private void SetCrouched(bool crouched)
    {
        if (IsCrouching == crouched) return;

        IsCrouching = crouched;
        crouchLoopStarted = !crouched;
        float targetHeight = crouched ? Mathf.Min(crouchHeight, standingHeight) : standingHeight;
        ctrl.height = targetHeight;
        ctrl.center = standingCenter + Vector3.down * ((standingHeight - targetHeight) * 0.5f);

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool(IsCrouchingId, crouched);
            if (crouched) animator.SetTrigger(CrouchStartId);
        }
    }

    private void AdvanceCrouchStartAnimation()
    {
        if (!IsCrouching || crouchLoopStarted) return;

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        bool isCrouchStart = state.IsName("CrouchStart") || state.IsName("Base Layer.CrouchStart");
        if (!isCrouchStart || state.normalizedTime < 0.95f) return;

        animator.CrossFade("Base Layer.CrouchLocomotion", 0.05f);
        crouchLoopStarted = true;
    }

    private bool CanStand()
    {
        if (!preventStandingUnderCeiling) return true;
        if (!IsCrouching || ctrl.height >= standingHeight - 0.01f) return true;

        float checkRadius = Mathf.Max(0.01f, ctrl.radius - 0.02f);
        float endpointOffset = standingHeight * 0.5f - checkRadius;
        Vector3 standingCenterWorld = transform.TransformPoint(standingCenter);
        Vector3 bottom = standingCenterWorld + Vector3.down * endpointOffset;
        Vector3 top = standingCenterWorld + Vector3.up * endpointOffset;
        float standingBottom = standingCenterWorld.y - standingHeight * 0.5f;
        Collider[] hits = Physics.OverlapCapsule(bottom, top, checkRadius, ~0,
                                                 QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            if (hit == ctrl || hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            // The floor supports the player but does not block the standing space.
            if (hit.bounds.max.y <= standingBottom + 0.05f)
                continue;

            return false;
        }

        return true;
    }

    private void OnDisable()
    {
        CurrentSpeed = 0f;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetFloat(SpeedId, 0f);
            animator.SetBool(IsCrouchingId, false);
            animator.ResetTrigger(CrouchStartId);
        }
    }
}
