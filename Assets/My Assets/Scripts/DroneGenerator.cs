using System.Collections.Generic;
using UnityEngine;

public class DroneGenerator : MonoBehaviour
{
    public GameObject Drone;

    [SerializeField] private List<Transform> _spwanPoints;

    private void Start()
    {
        
    }

    int GetRandomNumber(int min, int max)
    {
        return Random.Range(min, max);
    }
}
