using System.IO;
using System.Linq;
using NUnit.Framework;

// 협동 씬의 CoopLifetimeScope에 빈 연결이 있으면 게임이 시작되지 않는다. 씬을 열지 않고 파일로 확인한다.
public class CoopSceneWiringTests
{
    private const string SCENE_PATH = "Assets/_Project/Scenes/CoopScene.unity";
    private const string SCOPE = "Assembly-CSharp::CoopLifetimeScope";
    private const string EMPTY = ": {fileID: 0}";

    [Test]
    public void Scope_HasNoEmptyReferences()
    {
        string _block = File.ReadAllText(SCENE_PATH).Split("--- !u!").Single(_object => _object.Contains(SCOPE));
        string[] _empty = _block.Split('\n')
            .Select(_line => _line.TrimEnd())
            .Where(_line => _line.StartsWith("  _") && _line.EndsWith(EMPTY))
            .ToArray();
        CollectionAssert.IsEmpty(_empty);
    }
}
