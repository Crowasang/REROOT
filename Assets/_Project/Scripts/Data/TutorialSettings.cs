using System.Collections.Generic;
using UnityEngine;

// 튜토리얼 단계 목록(순서대로). 팀이 같이 진행하고 단계를 끝낼 때마다 팀 돈을 준다.
[CreateAssetMenu(fileName = "TutorialSettings", menuName = "REROOT/Tutorial Settings")]
public class TutorialSettings : ScriptableObject
{
    [SerializeField] private List<TutorialStep> _steps = new();

    public IReadOnlyList<TutorialStep> Steps => _steps;
}
