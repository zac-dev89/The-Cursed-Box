using Mirror;
using UnityEngine;

public class BaseGap : Interactable
{
    [Header("Gap References")]
    public Transform entryPoint1;
    public Transform entryPoint2;

    [Space]

    public Transform destroyPoint1;
    public Transform destroyPoint2;

    [Space]

    public GameObject wallDestroyedMesh;

    [Header("Gap Variables")]
    public string moveThroughGapAnimation;
    public string destroyGapAnimation;

    [SyncVar] private bool inInteractionCooldown;
    [SyncVar] private bool isGapBoardedUp;

    private void Start()
    {
        wallDestroyedMesh.SetActive(false);
    }

    public override CanInteractResult CanInteract(GameObject hitObject, NetworkIdentity playerRef)
    {
        CanInteractResult canInteract = new CanInteractResult();

        PlayerGameState PGS = playerRef.GetComponent<PlayerGameState>();
        Hunter hunter = playerRef.GetComponent<Hunter>();
     
        if (PGS != null && !PGS.isMovingThroughGap && !isGapBoardedUp && !inInteractionCooldown) // Dungeon Victim
        {
            canInteract.canInteract = true;
            canInteract.interactType = "MoveThrough";
        }
        else if (hunter != null && !hunter.isDestroyingGap && !isGapBoardedUp && !inInteractionCooldown)
        {
            canInteract.canInteract = true;
            canInteract.interactType = "Destroy";
        }

        return canInteract;
    }

    public override void ServerInteract(GameObject hitObject, NetworkIdentity playerRef)
    {
        CanInteractResult interactResult = CanInteract(hitObject, playerRef);

        if (interactResult.interactType == "MoveThrough")
        {
            ServerMoveThroughGap(playerRef);
        }
        else if (interactResult.interactType == "Destroy")
        {
            ServerDestroyGap(playerRef);
        }
    }

    // MOVE THROUGH GAP
    [Server]
    private void ServerMoveThroughGap(NetworkIdentity playerRef)
    {
        float distEntryPoint1 = Vector3.Distance(entryPoint1.position, playerRef.transform.position);
        float distEntryPoint2 = Vector3.Distance(entryPoint2.position, playerRef.transform.position);

        Transform gapEntry = null;

        if (distEntryPoint1 < distEntryPoint2)
        {
            gapEntry = entryPoint1;
        }
        else if (distEntryPoint1 >= distEntryPoint2)
        {
            gapEntry = entryPoint2;
        }

        inInteractionCooldown = true;
        playerRef.GetComponent<PlayerGameState>().ServerMoveThroughGap(gapEntry.forward, gapEntry.position, netIdentity);
    }

    [Server]
    public void ServerFinishedMovingThroughGap()
    {
        inInteractionCooldown = false;
    }

    // DESTROY GAP
    [Server]
    private void ServerDestroyGap(NetworkIdentity hunterRef)
    {
        float distDestroyPoint1 = Vector3.Distance(destroyPoint1.position, hunterRef.transform.position);
        float distDestroyPoint2 = Vector3.Distance(destroyPoint2.position, hunterRef.transform.position);

        Transform gapDestroy = null;

        if (distDestroyPoint1 < distDestroyPoint2)
        {
            gapDestroy = destroyPoint1;
        }
        else if (distDestroyPoint1 >= distDestroyPoint2)
        {
            gapDestroy = destroyPoint2;
        }

        inInteractionCooldown = true;

        Hunter hunter = hunterRef.GetComponent<Hunter>();
        hunter.ServerHunterDestroyGap(gapDestroy.forward, gapDestroy.position, netIdentity);
    }

    [Server]
    public void ServerFinishedDestroyingGap()
    {
        isGapBoardedUp = true;
        inInteractionCooldown = false;

        RpcFinishedDestroyingGap();
    }
    [ClientRpc]
    private void RpcFinishedDestroyingGap()
    {
        wallDestroyedMesh.SetActive(true);
    }
}
