using UnityEngine;

public class Head : MonoBehaviour
{
    public SnakeController SnakeController;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Food"))
        {
            SnakeController.Eat(other);
        }
    }
}
