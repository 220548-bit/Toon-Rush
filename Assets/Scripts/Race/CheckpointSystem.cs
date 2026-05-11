using System;
using System.Collections.Generic;
using UnityEngine;

public class CheckpointSystem : MonoBehaviour
{
    public static CheckpointSystem Instance { get; private set; }

    [Header("Fall respawn")]
    [SerializeField]
    private bool _fallRespawnEnabled = true;

    [Tooltip("World Y below which a racer respawns (feet = capsule bottom). Tune per track.")]
    [SerializeField]
    private float _fallDeathWorldY = -80f;

    [Tooltip("Added above the checkpoint position when respawning so the capsule doesn't interpenetrate the ground.")]
    [SerializeField]
    private float _respawnHeightAboveCheckpoint = 0.75f;

    private CheckpointTrigger[] _checkpoints = Array.Empty<CheckpointTrigger>();
    private int[] _sortedUniqueOrderIndices = Array.Empty<int>();
    private readonly Dictionary<int, int> _nextCheckpointOrdinalBySlot = new Dictionary<int, int>(4);
    private readonly Dictionary<int, (Vector3 pos, Quaternion rot)> _lastRespawnBySlot = new Dictionary<int, (Vector3, Quaternion)>(4);
    private int _lastPassedIndex = -1;
    private readonly HashSet<int> _passedOrderIndices = new HashSet<int>();

    public int LastPassedCheckpointIndex => _lastPassedIndex;
    public int CheckpointCount => _checkpoints.Length;
    public int PassedCheckpointCount => _passedOrderIndices.Count;
    public int OrderedCheckpointPassesRequired => _sortedUniqueOrderIndices != null ? _sortedUniqueOrderIndices.Length : 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[CheckpointSystem] Duplicate instance; destroying newer.");
            Destroy(this);
            return;
        }

        Instance = this;
        RefreshCheckpoints();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void RefreshCheckpoints()
    {
        _checkpoints = FindObjectsByType<CheckpointTrigger>(FindObjectsSortMode.None);
        Array.Sort(_checkpoints, (a, b) => a.OrderIndex.CompareTo(b.OrderIndex));
        RebuildSortedUniqueOrderIndices();
    }

    private void RebuildSortedUniqueOrderIndices()
    {
        if (_checkpoints.Length == 0)
        {
            _sortedUniqueOrderIndices = Array.Empty<int>();
            return;
        }

        var seen = new HashSet<int>();
        for (int i = 0; i < _checkpoints.Length; i++)
        {
            seen.Add(_checkpoints[i].OrderIndex);
        }

        _sortedUniqueOrderIndices = new int[seen.Count];
        int w = 0;
        foreach (int v in seen)
        {
            _sortedUniqueOrderIndices[w++] = v;
        }

        Array.Sort(_sortedUniqueOrderIndices);
    }

    public void ResetProgress()
    {
        _nextCheckpointOrdinalBySlot.Clear();
        _lastRespawnBySlot.Clear();
        _lastPassedIndex = -1;
        _passedOrderIndices.Clear();
        EventBus.FireCheckpointProgressUpdated(0, CheckpointCount);
    }

    public bool RegisterCheckpointPassed(PlayerController player, int orderIndex, Transform checkpointPoseSource = null)
    {
        if (_sortedUniqueOrderIndices.Length == 0)
        {
            return false;
        }

        int slot = player != null ? player.PlayerSlotIndex : 0;
        if (!_nextCheckpointOrdinalBySlot.TryGetValue(slot, out int nextOrdinal))
        {
            nextOrdinal = 0;
        }

        if (nextOrdinal >= _sortedUniqueOrderIndices.Length)
        {
            return false;
        }

        int expectedOrder = _sortedUniqueOrderIndices[nextOrdinal];
        if (orderIndex != expectedOrder)
        {
            return false;
        }

        _nextCheckpointOrdinalBySlot[slot] = nextOrdinal + 1;

        if (checkpointPoseSource != null)
        {
            Vector3 p = checkpointPoseSource.position + Vector3.up * _respawnHeightAboveCheckpoint;
            _lastRespawnBySlot[slot] = (p, checkpointPoseSource.rotation);
        }

        if (orderIndex > _lastPassedIndex)
        {
            _lastPassedIndex = orderIndex;
        }

        bool newlyPassed = _passedOrderIndices.Add(orderIndex);
        if (newlyPassed)
        {
            EventBus.FireCheckpointProgressUpdated(_passedOrderIndices.Count, CheckpointCount);
        }

        return newlyPassed;
    }

    /// <summary>True once this racer has cleared every ordered checkpoint (required before a valid finish).</summary>
    public bool HasPlayerCompletedAllOrderedCheckpoints(PlayerController player)
    {
        if (_sortedUniqueOrderIndices == null || _sortedUniqueOrderIndices.Length == 0)
        {
            return true;
        }

        int slot = player != null ? player.PlayerSlotIndex : 0;
        int nextOrdinal = _nextCheckpointOrdinalBySlot.TryGetValue(slot, out int v) ? v : 0;
        return nextOrdinal >= _sortedUniqueOrderIndices.Length;
    }

    /// <summary>Per-player lap progress from ordered checkpoints only (works on curved layouts; does not need a linear path).</summary>
    public float GetRaceProgress01ForPlayer(PlayerController player)
    {
        if (_sortedUniqueOrderIndices == null || _sortedUniqueOrderIndices.Length == 0)
        {
            return 0f;
        }

        int slot = player != null ? player.PlayerSlotIndex : 0;
        int passedOrNextOrdinal = _nextCheckpointOrdinalBySlot.TryGetValue(slot, out int v) ? v : 0;

        int n = _sortedUniqueOrderIndices.Length;
        if (passedOrNextOrdinal >= n)
        {
            return 1f;
        }

        return Mathf.Clamp01(passedOrNextOrdinal / (float)n);
    }

    /// <summary>True when world-space feet/bottom should trigger a respawn to the last valid checkpoint pose.</summary>
    public bool ShouldFallRespawn(float feetWorldY)
    {
        return _fallRespawnEnabled && feetWorldY < _fallDeathWorldY;
    }

    /// <summary>Latest checkpoint this slot passed in order; else first checkpoint in the track.</summary>
    public bool TryGetRespawnPose(PlayerController player, out Vector3 position, out Quaternion rotation)
    {
        position = default;
        rotation = Quaternion.identity;
        if (player == null)
        {
            return false;
        }

        int slot = player.PlayerSlotIndex;
        if (_lastRespawnBySlot.TryGetValue(slot, out (Vector3 pos, Quaternion rot) snap))
        {
            position = snap.pos;
            rotation = snap.rot;
            return true;
        }

        if (_checkpoints != null && _checkpoints.Length > 0)
        {
            Transform t = _checkpoints[0].transform;
            position = t.position + Vector3.up * _respawnHeightAboveCheckpoint;
            rotation = t.rotation;
            return true;
        }

        return false;
    }
}
