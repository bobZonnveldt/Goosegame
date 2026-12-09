using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ThirdPersonMovement : MonoBehaviour
{
    public CharacterController controller;
    public Transform cam;

    public float speed = 6f;
    public float sprintSpeed = 10f;
    public float jumpHeight = 2f; // Jump height
    public float gravity = -9.81f; // Gravitational force

    public float turnSmoothTime = 0.1f;
    float turnSmoothVelocity;

    Vector3 velocity; // Player's velocity in the world space
    bool isGrounded; // Whether the player is grounded
    bool IsJumping; 

    void Start()
    {
    }

    void Update()
    {
        // Check if the player is on the ground
        isGrounded = controller.isGrounded;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 direction = new Vector3(horizontal, 0f, vertical).normalized;

        if (direction.magnitude >= 0.1f)
        {
            float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + cam.eulerAngles.y;
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);

            Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
            controller.Move(moveDir.normalized * speed * Time.deltaTime);
        }

        bool isSprinting = Input.GetKey("left shift");

    if (isSprinting)
    {
        speed = sprintSpeed; // Set sprint speed
    }
    else
    {
        speed = 6f; // Set normal speed
    }

        // Handle jumping
        if (isGrounded)
        {
            velocity.y = -2f; // Reset vertical velocity when grounded

            if (Input.GetKeyDown(KeyCode.Space))
            {
                // Jump when the Jump button is pressed
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                isGrounded = false;
            }
        }
        else
        {
            isGrounded = false;

            if (velocity.y < 0 || IsJumping && velocity.y < 0)
            {
            }
        }

        // Apply gravity
        velocity.y += gravity * Time.deltaTime;

        // Move the player
        controller.Move(velocity * Time.deltaTime);
    }
}


