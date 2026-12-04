using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ulybograd.Core;

namespace DeloUlybki.UI.Components
{
    internal enum BureauCue { Button, Section, Dialogue, Clue, Coins, Reward, Level, Payment, Purchase, Place }

    public sealed class BureauAudio : MonoBehaviour
    {
        private const string MusicKey = "delo_ulybki.music";
        private const string MusicVolumeKey = "delo_ulybki.music_volume";
        private const string EffectsVolumeKey = "delo_ulybki.effects_volume";
        private const float MusicGain = .18f;
        private const float MenuMusicGain = MusicGain * .7f;

        private static readonly float[][] CueNotes =
        {
            new[] { 550f }, new[] { 392f, 523f }, new[] { 415f, 494f },
            new[] { 659f, 784f, 988f }, new[] { 784f, 1047f },
            new[] { 523f, 659f, 784f, 1175f }, new[] { 440f, 554f, 740f, 880f },
            new[] { 587f, 880f, 1175f }, new[] { 659f, 523f, 659f }, new[] { 349f, 523f }
        };

        private static BureauAudio instance;
        private readonly AudioClip[] cues = new AudioClip[CueNotes.Length];
        private readonly AudioClip[] puzzles = new AudioClip[5];
        private readonly AudioClip[] tracks = new AudioClip[2];
        private readonly int[] positions = new int[2];
        private readonly float[] lastCueAt = new float[CueNotes.Length];

        private AudioSource music;
        private AudioSource effects;
        private AudioSource puzzle;
        private Component puzzleOwner;
        private Component panel;
        private Coroutine transition;
        private int currentTrack = -1;
        private int targetTrack = -1;
        private int cuePriority;
        private int coins;
        private int level;
        private float lastPuzzleAt = -1;
        private float fade;
        private bool paused;
        private GameManager game;
        private BureauAudioSet audioSet;
        private float lastMatchBurstAt = -1;

        public static bool MusicEnabled
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
                PlayerPrefs.Save();
                instance?.ApplyVolumes();
            }
        }

        public static float MusicVolume
        {
            get => ReadVolume(MusicVolumeKey);
            set => WriteVolume(MusicVolumeKey, value);
        }

        public static float EffectsVolume
        {
            get => ReadVolume(EffectsVolumeKey);
            set => WriteVolume(EffectsVolumeKey, value);
        }

        private static float ReadVolume(string key) =>
            Mathf.Clamp01(PlayerPrefs.GetFloat(key, PlayerPrefs.GetFloat("delo_ulybki.volume", 1f)));

        private static void WriteVolume(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            instance?.ApplyVolumes();
        }

        public void Bind(GameManager owner)
        {
            instance = this;
            game = owner;
            audioSet = Resources.Load<BureauAudioSet>("BureauAudio/BureauAudioSet");
            coins = game.Wallet.Balance;
            level = game.Quests.Level;
            for (int i = 0; i < lastCueAt.Length; i++)
            {
                lastCueAt[i] = -1;
            }
            music = MakeSource(true);
            effects = MakeSource(false);
            puzzle = MakeSource(false);
            game.Wallet.OnBalanceChanged += BalanceChanged;
            game.Experience.OnXpChanged += XpChanged;
            game.Dialogue.OnDialogueChanged += DialogueChanged;
            game.Payments.OnPaymentRegistered += PaymentRegistered;
            game.Investigations.OnClueCollected += ClueCollected;
            game.Rewards.OnRewardClaimed += RewardClaimed;
            SceneManager.activeSceneChanged += SceneChanged;
            ApplyVolumes();
            SelectTrack();
        }

        private AudioSource MakeSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0;
            return source;
        }

        private void ApplyVolumes()
        {
            float gain = currentTrack == 0 ? MenuMusicGain : MusicGain;
            music.volume = fade * gain * (MusicEnabled ? MusicVolume : 0);
            effects.volume = puzzle.volume = PuzzleFeedback.Sound ? EffectsVolume : 0;
        }

        internal static bool HasInstance => instance != null;

        internal static void RefreshEffects() => instance?.ApplyVolumes();

        internal static void OpenPuzzle(Component owner)
        {
            if (instance != null)
            {
                instance.panel = owner;
                instance.SelectTrack();
            }
        }

        internal static void ClosePuzzle(Component owner)
        {
            if (instance != null && instance.panel == owner)
            {
                instance.panel = null;
                instance.SelectTrack();
            }
            StopPuzzle(owner);
        }

        private void SceneChanged(Scene previous, Scene next)
        {
            panel = null;
            puzzle.Stop();
            SelectTrack();
        }

        private void SelectTrack()
        {
            string scene = SceneManager.GetActiveScene().name;
            int track = panel != null || scene == "Memory" || scene == "Match3" ||
                scene == "Words" || scene == "Quiz" ? 1 : 0;
            if (targetTrack == track)
            {
                return;
            }
            targetTrack = track;
            if (transition != null)
            {
                StopCoroutine(transition);
            }
            transition = StartCoroutine(SwitchTrack());
        }

        private IEnumerator SwitchTrack()
        {
            if (currentTrack != targetTrack)
            {
                while (fade > 0)
                {
                    yield return null;
                    if (!paused)
                    {
                        fade = Mathf.MoveTowards(fade, 0, Time.unscaledDeltaTime / .32f);
                        ApplyVolumes();
                    }
                }
                while (paused)
                {
                    yield return null;
                }
                if (currentTrack >= 0 && music.clip != null)
                {
                    positions[currentTrack] = music.timeSamples;
                }
                music.Stop();
                currentTrack = targetTrack;
                if (tracks[currentTrack] == null)
                {
                    tracks[currentTrack] = audioSet?.Music(currentTrack) ??
                        Resources.Load<AudioClip>(currentTrack == 0 ? "BureauAudio/city" : "BureauAudio/puzzles");
                }
                music.clip = tracks[currentTrack];
                if (music.clip != null)
                {
                    music.timeSamples = Mathf.Clamp(positions[currentTrack], 0, music.clip.samples - 1);
                    music.Play();
                }
            }
            while (fade < 1)
            {
                yield return null;
                if (!paused)
                {
                    fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime / .48f);
                    ApplyVolumes();
                }
            }
            transition = null;
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            if (music == null)
            {
                return;
            }
            if (paused)
            {
                music.Pause();
                effects.Stop();
                puzzle.Stop();
            }
            else
            {
                music.UnPause();
            }
        }

        internal static void Play(BureauCue cue)
        {
            if (instance != null)
            {
                instance.PlayCue(cue);
            }
        }

        private void PlayCue(BureauCue cue)
        {
            if (paused || !PuzzleFeedback.Sound || EffectsVolume <= 0)
            {
                return;
            }
            int index = (int)cue;
            int priority = cue switch
            {
                BureauCue.Button => 0,
                BureauCue.Section => 1,
                BureauCue.Dialogue or BureauCue.Coins => 2,
                BureauCue.Clue or BureauCue.Level => 3,
                _ => 4
            };
            float now = Time.realtimeSinceStartup;
            if (now - lastCueAt[index] < .10f || (effects.isPlaying && priority <= cuePriority) ||
                (priority == 0 && puzzle.isPlaying))
            {
                return;
            }
            lastCueAt[index] = now;
            cuePriority = priority;
            AudioClip clip = audioSet?.Effect(cue);
            if (clip == null)
            {
                if (cues[index] == null)
                {
                    cues[index] = PuzzleFeedback.MakeTone("Bureau " + cue, CueNotes[index], priority == 0 ? .043f : .068f);
                }
                clip = cues[index];
            }
            effects.clip = clip;
            effects.Play();
        }

        internal static void PlayPuzzle(Component owner, int index, PuzzleAudioGroup group)
        {
            if (instance == null || instance.paused || !PuzzleFeedback.Sound || EffectsVolume <= 0)
            {
                return;
            }

            float now = Time.realtimeSinceStartup;
            bool burst = group == PuzzleAudioGroup.Match3 && (index == 2 || index == 3 || index == 5);
            bool result = index == 4 || index == 6;
            if ((!result && now - instance.lastPuzzleAt < .038f) ||
                (burst && now - instance.lastMatchBurstAt < .16f))
            {
                return;
            }
            instance.lastPuzzleAt = now;
            if (burst)
            {
                instance.lastMatchBurstAt = now;
            }
            AudioClip clip = instance.audioSet?.Puzzle(group, index);
            if (clip == null)
            {
                int fallback = PuzzleFeedback.FallbackIndex(index);
                if (instance.puzzles[fallback] == null)
                {
                    instance.puzzles[fallback] = PuzzleFeedback.MakePuzzleTone(fallback);
                }
                clip = instance.puzzles[fallback];
            }
            instance.puzzleOwner = owner;
            instance.puzzle.clip = clip;
            instance.puzzle.Play();
        }

        internal static void StopPuzzle(Component owner)
        {
            if (instance != null && instance.puzzleOwner != null && owner != null &&
                instance.puzzleOwner.gameObject == owner.gameObject)
            {
                instance.puzzle.Stop();
                instance.puzzleOwner = null;
            }
        }

        private void BalanceChanged(int balance)
        {
            bool gained = balance > coins;
            coins = balance;
            if (!CheckLevel() && gained)
            {
                Play(BureauCue.Coins);
            }
        }

        private bool CheckLevel()
        {
            int next = game.Quests.Level;
            bool advanced = next > level;
            level = next;
            if (advanced)
            {
                Play(BureauCue.Level);
            }
            return advanced;
        }

        private void XpChanged(int xp) => CheckLevel();
        private void PaymentRegistered(string day) => Play(BureauCue.Payment);
        private void ClueCollected(string caseId, string clueId) => Play(BureauCue.Clue);
        private void RewardClaimed() => Play(BureauCue.Reward);
        private void DialogueChanged()
        {
            if (game.Dialogue.IsActive)
            {
                Play(BureauCue.Dialogue);
            }
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            if (game != null)
            {
                game.Wallet.OnBalanceChanged -= BalanceChanged;
                game.Experience.OnXpChanged -= XpChanged;
                game.Dialogue.OnDialogueChanged -= DialogueChanged;
                game.Payments.OnPaymentRegistered -= PaymentRegistered;
                game.Investigations.OnClueCollected -= ClueCollected;
                game.Rewards.OnRewardClaimed -= RewardClaimed;
            }
            if (instance == this)
            {
                instance = null;
            }
            foreach (AudioClip clip in cues)
            {
                if (clip != null)
                {
                    Destroy(clip);
                }
            }
            foreach (AudioClip clip in puzzles)
            {
                if (clip != null)
                {
                    Destroy(clip);
                }
            }
        }
    }
}
