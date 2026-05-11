using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FinishLine : MonoBehaviour
{
    private void Reset()
    {
        var c = GetComponent<Collider>();
        c.isTrigger = true;
        gameObject.tag = "FinishLine";
    }

    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        if (!player.ShouldReportRaceEventsLocally)
        {
            return;
        }

        CheckpointSystem cs = CheckpointSystem.Instance;
        if (cs != null && cs.OrderedCheckpointPassesRequired > 0 && !cs.HasPlayerCompletedAllOrderedCheckpoints(player))
        {
            return;
        }

        if (player.HasLocalMovementAuthority)
        {
            PlayerAnimator anim = player.GetComponent<PlayerAnimator>()
                                 ?? player.GetComponentInChildren<PlayerAnimator>(true);
            anim?.TriggerRaceFinishAnimation();

            player.InputEnabled = false;
        }

        EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.FinishLinePassedWorld, transform.position));

        if (NetworkedRaceCoordinator.Instance != null
            && OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            NetworkedRaceCoordinator.Instance.ReportFinishFromOwnerPlayer(player);
        }
        else
        {
            RaceManager.Instance?.NotifyPlayerFinished(player);
        }
    }
}
