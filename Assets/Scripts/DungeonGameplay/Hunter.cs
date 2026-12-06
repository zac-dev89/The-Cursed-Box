using UnityEngine;
using Mirror;

public struct HunterInput
{
    public float lookInputX;
    public Vector2 movementInput;
    public bool interactKeyDown;
}

public class Hunter : NetworkBehaviour
{
    public Transform FPS_hunterCam;
    public Camera hunterCam;
    
    public void ShouldShowHunterCam(bool show)
    {
        hunterCam.gameObject.SetActive(show);
    }

    public RenderTexture GetHunterFootageRef()
    {
        return hunterCam.targetTexture;
    }

    // PLAYER CONTROLLED
    public void PlayerControlledHunter(HunterInput hunterInput)
    {
        if (GameManager.Instance.gameState != GameState.Dungeon) return;

        Debug.Log(hunterInput.lookInputX);
    }

    // AI CONTROLLED
}
