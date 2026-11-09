import { test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { delivery, sha256 } from '../content-inventory.mjs';
import { safeVersion, validateHttps, verifyRelease } from '../release-package.mjs';

const fixture = run => {
  const parent = path.join(delivery, 'docs/reports/fixtures');
  fs.mkdirSync(parent, { recursive: true });
  const directory = fs.mkdtempSync(path.join(parent, 'release-'));
  const bytes = Buffer.from('actual bundle bytes');
  fs.writeFileSync(path.join(directory, 'a.bundle'), bytes);
  const manifest = { contentVersion: 'v1', files: [{ path: 'a.bundle', bytes: bytes.length, sha256: sha256(bytes) }] };
  const save = () => fs.writeFileSync(path.join(directory, 'release-manifest.json'), JSON.stringify(manifest));
  save();
  try { run(directory, manifest, save); }
  finally { fs.rmSync(directory, { recursive: true, force: true }); }
};
test('immutable manifest verifies actual bytes and detects corrupt cache/package', () => fixture(directory => {
  assert.equal(verifyRelease(directory).contentVersion, 'v1');
  fs.writeFileSync(path.join(directory, 'a.bundle'), 'truncated');
  assert.throws(() => verifyRelease(directory), /mismatch/);
}));
test('manifest rejects traversal and duplicate mappings', () => fixture((directory, manifest, save) => {
  manifest.files.push({ ...manifest.files[0] }); save();
  assert.throws(() => verifyRelease(directory), /Duplicate/);
  manifest.files = [{ ...manifest.files[0], path: '../a.bundle' }]; save();
  assert.throws(() => verifyRelease(directory), /Unsafe/);
}));
test('manifest rejects empty release, missing file and unlisted payloads', () => fixture((directory, manifest, save) => {
  fs.writeFileSync(path.join(directory, 'extra.dat'), 'not declared');
  assert.throws(() => verifyRelease(directory), /Undeclared/);
  fs.unlinkSync(path.join(directory, 'extra.dat'));
  fs.unlinkSync(path.join(directory, 'a.bundle'));
  assert.throws(() => verifyRelease(directory), /ENOENT/);
  manifest.files = []; save();
  assert.throws(() => verifyRelease(directory), /Empty/);
}));
test('version identifiers cannot become filesystem paths', () => {
  for (const input of ['', '../v1', 'a/b', 'a\\b', 'a..b', '.v1', 'a?token=secret']) assert.throws(() => safeVersion(input));
  assert.equal(safeVersion('inkstone-20261106-001'), 'inkstone-20261106-001');
});
test('cloud URL rejects cleartext, credentials and query tokens', () => {
  for (const input of ['http://example.com', 'https://key:secret@example.com', 'https://example.com?token=secret', 'https://example.invalid']) assert.throws(() => validateHttps(input));
  assert.equal(validateHttps('https://assets.example.com/inkstone/'), 'https://assets.example.com/inkstone');
});
