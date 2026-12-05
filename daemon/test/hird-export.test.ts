import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { test } from "node:test";
import { exportForHird } from "../src/session/daemon.js";
import { startDaemon, tmpHome } from "./helpers.js";

test("HIRD export stages a sealed daemon separately and refuses a live writer", async (t) => {
  const home = tmpHome("yh-src-");
  const backup = tmpHome("yh-bak-");
  t.after(() => {
    for (const dir of [home, backup]) fs.rmSync(dir, { recursive: true, force: true });
  });
  const daemon = await startDaemon(home);
  try {
    await assert.rejects(exportForHird(home, backup), /still owns|still serving|is serving/);
  } finally {
    await daemon.stop("export test");
  }
  await assert.rejects(exportForHird(home, home), /outside/);
  const original = fs.readFileSync(path.join(home, "state.json"));
  const out = await exportForHird(home, backup);
  assert.deepEqual(fs.readFileSync(path.join(out, "state.json")), original);
  assert.deepEqual(fs.readFileSync(path.join(home, "state.json")), original);
  assert.equal(fs.existsSync(path.join(out, "run")), false);
});
