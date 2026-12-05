using UnityEngine;

public class GorillaFinger : MonoBehaviour
{
    public Transform follow;
    public bool left;

    void LateUpdate()
    {
	transform.position = follow.position;
	transform.rotation = follow.rotation;
    }
}