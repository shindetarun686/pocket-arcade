namespace PocketArcade
{
    // Multi-Color Fill (108_FILL2) following the user's 2026-11-24 recording
    // (UIReview/specs-20261124/108_FILL2.md) and the APK sheet, whose prefab is
    // identical to Block Fill's. It shares the Block Fill screen
    // (PocketArcadeApp.ReferenceBlockFill.cs): several coloured start tiles, one
    // line per colour, lines may not cross, every tile must be covered;
    // Restart greys until the first line is committed; end stars, start dots and
    // a simultaneous wave per line before the shared praise transition.
    public sealed partial class PocketArcadeApp
    {
        // Line colours in order of use. Green, pink and orange (with the light
        // wave colours of green and pink) are measured from the recording; the
        // rest are our own.
        // Paper mock-up colours (tile tint, line, start disc, wave): green, rose, gold, blue, maroon, plum.
        private static readonly FillColors[] MultiFillPalette = {
            FillSet(0xC2D6C2, 0x4F9A7A, 0x1F6048, 0xE4F1E4),
            FillSet(0xE6BEC0, 0xB0475A, 0x8B1D35, 0xF6DCDC),
            FillSet(0xEBD7A8, 0xC9A24A, 0x8B6914, 0xFAF0CF),
            FillSet(0xC4D3DA, 0x4F86B8, 0x285583, 0xE2EDF5),
            FillSet(0xD9B3BC, 0x7A1F3D, 0x4F1226, 0xF1D9DE),
            FillSet(0xD6C3D6, 0x7B4E8C, 0x4E2C5C, 0xEBDDEF)
        };

        private void ShowReferenceMultiFill() { ShowReferenceFill(true); }
    }
}
