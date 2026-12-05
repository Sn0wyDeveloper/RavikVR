using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class GorillaVibrationManager : MonoBehaviour
{
    public static GorillaVibrationManager instance;

    private void Awake() => instance = this;

    public void VibrateBro(bool isLeftHand, float vibrationStrength, float vibrationDuration)
    {
        if (isLeftHand)
        {
            InputDevice leftHandDevice = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            leftHandDevice.SendHapticImpulse(0, vibrationStrength, vibrationDuration);
        }
        else
        {
            InputDevice rightHandDevice = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            rightHandDevice.SendHapticImpulse(0, vibrationStrength, vibrationDuration);
        }
    }
}