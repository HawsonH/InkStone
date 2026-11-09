import { test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { inventory, groupFor, assertInside, readUnity, project, delivery } from '../content-inventory.mjs';

test('all current authored art keys, ten designs and thirteen pages are exported', () => {
  const index = inventory();
  assert.equal(index.content.designs.length, 10);
  assert.equal(index.scenes.filter(scene => !scene.local).length, 13);
  assert.equal(new Set(index.art.map(entry => entry.key)).size, index.art.length);
  assert.ok(index.art.every(entry => entry.path && entry.fileId));
  for (const design of index.content.designs) {
    for (const raw of design.SupportedRawStoneContentIds) {
      const base = `stone/inkstone/${raw}/${design.DesignId}/`;
      assert.ok(index.art.some(entry => entry.key === `${base}draft/main`));
      for (const process of ['carving','polishing','waxing']) {
        const numbers = index.art.filter(entry => entry.key.startsWith(`${base}process/${process}/`))
          .map(entry => Number(entry.key.split('/').at(-1))).sort((a,b) => a-b);
        assert.ok(numbers.length >= 2);
        assert.deepEqual(numbers, Array.from({ length: numbers.length }, (_,i) => i + 1));
      }
    }
  }
});
test('Unity subasset file IDs retain exact 64-bit values', () => {
  const source = fs.readFileSync(path.join(project, 'Assets/GameContent/Config/ArtSpriteCatalog.asset'), 'utf8');
  const result = readUnity(path.join(project, 'Assets/GameContent/Config/ArtSpriteCatalog.asset'))[0].MonoBehaviour;
  for (const entry of result._entries) {
    const id = String(entry._sprite.fileID);
    assert.ok(source.includes(`fileID: ${id},`));
  }
});
test('design/process and public media have separate remote groups', () => {
  assert.equal(groupFor('Assets/a.png', ['stone/inkstone/raw/design/process/waxing/001']), 'design/raw/design/waxing');
  assert.equal(groupFor('Assets/a.ogg'), 'shared/audio');
  assert.equal(groupFor('Assets/a.otf'), 'shared/fonts');
});
test('path guard rejects source project, root itself, sibling-prefix and traversal', () => {
  for (const unsafe of [delivery, project + '/../../Assets', delivery + '-other/file']) assert.throws(() => assertInside(delivery, unsafe));
  assert.doesNotThrow(() => assertInside(delivery, path.join(delivery, 'cloud-release/safe/file')));
});
