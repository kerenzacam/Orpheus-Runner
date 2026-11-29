using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerScript : MonoBehaviour
{
    private float horizontalInput;
    private float moveSpeed = 7f;
    private float jumpPower = 8f;
    private bool isFacingRight = true;
    private bool isJumping = false;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;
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

    private bool isSliding = false;
    private float slideTimer = 0f;
    private BoxCollider2D box;
    private Vector2 standSize;
    private Vector2 standOffset;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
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

    // Update is called once per frame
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
            StartSlide();
        }

        if (isSliding)
        {
            slideTimer -= Time.deltaTime;
            // Only stand back up once the timer is done AND there's room above our head,
            // so the player never gets stuck inside an overhang.
            if (slideTimer <= 0f && CanStandUp())
            {
                EndSlide();
            }
        }
        else
        {
            FlipSprite();   // can't turn around mid-slide
        }

        float xSpeed = rb.linearVelocity.x;
        anim.SetFloat("Speed", Mathf.Abs(xSpeed));
        anim.SetBool("IsJumping", isJumping);
        anim.SetBool("IsSliding", isSliding);

        if (!isFacingRight && doubtMeter != null)
        {
            doubtMeter.AddDoubt(doubtPerSecond * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (isSliding)
        {
            float dir = isFacingRight ? 1f : -1f;
            rb.linearVelocity = new Vector2(dir * slideSpeed, rb.linearVelocity.y);
        }
        else
        {
            rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, rb.linearVelocity.y);
        }
    }

    void StartSlide()
    {
        isSliding = true;
        slideTimer = slideDuration;

        // Shrink the collider but keep its bottom on the floor.
        float bottom = standOffset.y - standSize.y / 2f;
        box.size = new Vector2(standSize.x, slideHeight);
        box.offset = new Vector2(standOffset.x, bottom + slideHeight / 2f);
    }

    void EndSlide()
    {
        isSliding = false;
        box.size = standSize;
        box.offset = standOffset;
    }

    bool CanStandUp()
    {
        // Check the space the standing collider would take up (minus a sliver at the
        // bottom so the floor doesn't count) for anything solid.
        Vector2 scale = new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        Vector2 size = Vector2.Scale(standSize, scale);
        size.y -= 0.1f;
        Vector2 center = (Vector2)transform.position + Vector2.Scale(standOffset, scale) + Vector2.up * 0.05f;

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (hit == box || hit.isTrigger) continue;
            if (hit.usedByEffector) continue;   // one-way platforms don't block standing up
            return false;
        }
        return true;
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

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.GetContact(0).normal.y > 0.5f)
            isJumping = false;
    }
}
