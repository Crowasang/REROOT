using System;
using R3;
using UnityEngine;

// 다른 사람에게 보이는 몸의 디딘 발을 땅에 붙인다(모든 화면). 걷기 동작을 다리가 짧은 치비에 옮기면 디딘 발이 최대 9cm 떠서 공중에 뜬 것처럼 보인다.
// 매 프레임 애니메이션이 끝난 뒤 가장 낮은 발바닥을 찾아 몸 높이만 맞춘다. 점프는 플레이어 전체가 올라가므로 그대로 뜬다.
public class FootGrounder : MonoBehaviour
{
    [Serializable]
    private struct SolePoints
    {
        public HumanBodyBones Bone;
        [Tooltip("뼈 기준 발바닥 자리들(모델에서 뽑은 값)")]
        public Vector3[] Points;
    }

    [Tooltip("높이를 맞출 몸의 애니메이터(휴머노이드). 이 오브젝트의 높이를 옮긴다")]
    [SerializeField] private Animator _body;
    [SerializeField] private SolePoints[] _soles;
    [Tooltip("몸을 옮기는 최대 거리(m)")]
    [SerializeField, Min(0f)] private float _maxCorrection = 0.2f;

    private Transform[] _bones;
    private float _restOffset;
    private IDisposable _subscription;

    private void Awake()
    {
        _restOffset = _body.transform.localPosition.y;
        _bones = Array.ConvertAll(_soles, _sole => _body.GetBoneTransform(_sole.Bone));
    }

    private void OnEnable()
    {
        // 애니메이션이 뼈를 옮긴 뒤, 화면을 그리기 전
        _subscription = Observable.EveryUpdate(UnityFrameProvider.PostLateUpdate).Subscribe(_ => Ground());
    }

    private void OnDisable()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    private void Ground()
    {
        float _lowest = float.MaxValue;
        for (int _i = 0; _i < _bones.Length; _i++)
        {
            if (_bones[_i] == null)
            {
                continue;
            }

            foreach (Vector3 _point in _soles[_i].Points)
            {
                _lowest = Mathf.Min(_lowest, _bones[_i].TransformPoint(_point).y);
            }
        }

        if (_lowest >= float.MaxValue)
        {
            return;
        }

        Transform _root = _body.transform;
        Vector3 _position = _root.localPosition;
        _position.y = FootGrounding.Offset(_position.y, _lowest, transform.position.y, _restOffset, _maxCorrection);
        _root.localPosition = _position;
    }
}
