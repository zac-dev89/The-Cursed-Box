using UnityEngine;

public class HunterAnimController : MonoBehaviour
{
    public Hunter hunterRef;

    public void FinishedDestroyingGap()
    {
        hunterRef.ServerFinishedDestroyingGap();
    }
}
