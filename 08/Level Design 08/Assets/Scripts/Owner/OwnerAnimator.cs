using UnityEngine;

public enum AnimationType
{
    STAND = 0,
    SIT,
    KNEEL,
    WALK
}

public class OwnerAnimator : MonoBehaviour
{
    [SerializeField]
    private Animator _ownerAnimator;
    [SerializeField]
    private AnimationType _startingAnimation;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _ownerAnimator.SetInteger("State", (int)_startingAnimation);
    }

    public void SetAnimation(AnimationType anim)
    {
        _ownerAnimator.SetInteger("State", (int)anim);
    }
}
