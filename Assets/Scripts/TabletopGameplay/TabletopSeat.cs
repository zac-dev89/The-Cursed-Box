using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

public class TabletopSeat : Interactable
{
    [Header("Main References")]
    public Collider interactCollider;
    public Transform playerSeatPT;

    [Header("Tabletop")]
    public Vector3 tabletopChairPos;
    public Quaternion tabletopChairRot;

    private void Start()
    {
        tabletopChairPos = transform.position;
        tabletopChairRot = transform.rotation;
    }

    public void ShouldEnableInteractCollider(bool shouldEnable)
    {
        interactCollider.enabled = shouldEnable;
    }

    public override CanInteractResult CanInteract(GameObject hitObject, NetworkIdentity playerRef)
    {
        CanInteractResult interactResult = new CanInteractResult();

        PlayerGameState PGS = playerRef.GetComponent<PlayerGameState>();

        if (GameManager.Instance.gameState == GameState.DungeonEscape // Dungeon Victim
            && PGS != null
            && PGS.entirePlayerState.playerDungeonVictimData.leaveDungeonMode
            && !PGS.entirePlayerState.playerDungeonVictimData.hasMadeItToSeat)
        {
            interactResult.canInteract = true;
            interactResult.interactType = "EscapeDungeon";
        }

        return interactResult;
    }

    public override void ServerInteract(GameObject hitObject, NetworkIdentity playerRef)
    {
        CanInteractResult interactResult = CanInteract(hitObject, playerRef);

        if (interactResult.canInteract && interactResult.interactType == "EscapeDungeon")
        {
            GameManager.Instance.ServerVictimEscapedDungeon(playerRef);
        }
    }


}
