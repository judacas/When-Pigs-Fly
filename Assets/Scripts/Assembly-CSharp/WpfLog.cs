using UnityEngine;

internal static class WpfLog
{
    [System.Serializable]
    private sealed class Record
    {
        public int version;
        public string eventName;
        public int level;
        public int lives;
    }

    internal static void Emit(string eventName, int level, int lives)
    {
        Debug.Log("[WPF] " + JsonUtility.ToJson(new Record
        {
            version = 1,
            eventName = eventName,
            level = level,
            lives = lives
        }));
    }
}
