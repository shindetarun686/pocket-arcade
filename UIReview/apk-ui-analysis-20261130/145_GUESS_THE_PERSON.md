# 145_GUESS_THE_PERSON (Guess The Person) - evidence sheet (2026-11-30, board agent)

Scope: the APK is a gameplay guide only; characters, names, faces, questions and wording are ours.
Labels [D]/[F]/[I]/[?]. No recording exists; nothing is runtime-verified.

## Sources
- Catalog row (sharedassets1 path 220); prefabs `resources.assets:145_GUESS_THE_PERSON` (3195 nodes), `_TUTORIAL`
  (1433) and `_SETTINGS` (root exists, not decoded); dumped with `dump_trees.py` (scratch `board3/out`).
- Method names: string scan of `global-metadata.dat`; message meanings from LocalizationData (wording not reused).

## GameInfo [F]
isTwoPlayer 1, canPlayVsHuman 1, hasTwoPlayerScore 1, hasMinigameSettings 1 (MarkX / UseIncorrectMarkOnCards),
hasTutorial 1, tutorialNumPages 4, usePvpLayoutEvenWhenPve 1, pvpScorePosition 2, pvpExitPosition 2,
yourTurnIndicatorsFaceSameDirection 1, gameColor (0.576, 0.357, 0.596) = **#935B98** (SetupScreenData has #5081B2).

## Data [D]
- Board: 30 character cards per player, 5 columns x 6 rows (card 64.5 x 100 u); blue board #317595, opponent
  background #AD6449; card contours blue #398CB4 / #397EA1, red #C87858 / #BA6D4E; X mark on flipped cards.
- Traits (CharacterCardView.characteristics): Gender 2, SkinTone 3, EyeColor 4, HairLength bald / short / long,
  HairColor 5 (-1 when bald), Accessories flags glasses 1 / headwear 2 / jewellery 4 (combinations), FacialHair
  none / moustache / beard. The original 30 characters (15 + 15) are NOT reused; ours are new names and traits.
- QuestionsTranslationSettings: 24 questions (gender 2, skin 3, eyes 4, hair length 3, hair colour 5, accessories 4
  with "none" inverted, facial hair 3); seven CharacteristicsButtonViews (row 1 gender, eye colour, hair length, hair
  colour; row 2 skin tone, accessories, facial hair); row 3 pass / guess; OK and undo buttons.
- Tiers: botDifficultySettings for difficulty 0 / 1 / 2 -> **3 tiers**: selectCurrentTierBaseMax 0.30 / 0.35 / 0.40,
  BaseMin 0.15 / 0.18 / 0.25, increment 0.12 / 0.14 / 0.18, min / maxProbabilityDistance 0 / -11, -9, -8,
  AvoidBestChoices 2 / 1 / 0, MaxEliminationsPerQuestion 12 / 13 / 15.
- Timings: backgroundColorTransitionDuration 0.4, botQuestionDelay 2.0, botStartFlippingCharactersDelay 1.5,
  botFlippingCharactersDelay 0.5, botPassTurnDelay 2.0, resultShowDelay 1.0, endGameAfterGuessDelay 2.0,
  toastNotificationCloseDelay 1.0, boardEndTurnTransitionDelay 0.3, playAgainDelay 0.7; answer reveal: question 0.3,
  answer 0.5, icon 1.0.
- Flow (method names + messages): choose your character (friend: hide the screen), ask one question per turn, tap
  characters to flip them, the last card cannot be flipped, "down to one character, press Guess", pass the phone,
  guess result screen (you / bot / red / blue chose, guessed), RED / BLUE wins, YOU LOSE.

## As built
- Own 30 characters with procedural faces (skin, eyes, hair length / colour, glasses, hat, earrings + necklace,
  moustache, beard; women get lashes and lip colour), own question wording and colour chips on the options.
- Turn: tap a category -> option popup -> answer card (question 0.3 s, YES / NO 0.5 s, icon 1.0 s) -> flip cards (flip
  animation 2 x 0.12 s [I]), UNDO, PASS (needs a question [I]) or GUESS (pick a card, GUESS!). A wrong guess loses at
  once [I]. Result: guessed card vs real card with a Correct / Wrong banner, shared versus result 2 s later.
- Bot [I reading of the values]: reasons from the cards still standing on its board; ranks questions by how evenly
  they split them; with a focus chance (base min..max, + increment per question) asks its best allowed question
  after skipping AvoidBestChoices, otherwise a weaker useful one; flips inconsistent cards capped at
  MaxEliminationsPerQuestion; guesses at one card left, or gambles between two when the player is also at two. Shown
  on its own board with the [D] delays.
- Friend: RED then BLUE choose (pass cards), turns change with a pass card; disc / EXIT at the bottom corners [F].
  Saves `guessperson.ref.v1.<tier>` (+ mode key `guessperson.ref.v1.mode`).

## Unknown
[?] the original bot algorithm and the meaning of selectCurrentTier / probability distances, the settings popup
(MarkX default from AB; our cards always show the X), original card art, whether a wrong guess ends the game.

## Pass 2 (2026-12-01) - visual match
- [D] canvas 800 x 600 matched on height; cards 48 x 62.5 u (pitch 52 x 64.3 u), white with 11 u corners
  (Image multiplier 5.74 on Cerchio_128), #34383D name band, shadow #00000012; turned down = #397EA1 / #BA6D4E with
  #398CB4 / #C87858 contour (multiplier 45.78); selection #4F9D3F on #E7FFCB; page #317595 / #AD6449 (0.4 s); faint
  "?" row; white category buttons with picture icons (the APK icons are meshes: gender figures, eye, hair cap,
  hair-colour stripes, split face, glasses, moustache); centred Pass (white until a question was asked, then green
  #45AB58) / OK; options popup over #00000089 with a red #BD6262 close disc; answer card white with #44AB58 tick /
  #FE5E57 cross; toasts in the player colour #D36A60 / #267EC4; message screen #DE8E6E with a white OK.
- Faces redrawn in the APK's flat style (bust, tall rounded head, ears, white eyes with a big iris, rosy nose,
  thick #403347 glasses) using its palettes: skin tan #FFA971 / light #FDD9C9 / dark #934935 (+ shade / nose
  tones), eyes #5090C8 / #5A8B51 / #8F5327 / black, hair #6A3C0A / black / #FFC438 / #CCCCE2 / #D56328.
  Fixed: skin index 0 is tan (the model's "light brown"), not light.
- [I] UNDO and early GUESS as small white buttons beside the centred action; own-person mini card.
- Mocks: UIReview/pass2-board-20261201/mock-gp-play.png.
