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
    [Header("Main References")]
    public Transform FPS_hunterCam;
    public CharacterController hunterCC;
    public Camera hunterCam;

    [Header("Hunter Movement")]
    public float hunterSpeed = 10f;
    public float hunterAcceleration = 15f;
    public float hunterDeceleration = 17f;
    public float hunterGravity = -20f;

    public float hunterHeight = 1f;

    [Header("Hunter State")]
    [SyncVar] public bool isDestroyingGap;

    private void Start()
    {
        //if (isLocalPlayer) // DEBUGGING ONLY
        //{
        //    ShouldShowHunterCam(true);
        //    Cursor.lockState = CursorLockMode.Locked;
        //    Cursor.visible = false;
        //}
    }
    private void Update()
    {
        //if (isLocalPlayer)
        //{
        //    // DEBUGGING ONLY
        //    HunterInput curr_hunterInput = new HunterInput();
        //    curr_hunterInput.interactKeyDown = Input.GetKeyDown(Controls.primaryInteraction);
        //    curr_hunterInput.lookInputX = Input.GetAxisRaw("Mouse X");
        //    curr_hunterInput.movementInput = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        //
        //    DEBUG_PlayerControlledHunter(curr_hunterInput);
        //}
    }

    public void ShouldShowHunterCam(bool show)
    {
        hunterCam.gameObject.SetActive(show);
    }

    public RenderTexture GetHunterFootageRef()
    {
        return hunterCam.targetTexture;
    }

    // PLAYER CONTROLLEDsddefre
    #region Player Controlling Hunter
    [Header("Player Hunter Movement")]
    Vector3 inputDirection;
    Vector3 dungeonHunterVelocity;

    public void PlayerControlledHunter(HunterInput hunterInput)
    {
        if (GameManager.Instance.gameState != GameState.Dungeon) return;

        HunterLookAround(hunterInput.lookInputX);
        HunterMovement(hunterInput.movementInput);
    }

    private void DEBUG_PlayerControlledHunter(HunterInput hunterInput)
    {
        HunterLookAround(hunterInput.lookInputX);
        HunterMovement(hunterInput.movementInput);
    }

    private void HunterLookAround(float lookXInput)
    {
        // Get current camera rotation
        Vector3 lookRot = FPS_hunterCam.localEulerAngles;

        lookRot.x = Mathf.DeltaAngle(0f, lookRot.x);
        lookRot.y = Mathf.DeltaAngle(0f, lookRot.y);

        // Apply mouse input
        lookRot.y += lookXInput * Controls.sensX;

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

    private void HunterMovement(Vector2 movementInput)
    {
        // Get movement direction relative to player facing.
        inputDirection = transform.right * movementInput.x + transform.forward * movementInput.y;
        inputDirection = Vector3.ClampMagnitude(inputDirection, 1f);

        // Current horizontal velocity.
        Vector3 currentHorizontalVelocity = new Vector3(
            dungeonHunterVelocity.x,
            0f,
            dungeonHunterVelocity.z
        );

        // Desired horizontal velocity.
        Vector3 targetHorizontalVelocity =
            inputDirection * hunterSpeed;

        // Use separate acceleration and stopping speeds.
        float acceleration = inputDirection.sqrMagnitude > 0.01f
            ? hunterAcceleration
            : hunterDeceleration;

        // Smooth velocity directly toward the target.
        Vector3 newHorizontalVelocity = Vector3.MoveTowards(
            currentHorizontalVelocity,
            targetHorizontalVelocity,
            acceleration * Time.deltaTime
        );

        dungeonHunterVelocity.x = newHorizontalVelocity.x;
        dungeonHunterVelocity.z = newHorizontalVelocity.z;

        // Gravity.
        if (hunterCC.isGrounded && dungeonHunterVelocity.y < 0f)
        {
            dungeonHunterVelocity.y = -2f;
        }
        else
        {
            dungeonHunterVelocity.y += hunterGravity * Time.deltaTime;
        }

        // Apply movement.
        hunterCC.Move(dungeonHunterVelocity * Time.deltaTime);
    }
    #endregion
    // AI CONTROLLED
}
