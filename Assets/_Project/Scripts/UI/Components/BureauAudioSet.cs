using System;
using UnityEngine;

namespace DeloUlybki.UI.Components
{
    internal enum PuzzleAudioGroup { Match3, Words, Memory, Hidden, Quiz }

    [CreateAssetMenu(menuName = "Buro Ulybok/Audio Set")]
    public sealed class BureauAudioSet : ScriptableObject
    {
        [SerializeField] private AudioClip cityMusic, puzzleMusic;
        [SerializeField] private AudioClip button, section, dialogue, clue, coins, reward, level, payment, purchase, place;

        [SerializeField] private PuzzleClips match3 = new PuzzleClips();
        [SerializeField] private PuzzleClips words = new PuzzleClips();
        [SerializeField] private PuzzleClips memory = new PuzzleClips();
        [SerializeField] private PuzzleClips hidden = new PuzzleClips();
        [SerializeField] private PuzzleClips quiz = new PuzzleClips();

        internal AudioClip Music(int index) => index == 0 ? cityMusic : puzzleMusic;

        internal AudioClip Effect(BureauCue cue) => cue switch
        {
            BureauCue.Button => button,
            BureauCue.Section => section,
            BureauCue.Dialogue => dialogue,
            BureauCue.Clue => clue,
            BureauCue.Coins => coins,
            BureauCue.Reward => reward,
            BureauCue.Level => level,
            BureauCue.Payment => payment,
            BureauCue.Purchase => purchase,
            BureauCue.Place => place,
            _ => null
        };

        internal AudioClip Puzzle(PuzzleAudioGroup group, int index)
        {
            PuzzleClips clips = group switch
            {
                PuzzleAudioGroup.Match3 => match3,
                PuzzleAudioGroup.Words => words,
                PuzzleAudioGroup.Memory => memory,
                PuzzleAudioGroup.Hidden => hidden,
                PuzzleAudioGroup.Quiz => quiz,
                _ => null
            };
            return clips?.Get(index);
        }

        [Serializable]
        private sealed class PuzzleClips
        {
            [SerializeField] private AudioClip action, invalid, success, combo, victory, cascade, defeat;

            public AudioClip Get(int index) => index switch
            {
                0 => action,
                1 => invalid,
                2 => success,
                3 => combo,
                4 => victory,
                5 => cascade,
                6 => defeat,
                _ => null
            };
        }
    }
}
