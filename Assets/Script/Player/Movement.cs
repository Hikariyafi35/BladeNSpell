using UnityEngine;

public class Movement : MonoBehaviour
{
    public float speed = 5f;
    public Rigidbody2D rb;
    private Vector2 input;
    Animator anim;
    public Vector2 lastMoveDirection = Vector2.right;
    private bool facingLeft = true;
    public Transform aim;
    public bool isWalking = false;
    public bool isDead = false;
    public bool isGameOver = false;

    [Header("Movement Juice")]
    [SerializeField] private float footstepPuffInterval = 0.24f;
    private float footstepTimer;
    private Character character;

    private void Start()
    {
        anim = GetComponent<Animator>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        character = GetComponent<Character>();
        if (lastMoveDirection == Vector2.zero) lastMoveDirection = Vector2.right;
    }

    private void Update()
    {
        if (isDead || isGameOver)
        {
            input = Vector2.zero;
            isWalking = false;
        }
        else
        {
            ProcessInput();
        }

        Animate();

        if ((input.x < 0 && !facingLeft) || (input.x > 0 && facingLeft))
        {
            Flip();
        }

        if (isWalking && !isDead && !isGameOver)
        {
            footstepTimer += Time.deltaTime;
            if (footstepTimer >= footstepPuffInterval)
            {
                footstepTimer = 0f;
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.SpawnFootstepPuff(transform.position + new Vector3(0f, -0.45f, 0f));
                }
            }
        }
    }

    private void FixedUpdate()
    {
        if (!isDead && !isGameOver)
        {
            float mult = character != null ? character.moveSpeedMultiplier : 1f;
            rb.linearVelocity = input * (speed * mult);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (isWalking && !isDead && !isGameOver)
        {
            UpdateAimDirection(input);
        }
    }

    private void ProcessInput()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        if (moveX == 0 && moveY == 0 && (input.x != 0 || input.y != 0))
        {
            isWalking = false;
            lastMoveDirection = input;
            UpdateAimDirection(lastMoveDirection);
        }
        else if (moveX != 0 || moveY != 0)
        {
            isWalking = true;
        }

        input.x = moveX;
        input.y = moveY;
        input.Normalize();

        if (input.sqrMagnitude > 0.01f)
        {
            lastMoveDirection = input;
        }
    }

    private void Animate()
    {
        if (anim == null) return;
        anim.SetFloat("MoveX", input.x);
        anim.SetFloat("MoveY", input.y);
        anim.SetFloat("MoveMagnitude", input.magnitude);
        anim.SetFloat("LastMoveX", lastMoveDirection.x);
        anim.SetFloat("LastMoveY", lastMoveDirection.y);
    }

    private void Flip()
    {
        Vector3 scale = transform.localScale;

        if (input.x > 0)
        {
            scale.x = -Mathf.Abs(scale.x);
            facingLeft = false;
        }
        else if (input.x < 0)
        {
            scale.x = Mathf.Abs(scale.x);
            facingLeft = true;
        }

        transform.localScale = scale;
    }

    private void UpdateAimDirection(Vector2 direction)
    {
        if (aim == null || direction == Vector2.zero) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (facingLeft)
        {
            angle += 180f;
        }

        aim.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    public void SetDead(bool value)
    {
        isDead = value;
    }

    public void SetGameOver(bool value)
    {
        isGameOver = value;
    }
}
