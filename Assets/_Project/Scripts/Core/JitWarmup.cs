using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using UnityEngine;
using VContainer.Unity;

// 게임 코드를 켤 때 미리 컴파일해 둔다(Root 계층). Mono 빌드는 메서드를 처음 부르는 순간 컴파일해서,
// 처음 휘두르거나 스킬을 쓸 때 한 프레임이 길게 끊긴다. 메인 화면에 있는 동안 낮은 우선순위 스레드 하나가 맡아 화면을 막지 않는다.
// 에디터에서는 하지 않는다. 제네릭 메서드는 쓰는 형식을 알 수 없어 건너뛰지만, 필드에 적힌 제네릭 형식(Subject<ForestHit> 등)은 함께 한다.
public sealed class JitWarmup : IStartable, IDisposable
{
    private const BindingFlags ALL = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly string[] ASSEMBLIES = { "Assembly-CSharp", "Unity.Netcode.Runtime", "UniTask", "R3", "R3.Unity", "DOTween" };

    private readonly HashSet<Type> _generics = new();
    private volatile bool _isStopped;

    public void Start()
    {
        if (Application.isEditor)
        {
            return;
        }

        new Thread(Run) { IsBackground = true, Priority = System.Threading.ThreadPriority.Lowest, Name = "JitWarmup" }.Start();
    }

    public void Dispose()
    {
        _isStopped = true;
    }

    /// <summary>미리 컴파일할 수 있는 메서드인지. 몸통이 없거나(추상·엔진 함수) 제네릭이면 아니다.</summary>
    public static bool CanCompile(MethodBase _method)
    {
        const MethodImplAttributes NO_BODY = MethodImplAttributes.InternalCall | MethodImplAttributes.Runtime;
        return !_method.IsAbstract
            && !_method.ContainsGenericParameters
            && (_method.Attributes & MethodAttributes.PinvokeImpl) == 0
            && (_method.GetMethodImplementationFlags() & NO_BODY) == 0;
    }

    /// <summary>이 형식에 바로 적힌, 미리 컴파일할 수 있는 메서드와 생성자. 정적 생성자는 부르는 때가 정해져 있어 뺀다.</summary>
    public static IEnumerable<MethodBase> MethodsOf(Type _type)
    {
        if (_type.ContainsGenericParameters)
        {
            yield break;
        }

        foreach (MethodBase _method in _type.GetMethods(ALL))
        {
            if (CanCompile(_method))
            {
                yield return _method;
            }
        }

        foreach (ConstructorInfo _constructor in _type.GetConstructors(ALL))
        {
            if (!_constructor.IsStatic && CanCompile(_constructor))
            {
                yield return _constructor;
            }
        }
    }

    /// <summary>이 형식의 필드에 적힌 제네릭 형식 가운데 쓰는 형식이 정해진 것. 배열이면 그 안의 형식을 본다.</summary>
    public static IEnumerable<Type> ClosedGenericsOf(Type _type)
    {
        if (_type.ContainsGenericParameters)
        {
            yield break;
        }

        foreach (FieldInfo _field in _type.GetFields(ALL))
        {
            Type _candidate = _field.FieldType.IsArray ? _field.FieldType.GetElementType() : _field.FieldType;
            if (_candidate.IsGenericType && !_candidate.ContainsGenericParameters)
            {
                yield return _candidate;
            }
        }
    }

    private void Run()
    {
        foreach (Assembly _assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (Array.IndexOf(ASSEMBLIES, _assembly.GetName().Name) < 0)
            {
                continue;
            }

            foreach (Type _type in TypesOf(_assembly))
            {
                if (_isStopped)
                {
                    return;
                }

                Compile(_type);
                CompileGenerics(_type);
            }
        }
    }

    // 필드의 제네릭 형식과 그 부모(R3의 Subject<T> 등)까지. 여러 곳에서 같은 형식을 쓰므로 한 번만 한다.
    private void CompileGenerics(Type _type)
    {
        try
        {
            foreach (Type _closed in ClosedGenericsOf(_type))
            {
                for (Type _current = _closed; _current != null && _current.IsGenericType && _generics.Add(_current); _current = _current.BaseType)
                {
                    Compile(_current);
                }
            }
        }
        catch (Exception)
        {
            // 미리 하지 못한 형식은 예전처럼 처음 쓸 때 컴파일된다.
        }
    }

    private static void Compile(Type _type)
    {
        try
        {
            foreach (MethodBase _method in MethodsOf(_type))
            {
                // 함수 주소를 물으면 Mono가 그 자리에서 컴파일한다(실행하지는 않는다).
                _method.MethodHandle.GetFunctionPointer();
            }
        }
        catch (Exception)
        {
            // 미리 하지 못한 형식은 예전처럼 처음 쓸 때 컴파일된다.
        }
    }

    private static Type[] TypesOf(Assembly _assembly)
    {
        try
        {
            return _assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException _e)
        {
            return Array.FindAll(_e.Types, _type => _type != null);
        }
    }
}
