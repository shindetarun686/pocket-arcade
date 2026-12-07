using UnityEngine;

namespace PocketArcade
{
    // Spiderette after the original APK (no recording exists; evidence
    // UIReview/apk-ui-analysis-20261126/109_SPIDERETTE.md). Same controller as
    // Spider with useSingleDeck = 1: one deck, 7 columns (tableau scale 1.36,
    // x +1.0) plus the unlockable 8th, stockpile scale 1.18, camera colour
    // #244E6D (dark #0D1E2B), SpideretteCardVariant backs (purple inset +
    // navy spider), GameInfo description "Like Spider Solitaire, but with just
    // one deck for quicker games!". The screen is RenderReferenceSpiderFamily
    // in PocketArcadeApp.ReferenceSpider.cs; save "spiderette.v2.<tier>".
    public sealed partial class PocketArcadeApp
    {
        private SpiderRefBoard _spideretteRef;
        private const string SpideretteRefKey = "spiderette.v2";

        private void ShowReferenceSpiderette()
        {
            const string id = "109_SPIDERETTE";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SpiderRefBoard.TierCount - 1);
            if (_spideretteRef == null || _spideretteRef.Tier != tier) _spideretteRef = SpiderLoadOrDeal(true, SpideretteRefKey, tier, id);
            RenderReferenceSpiderFamily(true, id, SpideretteRefKey);
        }
    }
}
