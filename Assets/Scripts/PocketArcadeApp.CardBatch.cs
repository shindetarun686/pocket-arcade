using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private CardStackBoard _solitaireCards, _freecellCards, _spiderCards, _spideretteCards;
        private ColorCardsBoard _colorCards;
        private TrickGameBoard _heartsCards, _spadesCards;

        private void ShowSolitaire() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceSolitaire(); return; } ShowCardStackGame(0, "58_SOLITAIRE", "Solitaire", ref _solitaireCards); }
        private void ShowFreecell() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceFreecell(); return; } ShowCardStackGame(1, "93_FREECELL", "Freecell", ref _freecellCards); }
        private void ShowSpiderSolitaire() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceSpider(); return; } ShowCardStackGame(2, "109_SPIDERSOLITAIRE", "Spider Solitaire", ref _spiderCards); }
        private void ShowSpiderette() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceSpiderette(); return; } ShowCardStackGame(3, "109_SPIDERETTE", "Spiderette", ref _spideretteCards); }
        private void ShowHearts() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceHearts(); return; } ShowTrickGame(0, "98_HEARTS", "HEARTS", ref _heartsCards); }
        private void ShowSpades() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceSpades(); return; } ShowTrickGame(1, "134_SPADES", "Spades", ref _spadesCards); }

        private Button CardControl(Transform parent, string name, string label, float x, float y, float w, float h, Color color, Action action, bool enabled)
        {
            var button = Button(parent, label, color, action); button.name = name; button.interactable = enabled;
            Place(button.GetComponent<RectTransform>(), x, y, w, h); RoundSurface(button.GetComponent<RectTransform>(), color);
            var text = button.GetComponentInChildren<Text>(); text.fontSize = Mathf.RoundToInt(Mathf.Clamp(w * .22f, 20, 34)); return button;
        }

        private Color CardColor(int card, bool selected)
        {
            if (selected) return new Color32(255, 208, 83, 255);
            return PlayingCard.Red(card) ? new Color32(255, 238, 239, 255) : new Color32(241, 246, 255, 255);
        }

        private void ShowCardStackGame(int variant, string id, string title, ref CardStackBoard field)
        {
            int session = ++_screenSession, difficulty = ReferenceDifficultyFor(id); string key = "cards.stack.v1." + variant + "." + difficulty;
            if (field == null || field.Difficulty != difficulty || field.Variant != variant) { try { field = CardStackBoard.FromSave(SaveStore.Load<CardStackSave>(key)); } catch { field = new CardStackBoard(LevelSeed(id, 1), difficulty, variant); } }
            CardStackBoard board = field; Action fresh = () => { if (variant == 0) _solitaireCards = null; else if (variant == 1) _freecellCards = null; else if (variant == 2) _spiderCards = null; else _spideretteCards = null; SaveStore.Delete(key); if (variant == 0) ShowSolitaire(); else if (variant == 1) ShowFreecell(); else if (variant == 2) ShowSpiderSolitaire(); else ShowSpiderette(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return; GameplayScreen(title, id, SortDifficultyNames[difficulty] + "  Build ordered card sequences", () => Confirm("Restart game?", "Deal a new card layout?", fresh)); SaveStore.Write(key, board.Save());
                Hud("MOVES", board.Moves.ToString(), variant >= 2 ? "RUNS" : "FOUNDATION", variant >= 2 ? board.Completed + "/8" : board.Foundations.Sum() + "/52");
                float side; var area = BoardArea(ContentTop + 24, 2, 980, new Color32(20, 92, 67, 255), out side, .94f); float gap = 10, topH = 116;
                CardControl(area, "Cards.Stock", board.Stock.Count > 0 ? "DECK\n" + board.Stock.Count : "EMPTY", gap, gap, 118, topH, new Color32(45, 66, 106, 255), () => { if (board.Draw()) { Play(Sfx.Flip); render(); } else Toast("No legal deal"); }, board.Stock.Count > 0);
                if (variant == 0)
                {
                    int waste = board.Waste.Count > 0 ? board.Waste[board.Waste.Count - 1] : -1; CardControl(area, "Cards.Waste", waste >= 0 ? PlayingCard.Label(waste) : "WASTE", 138, gap, 118, topH, waste >= 0 ? CardColor(waste, board.Selected == 99) : Ink, () => { if (waste >= 0) { board.Selected = board.Selected == 99 ? -1 : 99; render(); } }, waste >= 0);
                }
                if (variant == 1) for (int f = 0; f < 4; f++)
                {
                    int free = f, card = board.FreeCells[f]; float x = gap + f * 124; CardControl(area, "Cards.Free." + f, card >= 0 ? PlayingCard.Label(card) : "FREE", x, gap, 114, topH, card >= 0 ? CardColor(card, board.Selected == 100 + f) : new Color(1, 1, 1, .12f), () => { if (board.Selected >= 0 && board.Selected < board.ColumnCount) { if (board.MoveToFree(board.Selected, free)) Play(Sfx.Place); else Play(Sfx.Bad); } else board.Selected = card >= 0 && board.Selected != 100 + free ? 100 + free : -1; render(); }, true);
                }
                float foundationX = side - 4 * 112 - gap; for (int f = 0; f < 4; f++) { int foundation = f; string label = board.Foundations[f] == 0 ? "A" : board.Foundations[f] >= 13 ? "DONE" : board.Foundations[f].ToString(); CardControl(area, "Cards.Foundation." + f, label, foundationX + f * 112, gap, 102, topH, new Color(1, 1, 1, .16f), () => { bool ok = board.Selected == 99 ? board.WasteToFoundation() : board.Selected >= 100 ? board.FreeToFoundation(board.Selected - 100) : board.MoveToFoundation(board.Selected); Play(ok ? Sfx.Good : Sfx.Bad); render(); }, true); }
                int columns = board.ColumnCount; float colW = (side - gap * (columns + 1)) / columns, y = topH + 32, colH = side * .94f - y - gap;
                for (int p = 0; p < columns; p++)
                {
                    int pile = p, card = board.Top(p); string label = card < 0 ? "EMPTY" : PlayingCard.Label(card) + "\n" + board.Piles[p].Count; bool selected = board.Selected == p;
                    CardControl(area, "Cards.Pile." + p, label, gap + p * (colW + gap), y, colW, colH, card >= 0 ? CardColor(card, selected) : new Color(1, 1, 1, .1f), () =>
                    {
                        bool ok = false; if (board.Selected < 0) board.Selected = card >= 0 ? pile : -1; else if (board.Selected == pile) board.Selected = -1; else if (board.Selected == 99) ok = board.MoveWaste(pile); else if (board.Selected >= 100) ok = board.MoveFreeToPile(board.Selected - 100, pile); else ok = board.Move(board.Selected, pile);
                        if (ok) Play(Sfx.Place); render();
                    }, true);
                }
                ActionRow(BottomRow(0), new Act("Cards.Deal", variant == 1 ? "AUTO HOME" : "DEAL", "play", 2, () => { bool ok = variant == 1 ? (board.Selected >= 100 ? board.FreeToFoundation(board.Selected - 100) : board.MoveToFoundation(board.Selected)) : board.Draw(); Play(ok ? Sfx.Flip : Sfx.Bad); render(); }), new Act("Cards.Home", "TO FOUNDATION", "check", 0, () => { bool ok = board.Selected == 99 ? board.WasteToFoundation() : board.Selected >= 100 ? board.FreeToFoundation(board.Selected - 100) : board.MoveToFoundation(board.Selected); Play(ok ? Sfx.Good : Sfx.Bad); render(); }), new Act("Cards.Clear", "CLEAR", "restart", 1, () => { board.Selected = -1; render(); }));
                if (board.Won) { Play(Sfx.Win); Toast("You completed the game!", Ui.Success); }
                Debug.Log("CardBatch " + id + " moves=" + board.Moves + " score=" + board.Score + " won=" + board.Won);
            }; render();
        }

        private void ShowColorCards()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceColorCards(); return; }
            int session = ++_screenSession; const string id = "102_CARDPARTY"; int difficulty = ReferenceDifficultyFor(id); string key = "cards.color.v1." + difficulty;
            if (_colorCards == null || _colorCards.Difficulty != difficulty) { try { _colorCards = ColorCardsBoard.FromSave(SaveStore.Load<ColorCardsSave>(key)); } catch { _colorCards = new ColorCardsBoard(LevelSeed(id, 1), difficulty); } }
            var board = _colorCards; Action fresh = () => { _colorCards = null; SaveStore.Delete(key); ShowColorCards(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return; GameplayScreen("Color Cards", id, SortDifficultyNames[difficulty] + "  Match the colour or number", () => Confirm("Restart game?", "Deal new hands?", fresh)); SaveStore.Write(key, board.Save()); Hud("YOUR CARDS", board.Hand.Count.ToString(), "RIVAL", board.CpuCards.ToString(), "SUIT", new[] { "C", "D", "H", "S" }[board.CurrentSuit]);
                float side; var area = BoardArea(ContentTop + 26, 2, 980, new Color32(58, 42, 94, 255), out side, .94f); CardControl(area, "ColorCards.Deck", "DRAW\n" + board.Deck.Count, 36, 40, 180, 220, new Color32(42, 60, 104, 255), () => { if (board.Draw()) { Play(Sfx.Flip); render(); } }, !board.Won && !board.Lost); CardControl(area, "ColorCards.Discard", PlayingCard.Label(board.Discard), side - 216, 40, 180, 220, CardColor(board.Discard, false), () => { }, false);
                int count = board.Hand.Count, columns = Math.Min(7, Math.Max(1, count)), rows = (count + columns - 1) / columns; float gap = 12, w = (side - 72 - gap * (columns - 1)) / columns, h = Mathf.Min(190, (side * .94f - 310 - gap * Math.Max(0, rows - 1)) / Math.Max(1, rows));
                for (int i = 0; i < count; i++) { int index = i, card = board.Hand[i]; CardControl(area, "ColorCards.Hand." + i, PlayingCard.Label(card), 36 + i % columns * (w + gap), 300 + i / columns * (h + gap), w, h, CardColor(card, false), () => { bool ok = board.PlayCard(index); Play(ok ? Sfx.Place : Sfx.Bad); render(); }, board.CanPlay(card) && !board.Won && !board.Lost); }
                ActionRow(BottomRow(0), new Act("ColorCards.Draw", "DRAW CARD", "play", 2, () => { if (board.Draw()) { Play(Sfx.Flip); render(); } }, !board.Won && !board.Lost), new Act("ColorCards.New", "NEW GAME", "restart", 1, () => Confirm("New game?", "Deal new hands?", fresh)));
                if (board.Won || board.Lost) Toast(board.Won ? "You won!" : "Rival won", board.Won ? Ui.Success : Ui.Danger); Debug.Log("CardBatch colorcards hand=" + board.Hand.Count + " rival=" + board.CpuCards);
            }; render();
        }

        private void ShowTrickGame(int game, string id, string title, ref TrickGameBoard field)
        {
            int session = ++_screenSession, difficulty = ReferenceDifficultyFor(id); string key = "cards.trick.v1." + game + "." + difficulty;
            if (field == null || field.Difficulty != difficulty || field.Game != game) { try { field = TrickGameBoard.FromSave(SaveStore.Load<TrickGameSave>(key)); } catch { field = new TrickGameBoard(LevelSeed(id, 1), difficulty, game); } }
            TrickGameBoard board = field; Action fresh = () => { if (game == 0) _heartsCards = null; else _spadesCards = null; SaveStore.Delete(key); if (game == 0) ShowHearts(); else ShowSpades(); }; Action render = null;
            render = () =>
            {
                if (session != _screenSession) return; GameplayScreen(title, id, SortDifficultyNames[difficulty] + (game == 0 ? "  Avoid penalty cards" : "  Win tricks with your partner"), () => Confirm("Restart match?", "Deal a new match?", fresh)); SaveStore.Write(key, board.Save()); Hud("TRICK", Math.Min(13, board.Tricks + 1) + "/13", "YOUR TEAM", (board.UserTricks + board.PartnerTricks).ToString(), "RIVALS", board.OpponentTricks.ToString());
                float side; var area = BoardArea(ContentTop + 24, 2, 980, new Color32(18, 82, 66, 255), out side, .94f); var names = new[] { "YOU", "LEFT", "PARTNER", "RIGHT" }; for (int p = 1; p < 4; p++) { var t = Text(area, names[p] + "  " + board.Hands[p].Count, 28, FontStyle.Bold, Color.white); t.alignment = TextAnchor.MiddleCenter; Place(t.rectTransform, p == 1 ? 18 : p == 2 ? side / 2 - 110 : side - 238, p == 2 ? 20 : 155, 220, 60); }
                for (int i = 0; i < board.Table.Count; i++) CardControl(area, "Trick.Table." + i, PlayingCard.Label(board.Table[i]), side / 2 - 185 + i * 95, 235, 86, 128, CardColor(board.Table[i], false), () => { }, false);
                int count = board.Hands[0].Count, columns = Math.Min(7, Math.Max(1, count)), rows = (count + columns - 1) / columns; float gap = 10, w = (side - 56 - gap * (columns - 1)) / columns, h = Mathf.Min(180, (side * .94f - 430 - gap * Math.Max(0, rows - 1)) / Math.Max(1, rows));
                for (int i = 0; i < count; i++) { int index = i, card = board.Hands[0][i]; bool legal = board.Legal(0, i); CardControl(area, "Trick.Hand." + i, PlayingCard.Label(card), 28 + i % columns * (w + gap), 405 + i / columns * (h + gap), w, h, legal ? CardColor(card, false) : new Color32(125, 132, 143, 255), () => { bool ok = board.PlayUser(index); Play(ok ? Sfx.Place : Sfx.Bad); render(); }, legal && !board.Complete); }
                ActionRow(BottomRow(0), new Act("Trick.New", "NEW MATCH", "restart", 1, () => Confirm("New match?", "Deal new hands?", fresh)), new Act("Trick.Help", "RULES", "help", 2, () => ShowHelp(title, HelpFor(id))));
                if (board.Complete) Toast(board.UserWon ? "Your team wins!" : "Rivals win", board.UserWon ? Ui.Success : Ui.Danger); Debug.Log("CardBatch " + id + " tricks=" + board.Tricks + " complete=" + board.Complete);
            }; render();
        }
    }
}
