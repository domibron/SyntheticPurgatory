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
        AllSpawnableSystems.AddRange(FindObjectsByType<ModuleSpawner>());

        currentProgress = 0f;

        int index = 0;
        int total = AllSpawnableSystems.Count;

        foreach (var item in AllSpawnableSystems)
        {
            currentProgress = (float)index / total;

            if (item is EnemyGroupSpawner)
            {
                ((EnemyGroupSpawner)item).SpawnEnemies();
            }
            else if (item is RandomizeEnvironmentPiece)
            {
                ((RandomizeEnvironmentPiece)item).SpawnPiece();
            }
            else if (item is ModuleSpawner)
            {
                ((ModuleSpawner)item).SpawnModule();
            }

            if (((index + 1) % 100) == 0) yield return new WaitForEndOfFrame();

            index++;
        }


        // FUCK, wait for things to catch up.
        // TODO: wait for item spawning.

        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();

        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        AllSpawnableSystems.Clear();

        spawnEntities = null;
        currentProgress = 1f;

        OnThisSequenceEnd?.Invoke();
    }
}
