using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private Transform _playerOrigin; // The root of your VR rig
    [SerializeField] private Transform _playerEyes;   // The CenterEyeAnchor

    [Header("Hand Transforms")]
    [SerializeField] private Transform _leftHand;
    [SerializeField] private Transform _rightHand;

    [Header("Movement Settings")]
    [SerializeField] private float _walkSpeed = 3.0f;
    [SerializeField] private float _rotationSpeed = 100.0f;
    [SerializeField] private float _flightForce = 60.0f;
    [SerializeField] private float _gravity = 9.81f;

    [Header("Physics Damping")]
    [Tooltip("Damping for flight. Lower values (e.g., 0.95) feel like flying through water.")]
    [SerializeField][Range(0, 1)] private float _airDrag = 0.98f;
    [Tooltip("Damping when on the ground to stop quickly.")]
    [SerializeField][Range(0, 1)] private float _groundDrag = 0.9f;

    private Vector3 _velocity;

    private void Awake()
    {
        if (_characterController == null) _characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        // 1. Handle Head-to-Capsule Synchronization
        //SyncCapsuleWithHead();

        // 2. Handle Continuous Rotation (Right Joystick)
        HandleRotation();

        // 3. Process Physics and Locomotion
        HandleMovement();
    }

    private void HandleRotation()
    {
        // Right Thumbstick X axis for rotation
        Vector2 rotateInput = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch);

        if (Mathf.Abs(rotateInput.x) > 0.1f)
        {
            _playerOrigin.Rotate(0, rotateInput.x * _rotationSpeed * Time.deltaTime, 0);
        }
    }

    private void HandleMovement()
    {
        float dt = Time.deltaTime;

        float leftGrab = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, OVRInput.Controller.LTouch);
        float rightGrab = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, OVRInput.Controller.RTouch);

        bool isThrusting = leftGrab > 0.05f || rightGrab > 0.05f;

        float currentMultiplier = 1f;
        float targetMultiplier = 1f;
        float smoothSpeed = 25f;
        Vector2 leftJoystickInput = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);

        if (OVRInput.Get(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch))
            targetMultiplier = 2f;
        else
            targetMultiplier = 1f;

        currentMultiplier = Mathf.Lerp(currentMultiplier, targetMultiplier, Time.deltaTime * smoothSpeed);

        leftJoystickInput *= currentMultiplier;
        Vector3 moveDir = (transform.forward * leftJoystickInput.y + transform.right * leftJoystickInput.x);

        if (isThrusting)
        {
            Vector3 leftThrust = Vector3.up * leftGrab * _flightForce;
            Vector3 rightThrust = Vector3.up * rightGrab * _flightForce;

            _velocity += (leftThrust + rightThrust) * dt;
        }

        if (_characterController.isGrounded)
        {
            if (leftJoystickInput.sqrMagnitude > 0.01f)
            {
                _characterController.Move(moveDir * _walkSpeed * dt);
            }
            _velocity *= _groundDrag;
        }
        else
        {            
            _velocity += (moveDir * _flightForce) * dt;

            Vector3 horizontalVelocity = new Vector3(_velocity.x, 0, _velocity.z);
            horizontalVelocity *= _airDrag;

            _velocity.x = horizontalVelocity.x;
            _velocity.z = horizontalVelocity.z;
            _velocity.y -= _gravity * dt;
            if (_velocity.y > 0)
            {
                _velocity.y *= _airDrag;
            }
        }
        _characterController.Move(_velocity * dt);
    }

    private void SyncCapsuleWithHead()
    {
        Vector3 headPosition = _playerEyes.position;
        // Project head offset onto XZ plane
        Vector3 headOffset = headPosition - _characterController.transform.position;
        headOffset.y = 0;

        if (headOffset.sqrMagnitude > 0.001f)
        {
            _characterController.Move(headOffset);
        }
    }
}