mergeInto(LibraryManager.library, {
  $InkStoneSave: {
    api: function () {
      if (typeof wx !== 'undefined') return wx;
      if (typeof GameGlobal !== 'undefined' && GameGlobal.wx) return GameGlobal.wx;
      throw new Error('WeChat storage unavailable');
    },
    read: function (key) {
      try {
        var value = InkStoneSave.api().getStorageSync(key);
        if (value !== '' && value !== undefined && typeof value !== 'string') throw new Error('Invalid stored type');
        return JSON.stringify({ ok: true, value: value || '' });
      } catch (error) {
        return JSON.stringify({ ok: false, error: 'storage-read-failed' });
      }
    },
    write: function (key, value) {
      try {
        // Do not use the SDK's deferred PlayerPrefs queue for business commits:
        // this call returns only after the platform storage operation succeeds.
        InkStoneSave.api().setStorageSync(key, value);
        return JSON.stringify({ ok: true });
      } catch (error) {
        return JSON.stringify({ ok: false, error: 'storage-write-failed' });
      }
    }
  },
  InkStoneSaveRead__deps: ['$InkStoneSave'],
  InkStoneSaveRead: function (key) { return stringToNewUTF8(InkStoneSave.read(UTF8ToString(key))); },
  InkStoneSaveWrite__deps: ['$InkStoneSave'],
  InkStoneSaveWrite: function (key, value) { return stringToNewUTF8(InkStoneSave.write(UTF8ToString(key), UTF8ToString(value))); },
  InkStoneSaveFree: function (pointer) { _free(pointer); }
});
