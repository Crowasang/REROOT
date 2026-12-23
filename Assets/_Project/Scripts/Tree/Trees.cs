using UnityEngine;

// 나무 프리팹의 루트. 모델(ForestModels가 메시·재질을 꺼내 쓴다)과 길을 막는 콜라이더를 함께 들고 있다.
// 체력·판정은 숲(IForest)이 번호로 맡고, 모습은 ForestInstanceRenderer가 그린다. 실행 중에는 콜라이더 모양만 베껴 길을 막는다(TreePool).
public abstract class Trees : MonoBehaviour
{
}
