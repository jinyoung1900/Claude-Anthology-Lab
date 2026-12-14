using UnityEngine;

public class GlobalTriggerPress : MonoBehaviour
{

    public void Execute()
    {
        // You can create your own custom logic here.

        // Luna kitchen: pressing the button while looking at the floor teleports there (also while carrying an object).
        LunaTeleportFloor.TeleportFromGaze();
    }
}
