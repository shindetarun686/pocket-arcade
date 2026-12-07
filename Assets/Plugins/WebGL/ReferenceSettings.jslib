// Actual WebGL drawing-buffer scale. The CSS display size is unchanged.
// The custom Web template also sets matchWebGLToCanvasSize:false, as required
// by Unity's official "Configure a Web Canvas size" documentation.
mergeInto(LibraryManager.library, {
  PocketArcadeSetResolutionScale: function (scale) {
    var canvas = Module['canvas'];
    if (!canvas) return 0;
    Module['matchWebGLToCanvasSize'] = false;
    canvas.pocketArcadeRenderScale = Math.max(0.5, Math.min(1, scale));
    if (!canvas.pocketArcadeApplyRenderScale) {
      canvas.pocketArcadeApplyRenderScale = function () {
        var ratio = window.devicePixelRatio || 1;
        var width = Math.max(1, Math.round(canvas.clientWidth * ratio * canvas.pocketArcadeRenderScale));
        var height = Math.max(1, Math.round(canvas.clientHeight * ratio * canvas.pocketArcadeRenderScale));
        if (typeof Module['setCanvasSize'] === 'function') Module['setCanvasSize'](width, height, false);
        else { canvas.width = width; canvas.height = height; }
      };
      window.addEventListener('resize', canvas.pocketArcadeApplyRenderScale);
    }
    canvas.pocketArcadeApplyRenderScale();
    return 1;
  }
});
