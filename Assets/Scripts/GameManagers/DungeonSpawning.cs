using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Mirror;

public class DungeonSpawning : NetworkBehaviour
{
    public static DungeonSpawning Instance;

    [Header("Dungeon Spawn PTs")]
    public Transform victimSpawnPT;
    public List<Transform> hunterSpawnPTs;



    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }


    public List<Transform> GetHunterDungeonSpawnPTs()
    {        
        return hunterSpawnPTs;
    }
    
    public Transform GetVictimDungeonSpawnPT()
    {
        return victimSpawnPT;
    }
}
