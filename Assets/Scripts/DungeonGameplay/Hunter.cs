using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

public struct HunterInput
{
    public Vector2 lookInput;
    public Vector2 movementInput;
    public bool interactKeyDown;
}

public class Hunter : NetworkBehaviour
{
    [Header("Main References")]
    public Transform FPS_hunterCam;
    public CharacterController hunterCC;
    public Camera hunterCam;
    public Animator hunterAnimController;

    [Header("Hunter Movement")]
    public float hunterSpeed = 10f;
    public float hunterAcceleration = 15f;
    public float hunterDeceleration = 17f;
    public float hunterGravity = -20f;

    public float hunterHeight = 1f;

    [Header("Hunter Interaction")]
    public LayerMask whatIsInteractable;
    public float hunterInteractDist = 2.5f;
    private bool hasHunterInteractHit;
    RaycastHit hunterInteract;
     

    [Header("Hunter State")]
    [SyncVar] public NetworkIdentity controllingPlayer;
    [SyncVar] public bool isDestroyingGap;
    NetworkIdentity SERVER_CurrentGap;

    [Header("Destroying Gaps")]
    public float initialDestroyGapTransitionTime = 0.2f;

    private void Start()
    {
        if (isLocalPlayer) // DEBUGGING ONLY
        {
            hunterCC.enabled = true;
            ShouldShowHunterCam(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
    private void Update()
    {
        if (isLocalPlayer)
        {
            // DEBUGGING ONLY
            HunterInput curr_hunterInput = new HunterInput();
            curr_hunterInput.interactKeyDown = Input.GetKeyDown(Controls.primaryInteraction);
            curr_hunterInput.lookInput = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            curr_hunterInput.movementInput = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        
            DEBUG_PlayerControlledHunter(curr_hunterInput);
        }
    }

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
    [Header("Player Hunter Movement")]
    Vector3 inputDirection;
    Vector3 dungeonHunterVelocity;

    public void PlayerControlledHunter(HunterInput hunterInput)
    {
        if (GameManager.Instance.gameState != GameState.Dungeon) return;
        if (!hunterCC.enabled) return;
        if (IsDungeonHunterFrozen()) return;

        HunterLookAround(hunterInput.lookInput);
        HunterMovement(hunterInput.movementInput);

        InteractionCheck();

        if (hunterInput.interactKeyDown && hasHunterInteractHit)
        {
            TryHunterInteract(hunterInteract, FPS_hunterCam.position, FPS_hunterCam.forward);
        }
    }

    private void DEBUG_PlayerControlledHunter(HunterInput hunterInput)
    {
        if (IsDungeonHunterFrozen()) return;

        HunterLookAround(hunterInput.lookInput);
        HunterMovement(hunterInput.movementInput);

        InteractionCheck();

        if (hunterInput.interactKeyDown && hasHunterInteractHit)
        {
            TryHunterInteract(hunterInteract, FPS_hunterCam.position, FPS_hunterCam.forward);
        }
    }

    private void HunterLookAround(Vector2 lookInput)
    {
        // Get current camera rotation
        Vector3 lookRot = FPS_hunterCam.localEulerAngles;

        lookRot.x = Mathf.DeltaAngle(0f, lookRot.x);
        lookRot.y = Mathf.DeltaAngle(0f, lookRot.y);

        // Apply mouse input
        lookRot.y += lookInput.x * Controls.sensX;
        lookRot.x += -lookInput.y * Controls.sensY;

        // Clamp pitch
        lookRot.x = Mathf.Clamp(lookRot.x, 0f, 50f);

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


    private void InteractionCheck()
    {
        hasHunterInteractHit = Physics.Raycast(FPS_hunterCam.position, FPS_hunterCam.forward, out hunterInteract, hunterInteractDist, whatIsInteractable);
    }

    private void TryHunterInteract(RaycastHit interactHit, Vector3 origin, Vector3 direction)
    {
        Interactable tempInteractable = hunterInteract.collider.GetComponent<Interactable>();
        InteractablePassOver tempInteractablePassOver = hunterInteract.collider.GetComponent<InteractablePassOver>();

        if (tempInteractable != null && tempInteractable.CanInteract(hunterInteract.collider.gameObject, this.netIdentity).canInteract)
        {
            // CMD Interact
            CmdTryHunterInteract(origin, direction);
        }
        else if (tempInteractablePassOver != null && tempInteractablePassOver.GetInteractableTarget().CanInteract(hunterInteract.collider.gameObject, this.netIdentity).canInteract)
        {
            // CMD Interact Passover
            CmdTryHunterInteract(origin, direction);
        }
    }
    [Command]
    private void CmdTryHunterInteract(Vector3 origin, Vector3 direction)
    {
        RaycastHit serverInteractHit;
        bool hasServerInteractHit = Physics.Raycast(origin, direction, out serverInteractHit, 100f, whatIsInteractable);

        if (!hasServerInteractHit) return;

        Interactable tempInteractable = serverInteractHit.collider.GetComponent<Interactable>();
        InteractablePassOver tempInteractablePassOver = serverInteractHit.collider.GetComponent<InteractablePassOver>();

        if (tempInteractable != null && tempInteractable.CanInteract(serverInteractHit.collider.gameObject, this.netIdentity).canInteract)
        {
            // Interact
            tempInteractable.ServerInteract(serverInteractHit.collider.gameObject, this.netIdentity);
        }
        else if (tempInteractablePassOver != null && tempInteractablePassOver.GetInteractableTarget().CanInteract(serverInteractHit.collider.gameObject, this.netIdentity).canInteract)
        {
            // Interact Passover
            tempInteractablePassOver.GetInteractableTarget().ServerInteract(serverInteractHit.collider.gameObject, this.netIdentity);
        }
    }

    private bool IsDungeonHunterFrozen()
    {
        return isDestroyingGap;
    }

    #endregion

    // AI CONTROLLED


    // Hunter Interactions

    [Server]
    public void ServerHunterDestroyGap(Vector3 destroyDir, Vector3 destroyPos, NetworkIdentity gapID)
    {
        isDestroyingGap = true;
        SERVER_CurrentGap = gapID;

        RpcHunterDestroyGap(destroyDir, destroyPos, gapID.GetComponent<BaseGap>().destroyGapAnimation);
    }
    [ClientRpc]
    public void RpcHunterDestroyGap(Vector3 destroyDir, Vector3 destroyPos, string destroyAnimation)
    {
        isDestroyingGap = true;

        PlayerGameState controllingPGS = null;
        if (controllingPlayer != null) controllingPGS = controllingPlayer.GetComponent<PlayerGameState>();

        if (controllingPGS != null && controllingPGS.playerType == PlayerType.PlayerControlled)
        {
            // Turn off controller
            hunterCC.enabled = false;
        }
        else if (controllingPGS != null && controllingPGS.playerType == PlayerType.AIControlled)
        {
            // Turn off AI nav agent
        }
        else
        {
            // TESTING purposes only
            hunterCC.enabled = false;
        }
    
        StartCoroutine(GetInDestroyPosition(destroyDir, destroyPos, destroyAnimation));
    }
    IEnumerator GetInDestroyPosition(Vector3 destroyDir, Vector3 destroyPos, string destroyAnimation)
    {
        float elapsedTime = 0f;

        destroyPos.y = transform.position.y;
    
        Quaternion initialFacingRotation = transform.rotation;
        Quaternion targetFacingRotation = Quaternion.LookRotation(destroyDir);
        Quaternion initialCameraRotation = FPS_hunterCam.localRotation;
    
        Vector3 initialPlayerPos = transform.position;
    
        // First move player to gap entrance
        while (elapsedTime < initialDestroyGapTransitionTime)
        {
            elapsedTime += Time.deltaTime;
    
            float t = Mathf.Clamp01(elapsedTime / initialDestroyGapTransitionTime);
    
            transform.rotation = Quaternion.Lerp(initialFacingRotation, targetFacingRotation, t);
            transform.position = Vector3.Lerp(initialPlayerPos, destroyPos, t);
            FPS_hunterCam.localRotation = Quaternion.Lerp(initialCameraRotation, Quaternion.Euler(0, 0, 0), t);
    
            yield return null;
        }

        hunterAnimController.Play(destroyAnimation, 0, 0f);
    }

    [Server]
    public void ServerFinishedDestroyingGap()
    {
        isDestroyingGap = false;

        SERVER_CurrentGap.GetComponent<BaseGap>().ServerFinishedDestroyingGap();
        SERVER_CurrentGap = null;

        RpcFinishedDestroyingGap();
    }
    [ClientRpc]
    private void RpcFinishedDestroyingGap()
    {
        PlayerGameState controllingPGS = null;
        if (controllingPlayer != null) controllingPGS = controllingPlayer.GetComponent<PlayerGameState>();

        if (controllingPGS != null && controllingPGS.playerType == PlayerType.PlayerControlled)
        {
            // Turn on controller
            hunterCC.enabled = true;
        }
        else if (controllingPGS != null && controllingPGS.playerType == PlayerType.AIControlled)
        {
            // Turn on AI nav agent
        }
        else
        {
            // TESTING purposes only
            hunterCC.enabled = true;
        }
    }

}
