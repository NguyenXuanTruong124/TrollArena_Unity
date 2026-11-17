using TrollArena.Shared.Player;
using UnityEngine;

public class IceFreezeVfxPresenter : MonoBehaviour
{
    [SerializeField] private NetworkPlayerState playerState;
    [SerializeField] private GameObject freezeLoopPrefab;
    [SerializeField] private GameObject iceBreakPrefab;
    [SerializeField] private Vector3 effectOffset = new(0f, 1f, 0f);

    private GameObject activeFreezeEffect;

    private void Update()
    {
        if (playerState == null || !playerState.IsSpawned)
        {
            ClearEffect();
            return;
        }

        // Chưa nối trạng thái Slow tại đây.
        // Sẽ dùng trạng thái được đồng bộ từ Server.
    }

    public void ShowFreeze()
    {
        if (activeFreezeEffect != null || freezeLoopPrefab == null)
            return;

        activeFreezeEffect = Instantiate(
            freezeLoopPrefab,
            transform
        );

        activeFreezeEffect.transform.localPosition = effectOffset;
    }

    public void HideFreeze(bool playBreakEffect)
    {
        if (activeFreezeEffect == null)
            return;

        Destroy(activeFreezeEffect);
        activeFreezeEffect = null;

        if (playBreakEffect && iceBreakPrefab != null)
        {
            GameObject effect = Instantiate(
                iceBreakPrefab,
                transform.position + effectOffset,
                Quaternion.identity
            );

            Destroy(effect, 3f);
        }
    }

    private void ClearEffect()
    {
        HideFreeze(false);
    }

    private void OnDisable()
    {
        ClearEffect();
    }
}