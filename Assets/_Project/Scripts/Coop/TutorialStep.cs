using System;
using UnityEngine;

// 튜토리얼 한 단계: 무엇을(Goal) 몇 번(Target) 하면 팀 돈을 얼마(Reward) 주는지. Text는 영어(번역표로 바뀐다).
[Serializable]
public class TutorialStep
{
    [SerializeField] private TutorialGoal _goal;
    [SerializeField, Min(1)] private int _target = 1;
    [SerializeField, Min(0)] private long _reward;
    [SerializeField] private string _text;

    public TutorialStep(TutorialGoal _goal, int _target, long _reward, string _text)
    {
        this._goal = _goal;
        this._target = _target;
        this._reward = _reward;
        this._text = _text;
    }

    public TutorialGoal Goal => _goal;
    public int Target => Mathf.Max(1, _target);
    public long Reward => _reward;
    public string Text => _text;
}
