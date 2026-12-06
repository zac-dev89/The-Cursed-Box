using UnityEngine;
using Mirror;
using System.Collections.Generic;
using System.Collections;

public enum GameState 
{
    NONE,
    Tabletop,
    Dungeon,
    DungeonEscape
}

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;

    [Header("Main References")]
    public GameObject botPlayerPrefab;
    public CursedBoxStation cursedBoxStation;


    [Header("Game States")]
    [SyncVar] public bool hasGameStarted = false;
    [SyncVar] public GameState gameState;


    [Header("Tabletop")]
    public List<NetworkIdentity> tabletopSeats = new List<NetworkIdentity>();
    [SyncVar] public int currentPlayerTurn = 0;
    private int totalTurns = 0;
    [SyncVar] public int currentRound = 1;
    [SyncVar] public int direction = 1;


    [Header("Dungeon")]
    public List<NetworkIdentity> dungeonHunters = new List<NetworkIdentity>();
    public List<NetworkIdentity> dungeonHunterMonitors = new List<NetworkIdentity>();

    [Space]

    public int victimDungeonSurvivalTime = 40;
    public int victimDungeonEscapeTime = 20;
    [SyncVar(hook = nameof(OnDungeonTimerUpdate))] private int curr_victimDungeonSurvivalTimer;
    [SyncVar(hook = nameof(OnEscapeDungeonTimer))] private int curr_victimDungeonEscapeTimer;

    [Space]

    public float dungeonHunterHeight = 2f;

    private Coroutine dungeonTimerCoroutine;
    private Coroutine dungeonEscapeTimerCoroutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        if (!NetworkServer.active) return;

        hasGameStarted = false;
    }


    #region Set Up Games

    [Server]
    public void ServerStartSingleplayerGame()
    {
        hasGameStarted = true;

        gameState = GameState.Tabletop;

        // Spawn Bots
        ServerSpawnBots(3);
        ServerSetUpGame();    
    }


    [Server]
    public void ServerStartMultiplayerGame()
    {
        hasGameStarted = true;

        gameState = GameState.Tabletop;

        int numBots = 4 - PlayerManager.Instance.players.Count;
        ServerSpawnBots(numBots);

        ServerSetUpGame();
    }

    [Server]
    private void ServerSpawnBots(int num)
    {
        for (int i = 0; i < num; i++)
        {
            GameObject bot = Instantiate(botPlayerPrefab);
            NetworkServer.Spawn(bot);

            PlayerGameState botGameState = bot.GetComponent<PlayerGameState>();
            botGameState.ServerSwitchToAIController();

        }
    }

    [Server]
    private void ServerSetUpGame()
    {
        for (int i = 0; i < PlayerManager.Instance.players.Count; i++)
        {
            PlayerGameState tempPlayerGameState = PlayerManager.Instance.players[i].GetComponent<PlayerGameState>();
            tempPlayerGameState.ServerOnPlayerGameStarted();
        }

        ServerStartSwitchPlayerTurn();
    }
    #endregion


    #region Tabletop Gameplay
    [Server]
    public void ServerStartSwitchPlayerTurn() // Initializes the start of switch player turn
    {
        if (totalTurns == 0)
        {
            currentPlayerTurn = Random.Range(0, PlayerManager.Instance.players.Count);
            currentPlayerTurn = 0; // Remove this in final game

            direction = Random.Range(0f, 1f) >= 0.5 ? 1 : -1;
            currentRound = 1;

            cursedBoxStation.ServerInitializeCursedBox();
        }
        else
        {
            NetworkIdentity oldPlayer = PlayerManager.Instance.players[currentPlayerTurn];
            oldPlayer.GetComponent<PlayerGameState>().ServerEndPlayerTurn();

            currentPlayerTurn += direction;
            currentPlayerTurn = GetCorrectPlayerTurn(currentPlayerTurn);

            if (totalTurns % PlayerManager.Instance.players.Count == 0)
            {
                currentRound++;
                cursedBoxStation.ServerStartSwitchPlayerTurn(true);
            }
            else
            {
                cursedBoxStation.ServerStartSwitchPlayerTurn(false);
            }

        }

        totalTurns++;

    }

    [Server]
    public void ServerStartNewPlayersTurn()
    {
        NetworkIdentity player = PlayerManager.Instance.players[currentPlayerTurn];
        player.GetComponent<PlayerGameState>().ServerStartPlayerTurn();
    }

    public int GetCorrectPlayerTurn(int turn)
    {
        int correctedPlayerTurn = turn;

        if (correctedPlayerTurn < 0) correctedPlayerTurn = PlayerManager.Instance.players.Count - 1;
        else if (correctedPlayerTurn >= PlayerManager.Instance.players.Count) correctedPlayerTurn = 0;

        return correctedPlayerTurn;


    }
    #endregion


    #region Dungeon Gameplay
    [SyncVar] public bool allDungeonPlayersReady;
    NetworkIdentity curr_DungeonVictim;

    [Server]
    public void ServerDeployVictimIntoDungeon(NetworkIdentity dungeonVictim)
    {
        allDungeonPlayersReady = false;
        Transform victimSpawnPT = DungeonSpawning.Instance.GetVictimDungeonSpawnPT();

        curr_DungeonVictim = dungeonVictim;
        PlayerGameState tempPGS = dungeonVictim.GetComponent<PlayerGameState>();

        tempPGS.ServerEndPlayerTurn();
        tempPGS.ServerSpawnVictimInDungeon(victimSpawnPT.position, victimSpawnPT.rotation);
        
        cursedBoxStation.ServerShouldShowCursedBoxStation(false);
    }

    [Server]
    public void ServerDeployHuntersIntoDungeon()
    {
        int hunterSpawnPTIndex = 0;
        int hunterIndex = 0;

        List<Transform> hunterSpawnPTs = DungeonSpawning.Instance.GetHunterDungeonSpawnPTs();

        foreach (NetworkIdentity hunter in PlayerManager.Instance.players)
        {
            if (hunter != curr_DungeonVictim)
            { 
                PlayerGameState hunterPGS = hunter.GetComponent<PlayerGameState>();

                PlayerDungeonHunter tempPDH = new PlayerDungeonHunter();
                
                tempPDH.dungeonHunterMonitor = dungeonHunterMonitors[PlayerManager.Instance.players.IndexOf(hunter)];
                tempPDH.dungeonHunter = dungeonHunters[hunterIndex];
                tempPDH.hunterSpawnPOS = hunterSpawnPTs[hunterSpawnPTIndex].position;
                tempPDH.hunterSpawnROT = hunterSpawnPTs[hunterSpawnPTIndex].rotation;

                hunterPGS.ServerSpawnHunterInDungeon(tempPDH);

                hunterIndex++;
                hunterSpawnPTIndex++;
            }
        }
    }

    [Server]
    public void ServerCheckAllDungeonPlayersSetUp()
    {
        if (allDungeonPlayersReady) return;

        foreach (NetworkIdentity hunter in PlayerManager.Instance.players)
        {
            PlayerGameState hunterPGS = hunter.GetComponent<PlayerGameState>();

            if (!hunterPGS.isDungeonVictimReady && !hunterPGS.isDungeonHunterReady)
            {
                return;
            }         
        }

        ServerStartDungeonGameplay();
    }


    [Server]
    private void ServerStartDungeonGameplay()
    {
        gameState = GameState.Dungeon;
        allDungeonPlayersReady = true;
        curr_victimDungeonSurvivalTimer = victimDungeonSurvivalTime;

        foreach (NetworkIdentity player in PlayerManager.Instance.players)
        {
            PlayerGameState PGS = player.GetComponent<PlayerGameState>();

            if (PGS.entirePlayerState.playerState == PlayerState.DungeonVictim)
            {
                PGS.RpcDungeonVictimGameplayStarted();
            }
            else if (PGS.entirePlayerState.playerState == PlayerState.DungeonHunter)
            {
                PGS.RpcDungeonHunterGameplayStarted();
            }
        }

        if (dungeonTimerCoroutine != null) StopCoroutine(dungeonTimerCoroutine);
        dungeonTimerCoroutine = StartCoroutine(DungeonHuntTimer());
    }

    IEnumerator DungeonHuntTimer()
    {
        while (curr_victimDungeonSurvivalTimer > 0)
        {
            yield return new WaitForSeconds(1f);
            curr_victimDungeonSurvivalTimer = Mathf.Clamp(curr_victimDungeonSurvivalTimer - 1, 0, victimDungeonSurvivalTime);

            if (curr_victimDungeonSurvivalTimer == 0)
            {
                ServerEscapeDungeonGameplay();
            }
        }
    }
    private void OnDungeonTimerUpdate(int oldValue, int newValue)
    {
        //Debug.Log($"{curr_victimDungeonSurvivalTimer} seconds left...");
        NetworkIdentity temp_player = NetworkClient.localPlayer;

        if (temp_player == null) return;

        temp_player.GetComponent<GameplayUIHandler>().UpdateDungeonVictimObjectiveTimer(newValue);
    }

    // ESCAPE DUNGEON GAMEPLAY

    [Server]
    private void ServerEscapeDungeonGameplay()
    {
        // Disable all hunters in level
        foreach (NetworkIdentity hunterPlayer in PlayerManager.Instance.players)
        {
            if (hunterPlayer == curr_DungeonVictim) continue;

            PlayerGameState hunterPlayerPGS = hunterPlayer.GetComponent<PlayerGameState>();
            PlayerDungeonHunter prevPDH = hunterPlayerPGS.entirePlayerState.playerDungeonHunterData;
            hunterPlayerPGS.ServerEjectHunterFromDungeon(prevPDH);

        }

        // Player has 20 seconds to find their way back to their seat to escape dungeon
        gameState = GameState.DungeonEscape;
        curr_victimDungeonEscapeTimer = victimDungeonEscapeTime;
        curr_DungeonVictim.GetComponent<PlayerGameState>().ServerActivateLeaveDungeonGameplay();

        if (dungeonEscapeTimerCoroutine != null) StopCoroutine(dungeonEscapeTimerCoroutine);
        dungeonEscapeTimerCoroutine = StartCoroutine(EscapeDungeonTimer());
    }

    IEnumerator EscapeDungeonTimer()
    {
        while (curr_victimDungeonEscapeTimer > 0)
        {
            yield return new WaitForSeconds(1f);

            curr_victimDungeonEscapeTimer = Mathf.Clamp(curr_victimDungeonEscapeTimer - 1, 0, victimDungeonEscapeTime);

            if (curr_victimDungeonEscapeTimer == 0)
            {
                // Kill player
            }
        }
    }

    private void OnEscapeDungeonTimer(int oldValue, int newValue)
    {
        NetworkIdentity temp_player = NetworkClient.localPlayer;

        if (temp_player == null) return;

        temp_player.GetComponent<GameplayUIHandler>().UpdateDungeonVictimObjectiveTimer(newValue);
    }

    [Server]
    public void ServerVictimEscapedDungeon(NetworkIdentity dungeonVictim)
    {
        gameState = GameState.Tabletop;
        
        PlayerGameState dungeonVictimPGS = dungeonVictim.GetComponent<PlayerGameState>();
        dungeonVictimPGS.ServerVictimEscapedDungeon();

        StopCoroutine(dungeonEscapeTimerCoroutine);
        curr_DungeonVictim = null;

        Invoke(nameof(ServerDelayCursedBoxAppearance), 1.5f);
    }

    [Server]
    private void ServerDelayCursedBoxAppearance()
    {
        cursedBoxStation.ServerShouldShowCursedBoxStation(true);
        ServerStartSwitchPlayerTurn();
    }
    #endregion


    public NetworkIdentity GetPlayerChair(int seatIndex)
    {
        return tabletopSeats[seatIndex];
    }
}
