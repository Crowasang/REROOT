using UnityEngine;

// 같은 파티클을 여러 자리에서 터뜨린다. 자리마다 파티클 오브젝트를 켜고 끄지 않고, 종류마다 하나를 늘 틀어 두고
// 자리만 옮기며 한 번에 뿌린다(한 번 휘둘러 수십 그루가 맞아도 오브젝트·그리기 묶음이 하나다).
public sealed class ParticleBurst
{
    private readonly ParticleSystem _system;
    private readonly Transform _transform;
    private readonly int _countPerBurst;
    private readonly int _maxParticles;

    /// <summary>한 번에 뿌리는 수는 프리팹의 첫 Burst를 따른다. _maxBursts = 화면에 함께 떠 있을 수 있는 묶음 수.</summary>
    public ParticleBurst(ParticleSystem _prefab, Transform _parent, float _scale, int _maxBursts)
    {
        _system = Object.Instantiate(_prefab, _parent);
        _transform = _system.transform;
        _transform.rotation = Quaternion.identity;
        _transform.localScale = Vector3.one * _scale;
        _countPerBurst = CountOf(_prefab);
        _maxParticles = _countPerBurst * Mathf.Max(1, _maxBursts);

        ParticleSystem.MainModule _main = _system.main;
        _main.loop = true;
        _main.maxParticles = _maxParticles;
        // 자리를 옮겨도 이미 뿌린 것은 그 자리에 남는다.
        _main.simulationSpace = ParticleSystemSimulationSpace.World;
        _main.stopAction = ParticleSystemStopAction.None;
        ParticleSystem.EmissionModule _emission = _system.emission;
        _emission.enabled = false;
        _system.gameObject.SetActive(true);
        _system.Play(true);
    }

    /// <summary>이 자리에서 한 번 터뜨린다. 이미 가득 떠 있으면 건너뛴다.</summary>
    public void Play(Vector3 _position)
    {
        if (_system.particleCount + _countPerBurst > _maxParticles)
        {
            return;
        }

        _transform.position = _position;
        _system.Emit(_countPerBurst);
    }

    /// <summary>떠 있는 것을 모두 지운다.</summary>
    public void Clear()
    {
        _system.Clear(true);
    }

    /// <summary>프리팹의 첫 Burst가 뿌리는 수(없으면 1).</summary>
    public static int CountOf(ParticleSystem _prefab)
    {
        ParticleSystem.EmissionModule _emission = _prefab.emission;
        return _emission.burstCount > 0 ? Mathf.Max(1, Mathf.RoundToInt(_emission.GetBurst(0).count.constantMax)) : 1;
    }
}
