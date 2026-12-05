using UnityEngine;
using easyInputs;
using UnityEngine.InputSystem;

public class XToRagdoll : MonoBehaviour
{
    public enum InputButton
    {
        X,
        Y,
        A,
        B
    }

    public Rigidbody GorillaPlayer;
    public EasyHand ControllerToUse;
    public InputButton RagdollButton = InputButton.X;
    private bool Ragdolling = false;
    private RigidbodyConstraints StartConstraints;

    void Start()
    {
        if (GorillaPlayer != null)
        {
            StartConstraints = GorillaPlayer.constraints;
        }
    }

    void Update()
    {
        bool HoldingVRButton = GetButtonHeld(RagdollButton, ControllerToUse);
        bool HoldingKey = Keyboard.current.pKey.isPressed;

        if (HoldingVRButton || HoldingKey)
        {
            if (!Ragdolling)
            {
                StartRagdoll();
            }
        }
        else
        {
            if (Ragdolling)
            {
                StopRagdoll();
            }
        }
    }

    void StartRagdoll()
    {
        if (GorillaPlayer != null)
        {
            GorillaPlayer.constraints = RigidbodyConstraints.None;
            Ragdolling = true;
        }
    }

    void StopRagdoll()
    {
        if (GorillaPlayer != null)
        {
            GorillaPlayer.rotation = Quaternion.Euler(0, 0, 0);
            GorillaPlayer.constraints = StartConstraints;
            Ragdolling = false;
        }
    }

    bool GetButtonHeld(InputButton button, EasyHand hand)
    {
        switch (button)
        {
            case InputButton.X:
            case InputButton.A:
                return EasyInputs.GetPrimaryButtonDown(hand);
            case InputButton.Y:
            case InputButton.B:
                return EasyInputs.GetSecondaryButtonDown(hand);
            default:
                return false;
        }
    }
}
