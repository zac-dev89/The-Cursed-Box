using Mirror;
using System.Security.Principal;
using UnityEngine;
using UnityEngine.SceneManagement;


public class CustomNetworkManager : NetworkManager
{
    [Header("Player Types")]
    public GameObject lobbyPlayer;
    public GameObject gamePlayer;



    public override void OnServerChangeScene(string newSceneName)
    {
        if (newSceneName == "Lobby" || newSceneName == "TestingLobby")
        {
            playerPrefab = lobbyPlayer;
            onlineScene = newSceneName;
        }
        else if (newSceneName == "Gameplay")
        {
            playerPrefab = gamePlayer;
            onlineScene = newSceneName;
        }
        
        else
        {
            onlineScene = null;
        }

        base.OnServerChangeScene(newSceneName);
    }


    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        if (SceneManager.GetActiveScene().name == "Gameplay")
        {
            TabletopSpawning tabletopSpawning = FindAnyObjectByType<TabletopSpawning>();

            bool isHost = conn == NetworkServer.localConnection;
            GameObject player = Instantiate(playerPrefab);

            player.name = $"{playerPrefab.name} [connId={conn.connectionId}]";

            // Set Up Player Game State
            PlayerGameState playerGameState = player.GetComponent<PlayerGameState>();

            playerGameState.ServerSwitchToPlayerController();
            NetworkServer.AddPlayerForConnection(conn, player);
        }
        else if (SceneManager.GetActiveScene().name == "Lobby" || SceneManager.GetActiveScene().name == "TestingLobby")
        {
            base.OnServerAddPlayer(conn);
        }

    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        if (conn == null) return;
        if (conn.identity == null) return;

        if (SceneManager.GetActiveScene().name == "Gameplay")
        {
            if (GameManager.Instance == null) return;
            if (TabletopSpawning.Instance == null) return;

            PlayerGameState targetPlayerGameState = conn.identity.GetComponent<PlayerGameState>();
            if (targetPlayerGameState == null) return;

            if (targetPlayerGameState != null)
            {
                //Debug.Log("Switch To AI Controller");
                targetPlayerGameState.ServerSwitchToAIController();

                NetworkIdentity temp_HunterID = targetPlayerGameState.entirePlayerState.playerDungeonHunterData.dungeonHunter;
                if (temp_HunterID != null)
                {
                    Debug.Log("Remove authority on hunter");
                    Hunter temp_hunter = temp_HunterID.GetComponent<Hunter>();
                    temp_hunter.hunterCC.enabled = true;
                    temp_HunterID.RemoveClientAuthority();
                }


                NetworkServer.RemovePlayerForConnection(conn);
            }
        }
        else if (SceneManager.GetActiveScene().name == "Lobby" || SceneManager.GetActiveScene().name == "TestingLobby")
        {
            base.OnServerDisconnect(conn);
        }
        
        
        
        
    }

    public override void OnClientDisconnect()
    {
        base.OnClientDisconnect();

        onlineScene = null;
        if (SteamLobby.Instance != null) SteamLobby.Instance.LeaveSteamLobby();
        GameController.Instance.ResetGameTypes();
        SceneManager.LoadScene("MainMenu");

    }



}
