using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using VContainer.Unity;

// 저장 파일(JSON) 담당. 무엇을 저장할지는 모르고, 등록된 ISaveable들에게 읽고 쓰게 한다.
// Steam Cloud가 그대로 동기화할 수 있도록 persistentDataPath의 파일 하나에 저장한다.
public sealed class SaveService : ISaveService, IInitializable, IDisposable
{
    private const string FILE_NAME = "save.json";

    private readonly IReadOnlyList<ISaveable> _saveables;
    private readonly string _path;
    private readonly string _tempPath;
    private bool _isSaving;
    private bool _hasPendingSave;

    public SaveService(IReadOnlyList<ISaveable> _saveables)
    {
        this._saveables = _saveables;
        _path = Path.Combine(Application.persistentDataPath, FILE_NAME);
        _tempPath = _path + ".tmp";
    }

    // 컨테이너가 만들어지자마자(게임 씬보다 먼저) 불러온다.
    public void Initialize()
    {
        SaveData _data = ReadOrDefault();
        foreach (ISaveable _saveable in _saveables)
        {
            _saveable.Load(_data);
        }

        // 저장할 틈 없이 꺼지는 경우(Alt+F4 등)를 위해 종료 직전에 동기로 한 번 더 저장한다.
        Application.quitting += SaveImmediately;
    }

    public void Dispose()
    {
        Application.quitting -= SaveImmediately;
    }

    public async UniTask SaveAsync()
    {
        if (_isSaving)
        {
            _hasPendingSave = true;
            return;
        }

        _isSaving = true;
        try
        {
            do
            {
                _hasPendingSave = false;
                SaveData _data = Collect();
                await UniTask.RunOnThreadPool(() => WriteAtomically(ToJson(_data)));
            }
            while (_hasPendingSave);
        }
        catch (Exception _e)
        {
            Debug.LogError($"[SaveService] 저장 실패: {_e.Message}");
        }
        finally
        {
            _isSaving = false;
        }
    }

    public void ResetAll()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }

        var _fresh = new SaveData();
        foreach (ISaveable _saveable in _saveables)
        {
            _saveable.Load(_fresh);
        }
    }

    private void SaveImmediately()
    {
        try
        {
            WriteAtomically(ToJson(Collect()));
        }
        catch (Exception _e)
        {
            Debug.LogError($"[SaveService] 종료 시 저장 실패: {_e.Message}");
        }
    }

    // 상태 수집은 메인 스레드에서 한다(ISaveable이 Unity 객체를 읽을 수 있으므로).
    // 담기는 값은 모두 사본이어야 한다: 글로 바꾸는 일(숲 압축 포함)은 다른 스레드가 하고, 그동안 게임은 계속 바뀐다.
    private SaveData Collect()
    {
        var _data = new SaveData();
        foreach (ISaveable _saveable in _saveables)
        {
            _saveable.Write(_data);
        }

        return _data;
    }

    private static string ToJson(SaveData _data) => JsonConvert.SerializeObject(_data, Formatting.Indented);

    // 임시 파일에 다 쓴 뒤 바꿔 끼운다. 쓰는 도중 꺼져도 기존 세이브는 멀쩡하다.
    private void WriteAtomically(string _json)
    {
        File.WriteAllText(_tempPath, _json, Encoding.UTF8);
        if (File.Exists(_path))
        {
            File.Replace(_tempPath, _path, null);
        }
        else
        {
            File.Move(_tempPath, _path);
        }
    }

    private SaveData ReadOrDefault()
    {
        if (!File.Exists(_path))
        {
            return new SaveData();
        }

        try
        {
            SaveData _data = JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(_path, Encoding.UTF8));
            return Migrate(_data ?? new SaveData());
        }
        catch (Exception _e)
        {
            // 깨진 파일은 지우지 않고 옆에 보관한 뒤 새로 시작한다(나중에 복구할 수 있게).
            Debug.LogError($"[SaveService] 세이브를 읽지 못해 새로 시작합니다: {_e.Message}");
            File.Copy(_path, _path + ".broken", true);
            return new SaveData();
        }
    }

    // 옛 버전 세이브를 지금 형식으로 바꾼다. 버전을 올릴 때마다 여기에 단계를 추가한다.
    private static SaveData Migrate(SaveData _data)
    {
        _data.UpgradeLevels ??= new Dictionary<string, int>();

        // 1 → 2: 씨앗·환생 값이 새로 생겼다. 없던 값은 0으로 시작하므로 따로 바꿀 것은 없다.
        // 2 → 3: 설정 값이 새로 생겼다. 파일에 없으면 SaveData의 기본값(볼륨 1, 언어는 시스템 언어)을 쓴다.
        // 3 → 4: 협동 세계 기록이 새로 생겼다. 없으면 빈 세계로 시작한다.
        // 4 → 5: 익힌 조작이 새로 생겼다. 없으면 안내를 한 번 더 보여 준다.
        // 5 → 6: 프레임 제한·그래픽 품질이 새로 생겼다. 없으면 기본값(60, 자동)을 쓴다.
        _data.CoopWorld ??= new CoopWorldData();
        _data.CoopWorld.UpgradeLevels ??= new Dictionary<string, int>();
        _data.Version = SaveData.CURRENT_VERSION;
        return _data;
    }
}
