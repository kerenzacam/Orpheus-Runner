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
    private InputAction slideAction;

    [SerializeField] private float doubtPerSecond = 10f;

    [Header("Slide")]
    //[SerializeField] private KeyCode slideKey = KeyCode.S;
    //[SerializeField] private KeyCode altSlideKey = KeyCode.DownArrow;
    [SerializeField] private float slideSpeed = 10f;       // faster than running
    [SerializeField] private float slideDuration = 0.5f;   // 10 * 0.5 = 5 units, enough to clear a 3.5-wide overhang
    [SerializeField] private float slideHeight = 0.4f;     // local collider height; at scale 2 that's 0.8 units, under the 1.2 gap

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

        // Remember the normal standing collider so we can restore it after a slide.
        standSize = box.size;
        standOffset = box.offset;

        // Look up our actions from the project-wide Input Actions asset.
        moveAction = InputSystem.actions.FindAction("Player/Move");
        jumpAction = InputSystem.actions.FindAction("Player/Jump");
        slideAction = InputSystem.actions.FindAction("Player/Slide");
    }

    void Update()
    {
        //horizontalInput = Input.GetAxis("Horizontal");
        horizontalInput = moveAction.ReadValue<Vector2>().x;

        // No jumping mid-slide (you'd hit the overhang anyway).
        //bool jumpPressed = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        bool jumpPressed = jumpAction.WasPressedThisFrame();
        if (jumpPressed && !isJumping && !isSliding)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpPower);
            isJumping = true;
        }

        // Slide: only on the ground and only while actually moving.
        //bool slidePressed = Input.GetKeyDown(slideKey) || Input.GetKeyDown(altSlideKey);
        bool slidePressed = slideAction.WasPressedThisFrame();
        if (slidePressed && !isJumping && !isSliding && Mathf.Abs(horizontalInput) > 0.1f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpPower);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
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