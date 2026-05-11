using UnityEngine;

[CreateAssetMenu(fileName = "LootBoxTable", menuName = "Toon Rush/Loot Box Table", order = 0)]
public class LootBoxTable : ScriptableObject
{
    public LootBoxEntry[] Entries = new LootBoxEntry[0];

    public bool TryRoll(out LootBoxEntry chosen)
    {
        chosen = null;
        if (Entries == null || Entries.Length == 0)
        {
            return false;
        }

        float sum = 0f;
        foreach (LootBoxEntry e in Entries)
        {
            if (e != null && e.Weight > 0f)
            {
                sum += e.Weight;
            }
        }

        if (sum <= 0f)
        {
            return false;
        }

        float r = Random.Range(0f, sum);
        float acc = 0f;
        foreach (LootBoxEntry e in Entries)
        {
            if (e == null || e.Weight <= 0f)
            {
                continue;
            }

            acc += e.Weight;
            if (r <= acc)
            {
                chosen = e;
                return true;
            }
        }

        chosen = Entries[Entries.Length - 1];
        return chosen != null;
    }
}
