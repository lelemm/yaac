// Every target fetches its own daemon. Only a release tag crosses the existing hub connection.
import * as fs from "node:fs";
import * as os from "node:os";
import * as path from "node:path";
import { createHash } from "node:crypto";
import { execFile } from "node:child_process";
import { promisify } from "node:util";
import { writeJsonAtomic } from "../util/fsx.js";

const execute = promisify(execFile);
const intent = "hird-upgrade.json";

export function prepared(home: string): boolean { return fs.existsSync(path.join(home, intent)); }

export async function prepareHird(home: string, env: NodeJS.ProcessEnv, tag: string, windowsBridge: boolean, migration: string, phase: string): Promise<{bridge?: string}> {
  const match = /^v([0-9]+\.[0-9]+\.[0-9]+)-build\.([0-9]+)$/.exec(tag);
  if (!match) throw new Error("invalid HIRD release tag");
  const version = `${match[1]}+${match[2]}`;
  const dest = path.resolve(env.HIRD_HOME || path.join(os.homedir(), ".hird"));
  const staged = path.join(home, "hird-upgrade.prepared");
  if (phase === "arm" || phase === "cancel") {
    const armed = path.join(home, intent);
    const file = fs.existsSync(armed) ? armed : staged;
    if (!fs.existsSync(file) && phase === "cancel") return {};
    const record = JSON.parse(await fs.promises.readFile(file, "utf8"));
    if (record.migration !== migration || record.dest !== dest) throw new Error("different HIRD migration is pending");
    if (phase === "arm") {
      if (file !== armed) await fs.promises.rename(file, armed);
    } else {
      await fs.promises.unlink(file);
      await fs.promises.rm(path.join(dest, "yaac-import-wait.json"), { force: true });
    }
    return {};
  }
  if ((phase !== "prepare" && phase !== "prepareAfterRollback") || !/^[a-zA-Z0-9_-]{1,128}$/.test(migration)) throw new Error("invalid migration operation");
  if (fs.existsSync(staged) || fs.existsSync(path.join(home, intent))) throw new Error("another HIRD migration is pending");
  const source = await fs.promises.realpath(home);
  if (source === dest || source.startsWith(dest + path.sep) || dest.startsWith(source + path.sep))
    throw new Error("overlapping YAAC and HIRD daemon directories");
  if (fs.existsSync(path.join(dest, "state.json"))) {
    if (phase !== "prepareAfterRollback") throw new Error("HIRD already has daemon state");
    // The current YAAC daemon owns the predecessor writer claim. Only archive a
    // sealed copy from this predecessor, made before the hub rolled back.
    const marker = path.join(dest, "yaac-predecessor.json");
    const invalid = () => new Error(`O estado HIRD em ${dest} não corresponde à cópia da tentativa anterior.`);
    if (await fs.promises.realpath(dest) !== dest || !fs.existsSync(marker) ||
        !(await fs.promises.lstat(marker)).isFile() || !(await fs.promises.lstat(path.join(dest, "state.json"))).isFile()) throw invalid();
    const { predecessor, seal } = JSON.parse(await fs.promises.readFile(marker, "utf8"));
    const hash = createHash("sha256");
    for await (const chunk of fs.createReadStream(path.join(dest, "state.json"))) hash.update(chunk);
    if (typeof predecessor !== "string" || await fs.promises.realpath(predecessor) !== source || hash.digest("hex") !== seal) throw invalid();
    const archive = await fs.promises.mkdtemp(path.join(path.dirname(dest), ".hird-before-retry-"));
    await fs.promises.rename(dest, path.join(archive, "daemon"));
  }
  const base = `https://github.com/lelemm/hird/releases/download/${tag}/`;
  const get = async (name: string) => {
    const res = await fetch(base + name, { signal: AbortSignal.timeout(120_000) });
    if (!res.ok) throw new Error(`HIRD download ${name}: HTTP ${res.status}`);
    return res;
  };
  const manifest = await (await get("manifest.json")).json() as {
    tag: string; artifacts: {name: string; size: number; sha256: string}[]
  };
  if (manifest.tag !== tag) throw new Error("HIRD manifest tag mismatch");
  if (windowsBridge && process.platform !== "win32") throw new Error("Windows bridge requested on another OS");
  const parent = path.join(dest, "daemon");
  await fs.promises.mkdir(parent, { recursive: true, mode: 0o700 });
  const stage = await fs.promises.mkdtemp(path.join(parent, ".prepare-"));
  const bundleDir = path.join(parent, version);
  const windows = process.platform === "win32";
  const runtimeAsset = "hird-runtime-windows-x86_64.tar.gz";
  try {
    for (const name of ["hirdd.mjs", "hirdd-mcp.mjs", ...(windows ? ["hird.exe", runtimeAsset] : [])]) {
      const asset = manifest.artifacts.find(a => a.name === name);
      const max = name === "hird.exe" ? 256 * 1024 * 1024 : 64 * 1024 * 1024;
      if (!asset || !Number.isSafeInteger(asset.size) || asset.size < 1 || asset.size > max) throw new Error(`invalid HIRD asset ${name}`);
      const stream = (await get(name)).body;
      if (!stream) throw new Error(`HIRD download has no body: ${name}`);
      const data = Buffer.alloc(asset.size);
      const reader = stream.getReader();
      let used = 0;
      for (;;) {
        const { done, value } = await reader.read();
        if (done) break;
        if (used + value.length > data.length) {
          await reader.cancel();
          throw new Error(`oversized HIRD download: ${name}`);
        }
        data.set(value, used);
        used += value.length;
      }
      if (used !== asset.size || createHash("sha256").update(data).digest("hex") !== asset.sha256) throw new Error(`invalid HIRD download: ${name}`);
      await fs.promises.writeFile(path.join(stage, name), data, { mode: 0o600 });
      if (name !== runtimeAsset && fs.existsSync(bundleDir) && !data.equals(await fs.promises.readFile(path.join(bundleDir, name)))) throw new Error("installed HIRD bundle differs");
    }
    const install = fs.existsSync(bundleDir) ? bundleDir : stage;
    const bundle = path.join(install, "hirdd.mjs");
    const runtime = windows ? path.join(install, "runtime", "node.exe") : process.execPath;
    if (windows) {
      const archive = path.join(stage, runtimeAsset);
      await execute(path.join(install, "hird.exe"), ["migration-runtime", archive], { timeout: 120_000 });
      await fs.promises.unlink(archive);
    }
    const probe = await execute(runtime, [bundle, "migration-version"], { timeout: 30_000 });
    if (probe.stdout.trim() !== version) throw new Error("HIRD release does not support this migration");
    if (install === stage) await fs.promises.rename(stage, bundleDir);
    writeJsonAtomic(path.join(dest, "yaac-import-wait.json"), { home, version });
    writeJsonAtomic(staged, { dest, bundle: path.join(bundleDir, "hirdd.mjs"), runtime: windows ? path.join(bundleDir, "runtime", "node.exe") : runtime, migration });
    return windowsBridge ? { bridge: path.join(bundleDir, "hird.exe") } : {};
  } finally { await fs.promises.rm(stage, { recursive: true, force: true }); }
}

/** The daemon calls this after sealing its journals and before releasing its writer claim. */
export async function finishHird(home: string, snapshot: (parent: string) => Promise<string>): Promise<void> {
  const { dest, bundle, runtime } = JSON.parse(await fs.promises.readFile(path.join(home, intent), "utf8")) as {dest: string; bundle: string; runtime?: string};
  const backup = await fs.promises.mkdtemp(path.join(path.dirname(home), ".yaac-cutover-"));
  const archive = await snapshot(backup);
  await execute(runtime ?? process.execPath, [bundle, "import-yaac", archive], { env: { ...process.env, HIRD_HOME: dest, YAAC_HOME: home } });
  await fs.promises.unlink(path.join(home, intent));
}
