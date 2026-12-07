using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Memory vs Bot following the user's recording (WhatsApp Video 2026-11-24
    // 3.24.33 PM (1); UIReview/specs-20261124/49_MEMORY.md) and the APK sheet
    // (apk-ui-analysis-20261124/49_MEMORY.md): turn-coloured page strips
    // (#FC9E78 player / #59A7D8 bot) framed by black bars around a translucent
    // dark table (#353039 @ 85 %), YOU vs BOT bar, no restart, tilted yellow
    // cards with white borders and drop shadows (original M_Icon_Background
    // backs and M_Icon_* fronts; the other fronts are independently composed),
    // the dealt-from-the-centre opening, 3D flips, simultaneous flip-back after
    // a 1.5 s mismatch hold, the matched pair flying under the score bar, the
    // "Bot thinking" pill and the "Your turn" arc. Rules: MemoryDuelBoard
    // (MemoryRefModels.cs), save key memory.v2; the old single-player memory.v1
    // save is left untouched. The round end is inferred (not recorded).
    // PLAY VS. FRIEND (pass-and-play) reuses the other friend modes' pattern
    // (Tic Tac Toe / Reversi / Dots and Boxes): RED vs BLUE bar labels, coral
    // page + coral "Your turn" arc for RED, blue page + blue arc for BLUE, no
    // "Bot thinking" pill, "RED WINS!" / "BLUE WINS!" / "Draw" round end.
    // Friend games use their own save memory.friend.v2 so a bot game in
    // progress is kept. Memory friend-mode visuals were not recorded; they
    // are inferred from the APK texts and our other friend modes.
    public sealed partial class PocketArcadeApp
    {
        private const string MemoryModeKey = "memory.mode.friend";
        private static readonly Color MemoryDealPage = new Color32(226, 147, 108, 255);          // #E2936C
        private static readonly Color MemoryTable = new Color(53 / 255f, 48 / 255f, 57 / 255f, .85f); // #353039 @ 85 %
        private static readonly Color MemoryArc = new Color32(236, 132, 93, 255);                // #EC845D
        private static readonly Color MemoryPill = new Color32(54, 76, 89, 235);                 // #364C59 on the table
        // All 16 original fronts (decoded from the APK). The first five keep their
        // old face indexes so saved games show the same pictures.
        private static readonly string[] MemoryOriginalFaces = { "M_Icon_01", "M_Icon_02", "M_Icon_05", "M_Icon_08", "M_Icon_10",
            "M_Icon_03", "M_Icon_04", "M_Icon_06", "M_Icon_07", "M_Icon_09", "M_Icon_11", "M_Icon_12", "M_Icon_13", "M_Icon_14", "M_Icon_15", "M_Icon_16" };

        private sealed class MemoryCardView
        {
            public RectTransform Root, Flip;
            public GameObject Back, Face;
        }

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen
        // (same shape as SetReferenceReversiMode / SetReferenceDotsBoxesMode).
        // Only the mode flag changes; both games' saves are kept.
        private void SetReferenceMemoryMode(bool vsBot)
        {
            SaveStore.SetInt(MemoryModeKey, vsBot ? 0 : 1);
        }

        private void ShowReferenceMemory()
        {
            int session = ++_screenSession;
            const string id = "49_MEMORY";
            const string prefix = "Memory";
            bool friend = SaveStore.GetInt(MemoryModeKey, 0) == 1;
            string key = friend ? "memory.friend.v2" : "memory.v2";
            int tier = ReferenceDifficultyFor(id);
            MemoryDuelBoard board = null;
            var saved = SaveStore.Load<MemoryDuelSave>(key);
            if (saved != null)
            {
                try { board = MemoryDuelBoard.FromSave(saved); }
                catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Memory save: " + error.Message); }
            }
            if (board != null && (board.Tier != tier || board.Friend != friend)) board = null;
            if (board != null && board.IsOver)
            {
                MemoryCountResult(board);
                board = new MemoryDuelBoard(Environment.TickCount, tier, board.Starter == MemoryDuelBoard.You ? MemoryDuelBoard.Bot : MemoryDuelBoard.You, friend);
            }
            if (board == null) board = new MemoryDuelBoard(Environment.TickCount, tier, MemoryDuelBoard.You, friend);
            // Seat 1 (You / RED) or, between friends, whoever holds the phone.
            Func<bool> humanTurn = () => friend || board.Current == MemoryDuelBoard.You;
            SaveStore.Write(key, board.Save());
            Action save = () => SaveStore.Write(key, board.Save());
            string tierName = SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)];

            // Page strips (turn colour) y 0-115 and 1495-1612, black bars
            // 116-129 / 1471-1494, translucent table between them.
            var page = ReviewPage(MemoryDealPage, "Reference.Memory");
            _versusBlendTokens.Clear();
            var paint = VersusPagePaint(page, prefix + ".Page", MemoryDealPage);
            float tableBottom = ReviewHeight - 141;
            var topBar = Panel(page, Color.black); topBar.GetComponent<Image>().raycastTarget = false; Place(topBar, 0, 116, 720, 13);
            var table = Panel(page, MemoryTable); table.name = prefix + ".Table"; table.GetComponent<Image>().raycastTarget = false;
            Place(table, 0, 129, 720, tableBottom - 129);
            var bottomBar = Panel(page, Color.black); bottomBar.GetComponent<Image>().raycastTarget = false; Place(bottomBar, 0, tableBottom, 720, 23);

            // Cards: MEDIUM rows 3/4/4/4/4/3, columns x 117/279/441/603 (pitch 162),
            // rows pitch 161 centred near y 806, cards 128 with an 11 px border.
            int[] rows = board.Rows;
            int widest = 0; foreach (int n in rows) widest = Mathf.Max(widest, n);
            float pitchX = widest >= 5 ? 136 : 162, pitchY = pitchX * 161f / 162f, cardSize = pitchX * 128f / 162f;
            float centre = (129 + tableBottom) / 2 + 6, available = tableBottom - 12 - 215;
            if (rows.Length * pitchY > available)
            {
                float k = available / (rows.Length * pitchY);
                pitchX *= k; pitchY *= k; cardSize *= k;
            }
            float firstRow = centre - (rows.Length - 1) * pitchY / 2;
            if (firstRow - pitchY / 2 < 215) firstRow = 215 + pitchY / 2;
            var slots = new Vector2[board.Count];
            int slot = 0;
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r]; c++)
                    slots[slot++] = new Vector2(360 + (c - (rows[r] - 1) / 2f) * pitchX, firstRow + r * pitchY);
            float pairY = firstRow + (rows.Length - 1) * pitchY / 2;

            var cardLayer = VersusLayer(page, prefix + ".Cards");
            var flight = new GameObject(prefix + ".Flight", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            flight.SetParent(page, false); Place(flight, 0, 205, 720, ReviewHeight - 205);
            var views = new MemoryCardView[board.Count];
            var tilt = new System.Random(board.Seed);
            bool accept = false, over = false;
            Action<int> tap = null;
            for (int i = 0; i < board.Count; i++)
            {
                float angle = ((float)tilt.NextDouble() * 2 - 1) * 8;   // random tilt kept all game (APK maxCardAngle=8)
                if (board.IsRemoved(i)) continue;
                int index = i;
                var button = ReviewButton(cardLayer, prefix + ".Cell." + i, "", new Color(1, 1, 1, 0), () => tap(index), 0, 0, cardSize, cardSize);
                button.transition = Selectable.Transition.None;
                var view = new MemoryCardView();
                view.Root = button.GetComponent<RectTransform>();
                PlaceCentered(view.Root, slots[i].x - cardSize / 2, slots[i].y - cardSize / 2, cardSize, cardSize);
                view.Root.localRotation = Quaternion.Euler(0, 0, angle);
                view.Flip = new GameObject("Flip", typeof(RectTransform)).GetComponent<RectTransform>();
                view.Flip.SetParent(view.Root, false); Stretch(view.Flip);
                var shadow = Panel(view.Flip, new Color(0, 0, 0, .22f)); shadow.GetComponent<Image>().raycastTarget = false;
                float lift = cardSize * .075f;
                Place(shadow, lift, lift, cardSize, cardSize); ReviewPlate(shadow, new Color(0, 0, 0, .22f), cardSize * .08f);
                view.Back = MemoryBack(view.Flip, cardSize).gameObject;
                view.Face = MemoryFace(view.Flip, board.Face(i), cardSize).gameObject;
                view.Face.SetActive(false);
                views[i] = view;
            }

            // Header: Back only and the YOU vs BOT bar (pair counts). PLAY VS.
            // FRIEND: APK PvP layout (pvpScorePosition=2 bottom-left score disc,
            // pvpExitPosition=0 top-right EXIT) instead of the top bar.
            _back = () => BackToLobby(id);
            Text[] scores;
            if (!friend)
            {
                ReviewCircle(page, prefix + ".Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
                scores = VersusScoreBar(page, tierName, board.YouPairs, board.BotPairs, "YOU", "BOT");
            }
            else scores = VersusFriendHud(page, prefix, 2, 0, board.YouPairs, board.BotPairs, () => BackToLobby(id));

            RectTransform pill = null;
            Action log = () => Debug.Log("ReferenceMemory mode=" + (friend ? "friend" : "bot") + " tier=" + tierName + " cards=" + board.Count + " left=" + (board.Count - board.RemovedCount())
                + " you=" + board.YouPairs + " bot=" + board.BotPairs + " turn=" + (board.IsOver ? "over" : friend ? (board.Current == MemoryDuelBoard.Red ? "red" : "blue") : board.Current == MemoryDuelBoard.You ? "you" : "bot")
                + " turns=" + board.Turns);
            Action<float> botMove = null;
            Action<float, float> beginTurn = null;
            Action<int> reveal = null;
            Action finish = null;

            beginTurn = (blend, delay) =>
            {
                if (session != _screenSession || over) return;
                log();
                bool red = board.Current == MemoryDuelBoard.You;
                VersusBlend(session, paint, red ? ShellTurnPlayer : ShellTurnBot, blend, delay);
                if (humanTurn())
                {
                    // Friend mode: coral arc for RED; BLUE's arc (#479ABE) is turned
                    // to the top edge (APK TurnBlue rotated 180 degrees).
                    VersusAfter(session, delay, () => { if (!over) VersusYourTurn(session, page, red ? MemoryArc : VersusArcBlue, .17f, friend && !red); });
                    return;
                }
                pill = VersusBotThinking(session, page, MemoryPill, .17f, delay);
                // First bot flip 0.83-0.89 s after the pill is fully shown.
                botMove(delay + .17f + .85f);
            };

            botMove = delay => VersusAfter(session, delay, () =>
            {
                if (over || friend || board.Current != MemoryDuelBoard.Bot || board.PendingMismatch) return;
                int pick = board.BotPick();
                if (pick < 0) return;
                // The pill fades out (~0.3 s) as the bot's first card starts to turn.
                if (pill != null) { VersusEndThinking(session, pill, .3f, 0); pill = null; }
                reveal(pick);
            });

            reveal = i =>
            {
                var view = views[i];
                int result = board.Reveal(i);
                if (result == MemoryDuelBoard.RevealInvalid || view == null) return;
                accept = false;
                save();
                Play(Sfx.Flip);
                log();
                // 3D turn about the vertical axis, ~0.5 s, face swapped edge-on.
                MemoryFlip(session, view, true, .5f, () =>
                {
                    if (result == MemoryDuelBoard.RevealFirst)
                    {
                        if (humanTurn()) accept = true;
                        else botMove(.5f);   // bot flips start 1.0 s apart
                        return;
                    }
                    if (result == MemoryDuelBoard.RevealMismatch)
                    {
                        // Pair stays up ~1.5 s, then both turn back together (0.45 s)
                        // while the turn changes (page blend 0.45 s).
                        VersusAfter(session, 1.5f, () =>
                        {
                            int a = board.First, b = board.Second;
                            board.CloseMismatch(); save();
                            Play(Sfx.Flip);
                            if (a >= 0 && views[a] != null) MemoryFlip(session, views[a], false, .45f, null);
                            if (b >= 0 && views[b] != null) MemoryFlip(session, views[b], false, .45f, null);
                            if (humanTurn()) VersusAfter(session, .3f, () => { if (!over) accept = true; });
                            beginTurn(.45f, 0);
                        });
                        return;
                    }
                    // Match: hold ~0.65 s, score changes at once, then the pair flies.
                    VersusAfter(session, .65f, () =>
                    {
                        Play(Sfx.Good);
                        scores[0].text = board.YouPairs.ToString(); scores[1].text = board.BotPairs.ToString();
                        AnalyticsScore(id, board.YouPairs);
                        int a = board.LastA, b = board.LastB;
                        var first = views[a]; var second = views[b];
                        views[a] = null; views[b] = null;
                        // APK "Red Leave Point" (0,-7) / "Blue Leave Point" (0,+7): the
                        // bot's (blue) pairs leave upwards (recorded), yours (red) downwards.
                        bool down = board.Owner(a) == MemoryDuelBoard.You;
                        MemoryPairFlight(session, flight, first, second, pairY, down, () =>
                        {
                            log();
                            if (board.IsOver) { finish(); return; }
                            // The same player keeps the turn: page stays, no pill.
                            if (humanTurn()) accept = true;
                            else botMove(.64f);
                        });
                    });
                });
            };

            tap = i =>
            {
                if (session != _screenSession || !accept || over || !humanTurn() || !board.CanReveal(i)) return;
                accept = false;
                VersusDropTurnArc(session, page, .3f);
                reveal(i);
            };

            finish = () =>
            {
                if (over) return;
                over = true; accept = false;
                VersusDropTurnArc(session, page, .2f);
                if (pill != null) { VersusEndThinking(session, pill, .1f, 0); pill = null; }
                MemoryCountResult(board); save();
                int winner = board.Winner;
                int outcome = winner == MemoryDuelBoard.You ? 1 : winner == MemoryDuelBoard.Bot ? 2 : 3;
                int starter = board.Starter == MemoryDuelBoard.You ? MemoryDuelBoard.Bot : MemoryDuelBoard.You;
                if (outcome == 1) AnalyticsWin(id, board.YouPairs); else if (outcome == 2) AnalyticsLoss(id, board.YouPairs); else AnalyticsDraw(id, board.YouPairs);
                Debug.Log("ReferenceMemory end mode=" + (friend ? "friend" : "bot") + " outcome=" + (outcome == 3 ? "draw" : outcome == 1 ? (friend ? "red" : "you") : (friend ? "blue" : "bot"))
                    + " score=" + board.YouPairs + "-" + board.BotPairs);
                VersusAfter(session, .4f, () => VersusRoundEnd(prefix, outcome, !friend, () =>
                {
                    SaveStore.Write(key, new MemoryDuelBoard(Environment.TickCount, tier, starter, friend).Save());
                    ShowReferenceMemory();
                    AnalyticsNextLevel(id);
                }, () => BackToLobby(id)));
            };

            log();
            // Deal: cards fly out from near (330, 780) to their slots, upper rows
            // first, ~75 ms apart, with a slight overshoot; the first turn starts
            // ~1.25 s in (page brightens over ~1 s, arc grows) and input opens when
            // the deal has landed.
            int dealt = 0;
            for (int i = 0; i < board.Count; i++)
            {
                var view = views[i]; if (view == null) continue;
                if (MotionInstant) continue;
                Vector2 home = view.Root.anchoredPosition; Quaternion rest = view.Root.localRotation;
                Vector2 from = new Vector2(330, -780 * ReviewHeight / 1612f);
                view.Root.anchoredPosition = from; view.Root.localRotation = Quaternion.identity; view.Root.localScale = new Vector3(.85f, .85f, 1);
                view.Root.gameObject.SetActive(false);
                var root = view.Root;
                VersusAnimate(session, dealt * .075f, .32f, t =>
                {
                    if (root == null) return;
                    root.gameObject.SetActive(true);
                    const float c = 1.2f; float u = t - 1, e = 1 + (c + 1) * u * u * u + c * u * u;
                    root.anchoredPosition = Vector2.LerpUnclamped(from, home, e);
                    root.localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, rest, t);
                    float s = Mathf.Lerp(.85f, 1, t); root.localScale = new Vector3(s, s, 1);
                }, null);
                dealt++;
            }
            float dealTime = MotionInstant ? 0 : Mathf.Max(.5f, (dealt - 1) * .075f + .32f);
            if (MotionInstant)
            {
                beginTurn(0, 0);
                if (humanTurn()) accept = true;
            }
            else
            {
                float turnAt = Mathf.Max(.3f, dealTime - .4f);
                beginTurn(1f, turnAt);
                if (humanTurn()) VersusAfter(session, dealTime, () => { if (!over && humanTurn() && !board.PendingMismatch) accept = true; });
            }
        }

        private static void MemoryCountResult(MemoryDuelBoard board)
        {
            if (!board.IsOver || board.Counted) return;
            int winner = board.Winner;
            string stem = board.Friend ? "memory.friend.wins." : "memory.wins.";
            string stat = stem + (winner == MemoryDuelBoard.You ? (board.Friend ? "red" : "you") : winner == MemoryDuelBoard.Bot ? (board.Friend ? "blue" : "bot") : "draw");
            SaveStore.SetInt(stat, SaveStore.GetInt(stat, 0) + 1);
            board.Counted = true;
        }

        // 0.5 s turn about the vertical axis with a little perspective lift
        // (projected height up to x1.16 edge-on); the face swaps at edge-on.
        private void MemoryFlip(int session, MemoryCardView view, bool open, float duration, Action done)
        {
            if (view == null || view.Flip == null) { if (done != null) done(); return; }
            var flip = view.Flip; var back = view.Back; var face = view.Face;
            if (MotionInstant)
            {
                back.SetActive(!open); face.SetActive(open); flip.localScale = Vector3.one;
                if (done != null) done();
                return;
            }
            bool swapped = false;
            VersusAnimate(session, 0, duration, t =>
            {
                if (flip == null) return;
                if (!swapped && t >= .5f) { swapped = true; back.SetActive(!open); face.SetActive(open); }
                float angle = Mathf.PI * t;
                flip.localScale = new Vector3(Mathf.Max(.02f, Mathf.Abs(Mathf.Cos(angle))), 1 + .16f * Mathf.Sin(angle), 1);
            }, () =>
            {
                if (flip != null) flip.localScale = Vector3.one;
                if (back != null) back.SetActive(!open);
                if (face != null) face.SetActive(open);
                if (done != null) done();
            });
        }

        // Recorded match (34.67-36.08 s): the pair straightens, slides together
        // and grows to a side-by-side pair (faces ~190 px) centred on the table
        // (0.71 s), holds 0.12 s, then rises with acceleration under the score
        // bar (clipped at y 205) and is gone ~1.4 s after it started.
        private void MemoryPairFlight(int session, RectTransform clip, MemoryCardView first, MemoryCardView second, float pairY, bool down, Action done)
        {
            if (first == null || second == null) { if (done != null) done(); return; }
            var a = first.Root; var b = second.Root;
            if (MotionInstant)
            {
                Destroy(a.gameObject); Destroy(b.gameObject);
                if (done != null) done();
                return;
            }
            a.SetParent(clip, true); b.SetParent(clip, true);
            a.SetAsLastSibling(); b.SetAsLastSibling();
            foreach (var button in a.GetComponents<Button>()) button.interactable = false;
            foreach (var button in b.GetComponents<Button>()) button.interactable = false;
            if (a.anchoredPosition.x > b.anchoredPosition.x) { var swap = a; a = b; b = swap; }
            Vector2 fromA = a.anchoredPosition, fromB = b.anchoredPosition;
            Quaternion rotA = a.localRotation, rotB = b.localRotation;
            float size = a.sizeDelta.x, scale = 224f / Mathf.Max(1, size);
            float y = -(pairY - 205);
            Vector2 toA = new Vector2(240, y), toB = new Vector2(483, y);
            VersusAnimate(session, 0, .71f, t =>
            {
                if (a == null || b == null) return;
                float e = UiMotion.EaseInOut(t), s = Mathf.Lerp(1, scale, e);
                a.anchoredPosition = Vector2.Lerp(fromA, toA, e); b.anchoredPosition = Vector2.Lerp(fromB, toB, e);
                a.localRotation = Quaternion.Slerp(rotA, Quaternion.identity, e); b.localRotation = Quaternion.Slerp(rotB, Quaternion.identity, e);
                a.localScale = new Vector3(s, s, 1); b.localScale = new Vector3(s, s, 1);
            }, () =>
            {
                // Rise: ~600 px in ~0.47 s from rest -> about 5400 px/s^2.
                // Red pairs mirror the motion downwards, off the bottom edge.
                const float accel = 5400;
                float travel = (down ? ReviewHeight - pairY : pairY - 205) + size * scale / 2 + 12;
                float rise = Mathf.Sqrt(2 * travel / accel), sign = down ? -1 : 1;
                VersusAnimate(session, .12f, rise, t =>
                {
                    if (a == null || b == null) return;
                    float time = t * rise, lifted = sign * .5f * accel * time * time;
                    a.anchoredPosition = new Vector2(240, y + lifted); b.anchoredPosition = new Vector2(483, y + lifted);
                }, () =>
                {
                    if (a != null) Destroy(a.gameObject);
                    if (b != null) Destroy(b.gameObject);
                    if (done != null) done();
                });
            });
        }

        private RectTransform MemoryBack(RectTransform parent, float size)
        {
            var root = new GameObject("Back", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false); Place(root, 0, 0, size, size);
            var sprite = Art.ReferenceIcon("M_Icon_Background");
            if (sprite != null) { MemoryImage(root, sprite, Color.white, size / 2, size / 2, size, size); return root; }
            var frame = Panel(root, Color.white); frame.GetComponent<Image>().raycastTarget = false; Place(frame, 0, 0, size, size); ReviewPlate(frame, Color.white, size * .09f);
            var yellow = Panel(root, new Color32(255, 188, 39, 255)); yellow.GetComponent<Image>().raycastTarget = false;
            Place(yellow, size * .086f, size * .086f, size * .828f, size * .828f); ReviewPlate(yellow, new Color32(255, 188, 39, 255), size * .04f);
            return root;
        }

        // Card fronts: the five original M_Icon fronts in the APK resources,
        // then ten independently composed fronts in the same style (white
        // frame, coloured square, outlined icon) for the larger tables.
        private RectTransform MemoryFace(RectTransform parent, int face, float size)
        {
            var root = new GameObject("Face." + face, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false); Place(root, 0, 0, size, size);
            if (face < MemoryOriginalFaces.Length)
            {
                var original = Art.ReferenceIcon(MemoryOriginalFaces[face]);
                if (original != null) { MemoryImage(root, original, Color.white, size / 2, size / 2, size, size); return root; }
            }
            Color32[] backgrounds = {
                new Color32(46, 83, 113, 255), new Color32(170, 92, 66, 255), new Color32(1, 172, 222, 255), new Color32(1, 158, 223, 255), new Color32(148, 129, 149, 255),
                new Color32(247, 161, 192, 255), new Color32(143, 111, 184, 255), new Color32(4, 98, 187, 255), new Color32(253, 177, 119, 255), new Color32(91, 192, 235, 255),
                new Color32(45, 84, 115, 255), new Color32(254, 108, 85, 255), new Color32(113, 182, 56, 255), new Color32(46, 83, 113, 255), new Color32(42, 161, 67, 255) };
            Color bg = backgrounds[Mathf.Clamp(face, 0, backgrounds.Length - 1)];
            var frame = Panel(root, Color.white); frame.GetComponent<Image>().raycastTarget = false; Place(frame, 0, 0, size, size); ReviewPlate(frame, Color.white, size * .09f);
            var inner = Panel(root, bg); inner.GetComponent<Image>().raycastTarget = false;
            Place(inner, size * .086f, size * .086f, size * .828f, size * .828f); ReviewPlate(inner, bg, size * .04f);
            float u = size, c = size / 2, line = Mathf.Max(2, u * .03f);
            switch (face)
            {
                case 5: MemoryIcon(root, "Heart", Color.white, c, c + u * .02f, u * .5f, u * .47f, true); break;
                case 6: MemoryIcon(root, "Cat", Color.white, c, c, u * .58f, u * .56f, false); break;
                case 7: MemoryIcon(root, "StarCollect", new Color32(255, 200, 58, 255), c, c, u * .52f, u * .5f, true); break;
                case 8: MemoryIcon(root, "Scacchi_Re", Color.white, c, c, u * .42f, u * .53f, false); break;
                case 9: MemoryIcon(root, "Flag", Color.white, c, c, u * .46f, u * .5f, false); break;
                case 10: MemoryIcon(root, "Hint", new Color32(255, 228, 92, 255), c, c, u * .52f, u * .53f, true); break;
                case 11:
                {
                    // Die: white rounded square with five pips.
                    var edge = Panel(root, Color.black); edge.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(edge, c - u * .3f - line, c - u * .3f - line, u * .6f + line * 2, u * .6f + line * 2); ReviewPlate(edge, Color.black, u * .1f);
                    var die = Panel(root, Color.white); die.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(die, c - u * .3f, c - u * .3f, u * .6f, u * .6f); ReviewPlate(die, Color.white, u * .08f);
                    float o = u * .15f, d = u * .11f;
                    MemoryDot(root, Color.black, c, c, d, 0);
                    MemoryDot(root, Color.black, c - o, c - o, d, 0); MemoryDot(root, Color.black, c + o, c + o, d, 0);
                    MemoryDot(root, Color.black, c + o, c - o, d, 0); MemoryDot(root, Color.black, c - o, c + o, d, 0);
                    break;
                }
                case 12:
                {
                    // Ladybug: black head, red shell with a centre line and spots.
                    MemoryDot(root, Color.black, c, c - u * .2f, u * .22f, 0);
                    MemoryDot(root, new Color32(232, 52, 52, 255), c, c + u * .04f, u * .46f, line);
                    var seam = Panel(root, Color.black); seam.GetComponent<Image>().raycastTarget = false;
                    Place(seam, c - line / 2, c - u * .19f, line, u * .46f);
                    float s = u * .09f;
                    MemoryDot(root, Color.black, c - u * .11f, c - u * .03f, s, 0); MemoryDot(root, Color.black, c + u * .11f, c - u * .03f, s, 0);
                    MemoryDot(root, Color.black, c - u * .13f, c + u * .13f, s, 0); MemoryDot(root, Color.black, c + u * .13f, c + u * .13f, s, 0);
                    break;
                }
                case 13:
                {
                    // Flower: six outlined petals round a yellow centre.
                    for (int p = 0; p < 6; p++)
                    {
                        float a = p * Mathf.PI / 3;
                        MemoryDot(root, new Color32(255, 140, 190, 255), c + Mathf.Cos(a) * u * .17f, c + Mathf.Sin(a) * u * .17f, u * .2f, line * .8f);
                    }
                    MemoryDot(root, new Color32(255, 200, 58, 255), c, c, u * .2f, line * .8f);
                    break;
                }
                default:
                {
                    // Ball: white disc, dark centre patch and ring of small patches.
                    MemoryDot(root, Color.white, c, c, u * .5f, line);
                    MemoryDot(root, Color.black, c, c, u * .15f, 0);
                    for (int p = 0; p < 5; p++)
                    {
                        float a = p * Mathf.PI * 2 / 5 - Mathf.PI / 2;
                        MemoryDot(root, Color.black, c + Mathf.Cos(a) * u * .17f, c + Mathf.Sin(a) * u * .17f, u * .08f, 0);
                    }
                    break;
                }
            }
            return root;
        }

        private static void MemoryIcon(RectTransform parent, string name, Color tint, float cx, float cy, float w, float h, bool outline)
        {
            var sprite = Art.ReferenceIcon(name);
            if (sprite == null) { MemoryDot(parent, tint, cx, cy, Mathf.Min(w, h) * .8f, Mathf.Max(2, w * .06f)); return; }
            if (outline) MemoryImage(parent, sprite, Color.black, cx, cy, w * 1.14f, h * 1.14f);
            MemoryImage(parent, sprite, tint, cx, cy, w, h);
        }

        private static void MemoryDot(RectTransform parent, Color tint, float cx, float cy, float d, float outline)
        {
            if (outline > 0) MemoryImage(parent, ReviewDisc(), Color.black, cx, cy, d + outline * 2, d + outline * 2);
            MemoryImage(parent, ReviewDisc(), tint, cx, cy, d, d);
        }

        private static Image MemoryImage(RectTransform parent, Sprite sprite, Color tint, float cx, float cy, float w, float h)
        {
            var image = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = sprite; image.color = tint; image.preserveAspect = true; image.raycastTarget = false;
            PlaceCentered(image.rectTransform, cx - w / 2, cy - h / 2, w, h);
            return image;
        }
    }
}
