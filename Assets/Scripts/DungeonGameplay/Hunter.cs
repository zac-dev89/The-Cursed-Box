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

    public float hunterHeight = 1f;
    
    public void ShouldShowHunterCam(bool show)
    {
        hunterCam.gameObject.SetActive(show);
    }

    public RenderTexture GetHunterFootageRef()
    {
        return hunterCam.targetTexture;
    }

    // PLAYER CONTROLLED
    #region Player Controlling Hunter
    public void PlayerControlledHunter(HunterInput hunterInput)
    {
        if (GameManager.Instance.gameState != GameState.Dungeon) return;

        HunterLookAround(hunterInput.lookInputX);
    }

    private void HunterLookAround(float lookXInput)
    {
        // Get current camera rotation
        Vector3 lookRot = FPS_hunterCam.localEulerAngles;

        lookRot.x = Mathf.DeltaAngle(0f, lookRot.x);
        lookRot.y = Mathf.DeltaAngle(0f, lookRot.y);

        // Apply mouse input
        lookRot.y += lookXInput * Controls.sensX * -1f;

        // Clamp pitch
        lookRot.x = Mathf.Clamp(lookRot.x, -80f, 80f);

        // Transfer camera yaw to player
        float playerYaw = transform.eulerAngles.y + lookRot.y;

        transform.rotation = Quaternion.Euler(0f, playerYaw, 0f);

        // Reset local yaw after transferring it to the player
        FPS_hunterCam.localRotation = Quaternion.Euler(
            lookRot.x,
            0f,
            0f // currentCameraTilt
        );
    }

    #endregion
    // AI CONTROLLED
}
