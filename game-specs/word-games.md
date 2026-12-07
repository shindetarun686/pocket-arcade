# Word and pattern modules

These are independent implementations, not certified copies of original behavior.
Source: `analysis-input/reference/resources/catalog-gameinfo-config.json`, pinned
SHA-256 `b5903aced906e611a857ee5298319c52c4a1ad66e72cc872394ef408fd228d31`.
Every GameInfo entry has source-member/path-ID provenance and validation checks.

| Module | Recovered declaration | Independent implementation | Remaining gaps |
|---|---|---|---|
| `74_WORDLE`, Word Guess | Five letters, six attempts, correct-place and wrong-place feedback | Two-pass occurrence-limited feedback, on-screen keyboard, terminal lock, validated transcript save/resume | Original dictionary, accepted guesses, keyboard/UI, modes, statistics and localization |
| `76_HANGMAN`, Hangman | Guess the letters of a hidden word before the hanging completes | Six-error limit, case-normalized unique guesses, repeated-letter reveal, independent line art, validated saves | Original word data, error allowance, art, languages, modes and difficulty |
| `78_SIMON`, Sound Memory | Repeat a growing button sequence | Four colored pads, deterministic growing pattern, visual/audio playback, input lock during playback, session-cancel protection, replay and saves | Original pad count/layout, frequencies, timing, replay allowance, scoring and difficulty |

The independently authored English vocabulary is a bounded set of common
five-letter words, not extracted original data. Generated tones contain no
original audio. Original scene/prefab assets have not been imported.

Saved sequences and words are reproduced from the saved seed; rejected
transcripts do not partially replace a live model. Sound Memory resumes at the
start of the current round; it does not restore mid-tone playback. No completed
original-game UI/rules/functions verification is claimed.
