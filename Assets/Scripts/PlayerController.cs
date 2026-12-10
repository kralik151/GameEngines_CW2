using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public GameSession game;
    public Transform movementCamera;

    [Header("Movement: metres and seconds")]
    public float walkSpeed = 4.7f;
    public float sprintSpeed = 6f;
    public float gravity = -20f;
    public float jumpHeight = 1.5f;
    public float turnSpeed = 720f;

    [Header("Crouch")]
    public float crouchHeight = 1.1f;
    public float crouchSpeed = 2.5f;
    public Key crouchKey = Key.LeftCtrl;

    [Header("Noise")]
    public float sprintHearingRadius = 7f;
    public float footstepInterval = 0.7f;

    public bool IsSprinting { get; private set; }
    private CharacterController controller;
    private float verticalVelocity;
    private float nextFootstep;
    private float standingHeight;
    private Vector3 standingCenter;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (movementCamera == null && Camera.main != null) movementCamera = Camera.main.transform;
        standingHeight = controller.height;
        standingCenter = controller.center;
    }

    private void Update()
    {
        IsSprinting = false;
        if (game != null && !game.IsPlaying) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return; // No keyboard device: avoid a null reference.

        float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
        float z = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
        // Use the camera's horizontal facing without rotating the player root.
        // This prevents a child camera from turning whenever the player moves.
        Vector3 forward = movementCamera != null ? movementCamera.forward : transform.forward;
        Vector3 right = movementCamera != null ? movementCamera.right : transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
        // ClampMagnitude prevents diagonal input from being faster than straight input.
        Vector3 direction = Vector3.ClampMagnitude(right * x + forward * z, 1f);
        bool wantsToCrouch = keyboard[crouchKey].isPressed || keyboard.cKey.isPressed;
        bool isCrouching = controller.height < standingHeight - 0.01f;
        if (wantsToCrouch || !CanStand())
        {
            SetCrouched(true);
            IsSprinting = false;
        }
        else if (isCrouching)
        {
            SetCrouched(false);
        }
        isCrouching = controller.height < standingHeight - 0.01f;

        IsSprinting = direction.sqrMagnitude > 0.01f
                      && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)
                      && !isCrouching;

        if (keyboard.spaceKey.wasPressedThisFrame && controller.isGrounded && !isCrouching)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = direction * (IsSprinting ? sprintSpeed : (isCrouching ? crouchSpeed : walkSpeed));
        velocity.y = verticalVelocity;
        // CharacterController.Move expects a displacement, not a velocity.
        controller.Move(velocity * Time.deltaTime);

        if (IsSprinting && Time.time >= nextFootstep)
        {
            NoiseBus.Emit(transform.position, sprintHearingRadius);
            nextFootstep = Time.time + footstepInterval;
        }
    }

    private void SetCrouched(bool crouched)
    {
        float targetHeight = crouched ? Mathf.Min(crouchHeight, standingHeight) : standingHeight;
        controller.height = targetHeight;
        controller.center = standingCenter + Vector3.down * ((standingHeight - targetHeight) * 0.5f);
    }

    private bool CanStand()
    {
        if (controller.height >= standingHeight - 0.01f) return true;

        Vector3 bottom = transform.position + Vector3.up * controller.radius;
        Vector3 top = bottom + Vector3.up * (standingHeight - controller.radius * 2f);
        return !Physics.CheckCapsule(bottom, top, controller.radius, ~0,
                                     QueryTriggerInteraction.Ignore);
    }
}
