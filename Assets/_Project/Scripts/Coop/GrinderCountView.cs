using R3;
using TMPro;
using UnityEngine;

// 분쇄기 앞면에 붙은 숫자(모든 화면). 안에 든 목재 양(갈리기를 기다리는 양)을 보여 준다.
// 양이 바뀔 때만 바꾸고, 정화의 물결처럼 한 프레임에 수백 번 바뀌어도 글자는 한 번만 만든다.
public class GrinderCountView : MonoBehaviour
{
    [SerializeField] private GrinderMachine _machine;
    [Tooltip("분쇄기 앞면에 붙은 숫자")]
    [SerializeField] private TMP_Text _countText;

    private void Awake()
    {
        _machine.StoredView.ThrottleLastFrame(1).Subscribe(_stored => _countText.text = ShortNumber.Format(_stored)).AddTo(this);
    }
}
