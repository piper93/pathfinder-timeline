import { mkdir, readFile, rename, rmdir, unlink, writeFile } from "node:fs/promises";
import { randomUUID } from "node:crypto";
import { CAMPAIGNS } from "../js/campaign-catalogue.js";
import { MANAGED_CAMPAIGNS } from "../js/managed-campaigns.js";

const root = new URL("../", import.meta.url);
const registry = new URL("js/managed-campaigns.js", root);
const lock = new URL("js/.campaign-editor.lock", root);

async function createCampaign(input) {
  const { name, id, colour, calendar } = input;
  if (typeof name !== "string" || !name.trim() || name.length > 100) throw new Error("Enter a campaign name up to 100 characters.");
  if (typeof id !== "string" || !/^[a-z][a-z0-9-]{0,23}$/.test(id) || id === "all"
    || /^(con|prn|aux|nul|com[1-9]|lpt[1-9])$/.test(id)) {
    throw new Error("Enter a short ID starting with a letter, using lowercase letters, numbers or hyphens.");
  }
  if (typeof colour !== "string" || !/^#[0-9a-f]{6}$/i.test(colour)) throw new Error("Enter a hex colour such as #792628.");
  if (calendar !== "AR" && calendar !== "IC") throw new Error("Choose AR or IC.");

  const prefix = "export const MANAGED_CAMPAIGNS = ";
  await writeFile(lock, "", { flag: "wx" }).catch(error => {
    if (error.code === "EEXIST") throw new Error("Another campaign creation is in progress, or an earlier run left js/.campaign-editor.lock.");
    throw error;
  });
  const folders = [];
  const pending = new URL("js/.managed-campaigns-" + randomUUID() + ".tmp", root);
  try {
    const snapshot = (await readFile(registry, "utf8")).replace(/^\uFEFF/, "").trim();
    if (!snapshot.startsWith(prefix) || !snapshot.endsWith(";")
      || JSON.stringify(JSON.parse(snapshot.slice(prefix.length, -1))) !== JSON.stringify(MANAGED_CAMPAIGNS)) {
      throw new Error("The campaign registry changed. Try again.");
    }
    if (CAMPAIGNS.some(campaign => campaign.id === id || campaign.name.toLowerCase() === name.trim().toLowerCase())) {
      throw new Error("That campaign name or short ID is already in use.");
    }
    const campaign = { id, name: name.trim(), colour: colour.toUpperCase(), icon: "flag", status: "In progress", calendar };
    for (const parent of ["content/sessions", "content/npcs", "content/characters", "img"]) {
      const folder = new URL(parent + "/" + id + "/", root);
      await mkdir(folder);
      folders.push(folder);
    }
    await writeFile(pending, prefix + JSON.stringify([...MANAGED_CAMPAIGNS, campaign], null, 2) + ";\n", { flag: "wx" });
    await rename(pending, registry);
    return campaign;
  } catch (error) {
    await unlink(pending).catch(() => {});
    await Promise.all(folders.map(folder => rmdir(folder).catch(() => {})));
    throw error;
  } finally {
    await unlink(lock);
  }
}

try {
  if (process.argv[2] === "list") {
    console.log(JSON.stringify(CAMPAIGNS.map(({ id, name, status }) => ({ id, name, status }))));
  } else if (process.argv[2] === "create") {
    let input = "";
    for await (const chunk of process.stdin) input += chunk;
    console.log(JSON.stringify(await createCampaign(JSON.parse(input))));
  } else {
    throw new Error("Unknown campaign editor operation.");
  }
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
