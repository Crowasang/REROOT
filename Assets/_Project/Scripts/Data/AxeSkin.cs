using System;
using UnityEngine;

// 도끼 모델 하나와 녹슨 도끼 기준 차이(녹슨 도끼 자체는 위치 0·회전 0·크기 1). 손잡이가 녹슨 도끼 손잡이와 겹치게 맞춘다.
[Serializable]
public struct AxeSkin
{
    [SerializeField] private GameObject _model;
    [SerializeField] private Vector3 _localPosition;
    [SerializeField] private Vector3 _localEuler;
    [SerializeField, Min(0.001f)] private float _scale;

    public GameObject Model => _model;
    public Vector3 LocalPosition => _localPosition;
    public Vector3 LocalEuler => _localEuler;
    public float Scale => _scale;
}
