using UnityEngine;

public class AttachSlowTarget : MonoBehaviour
{
    void Start()
    {
        PlayerMove player = FindFirstObjectByType<PlayerMove>();
        if (player != null)
        {
            player.SetSlowTarget(transform);
        }
    }
}
