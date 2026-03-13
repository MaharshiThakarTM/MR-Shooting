using UnityEngine;
using System.Collections.Generic;

public class Pool : MonoBehaviour
{
    public GameObject prefab;
    [SerializeField] private int initialSize = 10;

    // Stack is generally faster than Queue for pooling
    private readonly Stack<GameObject> _pool = new Stack<GameObject>();

    private void Awake()
    {
        for (int i = 0; i < initialSize; i++)
        {
            CreateNew();
        }
    }

    public GameObject Get()
    {
        GameObject go = _pool.Count > 0 ? _pool.Pop() : InstantiatePrefab();

        //go.SetActive(true);
        return go;
    }

    public void Release(GameObject go)
    {
        // Simple active check is faster than HashSet.Contains
        if (!go.activeSelf) return;

        go.SetActive(false);
        _pool.Push(go);
    }

    // Overload for delayed release without using LeanTween closures
    public void Release(GameObject go, float delay)
    {
        StartCoroutine(DelayedRelease(go, delay));
    }

    private System.Collections.IEnumerator DelayedRelease(GameObject go, float delay)
    {
        yield return new WaitForSeconds(delay);
        Release(go);
    }

    private void CreateNew()
    {
        GameObject go = InstantiatePrefab();
        _pool.Push(go);
    }

    private GameObject InstantiatePrefab()
    {
        GameObject go = Instantiate(prefab, transform);
        go.SetActive(false);
        return go;
    }
}