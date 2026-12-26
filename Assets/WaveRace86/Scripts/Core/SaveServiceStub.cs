// Wave Race 86 — save-data seam (OpenSpec task 3.4).
//
// Task 3.4 (RiderDefinition/TuningPreset) needs persistence "via SaveServiceStub
// that is swapped for the real one in group 6": task 6.4 implements
// Scripts/Core/SaveService.cs (JSON in persistentDataPath, via
// IPlatformServices.SaveDataDirectory) and replaces this stub. The seam is the
// minimal ISaveService key/value interface below — gameplay code (TuningStore,
// later OptionsMenu/records) depends on the interface, never on the storage
// format, so the swap in 6.4 touches no caller.
//
// The stub is an in-memory dictionary: it survives within one process (the
// self-test simulates a session restart by building a new consumer over the
// same stub) but NOT across real game restarts — that is the real SaveService's
// job. Assumptions are logged in design/assumptions-log.md (task 3.4).

using System.Collections.Generic;

/// <summary>
/// Key/value save-data access. Implementations: <see cref="SaveServiceStub"/>
/// (in-memory, task 3.4) and the real JSON SaveService (task 6.4). Keys are
/// opaque strings (e.g. "tuning/watercraft-1"); values are strings.
/// </summary>
public interface ISaveService
{
    /// <summary>Returns the stored value for <paramref name="key"/>, or null
    /// when nothing is stored under that key.</summary>
    string Load(string key);

    /// <summary>Stores <paramref name="value"/> under <paramref name="key"/>,
    /// replacing any previous value. Returns true on success.</summary>
    bool Save(string key, string value);

    /// <summary>Removes the entry under <paramref name="key"/>. Returns true
    /// when an entry was removed, false when the key was unknown.</summary>
    bool Delete(string key);

    /// <summary>True when an entry exists under <paramref name="key"/>.</summary>
    bool ContainsKey(string key);
}

/// <summary>
/// In-memory <see cref="ISaveService"/> stand-in for the real SaveService
/// (task 6.4). Deterministic and headless-safe; not persisted across processes.
/// </summary>
public sealed class SaveServiceStub : ISaveService
{
    private readonly Dictionary<string, string> data = new Dictionary<string, string>();

    /// <summary>Number of stored entries (test/diagnostic helper).</summary>
    public int Count => data.Count;

    public string Load(string key)
    {
        return data.TryGetValue(key, out string value) ? value : null;
    }

    public bool Save(string key, string value)
    {
        data[key] = value;
        return true;
    }

    public bool Delete(string key)
    {
        return data.Remove(key);
    }

    public bool ContainsKey(string key)
    {
        return data.ContainsKey(key);
    }

    /// <summary>Removes every entry (test/diagnostic helper).</summary>
    public void Clear()
    {
        data.Clear();
    }
}