using TrollArena.Shared.Player;
using UnityEngine;

public class ClientGloveAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private static readonly int PunchHash = Animator.StringToHash("Punch");

    private NetworkPlayerCombatAnimation combatAnimation;

    private void Awake()
    {
        combatAnimation = GetComponentInParent<NetworkPlayerCombatAnimation>();
    }

    private void OnEnable()
    {
        if (combatAnimation != null)
        {
            combatAnimation.PunchReceived += PlayPunch;
        }
    }

    private void OnDisable()
    {
        if (combatAnimation != null)
        {
            combatAnimation.PunchReceived -= PlayPunch;
        }
    }

    public void PlayPunch()
    {
        if (animator == null) return;

        animator.ResetTrigger(PunchHash);
        animator.SetTrigger(PunchHash);
    }
}