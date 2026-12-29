using R3;
using TMPro;
using UnityEngine;

// 분쇄기 앞면에 붙은 숫자(모든 화면). 안에 든 목재 양(갈리기를 기다리는 양)을 보여 준다.
// 매 프레임 일 없음: 양이 바뀔 때만 바꾼다.
public class GrinderCountView : MonoBehaviour
{
    [SerializeField] private GrinderMachine _machine;
    [Tooltip("분쇄기 앞면에 붙은 숫자")]
    [SerializeField] private TMP_Text _countText;

    private void Awake()
    {
        _machine.StoredView.Subscribe(_stored => _countText.text = ShortNumber.Format(_stored)).AddTo(this);
    }
}
