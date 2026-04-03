using UnityEngine;

namespace ClaudeCode3D.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class Player2_5DController : MonoBehaviour
    {
        [Header("Movement")]
        public float moveSpeed = 6f;
        public float runSpeed = 10f;
        public float jumpForce = 8f;
        public float gravity = -25f;
        public float doubleJumpForce = 6f;

        [Header("Wall Jump")]
        public float wallSlideSpeed = -2f;
        public float wallJumpForce = 7f;
        public LayerMask wallMask;
        public float wallCheckDistance = 0.6f;

        [Header("Dash")]
        public float dashSpeed = 20f;
        public float dashDuration = 0.15f;
        public float dashCooldown = 0.8f;

        CharacterController controller;
        Vector3 velocity;
        bool isGrounded;
        bool canDoubleJump;
        bool isWallSliding;
        bool isDashing;
        float dashTimer;
        float dashCooldownTimer;
        float facingDir = 1f;
        int wallDir;

        // Animation state
        public bool IsRunning { get; private set; }
        public bool IsGrounded => isGrounded;
        public bool IsJumping => !isGrounded && velocity.y > 0;
        public bool IsFalling => !isGrounded && velocity.y < 0;
        public bool IsDashing => isDashing;
        public bool IsWallSliding => isWallSliding;

        void Start()
        {
            controller = GetComponent<CharacterController>();
        }

        void Update()
        {
            isGrounded = controller.isGrounded;
            if (isGrounded && velocity.y < 0)
            {
                velocity.y = -2f;
                canDoubleJump = true;
            }

            if (isDashing)
            {
                dashTimer -= Time.deltaTime;
                if (dashTimer <= 0) isDashing = false;
                controller.Move(new Vector3(facingDir * dashSpeed, 0, 0) * Time.deltaTime);
                return;
            }

            dashCooldownTimer -= Time.deltaTime;

            // Horizontal movement (X axis only for 2.5D)
            float h = Input.GetAxisRaw("Horizontal");
            IsRunning = Mathf.Abs(h) > 0.1f && isGrounded;

            if (h != 0) facingDir = Mathf.Sign(h);

            // Face direction
            if (h != 0)
                transform.rotation = Quaternion.Euler(0, h > 0 ? 0 : 180, 0);

            float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : moveSpeed;
            Vector3 move = new Vector3(h * speed, 0, 0);

            // Wall detection
            wallDir = 0;
            if (Physics.Raycast(transform.position, Vector3.right, wallCheckDistance, wallMask))
                wallDir = 1;
            else if (Physics.Raycast(transform.position, Vector3.left, wallCheckDistance, wallMask))
                wallDir = -1;

            isWallSliding = !isGrounded && wallDir != 0 && h == wallDir && velocity.y < 0;
            if (isWallSliding)
                velocity.y = Mathf.Max(velocity.y, wallSlideSpeed);

            // Jump
            if (Input.GetButtonDown("Jump"))
            {
                if (isGrounded)
                {
                    velocity.y = jumpForce;
                }
                else if (isWallSliding)
                {
                    velocity.y = wallJumpForce;
                    velocity.x = -wallDir * wallJumpForce;
                    facingDir = -wallDir;
                    isWallSliding = false;
                }
                else if (canDoubleJump)
                {
                    velocity.y = doubleJumpForce;
                    canDoubleJump = false;
                }
            }

            // Dash
            if (Input.GetKeyDown(KeyCode.E) && dashCooldownTimer <= 0)
            {
                isDashing = true;
                dashTimer = dashDuration;
                dashCooldownTimer = dashCooldown;
                velocity.y = 0;
                return;
            }

            // Apply gravity
            velocity.y += gravity * Time.deltaTime;

            // Decay wall jump horizontal velocity
            velocity.x = Mathf.MoveTowards(velocity.x, 0, 20f * Time.deltaTime);

            Vector3 finalMove = move + new Vector3(velocity.x, velocity.y, 0);
            controller.Move(finalMove * Time.deltaTime);

            // Lock Z position for 2.5D
            var pos = transform.position;
            pos.z = 0;
            transform.position = pos;
        }
    }
}
