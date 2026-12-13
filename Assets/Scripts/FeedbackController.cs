using UnityEngine;

namespace FpsPractice
{
    [DisallowMultipleComponent]
    public sealed class FeedbackController : MonoBehaviour
    {
        [SerializeField] private AudioClip rifleShot;
        [SerializeField] private AudioClip sidearmShot;
        [SerializeField] private AudioClip reload;
        [SerializeField] private AudioClip weaponSwitch;
        [SerializeField] private AudioClip hit;
        [SerializeField] private AudioClip kill;
        [SerializeField] private AudioClip reloadInsert;
        [SerializeField] private AudioClip reloadCharge;
        [SerializeField] private AudioClip footstep;
        [SerializeField] private AudioClip shellDrop;
        [SerializeField] private Material flashMaterial;
        [SerializeField] private int poolSize = 8;

        private AudioSource audioSource;
        private AudioSource[] voices;
        private AudioMixChannel[] voiceChannels;
        private float[] voiceEndTimes;
        private int[] voiceSequences;
        private int voiceSequence;
        private bool audioPaused;
        private WeaponView weaponView;
        private ImpactEffectPool impactEffects;
        private Initialization settings;
        private ImpactFlash[] flashes;
        private int nextFlash;
        private int reloadStage;

        public int VoicePoolSize { get { return voices != null ? voices.Length : 0; } }
        public int ActiveVoiceCount
        {
            get
            {
                if (voices == null) return 0;
                int count = 0;
                for (int i = 0; i < voices.Length; i++) if (voices[i].isPlaying) count++;
                return count;
            }
        }

        public int GetActiveVoiceCount(AudioMixChannel channel)
        {
            if (voices == null) return 0;
            int count = 0;
            for (int i = 0; i < voices.Length; i++)
            {
                if (voiceChannels[i] == channel && voices[i].isPlaying) count++;
            }
            return count;
        }

        private void Awake()
        {
            weaponView = GetComponent<WeaponView>();
            impactEffects = GetComponent<ImpactEffectPool>();
            if (impactEffects != null) impactEffects.ShellLanded += PlayShellDrop;
            settings = GetComponentInParent<Initialization>();
            poolSize = Mathf.Clamp(poolSize, 4, 32);
            CreateVoicePool();
            CreateFlashPool();
        }

        private void CreateVoicePool()
        {
            audioSource = GetComponent<AudioSource>();
            voices = new AudioSource[poolSize];
            voiceChannels = new AudioMixChannel[poolSize];
            voiceEndTimes = new float[poolSize];
            voiceSequences = new int[poolSize];
            for (int i = 0; i < voices.Length; i++)
            {
                if (i == 0)
                {
                    if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
                    voices[i] = audioSource;
                }
                else
                {
                    GameObject voiceObject = new GameObject("Audio Voice " + i);
                    voiceObject.transform.SetParent(transform, false);
                    voices[i] = voiceObject.AddComponent<AudioSource>();
                }

                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0.15f;
            }
        }

        private void CreateFlashPool()
        {
            flashes = new ImpactFlash[poolSize];
            for (int i = 0; i < flashes.Length; i++)
            {
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Impact Flash " + i;
                quad.layer = 8;
                Collider quadCollider = quad.GetComponent<Collider>();
                if (quadCollider != null) Destroy(quadCollider);
                quad.transform.SetParent(transform, false);
                ImpactFlash flash = quad.AddComponent<ImpactFlash>();
                flash.Initialize(flashMaterial);
                flashes[i] = flash;
            }
        }

        private void OnDestroy()
        {
            if (impactEffects != null) impactEffects.ShellLanded -= PlayShellDrop;
            if (voices != null)
            {
                for (int i = 0; i < voices.Length; i++) if (voices[i] != null) voices[i].Stop();
            }
        }

        private void Update()
        {
            UpdateAudioPause();
            if (settings != null && settings.IsPaused) return;
            for (int i = 0; i < flashes.Length; i++) flashes[i].Tick(Time.deltaTime);
        }

        private void UpdateAudioPause()
        {
            if (voices == null || settings == null) return;
            if (settings.IsPaused)
            {
                if (audioPaused) return;
                for (int i = 0; i < voices.Length; i++) if (voices[i].isPlaying) voices[i].Pause();
                audioPaused = true;
            }
            else if (audioPaused)
            {
                for (int i = 0; i < voices.Length; i++) voices[i].UnPause();
                audioPaused = false;
            }
        }

        public void PlayShot(WeaponModelKind kind)
        {
            Play(kind == WeaponModelKind.Rifle ? rifleShot : sidearmShot, 0.75f, AudioMixChannel.Gun);
            if (weaponView != null)
            {
                ShowFlash(weaponView.GetMuzzlePosition(), transform.rotation, 0.08f,
                    new Color(1f, 0.72f, 0.2f, 1f), 0.045f);
                if (impactEffects != null) impactEffects.SpawnShell(weaponView.GetMuzzlePosition(), transform.right);
            }
        }

        public void PlayImpact(Vector3 position, Vector3 normal, bool killed)
        {
            Play(killed ? kill : hit, killed ? 0.7f : 0.45f, AudioMixChannel.Hit);
            if (impactEffects != null) impactEffects.SpawnDecal(position, normal);
            ShowFlash(position, Quaternion.LookRotation(normal), killed ? 0.065f : 0.04f,
                killed ? new Color(0.2f, 1f, 0.65f, 1f) : new Color(1f, 0.75f, 0.15f, 1f), 0.12f);
        }

        public void PlayReload()
        {
            reloadStage = 0;
            Play(reload, 0.65f, AudioMixChannel.Mechanical);
        }

        public void UpdateReloadProgress(float progress)
        {
            if (progress <= 0.001f)
            {
                reloadStage = 0;
                return;
            }

            if (reloadStage < 1 && progress >= 0.45f)
            {
                reloadStage = 1;
                Play(reloadInsert, 0.55f, AudioMixChannel.Mechanical);
            }

            if (reloadStage < 2 && progress >= 0.88f)
            {
                reloadStage = 2;
                Play(reloadCharge, 0.55f, AudioMixChannel.Mechanical);
            }
        }

        public void PlayFootstep()
        {
            Play(footstep, 0.3f, AudioMixChannel.Footstep);
        }

        private void PlayShellDrop()
        {
            Play(shellDrop, 0.25f, AudioMixChannel.Environment);
        }

        public void PlaySwitch()
        {
            Play(weaponSwitch, 0.55f, AudioMixChannel.Mechanical);
        }

        private void Play(AudioClip clip, float volume, AudioMixChannel channel)
        {
            if (clip == null || voices == null || voices.Length == 0 || (settings != null && settings.IsPaused)) return;
            int freeIndex = -1;
            int oldestSameChannel = -1;
            int oldestAny = 0;
            int sameChannelCount = 0;
            int oldestSameSequence = int.MaxValue;
            int oldestAnySequence = int.MaxValue;
            for (int i = 0; i < voices.Length; i++)
            {
                bool available = !voices[i].isPlaying || Time.unscaledTime >= voiceEndTimes[i];
                if (available && freeIndex < 0) freeIndex = i;
                if (voiceChannels[i] == channel && voices[i].isPlaying)
                {
                    sameChannelCount++;
                    if (voiceSequences[i] < oldestSameSequence)
                    {
                        oldestSameSequence = voiceSequences[i];
                        oldestSameChannel = i;
                    }
                }

                if (voices[i].isPlaying && voiceSequences[i] < oldestAnySequence)
                {
                    oldestAnySequence = voiceSequences[i];
                    oldestAny = i;
                }
            }

            int limit = channel == AudioMixChannel.Gun ? 6 : channel == AudioMixChannel.Footstep ? 2 : 4;
            int selected = sameChannelCount >= limit && oldestSameChannel >= 0
                ? oldestSameChannel
                : freeIndex >= 0 ? freeIndex : oldestAny;
            voiceChannels[selected] = channel;
            voiceEndTimes[selected] = Time.unscaledTime + Mathf.Max(0.05f, clip.length);
            voiceSequences[selected] = ++voiceSequence;
            voices[selected].Stop();
            float channelVolume = settings != null ? settings.GetVolume(channel) : 1f;
            float masterVolume = settings != null ? settings.MasterVolume : 1f;
            voices[selected].PlayOneShot(clip, volume * channelVolume * masterVolume);
        }

        private void ShowFlash(Vector3 position, Quaternion rotation, float scale, Color color, float duration)
        {
            if (settings != null && settings.ReducedFlashes) return;
            if (flashes == null || flashes.Length == 0 || flashMaterial == null) return;
            ImpactFlash flash = flashes[nextFlash];
            nextFlash = (nextFlash + 1) % flashes.Length;
            flash.Show(position, rotation, scale, color, duration);
        }
    }
}
