mergeInto(LibraryManager.library, {
  InkStoneHaptic: function (strength) {
    try {
      var api = typeof wx !== 'undefined' ? wx : typeof GameGlobal !== 'undefined' ? GameGlobal.wx : null;
      if (!api || !api.vibrateShort) return;
      api.vibrateShort({ type: ['light', 'medium', 'heavy'][Math.max(0, Math.min(2, strength))], fail: function () {} });
    } catch (error) { /* Unsupported platforms are intentionally silent. */ }
  }
});
