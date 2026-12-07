# 84_BATTLESHIP (SEA BATTLE) - evidence sheet (2026-11-30, board agent)

Scope: the APK is a gameplay guide only; ships, boards, effects and wording are ours. Labels [D]/[F]/[I]/[?].
No recording exists; nothing is runtime-verified.

## Sources
- Catalog row (sharedassets1 path 255); prefabs `resources.assets:84_BATTLESHIP` (747 nodes) and `_TUTORIAL` (1776);
  ship / placement-ship / cell prefabs decoded by path id (resources.assets 296469, 290171-290174, 300059, 316317,
  293060, 310594, 301252, 296382) with the same TypeTreeGenerator decoder (scratch `board3/mb.py`, `ships.txt`).
- Method names: string scan of `global-metadata.dat`; tutorial meanings from LocalizationData (wording not reused).

## GameInfo [F]
isTwoPlayer 1, canPlayVsHuman 1, hasTwoPlayerScore 1, hasMinigameSettings 0, hasTutorial 1, tutorialNumPages 6,
closeNeedsConfirmation 1, usePvpLayoutEvenWhenPve 1, pvpScorePosition 1, pvpExitPosition 1,
gameColor (0.102, 0.639, 0.937) = **#1AA3EF** (SetupScreenData has #2174A9).

## ControllerBattleship [D]
- 1v1 board 9 x 7 cells, cell 0.6, boards offset y -2.75 / +2.75 (the 4-player 7 x 13 board is not built).
- Fleet (_placementShips -> BattleshipShip._size): 2, 3, 3, 4, 5. _gapBetweenShips 0, _placeByTap 0.
- Tiers: difficultyInterval Easy 0-0.1, Medium 0-0.25, Hard 0-0.5, variation 0.2 -> **3 tiers**.
- _delayToPassTurn 1.0, _delayToChangeBackground 0.1, _backgroundCrossfadeTime 0.3, _hitShakeIntensity 0.1,
  _missShakeIntensity 0.03, _gameEndDelay 6, _endGameShipOpacity 0.6, _endGameTimeToShowShips 1.5,
  _botTimeToPlaceShips 0.4, _botDelayAfterPlacingShips 1.5, _botPlayTime 0.75-1.5, _vsBotShipOpacity 0.2,
  _usePlacementTimer 0 (20 s unused), _autoPlacementAnimationTime 0.5, _autoPlacementTimeBetweenShips 0.15.
- Colours: cell #00000072, hit cell #000000D4, player ships #FF5F57 / #00C2F0 (#76CA3E / #FFBF2F for 4P),
  valid #76CA3E, invalid #E0443C, unavailable #00000031, UI ships #FE5E57 / #00C2F0, destroyed #383838.
- Scores _hitScore 1, _shipScore 1 (4P 3) - use unclear; ours counts games won.
- Placement ship: _standbySize 0.9, _distanceToDrag 0.01, _scaleAnimationTime 0.2. Cell: neutral / hit sprites, hit
  mark, water mark, crosshair, fire / smoke particles, sink and uncover effects. Cannons fire a cannonball
  (_canonballAirTime, size curve - values not decoded [?]).
- Bot methods: GetRandomShipCell, GetRandomEmptyCellBot, GetCellAdjacentToLastHit, GetBotDirection,
  ValidateBotHitInDirection, HasAnAdjacentShipInDirection.
- Tutorial meanings: drag ships onto the grid, all must be placed; drag to move, tap to rotate; Random + Save; choose
  a square on the opponent grid; a miss ends the turn; a hit gives another shot; sink every ship to win. Messages:
  deploy your ships / bot is placing ships / hide the screen from your friend / pass the screen.

## As built
- Placement: tray of five ships (0.9 scale), drag onto the 9 x 7 grid with green / red cell feedback, tap a placed ship
  to rotate (shifts back inside), drag off the board to return it, tap a tray ship then a cell as a non-drag
  alternative [I], RANDOM and SAVE. Friend games: RED places, pass card, BLUE places, pass card.
- Battle: friend layout in both modes (score disc left middle, EXIT right middle [F]); BLUE waters on top (RED fires
  there), RED waters below; own ships at 0.2 opacity against the bot [D], hidden in friend games until sunk [I];
  cannonball 0.5 s from the shooter's edge [I], splash or fire mark, page shake 3 / 10 px [I from 0.03 / 0.1]; sunk
  ship revealed in #383838 with a toast; fleet icons per side grey out; bot crosshair while it aims.
- Bot [I meaning of the interval]: per shot the drawn tier value is the chance to aim at a hidden ship cell; otherwise
  it continues lines of hits, then neighbours of hits, then random cells where the smallest live ship fits. Model
  test: shots to sink a fleet alone easy 34.6, medium 32.3, hard 25.7.
- End: ships shown at 0.6 opacity after 1.5 s, shared versus result after 6 s (tap skips) [D timings].
  Saves `seabattle.ref.v1.<tier>` (+ mode key `seabattle.ref.v1.mode`).

## Unknown
[?] exact cannon / cannonball timing, the true use of the difficulty value, hit / ship scores in 1v1, original camera
framing, whether ships are visible to the other friend during battle.

## Pass 2 (2026-12-01) - visual match
- [D] camera size 6 (12 u tall), background #404A64; red #DE8E6E / blue #3F7CAC rounded panels 5.78 x 4.58 u at
  y -2.78 / +2.78; cells 92 % of the 0.6 u pitch, corner 0.047 u, #00000072 / hit #000000D4; miss = dark X of three
  #0000005E bars; hit = black dot under a white ring disc (0.33 u); sunk = gold #FFBB00 8-point stars (0.98 u);
  ship silhouettes (destroyer, submarine, cruiser, battleship, carrier) at the APK proportions, dark outline,
  light-grey lower shade, player tint; cannon (base disc in the player colour, black ring, #505050 barrel) aims
  0.1 s and fires a 1.0 s cannonball that swells to ~2x (size curve slopes 3.1 / -5.4); crosshair = white ring +
  thin lines; placement UI = dark top half, title, Random green #44AB58 / #379F4C, red tray #DE8E6E with white 14 %
  ship slots, big green Save that replaces the tray, bot-placing top half #3271B2.
- [I] board-width limit (5.4 u = 720 px), fleet icons in the middle band, dimmed shooter panel, fire / smoke /
  splash particles.
- Mocks: UIReview/pass2-board-20261201/mock-sb-*.png.
