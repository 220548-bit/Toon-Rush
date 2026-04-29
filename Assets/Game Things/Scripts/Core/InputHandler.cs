using UnityEngine;

public class InputHandler : MonoBehaviour
{
    [HideInInspector] public float moveInput;
    [HideInInspector] public bool jumpInput;
    [HideInInspector] public bool powerInput;
    [HideInInspector] public bool slideInput;
    
    private void Update()
    {
        // Mobile/Touch Input
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            moveInput = (touch.position.x / Screen.width) * 2f - 1f; // -1 to 1
        }
        else
        {
            // PC Debug Input
            moveInput = Input.GetAxis("Horizontal");
        }
        
        jumpInput = Input.GetButtonDown("Jump");
        powerInput = Input.GetButtonDown("Fire1"); // Left mouse or touch
        slideInput = Input.GetKey(KeyCode.S);
    }
}
