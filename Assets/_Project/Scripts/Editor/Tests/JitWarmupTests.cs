using System.Linq;
using System.Reflection;
using NUnit.Framework;

// 미리 컴파일할 메서드 고르기: 몸통이 있는 것만, 제네릭·추상·엔진 함수·정적 생성자는 뺀다.
public class JitWarmupTests
{
    private abstract class Sample
    {
        private static readonly object MARK = new();

        private int Normal() => MARK.GetHashCode();

        public T Generic<T>(T _value) => _value;

        public abstract void Abstract();
    }

    private class GenericSample<T>
    {
        public T Value() => default;
    }

    [Test]
    public void MethodsOf_PicksOnlyMethodsWithBody()
    {
        string[] _names = JitWarmup.MethodsOf(typeof(Sample)).Select(_method => _method.Name).ToArray();

        CollectionAssert.AreEquivalent(new[] { "Normal", ".ctor" }, _names);
    }

    [Test]
    public void MethodsOf_OpenGenericType_IsEmpty()
    {
        Assert.IsEmpty(JitWarmup.MethodsOf(typeof(GenericSample<>)));
    }

    private class FieldSample<T>
    {
        public T Open;
    }

    private class FieldSample
    {
        public readonly System.Collections.Generic.List<UnityEngine.Vector4> Closed = new();
        public readonly GenericSample<int>[] Array = System.Array.Empty<GenericSample<int>>();
        public int Plain;
    }

    [Test]
    public void ClosedGenericsOf_PicksFieldTypesWithKnownArguments()
    {
        CollectionAssert.AreEquivalent(
            new[] { typeof(System.Collections.Generic.List<UnityEngine.Vector4>), typeof(GenericSample<int>) },
            JitWarmup.ClosedGenericsOf(typeof(FieldSample)).ToArray());
    }

    [Test]
    public void ClosedGenericsOf_OpenGenericType_IsEmpty()
    {
        Assert.IsEmpty(JitWarmup.ClosedGenericsOf(typeof(FieldSample<>)));
    }

    [Test]
    public void MethodsOf_ClosedGenericType_IsNotEmpty()
    {
        CollectionAssert.Contains(JitWarmup.MethodsOf(typeof(GenericSample<int>)).Select(_method => _method.Name).ToArray(), "Value");
    }

    [Test]
    public void CanCompile_EngineCall_IsFalse()
    {
        MethodInfo _call = typeof(UnityEngine.Time).GetProperty(nameof(UnityEngine.Time.frameCount)).GetGetMethod();

        Assert.IsFalse(JitWarmup.CanCompile(_call));
    }
}
