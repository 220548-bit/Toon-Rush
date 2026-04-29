using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Launcher : MonoBehaviourPunCallbacks
{
    public static Launcher instance;

    [Header("UI References")]
    [SerializeField] private InputField roomNameInputField;
    [SerializeField] private Text roomNameText;
    [SerializeField] private Text errorText;
    [SerializeField] private Transform roomListContent;
    [SerializeField] private GameObject roomListItemPrefab;
    [SerializeField] private Transform playerListContent;
    [SerializeField] private GameObject playerListItemPrefab;
    [SerializeField] private GameObject startButton;

    [Header("Photon Settings")]
    public string gameVersion = "1.0";
    public byte maxPlayers = 2;

    private void Awake()
    {
        instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (instance == this)
            instance = null;
    }

    private void Start()
    {
        FindUIReferences();

        if (!PhotonNetwork.IsConnected)
        {
            Debug.Log("Connecting to Photon Server...");
            PhotonNetwork.GameVersion = gameVersion;
            PhotonNetwork.AutomaticallySyncScene = true;
            PhotonNetwork.ConnectUsingSettings();
        }
        else if (!PhotonNetwork.InLobby && !PhotonNetwork.InRoom)
        {
            PhotonNetwork.JoinLobby();
        }
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindUIReferences();

        if (scene.buildIndex == 0)
        {
            Time.timeScale = 1f;

            if (NMenuManager.instance != null && PhotonNetwork.InLobby)
            {
                NMenuManager.instance.OpenMenu("Mainmenu");
            }
        }
    }
    private void FindUIReferences()
    {
        if (roomNameInputField == null)
            roomNameInputField = GameObject.Find("RoomNameInputField")?.GetComponent<InputField>();

        if (roomNameText == null)
            roomNameText = GameObject.Find("RoomNameText")?.GetComponent<Text>();

        if (errorText == null)
            errorText = GameObject.Find("ErrorText")?.GetComponent<Text>();

        if (roomListContent == null)
        {
            GameObject obj = GameObject.Find("RoomListContent");
            if (obj != null) roomListContent = obj.transform;
        }

        if (playerListContent == null)
        {
            GameObject obj = GameObject.Find("PlayerListContent");
            if (obj != null) playerListContent = obj.transform;
        }

        if (startButton == null)
            startButton = GameObject.Find("StartButton");

        if (roomListItemPrefab == null)
        {
            GameObject prefab = Resources.Load<GameObject>("Room");
            if (prefab != null) roomListItemPrefab = prefab;
        }

        if (playerListItemPrefab == null)
        {
            GameObject prefab = Resources.Load<GameObject>("NAMES");
            if (prefab != null) playerListItemPrefab = prefab;
        }
    }

    public override void OnConnectedToMaster()
    {
        Debug.Log("Connected to Photon Master Server");

        PhotonNetwork.AutomaticallySyncScene = true;

        if (!PhotonNetwork.InLobby)
            PhotonNetwork.JoinLobby();
    }

    public override void OnJoinedLobby()
    {
        FindUIReferences();

        if (NMenuManager.instance != null)
            NMenuManager.instance.OpenMenu("Mainmenu");

        Debug.Log("Joined Lobby");

        PhotonNetwork.NickName = "Player" + Random.Range(0, 1000).ToString("0000");
    }

    public void CreateRoom()
    {
        FindUIReferences();

        if (roomNameInputField == null || string.IsNullOrEmpty(roomNameInputField.text))
            return;

        RoomOptions roomOptions = new RoomOptions();
        roomOptions.MaxPlayers = maxPlayers;

        PhotonNetwork.CreateRoom(roomNameInputField.text, roomOptions);

        if (NMenuManager.instance != null)
            NMenuManager.instance.OpenMenu("LoadingMenu");
    }

    public void JoinRoom(RoomInfo info)
    {
        FindUIReferences();

        RoomOptions roomOptions = new RoomOptions();
        roomOptions.MaxPlayers = maxPlayers;

        PhotonNetwork.JoinOrCreateRoom(info.Name, roomOptions, TypedLobby.Default);

        if (NMenuManager.instance != null)
            NMenuManager.instance.OpenMenu("LoadingMenu");
    }

    public void StartGame()
    {
        if (PhotonNetwork.IsMasterClient)
            PhotonNetwork.LoadLevel(2);
    }

    public override void OnJoinedRoom()
    {
        FindUIReferences();

        if (NMenuManager.instance != null)
            NMenuManager.instance.OpenMenu("RoomMenu");

        if (roomNameText != null && PhotonNetwork.CurrentRoom != null)
            roomNameText.text = PhotonNetwork.CurrentRoom.Name;

        RefreshPlayerList();

        if (startButton != null)
            startButton.SetActive(PhotonNetwork.IsMasterClient);
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        FindUIReferences();

        if (startButton != null)
            startButton.SetActive(PhotonNetwork.IsMasterClient);
    }

    public override void OnCreateRoomFailed(short returnCode, string errorMessage)
    {
        FindUIReferences();

        if (errorText != null)
            errorText.text = "Room Creation Failed: " + errorMessage;

        if (NMenuManager.instance != null)
            NMenuManager.instance.OpenMenu("ErrorMenu");
    }

    public void LeaveRoom()
    {
        Time.timeScale = 1f;

        FindUIReferences();

        if (NMenuManager.instance != null && SceneManager.GetActiveScene().buildIndex == 0)
            NMenuManager.instance.OpenMenu("LoadingMenu");

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    public override void OnLeftRoom()
    {
        Time.timeScale = 1f;

        if (SceneManager.GetActiveScene().buildIndex != 0)
        {
            SceneManager.LoadScene(0);
        }
        else
        {
            FindUIReferences();

            if (NMenuManager.instance != null)
                NMenuManager.instance.OpenMenu("Mainmenu");
        }
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        FindUIReferences();

        if (roomListContent == null || roomListItemPrefab == null)
            return;

        foreach (Transform trans in roomListContent)
        {
            Destroy(trans.gameObject);
        }

        for (int i = 0; i < roomList.Count; i++)
        {
            if (roomList[i].RemovedFromList)
                continue;

            Instantiate(roomListItemPrefab, roomListContent)
                .GetComponent<RoomListItem>()
                .SetUp(roomList[i]);
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RefreshPlayerList();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        RefreshPlayerList();
    }

    private void RefreshPlayerList()
    {
        FindUIReferences();

        if (playerListContent == null || playerListItemPrefab == null)
            return;

        foreach (Transform child in playerListContent)
        {
            Destroy(child.gameObject);
        }

        Player[] players = PhotonNetwork.PlayerList;

        for (int i = 0; i < players.Count(); i++)
        {
            Instantiate(playerListItemPrefab, playerListContent)
                .GetComponent<PlayerListItem>()
                .SetUp(players[i]);
        }
    }
}