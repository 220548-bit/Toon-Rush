using UnityEngine;
using Photon.Pun;
using Photon.Pun.UtilityScripts;
using UnityEngine.UI;

public class PlayerSpawner : MonoBehaviourPun
{
    [SerializeField] private GameObject[] playerPrefab;
    [SerializeField] private Transform[] spawnPoints;

    [SerializeField] private float countdownTime = 3f; // Countdown before starting

    public Text countdownText;
    private NetworkedPlayerController controller;


    /*private void Start()
    {
        countdownText.gameObject.SetActive(false);

        if (PhotonNetwork.IsConnected)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                SpawnPlayer();
            }
            else { SpawnPlayer2(); }

            StartCoroutine(StartGameCountdown());

        }
    }*/

    private void Start()
    {
        // Assign random nickname if player has none
        if (string.IsNullOrEmpty(PhotonNetwork.NickName))
        {
            PhotonNetwork.NickName = "Player_" + Random.Range(1000, 9999);
        }

        countdownText.gameObject.SetActive(false);

        if (PhotonNetwork.IsConnected)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                SpawnPlayer();
            }
            else
            {
                SpawnPlayer2();
            }

            StartCoroutine(StartGameCountdown());
        }
    }


    /*private System.Collections.IEnumerator StartGameCountdown()
    {
        // Optional: Show countdown UI here
        Debug.Log($"[NetworkManager] Game starting in {countdownTime} seconds...");

        yield return new WaitForSeconds(countdownTime);


        // Load the race scene for all players
        //Debug.Log("[NetworkManager] Loading Race Scene...");

        controller.SetHasStarted(true);
    }*/

    private System.Collections.IEnumerator StartGameCountdown()
    {
        float timer = countdownTime;

        // Countdown loop
        while (timer > 0)
        {
            Debug.Log($"[NetworkManager] Game starting in {timer} seconds...");

            // Show countdown UI
            ShowCountdown(timer);

            yield return new WaitForSeconds(1f);
            timer--;
        }

        // Hide countdown text
        Hide();

        // START RACE!
        controller.SetHasStarted(true);
    }


    public void ShowCountdown(float time)
    {
        countdownText.gameObject.SetActive(true);
        countdownText.text = Mathf.Ceil(time).ToString();
    }

    public void Hide()
    {
        countdownText.gameObject.SetActive(false);
    }
    private void SpawnPlayer()
    {
        // Get spawn position based on player number
        //int spawnIndex = PhotonNetwork.CurrentRoom.PlayerCount - 1;
        int spawnIndex = PhotonNetwork.LocalPlayer.ActorNumber % spawnPoints.Length;

       // Vector3 spawnPosition = spawnPoints[spawnIndex % spawnPoints.Length].position;
        Vector3 spawnPosition = spawnPoints[1].position;
        //Quaternion spawnRotation = spawnPoints[spawnIndex % spawnPoints.Length].rotation;
        
        Quaternion spawnRotation = spawnPoints[1].rotation;

        // Instantiate networked player
        GameObject player = PhotonNetwork.Instantiate(
            playerPrefab[0].name, 
            spawnPosition, 
            spawnRotation
        );
        
        controller= player.GetComponent<NetworkedPlayerController>();


        Debug.Log($"[PlayerSpawner] Spawned player at position {playerPrefab[0].name} {spawnIndex}");
    }

    private void SpawnPlayer2()
    {
        // Get spawn position based on player number
        //int spawnIndex = PhotonNetwork.CurrentRoom.PlayerCount - 1;
        int spawnIndex = PhotonNetwork.LocalPlayer.ActorNumber % spawnPoints.Length;

        Vector3 spawnPosition = spawnPoints[0].position;

        //Vector3 spawnPosition = spawnPoints[spawnIndex % spawnPoints.Length].position;
        //Quaternion spawnRotation = spawnPoints[spawnIndex % spawnPoints.Length].rotation;

        Quaternion spawnRotation = spawnPoints[0].rotation;
        // Instantiate networked player
        GameObject player = PhotonNetwork.Instantiate(
            playerPrefab[1].name,
            spawnPosition,
            spawnRotation
        );

        controller = player.GetComponent<NetworkedPlayerController>();

        Debug.Log($"[PlayerSpawner] Spawned player at position {playerPrefab[1].name} {spawnIndex}");
    }
}
