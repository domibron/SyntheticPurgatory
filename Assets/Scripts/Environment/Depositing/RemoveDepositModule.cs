using UnityEngine;
using UnityEngine.Events;

public class RemoveDepositModule : MonoBehaviour
{
    public UnityEvent OnModuleRemoved;


    void OnTriggerEnter(Collider other)
    {
        if (!other.gameObject.CompareTag(Constants.DepoModuleTag)) return;

        OnModuleRemoved?.Invoke();


        Destroy(other.gameObject);
    }
}
