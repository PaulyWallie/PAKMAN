using System;
using System.Collections.Generic;
using UnityEngine;

public enum AbilityType
{
    DoubleJump,
    Dash,
    WallCling,
    WallJump,
    Glide
}

[Serializable]
public class PlayerProgressData
{
    public int upgradeSkulls;
    public List<string> collectedUpgradeSkullIds = new List<string>();
}

public static class PlayerProgress
{
    private const string SaveKey = "PlayerProgress";
    private static PlayerProgressData _data;

    private static PlayerProgressData Data
    {
        get
        {
            if (_data == null)
            {
                try { _data = JsonUtility.FromJson<PlayerProgressData>(PlayerPrefs.GetString(SaveKey, "{}")); }
                catch (ArgumentException) { Debug.LogWarning("Invalid player progress save; using empty progress."); }
                if (_data == null) _data = new PlayerProgressData();
                if (_data.collectedUpgradeSkullIds == null) _data.collectedUpgradeSkullIds = new List<string>();
            }
            return _data;
        }
    }

    public static int UpgradeSkulls => Data.upgradeSkulls;
    public static bool DoubleJumpUnlocked => UpgradeSkulls >= 1;
    public static bool DashUnlocked => UpgradeSkulls >= 2;
    public static bool WallClingUnlocked => UpgradeSkulls >= 3;
    public static bool WallJumpUnlocked => UpgradeSkulls >= 4;
    public static bool GlideUnlocked => UpgradeSkulls >= 5;

    public static event Action<AbilityType> AbilityUnlocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache()
    {
        _data = null;
        AbilityUnlocked = null;
    }

    public static bool IsCollected(string id) => Data.collectedUpgradeSkullIds.Contains(id);

    public static bool CollectUpgradeSkull(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || IsCollected(id)) return false;

        Data.collectedUpgradeSkullIds.Add(id);
        Data.upgradeSkulls++;
        Save();

        switch (Data.upgradeSkulls)
        {
            case 1:
                AbilityUnlocked?.Invoke(AbilityType.DoubleJump);
                break;
            case 2:
                AbilityUnlocked?.Invoke(AbilityType.Dash);
                break;
            case 3:
                AbilityUnlocked?.Invoke(AbilityType.WallCling);
                break;
            case 4:
                AbilityUnlocked?.Invoke(AbilityType.WallJump);
                break;
            case 5:
                AbilityUnlocked?.Invoke(AbilityType.Glide);
                break;
        }

        return true;
    }

    public static void ResetForNewGame()
    {
        _data = new PlayerProgressData();
        Save();
    }

    private static void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }
}
