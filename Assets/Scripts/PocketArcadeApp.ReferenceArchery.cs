using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Archery (112_ARCHERY2): three rounds of three arrows against a bot or a
    // friend. Gameplay follows the original APK as a guide only (rules, tiers,
    // distances, wind, aim timing, bot settings; see ArcheryRefModels.cs and
    // UIReview/apk-ui-analysis-20261130/112_ARCHERY2.md). Everything visible is
    // our own procedural art and wording.
    // Controls: press anywhere below the header to draw the bow (the view
    // zooms in), drag to steer the crosshair while it sways, let go to shoot.
    // Letting go within 0.3 s cancels; after 2 s a timer ring appears and at
    // 5 s the arrow leaves by itself ([D] timings). Wind is shown top right
    // and pushes the arrow in flight.
    // UI/UX Pro Max checks applied: the whole lower screen is the touch zone
    // (marked by a dashed edge), 96 px header buttons, wind strength told by
    // colour AND number AND chevron count, score pops and ring flashes as hit
    // feedback, a visible timer before the automatic release, one or two
    // animated elements at a time, MotionInstant = reduced motion.
    public sealed partial class PocketArcadeApp
    {
        private const string ArcheryRefModeKey = "archery.ref.v1.mode";

        // Pass 2 (2026-12-01): colours are serialized SpriteRenderer / material / UI values [D].
        private static readonly Color ArcheryRefSky = new Color32(164, 198, 222, 255);        // camera clear colour, SkyMaterial
        private static readonly Color ArcheryRefFloor = new Color32(122, 178, 140, 255);      // FloorMaterial
        private static readonly Color ArcheryRefRed = new Color32(176, 56, 84, 255);        // crosshair bars, player colour
        private static readonly Color ArcheryRefBlue = new Color32(74, 127, 181, 255);       // bot's turn banner, rival colour
        private static readonly Color ArcheryRefGold = new Color32(0xFF, 0xBF, 0x2F, 255);       // HitParticle2x
        private static readonly Color ArcheryRefTimer = new Color32(0xFB, 0x59, 0x51, 255);      // Aim/Circle/Circle
        private static readonly Color ArcheryRefMissInk = new Color32(0x80, 0x80, 0x80, 255);    // _missTextColor
        private static readonly Color ArcheryRefPill = new Color32(245, 242, 234, 240);      // Wind/Background
        private static readonly Color ArcheryRefBannerFill = new Color32(0x46, 0x30, 0x3A, 0xC8);    // BotsTurnText/BackgroundBar
        // _strengthColors: calm / breeze / strong.
        private static readonly Color[] ArcheryRefWindColors = { new Color32(74, 127, 181, 255), new Color32(201, 150, 52, 255), new Color32(176, 56, 84, 255) };
        private const float ArcheryRefBase = 100;   // px per target unit inside the target overlay group
        private const double ArcheryRefCameraBack = 10;   // [D] _cameraDefaultDistance

        private ArcheryRefMatch _archeryRef;
        private ArcheryRefView _archeryRefView;
        private static readonly Dictionary<string, Sprite> ArcheryRefSprites = new Dictionary<string, Sprite>();

        private sealed class ArcheryRefView
        {
            public int Session;
            public RectTransform Page, Scene, Target, Stuck, Flash, Fx, Hud, Crosshair, CrossBars, Bow, String0, String1, Nocked, Flight, Hint, TouchZone, BotBanner;
            public RectTransform WindArrow;
            public RectTransform[] WindChevrons;
            public Image TimerRing;
            public Text WindValue;
            public Text[] Scores;
            public RectTransform[] SceneNodes;
            public Image[] SceneImages;
            public readonly List<RectTransform> Clips = new List<RectTransform>();
            public readonly List<float> ClipDepth = new List<float>();
            public float H, F, BowX, BowY, BowW;
            public double ShownDist, Zoom, LastCam = -1;
            public bool Busy, Aiming, BotAiming;
            public double Hold, AimX, AimY, StartX, StartY;
            public Vector2 Press;
            public float Pull;
            public int ShownRound = -1;
            public float WindPhase;
        }

        // Scene primitives relative to the target centre (x right, y up, z away
        // from the camera), generated from the 112_ARCHERY2 prefab's
        // SpriteRenderer transforms, sizes and colours [D] (scratch scenedump.py).
        // Per row: kind (0 rect, 1 rounded rect, 2 disc, 3 triangle, 4 gradient),
        // x, y, z, width, height, corner radius, ground-clip group (-1 none),
        // part of the target (1) or the landscape (0). Drawn far to near.
        private static readonly float[] ArcheryRefSceneData =
        {
            3, -155.0000f, 108.5112f, 439.0000f, 300.0000f, 233.3333f, 0.0000f, 0, 0,
            3, 161.3999f, 64.0834f, 438.0000f, 225.0000f, 175.0000f, 0.0000f, 0, 0,
            0, 0.0000f, 100.0000f, 434.0000f, 500.0000f, 200.0000f, 0.0000f, -1, 0,
            4, 0.0000f, -1.6999f, 434.0000f, 499.9912f, 3.4000f, 0.0000f, 1, 0,
            3, -14.7000f, 40.7900f, 280.0000f, 135.0000f, 105.0000f, 0.0000f, 2, 0,
            3, 47.0000f, 23.8589f, 280.0000f, 105.0000f, 81.6667f, 0.0000f, 2, 0,
            2, 8.4500f, -0.6800f, 135.0000f, 2.4166f, 2.4166f, 0.0000f, -1, 0,
            2, 10.1000f, -1.5050f, 135.0000f, 2.4166f, 2.4166f, 0.0000f, 3, 0,
            2, 11.4500f, -2.0150f, 135.0000f, 2.1150f, 2.1150f, 0.0000f, 3, 0,
            0, 9.9650f, -2.1050f, 135.0000f, 3.0750f, 2.2200f, 0.0000f, 3, 0,
            2, 6.9500f, -1.2050f, 135.0000f, 2.3550f, 2.3550f, 0.0000f, -1, 0,
            2, 5.6000f, -2.1800f, 135.0000f, 2.4166f, 2.4166f, 0.0000f, 3, 0,
            0, 6.9350f, -2.1050f, 135.0000f, 3.0750f, 2.2200f, 0.0000f, 3, 0,
            2, 12.6500f, -2.8700f, 135.0000f, 1.8000f, 1.8000f, 0.0000f, 3, 0,
            2, 4.2500f, -2.9750f, 135.0000f, 1.8000f, 1.8000f, 0.0000f, 3, 0,
            0, -6.2049f, 0.9763f, 130.0000f, 2.6527f, 7.6030f, 0.0000f, 4, 0,
            0, -24.7176f, 0.4728f, 130.0000f, 2.2990f, 6.5893f, 0.0000f, 5, 0,
            0, 25.8660f, 0.2210f, 130.0000f, 2.1222f, 6.0824f, 0.0000f, 6, 0,
            1, 27.5428f, 2.6400f, 129.9200f, 2.2067f, 2.2948f, 0.3024f, -1, 0,
            1, 24.4436f, 1.4672f, 129.9200f, 2.2067f, 2.2948f, 0.3024f, -1, 0,
            1, -22.9011f, 3.0933f, 129.9133f, 2.3906f, 2.4860f, 0.3276f, -1, 0,
            1, -26.2586f, 1.8228f, 129.9133f, 2.3906f, 2.4860f, 0.3276f, -1, 0,
            1, -4.1090f, 4.0000f, 129.9000f, 2.7584f, 2.8685f, 0.3780f, -1, 0,
            1, -7.9830f, 2.5340f, 129.9000f, 2.7584f, 2.8685f, 0.3780f, -1, 0,
            1, 26.3696f, 5.3372f, 129.8400f, 7.5600f, 4.5648f, 0.4536f, -1, 0,
            1, -24.1721f, 6.0153f, 129.8267f, 8.1900f, 4.9452f, 0.4914f, -1, 0,
            1, -5.5755f, 7.3715f, 129.8000f, 9.4500f, 5.7060f, 0.5670f, -1, 0,
            1, 25.0388f, 5.9792f, 129.6800f, 1.3068f, 0.7920f, 0.2268f, -1, 0,
            1, 27.6740f, 6.3080f, 129.6800f, 2.3904f, 1.4496f, 0.3024f, -1, 0,
            1, -25.6138f, 6.7108f, 129.6533f, 1.4157f, 0.8580f, 0.2457f, -1, 0,
            1, -22.7590f, 7.0670f, 129.6533f, 2.5896f, 1.5704f, 0.3276f, -1, 0,
            1, -7.2390f, 8.1740f, 129.6000f, 1.6335f, 0.9900f, 0.2835f, -1, 0,
            1, -3.9450f, 8.5850f, 129.6000f, 2.9880f, 1.8120f, 0.3780f, -1, 0,
            1, 22.9340f, 3.2840f, 129.6000f, 4.1832f, 2.5272f, 0.4536f, -1, 0,
            1, -27.8940f, 3.7910f, 129.5667f, 4.5318f, 2.7378f, 0.4914f, -1, 0,
            1, 23.3813f, 3.5363f, 129.5200f, 2.8889f, 1.7286f, 0.2268f, -1, 0,
            1, -9.8700f, 4.8050f, 129.5000f, 5.2290f, 3.1590f, 0.5670f, -1, 0,
            1, -27.4094f, 4.0643f, 129.4800f, 3.1297f, 1.8727f, 0.2457f, -1, 0,
            1, -9.3109f, 5.1203f, 129.4000f, 3.6111f, 2.1608f, 0.2835f, -1, 0,
            2, 25.6000f, -1.0400f, 128.2500f, 1.9333f, 1.9333f, 0.0000f, -1, 0,
            2, 26.9200f, -1.7000f, 128.2500f, 1.9333f, 1.9333f, 0.0000f, 7, 0,
            2, 28.0000f, -2.1080f, 128.2500f, 1.6920f, 1.6920f, 0.0000f, 7, 0,
            0, 26.8120f, -2.1800f, 128.2500f, 2.4600f, 1.7760f, 0.0000f, 7, 0,
            2, 24.4000f, -1.4600f, 128.2500f, 1.8840f, 1.8840f, 0.0000f, -1, 0,
            2, 23.3200f, -2.2400f, 128.2500f, 1.9333f, 1.9333f, 0.0000f, 7, 0,
            0, 24.3880f, -2.1800f, 128.2500f, 2.4600f, 1.7760f, 0.0000f, 7, 0,
            2, 28.9600f, -2.7920f, 128.2500f, 1.4400f, 1.4400f, 0.0000f, 7, 0,
            2, 22.2400f, -2.8760f, 128.2500f, 1.4400f, 1.4400f, 0.0000f, 7, 0,
            0, 0.0000f, 100.0000f, 123.3000f, 500.0000f, 200.0000f, 0.0000f, -1, 0,
            4, 0.0000f, -1.6999f, 123.3000f, 499.9912f, 3.4000f, 0.0000f, 8, 0,
            0, -43.1923f, 1.4798f, 118.1000f, 3.0064f, 8.6167f, 0.0000f, 9, 0,
            1, -40.8169f, 4.9067f, 117.9867f, 3.1262f, 3.2509f, 0.4284f, -1, 0,
            1, -45.2074f, 3.2452f, 117.9867f, 3.1262f, 3.2509f, 0.4284f, -1, 0,
            1, -42.4789f, 8.7277f, 117.8734f, 10.7100f, 6.4668f, 0.6426f, -1, 0,
            1, -44.3642f, 9.6372f, 117.6467f, 1.8513f, 1.1220f, 0.3213f, -1, 0,
            1, -40.6310f, 10.1030f, 117.6467f, 3.3864f, 2.0536f, 0.4284f, -1, 0,
            1, -47.3460f, 5.8190f, 117.5334f, 5.9262f, 3.5802f, 0.6426f, -1, 0,
            1, -46.7123f, 6.1764f, 117.4200f, 4.0926f, 2.4489f, 0.3213f, -1, 0,
            2, -46.4000f, -0.6800f, 116.3000f, 2.4166f, 2.4166f, 0.0000f, -1, 0,
            2, -44.7500f, -1.5050f, 116.3000f, 2.4166f, 2.4166f, 0.0000f, 10, 0,
            2, -43.4000f, -2.0150f, 116.3000f, 2.1150f, 2.1150f, 0.0000f, 10, 0,
            0, -44.8850f, -2.1050f, 116.3000f, 3.0750f, 2.2200f, 0.0000f, 10, 0,
            2, -47.9000f, -1.2050f, 116.3000f, 2.3550f, 2.3550f, 0.0000f, -1, 0,
            2, -49.2500f, -2.1800f, 116.3000f, 2.4166f, 2.4166f, 0.0000f, 10, 0,
            0, -47.9150f, -2.1050f, 116.3000f, 3.0750f, 2.2200f, 0.0000f, 10, 0,
            2, -42.2000f, -2.8700f, 116.3000f, 1.8000f, 1.8000f, 0.0000f, 10, 0,
            2, -50.6000f, -2.9750f, 116.3000f, 1.8000f, 1.8000f, 0.0000f, 10, 0,
            0, 44.9077f, 1.4798f, 114.1000f, 3.0064f, 8.6167f, 0.0000f, 11, 0,
            1, 47.2831f, 4.9067f, 113.9867f, 3.1262f, 3.2509f, 0.4284f, -1, 0,
            1, 42.8926f, 3.2452f, 113.9867f, 3.1262f, 3.2509f, 0.4284f, -1, 0,
            1, 45.6211f, 8.7277f, 113.8734f, 10.7100f, 6.4668f, 0.6426f, -1, 0,
            1, 43.7358f, 9.6372f, 113.6467f, 1.8513f, 1.1220f, 0.3213f, -1, 0,
            1, 47.4690f, 10.1030f, 113.6467f, 3.3864f, 2.0536f, 0.4284f, -1, 0,
            1, 40.7540f, 5.8190f, 113.5334f, 5.9262f, 3.5802f, 0.6426f, -1, 0,
            1, 41.3877f, 6.1764f, 113.4200f, 4.0926f, 2.4489f, 0.3213f, -1, 0,
            2, 44.6000f, -0.6800f, 112.3000f, 2.4166f, 2.4166f, 0.0000f, -1, 0,
            2, 46.2500f, -1.5050f, 112.3000f, 2.4166f, 2.4166f, 0.0000f, 12, 0,
            2, 47.6000f, -2.0150f, 112.3000f, 2.1150f, 2.1150f, 0.0000f, 12, 0,
            0, 46.1150f, -2.1050f, 112.3000f, 3.0750f, 2.2200f, 0.0000f, 12, 0,
            2, 43.1000f, -1.2050f, 112.3000f, 2.3550f, 2.3550f, 0.0000f, -1, 0,
            2, 41.7500f, -2.1800f, 112.3000f, 2.4166f, 2.4166f, 0.0000f, 12, 0,
            0, 43.0850f, -2.1050f, 112.3000f, 3.0750f, 2.2200f, 0.0000f, 12, 0,
            2, 48.8000f, -2.8700f, 112.3000f, 1.8000f, 1.8000f, 0.0000f, 12, 0,
            2, 40.4000f, -2.9750f, 112.3000f, 1.8000f, 1.8000f, 0.0000f, 12, 0,
            2, -8.6800f, -0.3200f, 100.0000f, 2.9000f, 2.9000f, 0.0000f, -1, 0,
            2, -6.7000f, -1.3100f, 100.0000f, 2.9000f, 2.9000f, 0.0000f, 3, 0,
            2, -5.0800f, -1.9220f, 100.0000f, 2.5380f, 2.5380f, 0.0000f, 3, 0,
            0, -6.8620f, -2.0300f, 100.0000f, 3.6900f, 2.6640f, 0.0000f, 3, 0,
            2, -10.4800f, -0.9500f, 100.0000f, 2.8260f, 2.8260f, 0.0000f, -1, 0,
            2, -12.1000f, -2.1200f, 100.0000f, 2.9000f, 2.9000f, 0.0000f, 3, 0,
            0, -10.4980f, -2.0300f, 100.0000f, 3.6900f, 2.6640f, 0.0000f, 3, 0,
            2, -3.6400f, -2.9480f, 100.0000f, 2.1600f, 2.1600f, 0.0000f, 3, 0,
            2, -13.7200f, -3.0740f, 100.0000f, 2.1600f, 2.1600f, 0.0000f, 3, 0,
            2, -27.2100f, -1.0400f, 100.0000f, 1.9333f, 1.9333f, 0.0000f, -1, 0,
            2, -25.8900f, -1.7000f, 100.0000f, 1.9333f, 1.9333f, 0.0000f, 13, 0,
            2, -24.8100f, -2.1080f, 100.0000f, 1.6920f, 1.6920f, 0.0000f, 13, 0,
            0, -25.9980f, -2.1800f, 100.0000f, 2.4600f, 1.7760f, 0.0000f, 13, 0,
            2, -28.4100f, -1.4600f, 100.0000f, 1.8840f, 1.8840f, 0.0000f, -1, 0,
            2, -29.4900f, -2.2400f, 100.0000f, 1.9333f, 1.9333f, 0.0000f, 13, 0,
            0, -28.4220f, -2.1800f, 100.0000f, 2.4600f, 1.7760f, 0.0000f, 13, 0,
            2, -23.8500f, -2.7920f, 100.0000f, 1.4400f, 1.4400f, 0.0000f, 13, 0,
            2, -30.5700f, -2.8760f, 100.0000f, 1.4400f, 1.4400f, 0.0000f, 13, 0,
            0, 5.7141f, 1.7315f, 95.0000f, 3.1832f, 9.1236f, 0.0000f, 4, 0,
            1, 8.2292f, 5.3600f, 94.8800f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, 3.5804f, 3.6008f, 94.8800f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, 6.4694f, 9.4058f, 94.7600f, 11.3400f, 6.8472f, 0.6804f, -1, 0,
            1, 4.4732f, 10.3688f, 94.5200f, 1.9602f, 1.1880f, 0.3402f, -1, 0,
            1, 8.4260f, 10.8620f, 94.5200f, 3.5856f, 2.1744f, 0.4536f, -1, 0,
            1, 1.3160f, 6.3260f, 94.4000f, 6.2748f, 3.7908f, 0.6804f, -1, 0,
            1, 1.9870f, 6.7044f, 94.2800f, 4.3334f, 2.5929f, 0.3402f, -1, 0,
            0, 0.0000f, 100.0000f, 90.0000f, 500.0000f, 200.0000f, 0.0000f, -1, 0,
            4, 0.0000f, -1.6999f, 90.0000f, 499.9912f, 3.4000f, 0.0000f, 14, 0,
            2, 8.4600f, -0.0800f, 88.6700f, 3.2222f, 3.2222f, 0.0000f, -1, 0,
            2, 10.6600f, -1.1800f, 88.6700f, 3.2222f, 3.2222f, 0.0000f, 15, 0,
            2, 12.4600f, -1.8600f, 88.6700f, 2.8200f, 2.8200f, 0.0000f, 15, 0,
            0, 10.4800f, -1.9800f, 88.6700f, 4.1000f, 2.9600f, 0.0000f, 15, 0,
            2, 6.4600f, -0.7800f, 88.6700f, 3.1400f, 3.1400f, 0.0000f, -1, 0,
            2, 4.6600f, -2.0800f, 88.6700f, 3.2222f, 3.2222f, 0.0000f, 15, 0,
            0, 6.4400f, -1.9800f, 88.6700f, 4.1000f, 2.9600f, 0.0000f, 15, 0,
            2, 14.0600f, -3.0000f, 88.6700f, 2.4000f, 2.4000f, 0.0000f, 15, 0,
            2, 2.8600f, -3.1400f, 88.6700f, 2.4000f, 2.4000f, 0.0000f, 15, 0,
            0, -55.4859f, 1.7315f, 75.5000f, 3.1832f, 9.1236f, 0.0000f, 16, 0,
            1, -52.9708f, 5.3600f, 75.4000f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, -57.6196f, 3.6008f, 75.4000f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, -54.7306f, 9.4058f, 75.3000f, 11.3400f, 6.8472f, 0.6804f, -1, 0,
            1, -56.7268f, 10.3688f, 75.1000f, 1.9602f, 1.1880f, 0.3402f, -1, 0,
            1, -52.7740f, 10.8620f, 75.1000f, 3.5856f, 2.1744f, 0.4536f, -1, 0,
            1, -59.8840f, 6.3260f, 75.0000f, 6.2748f, 3.7908f, 0.6804f, -1, 0,
            1, -59.2130f, 6.7044f, 74.9000f, 4.3334f, 2.5929f, 0.3402f, -1, 0,
            2, -56.8000f, -0.2000f, 69.6000f, 3.0611f, 3.0611f, 0.0000f, -1, 0,
            2, -54.7100f, -1.2450f, 69.6000f, 3.0611f, 3.0611f, 0.0000f, 17, 0,
            2, -53.0000f, -1.8910f, 69.6000f, 2.6790f, 2.6790f, 0.0000f, 17, 0,
            0, -54.8810f, -2.0050f, 69.6000f, 3.8950f, 2.8120f, 0.0000f, 17, 0,
            2, -58.7000f, -0.8650f, 69.6000f, 2.9830f, 2.9830f, 0.0000f, -1, 0,
            2, -60.4100f, -2.1000f, 69.6000f, 3.0611f, 3.0611f, 0.0000f, 17, 0,
            0, -58.7190f, -2.0050f, 69.6000f, 3.8950f, 2.8120f, 0.0000f, 17, 0,
            2, -51.4800f, -2.9740f, 69.6000f, 2.2800f, 2.2800f, 0.0000f, 17, 0,
            2, -62.1200f, -3.1070f, 69.6000f, 2.2800f, 2.2800f, 0.0000f, 17, 0,
            0, 17.0141f, 1.7315f, 60.0000f, 3.1832f, 9.1236f, 0.0000f, 18, 0,
            1, 19.5292f, 5.3600f, 59.9000f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, 14.8804f, 3.6008f, 59.9000f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, 17.7694f, 9.4058f, 59.8000f, 11.3400f, 6.8472f, 0.6804f, -1, 0,
            1, 15.7732f, 10.3688f, 59.6000f, 1.9602f, 1.1880f, 0.3402f, -1, 0,
            1, 19.7260f, 10.8620f, 59.6000f, 3.5856f, 2.1744f, 0.4536f, -1, 0,
            1, 12.6160f, 6.3260f, 59.5000f, 6.2748f, 3.7908f, 0.6804f, -1, 0,
            1, 13.2870f, 6.7044f, 59.4000f, 4.3334f, 2.5929f, 0.3402f, -1, 0,
            2, 15.5000f, -0.0800f, 55.0000f, 3.2222f, 3.2222f, 0.0000f, -1, 0,
            2, 17.7000f, -1.1800f, 55.0000f, 3.2222f, 3.2222f, 0.0000f, 15, 0,
            2, 19.5000f, -1.8600f, 55.0000f, 2.8200f, 2.8200f, 0.0000f, 15, 0,
            0, 17.5200f, -1.9800f, 55.0000f, 4.1000f, 2.9600f, 0.0000f, 15, 0,
            2, 13.5000f, -0.7800f, 55.0000f, 3.1400f, 3.1400f, 0.0000f, -1, 0,
            2, 11.7000f, -2.0800f, 55.0000f, 3.2222f, 3.2222f, 0.0000f, 15, 0,
            0, 13.4800f, -1.9800f, 55.0000f, 4.1000f, 2.9600f, 0.0000f, 15, 0,
            2, 21.1000f, -3.0000f, 55.0000f, 2.4000f, 2.4000f, 0.0000f, 15, 0,
            2, 9.9000f, -3.1400f, 55.0000f, 2.4000f, 2.4000f, 0.0000f, 15, 0,
            0, 0.0000f, 100.0000f, 50.0000f, 500.0000f, 200.0000f, 0.0000f, -1, 0,
            4, 0.0000f, -1.6999f, 50.0000f, 499.9912f, 3.4000f, 0.0000f, 19, 0,
            0, 33.2141f, 1.7315f, 35.4000f, 3.1832f, 9.1236f, 0.0000f, 20, 0,
            0, -34.4859f, 1.7315f, 35.4000f, 3.1832f, 9.1236f, 0.0000f, 21, 0,
            1, 35.7292f, 5.3600f, 35.3100f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, 31.0804f, 3.6008f, 35.3100f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, -31.9708f, 5.3600f, 35.3100f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, -36.6196f, 3.6008f, 35.3100f, 3.3101f, 3.4422f, 0.4536f, -1, 0,
            1, 33.9694f, 9.4058f, 35.2200f, 11.3400f, 6.8472f, 0.6804f, -1, 0,
            1, -33.7306f, 9.4058f, 35.2200f, 11.3400f, 6.8472f, 0.6804f, -1, 0,
            1, 31.9732f, 10.3688f, 35.0400f, 1.9602f, 1.1880f, 0.3402f, -1, 0,
            1, 35.9260f, 10.8620f, 35.0400f, 3.5856f, 2.1744f, 0.4536f, -1, 0,
            1, -35.7268f, 10.3688f, 35.0400f, 1.9602f, 1.1880f, 0.3402f, -1, 0,
            1, -31.7740f, 10.8620f, 35.0400f, 3.5856f, 2.1744f, 0.4536f, -1, 0,
            1, 28.8160f, 6.3260f, 34.9500f, 6.2748f, 3.7908f, 0.6804f, -1, 0,
            1, -38.8840f, 6.3260f, 34.9500f, 6.2748f, 3.7908f, 0.6804f, -1, 0,
            1, 29.4870f, 6.7044f, 34.8600f, 4.3334f, 2.5929f, 0.3402f, -1, 0,
            1, -38.2130f, 6.7044f, 34.8600f, 4.3334f, 2.5929f, 0.3402f, -1, 0,
            2, 34.1000f, -0.6800f, 31.8000f, 2.4166f, 2.4166f, 0.0000f, -1, 0,
            2, 35.7500f, -1.5050f, 31.8000f, 2.4166f, 2.4166f, 0.0000f, 22, 0,
            2, 37.1000f, -2.0150f, 31.8000f, 2.1150f, 2.1150f, 0.0000f, 22, 0,
            0, 35.6150f, -2.1050f, 31.8000f, 3.0750f, 2.2200f, 0.0000f, 22, 0,
            2, 32.6000f, -1.2050f, 31.8000f, 2.3550f, 2.3550f, 0.0000f, -1, 0,
            2, 31.2500f, -2.1800f, 31.8000f, 2.4166f, 2.4166f, 0.0000f, 22, 0,
            0, 32.5850f, -2.1050f, 31.8000f, 3.0750f, 2.2200f, 0.0000f, 22, 0,
            2, 38.3000f, -2.8700f, 31.8000f, 1.8000f, 1.8000f, 0.0000f, 22, 0,
            2, 29.9000f, -2.9750f, 31.8000f, 1.8000f, 1.8000f, 0.0000f, 22, 0,
            2, -33.3000f, -0.9200f, 31.8000f, 2.0944f, 2.0944f, 0.0000f, -1, 0,
            2, -31.8700f, -1.6350f, 31.8000f, 2.0944f, 2.0944f, 0.0000f, 23, 0,
            2, -30.7000f, -2.0770f, 31.8000f, 1.8330f, 1.8330f, 0.0000f, 23, 0,
            0, -31.9870f, -2.1550f, 31.8000f, 2.6650f, 1.9240f, 0.0000f, 23, 0,
            2, -34.6000f, -1.3750f, 31.8000f, 2.0410f, 2.0410f, 0.0000f, -1, 0,
            2, -35.7700f, -2.2200f, 31.8000f, 2.0944f, 2.0944f, 0.0000f, 23, 0,
            0, -34.6130f, -2.1550f, 31.8000f, 2.6650f, 1.9240f, 0.0000f, 23, 0,
            2, -29.6600f, -2.8180f, 31.8000f, 1.5600f, 1.5600f, 0.0000f, 23, 0,
            2, -36.9400f, -2.9090f, 31.8000f, 1.5600f, 1.5600f, 0.0000f, 23, 0,
            2, -19.2000f, -0.0800f, 25.0000f, 3.2222f, 3.2222f, 0.0000f, -1, 0,
            2, -17.0000f, -1.1800f, 25.0000f, 3.2222f, 3.2222f, 0.0000f, 24, 0,
            2, -15.2000f, -1.8600f, 25.0000f, 2.8200f, 2.8200f, 0.0000f, 24, 0,
            0, -17.1800f, -1.9800f, 25.0000f, 4.1000f, 2.9600f, 0.0000f, 24, 0,
            2, -21.2000f, -0.7800f, 25.0000f, 3.1400f, 3.1400f, 0.0000f, -1, 0,
            2, -23.0000f, -2.0800f, 25.0000f, 3.2222f, 3.2222f, 0.0000f, 24, 0,
            0, -21.2200f, -1.9800f, 25.0000f, 4.1000f, 2.9600f, 0.0000f, 24, 0,
            2, -13.6000f, -3.0000f, 25.0000f, 2.4000f, 2.4000f, 0.0000f, 24, 0,
            2, -24.8000f, -3.1400f, 25.0000f, 2.4000f, 2.4000f, 0.0000f, 24, 0,
            0, -12.1832f, 2.2350f, 21.4000f, 3.5369f, 10.1373f, 0.0000f, 25, 0,
            1, -9.3886f, 6.2666f, 21.3000f, 3.6778f, 3.8246f, 0.5040f, -1, 0,
            1, -14.5540f, 4.3120f, 21.3000f, 3.6778f, 3.8246f, 0.5040f, -1, 0,
            1, -11.3440f, 10.7620f, 21.2000f, 12.6000f, 7.6080f, 0.7560f, -1, 0,
            1, -13.5620f, 11.8320f, 21.0000f, 2.1780f, 1.3200f, 0.3780f, -1, 0,
            1, -9.1700f, 12.3800f, 21.0000f, 3.9840f, 2.4160f, 0.5040f, -1, 0,
            1, -17.0700f, 7.3400f, 20.9000f, 6.9720f, 4.2120f, 0.7560f, -1, 0,
            1, -16.3245f, 7.7604f, 20.8000f, 4.8149f, 2.8810f, 0.3780f, -1, 0,
            2, 18.5000f, -0.6800f, 20.0000f, 2.4166f, 2.4166f, 0.0000f, -1, 0,
            2, 20.1500f, -1.5050f, 20.0000f, 2.4166f, 2.4166f, 0.0000f, 24, 0,
            2, 21.5000f, -2.0150f, 20.0000f, 2.1150f, 2.1150f, 0.0000f, 24, 0,
            0, 20.0150f, -2.1050f, 20.0000f, 3.0750f, 2.2200f, 0.0000f, 24, 0,
            2, 17.0000f, -1.2050f, 20.0000f, 2.3550f, 2.3550f, 0.0000f, -1, 0,
            2, 15.6500f, -2.1800f, 20.0000f, 2.4166f, 2.4166f, 0.0000f, 24, 0,
            0, 16.9850f, -2.1050f, 20.0000f, 3.0750f, 2.2200f, 0.0000f, 24, 0,
            2, 22.7000f, -2.8700f, 20.0000f, 1.8000f, 1.8000f, 0.0000f, 24, 0,
            2, 14.3000f, -2.9750f, 20.0000f, 1.8000f, 1.8000f, 0.0000f, 24, 0,
            0, 37.5331f, 2.2350f, 15.9000f, 3.7138f, 10.1373f, 0.0000f, 26, 0,
            1, 40.4674f, 6.2666f, 15.8000f, 3.8617f, 3.8246f, 0.5292f, -1, 0,
            1, 35.0438f, 4.3120f, 15.8000f, 3.8617f, 3.8246f, 0.5292f, -1, 0,
            1, 38.4143f, 10.7620f, 15.7000f, 13.2300f, 7.6080f, 0.7938f, -1, 0,
            1, 36.0854f, 11.8320f, 15.5000f, 2.2869f, 1.3200f, 0.3969f, -1, 0,
            1, 40.6970f, 12.3800f, 15.5000f, 4.1832f, 2.4160f, 0.5292f, -1, 0,
            1, 32.4020f, 7.3400f, 15.4000f, 7.3206f, 4.2120f, 0.7938f, -1, 0,
            2, -9.3000f, -0.0800f, 15.3900f, 3.2222f, 3.2222f, 0.0000f, -1, 0,
            2, -7.1000f, -1.1800f, 15.3900f, 3.2222f, 3.2222f, 0.0000f, 24, 0,
            2, -5.3000f, -1.8600f, 15.3900f, 2.8200f, 2.8200f, 0.0000f, 24, 0,
            0, -7.2800f, -1.9800f, 15.3900f, 4.1000f, 2.9600f, 0.0000f, 24, 0,
            2, -11.3000f, -0.7800f, 15.3900f, 3.1400f, 3.1400f, 0.0000f, -1, 0,
            2, -13.1000f, -2.0800f, 15.3900f, 3.2222f, 3.2222f, 0.0000f, 24, 0,
            0, -11.3200f, -1.9800f, 15.3900f, 4.1000f, 2.9600f, 0.0000f, 24, 0,
            2, -3.7000f, -3.0000f, 15.3900f, 2.4000f, 2.4000f, 0.0000f, 24, 0,
            2, -14.9000f, -3.1400f, 15.3900f, 2.4000f, 2.4000f, 0.0000f, 24, 0,
            1, 33.1848f, 7.7604f, 15.3000f, 5.0556f, 2.8810f, 0.3969f, -1, 0,
            2, 37.8000f, -0.0800f, 12.8500f, 3.2222f, 3.2222f, 0.0000f, -1, 0,
            2, 40.0000f, -1.1800f, 12.8500f, 3.2222f, 3.2222f, 0.0000f, 27, 0,
            2, 41.8000f, -1.8600f, 12.8500f, 2.8200f, 2.8200f, 0.0000f, 27, 0,
            0, 39.8200f, -1.9800f, 12.8500f, 4.1000f, 2.9600f, 0.0000f, 27, 0,
            2, 35.8000f, -0.7800f, 12.8500f, 3.1400f, 3.1400f, 0.0000f, -1, 0,
            2, 34.0000f, -2.0800f, 12.8500f, 3.2222f, 3.2222f, 0.0000f, 27, 0,
            0, 35.7800f, -1.9800f, 12.8500f, 4.1000f, 2.9600f, 0.0000f, 27, 0,
            2, 43.4000f, -3.0000f, 12.8500f, 2.4000f, 2.4000f, 0.0000f, 27, 0,
            2, 32.2000f, -3.1400f, 12.8500f, 2.4000f, 2.4000f, 0.0000f, 27, 0,
            1, -1.3500f, -2.0730f, 0.2000f, 0.4545f, 0.8365f, 0.1285f, -1, 1,
            1, -1.3500f, -2.0730f, 0.2000f, 0.3750f, 0.7500f, 0.0945f, -1, 1,
            0, -1.3500f, -1.9230f, 0.2000f, 0.3720f, 0.3000f, 0.0000f, -1, 1,
            1, 1.3500f, -2.0730f, 0.2000f, 0.4545f, 0.8365f, 0.1285f, -1, 1,
            1, 1.3500f, -2.0730f, 0.2000f, 0.3750f, 0.7500f, 0.0945f, -1, 1,
            0, 1.3500f, -1.9230f, 0.2000f, 0.3720f, 0.3000f, 0.0000f, -1, 1,
            1, 0.0000f, 0.0000f, 0.1000f, 3.6984f, 3.6984f, 0.2230f, -1, 1,
            1, 0.0000f, 0.0000f, 0.1000f, 3.6000f, 3.6000f, 0.1890f, -1, 1,
            0, -1.4400f, 0.0000f, 0.1000f, 0.3600f, 3.5940f, 0.0000f, -1, 1,
            0, -0.7200f, 0.0000f, 0.1000f, 0.3600f, 3.5940f, 0.0000f, -1, 1,
            0, 0.0000f, 0.0000f, 0.1000f, 0.3600f, 3.5940f, 0.0000f, -1, 1,
            0, 0.7200f, 0.0000f, 0.1000f, 0.3600f, 3.5940f, 0.0000f, -1, 1,
            0, 1.4400f, 0.0000f, 0.1000f, 0.3600f, 3.5940f, 0.0000f, -1, 1,
            2, 0.0600f, -0.0600f, 0.0000f, 3.1334f, 3.1334f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 3.1027f, 3.1027f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 3.0413f, 3.0413f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 2.7662f, 2.7662f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 2.7419f, 2.7419f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 2.4576f, 2.4576f, 0.0000f, -1, 1,
            2, -0.0055f, -0.0054f, 0.0000f, 2.4160f, 2.4160f, 0.0000f, -1, 1,
            2, -0.0055f, -0.0054f, 0.0000f, 2.1422f, 2.1422f, 0.0000f, -1, 1,
            2, -0.0055f, -0.0054f, 0.0000f, 2.1206f, 2.1206f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 1.8432f, 1.8432f, 0.0000f, -1, 1,
            2, -0.0043f, -0.0042f, 0.0000f, 1.8040f, 1.8040f, 0.0000f, -1, 1,
            2, -0.0043f, -0.0042f, 0.0000f, 1.5162f, 1.5162f, 0.0000f, -1, 1,
            2, -0.0043f, -0.0042f, 0.0000f, 1.4959f, 1.4959f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 1.2288f, 1.2288f, 0.0000f, -1, 1,
            2, -0.0033f, -0.0032f, 0.0000f, 1.1917f, 1.1917f, 0.0000f, -1, 1,
            2, -0.0033f, -0.0032f, 0.0000f, 0.9127f, 0.9127f, 0.0000f, -1, 1,
            2, -0.0033f, -0.0032f, 0.0000f, 0.8910f, 0.8910f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 0.6144f, 0.6144f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 0.5709f, 0.5709f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 0.3118f, 0.3118f, 0.0000f, -1, 1,
            2, 0.0000f, 0.0000f, 0.0000f, 0.2899f, 0.2899f, 0.0000f, -1, 1,
        };
        private static readonly uint[] ArcheryRefSceneColors =
        {
            0x53C8D4FFU, 0x53C8D4FFU, 0xD8FDFD32U, 0xD8FDFD32U, 0x53C8D4FFU, 0x53C8D4FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0xA95A3FFFU,
            0xA95A3FFFU, 0xA95A3FFFU, 0xA95A40FFU, 0xA95A40FFU, 0xA95A40FFU, 0xA95A40FFU, 0xA95A40FFU, 0xA95A40FFU,
            0x32B744FFU, 0x32B744FFU, 0x32B744FFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x76CA3EFFU,
            0x76CA3EFFU, 0x31B745FFU, 0x31B745FFU, 0x76CA3EFFU, 0x31B745FFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0xD8FDFD32U, 0xD8FDFD32U, 0xA95A3FFFU, 0xA95A40FFU, 0xA95A40FFU, 0x32B744FFU, 0x76CA3EFFU, 0x76CA3EFFU,
            0x31B745FFU, 0x76CA3EFFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0xA95A3FFFU, 0xA95A40FFU, 0xA95A40FFU, 0x32B744FFU, 0x76CA3EFFU,
            0x76CA3EFFU, 0x31B745FFU, 0x76CA3EFFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0xA95A3FFFU, 0xA95A40FFU,
            0xA95A40FFU, 0x32B744FFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x31B745FFU, 0x76CA3EFFU, 0xD8FDFD32U, 0xD8FDFD32U,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0xA95A3FFFU, 0xA95A40FFU, 0xA95A40FFU, 0x32B744FFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x31B745FFU,
            0x76CA3EFFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0xA95A3FFFU, 0xA95A40FFU, 0xA95A40FFU, 0x32B744FFU, 0x76CA3EFFU, 0x76CA3EFFU,
            0x31B745FFU, 0x76CA3EFFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0xD8FDFD32U, 0xD8FDFD32U, 0xA95A3FFFU, 0xA95A3FFFU, 0xA95A40FFU,
            0xA95A40FFU, 0xA95A40FFU, 0xA95A40FFU, 0x32B744FFU, 0x32B744FFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x76CA3EFFU,
            0x76CA3EFFU, 0x31B745FFU, 0x31B745FFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0xA95A3FFFU, 0xA95A40FFU, 0xA95A40FFU, 0x32B744FFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x31B745FFU, 0x76CA3EFFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0xA95A3FFFU, 0xA95A40FFU, 0xA95A40FFU, 0x32B744FFU, 0x76CA3EFFU, 0x76CA3EFFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x76CA3EFFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x31B745FFU,
            0x31B745FFU, 0x31B745FFU, 0x31B745FFU, 0x000000FFU, 0xA95A40FFU, 0x7F4330FFU, 0x000000FFU, 0xA95A40FFU,
            0x7F4330FFU, 0x000000FFU, 0x934A32FFU, 0xA95A40FFU, 0xA95A40FFU, 0xA95A40FFU, 0xA95A40FFU, 0xA95A40FFU,
            0x00000040U, 0x000000FFU, 0xE9E3DBFFU, 0x34383D3FU, 0xE9E3DBFFU, 0x000000FFU, 0x36465CFFU, 0x2222226EU,
            0x36465CFFU, 0x000000FFU, 0x00C5ECFFU, 0x27A1B9FFU, 0x00C5ECFFU, 0x000000FFU, 0xEF5545FFU, 0xCA3B2BFFU,
            0xEF5545FFU, 0x000000FFU, 0xFFCB5CFFU, 0xE0A82FFFU, 0xFFCB5CFFU,
        };
        private const int ArcheryRefSceneStride = 9, ArcheryRefSceneClipGroups = 28;

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceArcheryMode(bool vsBot) { SaveStore.SetInt(ArcheryRefModeKey, vsBot ? 1 : 0); }

        private static string ArcheryRefKey(int tier, bool vsBot) { return vsBot ? "archery.ref.v1." + tier : "archery.ref.v1.friend"; }
        private static int ArcheryRefSeed() { return SaveStore.UsesIsolatedTestStorage ? 11212 : Environment.TickCount; }

        private ArcheryRefMatch ArcheryRefLoad(int tier, bool vsBot)
        {
            ArcheryRefMatch m = null;
            if (_archeryRef != null && _archeryRef.VsBot == vsBot && (_archeryRef.Tier == tier || !vsBot)) m = _archeryRef;
            else
            {
                try { var save = SaveStore.Load<ArcheryRefSave>(ArcheryRefKey(tier, vsBot)); if (save != null) m = ArcheryRefMatch.FromSave(save); }
                catch (ArgumentException) { m = null; }
                if (m != null && m.VsBot != vsBot) m = null;
            }
            if (m == null) m = ArcheryRefMatch.New(tier, vsBot, 0, ArcheryRefSeed());
            if (m.Over) m = m.Rematch();
            _archeryRef = m;
            ArcheryRefStore();
            return m;
        }

        private void ArcheryRefStore()
        {
            if (_archeryRef == null) return;
            SaveStore.Write(ArcheryRefKey(_archeryRef.Tier, _archeryRef.VsBot), _archeryRef.ToSave());
        }

        // ---- procedural art (own drawings) ----

        private static Sprite ArcheryRefSprite(string key, int w, int h, Func<float, float, Color> shade)
        {
            Sprite cached;
            if (ArcheryRefSprites.TryGetValue(key, out cached) && cached != null) return cached;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.name = "Archery " + key; texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color sum = new Color(0, 0, 0, 0);
                    for (int s = 0; s < 4; s++)
                    {
                        float u = ((x + .25f + .5f * (s & 1)) / w) * 2 - 1, v = ((y + .25f + .5f * (s >> 1)) / h) * 2 - 1;
                        Color c = shade(u, v);
                        sum.r += c.r * c.a; sum.g += c.g * c.a; sum.b += c.b * c.a; sum.a += c.a;
                    }
                    pixels[y * w + x] = sum.a <= 0 ? new Color32(0, 0, 0, 0) : (Color32)new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / 4);
                }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100);
            ArcheryRefSprites[key] = sprite;
            return sprite;
        }

        // Vertical fade, opaque at the top (the fog / banner gradient shape). Own pixels.
        private static Sprite ArcheryRefGradientSprite()
        {
            return ArcheryRefSprite("gradient", 4, 128, (u, v) => new Color(1, 1, 1, Mathf.Clamp01((v + 1) / 2)));
        }

        // Isosceles triangle, apex top centre (the mountain shape). Own pixels.
        private static Sprite ArcheryRefTriangleSprite()
        {
            return ArcheryRefSprite("triangle", 256, 256, (u, v) =>
            {
                float t = (1 - v) / 2;                       // 0 at the apex, 1 at the base
                return new Color(1, 1, 1, Mathf.Clamp01((t - Mathf.Abs(u)) * 128) * Mathf.Clamp01((v + 1) * 128));
            });
        }

        private static Sprite ArcheryRefSoftSprite()
        {
            return ArcheryRefSprite("soft", 64, 64, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return new Color(1, 1, 1, Mathf.Clamp01(1 - r) * Mathf.Clamp01(1 - r));
            });
        }

        private static Sprite ArcheryRefRingSprite(float inner)
        {
            return ArcheryRefSprite("ring" + inner.ToString("0.00"), 128, 128, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return new Color(1, 1, 1, Mathf.Clamp01((1 - r) * 50) * Mathf.Clamp01((r - inner) * 50));
            });
        }

        // Bow seen from above: an arc bulging toward the target, grip wrap in the middle.
        private static Sprite ArcheryRefBowSprite()
        {
            return ArcheryRefSprite("bow", 512, 256, (u, v) =>
            {
                float y = v * .5f;                                    // sprite is 2:1, keep the arc round
                float cx = 0, cy = -.9f, outer = 1.35f;
                float dx = u - cx, dy = y - cy, r = Mathf.Sqrt(dx * dx + dy * dy);
                float taper = Mathf.Lerp(.11f, .045f, Mathf.Abs(u));
                if (Mathf.Abs(u) > .96f || r > outer || r < outer - taper) return new Color(0, 0, 0, 0);
                float edge = Mathf.Clamp01((outer - r) * 160) * Mathf.Clamp01((r - (outer - taper)) * 160);
                // White limb (tinted with the shooter's colour) inside a black outline.
                float inset = Mathf.Min(r - (outer - taper), outer - r);
                Color c = inset < .018f || Mathf.Abs(u) > .93f ? Color.black : Color.white;
                if (Mathf.Abs(u) < .1f && inset >= .018f) c = new Color(.2f, .2f, .2f);
                c.a = edge * Mathf.Clamp01((.96f - Mathf.Abs(u)) * 80);
                return c;
            });
        }

        // Arrow seen from behind (in flight and stuck in the board): three vanes round a nock.
        private static Sprite ArcheryRefTailSprite(int player)
        {
            Color vane = player == 0 ? ArcheryRefRed : ArcheryRefBlue;
            return ArcheryRefSprite("tail" + player, 96, 96, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r > 1) return new Color(0, 0, 0, 0);
                if (r < .2f) return new Color(.25f, .16f, .1f, Mathf.Clamp01((.2f - r) * 60));
                if (r < .26f) return new Color(.95f, .93f, .88f, 1);
                float a = Mathf.Atan2(v, u) + Mathf.PI / 2;
                for (int i = 0; i < 3; i++)
                {
                    float d = Mathf.Repeat(a - i * Mathf.PI * 2 / 3 + Mathf.PI, Mathf.PI * 2) - Mathf.PI;
                    float w = Mathf.Abs(d) * r;
                    if (w < .1f) return new Color(vane.r * (.85f + .15f * (1 - r)), vane.g * (.85f + .15f * (1 - r)), vane.b * (.85f + .15f * (1 - r)), Mathf.Clamp01((.1f - w) * 40) * Mathf.Clamp01((1 - r) * 30));
                }
                return new Color(0, 0, 0, 0);
            });
        }

        private static Sprite ArcheryRefChevronSprite()
        {
            return ArcheryRefSprite("chevron", 64, 64, (u, v) =>
            {
                // Distance to the polyline (-0.35, 0.55) -> (0.3, 0) -> (-0.35, -0.55).
                float best = 9;
                float[] pts = { -.35f, .55f, .3f, 0, -.35f, -.55f };
                for (int i = 0; i < 2; i++)
                {
                    float ax = pts[2 * i], ay = pts[2 * i + 1], bx = pts[2 * i + 2], by = pts[2 * i + 3];
                    float ex = bx - ax, ey = by - ay, t = Mathf.Clamp01(((u - ax) * ex + (v - ay) * ey) / (ex * ex + ey * ey));
                    float dx = u - (ax + ex * t), dy = v - (ay + ey * t);
                    best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
                }
                return new Color(1, 1, 1, Mathf.Clamp01((.16f - best) * 30));
            });
        }

        private RectTransform ArcheryRefNode(Transform parent, string name, Sprite sprite, Color tint, float cx, float cy, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(cx, -cy); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        // Node centred on its parent's pivot (target group: x right, y up).
        private RectTransform ArcheryRefLocal(Transform parent, string name, Sprite sprite, Color tint, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.sprite = sprite; image.color = tint; image.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private RectTransform ArcheryRefLineRect(Transform parent, string name, Color tint)
        {
            var line = Panel(parent, tint); line.name = name; line.GetComponent<Image>().raycastTarget = false;
            line.anchorMin = line.anchorMax = new Vector2(0, 1); line.pivot = new Vector2(0, .5f);
            return line;
        }

        private static void ArcheryRefSetLine(RectTransform line, Vector2 a, Vector2 b, float thick)
        {
            var d = b - a;
            line.anchoredPosition = new Vector2(a.x, -a.y); line.sizeDelta = new Vector2(Mathf.Max(1, d.magnitude), thick);
            line.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        // ---- geometry ----
        // [D] ArcheryShared/Camera: perspective, vertical field of view 60, 10 units
        // behind the target root and 1 unit below the board centre, looking straight
        // ahead; _cameraZoomInOffset 7 while aiming. [I] the camera stays
        // round distance + 10 units from the board (the target is moved back by the
        // per-round distance).

        private double ArcheryRefCamDist(ArcheryRefView v, double d, double z) { return d + ArcheryRefCameraBack - ArcheryRefRules.ZoomIn * z; }

        // px per target unit at distance d with zoom z (0..1).
        private float ArcheryRefScale(ArcheryRefView v, double d, double z) { return (float)(v.F / ArcheryRefCamDist(v, d, z)); }

        private float ArcheryRefP(ArcheryRefView v) { return ArcheryRefScale(v, v.ShownDist, v.Zoom); }

        // Target-plane point -> page (the board centre sits 1 unit above the eye line).
        private Vector2 ArcheryRefToPage(ArcheryRefView v, double x, double y)
        {
            float p = ArcheryRefP(v);
            return new Vector2(360 + (float)x * p, v.H / 2 - (float)(y + 1) * p);
        }

        // ---- screen ----

        private void ShowReferenceArchery()
        {
            int session = ++_screenSession;
            const string id = "112_ARCHERY2";
            const string prefix = "Archery";
            bool vsBot = SaveStore.GetInt(ArcheryRefModeKey, 1) != 0;
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, ArcheryRefRules.Tiers - 1);
            var m = ArcheryRefLoad(tier, vsBot);
            string tierName = SortDifficultyNames[m.Tier];

            var page = ReviewPage(PaperPage, "Reference.Archery");
            ArcPaperPage(page);
            _versusBlendTokens.Clear();
            var v = new ArcheryRefView { Session = session, Page = page };
            _archeryRefView = v;
            float H = ReviewHeight;
            v.H = H; v.F = H / 2 * 1.7320508f;                 // tan(30 degrees) = 1 / 1.732
            v.BowX = 360; v.BowY = H - H * .15f; v.BowW = 440;
            v.ShownDist = m.Distance; v.ShownRound = m.Round;

            v.Scene = VersusLayer(page, "Archery.Scene");
            ArcheryRefBuildScene(v);
            ArcheryRefBuildTarget(v);
            v.Fx = VersusLayer(page, "Archery.Fx");
            ArcheryRefBuildBow(v);
            v.Hud = VersusLayer(page, "Archery.Hud");
            ArcheryRefBuildHud(v);
            ArcheryRefBuildCrosshair(v);

            var touchGo = new GameObject("Archery.Touch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ArcheryRefTouch));
            touchGo.transform.SetParent(page, false);
            Place((RectTransform)touchGo.transform, 0, 214, 720, H - 214);
            touchGo.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var touch = touchGo.GetComponent<ArcheryRefTouch>();
            touch.Down = p => ArcheryRefPress(v, new Vector2(p.x, p.y + 214));
            touch.Drag = p => ArcheryRefMove(v, new Vector2(p.x, p.y + 214));
            touch.Up = () => ArcheryRefRelease(v);

            _back = () => BackToLobby(id);
            if (vsBot)
            {
                ArcBack(page, prefix + ".Back", () => BackToLobby(id));
                ArcRestart(page, prefix + ".Restart", () =>
                {
                    if (v.Busy || v.Aiming || _archeryRef.Over) return;
                    VersusConfirm(prefix, "Restart game?", "All arrows shot so far will be lost.", () =>
                    {
                        var old = _archeryRef;
                        var fresh = ArcheryRefMatch.New(old.Tier, old.VsBot, old.First, ArcheryRefSeed());
                        fresh.Wins = new[] { old.Wins[0], old.Wins[1] };
                        _archeryRef = fresh; ArcheryRefStore(); ShowReferenceArchery();
                        AnalyticsRestart(id);
                    });
                });
                v.Scores = ArcVersusBar(page, tierName, m.Score[0], m.Score[1], "YOU", "BOT");
            }
            else v.Scores = VersusFriendHud(page, prefix, 2, 0, m.Score[0], m.Score[1], () => BackToLobby(id));

            var driver = touchGo.AddComponent<ArcheryRefDriver>();
            driver.Tick = dt => ArcheryRefTick(v, dt);

            ArcheryRefDrawStuck(v);
            ArcheryRefDraw(v);
            ArcheryRefLog(v, "open");
            if (MotionInstant) ArcheryRefStartTurn(v);
            else VersusAfter(session, .35f, () => ArcheryRefStartTurn(v));
        }

        // Landscape and target redrawn from the prefab's sprite layout [D]: sky
        // #D8FDFD, floor #76CA3E from the horizon down, teal mountains (#53C8D4)
        // and pale fog veils (#D8FDFD at 20 %) in the far layers, rounded-square
        // trees (#32B744 / #31B745 canopies with #76CA3E patches, #A95A3F trunks)
        // and round bushes (#31B745) in the near layers, the wooden board (#934A32
        // with #A95A40 stripes, black outline, feet) and the ten rings (#E9E3DB,
        // #36465C, #00C5EC, #EF5545, #FFCB5C with their outlines). Every element is
        // a procedural rect / rounded rect / disc / triangle / gradient placed in 3D
        // and projected with the game camera; parts below the ground are clipped
        // like the original's floor and sprite masks hide them.
        private void ArcheryRefBuildScene(ArcheryRefView v)
        {
            Transform s = v.Scene;
            var sky = Panel(s, Color.white); sky.name = "ArcheryRefSky"; sky.SetAsFirstSibling();
            Place(sky, 0, 204, 720, v.H / 2 - 204);
            var skyImage = sky.GetComponent<Image>(); skyImage.raycastTarget = false;
            skyImage.sprite = ArcSprite("arc.archerysky", 4, 64, (skyU, skyV) => Color.Lerp(new Color32(228, 233, 226, 255), new Color32(160, 196, 222, 255), Mathf.Clamp01((skyV - .1f) / .9f)), false);
            var floor = Panel(s, ArcheryRefFloor); floor.name = "Archery.Floor"; floor.GetComponent<Image>().raycastTarget = false;
            Place(floor, 0, v.H / 2, 720, v.H / 2);
            var data = ArcheryRefSceneData;
            int n = data.Length / ArcheryRefSceneStride;
            v.SceneNodes = new RectTransform[n]; v.SceneImages = new Image[n];
            int lastClipGroup = -2; RectTransform clip = null;
            for (int i = 0; i < n; i++)
            {
                int o = i * ArcheryRefSceneStride;
                int kind = (int)data[o], group = (int)data[o + 7];
                Transform parent = s;
                if (group >= 0)
                {
                    if (group != lastClipGroup || clip == null || clip.GetSiblingIndex() != s.childCount - 1)
                    {
                        clip = new GameObject("Archery.GroundClip." + group, typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
                        clip.SetParent(s, false); Place(clip, 0, 0, 720, v.H);
                        v.Clips.Add(clip); v.ClipDepth.Add(data[o + 3]);
                    }
                    parent = clip;
                }
                lastClipGroup = group;
                uint c = ArcheryRefSceneColors[i];
                var tint = ArcheryRefSkin(c);
                Sprite sprite = kind == 2 ? ReviewDisc() : kind == 3 ? ArcheryRefTriangleSprite() : kind == 4 ? ArcheryRefGradientSprite() : null;
                var node = ArcheryRefNode(parent, (data[o + 8] > 0 ? "Archery.Target.Part." : "Archery.Scene.Part.") + i, sprite, tint, 0, 0, 1, 1);
                var image = node.GetComponent<Image>();
                if (kind == 1) ReviewPlate(node, tint, 4);
                v.SceneNodes[i] = node; v.SceneImages[i] = image;
            }
            ArcheryRefProject(v);
        }

        // Paper palette for the landscape and target colours (same shapes, same alpha).
        private static Color ArcheryRefSkin(uint c)
        {
            byte a = (byte)c;
            Color32 rgb = new Color32((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), a);
            switch (c >> 8)
            {
                case 0x53C8D4: return new Color32(167, 203, 178, a);
                case 0xD8FDFD: return new Color32(252, 250, 244, a);
                case 0x31B745: return new Color32(84, 146, 104, a);
                case 0x32B744: return new Color32(96, 158, 114, a);
                case 0x76CA3E: return new Color32(116, 176, 130, a);
                case 0xA95A3F: case 0xA95A40: return new Color32(140, 92, 58, a);
                case 0x934A32: return new Color32(132, 84, 52, a);
                case 0x7F4330: return new Color32(104, 66, 42, a);
                case 0xE9E3DB: return new Color32(246, 240, 224, a);
                case 0x34383D: return new Color32(52, 40, 52, a);
                case 0x36465C: return new Color32(40, 32, 44, a);
                case 0x00C5EC: return new Color32(74, 127, 181, a);
                case 0x27A1B9: return new Color32(58, 100, 150, a);
                case 0xEF5545: return new Color32(176, 70, 90, a);
                case 0xCA3B2B: return new Color32(150, 50, 70, a);
                case 0xFFCB5C: return new Color32(255, 196, 64, a);
                case 0xE0A82F: return new Color32(214, 160, 40, a);
                default: return rgb;
            }
        }

        // Re-projects the scene when the camera distance changes (zoom, round move).
        private void ArcheryRefProject(ArcheryRefView v)
        {
            double cam = ArcheryRefCamDist(v, v.ShownDist, v.Zoom);
            if (Math.Abs(cam - v.LastCam) < 1e-6) return;
            v.LastCam = cam;
            float h2 = v.H / 2;
            var data = ArcheryRefSceneData;
            int n = v.SceneNodes.Length;
            for (int i = 0; i < n; i++)
            {
                int o = i * ArcheryRefSceneStride;
                double dz = data[o + 3] + cam;
                var node = v.SceneNodes[i];
                if (dz < .3) { node.gameObject.SetActive(false); continue; }
                float s = (float)(v.F / dz);
                node.anchoredPosition = new Vector2(360 + data[o + 1] * s, -(h2 - (data[o + 2] + 1) * s));
                node.sizeDelta = new Vector2(Mathf.Max(.5f, data[o + 4] * s), Mathf.Max(.5f, data[o + 5] * s));
                if ((int)data[o] == 1) v.SceneImages[i].pixelsPerUnitMultiplier = 40f / Mathf.Max(1, data[o + 6] * s);
            }
            // Ground line of each clipped group: the floor (1.5 units below the eye) at that depth.
            for (int i = 0; i < v.Clips.Count; i++)
            {
                double dz = v.ClipDepth[i] + cam;
                Place(v.Clips[i], 0, 0, 720, dz < .3 ? v.H : Mathf.Min(v.H, h2 + (float)(1.5 * v.F / dz)));
            }
            if (v.Target == null) return;
            float p = ArcheryRefP(v);
            v.Target.anchoredPosition = new Vector2(360, -(h2 - p));
            v.Target.localScale = new Vector3(p / ArcheryRefBase, p / ArcheryRefBase, 1);
        }

        // Overlay that moves and scales with the board: stuck arrows and ring flashes.
        private void ArcheryRefBuildTarget(ArcheryRefView v)
        {
            var group = new GameObject("Archery.Target", typeof(RectTransform)).GetComponent<RectTransform>();
            group.SetParent(v.Scene, false);
            group.anchorMin = group.anchorMax = new Vector2(0, 1); group.pivot = new Vector2(.5f, .5f);
            group.sizeDelta = new Vector2(10, 10);
            v.Target = group;
            v.Flash = new GameObject("Archery.Target.Flash", typeof(RectTransform)).GetComponent<RectTransform>();
            v.Flash.SetParent(group, false); v.Flash.anchorMin = v.Flash.anchorMax = new Vector2(.5f, .5f); v.Flash.sizeDelta = Vector2.zero;
            v.Stuck = new GameObject("Archery.Target.Arrows", typeof(RectTransform)).GetComponent<RectTransform>();
            v.Stuck.SetParent(group, false); v.Stuck.anchorMin = v.Stuck.anchorMax = new Vector2(.5f, .5f); v.Stuck.sizeDelta = Vector2.zero;
            v.LastCam = -1;
            ArcheryRefProject(v);
        }

        private void ArcheryRefBuildBow(ArcheryRefView v)
        {
            var bow = new GameObject("Archery.Bow", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            bow.SetParent(v.Page, false); Place(bow, 0, 0, 720, ReviewHeight);
            bow.GetComponent<CanvasGroup>().blocksRaycasts = false;
            v.Bow = bow;
            v.String0 = ArcheryRefLineRect(bow, "Archery.String", Color.white);
            v.String1 = ArcheryRefLineRect(bow, "Archery.String", Color.white);
            // Nocked arrow (top view): shaft, head and vanes in the shooter's colour.
            var arrow = new GameObject("Archery.Nocked", typeof(RectTransform)).GetComponent<RectTransform>();
            arrow.SetParent(bow, false); arrow.anchorMin = arrow.anchorMax = new Vector2(0, 1); arrow.pivot = new Vector2(.5f, 0);
            arrow.sizeDelta = new Vector2(40, 300);
            v.Nocked = arrow;
            var shaftOutline = Panel(arrow, Color.black); shaftOutline.GetComponent<Image>().raycastTarget = false; Place(shaftOutline, 14, 28, 12, 266);
            var shaft = Panel(arrow, new Color32(0xA9, 0x5A, 0x40, 255)); shaft.GetComponent<Image>().raycastTarget = false; Place(shaft, 16, 30, 8, 262); shaft.name = "Shaft";
            var head = Panel(arrow, new Color32(0x36, 0x46, 0x5C, 255)); head.GetComponent<Image>().raycastTarget = false; head.name = "Head";
            PlaceCentered(head, 8, 2, 24, 24); head.localRotation = Quaternion.Euler(0, 0, 45);
            for (int side = -1; side <= 1; side += 2)
            {
                var vane = Panel(arrow, ArcheryRefRed); vane.name = "Vane"; vane.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(vane, 20 + side * 11 - 6, 240, 12, 56); vane.localRotation = Quaternion.Euler(0, 0, side * 12);
                ReviewPlate(vane, ArcheryRefRed, 5);
            }
            var limbs = ArcheryRefNode(bow, "Archery.BowLimbs", ArcheryRefBowSprite(), ArcheryRefRed, v.BowX, v.BowY, v.BowW, v.BowW / 2);
            limbs.SetSiblingIndex(0);
            v.Flight = ArcheryRefNode(v.Fx, "Archery.Flight", ArcheryRefTailSprite(0), Color.white, 0, 0, 100, 100);
            v.Flight.gameObject.SetActive(false);
        }

        // Bow tips and the nock point on the page for a pull of 0..1.
        private void ArcheryRefBowPoints(ArcheryRefView v, out Vector2 left, out Vector2 right, out Vector2 nock)
        {
            float half = v.BowW / 2, tipY = v.BowY - .054f * half;       // limb tips 0.054 arc units above the sprite centre
            left = new Vector2(v.BowX - .955f * half, tipY);
            right = new Vector2(v.BowX + .955f * half, tipY);
            nock = new Vector2(v.BowX, tipY + v.Pull * 150);
        }

        // Crosshair [D Archery2Aim, canvas 1440 wide -> x 0.5]: four rounded bars
        // 10 x 30 px, 20 px off centre, white, with #FF5F57 fills at 0.8 scale; the
        // timer ring (#80808080 track, #FB5951 fill) is 200 px across.
        private void ArcheryRefBuildCrosshair(ArcheryRefView v)
        {
            var c = new GameObject("Archery.Crosshair", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            c.SetParent(v.Hud, false); c.anchorMin = c.anchorMax = new Vector2(0, 1); c.pivot = new Vector2(.5f, .5f); c.sizeDelta = new Vector2(200, 200);
            v.Crosshair = c;
            var track = ArcheryRefNode(c, "Archery.Timer.Track", ArcheryRefRingSprite(.85f), new Color32(0x80, 0x80, 0x80, 0x80), 100, 100, 200, 200);
            track.name = "Archery.Timer.Track";
            var ringGo = new GameObject("Archery.Timer", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ringGo.transform.SetParent(c, false);
            var ring = ringGo.GetComponent<Image>(); ring.sprite = ArcheryRefRingSprite(.85f); ring.type = Image.Type.Filled; ring.color = ArcheryRefTimer;
            ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = false; ring.raycastTarget = false;
            PlaceCentered(ring.rectTransform, 0, 0, 200, 200);
            v.TimerRing = ring;
            var bars = new GameObject("Archery.Crosshair.Bars", typeof(RectTransform)).GetComponent<RectTransform>();
            bars.SetParent(c, false); PlaceCentered(bars, 0, 0, 200, 200);
            v.CrossBars = bars;
            for (int pass = 0; pass < 2; pass++)
            {
                Color tint = pass == 0 ? Color.white : ArcheryRefRed;
                float scale = pass == 0 ? 1 : .8f;
                for (int i = 0; i < 4; i++)
                {
                    var bar = Panel(bars, tint); bar.GetComponent<Image>().raycastTarget = false; bar.name = "Archery.Crosshair.Bar";
                    bool vertical = i < 2; float sign = i % 2 == 0 ? -1 : 1;
                    float w = (vertical ? 10 : 30) * scale, h = (vertical ? 30 : 10) * scale;
                    PlaceCentered(bar, 100 + (vertical ? 0 : sign * 20) - w / 2, 100 + (vertical ? sign * 20 : 0) - h / 2, w, h);
                    ReviewPlate(bar, tint, 5 * scale);
                }
            }
            c.gameObject.SetActive(false);
        }

        // HUD [D]: wind pill (canvas 325 x 160 at 720 above the centre -> 162 x 80
        // px, 360 px above the middle of the screen, #28282880), white ring with 1-3
        // chevrons in the strength colour, the reading and its label; touch area
        // (lower 45 %, white at 50 %, dashed top edge) shown at the start of a
        // human turn; bot's turn banner.
        private void ArcheryRefBuildHud(ArcheryRefView v)
        {
            Transform h = v.Hud;
            float H = v.H;
            v.TouchZone = new GameObject("Archery.TouchZone", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            v.TouchZone.SetParent(h, false); Place(v.TouchZone, 0, H * .55f, 720, H * .45f);
            v.TouchZone.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var shade = Panel(v.TouchZone, new Color32(255, 255, 255, 0x80)); shade.GetComponent<Image>().raycastTarget = false; Stretch(shade);
            for (int i = 0; i < 10; i++)
            {
                var dash = Panel(v.TouchZone, Color.white); dash.name = "Archery.TouchZone.Dash"; dash.GetComponent<Image>().raycastTarget = false;
                Place(dash, i * 75.75f, -6.25f, 38.25f, 12.5f);
            }
            v.Hint = new GameObject("Archery.Hint", typeof(RectTransform)).GetComponent<RectTransform>();
            v.Hint.SetParent(v.TouchZone, false); Place(v.Hint, 60, 40, 600, 64);
            var hint = ReviewText(v.Hint, Loc.T("Hold, drag to aim, let go to shoot"), 0, 0, 600, 64, 32, new Color32(0x46, 0x30, 0x3A, 255));
            hint.alignment = TextAnchor.MiddleCenter; hint.raycastTarget = false; hint.name = "Archery.Hint.Text";
            hint.resizeTextForBestFit = true; hint.resizeTextMinSize = 18; hint.resizeTextMaxSize = 32;
            v.TouchZone.GetComponent<CanvasGroup>().alpha = 0;

            float cy = H / 2 - 360;
            var wind = Panel(h, ArcheryRefPill); wind.name = "Archery.Wind"; wind.GetComponent<Image>().raycastTarget = false;
            Place(wind, 360 - 81.25f, cy - 40, 162.5f, 80); ReviewPlate(wind, ArcheryRefPill, 40);
            var ring = ArcheryRefNode(wind, "Archery.Wind.Ring", ArcheryRefRingSprite(.85f), new Color32(150, 138, 150, 255), 4.8f + 35.5f, 40, 71, 71);
            var arrow = new GameObject("Archery.Wind.Arrow", typeof(RectTransform)).GetComponent<RectTransform>();
            arrow.SetParent(ring, false); arrow.anchorMin = arrow.anchorMax = new Vector2(.5f, .5f); arrow.pivot = new Vector2(.5f, .5f);
            arrow.sizeDelta = new Vector2(60, 30);
            v.WindArrow = arrow;
            v.WindChevrons = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                var ch = ArcheryRefNode(arrow, "Archery.Wind.Chevron." + i, ArcheryRefChevronSprite(), PaperAccent, 0, 0, 25, 25);
                ch.anchorMin = ch.anchorMax = new Vector2(.5f, .5f);
                v.WindChevrons[i] = ch;
            }
            var word = ReviewText(wind, Loc.T("Wind"), 82, 6, 63, 26, 18, PaperText2);
            word.alignment = TextAnchor.MiddleCenter; word.raycastTarget = false;
            v.WindValue = ReviewText(wind, "0", 82, 32, 63, 40, 30, PaperText);
            v.WindValue.alignment = TextAnchor.MiddleCenter; v.WindValue.raycastTarget = false; v.WindValue.name = "Archery.Wind.Value";
        }

        private void ArcheryRefLog(ArcheryRefView v, string what)
        {
            var m = _archeryRef;
            string turn = m.Over ? "over" : m.VsBot ? (m.Current == 0 ? "you" : "bot") : (m.Current == 0 ? "red" : "blue");
            Debug.Log("ReferenceArchery " + what + " tier=" + SortDifficultyNames[m.Tier] + " mode=" + (m.VsBot ? "bot" : "friend") + " round=" + Math.Min(m.Round + 1, 3) + "/3"
                + " turn=" + turn + " arrow=" + (m.ShotInSet + 1) + "/3 you=" + m.Score[0] + " rival=" + m.Score[1] + " wind=" + ArcheryRefRules.WindDisplay(m.WindSpeed).ToString("0.0") + "@" + m.WindAngle.ToString("0")
                + " dist=" + m.Distance.ToString("0") + " shots=" + m.Shots + " winner=" + m.Winner + " wins=" + m.Wins[0] + "-" + m.Wins[1]);
        }

        // ---- drawing ----

        private bool ArcheryRefHumanTurn(ArcheryRefView v)
        {
            var m = _archeryRef;
            return v.Session == _screenSession && !m.Over && !v.Busy && (!m.VsBot || m.Current == 0);
        }

        private void ArcheryRefDraw(ArcheryRefView v)
        {
            var m = _archeryRef;
            ArcheryRefProject(v);
            // Bow string and nocked arrow; the bow takes the shooter's colour ([D] _playerColorRenderers).
            Vector2 left, right, nock; ArcheryRefBowPoints(v, out left, out right, out nock);
            ArcheryRefSetLine(v.String0, left, nock, 4); ArcheryRefSetLine(v.String1, right, nock, 4);
            bool loaded = !m.Over && !v.Flight.gameObject.activeSelf;
            v.Nocked.gameObject.SetActive(loaded);
            v.Nocked.anchoredPosition = new Vector2(nock.x, -nock.y);
            Color shooter = m.Current == 0 ? ArcheryRefRed : ArcheryRefBlue;
            foreach (Transform child in v.Nocked) if (child.name == "Vane") child.GetComponent<Image>().color = shooter;
            var limbs = v.Bow.Find("Archery.BowLimbs"); if (limbs != null) limbs.GetComponent<Image>().color = shooter;
            if (v.Scores != null)
            {
                if (v.Scores.Length > 0 && v.Scores[0] != null) v.Scores[0].text = m.Score[0].ToString();
                if (v.Scores.Length > 1 && v.Scores[1] != null) v.Scores[1].text = m.Score[1].ToString();
            }
            int strength = ArcheryRefRules.WindStrength(m.WindSpeed);
            v.WindValue.text = ArcheryRefRules.WindDisplay(m.WindSpeed).ToString("0.0");
            v.WindArrow.localRotation = Quaternion.Euler(0, 0, (float)m.WindAngle);
            int count = m.WindSpeed > .001 ? strength + 1 : 0;
            for (int i = 0; i < 3; i++)
            {
                v.WindChevrons[i].gameObject.SetActive(i < count);
                v.WindChevrons[i].GetComponent<Image>().color = ArcheryRefWindColors[strength];
            }
            ArcheryRefDrawCrosshair(v);
        }

        private void ArcheryRefDrawCrosshair(ArcheryRefView v)
        {
            bool show = (v.Aiming || v.BotAiming) && v.Hold >= ArcheryRefRules.AimDelay;
            if (v.Crosshair.gameObject.activeSelf != show)
            {
                v.Crosshair.gameObject.SetActive(show);
                // [D] Crosshair Transizione: scale and fade in over 0.2 s.
                if (show && !MotionInstant) { UiMotion.Pop(v.Crosshair, 0, .2f); UiMotion.Fade(v.Crosshair, .2f); }
            }
            if (!show) return;
            double sx, sy; _archeryRef.SwayAt(v.Hold, out sx, out sy);
            var at = ArcheryRefToPage(v, v.AimX + sx, v.AimY + sy);
            v.Crosshair.anchoredPosition = new Vector2(at.x, -at.y);
            // [D] Archery2Aim scale curve 1.25 -> 0.9 ([I] over the first second of aiming).
            float t = Mathf.Clamp01((float)(v.Hold - ArcheryRefRules.AimDelay));
            float scale = Mathf.Lerp(1.25f, .9f, 1 - (1 - t) * (1 - t));
            v.CrossBars.localScale = new Vector3(scale, scale, 1);
            bool timer = v.Hold >= ArcheryRefRules.CircleDelay;
            v.TimerRing.transform.parent.Find("Archery.Timer.Track").gameObject.SetActive(timer);
            v.TimerRing.gameObject.SetActive(timer);
            if (timer)
            {
                float left = 1 - (float)((v.Hold - ArcheryRefRules.CircleDelay) / (ArcheryRefRules.MaxAimTime - ArcheryRefRules.CircleDelay));
                v.TimerRing.fillAmount = Mathf.Clamp01(left);
            }
        }

        // Arrows in the board for the round being played ([D] LoadedArrowOnTarget; cleared each round, our rule).
        private void ArcheryRefDrawStuck(ArcheryRefView v)
        {
            for (int i = v.Stuck.childCount - 1; i >= 0; i--) Destroy(v.Stuck.GetChild(i).gameObject);
            var m = _archeryRef;
            int round = Math.Min(m.Round, 2);
            foreach (var a in m.Arrows)
                if (a.Round == round && (a.Points > 0 || ArcheryRefRules.KindAt(a.X, a.Y) == ArcheryRefHit.Board)) ArcheryRefStick(v, a.Player, a.X, a.Y);
        }

        private RectTransform ArcheryRefStick(ArcheryRefView v, int player, double x, double y)
        {
            float b = ArcheryRefBase;
            return ArcheryRefLocal(v.Stuck, "Archery.Stuck", ArcheryRefTailSprite(player), Color.white, (float)x * b, (float)y * b, .34f * b, .34f * b);
        }

        // ---- input ----

        private void ArcheryRefPress(ArcheryRefView v, Vector2 p)
        {
            if (!ArcheryRefHumanTurn(v) || v.Aiming) return;
            var m = _archeryRef;
            v.Aiming = true; v.Hold = 0; v.Press = p;
            m.InitialAim(out v.StartX, out v.StartY);
            v.AimX = v.StartX; v.AimY = v.StartY;
            VersusDropTurnArc(v.Session, v.Page, .2f);
            Play(Sfx.Tap);
            ArcheryRefZoom(v, 1, .25f);
            ArcheryRefLog(v, "draw");
            ArcheryRefDraw(v);
        }

        private void ArcheryRefMove(ArcheryRefView v, Vector2 p)
        {
            if (!v.Aiming || v.Session != _screenSession) return;
            // The crosshair follows the finger one to one at the zoomed scale.
            float scale = ArcheryRefScale(v, v.ShownDist, 1);
            v.AimX = v.StartX + (p.x - v.Press.x) / scale;
            v.AimY = v.StartY - (p.y - v.Press.y) / scale;
            ArcheryRefRules.ClampAim(ref v.AimX, ref v.AimY);
            ArcheryRefDrawCrosshair(v);
        }

        private void ArcheryRefRelease(ArcheryRefView v)
        {
            if (!v.Aiming || v.Session != _screenSession) return;
            v.Aiming = false;
            if (v.Hold < ArcheryRefRules.AimDelay)
            {
                // Too quick: put the arrow back.
                ArcheryRefZoom(v, 0, .2f);
                ArcheryRefUnpull(v);
                ArcheryRefDraw(v);
                return;
            }
            ArcheryRefShoot(v, v.AimX, v.AimY, v.Hold);
        }

        // Test hook: one human arrow aimed at (x, y) target units after 1 s, resolved at once under MotionInstant.
        private void ArcheryRefTestShot(float x, float y)
        {
            var v = _archeryRefView;
            if (v == null || !ArcheryRefHumanTurn(v) || v.Aiming) return;
            ArcheryRefShoot(v, x, y, 1.0);
        }

        private void ArcheryRefZoom(ArcheryRefView v, double to, float duration)
        {
            double from = v.Zoom;
            VersusAnimate(v.Session, 0, duration, t => { v.Zoom = from + (to - from) * (1 - (1 - t) * (1 - t)); ArcheryRefDraw(v); }, null);
        }

        private void ArcheryRefUnpull(ArcheryRefView v)
        {
            float from = v.Pull;
            VersusAnimate(v.Session, 0, .15f, t => { v.Pull = from * (1 - t); ArcheryRefDraw(v); }, null);
        }

        private void ArcheryRefTick(ArcheryRefView v, float dt)
        {
            if (v.Session != _screenSession) return;
            var m = _archeryRef;
            // Wind chevrons drift along the arrow ([D] animation speed 0.5-3 by strength).
            float speed = Mathf.Lerp(.5f, 3f, (float)(m.WindSpeed / Math.Max(.01, ArcheryRefRules.WindMax[2])));
            v.WindPhase = (v.WindPhase + dt * speed) % 1f;
            // [D] chevrons sit 15 px apart (layout spacing -20 canvas units), bob along the arrow (Muovi) and pulse to 1.1 (Scala).
            int shown = 0; for (int i = 0; i < 3; i++) if (v.WindChevrons[i].gameObject.activeSelf) shown++;
            float bob = Mathf.Sin(v.WindPhase * Mathf.PI * 2) * 2.6f, pulse = 1 + .05f * (1 + Mathf.Sin(v.WindPhase * Mathf.PI * 4));
            for (int i = 0; i < 3; i++)
            {
                v.WindChevrons[i].anchoredPosition = new Vector2((i - (shown - 1) / 2f) * 15 + bob, 0);
                v.WindChevrons[i].localScale = new Vector3(pulse, pulse, 1);
            }
            // The hold timer is game timing, so it also runs with reduced motion.
            if (!v.Aiming) return;
            v.Hold += dt;
            // Bow pull over 0.7 s ([D] _pullAnimationDuration).
            v.Pull = Mathf.Clamp01((float)(v.Hold / ArcheryRefRules.PullTime));
            ArcheryRefDraw(v);
            if (v.Hold >= ArcheryRefRules.MaxAimTime)
            {
                v.Aiming = false;
                ArcheryRefShoot(v, v.AimX, v.AimY, ArcheryRefRules.MaxAimTime);
            }
        }

        // ---- shots ----

        private void ArcheryRefShoot(ArcheryRefView v, double aimX, double aimY, double hold)
        {
            var m = _archeryRef;
            if (m.Over) return;
            v.Busy = true; v.Aiming = false; v.BotAiming = false;
            double swayX, swayY; m.SwayAt(Math.Min(hold, ArcheryRefRules.MaxAimTime), out swayX, out swayY);
            int round = m.Round;
            var hit = m.Shoot(aimX, aimY, hold);
            ArcheryRefStore();
            ArcheryRefLog(v, "shot points=" + hit.Points + " kind=" + (hit.Kind == ArcheryRefHit.Ring ? "ring" : hit.Kind == ArcheryRefHit.Board ? "board" : "miss")
                + " hit=" + hit.X.ToString("0.00") + "," + hit.Y.ToString("0.00") + " hold=" + hold.ToString("0.0"));
            Play(Sfx.Flip);
            v.Crosshair.gameObject.SetActive(false);
            v.Hint.gameObject.SetActive(false);
            if (MotionInstant)
            {
                v.Pull = 0; v.Zoom = 0;
                ArcheryRefLand(v, hit, round);
                return;
            }
            // Flight: from the nock toward aim + sway, the wind bending it in on the way.
            Vector2 left, right, nock; ArcheryRefBowPoints(v, out left, out right, out nock);
            var aimPage = ArcheryRefToPage(v, hit.AimX + swayX, hit.AimY + swayY);
            var hitPage = ArcheryRefToPage(v, hit.X, hit.Y);
            var drift = hitPage - aimPage;
            float p = ArcheryRefP(v);
            float endSize = .34f * p;
            v.Flight.GetComponent<Image>().sprite = ArcheryRefTailSprite(hit.Player);
            v.Flight.gameObject.SetActive(true);
            v.Pull = 0;
            ArcheryRefDraw(v);
            float duration = Mathf.Max(.3f, (float)hit.Flight);
            VersusAnimate(v.Session, 0, duration, t =>
            {
                var pos = Vector2.Lerp(nock, aimPage, t) + drift * (t * t);
                v.Flight.anchoredPosition = new Vector2(pos.x, -pos.y);
                float size = Mathf.Lerp(110, endSize, 1 - (1 - t) * (1 - t));
                v.Flight.sizeDelta = new Vector2(size, size);
            }, () =>
            {
                v.Flight.gameObject.SetActive(false);
                ArcheryRefLand(v, hit, round);
            });
        }

        private void ArcheryRefLand(ArcheryRefView v, ArcheryRefHit hit, int round)
        {
            var m = _archeryRef;
            var at = ArcheryRefToPage(v, hit.X, hit.Y);
            if (hit.Kind != ArcheryRefHit.Miss)
            {
                var stuck = ArcheryRefStick(v, hit.Player, hit.X, hit.Y);
                if (!MotionInstant) UiMotion.Pop(stuck, 0, .18f);
            }
            if (hit.Kind == ArcheryRefHit.Ring)
            {
                Play(hit.Points >= 9 ? Sfx.Good : Sfx.Place);
                ArcheryRefRingFlash(v, hit.Points);
            }
            else if (hit.Kind == ArcheryRefHit.Board) Play(Sfx.Tap);
            else Play(Sfx.Bad);
            ArcheryRefHitFx(v, hit, at);
            string word = hit.Kind == ArcheryRefHit.Miss ? Loc.T("Miss") : hit.Points.ToString();
            ArcheryRefPop(v, word, hit.Kind == ArcheryRefHit.Miss ? ArcheryRefMissInk : Color.white);
            ArcheryRefDraw(v);
            float wait = MotionInstant ? 0 : hit.Bullseye ? 1.1f : .85f;
            VersusAfter(v.Session, wait, () =>
            {
                if (v.Session != _screenSession) return;
                if (!MotionInstant) ArcheryRefZoom(v, 0, .3f); else v.Zoom = 0;
                v.Busy = false;
                ArcheryRefDraw(v);
                if (m.Over) { ArcheryRefFinishMatch(v); return; }
                if (m.Round != round) ArcheryRefNextRound(v);
                else ArcheryRefStartTurn(v);
            });
        }

        // [D] the hit section's Highlight fades in over 0.6 s (1.0 s on the bullseye): a white wash on that ring.
        private void ArcheryRefRingFlash(ArcheryRefView v, int points)
        {
            if (MotionInstant || points < 1) return;
            float b = ArcheryRefBase;
            float outer = (float)ArcheryRefRules.RingRadius[points - 1];
            float inner = points < 10 ? (float)ArcheryRefRules.RingRadius[points] : 0;
            var flash = ArcheryRefLocal(v.Flash, "Archery.Flash", points < 10 ? ArcheryRefRingSprite(inner / outer) : ReviewDisc(), new Color(1, 1, 1, 0), 0, 0, outer * 2 * b, outer * 2 * b);
            var img = flash.GetComponent<Image>();
            float time = points == 10 ? 1f : .6f;
            VersusAnimate(v.Session, 0, time, t => { if (img != null) img.color = new Color(1, 1, 1, .6f * t); }, () =>
            {
                VersusAnimate(v.Session, .1f, .25f, t => { if (img != null) img.color = new Color(1, 1, 1, .6f * (1 - t)); }, () => { if (flash != null) Destroy(flash.gameObject); });
            });
        }

        // Hit particles from the decoded ParticleSystems [D], sizes and speeds in
        // target units scaled to the screen:
        //   ring / board (HitParticle2x, 0.1 s delay): 3-5 then 2-3 gold #FFBF2F
        //     sparks (speed 2.1, size 0.15-0.3, life 0.5-0.7), two gold rings
        //     growing to 1.8 in 0.25 s, a #FFDC8D flash 0.9 for 0.1 s;
        //   bullseye: 15 red #FF5F57 sparks over 0.75 s (speed 4.5-9, size
        //     0.15-0.45), five rings to 3.6 (gold -> red) every 0.1 s, a #FF261C
        //     flash 1.5 and 5-10 red / gold streaks (speed 3);
        //   miss: a few pale grey #DBDBDB specks and a #D6D6D6 flash.
        private void ArcheryRefHitFx(ArcheryRefView v, ArcheryRefHit hit, Vector2 at)
        {
            if (MotionInstant) return;
            float p = ArcheryRefP(v);
            var rng = new System.Random(_archeryRef.Shots * 7 + hit.Points);
            Action<Color, float, float, float, float> flash = (tint, size, life, delay, grow) =>
            {
                var f = NutsFxImage(v.Fx, ReviewDisc(), tint, at.x, at.y, size * p, size * p);
                var fx = f.gameObject.AddComponent<NutsFxParticle>();
                fx.Life = life; fx.Delay = delay; fx.FadeIn = .01f; fx.FadeOut = life; fx.Grow = grow;
            };
            Action<Color, Color, float, float> ring = (from, to, size, delay) =>
            {
                var r = NutsFxImage(v.Fx, ArcheryRefRingSprite(.8f), new Color(from.r, from.g, from.b, 0), at.x, at.y, size * p, size * p);
                var img = r.GetComponent<Image>();
                VersusAnimate(v.Session, delay, .25f, t =>
                {
                    if (r == null) return;
                    r.localScale = new Vector3(t, t, 1);
                    var c = Color.Lerp(from, to, t); img.color = new Color(c.r, c.g, c.b, t < .8f ? t / .8f : (1 - t) / .2f);
                }, () => { if (r != null) Destroy(r.gameObject); });
            };
            Action<Color, int, float, float, float, float, float> sparks = (tint, count, speedMin, speedMax, sizeMin, sizeMax, delay) =>
            {
                for (int i = 0; i < count; i++)
                {
                    double a = rng.NextDouble() * Math.PI * 2;
                    float speed = (speedMin + (float)rng.NextDouble() * (speedMax - speedMin)) * p;
                    float size = (sizeMin + (float)rng.NextDouble() * (sizeMax - sizeMin)) * p;
                    var dot = NutsFxImage(v.Fx, ReviewDisc(), tint, at.x, at.y, size, size);
                    var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                    fx.Velocity = new Vector2((float)Math.Cos(a) * speed, (float)Math.Sin(a) * speed);
                    fx.Life = .5f + (float)rng.NextDouble() * .2f; fx.Delay = delay + (float)rng.NextDouble() * .02f; fx.FadeIn = .3f; fx.FadeOut = .25f;
                }
            };
            if (hit.Kind == ArcheryRefHit.Miss)
            {
                flash(new Color32(0xD6, 0xD6, 0xD6, 255), .15f, .1f, 0, 0);
                sparks(new Color32(0xDB, 0xDB, 0xDB, 255), 5 + rng.Next(6), .2f, .6f, .04f, .08f, 0);
                return;
            }
            if (hit.Bullseye)
            {
                flash(new Color32(0xFF, 0x26, 0x1C, 255), 1.5f, .1f, 0, 0);
                for (int i = 0; i < 5; i++) ring(ArcheryRefGold, ArcheryRefRed, 3.6f, i * .1f);
                for (int i = 0; i < 15; i++) sparks(ArcheryRefRed, 1, 4.5f, 9, .15f, .45f, i * .05f);
                sparks(ArcheryRefRed, 3 + rng.Next(3), 3, 3, .06f, .15f, 0);
                sparks(ArcheryRefGold, 2 + rng.Next(3), 3, 3, .06f, .15f, 0);
                return;
            }
            flash(new Color32(0xFF, 0xDC, 0x8D, 255), .9f, .1f, .1f, 0);
            ring(ArcheryRefGold, ArcheryRefGold, 1.8f, .1f);
            ring(ArcheryRefGold, ArcheryRefGold, 1.8f, .3f);
            sparks(ArcheryRefGold, 3 + rng.Next(3), 2.1f, 2.1f, .15f, .3f, .1f);
            sparks(ArcheryRefGold, 2 + rng.Next(2), 2.1f, 2.1f, .15f, .3f, .4f);
        }

        // Score text [D ScoreTextUI]: centre of the screen, 90 px, white (misses
        // #808080); grows vertically from 0 in 0.3 s while fading in over 0.2 s,
        // fades out over 0.3 s after 0.7 s.
        private void ArcheryRefPop(ArcheryRefView v, string word, Color ink)
        {
            var holder = new GameObject("Archery.Pop", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(v.Hud, false); holder.anchorMin = holder.anchorMax = new Vector2(0, 1); holder.pivot = new Vector2(.5f, .5f);
            holder.sizeDelta = new Vector2(375, 250); holder.anchoredPosition = new Vector2(360, -v.H / 2);
            var text = ReviewText(holder, word, 0, 0, 375, 250, 90, ink);
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; text.name = "Archery.Pop.Text";
            Debug.Log("ReferenceArchery pop=" + word);
            if (MotionInstant) { Destroy(holder.gameObject, .1f); return; }
            var group = holder.GetComponent<CanvasGroup>();
            group.alpha = 0; holder.localScale = new Vector3(1, 0, 1);
            VersusAnimate(v.Session, 0, .3f, t =>
            {
                if (holder == null) return;
                holder.localScale = new Vector3(1, 1 - (1 - t) * (1 - t), 1);
                group.alpha = Mathf.Clamp01(t / .667f);
            }, null);
            VersusAnimate(v.Session, 1.0f, .3f, t => { if (group != null) group.alpha = 1 - t; }, () => { if (holder != null) Destroy(holder.gameObject); });
        }

        // Touch area hint [D TouchAreaGraphic]: fades in over 0.2 s, holds 1 s, fades out over 0.2 s.
        private void ArcheryRefShowTouchZone(ArcheryRefView v, bool withHint)
        {
            v.Hint.gameObject.SetActive(withHint);
            var group = v.TouchZone.GetComponent<CanvasGroup>();
            if (MotionInstant) { group.alpha = 0; return; }
            group.alpha = 0;
            VersusFade(v.Session, group, 1, .2f, 0, false);
            VersusFade(v.Session, group, 0, .2f, 1.2f, false);
        }

        // Bot's turn banner [D BotsTurnText]: #46303AC8 pill 401 x 84 px with a
        // #00C2F0 glow from the top of the screen; it pulses between 0.195 and
        // 0.235 scale every 0.675 s and fades in / out over 0.2 s. [I] placed under
        // the shell's score bar.
        private RectTransform ArcheryRefBotBanner(ArcheryRefView v)
        {
            var holder = new GameObject("Archery.BotBanner", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(v.Hud, false); Place(holder, 0, 0, 720, v.H);
            holder.GetComponent<CanvasGroup>().blocksRaycasts = false;
            float y = 262;
            var glow = ArcheryRefNode(holder, "Archery.BotBanner.Glow", ArcheryRefGradientSprite(), ArcheryRefBlue, 360, y - 118, 1953, 611);
            glow.GetComponent<Image>().color = new Color(ArcheryRefBlue.r, ArcheryRefBlue.g, ArcheryRefBlue.b, .55f);
            var pill = new GameObject("Archery.BotBanner.Pill", typeof(RectTransform)).GetComponent<RectTransform>();
            pill.SetParent(holder, false); PlaceCentered(pill, 360 - 200.5f, y - 42, 401, 84);
            var plate = Panel(pill, ArcheryRefBannerFill); plate.GetComponent<Image>().raycastTarget = false; Stretch(plate); ReviewPlate(plate, ArcheryRefBannerFill, 42);
            var text = ReviewText(pill, Loc.T("Bot's turn"), 0, 0, 401, 84, 44, Color.white);
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; text.name = "Archery.BotBanner.Text";
            v.BotBanner = holder;
            if (MotionInstant) return holder;
            var group = holder.GetComponent<CanvasGroup>(); group.alpha = 0;
            VersusFade(v.Session, group, 1, .2f, 0, false);
            int session = v.Session;
            Action<float> pulse = null;
            pulse = from =>
            {
                VersusAnimate(session, 0, .675f, t =>
                {
                    if (pill == null) return;
                    float s = from < 1.1f ? Mathf.Lerp(1, 1.205f, t) : Mathf.Lerp(1.205f, 1, t);
                    pill.localScale = new Vector3(s, s, 1);
                }, () => { if (pill != null && holder.name == "Archery.BotBanner") pulse(from < 1.1f ? 1.205f : 1f); });
            };
            pulse(1);
            return holder;
        }

        private void ArcheryRefEndBotBanner(ArcheryRefView v, RectTransform banner)
        {
            if (banner == null) return;
            banner.name = "Archery.BotBanner.Leaving";
            if (v.BotBanner == banner) v.BotBanner = null;
            VersusFade(v.Session, banner.GetComponent<CanvasGroup>(), 0, .2f, 0, true);
        }

        private void ArcheryRefNextRound(ArcheryRefView v)
        {
            var m = _archeryRef;
            v.Busy = true;
            ArcheryRefBanner(v, Loc.T("ROUND") + " " + (m.Round + 1), Loc.T("The target moves back"));
            ArcheryRefLog(v, "round");
            double from = v.ShownDist, to = m.Distance;
            // Old arrows fade, then the target slides back ([D] move countdown 0.5 s, move 0.2 s).
            VersusAnimate(v.Session, .5f, .5f, t =>
            {
                v.ShownDist = from + (to - from) * t * t * (3 - 2 * t);
                foreach (Transform child in v.Stuck) { var img = child.GetComponent<Image>(); if (img != null) img.color = new Color(1, 1, 1, 1 - t); }
                ArcheryRefDraw(v);
            }, () =>
            {
                v.ShownDist = to; v.ShownRound = m.Round;
                ArcheryRefDrawStuck(v);
                ArcheryRefDraw(v);
                VersusAfter(v.Session, .35f, () => { v.Busy = false; ArcheryRefStartTurn(v); });
            });
        }

        private void ArcheryRefBanner(ArcheryRefView v, string title, string detail)
        {
            var old = v.Page.Find("Archery.Banner"); if (old != null) Destroy(old.gameObject);
            var holder = new GameObject("Archery.Banner", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(v.Page, false); Place(holder, 0, 0, 720, ReviewHeight);
            holder.GetComponent<CanvasGroup>().blocksRaycasts = false;
            float cy = ReviewHeight * .62f;
            var plate = Panel(holder, new Color(.08f, .12f, .1f, .82f)); plate.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(plate, 80, cy - 90, 560, 180); ReviewPlate(plate, new Color(.08f, .12f, .1f, .82f), 36);
            var head = ReviewText(holder, title, 80, cy - 84, 560, 100, 80, ArcheryRefGold);
            head.alignment = TextAnchor.MiddleCenter; head.raycastTarget = false; head.name = "Archery.Banner.Title";
            var sub = ReviewText(holder, detail, 80, cy + 14, 560, 56, 30, Color.white);
            sub.alignment = TextAnchor.MiddleCenter; sub.raycastTarget = false;
            Debug.Log("ReferenceArchery banner=" + title);
            if (MotionInstant) { Destroy(holder.gameObject, .1f); return; }
            UiMotion.Pop(holder, 0f, .3f);
            VersusFade(v.Session, holder.GetComponent<CanvasGroup>(), 0, .3f, 1.1f, true);
        }

        private void ArcheryRefStartTurn(ArcheryRefView v)
        {
            if (v.Session != _screenSession) return;
            var m = _archeryRef;
            if (m.Over) { ArcheryRefFinishMatch(v); return; }
            if (v.ShownRound != m.Round) { v.ShownRound = m.Round; v.ShownDist = m.Distance; ArcheryRefDrawStuck(v); }
            bool bot = m.VsBot && m.Current == 1;
            if (!bot)
            {
                if (v.BotBanner != null) ArcheryRefEndBotBanner(v, v.BotBanner);
                ArcheryRefDraw(v);
                if (m.ShotInSet == 0) VersusYourTurn(v.Session, v.Page, m.Current == 0 ? VersusArcCoral : VersusArcBlue, .2f, false);
                ArcheryRefShowTouchZone(v, m.Shots == 0);
                ArcheryRefLog(v, "turn");
                return;
            }
            v.Busy = true;
            ArcheryRefDraw(v);
            if (v.BotBanner == null) ArcheryRefBotBanner(v);
            double aimX, aimY, hold;
            m.PlanBot(out aimX, out aimY, out hold);
            ArcheryRefLog(v, "bot plan aim=" + aimX.ToString("0.00") + "," + aimY.ToString("0.00") + " hold=" + hold.ToString("0.0"));
            if (MotionInstant)
            {
                ArcheryRefShoot(v, aimX, aimY, hold);
                return;
            }
            // [D] bot delay to touch 1 s; then it draws, steadies onto its aim and lets go.
            VersusAfter(v.Session, (float)ArcheryRefRules.BotDelayToTouch, () =>
            {
                double sx, sy; m.InitialAim(out sx, out sy);
                v.BotAiming = true; v.Hold = 0; v.StartX = sx; v.StartY = sy; v.AimX = sx; v.AimY = sy;
                ArcheryRefZoom(v, 1, .25f);
                VersusAnimate(v.Session, 0, (float)hold, t =>
                {
                    v.Hold = t * hold;
                    v.Pull = Mathf.Clamp01((float)(v.Hold / ArcheryRefRules.PullTime));
                    float e = t * t * (3 - 2 * t);
                    v.AimX = sx + (aimX - sx) * e; v.AimY = sy + (aimY - sy) * e;
                    ArcheryRefDraw(v);
                }, () =>
                {
                    v.BotAiming = false;
                    ArcheryRefShoot(v, aimX, aimY, hold);
                });
            });
        }

        private void ArcheryRefFinishMatch(ArcheryRefView v)
        {
            var m = _archeryRef;
            v.Busy = true;
            ArcheryRefDraw(v);
            ArcheryRefLog(v, "result");
            if (m.Winner == 0) AnalyticsWin("112_ARCHERY2", m.Score[0]); else if (m.Winner == 1) AnalyticsLoss("112_ARCHERY2", m.Score[0]); else AnalyticsDraw("112_ARCHERY2", m.Score[0]);
            int outcome = m.Winner == 0 ? 1 : m.Winner == 1 ? 2 : 3;
            Action show = () => VersusRoundEnd("Archery", outcome, m.VsBot, () =>
            {
                _archeryRef = m.Rematch(); ArcheryRefStore(); ShowReferenceArchery();
                AnalyticsNextLevel("112_ARCHERY2");
            }, () => BackToLobby("112_ARCHERY2"));
            if (MotionInstant) { show(); return; }
            VersusAfter(v.Session, 1.0f, show);
        }

        // ---- helpers ----

        private sealed class ArcheryRefTouch : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action<Vector2> Down, Drag;
            public Action Up;
            private int _pointer = int.MinValue;

            private bool Local(PointerEventData data, out Vector2 local)
            {
                Vector2 p;
                bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out p);
                local = new Vector2(p.x, -p.y);
                return ok;
            }

            public void OnPointerDown(PointerEventData data)
            {
                if (_pointer != int.MinValue) return;
                Vector2 p; if (!Local(data, out p)) return;
                _pointer = data.pointerId;
                if (Down != null) Down(p);
            }
            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
            public void OnDrag(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                Vector2 p; if (Drag != null && Local(data, out p)) Drag(p);
            }
            public void OnPointerUp(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                _pointer = int.MinValue;
                if (Up != null) Up();
            }
        }

        private sealed class ArcheryRefDriver : MonoBehaviour
        {
            public Action<float> Tick;
            private void Update() { if (Tick != null) Tick(Mathf.Min(Time.unscaledDeltaTime, .1f)); }
            private void OnDestroy() { Tick = null; }
        }
    }
}
