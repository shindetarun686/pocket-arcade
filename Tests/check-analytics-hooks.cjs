'use strict';
// Static wiring check for GA4 gameplay analytics (added 2026-12-03).
// Verifies the shared lifecycle hooks, the per-game hook inventory of all
// 60 catalog games on their live (reference) screens, and the
// "Firebase-independent" constraints. Runtime behaviour is covered by
// Tests/Test-GameAnalytics.ps1 (tracker) and Tests/Test-UnityUI.ps1 (Play Mode).
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const project = path.resolve(__dirname, '..');
const scripts = path.join(project, 'Assets/Scripts');
const read = name => fs.readFileSync(path.join(scripts, name), 'utf8');

// ---- Catalog: every executable game has an analytics mapping ------------
const registry = read('PocketArcadeApp.Catalog.cs');
const catalogIds = [...registry.matchAll(/new PlayableGame\("([^"]+)"/g)].map(m => m[1]);
const analyticsIds = [...read('GameAnalyticsModels.cs').matchAll(/(?:Solo|Duel)\("([^"]+)"/g)].map(m => m[1]);
assert.equal(catalogIds.length, 60, 'Executable catalog size changed');
assert.deepEqual([...analyticsIds].sort(), [...catalogIds].sort(), 'Analytics catalog must map exactly the executable games');

// ---- Shared hooks -------------------------------------------------------
const shared = [
  ['PocketArcadeApp.VideoReview.cs', /AnalyticsSelectGame\(game\.Id\)/, 'reference launcher select_content'],
  ['PocketArcadeApp.VideoReview.cs', /ReferenceFadeToWhite\(\.13f, \.25f, \(\) => OpenGameWithAnalytics\(game\)\)/, 'setup PLAY game_start'],
  ['PocketArcadeApp.Launcher.cs', /AnalyticsSelectGame\(game\.Id\);\s*ShowLobby\(game\)/, 'illustrated launcher select_content'],
  ['PocketArcadeApp.Lobby.cs', /OpenGameWithAnalytics\(game\)/, 'legacy lobby PLAY'],
  ['PocketArcadeApp.Lobby.cs', /void BackToLobby\(string id\)[\s\S]{0,400}AnalyticsExit\("back"\)/, 'BackToLobby game_exit'],
  ['PocketArcadeApp.Lobby.cs', /void ShowLobby\(PlayableGame game\)\s*\{[\s\S]{0,200}AnalyticsExit\("lobby"\)/, 'ShowLobby game_exit'],
  ['PocketArcadeApp.cs', /void ShowLauncher\(\)\s*\{\s*AnalyticsExit\("menu"\)/, 'ShowLauncher game_exit'],
  ['PocketArcadeApp.ReferenceLobby.cs', /AnalyticsChooseMode\(AnalyticsModes\.VsBot\)/, 'PLAY VS. BOT mode'],
  ['PocketArcadeApp.ReferenceLobby.cs', /AnalyticsChooseMode\(AnalyticsModes\.VsFriend\)/, 'PLAY VS. FRIEND mode'],
  ['PocketArcadeApp.Kit.cs', /if \(win\) AnalyticsSharedLevelEnd\(GameOutcome\.Win\)/, 'ShowResult win'],
  ['PocketArcadeApp.Kit.cs', /primary = AnalyticsContinueAfter\(primary\)/, 'ShowResult continue'],
  ['PocketArcadeApp.Kit.cs', /AnalyticsApplicationPause\(paused\)/, 'application pause'],
  ['PocketArcadeApp.Kit.cs', /AnalyticsExit\("app_quit"\)/, 'application quit'],
  ['PocketArcadeApp.Kit.cs', /AnalyticsTutorial\(id\)/, 'legacy help tutorial_begin'],
  ['PocketArcadeApp.HowToPlay.cs', /void ShowHowToPlay\(string id, string body\)\s*\{\s*AnalyticsTutorial\(id\)/, 'how-to-play tutorial_begin'],
  ['PocketArcadeApp.HowToPlay.cs', /AnalyticsSharedLevelEnd\(GameOutcome\.Win\);\s*advance = AnalyticsContinueAfter\(advance\)/, 'level praise'],
  ['PocketArcadeApp.ReferenceShell.cs', /playAgain = AnalyticsContinueAfter\(playAgain\)/, 'LEVEL FAILED play again'],
  ['PocketArcadeApp.ReferenceShell.cs', /if \(final\) AnalyticsSharedLevelEnd\(GameOutcome\.Loss\)/, 'LEVEL FAILED final stage'],
  ['PocketArcadeApp.Analytics.cs', /void OnApplicationFocus\(bool focused\)/, 'focus pause (WebGL)'],
];
for (const [file, pattern, label] of shared) assert.match(read(file), pattern, `Missing shared hook: ${label} (${file})`);

// ---- Per-game hooks on the live screens --------------------------------
// end: AnalyticsWin/Loss/Draw, or a shared result screen (ShowResult(true),
// ShowLevelPraise, ShowLevelFailed). Other kinds are explicit calls.
const H = { end: /Analytics(?:Win|Loss|Draw)\(|ShowLevelFailed\(|ShowLevelPraise\(/, restart: /AnalyticsRestart\(/, next: /AnalyticsNextLevel\(/,
  hint: /AnalyticsHint\(/, score: /AnalyticsScore\(|Analytics(?:Win|Loss|Draw)\([^;]*,/, tutorial: /AnalyticsTutorial\(/ };
const games = {
  '111_NUMBERSUMS': ['CrossSums', 'end restart hint'], '152_MATCHINGNUMBERS': ['Matching', 'end restart next hint score'],
  '49_MEMORY': ['Memory', 'end next score'], '60_SLIDINGPUZZLE': ['Sliding', 'end'], '4_TRIS': ['TicTacToe', 'end next'],
  '44_CONNECT4': ['ConnectFour', 'end restart next'], '117_REVERSI': ['Reversi', 'end restart next score'],
  '59_SUDOKU': ['Sudoku', 'end restart hint'], '80_MINESWEEPER': ['Minesweeper', 'end restart next hint'],
  '73_2048': ['NumberSlide', 'end restart next score'], '99_WATERSORT': ['WaterSort', 'end restart hint'],
  '118_RINGSORT': ['Nuts', 'end restart next hint'], '57_DOTSBOXES': ['DotsBoxes', 'end next score'],
  '74_WORDLE': ['WordGuess', 'end next hint'], '76_HANGMAN': ['Hangman', 'end next hint'], '78_SIMON': ['SoundMemory', 'end score'],
  '141_ARROWS': ['Pointers', 'end restart hint'], '125_AMAZE': ['MazePaint', 'end hint'], '154_QUEENS': ['Petdoku', 'end restart hint'],
  '158_SHIKAKU': ['Shikaku', 'end restart hint'], '92_FLOW': ['ColorConnect', 'end restart hint'],
  '108_FILL': ['BlockFill', 'end restart hint'], '108_FILL2': ['BlockFill', 'end restart hint'],
  '110_UNBLOCKME': ['Escape', 'end restart next hint'], '81_CHESSPUZZLE': ['Chess', 'end next hint'],
  '115_NUMBERDROP': ['NumberDrop', 'end restart next score'], '83_2248': ['NumberConnect', 'end restart next score'],
  '62_BLOCKPUZZLE': ['WoodenBlocks', 'end restart next score'], '116_BLOCKBLAST': ['WoodenBlocks', 'end restart next hint score'],
  '64_TAPMATCH': ['TapMatch', 'end restart hint tutorial'], '79_SNAKE2': ['Snake', 'end restart next score'],
  '132_SLOPE': ['BallRun', 'end restart next score'], '139_TOWER': ['Tower', 'end restart next score'],
  '58_SOLITAIRE': ['Solitaire', 'end restart score'], '93_FREECELL': ['Freecell', 'end restart'],
  '109_SPIDERSOLITAIRE': ['Spider', 'end restart'], '109_SPIDERETTE': ['Spider', 'end restart'],
  '102_CARDPARTY': ['ColorCards', 'end restart next'], '98_HEARTS': ['Hearts', 'end restart next score'],
  '134_SPADES': ['Spades', 'end restart next hint score'], '1_PINGPONG': ['PingPong', 'end next score'],
  '67_MANCALA': ['Mancala', 'end restart next score'], '105_DARTS': ['Darts', 'end restart next score'],
  '107_DOMINO': ['Domino', 'end restart next score'], '3_POOL': ['Pool', 'end restart next'],
  '87_BACKGAMMON': ['Backgammon', 'end restart next'], '71_YAZY': ['Yatzy', 'end restart next score'],
  '70_LUDO': ['Ludo', 'end restart next'], '66_CHESS2': ['Chess2', 'end restart next score'],
  '23_DAMA': ['Checkers', 'end restart next score'], '82_SOCCERSTARS': ['Soccer', 'end restart next score'],
  '112_ARCHERY2': ['Archery', 'end restart next score'], '75_WORDFINDER': ['WordFinder', 'end hint'],
  '95_WATERMELON': ['FruitMerge', 'end restart next score'], '72_FLAPPYDUNK': ['FlappyDunk', 'end restart next score'],
  '84_BATTLESHIP': ['SeaBattle', 'end next'], '121_SANDFALL': ['SandFall', 'end restart next score'],
  '128_ANIMALTOWER': ['AnimalStack', 'end restart next'], '136_SNAKES': ['Snakes', 'end restart next score'],
  '145_GUESS_THE_PERSON': ['GuessPerson', 'end next'],
};
assert.deepEqual(Object.keys(games).sort(), [...catalogIds].sort(), 'Hook inventory must cover all 60 games');
let hooks = 0;
for (const [id, [screen, kinds]] of Object.entries(games)) {
  const source = read(`PocketArcadeApp.Reference${screen}.cs`);
  for (const kind of kinds.split(' ')) { assert.match(source, H[kind], `${id}: missing ${kind} hook in Reference${screen}.cs`); hooks++; }
}
// Shared Block Fill / Spider screens report under the game's own id.
assert.match(read('PocketArcadeApp.ReferenceBlockFill.cs'), /string id = multi \? "108_FILL2" : "108_FILL"/, 'Fill games must keep separate ids');
assert.match(read('PocketArcadeApp.ReferenceSpiderette.cs'), /109_SPIDERETTE/, 'Spiderette must pass its own id');

// ---- Constraints ----------------------------------------------------------
const all = fs.readdirSync(scripts).filter(f => f.endsWith('.cs')).map(f => [f, read(f)]);
// Firebase SDK types appear only in the bridge, and only inside its guard, so
// Editor, WebGL, Windows and SDK-less Android builds never reference them.
const BRIDGE = 'PocketArcadeApp.Firebase.cs';
for (const [file, text] of all) {
  const code = text.replace(/\/\*[\s\S]*?\*\//g, '').replace(/\/\/.*$/gm, '');
  if (file !== BRIDGE) assert(!/\bFirebase\.|using Firebase|FirebaseApp|FirebaseAnalytics\.LogEvent/.test(code), `Firebase SDK reference outside the bridge in ${file}`);
  if (/Analytics|Firebase/.test(file)) assert(!/_screenSession/.test(text), `${file} must not use _screenSession`);
}
const bridge = read(BRIDGE).replace(/\r/g, '');
assert(bridge.startsWith('#if POCKET_ARCADE_FIREBASE && UNITY_ANDROID && !UNITY_EDITOR\n') && bridge.trimEnd().endsWith('#endif'), 'Firebase bridge must be fully guarded');
assert.match(bridge, /PocketArcadeAnalytics\.Configure\(sink\)[\s\S]*CheckAndFixDependenciesAsync\(\)\.ContinueWithOnMainThread[\s\S]*sink\.Attach\(DispatchToFirebase\)/, 'Bridge must queue, initialise, then attach');
assert.equal((bridge.match(/FirebaseAnalytics\.LogEvent\(/g) || []).length, 1, 'One Firebase dispatch point');
assert(!/AnalyticsEventNames|\.StartGame\(|\.ExitGame\(|new ActiveTimer|Stopwatch/.test(bridge), 'Bridge must not add event logic or timers');
assert.match(read('PocketArcadeApp.cs'), /DontDestroyOnLoad\(gameObject\);[\s\S]{0,150}ConfigureFirebaseAnalytics\(\);/, 'Firebase sink must be configured first in Awake');
// game_play_time comes from one place only: ExitGame, from the shared session timer.
const core = read('GameAnalyticsModels.cs');
assert.equal((core.match(/Emit\(AnalyticsEventNames\.GamePlayTime/g) || []).length, 1, 'game_play_time must be emitted once, in ExitGame');
assert.match(core, /public bool ExitGame\(string reason\)[\s\S]{0,300}long seconds = Seconds\(_sessionTimer\.Elapsed\(_clock\.Now\)\)/, 'game_play_time must reuse the session timer');
assert.equal((core.match(/new ActiveTimer\(\)/g) || []).length, 2, 'No competing timers: one session timer and one level timer');
for (const model of ['GameAnalyticsModels.cs', 'FirebaseAnalyticsSink.cs'])
  assert(!/using UnityEngine|\?\.|\$"|out var /.test(read(model)), `${model} must stay pure C# 5`);

console.log(`PASS: analytics wiring — ${shared.length} shared hooks, ${hooks} per-game hook kinds across ${Object.keys(games).length} games, Firebase types only in the guarded bridge, one dispatch point. Static check only.`);
