using Unity.Netcode;
using UnityEngine;

public class NBall : NetworkBehaviour
{
    public NetworkVariable<ulong> holderId = new NetworkVariable<ulong>(ulong.MaxValue);

    Rigidbody body;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    public bool IsHeld()
    {
        return holderId.Value != ulong.MaxValue;
    }

    public void Hold(ulong playerId)
    {
        holderId.Value = playerId;
        body.isKinematic = true;
    }

    public void Launch(Vector3 velocity)
    {
        holderId.Value = ulong.MaxValue;
        body.isKinematic = false;
        body.linearVelocity = velocity;
    }

    void LateUpdate()
    {
        if (!IsHeld()) return;

        NetworkObject holder;
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(holderId.Value, out holder)) return;

        Animator animator = holder.GetComponent<Animator>();
        transform.position = animator.GetBoneTransform(HumanBodyBones.LeftHand).position;
    }
}
