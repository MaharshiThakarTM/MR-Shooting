using System;
using UnityEngine;

public class UserInput : MonoBehaviour
{
    [Header("OVR Hands")]
    public OVRHand overHandR;
    public OVRHand overHandL;

    [Header("Joystick")]
    public float joystickThreshold = 0.9f;

    public Action SwipeLeft;
    public Action SwipeRight;
    public Action SwipeForward;
    public Action SwipeBackward;
    public Action ThumbTap;

    private bool joystickConsumed = false;

    private void Update()
    {
        HandleMicroGesture(overHandR);
        HandleMicroGesture(overHandL);
        HandleJoystick();
    }

    void HandleMicroGesture(OVRHand hand)
    {
        if (hand == null) return;

        switch (hand.GetMicrogestureType())
        {
            case OVRHand.MicrogestureType.SwipeLeft: 
                SwipeLeft?.Invoke(); 
                break;
            case OVRHand.MicrogestureType.SwipeRight: 
                SwipeRight?.Invoke(); 
                break;
            case OVRHand.MicrogestureType.SwipeForward: 
                SwipeForward?.Invoke(); 
                break;
            case OVRHand.MicrogestureType.SwipeBackward: 
                SwipeBackward?.Invoke(); 
                break;
            case OVRHand.MicrogestureType.ThumbTap: 
                ThumbTap?.Invoke(); 
                break;
        }
    }

    void HandleJoystick()
    {
        if (OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch) || OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.RTouch))
        {
            ThumbTap?.Invoke();
        }

        Vector2 axisL = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
        Vector2 axisR = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch);
        Vector2 axis = axisL.magnitude >= axisR.magnitude ? axisL : axisR;

        if (axis.magnitude >= joystickThreshold)
        {
            if (!joystickConsumed)
            {
                joystickConsumed = true;

                if (Mathf.Abs(axis.x) >= Mathf.Abs(axis.y))
                {
                    if (axis.x > 0) 
                        SwipeRight?.Invoke();
                    else 
                        SwipeLeft?.Invoke();
                }
                else
                {
                    if (axis.y > 0) 
                        SwipeForward?.Invoke();
                    else 
                        SwipeBackward?.Invoke();
                }
            }
        }
        else
        {
            joystickConsumed = false;
        }
    }
}