using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 씬이 내려갈 때(오브젝트 파괴 순서가 정해져 있지 않음) 정리 작업이 끊기지 않아야 한다.
public class SceneTeardownTests
{
    private sealed class ThrowingState : IGameState
    {
        public void Enter(IGameStateMachine _owner)
        {
        }

        public void Exit()
        {
            throw new InvalidOperationException("이미 파괴된 화면");
        }
    }

    [Test]
    public void StateMachineDispose_ExitThrows_DoesNotThrow()
    {
        GameStateMachine _machine = new(new IGameState[] { new ThrowingState() });
        _machine.ChangeState<ThrowingState>();

        LogAssert.Expect(LogType.Exception, new Regex("이미 파괴된 화면"));
        Assert.DoesNotThrow(() => _machine.Dispose());
    }

    [Test]
    public void UpgradeTreePanel_HideAfterDestroyed_DoesNotThrow()
    {
        GameObject _go = new("UpgradeTreePanel");
        UpgradeTreePanel _panel = _go.AddComponent<UpgradeTreePanel>();
        UnityEngine.Object.DestroyImmediate(_go);

        Assert.DoesNotThrow(() =>
        {
            _panel.HideEndingConfirm();
            _panel.Hide();
        });
    }

    [Test]
    public void SessionEndPanel_HideAfterDestroyed_DoesNotThrow()
    {
        GameObject _go = new("SessionEndPanel");
        SessionEndPanel _panel = _go.AddComponent<SessionEndPanel>();
        UnityEngine.Object.DestroyImmediate(_go);

        Assert.DoesNotThrow(() => _panel.Hide());
    }
}
