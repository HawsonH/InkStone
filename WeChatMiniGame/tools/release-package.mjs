import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { assertInside, delivery, project, filesUnder, inventory, writeJson, sha256 } from './content-inventory.mjs';

export const safeVersion = value => {
  if (typeof value !== 'string' || !/^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$/.test(value) || value.includes('..')) throw new Error('Invalid immutable content version.');
  return value;
};
export const readConfig = () => JSON.parse(fs.readFileSync(path.join(delivery, 'tools', fs.existsSync(path.join(delivery, 'tools/config.local.json')) ? 'config.local.json' : 'config.example.json'), 'utf8'));
export const validateHttps = value => {
  const url = new URL(value);
  if (url.protocol !== 'https:' || url.username || url.password || url.search || url.hash || url.hostname.endsWith('.invalid')) throw new Error('A real HTTPS base URL without credentials, query or fragment is required.');
  return url.href.replace(/\/$/, '');
};
export const verifyRelease = directory => {
  assertInside(delivery, directory);
  const manifest = JSON.parse(fs.readFileSync(path.join(directory, 'release-manifest.json'), 'utf8'));
  safeVersion(manifest.contentVersion);
  const declared = new Set();
  for (const item of manifest.files) {
    if (declared.has(item.path)) throw new Error(`Duplicate release path ${item.path}`);
    const target = path.resolve(directory, item.path);
    assertInside(directory, target);
    declared.add(item.path);
    const bytes = fs.readFileSync(target);
    if (bytes.length !== item.bytes || sha256(bytes) !== item.sha256) throw new Error(`Release hash/size mismatch: ${item.path}`);
  }
  if (!manifest.files.length) throw new Error('Empty release is not valid.');
  for (const file of filesUnder(directory)) {
    const relative = path.relative(directory, file).replaceAll('\\', '/');
    if (relative !== 'release-manifest.json' && !declared.has(relative)) throw new Error(`Undeclared file in immutable release: ${relative}`);
  }
  return manifest;
};

const stageSources = () => {
  const config = readConfig();
  const version = safeVersion(config.contentVersion);
  const root = path.join(delivery, 'cloud-release/staging', version);
  assertInside(delivery, root);
  if (fs.existsSync(root)) { verifyRelease(root); console.log(`Existing staging is immutable and valid: ${root}`); return; }
  const index = inventory();
  fs.mkdirSync(root, { recursive: true });
  const fileList = [];
  const copy = relative => {
    const source = path.resolve(project, relative);
    assertInside(project, source);
    const target = path.join(root, 'source', relative);
    assertInside(root, target);
    fs.mkdirSync(path.dirname(target), { recursive: true });
    fs.copyFileSync(source, target, fs.constants.COPYFILE_EXCL);
  };
  for (const asset of index.assets) { copy(asset.path); copy(`${asset.path}.meta`); }
  const authored = filesUnder(path.join(project, 'Assets/GameContent')).filter(file => file.endsWith('.asset'));
  for (const file of authored) { const relative = path.relative(project, file); copy(relative); copy(`${relative}.meta`); }
  copy('Assets/Bootstrap/Scenes/Bootstrap.unity');
  copy('Assets/GameSystems/GameFlow/Unity/GameFlowInstaller.cs');
  writeJson(path.join(root, 'content-config.json'), index.content);
  writeJson(path.join(root, 'source-index.json'), index);
  for (const file of filesUnder(root)) {
    const bytes = fs.readFileSync(file);
    fileList.push({ path: path.relative(root, file).replaceAll('\\', '/'), bytes: bytes.length, sha256: sha256(bytes) });
  }
  writeJson(path.join(root, 'release-manifest.json'), { schemaVersion: 1, kind: 'source-staging-NOT-runtime-addressables', contentVersion: version,
    clientVersion: config.clientVersion, compatibleUnity: config.unityVersion, files: fileList });
  verifyRelease(root);
  console.log(`Verified source staging: ${fileList.length} files, no player saves or credentials. Not a runtime cloud build.`);
};

const sealRuntime = () => {
  const config = readConfig();
  validateHttps(config.httpsBaseUrl);
  const version = safeVersion(config.contentVersion);
  const input = path.join(project, 'ServerData', version, 'WebGL');
  const evidence = JSON.parse(fs.readFileSync(path.join(delivery, 'docs/reports/cloud-build.json'), 'utf8'));
  if (evidence.status !== 'passed' || evidence.contentVersion !== version || evidence.unityVersion !== '6000.5.0f1') throw new Error('Matching successful Unity cloud build evidence is required.');
  const root = path.join(delivery, 'cloud-release/versions', version);
  if (fs.existsSync(root)) throw new Error('Immutable release already exists; choose a NEW version.');
  const files = filesUnder(input);
  if (!files.some(file => file.endsWith('.bundle')) || !files.some(file => /catalog.*\.(json|bin)$/.test(file))) throw new Error('Addressables runtime bundles/catalog are missing.');
  fs.mkdirSync(root, { recursive: true });
  const manifestFiles = [];
  for (const file of files) {
    const relative = path.relative(input, file).replaceAll('\\', '/');
    const target = path.join(root, relative);
    assertInside(root, target);
    fs.mkdirSync(path.dirname(target), { recursive: true });
    fs.copyFileSync(file, target, fs.constants.COPYFILE_EXCL);
    const bytes = fs.readFileSync(target);
    manifestFiles.push({ path: relative, bytes: bytes.length, sha256: sha256(bytes), dependencies: /catalog.*\.(json|bin)$/.test(relative) ? files.filter(f => f.endsWith('.bundle')).map(f => path.relative(input,f).replaceAll('\\','/')) : [], dependencySource: 'Addressables runtime catalog; manifest dependencies are publication requirements, not eager downloads' });
  }
  writeJson(path.join(root, 'release-manifest.json'), { schemaVersion: 1, kind: 'runtime-addressables', contentVersion: version,
    clientVersion: config.clientVersion, compatibleUnity: '6000.5.0f1', files: manifestFiles });
  verifyRelease(root);
  console.log(`Sealed runtime version ${version}. Not uploaded.`);
};

const planUpload = version => {
  const config = readConfig();
  const base = validateHttps(config.httpsBaseUrl);
  const root = path.join(delivery, 'cloud-release/versions', safeVersion(version ?? config.contentVersion));
  const manifest = verifyRelease(root);
  if (manifest.kind !== 'runtime-addressables') throw new Error('Source staging may not be uploaded as runtime content.');
  const prefix = `${base}/${manifest.contentVersion}/WebGL`;
  writeJson(path.join(delivery, 'cloud-release/upload-plan.json'), { action: 'manual-upload-only', createsCloudResources: false, version: manifest.contentVersion,
    files: [...manifest.files.map(file => ({ local: path.join(root, file.path), objectKey: `${manifest.contentVersion}/WebGL/${file.path}`, url: `${prefix}/${file.path.split('/').map(encodeURIComponent).join('/')}`, sha256: file.sha256 })),
      { local: path.join(root, 'release-manifest.json'), objectKey: `${manifest.contentVersion}/WebGL/release-manifest.json`, url: `${prefix}/release-manifest.json` }],
    activation: { catalogUrl: `${prefix}/${manifest.files.find(file => /catalog.*\.(json|bin)$/.test(file.path)).path}`, note: 'Upload and verify every object BEFORE updating deployment pointer. Rollback uses the same command with a previous sealed version.' } });
  console.log(`Upload/rollback plan created for ${manifest.contentVersion}. No network upload performed.`);
};

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const [command, version] = process.argv.slice(2);
  if (command === 'stage-source') stageSources();
  else if (command === 'seal-runtime') sealRuntime();
  else if (command === 'plan-upload' || command === 'plan-rollback') planUpload(version);
  else if (command === 'verify') console.log(verifyRelease(path.resolve(version)));
  else throw new Error('Use stage-source, seal-runtime, plan-upload [version], plan-rollback [version], or verify <directory>.');
}
