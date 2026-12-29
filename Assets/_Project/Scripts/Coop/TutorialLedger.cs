using System.Collections.Generic;
using UnityEngine;

// 튜토리얼 규칙(순수). 지금 단계의 목표만 세고, 목표에 닿으면 보상을 돌려주며 다음 단계로 간다(넘친 양은 버린다).
public sealed class TutorialLedger
{
    private readonly IReadOnlyList<TutorialStep> _steps;

    public TutorialLedger(IReadOnlyList<TutorialStep> _steps)
    {
        this._steps = _steps ?? new List<TutorialStep>();
    }

    public int StepIndex { get; private set; }

    public int Progress { get; private set; }

    public int StepCount => _steps.Count;

    public bool IsDone => StepIndex >= _steps.Count;

    /// <summary>지금 단계. 다 끝났으면 null.</summary>
    public TutorialStep Current => IsDone ? null : _steps[StepIndex];

    /// <summary>세이브에서 되살린다. 범위 밖 값은 잘라 넣고, 끝난 상태면 진행은 0.</summary>
    public void Restore(int _stepIndex, int _progress)
    {
        StepIndex = Mathf.Clamp(_stepIndex, 0, _steps.Count);
        Progress = IsDone ? 0 : Mathf.Clamp(_progress, 0, Current.Target - 1);
    }

    /// <summary>한 일을 센다. 지금 단계를 끝냈으면 그 보상을, 아니면 0을 돌려준다.</summary>
    public long Record(TutorialGoal _goal, int _amount)
    {
        if (IsDone || _amount <= 0 || Current.Goal != _goal)
        {
            return 0;
        }

        Progress += _amount;
        if (Progress < Current.Target)
        {
            return 0;
        }

        long _reward = Current.Reward;
        StepIndex++;
        Progress = 0;
        return _reward;
    }
}
