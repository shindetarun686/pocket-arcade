using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    [Serializable] public sealed class WordGuessSave { public int version = 1; public int seed; public string[] guesses; public int hintMask; }
    [Serializable] public sealed class HangmanSave { public int version = 1; public int seed; public string guessed; public int hints; }
    [Serializable] public sealed class SoundMemorySave { public int version = 1; public int seed; public int rounds; public bool over; }

    // Word Guess, Hangman and Sound Memory.
    public sealed partial class PocketArcadeApp
    {
        private WordGuessGame _wordGuess;
        private HangmanGame _hangman;
        private SoundMemoryGame _soundMemory;
        private int _wordHintMask, _hangmanHints;
        private AudioClip[] _patternTones;
        private static readonly string[] KeyboardRows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        private static readonly Color WordGreen = new Color32(64, 186, 112, 255), WordAmber = new Color32(232, 176, 48, 255), WordGray = new Color32(92, 102, 120, 255);

        // On-screen keyboard shared by the word games. `state` gives -1 unused,
        // 0 absent, 1 present, 2 exact for colouring.
        private void Keyboard(string prefix, float top, float keyH, Func<char, int> state, Func<char, bool> enabled, Action<char> press)
        {
            float gap = 10, keyW = (ScreenW - 60 - gap * 9) / 10;
            for (var row = 0; row < KeyboardRows.Length; row++)
            for (var col = 0; col < KeyboardRows[row].Length; col++)
            {
                var letter = KeyboardRows[row][col]; int s = state(letter);
                Color fill = s == 2 ? WordGreen : s == 1 ? WordAmber : s == 0 ? (Color)new Color32(52, 58, 70, 255) : (Color)new Color32(222, 228, 238, 255);
                var key = Button(_root, letter.ToString(), fill, () => press(letter));
                key.name = prefix + letter; key.interactable = enabled(letter);
                BoardTile(key, fill, s >= 0 ? Color.white : Ui.PaperInk, true);
                key.GetComponentInChildren<Text>().fontSize = 38;
                if (s == 0) key.GetComponentInChildren<Text>().color = new Color(1, 1, 1, .45f);
                float offset = (10 - KeyboardRows[row].Length) * (keyW + gap) / 2;
                Place(key.GetComponent<RectTransform>(), 30 + offset + col * (keyW + gap), top + row * (keyH + 12), keyW, keyH);
            }
        }

        private IEnumerator TypingInput(int session, Action<char> letter, Action back, Action enter)
        {
            while (session == _screenSession)
            {
                bool modal = _root.Find("ConfirmationOverlay") != null || _root.Find("ResultOverlay") != null || _root.Find("HelpOverlay") != null;
                if (!modal)
                {
                    foreach (char c in Input.inputString)
                    {
                        if (char.IsLetter(c)) { var upper = char.ToUpperInvariant(c); if (upper >= 'A' && upper <= 'Z') letter(upper); }
                        else if (c == '\b' && back != null) back();
                        else if ((c == '\n' || c == '\r') && enter != null) enter();
                    }
                }
                yield return null;
            }
        }

        // ---------------- Word Guess ----------------
        private void ShowWordGuess()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceWordGuess(); return; }
            int session = ++_screenSession;
            const string id = "74_WORDLE";
            int guessLimit = new[] { 8, 6, 5, 4, 3 }[ReferenceDifficultyFor(id)];
            if (_wordGuess == null)
            {
                var saved = SaveStore.Load<WordGuessSave>("wordguess.v1");
                _wordGuess = new WordGuessGame(saved != null && saved.version == 1 ? saved.seed : Environment.TickCount, guessLimit);
                _wordHintMask = saved != null ? saved.hintMask : 0;
                if (saved != null && saved.version == 1)
                    try { _wordGuess.Restore(saved.guesses); } catch (ArgumentException) { _wordGuess = new WordGuessGame(Environment.TickCount, guessLimit); _wordHintMask = 0; }
            }
            var game = _wordGuess;
            var entry = ""; int revealRow = -1; bool shakeRow = false, reported = game.IsOver;
            Action fresh = () => { _wordGuess = new WordGuessGame(Environment.TickCount, guessLimit); _wordHintMask = 0; ShowWordGuess(); };
            Action<string> render = null;
            Action<char> type = letter => { if (game.IsOver || entry.Length >= 5) return; entry += letter; Play(Sfx.Tap); render(null); };
            Action erase = () => { if (entry.Length == 0 || game.IsOver) return; entry = entry.Substring(0, entry.Length - 1); render(null); };
            Action submit = () =>
            {
                if (game.IsOver) return;
                if (entry.Length != 5) { shakeRow = true; Play(Sfx.Bad); render("Enter five letters"); return; }
                if (!game.Submit(entry)) { shakeRow = true; Play(Sfx.Bad); render("Not in the word list"); return; }
                revealRow = game.Guesses.Length - 1; entry = "";
                Play(game.IsWon ? Sfx.Good : Sfx.Flip); render(null);
            };
            render = notice =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Word Guess", id, "STREAK " + Streak(id), () => Confirm("New word?", "Replace this Word Guess game?", fresh));
                SaveStore.Write("wordguess.v1", new WordGuessSave { seed = game.Seed, guesses = game.Guesses, hintMask = _wordHintMask });
                var guesses = game.Guesses;
                var keyboardState = new int[26]; for (var i = 0; i < 26; i++) keyboardState[i] = -1;
                float tile = Mathf.Min(150, (BottomRow(0) - 3 * 112 - 60 - (ContentTop + 10)) / game.GuessLimit - 12);
                float left = (ScreenW - (tile * 5 + 12 * 4)) / 2;
                for (var row = 0; row < game.GuessLimit; row++)
                {
                    var word = row < guesses.Length ? guesses[row] : row == guesses.Length ? entry : "";
                    var feedback = row < guesses.Length ? WordGuessGame.Feedback(game.Target, word) : null;
                    for (var column = 0; column < 5; column++)
                    {
                        var state = feedback == null ? -1 : feedback[column];
                        bool hinted = row == guesses.Length && !game.IsOver && (_wordHintMask & (1 << column)) != 0 && column >= word.Length;
                        Color color = state == 2 ? WordGreen : state == 1 ? WordAmber : state == 0 ? WordGray : new Color(1, 1, 1, .06f);
                        var cellRect = Panel(_root, color); cellRect.name = "WordCell_" + row + "_" + column;
                        cellRect.GetComponent<Image>().raycastTarget = false;
                        PlaceCentered(cellRect, left + column * (tile + 12), ContentTop + 10 + row * (tile + 12), tile, tile);
                        RoundSurface(cellRect, color);
                        if (state < 0) TileBorder(cellRect, row == guesses.Length && column < word.Length ? new Color(1, 1, 1, .55f) : new Color(1, 1, 1, .16f), 3);
                        string shown = column < word.Length ? word[column].ToString() : hinted ? game.Target[column].ToString() : "";
                        var label = Text(cellRect, shown, Mathf.RoundToInt(tile * .5f), FontStyle.Bold, Color.white);
                        label.color = hinted ? new Color(1, 1, 1, .35f) : Color.white; label.alignment = TextAnchor.MiddleCenter; Stretch(label.rectTransform);
                        if (feedback != null) keyboardState[word[column] - 'A'] = Math.Max(keyboardState[word[column] - 'A'], state);
                        if (row == revealRow) UiMotion.Flip(cellRect, column * .12f, .2f);
                        if (row == revealRow && game.IsWon) UiMotion.Bounce(cellRect, new Vector2(0, tile * .45f), .45f, .75f + column * .09f);
                        else if (row == guesses.Length && column == word.Length - 1 && !shakeRow && notice == null) UiMotion.Pop(cellRect, 0, .12f);
                        if (row == guesses.Length && shakeRow) UiMotion.Shake(cellRect);
                    }
                }
                revealRow = -1; shakeRow = false;
                float keysTop = BottomRow(0) - 3 * 112 - 10;
                Keyboard("WordKey_", keysTop, 100, letter => keyboardState[letter - 'A'], letter => !game.IsOver, type);
                ActionRow(BottomRow(0),
                    new Act("WordDelete", "DELETE", "arrow0", 1, erase, !game.IsOver && entry.Length > 0),
                    new Act("WordHint", "HINT", "bulb", 1, () =>
                    {
                        for (int c = 0; c < 5; c++)
                        {
                            bool known = (_wordHintMask & (1 << c)) != 0;
                            foreach (var g in game.Guesses) if (g[c] == game.Target[c]) known = true;
                            if (known) continue;
                            _wordHintMask |= 1 << c; Play(Sfx.Pop); render("Letter " + (c + 1) + " is " + game.Target[c]); return;
                        }
                        Toast("You already know every position");
                    }, !game.IsOver && CountBits(_wordHintMask) < 2, (2 - CountBits(_wordHintMask)).ToString()),
                    new Act("WordEnter", "ENTER", "check", 0, submit, !game.IsOver && entry.Length == 5));
                if (notice != null) Toast(notice);
                if (game.IsOver && !reported)
                {
                    reported = true;
                    int streak = Streak(id, game.IsWon);
                    int played = SaveStore.GetInt("played." + id), won = SaveStore.GetInt("won." + id);
                    StartCoroutine(ResultAfter(session, .9f, () => ShowResult(game.IsWon, game.IsWon ? "Got it!" : "Out of tries",
                        game.IsWon ? "Solved in " + game.Guesses.Length + " of " + game.GuessLimit + "." : "The word was " + game.Target + ".",
                        new[] { new Stat("Streak", streak.ToString()), new Stat("Win rate", (played == 0 ? 0 : won * 100 / played) + "%"), new Stat("Played", played.ToString()) }, "NEW WORD", fresh)));
                }
            };
            render(null);
            StartCoroutine(TypingInput(session, type, erase, submit));
        }

        private static int CountBits(int mask) { int n = 0; while (mask != 0) { n += mask & 1; mask >>= 1; } return n; }

        // ---------------- Hangman ----------------
        private void ShowHangman()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceHangman(); return; }
            int session = ++_screenSession;
            const string id = "76_HANGMAN";
            int mistakeLimit = new[] { 8, 6, 5, 4, 3 }[ReferenceDifficultyFor(id)];
            if (_hangman == null)
            {
                var saved = SaveStore.Load<HangmanSave>("hangman.v1");
                _hangman = new HangmanGame(saved != null && saved.version == 1 ? saved.seed : Environment.TickCount, mistakeLimit);
                _hangmanHints = saved != null ? saved.hints : 0;
                if (saved != null && saved.version == 1)
                    try { _hangman.Restore(saved.guessed); } catch (ArgumentException) { _hangman = new HangmanGame(Environment.TickCount, mistakeLimit); _hangmanHints = 0; }
            }
            var game = _hangman;
            char last = '\0'; bool reported = game.IsOver; int mistakesBefore = game.Mistakes;
            Action fresh = () => { _hangman = new HangmanGame(Environment.TickCount, mistakeLimit); _hangmanHints = 0; ShowHangman(); };
            Action render = null;
            Action<char> guess = letter =>
            {
                if (game.IsOver || game.HasGuessed(letter)) return;
                mistakesBefore = game.Mistakes; game.Guess(letter); last = letter;
                Play(game.Mistakes > mistakesBefore ? Sfx.Bad : Sfx.Good); render();
            };
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Hangman", id, "STREAK " + Streak(id), () => Confirm("New word?", "Replace this Hangman game?", fresh));
                SaveStore.Write("hangman.v1", new HangmanSave { seed = game.Seed, guessed = game.Guessed, hints = _hangmanHints });
                var hud = Hud("Lives", (game.MistakeLimit - game.Mistakes) + " / " + game.MistakeLimit, "Letters", game.Word.Length.ToString());
                bool missed = last != '\0' && game.Mistakes > mistakesBefore;
                if (missed) { hud[0].Value.color = Ui.Danger; UiMotion.Shake(hud[0].Rect); }
                float keysTop = BottomRow(0) - 3 * 112 - 10;
                float drawTop = ContentTop + 10, drawH = Mathf.Max(260, keysTop - 190 - drawTop);
                drawH = Mathf.Min(drawH, 760); float drawW = Mathf.Min(ScreenW - 120, drawH * 1.1f);
                var stage = Panel(_root, new Color(1, 1, 1, .05f)); stage.GetComponent<Image>().raycastTarget = false;
                Place(stage, (ScreenW - drawW) / 2, drawTop + 20, drawW, drawH); RoundSurface(stage, new Color(1, 1, 1, .05f));
                HangmanFigure(stage, Mathf.CeilToInt(game.Mistakes * 6f / game.MistakeLimit), drawW, drawH, missed);
                // Word slots.
                float slot = Mathf.Min(96, (ScreenW - 100) / game.Word.Length - 12);
                float wordLeft = (ScreenW - game.Word.Length * (slot + 12)) / 2;
                for (int i = 0; i < game.Word.Length; i++)
                {
                    char c = game.Word[i]; bool shown = game.HasGuessed(c) || game.IsOver;
                    var line = Panel(_root, new Color(1, 1, 1, .5f)); line.GetComponent<Image>().raycastTarget = false;
                    Place(line, wordLeft + i * (slot + 12), keysTop - 72, slot, 6);
                    var letter = Text(_root, shown ? c.ToString() : "", Mathf.RoundToInt(slot * .7f), FontStyle.Bold, Ui.Text);
                    letter.color = game.HasGuessed(c) ? Color.white : Ui.Danger; letter.alignment = TextAnchor.LowerCenter;
                    PlaceCentered(letter.rectTransform, wordLeft + i * (slot + 12), keysTop - 72 - slot - 6, slot, slot);
                    if (shown && c == last) UiMotion.Pop(letter, i * .05f);
                    if (game.IsWon && !reported) UiMotion.Bounce(letter, new Vector2(0, slot * .5f), .45f, .15f + i * .07f);
                }
                Keyboard("HangmanKey_", keysTop, 100, letter => !game.HasGuessed(letter) ? -1 : game.Word.IndexOf(letter) >= 0 ? 2 : 0, letter => !game.IsOver && !game.HasGuessed(letter), guess);
                ActionRow(BottomRow(0),
                    new Act("HangmanHint", "HINT", "bulb", 1, () =>
                    {
                        foreach (char c in game.Word) if (!game.HasGuessed(c)) { _hangmanHints++; mistakesBefore = game.Mistakes; game.Guess(c); last = c; Play(Sfx.Pop); render(); return; }
                    }, !game.IsOver && _hangmanHints < 2, (2 - _hangmanHints).ToString()),
                    new Act("HangmanNew", "NEW WORD", "plus", 0, () => { if (game.IsOver) fresh(); else Confirm("New word?", "Replace this Hangman game?", fresh); }));
                last = '\0';
                if (game.IsOver && !reported)
                {
                    reported = true; int streak = Streak(id, game.IsWon);
                    StartCoroutine(ResultAfter(session, .7f, () => ShowResult(game.IsWon, game.IsWon ? "You saved him!" : "Out of lives", "The word was " + game.Word + ".",
                        new[] { new Stat("Streak", streak.ToString()), new Stat("Wrong letters", game.Mistakes.ToString()) }, "NEW WORD", fresh)));
                }
            };
            render();
            StartCoroutine(TypingInput(session, guess, null, null));
        }

        // Independent stick-figure gallows drawn with panels.
        private void HangmanFigure(RectTransform stage, int mistakes, float w, float h, bool animateLast)
        {
            Color wood = new Color32(196, 160, 120, 255), ink = Ui.Text;
            RectTransform Bar(Color color, float x, float y, float bw, float bh, float angle = 0)
            {
                var bar = Panel(stage, color); bar.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(bar, x, y, bw, bh); bar.localRotation = Quaternion.Euler(0, 0, angle); RoundSurface(bar, color);
                return bar;
            }
            float t = Mathf.Max(10, h * .035f);
            Bar(wood, w * .12f, h * .9f, w * .55f, t);
            Bar(wood, w * .22f, h * .08f, t, h * .84f);
            Bar(wood, w * .22f, h * .08f, w * .45f, t);
            Bar(wood, w * .64f, h * .08f, t * .6f, h * .12f);
            float cx = w * .64f + t * .3f, head = h * .16f;
            RectTransform part = null;
            if (mistakes >= 1) { var ring = Glyph(stage, "ring", ink, cx - head / 2, h * .2f, head, head); ring.Weight = t * .7f; if (mistakes == 1) part = ring.rectTransform; }
            if (mistakes >= 2) { var b = Bar(ink, cx - t * .4f, h * .2f + head, t * .8f, h * .27f); if (mistakes == 2) part = b; }
            if (mistakes >= 3) { var b = Bar(ink, cx - h * .14f, h * .44f, h * .16f, t * .8f, 30); if (mistakes == 3) part = b; }
            if (mistakes >= 4) { var b = Bar(ink, cx - h * .02f, h * .44f, h * .16f, t * .8f, -30); if (mistakes == 4) part = b; }
            if (mistakes >= 5) { var b = Bar(ink, cx - h * .12f, h * .66f, h * .17f, t * .8f, 60); if (mistakes == 5) part = b; }
            if (mistakes >= 6) { var b = Bar(ink, cx - h * .04f, h * .66f, h * .17f, t * .8f, -60); if (mistakes == 6) part = b; }
            if (part != null && animateLast) UiMotion.Pop(part, 0, .25f);
        }

        // ---------------- Sound Memory ----------------
        private void ShowSoundMemory()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceSoundMemory(); return; }
            var session = ++_screenSession;
            const string id = "78_SIMON";
            int difficulty = ReferenceDifficultyFor(id);
            if (_soundMemory == null)
            {
                var saved = SaveStore.Load<SoundMemorySave>("soundmemory.v1");
                _soundMemory = new SoundMemoryGame(saved != null && saved.version == 1 ? saved.seed : Environment.TickCount, difficulty + 1);
                if (saved != null && saved.version == 1)
                    try { _soundMemory.Restore(saved.rounds, saved.over); } catch (ArgumentException) { _soundMemory = new SoundMemoryGame(Environment.TickCount, difficulty + 1); }
            }
            var game = _soundMemory;
            game.RestartRound();
            var pads = new Button[4]; var playback = false; int lastPad = -1; bool reported = game.IsOver;
            var colors = new Color[] { new Color32(64, 200, 120, 255), new Color32(240, 80, 96, 255), new Color32(255, 196, 56, 255), new Color32(72, 140, 250, 255) };
            Action fresh = () => { _soundMemory = new SoundMemoryGame(Environment.TickCount, difficulty + 1); ShowSoundMemory(); };
            Action<string> render = null;
            IEnumerator Replay()
            {
                yield return new WaitForSeconds(0.55f);
                var pattern = game.Pattern;
                float on = Mathf.Max(.15f, .55f - difficulty * .08f - pattern.Length * .018f);
                float off = Mathf.Max(.07f, .24f - difficulty * .035f - pattern.Length * .006f);
                foreach (var pad in pattern)
                {
                    if (session != _screenSession) yield break;
                    Light(pad, true); PlayPatternTone(pad);
                    yield return new WaitForSeconds(on);
                    if (session != _screenSession) yield break;
                    Light(pad, false);
                    yield return new WaitForSeconds(off);
                }
                if (session != _screenSession) yield break;
                playback = false; render("Your turn");
            }
            void Light(int pad, bool lit)
            {
                if (pads[pad] == null) return;
                pads[pad].image.color = lit ? Color.Lerp(colors[pad], Color.white, .6f) : colors[pad];
                pads[pad].transform.localScale = lit ? Vector3.one * 1.04f : Vector3.one;
            }
            IEnumerator Flash(int pad) { Light(pad, true); yield return new WaitForSeconds(.16f); if (session == _screenSession) Light(pad, false); }
            render = notice =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Sound Memory", id, null, () => Confirm("New pattern?", "Replace this Sound Memory game?", fresh));
                SaveStore.Write("soundmemory.v1", new SoundMemorySave { seed = game.Seed, rounds = game.CompletedRounds, over = game.IsOver });
                int best = Mathf.Max(0, Best(id + ".rounds"));
                Hud("Round", (game.CompletedRounds + 1).ToString(), "Best", best.ToString());
                var status = Text(_root, game.IsOver ? "Pattern missed" : playback ? "Watch…" : notice ?? "Your turn", 40, FontStyle.Bold, Ui.Text);
                status.color = playback ? Ui.Primary : Color.white; status.alignment = TextAnchor.MiddleCenter; Place(status.rectTransform, 60, ContentTop + 6, ScreenW - 120, 70);
                float side;
                var area = BoardArea(ContentTop + 100, 1, 940, new Color(0, 0, 0, .25f), out side);
                float half = side / 2;
                for (var i = 0; i < 4; i++)
                {
                    var pad = i;
                    pads[i] = Button(area, "", colors[i], () =>
                    {
                        if (playback || game.IsOver) return;
                        PlayPatternTone(pad); lastPad = pad;
                        var result = game.Press(pad);
                        if (result == PatternInput.NextRound) { playback = true; Play(Sfx.Good); render(null); StartCoroutine(Replay()); }
                        else if (result == PatternInput.Incorrect) { Play(Sfx.Bad); render(null); }
                        else render(game.InputIndex + " / " + game.Pattern.Length);
                    });
                    pads[i].name = "SoundPad_" + i; pads[i].interactable = !playback && !game.IsOver;
                    if (i == lastPad)
                    {
                        UiMotion.Pulse(pads[i]);
                        var ring = Glyph(area, "ring", Color.Lerp(colors[i], Color.white, .5f), i % 2 * half + 18, i / 2 * half + 18, half - 36, half - 36); ring.Weight = 10;
                        UiMotion.Pop(ring, 0, .4f); UiMotion.Exit(ring, Vector2.zero, .45f);
                    }
                    var colorsState = pads[i].colors; colorsState.disabledColor = Color.white; pads[i].colors = colorsState;
                    PlaceCentered(pads[i].GetComponent<RectTransform>(), i % 2 * half + 18, i / 2 * half + 18, half - 36, half - 36);
                    BoardTile(pads[i], colors[i], Color.clear, true);
                    RoundSurface(pads[i].GetComponent<RectTransform>(), colors[i], true);
                }
                var hub = Panel(area, GamePage); hub.GetComponent<Image>().sprite = DuelDisc(); hub.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(hub, half - side * .14f, half - side * .14f, side * .28f, side * .28f);
                var count = Text(hub, game.Pattern.Length.ToString(), Mathf.RoundToInt(side * .1f), FontStyle.Bold, Color.white); count.color = Color.white;
                count.alignment = TextAnchor.MiddleCenter; Stretch(count.rectTransform);
                ActionRow(BottomRow(0),
                    new Act("SoundReplay", "REPLAY", "restart", 1, () => { if (!playback && !game.IsOver) { game.RestartRound(); playback = true; render(null); StartCoroutine(Replay()); } }, !playback && !game.IsOver),
                    new Act("SoundNew", "NEW GAME", "plus", 0, () => { if (game.IsOver) fresh(); else Confirm("New pattern?", "Replace this Sound Memory game?", fresh); }, !playback));
                if (!_sound && !game.IsOver) Toast("Sound is off. Turn it on in Settings to hear the tones");
                if (game.IsOver && !reported)
                {
                    reported = true;
                    bool newBest = RecordBest(id + ".rounds", game.CompletedRounds, false);
                    StartCoroutine(ResultAfter(session, .5f, () => ShowResult(false, "Pattern missed", "You repeated " + game.CompletedRounds + (game.CompletedRounds == 1 ? " round." : " rounds."),
                        new[] { new Stat("Rounds", game.CompletedRounds.ToString(), newBest && game.CompletedRounds > 0), new Stat("Best", Mathf.Max(0, Best(id + ".rounds")).ToString()) }, "PLAY AGAIN", fresh)));
                }
            };
            playback = !game.IsOver; render(null);
            if (!game.IsOver) StartCoroutine(Replay());
        }

        private void PlayPatternTone(int pad)
        {
            if (!_sound) return;
            if (_patternTones == null)
            {
                _patternTones = new AudioClip[4]; var frequencies = new[] { 329.63f, 392f, 523.25f, 659.25f };
                for (var i = 0; i < 4; i++)
                {
                    var samples = new float[13230];
                    for (var j = 0; j < samples.Length; j++)
                    {
                        float t = j / (float)samples.Length;
                        samples[j] = (Mathf.Sin(j * 2f * Mathf.PI * frequencies[i] / 44100f) + .3f * Mathf.Sin(j * 4f * Mathf.PI * frequencies[i] / 44100f)) * Mathf.Min(1f, j / 200f) * Mathf.Pow(1f - t, 1.4f) * .5f;
                    }
                    _patternTones[i] = AudioClip.Create("PatternTone" + i, samples.Length, 1, 44100, false); _patternTones[i].SetData(samples, 0);
                }
            }
            _audio.PlayOneShot(_patternTones[pad], _volume);
        }
    }
}
