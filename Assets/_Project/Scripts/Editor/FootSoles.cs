using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// FootGrounder가 쓰는 발바닥 자리(뼈 기준)로 지금 자세의 발바닥 높이를 잰다(에디터 도구·테스트용).
public class FootSoles
{
    private readonly List<(Transform Bone, bool IsLeft, Vector3 Point)> _points = new();

    public FootSoles(FootGrounder _grounder, Animator _body)
    {
        SerializedProperty _soles = new SerializedObject(_grounder).FindProperty("_soles");
        for (int i = 0; i < _soles.arraySize; i++)
        {
            SerializedProperty _sole = _soles.GetArrayElementAtIndex(i);
            var _bone = (HumanBodyBones)_sole.FindPropertyRelative("Bone").intValue;
            Transform _transform = _body.GetBoneTransform(_bone);
            SerializedProperty _list = _sole.FindPropertyRelative("Points");
            for (int p = 0; _transform != null && p < _list.arraySize; p++)
            {
                _points.Add((_transform, _bone is HumanBodyBones.LeftFoot or HumanBodyBones.LeftToes, _list.GetArrayElementAtIndex(p).vector3Value));
            }
        }
    }

    /// <summary>두 발에서 가장 낮은 발바닥의 세계 높이</summary>
    public float Lowest() => Mathf.Min(Lowest(true), Lowest(false));

    /// <summary>한쪽 발에서 가장 낮은 발바닥의 세계 높이</summary>
    public float Lowest(bool _isLeft)
    {
        float _low = float.MaxValue;
        foreach (var _point in _points)
        {
            if (_point.IsLeft == _isLeft)
            {
                _low = Mathf.Min(_low, _point.Bone.TransformPoint(_point.Point).y);
            }
        }

        return _low;
    }
}
