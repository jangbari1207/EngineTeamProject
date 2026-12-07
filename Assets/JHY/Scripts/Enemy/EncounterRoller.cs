using UnityEngine;

public class EncounterRoller : MonoBehaviour
{
    public float voltagePerRoom = 3f;
    public int cooldownSteps = 50;

    public float Voltage { get; private set; }

    private int _lastChaseEndSteps;

    private void Awake()
    {
        _lastChaseEndSteps = -cooldownSteps;
    }

    public void AddVoltage()
    {
        Voltage = Mathf.Min(100f, Voltage + voltagePerRoom);
    }

    public bool Roll(Room room, int steps)
    {
        if (room.noEncount || room.isSafeRoom) return false;
        if (steps - _lastChaseEndSteps < cooldownSteps) return false;
        if (Random.Range(0f, 100f) >= room.encountChance + Voltage) return false;

        Voltage = 0f;
        return true;
    }

    public void MarkChaseEnded(int steps)
    {
        _lastChaseEndSteps = steps;
    }
}
