using UnityEngine;
using VContainer;
using VContainer.Unity;

// 엔딩 씬의 조립 담당. 씬 전환(ISceneLoader)은 부모인 RootLifetimeScope에서 받는다.
public class EndingLifetimeScope : LifetimeScope
{
    [SerializeField] private EndingPanel _endingPanel;

    protected override void Configure(IContainerBuilder _builder)
    {
        _builder.RegisterComponent(_endingPanel).AsImplementedInterfaces();
        _builder.RegisterEntryPoint<EndingFlow>();
    }
}
