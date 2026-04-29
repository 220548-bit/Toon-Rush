/*using UnityEngine;
using Photon.Pun;

public class FinishLine : MonoBehaviourPun
{
    private bool raceEnded = false;
    PhotonView view;

    private void Awake()
    {
        view = GetComponent<PhotonView>();
    }
    private void OnTriggerEnter(Collider other)
    {
       // if (!view.IsMine)
       //     return;

        if (raceEnded) return;

        if (other.CompareTag("Player"))
        {
            Time.timeScale = 0;
            //if (PhotonNetwork.IsMasterClient)
            //{
                raceEnded = true;


                // Get player nickname (Player 1 / Player 2)
                string winnerName = other.GetComponent<PhotonView>().Owner.NickName;

                // Send message to all players
                photonView.RPC("AnnounceWinner", RpcTarget.All, winnerName);
            //}
        }
    }

    [PunRPC]
    void AnnounceWinner(string winnerName)
    {
        Debug.Log("🏁 " + winnerName + " has WON the race!");
        Time.timeScale = 0;
    }
}
*//*

using UnityEngine;
using Photon.Pun;

public class FinishLine : MonoBehaviourPun
{
    private bool raceEnded = false;

    private void OnTriggerEnter(Collider other)
    {
        if (raceEnded) return;

        if (other.CompareTag("Player"))
        {
            raceEnded = true;

            // Stop the race
            Time.timeScale = 0;

            // Get winner name
            string winnerName = other.GetComponent<PhotonView>().Owner.NickName;

            // Notify all players via RPC
            photonView.RPC("AnnounceWinner", RpcTarget.All, winnerName);
        }
    }

    [PunRPC]
    void AnnounceWinner(string winnerName)
    {
        Debug.Log("🏁 " + winnerName + " has WON the race!");

        // Update UI for all players
        if (GameOverUI.Instance != null)
        {
            // Check if local player is the winner
            string message = (PhotonNetwork.LocalPlayer.NickName == winnerName) ? "YOU WIN!" : "YOU LOSE!";
            GameOverUI.Instance.ShowGameOver(message);
        }
    }
}
*/

using UnityEngine;
using Photon.Pun;

public class FinishLine : MonoBehaviourPun
{
    private bool raceEnded = false;

    private void OnTriggerEnter(Collider other)
    {
        if (raceEnded) return;

        if (other.CompareTag("Player"))
        {
            raceEnded = true;

            string winnerName = other.GetComponent<PhotonView>().Owner.NickName;

            // Send winner name to ALL players
            photonView.RPC("AnnounceWinner", RpcTarget.All, winnerName);
        }
    }

    [PunRPC]
    void AnnounceWinner(string winnerName)
    {
        // Freeze race for everyone
        Time.timeScale = 0;

        // ---- FIXED SECTION ----
        string localPlayer = PhotonNetwork.LocalPlayer.NickName;

        string result;

        if (localPlayer == winnerName)
            result = "YOU WIN!";
        else
            result = "YOU LOSE!";

        Debug.Log($"LocalPlayer: {localPlayer}, Winner: {winnerName}, Result shown: {result}");

        // Show UI
        if (GameOverUI.Instance != null)
        {
            GameOverUI.Instance.ShowGameOver(result);
        }
    }
}
