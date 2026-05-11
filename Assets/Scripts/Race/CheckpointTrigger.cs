using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CheckpointTrigger : MonoBehaviour
{
    [SerializeField] private int _orderIndex;

    public int OrderIndex => _orderIndex;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        c.isTrigger = true;
        gameObject.tag = "Checkpoint";
    }

    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        // Each client only registers checkpoints for the player it owns.
        // Remote players' physics are synced via PhotonRigidbodyView; letting every
        // machine register all players would corrupt per-slot ordinal tracking and the
        // shared _passedOrderIndices count shown in the HUD.
        if (!player.ShouldReportRaceEventsLocally)
        {
            return;
        }

        if (CheckpointSystem.Instance != null && CheckpointSystem.Instance.RegisterCheckpointPassed(player, _orderIndex, transform))
        {
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.CheckpointPassedWorld, transform.position));
        }
    }
}
