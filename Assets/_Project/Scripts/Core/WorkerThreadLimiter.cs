using Unity.Jobs.LowLevel.Unsafe;
using UnityEngine;
using VContainer.Unity;

// 켤 때 유니티 작업 스레드 수를 WorkerThreadPolicy대로 줄인다(Root 계층). 에디터에서는 하지 않는다(에디터 작업까지 느려진다).
public sealed class WorkerThreadLimiter : IStartable
{
    public void Start()
    {
        if (!Application.isEditor)
        {
            JobsUtility.JobWorkerCount = WorkerThreadPolicy.Count(JobsUtility.JobWorkerCount);
        }
    }
}
