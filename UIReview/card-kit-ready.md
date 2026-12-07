# Card kit ready (2026-11-26)

Compiles (`Tests\Compile-WithoutEditor.ps1` PASS). Files:
- `Assets/Scripts/PocketArcadeApp.ReferenceCardKit.cs` (partial PocketArcadeApp, API below)
- `Assets/Scripts/CardKitView.cs` (`CardKitView` state component), `Assets/Scripts/CardKitDrag.cs` (`CardKitDrag` pointer bridge)
- Sprites: `Assets/Resources/ReferenceUI/Cards/*.png` (49 original APK sprites, new-GUID metas). Load with `Art.ReferenceIcon("Cards/<name>")`.

## Conventions
- **suit 0..3 = clubs, diamonds, hearts, spades** (= `PlayingCard.Suit(card)` in CardBatchModels: `card % 52 / 13`). **rank 0..12 = A,2..10,J,Q,K** (= `PlayingCard.Rank`).
- `x, y` = card **top-left** in the parent's 720-unit reference space (y down, like `Place`). Card pivot is its **centre** (flip/scale in place).
- Height = `width * CardKitAspect` (36.6/26.3 = 1.392, measured from the original settings preview card).
- Style: `CardKitClassic` (static bool, save key `cards.style.v2`; false = Modern = original default). Read when a card is built.

## API (all `private` members of PocketArcadeApp unless noted)
```csharp
public const float CardKitAspect;                       // 1.392
public enum CardKitSlotKind { Tableau, Foundation, FreeCell, Stock }
public static Vector2 CardKitSize(float width);         // (w, w*aspect)
public static Color CardKitTableColor(string id);       // camera colours (light/dark): 58_SOLITAIRE + default #087904/#1B2E1B, 93_FREECELL #095888/#192C37, 109_SPIDERSOLITAIRE #00743A/#2B1519, 109_SPIDERETTE #244E6D/#0D1E2B. Hearts/Spades: pass your own colour if your prefab differs.
public static bool CardKitIsRed(int suit);
public static string CardKitLabel(int suit, int rank);  // "QH"
public static bool CardKitClassic { get; set; }

RectTransform CardKitFace(RectTransform parent, int suit, int rank, bool faceUp, float x, float y, float width, CardKitBack backStyle = CardKitBack.Standard);
        // CardKitBack { Standard, Spider, Spiderette } (Spider variants from SpiderCardVariant / SpideretteCardVariant prefabs)
        // named "Card.<label>", has Image (raycast on) + CardKitView
static void CardKitSetFaceUp(RectTransform card, bool faceUp);
static void CardKitHighlight(RectTransform card, bool on);   // original selection: face #FFFAA5, border #FFFC00
static void CardKitDim(RectTransform card, float brightness); // e.g. .75f for unplayable hand cards
Button CardKitButton(RectTransform card, string name, Action action); // renames card, adds Button (ignored while _animating)
static Vector2 CardKitTopLeft(RectTransform card);
static void CardKitMoveTo(RectTransform card, Vector2 topLeft);
void CardKitFly(RectTransform card, Vector2 toTopLeft, float seconds, Action done);   // original accel curve; MotionInstant => jump + done() synchronously; raises card to top
void CardKitFlip(RectTransform card, bool toFaceUp, float seconds, Action done);       // MotionInstant => instant
void CardKitDraggable(RectTransform card, Func<List<RectTransform>> carry, Action<float,float> drop);
        // carry(): cards travelling together (first = grabbed) or null to refuse; carried cards are highlighted while held; drop(x,y) = grabbed card top-left on release. Taps still go to the Button.
RectTransform CardKitSlot(RectTransform parent, CardKitSlotKind kind, int suit, float x, float y, float width);
        // empty pile placeholders: Tableau #00000019, Foundation/FreeCell #0000003F (+ suit icon #0000002F for Foundation), Stock = green recycle ring
void CardKitSparkle(RectTransform parent, float cx, float cy, Color tint, int count);  // star burst (no-op under MotionInstant)
```
Colours (public static readonly): `CardKitModernRed #FF5F57`, `CardKitModernBlack #283939`, `CardKitClassicRed #B70006`, `CardKitClassicBlack #002140`, `CardKitModernBorder #1F3030`, `CardKitClassicBorder #012140`, `CardKitBackDecal #00C2F0`, `CardKitHighlightFace`, `CardKitHighlightBorder`, `CardKitTableauSlot`, `CardKitTargetSlot`, `CardKitTargetIcon`, `CardKitStockRing #347E4D`.

## Example
```csharp
var layer = Panel(page, Color.clear); Place(layer, 0, 0, 720, ReviewHeight); layer.GetComponent<Image>().raycastTarget = false;
var c = CardKitFace(layer, 2, 11, true, 40, 300, 92);          // queen of hearts
CardKitButton(c, "Hearts.Hand.3", () => play(3));
CardKitFly(c, new Vector2(314, 600), .4f, () => render());
```

## Evidence
`[D]` resources.assets `Card` prefab (`JungleFrog.MichaelShared.CardsOld.CardBaseProperties`): numberSprites Solitaire_Numbers_1..13, suitSprites (Hearts/Diamonds/Clubs/Spades _White + Jack/Queen/King _Head), faceCards Solitaire_{H,D,C,S}{J,Q,K}, highlightColor #FFFAA5, borderHighlightColor #FFFC00, modernColors red #FF5F57 black #283939, classicColors red #B70006 black #002140; back = white + #00C2F0 decal at 0.8 scale; outline #012140.
`[D]` 58_SOLITAIRE_SETTINGS "Choose your style" Modern/Classic preview cards (26.3 x 36.6 outline #1F3030, inner 23.5 x 33.8, glyph positions used above).
`[I]` Corner radius (13% of width) — the sliced sprite's pixels-per-unit multiplier was not decoded.
Standard back has no pattern sprite in the APK (white + cyan inset). Spider / Spiderette use card variants with the same face layout and colours but a coral (#FF5F57) / purple (#8045A4) inset with the `Spider` sprite.

Preview (PIL approximation of the kit layout, our rendering — not an original screenshot): `UIReview/apk-ui-analysis-20261126/card-kit-preview.png` (Modern A♥ 9♠ Q♦ K♣, Classic same, Standard / Spider / Spiderette backs).
