using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class OragansManager_JCY : MonoBehaviour
{
    public Hart_JCY _hart;
    public Eye_JCY _eye;
    [SerializeField] private Leg_JCY _leg;

    private float _lastShiftTime = float.NegativeInfinity;
    private const float DoubleShiftWindow = 1f;

    [Header("디버그")]
    [SerializeField] private bool showStaminaDebug = true;

    private void Update()
    {
        TickOrgan(_hart);
        TickOrgan(_eye);
        TickOrgan(_leg);

        if (Keyboard.current != null &&
            (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame))
        {
            if (Time.time - _lastShiftTime <= DoubleShiftWindow)
            {
                if (_leg != null)
                    _leg.Deformation(1);
                _lastShiftTime = float.NegativeInfinity;
            }
            else
            {
                _lastShiftTime = Time.time;
            }
        }

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            _hart.Deformation(1);
        }
        
        if (Keyboard.current.qKey.wasPressedThisFrame)
        { 
            _eye.Deformation(1);
        }
        
        if (Keyboard.current.yKey.wasPressedThisFrame)
        {
            Debug.Log("[OragansManager_JCY] Y 키 입력: 눈 치유 요청");
            if (_eye != null)
                _eye.Deformation(-1);
            else
                Debug.LogWarning("[OragansManager_JCY] Eye_JCY가 연결되지 않아 눈을 치유할 수 없습니다.", this);
        }
    }

    private void TickOrgan(IOrgansEffects_JCY organ)
    {
        if (organ != null)
            organ.TickStamina(Time.deltaTime);
    }

    private void OnGUI() //테스트용 UI
    {
        if (!showStaminaDebug)
            return;

        GUI.Label(new Rect(10, 10, 400, 22), Line("눈", _eye));
        GUI.Label(new Rect(10, 30, 400, 22), Line("다리", _leg));
        GUI.Label(new Rect(10, 50, 400, 22), Line("심장", _hart));
    }

    private string Line(string label, IOrgansEffects_JCY organ)
    {
        if (organ == null) return label + ": 없음";
        return $"{label}  변형 {organ.CurrentDegree}단계  기력 {organ.Stamina:0.0}/{organ.MaxStamina:0}";
    }
}
