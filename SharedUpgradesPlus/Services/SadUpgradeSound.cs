using SharedUpgradesPlus.Configuration;
using System;
using UnityEngine;

namespace SharedUpgradesPlus.Services
{
    // The upgrade sound backwards and slowed down, for whoever just lost one.
    // Only if they have the mod.
    public static class SadUpgradeSound
    {
        private const float Pitch = 0.7f;
        private static AudioClip? _reversed;
        private static bool _tried;

        public static void Play(PlayerAvatar player)
        {
            if (!player.isLocal || PluginConfig.UpgradeDrops.Value == AprilFoolsMode.Off) return;
            Sound? upgrade = CameraGlitch.Instance != null ? CameraGlitch.Instance.Upgrade : null;
            if (upgrade == null || upgrade.Sounds.Length == 0) return;

            AudioClip clip = Reversed(upgrade.Sounds[0]) ?? upgrade.Sounds[0];
            AudioClip[] sounds = upgrade.Sounds;
            float pitch = upgrade.Pitch;
            upgrade.Sounds = [clip];
            upgrade.Pitch = Pitch;
            try
            {
                upgrade.Play(player.transform.position);
            }
            finally
            {
                upgrade.Sounds = sounds;
                upgrade.Pitch = pitch;
            }
        }

        // GetData only works on clips Unity decompressed on load. Otherwise the
        // slowed down forward sound has to do.
        private static AudioClip? Reversed(AudioClip source)
        {
            if (_tried) return _reversed;
            _tried = true;
            if (source.loadType != AudioClipLoadType.DecompressOnLoad) return null;

            var samples = new float[source.samples * source.channels];
            if (!source.GetData(samples, 0)) return null;

            var flipped = new float[samples.Length];
            int channels = source.channels;
            int frames = source.samples;
            for (int f = 0; f < frames; f++)
                Array.Copy(samples, (frames - 1 - f) * channels, flipped, f * channels, channels);

            _reversed = AudioClip.Create(source.name + " backwards", frames, channels, source.frequency, false);
            _reversed.SetData(flipped, 0);
            return _reversed;
        }
    }
}
