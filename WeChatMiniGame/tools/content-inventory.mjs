import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { parseAllDocuments } from 'yaml';

export const delivery = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const project = path.join(delivery, 'unity-project');
export const sha256 = bytes => crypto.createHash('sha256').update(bytes).digest('hex');
export const writeJson = (file, value) => {
  assertInside(delivery, file);
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, JSON.stringify(value, null, 2) + '\n');
};
export const assertInside = (root, target) => {
  const relative = path.relative(root, path.resolve(target));
  if (!relative || relative.startsWith('..') || path.isAbsolute(relative)) throw new Error(`Unsafe path: ${target}`);
  let cursor = path.resolve(target);
  while (cursor !== root) {
    if (fs.existsSync(cursor) && fs.lstatSync(cursor).isSymbolicLink()) throw new Error(`Link not allowed: ${cursor}`);
    cursor = path.dirname(cursor);
  }
};
export const filesUnder = directory => fs.readdirSync(directory, { withFileTypes: true }).sort((a,b) => a.name.localeCompare(b.name)).flatMap(entry => {
  const file = path.join(directory, entry.name);
  if (entry.isSymbolicLink()) throw new Error(`Link not allowed: ${file}`);
  return entry.isDirectory() ? filesUnder(file) : [file];
});
export const readUnity = file => {
  // Unity uses its own YAML tag and a per-document anchor. Strip only these
  // directives, then let a YAML parser handle values, escaping and mappings.
  const yaml = fs.readFileSync(file, 'utf8').replace(/^%.*\r?\n/gm, '')
    .replace(/^--- !u!\d+ &(-?\d+)(?: stripped)?\s*$/gm, '---');
  const normalize = value => {
    if (typeof value === 'bigint') return value > BigInt(Number.MAX_SAFE_INTEGER) || value < BigInt(Number.MIN_SAFE_INTEGER) ? value.toString() : Number(value);
    if (Array.isArray(value)) return value.map(normalize);
    if (value && typeof value === 'object') return Object.fromEntries(Object.entries(value).map(([key, child]) => [key, normalize(child)]));
    return value;
  };
  return parseAllDocuments(yaml, { intAsBigInt: true }).map(document => {
    if (document.errors.length) throw document.errors[0];
    return normalize(document.toJS());
  });
};

export const groupFor = (assetPath, keys = []) => {
  const process = keys.map(key => key.match(/^stone\/inkstone\/([^/]+)\/([^/]+)\/process\/([^/]+)\//)).find(Boolean);
  if (process) return `design/${process[1]}/${process[2]}/${process[3]}`;
  const design = keys.map(key => key.match(/^stone\/inkstone\/([^/]+)\/([^/]+)\//)).find(Boolean);
  if (design) return `design/${design[1]}/${design[2]}/preview`;
  if (keys.some(key => key.startsWith('stone/raw/'))) return 'raw-previews';
  if (assetPath.includes('/Locations/')) return 'locations';
  if (/\.(ogg|wav|mp3)$/i.test(assetPath)) return 'shared/audio';
  if (/\.(otf|ttf)$/i.test(assetPath)) return 'shared/fonts';
  const module = assetPath.match(/^Assets\/SceneModules\/([^/]+)\//)?.[1];
  return module ? `page/${module.toLowerCase()}` : 'shared/ui';
};

export const inventory = () => {
  const all = filesUnder(path.join(project, 'Assets'));
  const guidToPath = new Map();
  for (const file of all.filter(file => file.endsWith('.meta'))) {
    const metadata = readUnity(file)[0];
    const guid = metadata?.guid;
    if (!guid) continue;
    if (guidToPath.has(guid)) throw new Error(`Duplicate GUID ${guid}`);
    guidToPath.set(guid, path.relative(project, file.slice(0, -5)).replaceAll('\\', '/'));
  }
  const catalog = readUnity(path.join(project, 'Assets/GameContent/Config/ArtSpriteCatalog.asset'))[0].MonoBehaviour;
  const art = catalog._entries.map(entry => ({ key: entry._key, fallbackKind: entry._fallbackKind,
    guid: entry._sprite?.guid ?? '', fileId: entry._sprite?.fileID, path: guidToPath.get(entry._sprite?.guid) ?? null }));
  const seen = new Set();
  for (const entry of art) {
    if (seen.has(entry.key)) throw new Error(`Duplicate art key ${entry.key}`);
    if (!entry.path || !entry.fileId) throw new Error(`Missing exact art reference ${entry.key}`);
    seen.add(entry.key);
  }
  const keysByPath = new Map();
  for (const entry of art) keysByPath.set(entry.path, [...(keysByPath.get(entry.path) ?? []), entry.key]);
  const assets = all.filter(file => /\.(png|jpg|jpeg|ogg|wav|mp3|otf|ttf)$/i.test(file)).map(file => {
    const relative = path.relative(project, file).replaceAll('\\', '/');
    const bytes = fs.readFileSync(file);
    const meta = readUnity(`${file}.meta`)[0];
    const keys = keysByPath.get(relative) ?? [];
    return { path: relative, guid: meta.guid, bytes: bytes.length, sha256: sha256(bytes), group: groupFor(relative, keys), artKeys: keys };
  });
  const bootstrap = readUnity(path.join(project, 'Assets/Bootstrap/Scenes/Bootstrap.unity'))
    .map(doc => doc?.MonoBehaviour).find(component => component?._scenes && component?._designs);
  if (!bootstrap || bootstrap._designs.length !== 10) throw new Error('Expected ten actual authored designs in Bootstrap.');
  const buildSettings = readUnity(path.join(project, 'ProjectSettings/EditorBuildSettings.asset'))[0].EditorBuildSettings;
  const scenes = buildSettings.m_Scenes.filter(scene => scene.enabled).map(scene => ({ path: scene.path, guid: scene.guid, local: scene.path.includes('/Bootstrap/') }));
  if (scenes.filter(scene => !scene.local).length !== 13) throw new Error('Expected all thirteen registered pages.');
  const content = { scenes: bootstrap._scenes, designs: bootstrap._designs, displayNames: bootstrap._displayNames,
    initialState: { coins: bootstrap._initialCoins, stamina: bootstrap._initialStamina, maximumStamina: bootstrap._maximumStamina },
    locationCatalog: readUnity(path.join(project, 'Assets/GameContent/Art/Locations/LocationCatalog.asset'))[0].MonoBehaviour };
  const resources = all.filter(file => file.includes(`${path.sep}Resources${path.sep}`) && !file.endsWith('.meta'))
    .map(file => path.relative(project, file).replaceAll('\\', '/'));
  return { schemaVersion: 1, status: 'source-inventory-not-runtime-bundles', assets, art, scenes, content, resources,
    warnings: ['Serialized strong catalogs and Resources still need fork-only migration and build-dependency audit.',
      'Order definitions are authored in C#; retain copied GameFlowInstaller source until Unity export serializes the actual definitions.'] };
};

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const result = inventory();
  writeJson(path.join(delivery, 'cloud-release', 'source-index.json'), result);
  console.log(`Indexed ${result.assets.length} source assets, ${result.art.length} exact art keys, ${result.scenes.length - 1} pages and ${result.content.designs.length} designs.`);
}
