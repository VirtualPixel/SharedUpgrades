using Photon.Pun;

namespace SharedUpgradesPlus.Services
{
    public static class EffectsService
    {
        // The upgrade glitch without its sound, the backwards one goes on top.
        public static void PlayDropEffect(PlayerAvatar player)
        {
            if (player.isLocal)
            {
                StatsUI.instance.Fetch();
                StatsUI.instance.ShowStats();
                CameraGlitch.Instance.Animator.SetTrigger("Upgrade");
                CameraGlitch.Instance.Animator.SetInteger("Index", UnityEngine.Random.Range(0, CameraGlitch.Instance.GlitchShortCount));
                GameDirector.instance.CameraShake.Shake(2f, 0.5f);
                GameDirector.instance.CameraImpact.Shake(2f, 0.5f);
                SadUpgradeSound.Play(player);
            }

            if (!GameManager.Multiplayer() || PhotonNetwork.IsMasterClient)
                player.playerHealth.MaterialEffectOverride(PlayerHealth.Effect.Upgrade);
        }

        public static void PlayShareEffect(PlayerAvatar player)
        {
            if (player.isLocal)
            {
                StatsUI.instance.Fetch();
                StatsUI.instance.ShowStats();
                CameraGlitch.Instance.PlayUpgrade();
            }
            else
            {
                GameDirector.instance.CameraImpact.ShakeDistance(5f, 1f, 6f, player.transform.position, 0.2f);
            }

            // Host-gated so the material flash only fires once across the room.
            if (!GameManager.Multiplayer() || PhotonNetwork.IsMasterClient)
                player.playerHealth.MaterialEffectOverride(PlayerHealth.Effect.Upgrade);
        }
    }
}
