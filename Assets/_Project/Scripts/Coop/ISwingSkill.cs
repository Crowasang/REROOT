// 휘두르기 판정 뒤 서버에서 이어서 도는 스킬(파편·번개·도끼 던지기). 확률·대상은 스킬이 스스로 정한다.
public interface ISwingSkill
{
    void ServerOnSwing(in SwingContext _context);
}
