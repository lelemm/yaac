// Complete or cancel operations that were already armed by a previous YAAC build.
import * as fs from "node:fs";
import * as os from "node:os";
import * as path from "node:path";
import { execFile } from "node:child_process";
import { promisify } from "node:util";

const execute = promisify(execFile);
const intent = "hird-upgrade.json";

export function prepared(home: string): boolean { return fs.existsSync(path.join(home, intent)); }

export async function cancelHird(home: string, env: NodeJS.ProcessEnv, migration: string): Promise<Record<string, never>> {
  const dest = path.resolve(env.HIRD_HOME || path.join(os.homedir(), ".hird"));
  const armed = path.join(home, intent);
  const file = fs.existsSync(armed) ? armed : path.join(home, "hird-upgrade.prepared");
  if (!fs.existsSync(file)) return {};
  const record = JSON.parse(await fs.promises.readFile(file, "utf8"));
  if (record.migration !== migration || record.dest !== dest) throw new Error("different HIRD migration is pending");
  await fs.promises.unlink(file);
  await fs.promises.rm(path.join(dest, "yaac-import-wait.json"), { force: true });
  return {};
}

/** The daemon calls this after sealing its journals and before releasing its writer claim. */
export async function finishHird(home: string, snapshot: (parent: string) => Promise<string>): Promise<void> {
  const { dest, bundle, runtime } = JSON.parse(await fs.promises.readFile(path.join(home, intent), "utf8")) as {dest: string; bundle: string; runtime?: string};
  const backup = await fs.promises.mkdtemp(path.join(path.dirname(home), ".yaac-cutover-"));
  const archive = await snapshot(backup);
  await execute(runtime ?? process.execPath, [bundle, "import-yaac", archive], { env: { ...process.env, HIRD_HOME: dest, YAAC_HOME: home } });
  await fs.promises.unlink(path.join(home, intent));
}
