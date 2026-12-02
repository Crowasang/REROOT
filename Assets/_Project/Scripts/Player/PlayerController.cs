using R3;
using UnityEngine;
using UnityEngine.InputSystem;

// 바깥(매니저)이 플레이어를 다루는 창구. 입력·이동·공격 컴포넌트를 직접 건드리지 않고 이 인터페이스만 쓴다.
[RequireComponent(typeof(PlayerInput), typeof(PlayerMovement), typeof(PlayerAttack))]
public class PlayerController : MonoBehaviour, IPlayerControl
{
    private PlayerInput _playerInput;
    private PlayerMovement _movement;
    private PlayerAttack _attack;
    private Observable<DamageHit> _onDamageDealt;

    public Transform Transform => transform;
    public Observable<Unit> OnSwing => _attack.OnSwing;

    // 기본 공격과 패시브 스킬(도끼 날리기, 번개)이 낸 대미지를 모두 합친 것
    public Observable<DamageHit> OnDamageDealt => _onDamageDealt;

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _movement = GetComponent<PlayerMovement>();
        _attack = GetComponent<PlayerAttack>();

        IDamageSource[] _sources = GetComponents<IDamageSource>();
        var _streams = new Observable<DamageHit>[_sources.Length];
        for (int i = 0; i < _sources.Length; i++)
        {
            _streams[i] = _sources[i].OnDamageDealt;
        }

        _onDamageDealt = Observable.Merge(_streams);
    }

    public void SetControlEnabled(bool _isEnabled)
    {
        if (_isEnabled)
        {
            _playerInput.ActivateInput();
            return;
        }

        _playerInput.DeactivateInput();

        // 입력을 끌 때 마지막 이동 입력이 남아 계속 미끄러지지 않도록 멈춘다.
        _movement.Stop();
    }
}
