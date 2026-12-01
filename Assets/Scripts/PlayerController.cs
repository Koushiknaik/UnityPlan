using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Components")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;


    [Header("Combat")]
    [SerializeField] private PlayerCombat playerCombat;


    private InputAction movementAction;

    private Vector2 movement;
    private Vector2 lastDirection = Vector2.down;

    private string currentAnimation;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        // Keyboard + Gamepad movement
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
    }

    private void Update()
    {
        ReadInput();

        if (playerCombat != null && playerCombat.IsAttacking)
        {
            movement = Vector2.zero;
            currentAnimation = "";
            return;
        }

        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        rb.MovePosition(
            rb.position + movement * moveSpeed * Time.fixedDeltaTime
        );
    }

    private void ReadInput()
    {
        movement = movementAction.ReadValue<Vector2>();

        movement = Vector2.ClampMagnitude(movement, 1f);

        // Update facing direction
        if (movement.sqrMagnitude > 0.01f)
        {
            if (Mathf.Abs(movement.x) > Mathf.Abs(movement.y))
            {
                lastDirection = movement.x > 0
                    ? Vector2.right
                    : Vector2.left;
            }
            else
            {
                lastDirection = movement.y > 0
                    ? Vector2.up
                    : Vector2.down;
            }
        }
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        string direction;

        if (lastDirection == Vector2.up)
            direction = "Up";
        else if (lastDirection == Vector2.down)
            direction = "Down";
        else if (lastDirection == Vector2.left)
            direction = "Left";
        else
            direction = "Right";

        string animationName = direction +
            (movement.sqrMagnitude > 0.01f
                ? "WalkAnimation"
                : "IdleAnimation");

        if (currentAnimation != animationName)
        {
            animator.Play(animationName);
            currentAnimation = animationName;
        }
    }

    public string GetFacingDirectionName()
    {
        if (lastDirection == Vector2.up)
            return "Up";

        if (lastDirection == Vector2.down)
            return "Down";

        if (lastDirection == Vector2.left)
            return "Left";

        return "Right";
    }
}