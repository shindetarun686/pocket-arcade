using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Color Cards (102_CARDPARTY) reference screen, rebuilt from the APK prefab
    // 102_CARDPARTY (UIReview/apk-ui-analysis-20261126/102_CARDPARTY.md).
    // [D] = serialized prefab data, converted with 144 px per world unit (the
    // GameScaler shows 5 world units across the 720 px page) and 1.44 px per
    // HUD canvas unit: four seats (You bottom, three CPUs left/top/right,
    // hands at x +-2.7 u, y 3.24 / -3.41 u), the round table (turn-indicator
    // disc 503 px #A95A40 with a tab pointing at the player to move, current
    // colour field 488 px with dark suit tints, 7 px stroke #74341F), the
    // rotating direction arrows (#3D170A, 295 px radius), draw pile x -0.7 u,
    // discard pile x +0.7 u, card sizes (outline 36 x 50 card units, scale
    // 1.5 piles / 1.8 hand / 1.2 CPU hands), card colours, the playable
    // card stand-out (0.2 u), DRAW / Keep / Play / Last Card widgets, the
    // four-quarter colour picker, the Skip / Change / +1 / +4 flashes and
    // the timings (CPU pause 0.5-2.0 s, card flight 0.5 s, turn indicator
    // 0.3 s, colour field 0.6 / 0.1 s, colour picker 0.5 s, game over 3.0 s).
    // [I] = independently designed where no runtime capture exists: hand fan,
    // count pills, bubbles, drag-to-play, flight paths, result routing to the
    // shared versus result screen. No original code is used.
    public sealed partial class PocketArcadeApp
    {
        private ColorCardsRefGame _colorCardsRef;
        private Func<Func<ColorCardsRefGame, bool>, bool> _ccUserAct;
        private const string ColorCardsRefId = "102_CARDPARTY";
        private const float CcUnit = 144f, CcHud = 1.44f;

        // CardPartyCardSettings._suits (Red, Yellow, Green, Blue) and the
        // CardPartySuitColorField._suitColors table tints.
        private static readonly Color[] CcSuitColor = { new Color32(240, 68, 108, 255), new Color32(255, 181, 32, 255), new Color32(39, 181, 115, 255), new Color32(47, 123, 232, 255) };
        private static readonly Color[] CcFieldColor = { new Color32(163, 42, 85, 255), new Color32(168, 106, 20, 255), new Color32(23, 113, 76, 255), new Color32(40, 80, 168, 255) };
        private static readonly Color CcFieldDefault = Grape.C(0x6E35AE);
        private static readonly Color CcPage = Grape.C(0x2E1658);        // GameInfo.gameColor
        private static readonly Color CcTurnDisc = Grape.C(0xFFD66B);
        private static readonly Color CcStroke = Grape.C(0x5A2C94);
        private static readonly Color CcArrow = Grape.C(0xFFD66B);
        private static readonly Color CcOutline = new Color32(12, 10, 10, 255);
        private static readonly Color CcBackBrown = Grape.C(0x4A2288);
        private static readonly Color CcBackText = Grape.C(0xFFD66B);
        private static readonly Color CcWildNeutral = new Color32(66, 73, 82, 255);
        private static readonly Color CcCover = new Color32(34, 34, 34, 163);
        private static readonly Color CcLastCardFx = new Color32(167, 54, 92, 255);
        private static readonly Color CcUserName = Grape.C(0xFFD66B);
        private static readonly Color CcCpuName = new Color32(48, 25, 25, 255);
        // CardPartySelectColorWidget buttons (top / lip colours).
        private static readonly Color[] CcPickTop = { new Color32(255, 95, 87, 255), new Color32(255, 191, 47, 255), new Color32(118, 202, 62, 255), new Color32(15, 104, 183, 255) };
        private static readonly Color[] CcPickLip = { new Color32(229, 76, 68, 255), new Color32(255, 158, 47, 255), new Color32(101, 178, 50, 255), new Color32(14, 89, 156, 255) };
        // HeartsProfiles.npcNames (referenced by CardPartyGameController._playerProfiles).
        private static readonly string[] CcNames = { "Rachel", "Albert", "Isaac", "Niels", "Ada", "Alan", "Marie", "Jane", "Rosa", "Alex", "Ava", "Liam", "Emma", "Noah", "Ella",
            "Jack", "Lucy", "Owen", "Grace", "Luke", "Maya", "Evan", "Ruby", "Eric", "Lily", "Sean", "Zoe", "Adam", "Mia", "Max", "Anna", "Cole", "Nora", "Ryan", "Abby",
            "Finn", "Rose", "Leo", "Kate", "Kyle", "Lea", "Dean", "Jude", "Paul", "Gwen", "Iris", "Jess" };

        private static string ColorCardsRefKey(int tier) { return "colorcards.v2." + tier; }

        // Test hook: one deterministic legal user move (first playable card, red
        // for a wild, otherwise draw / play the drawn card). MotionInstant runs
        // the CPU turns synchronously, so this returns with the user to move again
        // (or the game over).
        private bool ColorCardsRefTestMove()
        {
            return _ccUserAct != null && _ccUserAct(g => g.UserAutoMove());
        }

        private sealed class CcViews
        {
            public RectTransform Page, Cards, Hud, Fx, TurnPivot, ArrowsCw, ArrowsCcw;
            public Image Field;
            public readonly Dictionary<int, RectTransform> UserCards = new Dictionary<int, RectTransform>();
            public float Cy;
        }

        private void ShowReferenceColorCards()
        {
            int session = ++_screenSession;
            const string id = ColorCardsRefId;
            // Original offline controller: Easy / Medium / Hard intervals only.
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, ColorCardsRefGame.Tiers - 1);
            string key = ColorCardsRefKey(tier);
            bool fresh = false;
            if (_colorCardsRef == null || _colorCardsRef.Tier != tier)
            {
                _colorCardsRef = null;
                try { _colorCardsRef = ColorCardsRefGame.FromSave(SaveStore.Load<ColorCardsRefSave>(key)); }
                catch (ArgumentException) { _colorCardsRef = null; }
            }
            if (_colorCardsRef == null || _colorCardsRef.IsOver)
            {
                int games = SaveStore.GetInt("colorcards.v2.games", 0) + 1; SaveStore.SetInt("colorcards.v2.games", games);
                _colorCardsRef = new ColorCardsRefGame(LevelSeed(id, games) + tier * 7919, tier); fresh = true;
            }
            var game = _colorCardsRef;
            game.Events.Clear();
            SaveStore.Write(key, game.Save());

            var names = new string[4]; names[0] = "You";
            {
                var pool = new List<string>(CcNames); var pick = new System.Random(game.NameSeed);
                for (int p = 1; p < 4; p++) { int k = pick.Next(pool.Count); names[p] = pool[k]; pool.RemoveAt(k); }
            }
            var random = new System.Random(unchecked(game.NameSeed * 31 + game.Turns));

            Action restart = () => { _colorCardsRef = null; SaveStore.Delete(key); ShowReferenceColorCards(); };
            Action home = () => BackToLobby(id);

            var page = ReviewPage(CcPage, "Reference.ColorCards");
            var v = new CcViews(); v.Page = page; v.Cy = ReviewHeight / 2 + 24;
            float cy = v.Cy;
            _back = home;
            ReviewCircle(page, "ColorCards.Back", "chevron0", null, 18, 111, 97, Color.white, ReviewPink, home);
            ReviewCircle(page, "ColorCards.Restart", "restart", null, 605, 112, 95, Color.white, ReviewPink,
                () => VersusConfirm("ColorCards", "Restart game?", "You will lose all your progress!", () => { restart(); AnalyticsRestart(id); }));
            ShellLevelHeader(page, StrengthNames[tier], "", false, (Color)new Color32(110, 52, 34, 255));

            CcBuildTable(v);
            v.Cards = CcLayer(page, "ColorCards.CardLayer");
            v.Hud = CcLayer(page, "ColorCards.HudLayer");
            v.Fx = CcLayer(page, "ColorCards.FxLayer");

            bool inputOpen = false, busy = false; int ticket = 0;
            RectTransform picker = null;
            Action pump = null, render = null;
            Action<Action> process = null;
            Action<int> tapCard = null;
            Action<RectTransform, int> shake = null;

            Func<string> state = () => "tier=" + tier + " state=" + game.State + " turn=" + game.Current + " dir=" + game.Direction
                + " top=" + ColorCardsRefGame.Label(game.Top) + " suit=" + game.CurrentSuit + " hands=" + game.Hands[0].Count + "/" + game.Hands[1].Count + "/" + game.Hands[2].Count + "/" + game.Hands[3].Count
                + " draw=" + game.DrawPile.Count + " vulnerable=" + game.Vulnerable + " winner=" + game.Winner;

            // ---- static positions [D] ----
            Func<int, Vector2> seatName = p => p == 0 ? new Vector2(360, cy + 2.0f * CcUnit) : p == 1 ? new Vector2(360 - 2.0f * CcUnit, cy)
                : p == 2 ? new Vector2(360, cy - 2.0f * CcUnit) : new Vector2(360 + 2.0f * CcUnit, cy);
            Vector2 drawAt = new Vector2(360 - .7f * CcUnit, cy), discardAt = new Vector2(360 + .7f * CcUnit, cy + .1f * CcUnit);
            float pileW = CcCardW(1.5f), pileH = CcCardH(1.5f), handW = CcCardW(1.8f), handH = CcCardH(1.8f), cpuW = CcCardW(1.2f), cpuH = CcCardH(1.2f);

            Func<int, int, int, Vector3> cpuSlot = (p, i, n) =>
            {
                float spacing = n <= 1 ? 0 : Mathf.Min(.3f * CcUnit, (p == 2 ? 540f : 600f) / (n - 1));
                float dx = (i - (n - 1) / 2f) * spacing;
                if (p == 1) return new Vector3(360 - 2.7f * CcUnit, cy + dx, -90);
                if (p == 2) return new Vector3(360 - dx, cy - 3.24f * CcUnit, 180);
                return new Vector3(360 + 2.7f * CcUnit, cy - dx, 90);
            };
            Func<int, int, bool, Vector3> userSlot = (i, n, raised) =>
            {
                float sp = n <= 1 ? 0 : Mathf.Min(handW * .5f, (704 - handW) / (n - 1));
                float mid = (n - 1) / 2f, off = i - mid;
                float fan = n <= 1 ? 0 : Mathf.Min(3f, 24f / n);
                return new Vector3(360 + off * sp, cy + 3.41f * CcUnit + off * off * fan * .5f - (raised ? .2f * CcUnit : 0), -off * fan);
            };

            // ---- rendering ----
            render = () =>
            {
                if (session != _screenSession) return;
                CcClear(v.Cards); CcClear(v.Hud); v.UserCards.Clear(); picker = null;
                // Turn indicator and current colour.
                CcTurnTo(session, v, game.IsOver ? game.Winner : game.Current, game.Direction, false);
                v.Field.color = game.CurrentSuit >= 0 && game.CurrentSuit < 4 ? CcFieldColor[game.CurrentSuit] : CcFieldDefault;
                v.ArrowsCw.gameObject.SetActive(game.Direction == 1); v.ArrowsCcw.gameObject.SetActive(game.Direction == -1);

                // Draw pile: three stacked backs 0.05 u apart (DrawPileCard 1-3).
                int stack = Mathf.Min(3, game.DrawPile.Count);
                for (int k = stack - 1; k >= 0; k--)
                {
                    var back = CcCardView(v.Cards, -1, false, pileW, pileH, "Card\nParty", k > 0);
                    CcPlace(back, drawAt.x, drawAt.y + k * .05f * CcUnit, 0);
                }
                var drawHit = ReviewButton(v.Cards, "ColorCards.DrawPile", "", new Color(1, 1, 1, 0), () => { if (inputOpen && game.UserTurn && game.State == ColorCardsState.DiscardOrDraw) { inputOpen = false; game.Draw(); process(pump); } },
                    drawAt.x - pileW / 2, drawAt.y - pileH / 2, pileW, pileH + 14);
                drawHit.transition = Selectable.Transition.None;

                // Discard pile: last four cards at the DiscardLocation offsets.
                float[] dox = { -.01f, -.16f, -.12f, 0 }, doy = { .01f, .05f, .08f, .08f };
                int shown = Mathf.Min(4, game.DiscardPile.Count);
                for (int k = 0; k < shown; k++)
                {
                    int card = game.DiscardPile[game.DiscardPile.Count - shown + k];
                    int slot = 4 - shown + k;
                    var face = CcCardView(v.Cards, card, true, pileW, pileH, null, false);
                    float rot = ((card * 37) % 17 - 8) * .9f;
                    CcPlace(face, discardAt.x + dox[slot] * CcUnit * .4f, discardAt.y - doy[slot] * CcUnit * .4f, k == shown - 1 ? rot * .4f : rot);
                    if (k == shown - 1 && ColorCardsRefGame.IsWild(card) && game.CurrentWild >= 0) CcTintWild(face, game.CurrentWild);
                }

                // CPU hands (face down) with the last-card pulse [D LastCardAnimation].
                for (int p = 1; p < 4; p++)
                {
                    int n = game.Hands[p].Count;
                    for (int i = 0; i < n; i++)
                    {
                        var slot = cpuSlot(p, i, n);
                        var back = CcCardView(v.Cards, -1, false, cpuW, cpuH, "Color\nCards", false);
                        CcPlace(back, slot.x, slot.y, slot.z);
                        if (n == 1) CcLastCardPulse(session, back, cpuW, cpuH);
                    }
                }

                // User hand: playable cards stand out by 0.2 u, the rest are covered.
                var hand = game.Hands[0]; int count = hand.Count;
                bool userMove = game.UserTurn && !busy;
                for (int i = 0; i < count; i++)
                {
                    int card = hand[i];
                    bool playable = userMove && game.IsPlayable(0, card);
                    bool covered = userMove && !playable;
                    var slot = userSlot(i, count, playable);
                    var face = CcCardView(v.Cards, card, true, handW, handH, null, false);
                    face.name = "ColorCards.Card." + i;
                    CcPlace(face, slot.x, slot.y, slot.z);
                    if (covered) { var cover = CcBox(face, CcCover, handW / 2, handH / 2, handW * .925f, handH * .948f, handW * .1f); cover.name = "Cover"; }
                    if (count == 1) CcLastCardPulse(session, face, handW, handH);
                    var hit = new GameObject("ColorCards.Hand." + i, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
                    hit.SetParent(face, false); Stretch(hit); hit.GetComponent<Image>().color = new Color(1, 1, 1, 0);
                    int at = card; var view = face;
                    hit.GetComponent<Button>().onClick.AddListener(() => tapCard(at));
                    // Drag a playable card onto the discard pile [I; tap also plays].
                    var drag = hit.gameObject.AddComponent<VersusPointerInput>(); drag.Space = page;
                    Vector2 grab = Vector2.zero; bool dragging = false; Vector2 home0 = view.anchoredPosition;
                    drag.Pressed = pos => { grab = pos; dragging = false; };
                    drag.Dragged = pos =>
                    {
                        if (!inputOpen || !game.IsPlayable(0, at) || view == null) return;
                        if (!dragging && (pos - grab).magnitude < 12) return;
                        dragging = true; view.SetAsLastSibling(); view.anchoredPosition = home0 + (pos - grab);
                    };
                    drag.Released = pos =>
                    {
                        if (!dragging || view == null) return;
                        dragging = false;
                        Vector2 p0 = new Vector2(view.anchoredPosition.x, -view.anchoredPosition.y);
                        bool onPile = (p0 - discardAt).magnitude < 170 || p0.y < cy + 2.2f * CcUnit;
                        if (onPile) tapCard(at); else view.anchoredPosition = home0;
                    };
                    v.UserCards[card] = view;
                }

                // Seats: names, CPU card counts [I], skip markers are effects.
                for (int p = 0; p < 4; p++)
                {
                    var at = seatName(p);
                    Color pillFill = p == 0 ? Grape.Reward : Grape.C(0x43287A);
                    var namePill = Panel(v.Hud, pillFill); namePill.name = "Grape.NamePill." + p; namePill.GetComponent<Image>().raycastTarget = false;
                    Place(namePill, at.x - 66, at.y - 23, 132, 46); ReviewPlate(namePill, pillFill, 23); GrapeGem(namePill, 23, 5);
                    var label = ReviewText(v.Hud, Loc.T(names[p]), at.x - 120, at.y - 26, 240, 52, 30, p == 0 ? Grape.C(0x4A2C00) : Color.white);
                    label.name = "ColorCards.Name." + p; label.alignment = TextAnchor.MiddleCenter;
                    label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = 34;
                    // Names share the rotating arrows' radius: a thin contrasting outline keeps
                    // them readable when a dark arrow passes behind (UI/UX contrast).
                    var outline = label.gameObject.AddComponent<Outline>();
                    outline.effectColor = p == 0 ? new Color32(61, 23, 10, 230) : new Color32(255, 226, 204, 235);
                    outline.effectDistance = new Vector2(2.2f, -2.2f);
                    if (p > 0)
                    {
                        var pill = CcBox(v.Hud, new Color32(74, 30, 18, 200), at.x, at.y + 38, 56, 30, 15); pill.name = "ColorCards.Count." + p;
                        var num = ReviewText(pill, game.Hands[p].Count.ToString(), 0, -1, 56, 30, 22, Color.white); num.alignment = TextAnchor.MiddleCenter;
                    }
                }

                if (!game.IsOver && game.UserTurn && !busy)
                {
                    if (game.State == ColorCardsState.DiscardOrDraw)
                    {
                        // Draw widget: white pill with the green DRAW button at canvas y -75.5.
                        var holder = CcPill(v.Hud, "ColorCards.DrawWidget", 360, cy + 75.5f * CcHud, 198, 64);
                        CcGreenButton(holder, "ColorCards.Draw", "DRAW", 99, 32, 176, 48, () => { if (inputOpen && game.State == ColorCardsState.DiscardOrDraw) { inputOpen = false; game.Draw(); process(pump); } });
                        if (!MotionInstant) UiMotion.Pop(holder, 0, .2f);
                    }
                    else if (game.State == ColorCardsState.DiscardOrKeep)
                    {
                        var holder = CcPill(v.Hud, "ColorCards.KeepOrPlay", 360, cy + 75.5f * CcHud, 272, 64);
                        CcGreenButton(holder, "ColorCards.Keep", "Keep", 136 - 63, 32, 118, 48, () => { if (inputOpen && game.State == ColorCardsState.DiscardOrKeep) { inputOpen = false; game.Keep(); process(pump); } });
                        CcGreenButton(holder, "ColorCards.Play", "Play", 136 + 63, 32, 118, 48, () => { if (inputOpen && game.State == ColorCardsState.DiscardOrKeep) { inputOpen = false; game.Discard(game.Pending); process(pump); } });
                        if (!MotionInstant) UiMotion.Pop(holder, 0, .2f);
                    }
                }

                // Last Card: declare when you hold one card, challenge a CPU that has
                // not declared [D event names; I button routing].
                if (!game.IsOver && game.Vulnerable >= 0)
                {
                    var lip = CcBox(v.Hud, new Color32(141, 85, 144, 255), 360, cy + 1.39f * CcUnit + 3, 190, 64, 32);
                    var face = CcBox(v.Hud, ShellPurpleButton, 360, cy + 1.39f * CcUnit, 190, 62, 31);
                    lip.name = "ColorCards.LastCardLip"; face.name = "ColorCards.LastCard";
                    var lastButton = face.gameObject.AddComponent<Button>();
                    face.GetComponent<Image>().raycastTarget = true;
                    lastButton.onClick.AddListener(() =>
                    {
                        if (busy || game.IsOver || game.Vulnerable < 0) return;
                        bool ok = game.Vulnerable == 0 ? game.DeclareLastCard(0) : game.ChallengeLastCard(0);
                        if (!ok) return;
                        Play(Sfx.Tap); ticket++; process(pump);
                    });
                    face.gameObject.AddComponent<PressScale>();
                    var text = ReviewText(face, Loc.T("Last Card"), 0, 0, 190, 60, 30, Color.white); text.alignment = TextAnchor.MiddleCenter;
                    if (!MotionInstant) UiMotion.Pulse(face, .1f);
                }

                // Colour picker after a wild (0.5 s delay [D]).
                if (!game.IsOver && game.UserTurn && !busy && (game.State == ColorCardsState.SelectWild || game.State == ColorCardsState.SelectWildInitialDiscard))
                {
                    picker = CcColourPicker(v.Hud, cy, s =>
                    {
                        if (!inputOpen) return;
                        inputOpen = false; game.SelectSuit(s); Play(Sfx.Good); process(pump);
                    });
                    if (!MotionInstant) { picker.localScale = Vector3.zero; UiMotion.Pop(picker, .5f, .25f); }
                }
                SaveStore.Write(key, game.Save());
                Debug.Log("ReferenceColorCards " + state());
            };

            shake = (rect, card) => { if (rect != null && !MotionInstant) UiMotion.Shake(rect); Play(Sfx.Bad); };

            tapCard = card =>
            {
                if (session != _screenSession || !inputOpen || busy || !game.UserTurn) return;
                RectTransform view; v.UserCards.TryGetValue(card, out view);
                if (!game.IsPlayable(0, card)) { shake(view, card); return; }
                inputOpen = false;
                game.Discard(card);
                process(pump);
            };

            _ccUserAct = act =>
            {
                if (session != _screenSession || !inputOpen || busy || !game.UserTurn) return false;
                inputOpen = false;
                if (!act(game)) { inputOpen = true; return false; }
                process(pump);
                return true;
            };

            // ---- event animation ----
            process = done =>
            {
                if (session != _screenSession) return;
                busy = true; inputOpen = false;
                var events = new List<ColorCardsEvent>(game.Events); game.Events.Clear();
                if (picker != null) { Destroy(picker.gameObject); picker = null; }
                foreach (Transform child in v.Hud) if (child.name.StartsWith("ColorCards.DrawWidget", StringComparison.Ordinal) || child.name.StartsWith("ColorCards.KeepOrPlay", StringComparison.Ordinal)) child.gameObject.SetActive(false);
                float t = 0; int liveSuit = -1; int lastDiscard = -1; bool penaltyNext = false;
                foreach (var ev in events)
                {
                    var e = ev; float at = t;
                    Debug.Log("ReferenceColorCards event " + e);
                    switch (e.Kind)
                    {
                        case ColorCardsEventKind.Discarded:
                        {
                            lastDiscard = e.Card;
                            Vector3 from;
                            RectTransform src;
                            if (e.Player == 0 && v.UserCards.TryGetValue(e.Card, out src) && src != null)
                            {
                                from = new Vector3(src.anchoredPosition.x, -src.anchoredPosition.y, src.localEulerAngles.z);
                                src.gameObject.SetActive(false);
                            }
                            else if (e.Player == 0) from = userSlot(0, 1, false);
                            else { int n = game.Hands[e.Player].Count + 1; from = cpuSlot(e.Player, n / 2, n); }
                            float fromScale = e.Player == 0 ? 1.8f : 1.2f;
                            CcFly(session, v, e.Card, true, from, new Vector3(discardAt.x, discardAt.y, 0), fromScale / 1.5f, at, .5f, 1, true);
                            ReversiDotsAfter(session, at + .45f, () => Play(Sfx.Place));
                            if (!ColorCardsRefGame.IsWild(e.Card))
                            {
                                liveSuit = ColorCardsRefGame.SuitOf(e.Card); int s = liveSuit;
                                CcFieldTo(session, v, CcFieldColor[s], at + .6f);
                            }
                            t += .55f;
                            break;
                        }
                        case ColorCardsEventKind.Drew:
                        {
                            int p = e.Player;
                            Vector3 to = p == 0 ? userSlot(game.Hands[0].Count - 1, game.Hands[0].Count, false) : cpuSlot(p, game.Hands[p].Count - 1, game.Hands[p].Count);
                            CcFly(session, v, e.Card, p == 0, new Vector3(drawAt.x, drawAt.y, 0), to, 1, at, .5f, p == 0 ? 1.2f : .8f, true);
                            ReversiDotsAfter(session, at, () => Play(Sfx.Flip));
                            t += .6f;
                            break;
                        }
                        case ColorCardsEventKind.DrewX:
                        {
                            int p = e.Player, n = e.Cards == null ? 0 : e.Cards.Length;
                            bool four = n >= 4 || (lastDiscard >= 0 && ColorCardsRefGame.RankOf(lastDiscard) == ColorCardsRefGame.DrawFour);
                            int suit = liveSuit >= 0 ? liveSuit : game.CurrentSuit;
                            if (!penaltyNext) CcFlash(session, v, four ? "take4" : "take1", suit >= 0 ? CcSuitColor[suit] : CcWildNeutral, at);
                            penaltyNext = false;
                            for (int k = 0; k < n; k++)
                            {
                                int total = game.Hands[p].Count, slotIndex = total - n + k;
                                Vector3 to = p == 0 ? userSlot(slotIndex, total, false) : cpuSlot(p, slotIndex, total);
                                CcFly(session, v, e.Cards[k], p == 0, new Vector3(drawAt.x, drawAt.y, 0), to, 1, at + .75f + k * .05f, .5f, p == 0 ? 1.2f : .8f, true);
                            }
                            ReversiDotsAfter(session, at + .75f, () => Play(Sfx.Flip));
                            t += .75f + n * .05f + .55f;
                            break;
                        }
                        case ColorCardsEventKind.Skipped:
                        {
                            int suit = liveSuit >= 0 ? liveSuit : game.CurrentSuit;
                            Color tint = suit >= 0 ? CcSuitColor[suit] : CcWildNeutral;
                            bool skipCard = lastDiscard >= 0 && ColorCardsRefGame.RankOf(lastDiscard) == ColorCardsRefGame.Skip;
                            if (skipCard) CcFlash(session, v, "skip", tint, at);
                            CcSkipMarker(session, v, seatName(e.Player), tint, skipCard ? at + .35f : at);
                            t += skipCard ? .9f : .45f;
                            break;
                        }
                        case ColorCardsEventKind.Reversed:
                        {
                            int suit = liveSuit >= 0 ? liveSuit : game.CurrentSuit;
                            CcFlash(session, v, "change", suit >= 0 ? CcSuitColor[suit] : CcWildNeutral, at);
                            int dir = e.Count;
                            ReversiDotsAfter(session, at + .5f, () => { if (v.ArrowsCw != null) { v.ArrowsCw.gameObject.SetActive(dir == 1); v.ArrowsCcw.gameObject.SetActive(dir == -1); } });
                            t += .9f;
                            break;
                        }
                        case ColorCardsEventKind.SelectedSuit:
                        {
                            liveSuit = e.Suit; int s = e.Suit;
                            CcFieldTo(session, v, CcFieldColor[s], at + .1f);
                            CcStarBurst(session, v, discardAt, CcSuitColor[s], at + .25f);
                            ReversiDotsAfter(session, at + .25f, () => CcTintTopDiscard(v, s));
                            t += .7f;
                            break;
                        }
                        case ColorCardsEventKind.DeclaredLastCard:
                            CcBubble(session, v, seatName(e.Player), Loc.T("Last Card"), ShellPurpleButton, at);
                            t += .7f;
                            break;
                        case ColorCardsEventKind.LostLastCardChallenge:
                            CcBubble(session, v, seatName(e.Other), Loc.T("Challenge"), CcLastCardFx, at);
                            penaltyNext = true;
                            t += .35f;
                            break;
                        case ColorCardsEventKind.DiscardsReclaimed:
                            for (int k = 0; k < 3; k++) CcFly(session, v, -1, false, new Vector3(discardAt.x, discardAt.y, 0), new Vector3(drawAt.x, drawAt.y, 0), 1, at + k * .05f, .4f);
                            t += .55f;
                            break;
                        case ColorCardsEventKind.TurnStarted:
                        {
                            int p = e.Player, dir = game.Direction;
                            ReversiDotsAfter(session, at, () => CcTurnTo(session, v, p, dir, true));
                            t += .3f;
                            break;
                        }
                        case ColorCardsEventKind.Kept:
                            t += .15f;
                            break;
                        case ColorCardsEventKind.WonGame:
                            CcWinFx(session, v, seatName(e.Player), at + .5f);
                            t += .5f;
                            break;
                    }
                }
                ReversiDotsAfter(session, MotionInstant ? 0 : t, () =>
                {
                    if (session != _screenSession) return;
                    busy = false; done();
                });
            };

            pump = () =>
            {
                if (session != _screenSession) return;
                int my = ++ticket;
                if (v.Fx != null)
                    for (int i = v.Fx.childCount - 1; i >= 0; i--) if (v.Fx.GetChild(i).name == "ColorCards.Dealt") Destroy(v.Fx.GetChild(i).gameObject);
                render();
                if (game.IsOver)
                {
                    inputOpen = false;
                    if (game.Winner == 0) AnalyticsWin(id); else AnalyticsLoss(id);
                    ReversiDotsAfter(session, MotionInstant ? 0 : 3.0f, () =>
                    {
                        if (session != _screenSession) return;
                        Debug.Log("ReferenceColorCards end winner=" + game.Winner + " " + state());
                        VersusRoundEnd("ColorCards", game.Winner == 0 ? 1 : 2, true, () => { restart(); AnalyticsNextLevel(id); }, home);
                    });
                    return;
                }
                if (game.UserTurn) { inputOpen = true; return; }
                inputOpen = false;
                float wait = MotionInstant ? 0 : Mathf.Lerp(.5f, 2f, (float)random.NextDouble());
                ReversiDotsAfter(session, wait, () =>
                {
                    if (session != _screenSession || my != ticket || busy || game.IsOver || game.UserTurn) return;
                    int cpu = game.Current;
                    if (game.Vulnerable == 0 && game.CpuShouldChallenge(cpu)) game.ChallengeLastCard(cpu);
                    game.CpuStep();
                    if (game.Vulnerable == cpu && game.CpuShouldDeclare(cpu)) game.DeclareLastCard(cpu);
                    process(pump);
                });
            };

            Debug.Log("ReferenceColorCards enter fresh=" + fresh + " " + state());
            if (fresh && !MotionInstant)
            {
                // Deal 8 cards each from the draw pile, 0.021 s apart [D].
                render();
                CcClear(v.Cards);
                var backs = new List<Vector3>();
                for (int round = 0; round < ColorCardsRefGame.InitialCards; round++)
                    for (int k = 1; k <= 4; k++)
                    {
                        int p = (game.Dealer + k) % 4;
                        backs.Add(p == 0 ? userSlot(round, ColorCardsRefGame.InitialCards, false) : cpuSlot(p, round, ColorCardsRefGame.InitialCards));
                    }
                // CardPartyCardAnimator.moveDuration 0.5 s [D]. Landed deal cards stay
                // until the hands are drawn (they used to vanish on landing, leaving
                // the seats empty for up to 0.7 s).
                for (int i = 0; i < backs.Count; i++) CcFly(session, v, -1, false, new Vector3(drawAt.x, drawAt.y, 0), backs[i], 1, i * .021f, .5f, backs[i].y > cy + 200 ? 1.2f : .8f, true);
                ReversiDotsAfter(session, backs.Count * .021f + .55f, () =>
                {
                    if (v.Fx != null)
                        for (int i = v.Fx.childCount - 1; i >= 0; i--) if (v.Fx.GetChild(i).name == "ColorCards.Dealt") Destroy(v.Fx.GetChild(i).gameObject);
                    pump();
                });
            }
            else pump();
        }

        // ---------------------------------------------------------------- views

        private static float CcCardW(float scale) { return 36f * .017f * scale * CcUnit; }
        private static float CcCardH(float scale) { return 50f * .017f * scale * CcUnit; }

        private static RectTransform CcLayer(RectTransform page, string name)
        {
            var layer = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, 0, 720, page.sizeDelta.y);
            return layer;
        }

        private static void CcClear(RectTransform layer)
        {
            for (int i = layer.childCount - 1; i >= 0; i--) { var c = layer.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }
        }

        // Centre placement in page coordinates (y down) with a z rotation in degrees.
        private static void CcPlace(RectTransform rect, float x, float y, float rotation)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, -y); rect.localRotation = Quaternion.Euler(0, 0, rotation);
        }

        // Rounded box centred at (cx, cy) in the parent's top-left space; radius < 0 = disc.
        private static RectTransform CcBox(Transform parent, Color color, float cx, float cy, float w, float h, float radius)
        {
            var box = Panel(parent, color); box.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(box, cx - w / 2, cy - h / 2, w, h);
            if (radius < 0) box.GetComponent<Image>().sprite = ReviewDisc();
            else if (radius > 0) ReviewPlate(box, color, radius);
            return box;
        }

        private static Image CcIcon(Transform parent, string name, Color tint, float cx, float cy, float w, float h, float rotation)
        {
            var sprite = Art.ReferenceIcon(name);
            var img = new GameObject("Icon." + name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false); img.sprite = sprite; img.color = sprite == null ? new Color(0, 0, 0, 0) : tint; img.raycastTarget = false; img.preserveAspect = true;
            PlaceCentered(img.rectTransform, cx - w / 2, cy - h / 2, w, h);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, rotation);
            return img;
        }

        private Text CcCardText(Transform parent, string value, float cx, float cy, float w, float h, int size, Color tint, bool outline)
        {
            var label = ReviewText(parent, value, cx - w / 2, cy - h / 2, w, h, size, tint);
            label.alignment = TextAnchor.MiddleCenter; label.horizontalOverflow = HorizontalWrapMode.Overflow;
            PlaceCentered(label.rectTransform, cx - w / 2, cy - h / 2, w, h);
            if (outline) { var o = label.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .55f); o.effectDistance = new Vector2(2, -2); }
            return label;
        }

        // One Color Cards card (prefab CardPartyCard): dark outline (36 x 50),
        // white front (0.925 x 0.948), suit body (0.870 x 0.912), white centre
        // plate (0.687 x 0.453) with the rank in the suit colour and white
        // corner ranks; Skip = no-entry sign, Reverse = ChangeDirection icon,
        // Wild / +4 = WildCard body with four Circle3b quarters / "+4".
        private RectTransform CcCardView(Transform parent, int card, bool faceUp, float w, float h, string backText, bool shadowed)
        {
            var root = Panel(parent, CcOutline); root.name = card >= 0 && faceUp ? "ColorCards.Face." + ColorCardsRefGame.Label(card) : "ColorCards.Back";
            root.sizeDelta = new Vector2(w, h); ReviewPlate(root, CcOutline, w * .142f); root.GetComponent<Image>().raycastTarget = false;
            float cx = w / 2, cy = h / 2;
            var white = CcBox(root, Color.white, cx, cy, w * .925f, h * .948f, w * .106f); white.name = "Front";
            if (!faceUp || card < 0)
            {
                if (shadowed) white.GetComponent<Image>().color = CcBackBrown;
                var decal = CcBox(root, CcBackBrown, cx, cy, w * .867f, h * .906f, w * .1f); decal.name = "Decal";
                GrapeGloss(decal, w * .1f);
                var line = GrapeImage(decal, "Grape.Trim", GrapeRing, Grape.C(0xFFD66B)); line.type = Image.Type.Sliced;
                line.pixelsPerUnitMultiplier = 40f / Mathf.Max(1, w * .1f); Stretch(line.rectTransform);
                var text = CcCardText(root, Loc.T(backText ?? "Color\nCards"), cx, cy, w, h * .5f, Mathf.RoundToInt(h * .14f), CcBackText, false);
                text.lineSpacing = .8f;
                return root;
            }
            int suit = ColorCardsRefGame.SuitOf(card), rank = ColorCardsRefGame.RankOf(card);
            bool wild = suit == ColorCardsRefGame.WildSuit;
            Color tint = wild ? CcWildNeutral : CcSuitColor[suit];
            if (wild)
            {
                var body = CcIcon(root, "ColorCards/WildCard", Color.white, cx, cy, w * .87f, h * .912f, 0); body.preserveAspect = false; body.name = "WildBody";
                if (body.sprite == null) { body.color = CcWildNeutral; }
            }
            else { var body = CcBox(root, tint, cx, cy, w * .87f, h * .912f, w * .097f); body.name = "Body"; GrapeGloss(body, w * .097f); }
            var halo = CcBox(root, new Color(1, 1, 1, .28f), cx, cy, w * .78f, h * .53f, w * .3f); halo.name = "Halo";
            var plate = CcBox(root, Color.white, cx, cy, w * .687f, h * .453f, w * .26f); plate.name = "Plate";
            string corner = rank <= 9 ? rank.ToString() : rank == ColorCardsRefGame.DrawTwo ? "+1" : rank == ColorCardsRefGame.DrawFour ? "+4" : null;
            float hx = w * .246f, hy = h * .336f;
            if (rank <= 9 || rank == ColorCardsRefGame.DrawTwo || rank == ColorCardsRefGame.DrawFour)
            {
                CcCardText(root, corner, cx, cy, w * .8f, h * .4f, Mathf.RoundToInt(h * (corner.Length > 1 ? .3f : .38f)), tint, false);
                CcCardText(root, corner, cx - hx, cy - hy, w * .4f, h * .2f, Mathf.RoundToInt(h * .17f), Color.white, true);
                CcCardText(root, corner, cx + hx, cy + hy, w * .4f, h * .2f, Mathf.RoundToInt(h * .17f), Color.white, true);
            }
            else if (rank == ColorCardsRefGame.Skip)
            {
                CcSkipSign(root, tint, cx, cy, w * .5f);
                CcSkipSign(root, Color.white, cx - hx * 1.1f, cy - hy * .98f, w * .2f);
                CcSkipSign(root, Color.white, cx + hx * 1.1f, cy + hy * .98f, w * .2f);
            }
            else if (rank == ColorCardsRefGame.Reverse)
            {
                CcIcon(root, "ColorCards/ChangeDirection", tint, cx, cy, w * .39f, h * .41f, 45);
                CcIcon(root, "ColorCards/ChangeDirection", Color.white, cx - hx, cy - hy, w * .22f, h * .23f, 45);
                CcIcon(root, "ColorCards/ChangeDirection", Color.white, cx + hx, cy + hy, w * .22f, h * .23f, 45);
            }
            else if (rank == ColorCardsRefGame.Wild)
            {
                // Four Circle3b quarters (yellow BL, blue TL, green TR, red BR).
                float q = w * .244f, ox = w * .13f, oy = h * .093f;
                CcIcon(root, "Circle3b", CcSuitColor[3], cx - ox, cy - oy, q, q, 0);
                CcIcon(root, "Circle3b", CcSuitColor[2], cx + ox, cy - oy, q, q, -90);
                CcIcon(root, "Circle3b", CcSuitColor[0], cx + ox, cy + oy, q, q, 180);
                CcIcon(root, "Circle3b", CcSuitColor[1], cx - ox, cy + oy, q, q, 90);
            }
            return root;
        }

        private static void CcSkipSign(Transform parent, Color tint, float cx, float cy, float d)
        {
            CcBox(parent, tint, cx, cy, d, d, -1);
            CcBox(parent, Color.white, cx, cy, d * .64f, d * .64f, -1);
            var bar = CcBox(parent, tint, cx, cy, d * .84f, d * .24f, 0); bar.localRotation = Quaternion.Euler(0, 0, -45);
        }

        // AnimateWildSelection: the played wild takes the chosen colour.
        private static void CcTintWild(RectTransform face, int suit)
        {
            var body = face.Find("WildBody");
            if (body == null) return;
            var img = body.GetComponent<Image>(); img.sprite = null; img.color = CcSuitColor[suit];
            ReviewPlate(img.rectTransform, CcSuitColor[suit], face.sizeDelta.x * .097f);
        }

        // The wild on top of the discard pile (or still landing) takes the colour.
        private static void CcTintTopDiscard(CcViews v, int suit)
        {
            foreach (var layer in new[] { v.Fx, v.Cards })
            {
                if (layer == null) continue;
                for (int i = layer.childCount - 1; i >= 0; i--)
                {
                    var child = layer.GetChild(i) as RectTransform;
                    if (child != null && (child.name == "ColorCards.Landed" || child.name.StartsWith("ColorCards.Face.W", StringComparison.Ordinal))) { CcTintWild(child, suit); return; }
                }
            }
        }

        private void CcBuildTable(CcViews v)
        {
            float cy = v.Cy;
            var table = CcLayer(v.Page, "ColorCards.Table");
            // Turn indicator: disc 0.3411 x Cerchio_1024 (503 px) plus the tab at
            // 5.226 local units (257 px) sized 196 x 147 px.
            v.TurnPivot = new GameObject("ColorCards.TurnIndicator", typeof(RectTransform)).GetComponent<RectTransform>();
            v.TurnPivot.SetParent(table, false); PlaceCentered(v.TurnPivot, 360, cy, 0, 0);
            var tab = Panel(v.TurnPivot, CcTurnDisc); tab.name = "ColorCards.TurnTab"; tab.GetComponent<Image>().raycastTarget = false;
            tab.anchorMin = tab.anchorMax = new Vector2(.5f, .5f); tab.pivot = new Vector2(.5f, .5f); tab.anchoredPosition = new Vector2(0, 257); tab.sizeDelta = new Vector2(196, 147);
            ReviewPlate(tab, CcTurnDisc, 25);
            GrapeGlow(table, 360 - 360, cy - 360, 720, 720, Grape.C(0xC27CFF, 120));   // light around the table
            CcBox(table, CcTurnDisc, 360, cy, 503, 503, -1).name = "ColorCards.TurnDisc";
            var field = CcBox(table, CcFieldDefault, 360, cy, 488, 488, -1); field.name = "ColorCards.SuitField";
            v.Field = field.GetComponent<Image>();
            // Stroke: Cerchio 0.3311 masked by 0.3208 -> a 7.5 px ring round the field.
            var stroke = CcBox(table, CcStroke, 360, cy, 488, 488, -1); stroke.name = "ColorCards.Stroke";
            stroke.SetSiblingIndex(field.GetSiblingIndex());
            field.sizeDelta = new Vector2(473, 473);
            var shineIn = GrapeImage(field, "Grape.FieldLight", Art.Glow, new Color(1, 1, 1, .35f)); Stretch(shineIn.rectTransform);
            // Direction arrows: four ArrowOnRing at (+-3, +-4) x 0.41 u, 70 x 54 px.
            v.ArrowsCw = CcArrows(table, cy, false); v.ArrowsCcw = CcArrows(table, cy, true);
            v.ArrowsCcw.gameObject.SetActive(false);
        }

        private RectTransform CcArrows(RectTransform table, float cy, bool ccw)
        {
            var group = new GameObject(ccw ? "ColorCards.ArrowsCCW" : "ColorCards.ArrowsCW", typeof(RectTransform)).GetComponent<RectTransform>();
            group.SetParent(table, false); PlaceCentered(group, 360, cy, 0, 0);
            group.localScale = new Vector3(ccw ? -1 : 1, 1, 1); group.localRotation = Quaternion.Euler(0, 0, ccw ? 6 : -6);
            float k = .36f * 1.14f * CcUnit;
            Vector2[] at = { new Vector2(-3, -4), new Vector2(3, 4), new Vector2(-4, 3), new Vector2(4, -3) };
            float[] rot = { 0, 180, -90, 90 };
            for (int i = 0; i < 4; i++)
            {
                var sprite = Art.ReferenceIcon("ColorCards/ArrowOnRing");
                var img = new GameObject("Arrow" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(group, false); img.sprite = sprite; img.color = sprite == null ? new Color(0, 0, 0, 0) : CcArrow; img.raycastTarget = false;
                var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(.5f, .5f);
                r.anchoredPosition = at[i] * k;
                r.sizeDelta = new Vector2(4.42f * .27f * .41f * CcUnit, 3.39f * .27f * .41f * CcUnit);
                r.localRotation = Quaternion.Euler(0, 0, rot[i]);
            }
            if (!MotionInstant) StartCoroutine(CcSpin(_screenSession, group, ccw ? 12f : -12f));
            return group;
        }

        private IEnumerator CcSpin(int session, RectTransform rect, float degreesPerSecond)
        {
            while (session == _screenSession && rect != null)
            {
                rect.localRotation = Quaternion.Euler(0, 0, rect.localEulerAngles.z + degreesPerSecond * Time.unscaledDeltaTime * (rect.localScale.x < 0 ? -1 : 1));
                yield return null;
            }
        }

        // Tab angle per seat (Unity z, counter-clockwise): top 0, left 90, you 180, right 270.
        private static float CcSeatAngle(int p) { return p == 0 ? 180 : p == 1 ? 90 : p == 2 ? 0 : 270; }

        private void CcTurnTo(int session, CcViews v, int player, int direction, bool animate)
        {
            if (v.TurnPivot == null || player < 0) return;
            float target = CcSeatAngle(player);
            if (!animate || MotionInstant) { v.TurnPivot.localRotation = Quaternion.Euler(0, 0, target); return; }
            float from = v.TurnPivot.localEulerAngles.z;
            // Clockwise play turns the tab clockwise (negative z).
            float delta = Mathf.DeltaAngle(from, target);
            if (direction == 1 && delta > 0) delta -= 360; else if (direction == -1 && delta < 0) delta += 360;
            var pivot = v.TurnPivot;
            // CardPartyPlayerTurnIndicator: _moveDuration 0.3 s, _moveCurve keys = ease-in-out quad [D]
            // (0.143 -> 0.041, 0.286 -> 0.163, 0.5 -> 0.5; was an ease-out).
            ReversiDotsTween(session, 0, .3f, t => { if (pivot != null) pivot.localRotation = Quaternion.Euler(0, 0, from + delta * (t < .5f ? 2 * t * t : 1 - 2 * (1 - t) * (1 - t))); }, null);
        }

        private void CcFieldTo(int session, CcViews v, Color target, float delay)
        {
            var field = v.Field; Color from = field.color;
            // CardPartySelectColorWidget._colorTweenDuration 0.5 s [D] (was 0.4).
            ReversiDotsTween(session, delay, .5f, t => { if (field != null) field.color = Color.Lerp(from, target, t); }, null);
        }

        // Card flight (CardPartyCardAnimator moveDuration 0.5 s) in the Fx layer.
        private void CcFly(int session, CcViews v, int card, bool faceUp, Vector3 from, Vector3 to, float startScale, float delay, float duration, float endScale = 1, bool keep = false)
        {
            if (MotionInstant) return;
            float w = CcCardW(1.5f), h = CcCardH(1.5f);
            ReversiDotsAfter(session, delay, () =>
            {
                if (v.Fx == null) return;
                var ghost = CcCardView(v.Fx, card, faceUp && card >= 0, w, h, card < 0 || !faceUp ? "Color\nCards" : null, false);
                ghost.name = "ColorCards.Flying";
                CcPlace(ghost, from.x, from.y, from.z); ghost.localScale = Vector3.one * startScale;
                float dz = Mathf.DeltaAngle(from.z, to.z);
                ReversiDotsTween(session, 0, duration, t =>
                {
                    if (ghost == null) return;
                    float e = CardKitDealCurve.Evaluate(t);   // CardPartyCardAnimator.moveCurve keys [D]
                    ghost.anchoredPosition = new Vector2(Mathf.Lerp(from.x, to.x, e), -Mathf.Lerp(from.y, to.y, e));
                    ghost.localRotation = Quaternion.Euler(0, 0, from.z + dz * e);
                    ghost.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, e);
                }, () =>
                {
                    if (ghost == null) return;
                    bool toDiscard =Mathf.Abs(to.x - (360 + .7f * CcUnit)) < 1 && Mathf.Abs(to.y - (v.Cy + .1f * CcUnit)) < 1;
                    if (toDiscard && card >= 0 && ColorCardsRefGame.IsWild(card)) { ghost.name = "ColorCards.Landed"; Destroy(ghost.gameObject, 1.6f); }
                    // A landed card stays until the table is redrawn (pump), so it does not
                    // vanish and leave the old discard / a short hand on screen meanwhile.
                    else if (keep) ghost.name = "ColorCards.Dealt";
                    else Destroy(ghost.gameObject);
                });
            });
        }

        // HUD flashes (CardPartyFlash ShowTime 0.25 s): dark disc 263 px + sign.
        private void CcFlash(int session, CcViews v, string kind, Color tint, float delay)
        {
            if (MotionInstant) return;
            ReversiDotsAfter(session, delay, () =>
            {
                if (v.Fx == null) return;
                float cy = v.Cy, s = CcHud;
                var holder = new GameObject("ColorCards.Flash." + kind, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                holder.SetParent(v.Fx, false); PlaceCentered(holder, 360 - 118 * s, cy - 118 * s, 236 * s, 236 * s);
                float c = 118 * s;
                CcBox(holder, new Color(0, 0, 0, .54f), c, c, 182.8f * s, 182.8f * s, -1);
                if (kind == "skip")
                {
                    CcIcon(holder, "BordoCircle", Color.white, c, c, 167.4f * s, 167.4f * s, 0);
                    CcIcon(holder, "BordoCircle", tint, c, c, 157.4f * s, 157.4f * s, 0);
                    var bar = CcBox(holder, Color.white, c, c, 131.5f * s, 31.3f * s, 0); bar.localRotation = Quaternion.Euler(0, 0, -45);
                    var inner = CcBox(holder, tint, c, c, 131.5f * s, 22.4f * s, 0); inner.localRotation = Quaternion.Euler(0, 0, -45);
                    var text = CcCardText(holder, Loc.T("Skip"), c, c + 78 * s, 186 * s, 44 * s, 40, Color.white, true); text.name = "Skip";
                }
                else if (kind == "change")
                {
                    CcIcon(holder, "ColorCards/ChangeDirection", tint, c, c, 143.9f * s * .68f, 143.9f * s, 0);
                    CcIcon(holder, "ColorCards/ChangeDirectionStroke", Color.white, c, c, 143.9f * s * .69f, 143.9f * s, 0);
                }
                else
                {
                    bool four = kind == "take4";
                    Vector2[] spots = four ? new[] { new Vector2(-37, 10.6f), new Vector2(-19, 40.3f), new Vector2(19, 40.3f), new Vector2(37, 11.6f) } : new[] { new Vector2(-4.4f, 34.8f) };
                    float[] rots = four ? new[] { 60f, 25f, -25f, -60f } : new[] { 0f };
                    for (int i = 0; i < spots.Length; i++)
                    {
                        float x = c + spots[i].x * s, y = c - spots[i].y * s;
                        CcIcon(holder, "ColorCards/ArrowOnRingStroke", Color.white, x, y, 67.9f * s, 52.9f * s, rots[i]);
                        var arrow = CcIcon(holder, "ColorCards/ArrowOnRing", tint, x, y, 64.3f * s, 49.3f * s, rots[i]);
                        if (!MotionInstant) UiMotion.Pop(arrow, .05f * i, .2f);
                    }
                    CcCardText(holder, four ? "+4" : "+1", c - 7.3f * s, c + 2.1f * s, 114 * s, 107 * s, 96, Color.white, true);
                }
                var group = holder.GetComponent<CanvasGroup>(); group.alpha = 0;
                holder.localScale = Vector3.one * .7f;
                ReversiDotsTween(session, 0, .25f, t => { if (holder != null) { group.alpha = t; holder.localScale = Vector3.one * Mathf.Lerp(.7f, 1, 1 - (1 - t) * (1 - t)); } }, null);
                ReversiDotsTween(session, .7f, .25f, t => { if (holder != null) group.alpha = 1 - t; }, () => { if (holder != null) Destroy(holder.gameObject); });
            });
        }

        // CardPartyPlayerFrame skip flash: a no-entry sign over the skipped seat.
        private void CcSkipMarker(int session, CcViews v, Vector2 at, Color tint, float delay)
        {
            if (MotionInstant) return;
            ReversiDotsAfter(session, delay, () =>
            {
                if (v.Fx == null) return;
                var holder = new GameObject("ColorCards.SkipMarker", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                holder.SetParent(v.Fx, false); PlaceCentered(holder, at.x - 60, at.y - 60, 120, 120);
                CcBox(holder, new Color(0, 0, 0, .54f), 60, 60, 120, 120, -1);
                CcSkipSign(holder, tint, 60, 60, 92);
                UiMotion.Pop(holder, 0, .22f);
                var group = holder.GetComponent<CanvasGroup>();
                ReversiDotsTween(session, .8f, .3f, t => { if (holder != null) group.alpha = 1 - t; }, () => { if (holder != null) Destroy(holder.gameObject); });
            });
        }

        private void CcBubble(int session, CcViews v, Vector2 at, string text, Color fill, float delay)
        {
            if (MotionInstant) return;
            ReversiDotsAfter(session, delay, () =>
            {
                if (v.Fx == null) return;
                float y = at.y - 70; float x = Mathf.Clamp(at.x, 120, 600);
                var bubble = CcBox(v.Fx, fill, x, y, 220, 58, 29); bubble.name = "ColorCards.Bubble";
                var group = UiMotion.Ensure<CanvasGroup>(bubble.gameObject);
                var label = ReviewText(bubble, text, 0, 0, 220, 56, 30, Color.white); label.alignment = TextAnchor.MiddleCenter;
                UiMotion.Pop(bubble, 0, .22f);
                ReversiDotsTween(session, 1.0f, .3f, t => { if (bubble != null) group.alpha = 1 - t; }, () => { if (bubble != null) Destroy(bubble.gameObject); });
            });
        }

        private void CcStarBurst(int session, CcViews v, Vector2 at, Color tint, float delay)
        {
            if (MotionInstant) return;
            ReversiDotsAfter(session, delay, () =>
            {
                if (v.Fx == null) return;
                // CardPartyCard.SelectColorFx = ChangeColorEffect [D] (world unit = CcUnit):
                // a white Star2 flash 0.71 units (size 0.29 -> 1, life 0.4 s, opaque to
                // 47 %); Rings: soft glows 4 units (x 0.82 -> 0.94) at 0, 0.3 and 0.6 s,
                // life 1 s, alpha 0 -> 1 (48 %) -> 0; Stars: 8 still Star2 sparkles on a
                // 0.61-unit ring, size 0 -> 0.26 (46 %) -> 0 (68 %), life 0.3-2.35 s.
                // (Replaces a designed burst of rising suit-coloured stars.)
                var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
                var sparkle = Art.ReferenceIcon("Star2");
                var flash = CardKitFxSprite(v.Fx, sparkle, Color.white, at.x, at.y, .71f * CcUnit);
                flash.name = "ColorCards.ChangeFlash"; flash.transform.localRotation = Quaternion.Euler(0, 0, (float)random.NextDouble() * 360);
                flash.Life = .4f; flash.AlphaIn = 0; flash.AlphaHold = .47f; flash.AlphaOut = 1;
                flash.Size = new AnimationCurve(new Keyframe(0, .292f, 2, 2), new Keyframe(1, 1, 0, 0));
                if (Art.Glow != null)
                    for (int r = 0; r < 3; r++)
                    {
                        var ring = CardKitFxSprite(v.Fx, Art.Glow, Color.white, at.x, at.y, 4 * CcUnit);
                        ring.name = "ColorCards.ChangeGlow"; ring.Delay = r * .3f; ring.Life = 1; ring.StartAlpha = .8f;
                        ring.AlphaIn = .48f; ring.AlphaHold = .48f; ring.AlphaOut = 1;
                        ring.Size = new AnimationCurve(new Keyframe(0, .815f, .23f, .23f), new Keyframe(1, .935f, .01f, .01f));
                        ring.transform.SetAsFirstSibling();
                    }
                for (int i = 0; i < 8; i++)
                {
                    float a = (float)random.NextDouble() * Mathf.PI * 2;
                    var star = CardKitFxSprite(v.Fx, sparkle, Color.white, at.x + Mathf.Cos(a) * .61f * CcUnit, at.y + Mathf.Sin(a) * .61f * CcUnit, 1.03f * CcUnit);
                    star.name = "ColorCards.ChangeStar"; star.Life = .3f + (float)random.NextDouble() * 2.05f;
                    star.Size = new AnimationCurve(new Keyframe(0, 0, 1.14f, 1.14f), new Keyframe(.461f, .256f, .05f, .05f), new Keyframe(.681f, 0, .03f, .03f));
                    star.AlphaIn = .44f; star.AlphaHold = .44f; star.AlphaOut = 1;
                }
            });
        }

        private void CcWinFx(int session, CcViews v, Vector2 at, float delay)
        {
            if (MotionInstant) return;
            ReversiDotsAfter(session, delay, () =>
            {
                if (v.Fx == null) return;
                // HUD WinEffect [D]: Explosion = #FFBB00 glow 1.52 units growing 0 -> 1
                // (slope 2), alpha in by 8 %, out from 63 %, life 0.74 s; the root
                // turns once per second (Rotazione velocita 1) carrying SparkleEffect
                // at (-1.1, 1.31) = 1.71 units out, which drops gold Star2 sparkles
                // (#FFB900..#FFFF64, 0.2-0.4 units, size 0 -> 0.96 (42 %) -> 0, life
                // 0.5-1 s) every 1/3.41 unit travelled. (Replaces a designed burst.)
                if (Art.Glow != null)
                {
                    var glow = CardKitFxSprite(v.Fx, Art.Glow, new Color32(255, 187, 0, 255), at.x, at.y, 1.52f * CcUnit);
                    glow.name = "ColorCards.WinGlow"; glow.Life = .74f; glow.AlphaIn = .08f; glow.AlphaHold = .63f; glow.AlphaOut = 1;
                    glow.Size = new AnimationCurve(new Keyframe(0, 0, 2, 2), new Keyframe(1, 1, 0, 0));
                }
                StartCoroutine(CcWinOrbit(session, v.Fx, at));
                Play(Sfx.Pop);
            });
        }

        private System.Collections.IEnumerator CcWinOrbit(int session, RectTransform layer, Vector2 at)
        {
            var sparkle = Art.ReferenceIcon("Star2"); var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            float radius = 1.71f * CcUnit, start = Mathf.Atan2(1.314f, -1.099f), time = 0, travelled = 0, every = CcUnit / 3.41f;
            Vector2 last = at + new Vector2(Mathf.Cos(start), -Mathf.Sin(start)) * radius;
            while (time < 2.6f)
            {
                if (session != _screenSession || layer == null) yield break;
                float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f); time += dt;
                float a = start - time * Mathf.PI * 2;   // clockwise turn, one per second
                var now = at + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * radius;
                travelled += (now - last).magnitude;
                while (travelled >= every)
                {
                    travelled -= every; float k = 1 - travelled / Mathf.Max(1, (now - last).magnitude);
                    var p = Vector2.Lerp(last, now, Mathf.Clamp01(k));
                    var tint = Color.Lerp(new Color32(255, 185, 0, 255), new Color32(255, 255, 100, 255), (float)random.NextDouble());
                    var s = CardKitFxSprite(layer, sparkle, tint, p.x, p.y, (.2f + (float)random.NextDouble() * .2f) * CcUnit);
                    s.name = "ColorCards.WinSparkle"; s.Life = .5f + (float)random.NextDouble() * .5f;
                    s.transform.localRotation = Quaternion.Euler(0, 0, ((float)random.NextDouble() - .5f) * 90);
                    s.Size = new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(.417f, .961f, -.65f, -.65f), new Keyframe(1, 0, .03f, .03f));
                }
                last = now;
                yield return null;
            }
        }

        // LastCardAnimation: pulsing #A7365C outline (Scala 1.1 x 1.07, 1.6 Hz).
        private void CcLastCardPulse(int session, RectTransform card, float w, float h)
        {
            var ring = CcBox(card, CcLastCardFx, w / 2, h / 2, w * 1.08f, h * 1.06f, w * .16f); ring.name = "ColorCards.LastCardFx"; ring.SetAsFirstSibling();
            var outline = card.GetComponent<Image>(); if (outline != null) outline.raycastTarget = false;
            if (MotionInstant) return;
            StartCoroutine(CcPulse(session, ring));
        }

        private IEnumerator CcPulse(int session, RectTransform ring)
        {
            float time = 0;
            while (session == _screenSession && ring != null)
            {
                time += Time.unscaledDeltaTime * 1.6f;
                float k = Mathf.Sin((time % 1f) * Mathf.PI);
                ring.localScale = new Vector3(1 + .1f * k, 1 + .07f * k, 1);
                yield return null;
            }
        }

        private RectTransform CcPill(RectTransform parent, string name, float cx, float cy, float w, float h)
        {
            var shadow = CcBox(parent, new Color(0, 0, 0, .55f), cx, cy + 3, w + 10, h + 10, (h + 10) / 2); shadow.name = name + ".Shadow";
            var pill = CcBox(parent, Color.white, cx, cy, w, h, h / 2); pill.name = name;
            return pill;
        }

        private void CcGreenButton(RectTransform parent, string name, string text, float cx, float cy, float w, float h, Action action)
        {
            CcBox(parent, new Color32(49, 176, 66, 255), cx, cy + 1.5f, w, h, h / 2).name = name + ".Lip";
            var button = ReviewButton(parent, name, "", new Color32(49, 183, 67, 255), action, cx - w / 2, cy - h / 2 - 1.5f, w, h - 3);
            ReviewPlate(button.GetComponent<RectTransform>(), new Color32(49, 183, 67, 255), (h - 3) / 2);
            var label = ReviewText(button.transform, Loc.T(text), 0, 0, w, h - 3, 28, Color.white); label.alignment = TextAnchor.MiddleCenter;
        }

        // CardPartySelectColorWidget: white disc 222 + four Circle3b quarters
        // 111 (lip 6 units) around a "?" (#424952). Suit order Red, Yellow, Green, Blue.
        private RectTransform CcColourPicker(RectTransform parent, float cy, Action<int> pick)
        {
            float s = CcHud;
            var holder = new GameObject("ColorCards.SelectColor", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); PlaceCentered(holder, 360 - 111 * s, cy - 111 * s, 222 * s, 222 * s);
            float c = 111 * s;
            var blocker = Panel(holder, new Color(0, 0, 0, 0)); blocker.name = "ColorCards.SelectColor.Block";
            // Blocks the table while choosing, but leaves Back / Restart reachable.
            Place(blocker, -(360 - c), 230 - (cy - c), 720, ReviewHeight);
            CcBox(holder, new Color(0, 0, 0, .3f), c, c + 6, 232 * s, 232 * s, -1);
            CcBox(holder, Color.white, c, c, 222 * s, 222 * s, -1).name = "Background";
            // Button layout [D]: TopLeft blue, TopRight green, BottomRight red, BottomLeft yellow.
            int[] suits = { 3, 2, 0, 1 };
            Vector2[] at = { new Vector2(-52.4f, 52.4f), new Vector2(52.9f, 52.4f), new Vector2(52.9f, -51.9f), new Vector2(-52.4f, -51.9f) };
            Vector2[] lip = { new Vector2(0, 6), new Vector2(-6, 0), new Vector2(0, -6), new Vector2(6, 0) };
            float[] rot = { 0, -90, 180, 90 };
            for (int i = 0; i < 4; i++)
            {
                int suit = suits[i];
                float x = c + at[i].x * s, y = c - at[i].y * s;
                CcIcon(holder, "Circle3b", CcPickLip[suit], x, y, 111 * s, 111 * s, rot[i]);
                var top = CcIcon(holder, "Circle3b", CcPickTop[suit], x + lip[i].x * s * .5f, y - lip[i].y * s * .5f, 111 * s, 111 * s, rot[i]);
                // (alphaHitTestMinimumThreshold stays at its default 0: setting it on a
                // non-readable texture throws InvalidOperationException in WebGL.)
                top.raycastTarget = true;
                var button = top.gameObject.AddComponent<Button>(); button.name = "ColorCards.Suit." + suit; top.name = "ColorCards.Suit." + suit;
                button.targetGraphic = top;
                button.onClick.AddListener(() => pick(suit));
                top.gameObject.AddComponent<PressScale>();
            }
            var q = ReviewText(holder, "?", c - 60, c - 45, 120, 90, 78, CcWildNeutral); q.alignment = TextAnchor.MiddleCenter;
            return holder;
        }
    }
}
