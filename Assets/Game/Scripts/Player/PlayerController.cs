using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Serializable]
    public class OptionalDirections
    {
        public bool upRight;
        public bool upLeft;
        public bool downRight;
        public bool downLeft;
    }

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float runSpeed = 5f;

    [Header("Run Settings")]
    [SerializeField] private bool automaticJoystickRun = true;

    [SerializeField, Range(0.1f, 1f)]
    private float joystickRunThreshold = 0.8f;

    private bool isRunning;

    public bool IsRunning => isRunning;
    [Header("Optional Diagonal Animations")]
    [SerializeField] private bool useEightDirections = true;

    [SerializeField]
    private OptionalDirections idleDirections =
        new OptionalDirections();

    [SerializeField]
    private OptionalDirections walkDirections =
        new OptionalDirections();
    [SerializeField]
    private OptionalDirections runDirections =
    new OptionalDirections();
    [SerializeField]
    private OptionalDirections attackDirections =
        new OptionalDirections();

    [Header("Components")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;

    [Header("Combat")]
    [SerializeField] private PlayerCombat playerCombat;

    private InputAction movementAction;

    private Vector2 movement;
    private Vector2 lastDirection = Vector2.down;

    private static readonly Vector2[] directions =
    {
        Vector2.right,
        new Vector2(1, 1).normalized,
        Vector2.up,
        new Vector2(-1, 1).normalized,
        Vector2.left,
        new Vector2(-1, -1).normalized,
        Vector2.down,
        new Vector2(1, -1).normalized
    };

    private static readonly string[] directionNames =
    {
        "Right",
        "UpRight",
        "Up",
        "UpLeft",
        "Left",
        "DownLeft",
        "Down",
        "DownRight"
    };

    private void Awake()
    {
        if(!GetComponent<TamerWorldDetails>()) gameObject.AddComponent<TamerWorldDetails>();
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (playerCombat == null)
            playerCombat = GetComponent<PlayerCombat>();

        movementAction = new InputAction(
            "Movement",
            InputActionType.Value
        );

        movementAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        movementAction.AddBinding("<Gamepad>/leftStick");
    }

    private void OnEnable()
    {
        movementAction.Enable();
    }

    private void OnDisable()
    {
        movementAction.Disable();

        movement = Vector2.zero;
        isRunning = false;

        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.SetBool("IsRunning", false);
        }
    }
    private void OnDestroy()
    {
        movementAction?.Dispose();
    }

    private void Update()
    {
        if (DialogueUI.Instance != null &&
    DialogueUI.Instance.IsOpen)
        {
            StopMovement();
            return;
        }
        if (playerCombat != null &&
            playerCombat.IsAttacking)
        {
            movement = Vector2.zero;
            return;
        }

        ReadInput();
        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        if (playerCombat != null &&
            playerCombat.IsAttacking)
            return;

        float currentSpeed =
            isRunning ? runSpeed : moveSpeed;
        currentSpeed *= CombatStatus.Move(this);
        rb.MovePosition(
            rb.position +
            movement * currentSpeed * Time.fixedDeltaTime
        );
    }
    public void ResetAfterRespawn()
    {
        movement = Vector2.zero;
        lastDirection = Vector2.down;
        isRunning = false;

        if (animator != null)
        {
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", -1f);

            animator.SetBool("IsMoving", false);
            animator.SetBool("IsRunning", false);
            animator.SetBool("IsAttacking", false);
        }
    }

    private void ReadInput()
    {
        movement = movementAction.ReadValue<Vector2>();

        movement = Vector2.ClampMagnitude(movement, 1f);

        if (movement.sqrMagnitude > 0.01f)
        {
            lastDirection = movement.normalized;

            bool keyboardRun =
                Keyboard.current != null &&
                Keyboard.current.leftShiftKey.isPressed;

            bool joystickRun =
                automaticJoystickRun &&
                movementAction.activeControl != null &&
                movementAction.activeControl.device is Gamepad &&
                movement.magnitude >= joystickRunThreshold;

            isRunning = keyboardRun || joystickRun;
        }
        else
        {
            movement = Vector2.zero;
            isRunning = false;
        }
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        bool isMoving =
            movement.sqrMagnitude > 0.01f;

        OptionalDirections availableDirections;

        if (!isMoving)
        {
            availableDirections = idleDirections;
        }
        else if (isRunning)
        {
            availableDirections = runDirections;
        }
        else
        {
            availableDirections = walkDirections;
        }

        Vector2 animationDirection =
            ResolveDirection(availableDirections);

        SetAnimationDirection(animationDirection);

        animator.SetBool("IsMoving", isMoving);

        animator.SetBool(
            "IsRunning",
            isMoving && isRunning
        );
    }

    private Vector2 ResolveDirection(
        OptionalDirections available)
    {
        float bestDot = float.NegativeInfinity;
        Vector2 bestDirection = Vector2.down;

        for (int i = 0; i < directions.Length; i++)
        {
            if (!IsDirectionAvailable(i, available))
                continue;

            float dot = Vector2.Dot(
                lastDirection,
                directions[i]
            );

            if (dot > bestDot)
            {
                bestDot = dot;
                bestDirection = directions[i];
            }
        }

        return bestDirection;
    }

    private bool IsDirectionAvailable(
        int index,
        OptionalDirections available)
    {
        // Four basic directions are always available.
        if (index % 2 == 0)
            return true;

        if (!useEightDirections || available == null)
            return false;

        switch (index)
        {
            case 1:
                return available.upRight;

            case 3:
                return available.upLeft;

            case 5:
                return available.downLeft;

            case 7:
                return available.downRight;
        }

        return false;
    }

    private void SetAnimationDirection(Vector2 direction)
    {
        if (animator == null)
            return;

        animator.SetFloat("MoveX", direction.x);
        animator.SetFloat("MoveY", direction.y);
    }

    public Vector2 GetAttackDirection()
    {
        return ResolveDirection(attackDirections);
    }

    public void BeginAttackAnimation()
    {
        movement = Vector2.zero;
        isRunning = false;
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (animator == null)
            return;

        SetAnimationDirection(GetAttackDirection());
        AudioManager.Instance?.PlaySound(
    SoundType.PlayerAttack
);
        animator.SetBool("IsMoving", false);
        animator.SetBool("IsRunning", false);
        animator.SetBool("IsAttacking", true);
    }
    public Vector2 GetFacingDirection()
    {
        return lastDirection.normalized;
    }

    public void FaceAttackTarget(Vector2 targetPosition)
    {
        Vector2 direction = targetPosition - rb.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        lastDirection = direction.normalized;

        SetAnimationDirection(GetAttackDirection());
    }
    public void EndAttackAnimation()
    {
        if (animator != null)
            animator.SetBool("IsAttacking", false);

        UpdateAnimation();
    }

    public void StopMovement()
    {
        movement = Vector2.zero;
        isRunning = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (playerCombat == null ||
            !playerCombat.IsAttacking)
        {
            UpdateAnimation();
        }
    }

    public string GetFacingDirectionName()
    {
        Vector2 direction = lastDirection;

        float bestDot = float.NegativeInfinity;
        int bestIndex = 6;

        for (int i = 0; i < directions.Length; i++)
        {
            if (!useEightDirections && i % 2 != 0)
                continue;

            float dot = Vector2.Dot(
                direction,
                directions[i]
            );

            if (dot > bestDot)
            {
                bestDot = dot;
                bestIndex = i;
            }
        }

        return directionNames[bestIndex];
    }
}