using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class SpawnEntitySequence : SequenceBase
{
    public override event Action OnThisSequenceEnd;

    private Coroutine spawnEntities;

    private List<object> AllSpawnableSystems = new List<object>();

    float currentProgress = 0;

    public override float GetProgress()
    {
        return currentProgress;
    }

    public override void StartSequence()
    {
        if (spawnEntities != null) return;
        spawnEntities = StartCoroutine(SpawnEntities());
    }

    IEnumerator SpawnEntities()
    {
        yield return null;

        AllSpawnableSystems.Clear();

        AllSpawnableSystems.AddRange(FindObjectsByType<EnemyGroupSpawner>());
        AllSpawnableSystems.AddRange(FindObjectsByType<RandomizeEnvironmentPiece>());

        List<Task> allTasks = new List<Task>();

        currentProgress = 0f;

        int index = 0;
        int total = AllSpawnableSystems.Count;

        foreach (var item in AllSpawnableSystems)
        {
            currentProgress = (float)index / total;

            if (item is EnemyGroupSpawner)
            {
                allTasks.Add(((EnemyGroupSpawner)item).SpawnEnemies());
            }

            if (item is RandomizeEnvironmentPiece)
            {
                allTasks.Add(((RandomizeEnvironmentPiece)item).SpawnPiece());
            }

            index++;
        }


        Task waitForAllTasks = Task.WhenAll(allTasks);

        yield return new WaitUntil(() => waitForAllTasks.IsCompleted);

        // FUCK, wait for things to catch up.
        // TODO: wait for item spawning.
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();

        AllSpawnableSystems.Clear();

        spawnEntities = null;
        currentProgress = 1f;

        OnThisSequenceEnd?.Invoke();
    }
}
