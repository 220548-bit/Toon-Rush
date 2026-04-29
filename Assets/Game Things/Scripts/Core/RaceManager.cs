using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class RaceManager : MonoBehaviour
{
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform finishLine;
    [SerializeField] private int playersInRace = 4;
    
    private List<PlayerController> players = new();
    private List<int> finishOrder = new();
    private float raceStartTime;
    private float raceTimerMax = 300f; // 5 minutes
    private float currentRaceTime;
    private bool raceStarted;
    private bool raceEnded;
    
    public enum RaceState { Waiting, Starting, InProgress, Ended }
    private RaceState currentState;
    
    private void Start()
    {
        currentState = RaceState.Waiting;
        raceStartTime = Time.time;
    }
    
    private void Update()
    {
        if (!raceStarted) return;
        
        currentRaceTime = Time.time - raceStartTime;
        
        if (currentRaceTime > raceTimerMax && !raceEnded)
            EndRace();
    }
    
    public void StartRace()
    {
        raceStarted = true;
        currentState = RaceState.InProgress;
        
        for (int i = 0; i < players.Count; i++)
        {
            if (i < spawnPoints.Length)
                players[i].transform.position = spawnPoints[i].position;
        }
    }
    
    public void RegisterPlayer(PlayerController player)
    {
        if (!players.Contains(player))
            players.Add(player);
    }
    
    public void OnPlayerFinish(PlayerController player)
    {
        if (raceEnded) return;
        
        int position = finishOrder.Count + 1;
        player.FinishRace(position);
        finishOrder.Add(players.IndexOf(player));
        
        if (finishOrder.Count >= players.Count)
            EndRace();
    }
    
    private void EndRace()
    {
        raceEnded = true;
        currentState = RaceState.Ended;
        
        // Calculate rewards
        DistributeRewards();
    }
    
    private void DistributeRewards()
    {
        int[] rewardMultipliers = { 100, 75, 50, 25 }; // Based on position
        
        for (int i = 0; i < finishOrder.Count && i < rewardMultipliers.Length; i++)
        {
            int playerIndex = finishOrder[i];
            // Award currency: rewardMultipliers[i] coins
        }
    }
    
    public List<PlayerController> GetRaceResults()
    {
        return players.OrderBy(p => finishOrder.IndexOf(players.IndexOf(p))).ToList();
    }
    
    public float GetRaceTime() => currentRaceTime;
    public bool IsRaceActive() => raceStarted && !raceEnded;
}