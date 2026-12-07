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
        private static readonly FillColors[] MultiFillPalette = {
            FillSet(0x95C863, 0x6DA43C, 0x253312, 0xF0F49D),
            FillSet(0xF393C1, 0xD16FA0, 0x422335, 0xFED8F1),
            FillSet(0xFF834D, 0xE56B3C, 0x4A2213, 0xFFE3C4),
            FillSet(0x7DB8F2, 0x4A8FD8, 0x14304D, 0xDDEEFF),
            FillSet(0xB792E6, 0x9068C9, 0x2E1B47, 0xEFE2FF),
            FillSet(0xF6D04D, 0xDCAE22, 0x4A3A08, 0xFFF7C9)
        };

        private void ShowReferenceMultiFill() { ShowReferenceFill(true); }
    }
}
