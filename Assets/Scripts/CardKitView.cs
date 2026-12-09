using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // State holder for one card built by PocketArcadeApp.CardKitFace
    // (see PocketArcadeApp.ReferenceCardKit.cs). Suit 0..3 = clubs, diamonds,
    // hearts, spades; rank 0..12 = A..K.
    public sealed class CardKitView : MonoBehaviour
    {
        public int Suit, Rank;
        public bool FaceUp, Highlighted, Classic;
        public Image Border, Front, Back, Decal, Number, SuitSmall, SuitCenter;
        public RectTransform Pips;
        public Color BorderColor, FrontColor = Color.white;
    }
}
