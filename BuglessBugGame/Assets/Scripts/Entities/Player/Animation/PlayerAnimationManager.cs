using UnityEngine;

public class PlayerAnimationManager : MonoBehaviour
{
    private Animator plAnimator;

    private static readonly int IsRunHash = Animator.StringToHash("isRun");
    private static readonly int IsCatchHash = Animator.StringToHash("isCatch");
    private static readonly int IsWin = Animator.StringToHash("isWin");

    private void Start()
    {
        plAnimator = GetComponentInChildren<Animator>();
    }

    //WalkCharacter
    public void SetWalk()
    {
        if (plAnimator == null) return;
        plAnimator.SetBool(IsRunHash, true);
    }

    //IdleCharacter
    public void SetIdle()
    {
        if (plAnimator == null) return;
        plAnimator.SetBool(IsRunHash, false);
    }

    //NetAnimation
    public void SetCatch()
    {
        if (plAnimator == null) return;
        plAnimator.SetBool(IsRunHash, false);
        plAnimator.SetTrigger(IsCatchHash);
    }

    public void SetGetInsect(bool isCatch)
    {
        if (plAnimator == null) return;
        plAnimator.SetBool(IsWin, isCatch);
    }
}