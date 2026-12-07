using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct SaveData_JCY
{
    public int version;
    public int sceneIndex;
    public string sceneName;
    public string savedAt;
    public float playTime;
    public List<SaveEntry_JCY> entries;
}

[Serializable]
public struct SaveEntry_JCY
{
    public string id;
    public string json;
}

[Serializable]
public struct TransformSaveData_JCY
{
    public Vector3 position;
    public bool active;
}

[Serializable]
public struct PlayerSaveData_JCY
{
    public Vector3 position;
    public string cameraBoundsPath;
}

[Serializable]
public struct OrganSaveData_JCY
{
    public int degree;
    public float stamina;
}

[Serializable]
public struct DoorSaveData_JCY
{
    public bool isLocked;
    public bool keyUnlocked;
    public bool passwordUnlocked;
    public bool hasPlayedUseDialogue;
    public bool oneWayPassed;
}

[Serializable]
public struct QuestSaveData_JCY
{
    public int currentStep;
}

[Serializable]
public struct ItemStackSaveData_JCY
{
    public int slotIndex;
    public string itemId;
    public int count;
}

[Serializable]
public struct DroppedItemSaveData_JCY
{
    public string itemId;
    public int count;
    public Vector3 position;
}

[Serializable]
public struct InventorySaveData_JCY
{
    public List<ItemStackSaveData_JCY> items;
    public List<DroppedItemSaveData_JCY> droppedItems;
}

[Serializable]
public struct ItemPickupSaveData_JCY
{
    public bool picked;
    public int quantity;
}

[Serializable]
public struct ItemGiverSaveData_JCY
{
    public int quantity;
}

[Serializable]
public struct LadderSaveData_JCY
{
    public bool placed;
}

[Serializable]
public struct FlagSaveData_JCY
{
    public bool done;
}

[Serializable]
public struct KeyChoiceSaveData_JCY
{
    public bool done;
    public List<int> removedWrongKeys;
}
