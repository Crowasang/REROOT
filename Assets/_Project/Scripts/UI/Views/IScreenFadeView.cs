// 화면 전체를 덮는 검은 판(엔딩 심기 연출의 암전).
public interface IScreenFadeView
{
    /// <summary>0 = 안 보임, 1 = 새까맘</summary>
    void SetAlpha(float _alpha);
}
