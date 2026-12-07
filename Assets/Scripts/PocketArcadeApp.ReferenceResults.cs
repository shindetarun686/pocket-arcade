using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shared result treatment reconstructed from the supplied recordings. It is
    // intentionally presentation-only; callers retain ownership of game state.
    public sealed partial class PocketArcadeApp
    {
        private IEnumerator ShowReferenceCelebration(RectTransform page, int session, string title, Color titleColor,
            Action advance, float holdSeconds)
        {
            yield return Wait(.32f);
            if (session != _screenSession || page == null) yield break;

            var overlay = Panel(page, new Color(44 / 255f, 20 / 255f, 54 / 255f, .58f));
            overlay.name = "Reference.Result";
            Stretch(overlay);
            overlay.GetComponent<Image>().raycastTarget = true;

            var heading = ReviewText(overlay, title, 35, ReviewHeight * .445f, 650, 112, 65, titleColor);
            heading.name = "Reference.Result.Title";
            heading.alignment = TextAnchor.MiddleCenter;
            heading.fontStyle = FontStyle.Bold;

            UiMotion.Fade(overlay, .18f);
            UiMotion.Pop(heading.rectTransform, 0, .25f);
            Art.Sparkle(overlay, new Vector2(360, ReviewHeight * .49f), titleColor, 52, 350);

            yield return Wait(holdSeconds);
            if (session == _screenSession && overlay != null) advance();
        }
    }
}
