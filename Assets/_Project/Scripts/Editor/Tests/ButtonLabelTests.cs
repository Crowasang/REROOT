using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 버튼 글자는 큰 글자 높이로 가운데를 맞춘다. 줄 높이로 맞추면 한글만 있는 버튼의 글자가 아래로 처진다.
public class ButtonLabelTests
{
    private const string LABEL_NAME = "Label";

    [TestCase("Assets/_Project/Prefabs/UI/CoopUpgradePanel.prefab")]
    [TestCase("Assets/_Project/Prefabs/UI/SettingsPanel.prefab")]
    [TestCase("Assets/_Project/Prefabs/UI/EndingPanel.prefab")]
    public void ButtonLabels_AreCenteredOnCaps(string _path)
    {
        GameObject _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(_path);
        Assert.IsNotNull(_prefab, _path);
        string[] _wrong = _prefab.GetComponentsInChildren<Button>(true)
            .Select(_button => _button.transform.Find(LABEL_NAME))
            .Where(_label => _label != null && _label.GetComponent<TMP_Text>().verticalAlignment != VerticalAlignmentOptions.Capline)
            .Select(_label => _label.parent.name)
            .ToArray();
        CollectionAssert.IsEmpty(_wrong);
    }
}
