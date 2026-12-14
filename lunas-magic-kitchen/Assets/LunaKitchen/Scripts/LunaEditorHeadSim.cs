using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

// Editor-only testing without a phone:
//   hold RIGHT mouse + move  = look around
//   LEFT click or SPACE      = Cardboard button (pick up / drop / mix / teleport)
//   hold Q / E               = tilt head (only for old Twist objects)
// Does nothing in builds.
public class LunaEditorHeadSim : MonoBehaviour
{
#if UNITY_EDITOR
    public float mouseSensitivity = 0.15f;
    float yaw, pitch, roll;

    void Start()
    {
        Vector3 e = transform.localEulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
    }

    void LateUpdate()
    {
        Mouse m = Mouse.current;
        Keyboard k = Keyboard.current;
        if (m == null || k == null) return;

        if (m.rightButton.isPressed)
        {
            Vector2 d = m.delta.ReadValue();
            yaw += d.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - d.y * mouseSensitivity, -85f, 85f);
        }
        float target = k.qKey.isPressed ? 30f : k.eKey.isPressed ? -30f : 0f;
        roll = Mathf.MoveTowards(roll, target, 200f * Time.deltaTime);
        transform.localRotation = Quaternion.Euler(pitch, yaw, roll);

        if (m.leftButton.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
        {
            if (CameraInteract.selected && CameraInteract.selected.interactModeOverride == InteractMode.Press)
                CameraInteract.selected.SendMessage("Interact");
            else
                LunaTeleportFloor.TeleportFromGaze();
        }
    }
#endif
}
