using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serializable key-value pair used by SerializableDictionary.
/// </summary>
[Serializable]
public struct SerializableKeyValuePair<TKey, TValue>
{
    public TKey Key;
    public TValue Value;
}

/// <summary>
/// Unity-serializable dictionary wrapper.
/// Stores data as a serializable list while exposing
/// a dictionary-like API at runtime.
/// </summary>
[Serializable]
public class SerializableDictionary<TKey, TValue> :
    IReadOnlyDictionary<TKey, TValue>,
    ISerializationCallbackReceiver
{
    [SerializeField]
    private List<SerializableKeyValuePair<TKey, TValue>> entries = new();

    private Dictionary<TKey, TValue> dictionaryCache;

    /// <summary>
    /// Rebuilds the runtime dictionary cache from serialized entries.
    /// </summary>
    private void RebuildCache()
    {
        dictionaryCache = new Dictionary<TKey, TValue>();

        foreach (var entry in entries)
        {
            dictionaryCache[entry.Key] = entry.Value;
        }
    }

    /// <summary>
    /// Provides access to the runtime dictionary cache.
    /// </summary>
    private Dictionary<TKey, TValue> RuntimeDictionary
    {
        get
        {
            if (dictionaryCache == null)
            {
                RebuildCache();
            }

            return dictionaryCache;
        }
    }

    /// <summary>
    /// Accesses a value by key.
    /// </summary>
    public TValue this[TKey key] => RuntimeDictionary[key];

    /// <summary>
    /// Enumerates all keys.
    /// </summary>
    public IEnumerable<TKey> Keys => RuntimeDictionary.Keys;

    /// <summary>
    /// Enumerates all values.
    /// </summary>
    public IEnumerable<TValue> Values => RuntimeDictionary.Values;

    /// <summary>
    /// Total number of entries.
    /// </summary>
    public int Count => RuntimeDictionary.Count;

    /// <summary>
    /// Determines whether the specified key exists.
    /// </summary>
    public bool ContainsKey(TKey key)
    {
        return RuntimeDictionary.ContainsKey(key);
    }

    /// <summary>
    /// Attempts to retrieve a value by key.
    /// </summary>
    public bool TryGetValue(TKey key, out TValue value)
    {
        return RuntimeDictionary.TryGetValue(key, out value);
    }

    /// <summary>
    /// Sets or overwrites a runtime entry and mirrors it into the serialized list.
    /// </summary>
    public void Set(TKey key, TValue value)
    {
        RuntimeDictionary[key] = value;
        for (int i = 0; i < entries.Count; i++)
        {
            if (EqualityComparer<TKey>.Default.Equals(entries[i].Key, key))
            {
                var pair = entries[i];
                pair.Value = value;
                entries[i] = pair;
                return;
            }
        }

        entries.Add(new SerializableKeyValuePair<TKey, TValue> { Key = key, Value = value });
    }

    /// <summary>
    /// Returns a dictionary enumerator.
    /// </summary>
    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
    {
        return RuntimeDictionary.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <summary>
    /// Implicit conversion to Dictionary.
    /// </summary>
    public static implicit operator Dictionary<TKey, TValue>(
        SerializableDictionary<TKey, TValue> source)
    {
        return source.RuntimeDictionary;
    }

    public void OnBeforeSerialize()
    {
    }

    public void OnAfterDeserialize()
    {
        dictionaryCache = null;
    }
}


[Serializable]
public class ResourceCostDictionary
    : SerializableDictionary<ResourceType, int>
{
}

[Serializable]
public class CommandActionDictionary
    : SerializableDictionary<CommandAction, int>
{
}


/// <summary>
/// Shared nearest-era lookup for int-keyed era dictionaries.
/// Exact key wins; otherwise picks the closest key scanning low → high
/// (ties keep the lower era).
/// </summary>
public static class EraDictionaryLookup
{
    /// <summary>
    /// Resolves <paramref name="era"/> to a stored entry, using nearest-era fallback.
    /// </summary>
    public static bool TryGetNearest<TValue>(
        SerializableDictionary<int, TValue> source,
        int era,
        out TValue value,
        out int resolvedEra)
    {
        value = default;
        resolvedEra = era;

        if (source == null || source.Count == 0)
            return false;

        if (source.TryGetValue(era, out value))
        {
            resolvedEra = era;
            return true;
        }

        bool found = false;
        int bestKey = 0;
        int bestDist = int.MaxValue;

        List<int> keys = new List<int>(source.Keys);
        keys.Sort();

        foreach (int key in keys)
        {
            int dist = Mathf.Abs(key - era);
            if (!found || dist < bestDist)
            {
                found = true;
                bestDist = dist;
                bestKey = key;
            }
        }

        if (!found)
            return false;

        resolvedEra = bestKey;
        return source.TryGetValue(bestKey, out value);
    }
}

/// <summary>
/// Prefab variants keyed by era index.
/// </summary>
[Serializable]
public class PrefabPerEraDictionary : SerializableDictionary<int, GameObject>
{
    /// <summary>
    /// Returns the prefab for <paramref name="era"/>, or the nearest era entry.
    /// </summary>
    public bool TryGetForEra(int era, out GameObject prefab) =>
        EraDictionaryLookup.TryGetNearest(this, era, out prefab, out _);

    /// <summary>
    /// Returns the prefab for <paramref name="era"/>, or the nearest era entry,
    /// and the resolved era key that was used.
    /// </summary>
    public bool TryGetForEra(int era, out GameObject prefab, out int resolvedEra) =>
        EraDictionaryLookup.TryGetNearest(this, era, out prefab, out resolvedEra);

    /// <summary>
    /// Returns the prefab for <paramref name="era"/>, or the nearest era entry; otherwise null.
    /// </summary>
    public GameObject GetForEra(int era) =>
        TryGetForEra(era, out GameObject prefab) ? prefab : null;
}

/// <summary>
/// Unit <see cref="EraStats"/> keyed by era index.
/// </summary>
[Serializable]
public class UnitStatsPerEraDictionary : SerializableDictionary<int, EraStats>
{
    /// <summary>
    /// Returns era stats for <paramref name="era"/>, or the nearest era entry.
    /// </summary>
    public bool TryGetForEra(int era, out EraStats eraStats) =>
        EraDictionaryLookup.TryGetNearest(this, era, out eraStats, out _);

    /// <summary>
    /// Returns era stats for <paramref name="era"/>, or the nearest era entry,
    /// and the resolved era key that was used.
    /// </summary>
    public bool TryGetForEra(int era, out EraStats eraStats, out int resolvedEra) =>
        EraDictionaryLookup.TryGetNearest(this, era, out eraStats, out resolvedEra);

    /// <summary>
    /// Returns era stats for <paramref name="era"/>, or the nearest era entry; otherwise null.
    /// </summary>
    public EraStats GetForEra(int era) =>
        TryGetForEra(era, out EraStats eraStats) ? eraStats : null;
}

/// <summary>
/// Building <see cref="EraStatsBuilding"/> keyed by era index.
/// </summary>
[Serializable]
public class BuildingStatsPerEraDictionary : SerializableDictionary<int, EraStatsBuilding>
{
    /// <summary>
    /// Returns era stats for <paramref name="era"/>, or the nearest era entry.
    /// </summary>
    public bool TryGetForEra(int era, out EraStatsBuilding eraStats) =>
        EraDictionaryLookup.TryGetNearest(this, era, out eraStats, out _);

    /// <summary>
    /// Returns era stats for <paramref name="era"/>, or the nearest era entry,
    /// and the resolved era key that was used.
    /// </summary>
    public bool TryGetForEra(int era, out EraStatsBuilding eraStats, out int resolvedEra) =>
        EraDictionaryLookup.TryGetNearest(this, era, out eraStats, out resolvedEra);

    /// <summary>
    /// Returns era stats for <paramref name="era"/>, or the nearest era entry; otherwise null.
    /// </summary>
    public EraStatsBuilding GetForEra(int era) =>
        TryGetForEra(era, out EraStatsBuilding eraStats) ? eraStats : null;
}