import { test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { delivery } from '../content-inventory.mjs';

const bridge = (file, wx) => {
  const library = {};
  const context = vm.createContext({ wx, LibraryManager: { library }, mergeInto: Object.assign,
    UTF8ToString: value => value, stringToNewUTF8: value => value, _free: () => {} });
  vm.runInContext(fs.readFileSync(path.join(delivery, 'unity-project/Assets/WeChat/Plugins/WebGL', file), 'utf8'), context);
  if (library.$InkStoneSave) context.InkStoneSave = library.$InkStoneSave;
  return library;
};
test('native save bridge round-trips local document bytes without queued SDK cache', () => {
  const values = new Map();
  const b = bridge('InkStoneLocalStorage.jslib', { getStorageSync: key => values.get(key), setStorageSync: (key,value) => values.set(key,value) });
  assert.equal(JSON.parse(b.InkStoneSaveWrite('key', '{"rawId":"石头"}')).ok, true);
  assert.equal(JSON.parse(b.InkStoneSaveRead('key')).value, '{"rawId":"石头"}');
});
test('missing local save is empty, platform errors are not treated as an empty game', () => {
  const b = bridge('InkStoneLocalStorage.jslib', { getStorageSync: key => { if (key === 'bad') throw new Error('fail'); return ''; } });
  assert.deepEqual(JSON.parse(b.InkStoneSaveRead('new')), { ok: true, value: '' });
  assert.equal(JSON.parse(b.InkStoneSaveRead('bad')).ok, false);
});
test('quota failure is returned to transaction caller', () => {
  const b = bridge('InkStoneLocalStorage.jslib', { setStorageSync: () => { throw new Error('quota'); } });
  assert.equal(JSON.parse(b.InkStoneSaveWrite('key', 'value')).ok, false);
});
test('unexpected stored object is corruption, not an implicit string conversion', () => {
  const b = bridge('InkStoneLocalStorage.jslib', { getStorageSync: () => ({ value: 'bad' }) });
  assert.equal(JSON.parse(b.InkStoneSaveRead('key')).ok, false);
});
test('haptic adapter maps intensity and unsupported devices are silent', () => {
  const calls = [];
  const b = bridge('InkStoneHaptics.jslib', { vibrateShort: options => calls.push(options.type) });
  [0,1,2].forEach(value => b.InkStoneHaptic(value));
  assert.deepEqual(calls, ['light','medium','heavy']);
  assert.doesNotThrow(() => bridge('InkStoneHaptics.jslib', undefined).InkStoneHaptic(1));
});
