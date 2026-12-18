using System;
using System.Collections.Generic;
using UnityEngine;

// 도끼 단계별 손에 드는 모델. 0번은 기본 녹슨 도끼이고, 단계(AxeTier 스탯)가 오를 때마다 다음 모델을 쓴다.
[CreateAssetMenu(fileName = "AxeSkinSettings", menuName = "REROOT/Coop/Axe Skin Settings")]
public class AxeSkinSettings : ScriptableObject
{
    [SerializeField] private AxeSkin[] _skins = Array.Empty<AxeSkin>();

    public IReadOnlyList<AxeSkin> Skins => _skins;
}
