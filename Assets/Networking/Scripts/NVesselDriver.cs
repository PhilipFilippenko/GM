using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

public class NVesselDriver : NetworkBehaviour
{
    public float walkSpeed = 1.5f;
    public float runSpeed = 4.5f;
    public float sprintSpeed = 7f;
    public NetworkObject ballPrefab;

    Animator animator;
    NetworkAnimator networkAnimator;

    void Awake()
    {
        animator = GetComponent<Animator>();
        networkAnimator = GetComponent<NetworkAnimator>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            Camera.main.GetComponent<NFollowCamera>().target = transform;
    }

    void Update()
    {
        if (!IsOwner) return;

        var keyboard = Keyboard.current;

        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
        bool attacking = current.IsName("Attack") || next.IsName("Attack");

        float inputX = 0f;
        float inputZ = 0f;
        if (!attacking)
        {
            if (keyboard.wKey.isPressed) inputZ += 1f;
            if (keyboard.sKey.isPressed) inputZ -= 1f;
            if (keyboard.dKey.isPressed) inputX += 1f;
            if (keyboard.aKey.isPressed) inputX -= 1f;
        }

        Vector3 cameraForward = Camera.main.transform.forward;
        Vector3 cameraRight = Camera.main.transform.right;
        cameraForward.y = 0f;
        cameraRight.y = 0f;
        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 move = cameraForward * inputZ + cameraRight * inputX;
        if (move.magnitude > 1f) move.Normalize();
        bool moving = move != Vector3.zero;

        bool run = keyboard.leftShiftKey.isPressed;
        bool sprint = run && keyboard.leftCtrlKey.isPressed;

        float animSpeed = 0f;
        float moveSpeed = 0f;
        if (moving)
        {
            if (sprint)
            {
                animSpeed = 2f;
                moveSpeed = sprintSpeed;
            }
            else if (run)
            {
                animSpeed = 1f;
                moveSpeed = runSpeed;
            }
            else
            {
                animSpeed = 0.15f;
                moveSpeed = walkSpeed;
            }
        }
        animator.SetFloat("Speed", animSpeed, 0.15f, Time.deltaTime);

        if (moving)
        {
            Quaternion lookDirection = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, lookDirection, 720f * Time.deltaTime);
            transform.position += move * moveSpeed * Time.deltaTime;
        }

        Vector3 rayStart = transform.position + Vector3.up * 0.6f;
        RaycastHit ground;
        if (Physics.Raycast(rayStart, Vector3.down, out ground, 2f))
        {
            Vector3 position = transform.position;
            position.y = Mathf.MoveTowards(position.y, ground.point.y, 4f * Time.deltaTime);
            transform.position = position;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame && !attacking)
            networkAnimator.SetTrigger("Attack");

        if (keyboard.eKey.wasPressedThisFrame)
            PickUpRpc();

        if (keyboard.fKey.wasPressedThisFrame)
        {
            networkAnimator.SetTrigger("Cast");
            ThrowRpc();
        }
    }

    [Rpc(SendTo.Server)]
    void PickUpRpc()
    {
        if (FindHeldBall() != null) return;

        NBall nearest = null;
        float nearestDistance = 1.5f;
        foreach (NBall ball in FindObjectsByType<NBall>())
        {
            if (ball.IsHeld()) continue;
            float distance = Vector3.Distance(ball.transform.position, transform.position);
            if (distance < nearestDistance)
            {
                nearest = ball;
                nearestDistance = distance;
            }
        }

        if (nearest == null)
        {
            NetworkObject spawned = Instantiate(ballPrefab, transform.position + Vector3.up, Quaternion.identity);
            spawned.Spawn();
            nearest = spawned.GetComponent<NBall>();
        }

        nearest.Hold(NetworkObjectId);
    }

    [Rpc(SendTo.Server)]
    void ThrowRpc()
    {
        NBall ball = FindHeldBall();
        if (ball == null) return;
        ball.Launch(transform.forward * 10f + Vector3.up * 3f);
    }

    public void Hit()
    {
        if (!IsServer) return;

        Vector3 center = transform.position + transform.forward + Vector3.up;
        foreach (Collider hit in Physics.OverlapSphere(center, 1.2f))
        {
            NBall ball = hit.GetComponent<NBall>();
            if (ball == null || ball.IsHeld()) continue;
            ball.Launch(transform.forward * 8f + Vector3.up * 4f);
        }
    }

    NBall FindHeldBall()
    {
        foreach (NBall ball in FindObjectsByType<NBall>())
        {
            if (ball.holderId.Value == NetworkObjectId)
                return ball;
        }
        return null;
    }
}