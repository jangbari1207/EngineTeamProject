using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────
// 세이브 파일에 들어가는 구조체 모음.
// JsonUtility 규칙:
//   - [Serializable] 이 붙어 있어야 함
//   - public 필드 또는 [SerializeField] private 필드만 저장됨 (프로퍼티 X)
//   - Dictionary, DateTime, 다차원 배열은 저장 안 됨 → List / string 으로 대체
//   - Vector2/3, Color, Quaternion 같은 유니티 기본 타입은 저장 가능
// ─────────────────────────────────────────────────────────────

/// <summary>세이브 파일 한 개(슬롯)의 루트 데이터</summary>
[Serializable]
public struct SaveData_JCY
{
    public int version;          // 세이브 포맷 버전 (구조 바뀌면 올리기)
    public int sceneIndex;       // 저장한 씬의 Build Settings 번호 (Build Settings 에 없는 씬이면 -1)
    public string sceneName;     // 저장한 씬 이름 (씬 순서가 바뀌었을 때 확인용)
    public string savedAt;       // 저장 시각 (DateTime은 직렬화가 안 돼서 문자열)
    public float playTime;       // 누적 플레이 시간(초)
    public List<SaveEntry_JCY> entries; // ISaveable_JCY 하나당 한 줄
}

/// <summary>ISaveable_JCY 하나의 저장값. json 에는 각 오브젝트가 만든 구조체 JSON이 들어간다.</summary>
[Serializable]
public struct SaveEntry_JCY
{
    public string id;
    public string json;
}

// ─────────────────────────────────────────────────────────────
// 아래는 오브젝트별로 쓸 수 있는 저장 구조체들.
// ISaveable_JCY 를 붙인 스크립트에서
//   CaptureState : return JsonUtility.ToJson(new XXXSaveData_JCY { ... });
//   RestoreState : var data = JsonUtility.FromJson<XXXSaveData_JCY>(json);
// 처럼 쓰면 된다. 필요한 구조체는 여기 계속 추가.
// ─────────────────────────────────────────────────────────────

/// <summary>위치 / 활성 상태 (SaveableTransform_JCY 에서 사용)</summary>
[Serializable]
public struct TransformSaveData_JCY
{
    public Vector3 position;
    public bool active;
}

/// <summary>플레이어 (PlayerSaveable_JCY 에서 사용)</summary>
[Serializable]
public struct PlayerSaveData_JCY
{
    public Vector3 position;
    public string cameraBoundsPath; // 카메라 Confiner 가 쓰던 방 콜라이더의 하이어라키 경로 (문 지나갈 때 바뀜)
}

/// <summary>장기 하나 (눈 / 다리 / 심장)</summary>
[Serializable]
public struct OrganSaveData_JCY
{
    public int degree;    // 변형 단계
    public float stamina; // 기력
}

/// <summary>문 잠금 상태</summary>
[Serializable]
public struct DoorSaveData_JCY
{
    public bool isLocked;
    public bool keyUnlocked;
    public bool passwordUnlocked;
    public bool hasPlayedUseDialogue;
    public bool oneWayPassed;
}

/// <summary>퀘스트 진행도</summary>
[Serializable]
public struct QuestSaveData_JCY
{
    public int currentStep;
}

/// <summary>인벤토리 아이템 한 칸</summary>
[Serializable]
public struct ItemStackSaveData_JCY
{
    public int slotIndex; // 몇 번째 슬롯이었는지
    public string itemId; // ScriptableObject 참조는 저장 안 되므로 에셋 이름으로 저장 (ItemDatabase_JCY 로 다시 찾음)
    public int count;
}

/// <summary>인벤토리에서 버려서 바닥에 떨어진 아이템</summary>
[Serializable]
public struct DroppedItemSaveData_JCY
{
    public string itemId;
    public int count;
    public Vector3 position;
}

/// <summary>인벤토리 전체</summary>
[Serializable]
public struct InventorySaveData_JCY
{
    public List<ItemStackSaveData_JCY> items;
    public List<DroppedItemSaveData_JCY> droppedItems;
}

/// <summary>맵에 놓인 아이템 (Item) - 주웠는지 / 남은 개수</summary>
[Serializable]
public struct ItemPickupSaveData_JCY
{
    public bool picked;
    public int quantity;
}

/// <summary>아이템 주는 오브젝트 (ItemGiver) - 남은 개수</summary>
[Serializable]
public struct ItemGiverSaveData_JCY
{
    public int quantity;
}

/// <summary>사다리 설치 (CutRoadForLadder)</summary>
[Serializable]
public struct LadderSaveData_JCY
{
    public bool placed;
}

/// <summary>한 번만 일어나는 이벤트/대화 등 on/off 플래그</summary>
[Serializable]
public struct FlagSaveData_JCY
{
    public bool done;
}

/// <summary>열쇠 테이블 (KeyColorChoice). done 이름이 FlagSaveData 와 같아서 예전 세이브도 그대로 읽힌다</summary>
[Serializable]
public struct KeyChoiceSaveData_JCY
{
    public bool done;                 // 파란 열쇠를 가져갔는지
    public List<int> removedWrongKeys; // 잘못 골라서 테이블에서 사라진 열쇠 (wrongKeys 배열 번호)
}
