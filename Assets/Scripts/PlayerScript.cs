using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerScript : MonoBehaviour
{
    private float horizontalInput;
    private float moveSpeed = 7f;
    private bool isFacingRight = true;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;
    private BoxCollider2D box;
    private DoubtMeter doubtMeter;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction attackAction;

    [SerializeField] private float doubtPerSecond = 10f;

    [Header("Jump")]
    [SerializeField] private float jumpPower = 13f;         // with gravityScale 3: full jump peaks ~2.9 units
    [SerializeField] private float gravityScale = 3f;       // heavier = snappier, less floaty
    [SerializeField] private float fallMultiplier = 1.5f;   // fall faster than you rise
    [SerializeField] private float lowJumpMultiplier = 2f;  // release jump early = short hop
    [SerializeField] private float maxFallSpeed = 20f;
    [SerializeField] private float coyoteTime = 0.1f;       // can still jump just after running off an edge
    [SerializeField] private float jumpBufferTime = 0.1f;   // jump pressed just before landing still counts

    // How high a full (held) jump goes, from the current Inspector values.
    public float MaxJumpHeight => jumpPower * jumpPower / (2f * -Physics2D.gravity.y * gravityScale);

    private bool isGrounded;
    private bool jumpHeld;
    private float coyoteTimer;
    private float jumpBufferTimer;

    void Start()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        doubtMeter = FindFirstObjectByType<DoubtMeter>();

        rb.gravityScale = gravityScale;

        // Zero friction so the player can't stick to the side of a hurdle.
        rb.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

        // Look up our actions from the project-wide Input Actions asset.
        moveAction = InputSystem.actions.FindAction("Player/Move");
        jumpAction = InputSystem.actions.FindAction("Player/Jump");
        attackAction = InputSystem.actions.FindAction("Player/Attack");   // left mouse button
    }

    void Update()
    {
        horizontalInput = moveAction.ReadValue<Vector2>().x;
        isGrounded = CheckGrounded();

        // Coyote time + jump buffer make jumps feel forgiving instead of eating inputs.
        coyoteTimer = isGrounded ? coyoteTime : coyoteTimer - Time.deltaTime;

        bool jumpPressed = jumpAction.WasPressedThisFrame();
        jumpHeld = jumpAction.IsPressed();
        jumpBufferTimer = jumpPressed ? jumpBufferTime : jumpBufferTimer - Time.deltaTime;

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpPower);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        // Attack on mouse click. Only on the ground and not mid-attack, so clicks
        // don't pile up and fire later (e.g. right after landing from a jump).
        if (attackAction.WasPressedThisFrame() && isGrounded && !IsAttacking())
        {
            anim.SetTrigger("Attack");
        }

        FlipSprite();

        anim.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
        anim.SetBool("IsJumping", !isGrounded);

        if (!isFacingRight && doubtMeter != null)
        {
            doubtMeter.AddDoubt(doubtPerSecond * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        Vector2 v = rb.linearVelocity;
        v.x = horizontalInput * moveSpeed;

        // Snappier arc: extra gravity on the way down, and when jump is released early.
        float g = Physics2D.gravity.y * rb.gravityScale * Time.fixedDeltaTime;
        if (v.y < 0f)
            v.y += g * (fallMultiplier - 1f);
        else if (v.y > 0f && !jumpHeld)
            v.y += g * (lowJumpMultiplier - 1f);

        v.y = Mathf.Max(v.y, -maxFallSpeed);
        rb.linearVelocity = v;
    }

    bool IsAttacking()
    {
        return anim.GetCurrentAnimatorStateInfo(0).IsName("Attack");
    }

    bool CheckGrounded()
    {
        // Cast the collider a tiny bit downward and look for something we're standing ON
        // (upward-facing surface), so touching a wall's side never counts as ground.
        Bounds b = box.bounds;
        Vector2 size = new Vector2(b.size.x * 0.9f, b.size.y);
        foreach (RaycastHit2D hit in Physics2D.BoxCastAll(b.center, size, 0f, Vector2.down, 0.05f))
        {
            if (hit.collider == box || hit.collider.isTrigger) continue;
            if (hit.normal.y > 0.5f) return true;
        }
        return false;
    }

    void FlipSprite()
    {
        if (isFacingRight && horizontalInput < 0f || !isFacingRight && horizontalInput > 0f)
        {
            isFacingRight = !isFacingRight;
            Vector3 ls = transform.localScale;
            ls.x *= -1f;
            transform.localScale = ls;
        }
    }
}