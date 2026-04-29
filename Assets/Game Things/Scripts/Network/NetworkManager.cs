using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class NetworkManager : MonoBehaviourPunCallbacks
{
    [Header("Network Settings")]
    [SerializeField] private string gameVersion = "1.0";
    [SerializeField] private byte maxPlayersPerRoom = 4;
    [SerializeField] private int minPlayersToStart = 2;
    [SerializeField] private float countdownTime = 3f; // Countdown before starting
    
    private bool gameStarted = false;
    
    private void Start()
    {
        // Connect to Photon
        PhotonNetwork.GameVersion = gameVersion;
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.ConnectUsingSettings();
        
        Debug.Log("[NetworkManager] Connecting to Photon...");
    }
    
    public override void OnConnectedToMaster()
    {
        Debug.Log("[NetworkManager] Connected to Master Server");
        // Join lobby to enable matchmaking
        PhotonNetwork.JoinLobby();
    }
    
    public override void OnJoinedLobby()
    {
        Debug.Log("[NetworkManager] Joined Lobby");
    }
    
    public void CreateRoom(string roomName)
    {
        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = maxPlayersPerRoom,
            IsVisible = true,
            IsOpen = true
        };
        
        PhotonNetwork.CreateRoom(roomName, roomOptions);
    }
    
    public void JoinRoom(string roomName)
    {
        PhotonNetwork.JoinRoom(roomName);
    }
    
    public void JoinRandomRoom()
    {
        PhotonNetwork.JoinRandomRoom();
    }
    
    public override void OnJoinedRoom()
    {
        Debug.Log($"[NetworkManager] Joined Room: {PhotonNetwork.CurrentRoom.Name}");
        Debug.Log($"[NetworkManager] Players in room: {PhotonNetwork.CurrentRoom.PlayerCount}");
        
        // Check if we should start the game
        CheckAndStartGame();
    }
    
    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"[NetworkManager] Player joined: {newPlayer.NickName}");
        Debug.Log($"[NetworkManager] Players in room: {PhotonNetwork.CurrentRoom.PlayerCount}");
        
        // Check if we should start the game when a new player joins
        CheckAndStartGame();
    }
    
    private void CheckAndStartGame()
    {
        // Only Master Client can load scenes
        if (!PhotonNetwork.IsMasterClient)
            return;
        
        // Don't start if already started
        if (gameStarted)
            return;
        
        // Check if we have enough players
        if (PhotonNetwork.CurrentRoom.PlayerCount >= minPlayersToStart)
        {
            Debug.Log($"[NetworkManager] Starting game with {PhotonNetwork.CurrentRoom.PlayerCount} players...");
            gameStarted = true;

            PhotonNetwork.LoadLevel("RaceScene");

            // Start countdown
          
        }
    }
    

    
    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"[NetworkManager] Join Room Failed: {message}");
        // Try creating room if join fails
        CreateRoom("Room_" + Random.Range(1000, 9999));
    }
    
    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"[NetworkManager] Create Room Failed: {message}");
    }
    
    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning($"[NetworkManager] Disconnected: {cause}");
        gameStarted = false;
    }
}
