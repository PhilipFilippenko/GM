using MotionMatching;
using UnityEngine;
using UnityEngine.InputSystem;

public class MMAttack : MonoBehaviour
{
    public AvatarMaskData legsOnly;

    Animator animator;
    MotionMatchingSkinnedMeshRenderer motionMatching;

    void Awake()
    {
        animator = GetComponent<Animator>();
        motionMatching = GetComponent<MotionMatchingSkinnedMeshRenderer>();
    }

    void Update()
    {
        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
        bool attacking = current.IsName("Attack") || next.IsName("Attack");

        if (Mouse.current.leftButton.wasPressedThisFrame && !attacking)
            animator.SetTrigger("Attack");

        if (attacking)
            motionMatching.AvatarMask = legsOnly;
        else
            motionMatching.AvatarMask = null;
    }
}
