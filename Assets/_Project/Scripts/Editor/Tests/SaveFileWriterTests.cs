using System.IO;
using NUnit.Framework;

// 세이브 파일 쓰기: 끌 때 저장과 뒤에서 돌던 저장이 겹쳐도 늦게 모은 값이 남는다.
public class SaveFileWriterTests
{
    private string _folder;
    private string _path;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "reroot_save_" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _path = Path.Combine(_folder, "save.json");
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_folder, true);

    [Test]
    public void Write_Newer_ReplacesFile()
    {
        SaveFileWriter _writer = new(_path);

        _writer.Write(_writer.NextOrder(), "first");
        _writer.Write(_writer.NextOrder(), "second");

        Assert.AreEqual("second", File.ReadAllText(_path));
        Assert.AreEqual(1, Directory.GetFiles(_folder).Length);
    }

    [Test]
    public void Write_OlderFinishesLate_KeepsNewer()
    {
        SaveFileWriter _writer = new(_path);
        int _old = _writer.NextOrder();
        int _new = _writer.NextOrder();

        _writer.Write(_new, "quit");
        _writer.Write(_old, "autosave");

        Assert.AreEqual("quit", File.ReadAllText(_path));
    }
}
