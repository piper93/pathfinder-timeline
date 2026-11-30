import { listNpcs, saveNpc } from "./npc-operations.mjs";
import { listCharacters, saveCharacter } from "./character-operations.mjs";
import { listSessions, saveSession } from "./session-operations.mjs";
import { mkdir, readFile, rename, rmdir, unlink, writeFile } from "node:fs/promises";
import { randomUUID } from "node:crypto";
import { CAMPAIGNS } from "../../js/campaign-catalogue.js";
import { MANAGED_CAMPAIGNS } from "../../data/campaign-editor/managed-campaigns.js";

import { TIMELINE_ENTRIES } from "../../js/campaigns.js";
import { MANAGED_TIMELINE } from "../../data/campaign-editor/managed-timeline.js";
import { IMPERIAL_MONTHS, MONTHS } from "../../js/golarion-calendar.js";

const root = new URL("../../", import.meta.url);
const registry = new URL("data/campaign-editor/managed-campaigns.js", root);
const lock = new URL(".campaign-editor/.campaign-editor.lock", root);

async function acquireLock() {
  await writeFile(lock, "", { flag: "wx" }).catch(error => {
    if (error.code === "EEXIST") throw new Error("Another editor operation is in progress, or an earlier run left .campaign-editor/.campaign-editor.lock.");
    throw error;
  });
}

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
  await acquireLock();
  const folders = [];
  const pending = new URL("data/campaign-editor/.managed-campaigns-" + randomUUID() + ".tmp", root);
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

function timelineFor(id) {
  const campaign = CAMPAIGNS.find(entry => entry.id === id);
  if (!campaign) throw new Error("Choose an existing campaign.");
  const events = TIMELINE_ENTRIES.filter(event => event.tag === id)
    .sort((a, b) => Number(a.year != null) - Number(b.year != null)
      || (a.year ?? 0) - (b.year ?? 0) || (a.month ?? 0) - (b.month ?? 0) || (a.day ?? 0) - (b.day ?? 0));
  const calendar = campaign.calendar === "IC" ? "IC" : "AR";
  const offset = calendar === "IC" ? 2500 : 0;
  const months = calendar === "IC" ? IMPERIAL_MONTHS : MONTHS;
  return { calendar, months, events: events.map(event => ({
    ...event, revision: JSON.stringify(event), year: event.year == null ? null : event.year + offset
  })) };
}

async function saveTimelineEntry(input) {
  const { id, year, month, day, historical, hidden, text, key, revision, keepText } = input;
  const campaign = CAMPAIGNS.find(entry => entry.id === id);
  if (!campaign) throw new Error("Choose an existing campaign.");
  if (typeof text !== "string" || !text.trim()) throw new Error("Enter the timeline text.");
  if (year == null ? !historical || month != null || day != null : !Number.isInteger(year) || year < -99999 || year > 99999) {
    throw new Error("Enter a valid year, or leave the whole date blank for undated history.");
  }
  if (month != null && (!Number.isInteger(month) || month < 1 || month > 12)
    || day != null && (!Number.isInteger(day) || day < 1 || day > 31)) throw new Error("Invalid month or day.");
  if ((!historical && (month == null || day == null)) || (day != null && month == null)) {
    throw new Error("Played entries need a full date. A historical day also needs a month.");
  }
  if (hidden && !historical) throw new Error("Only historical entries can be hidden until completion.");

  const current = key ? TIMELINE_ENTRIES.find(event => event.key === key && event.tag === id) : undefined;
  if (key && (!current || JSON.stringify(current) !== revision)) {
    throw new Error("The selected entry changed. Reopen the timeline and try again.");
  }
  const name = current && keepText ? current.name : text.trim().replace(/[&<>]/g, character => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;" })[character])
    .replace(/\r?\n/g, "<br>");
  const record = { tag: id, name, year: year == null ? null : year - (campaign.calendar === "IC" ? 2500 : 0) };
  if (month != null) record.month = month;
  if (day != null) record.day = day;
  if (historical) Object.assign(record, { historical: true, publicDuringPlay: !hidden });

  const prefix = "export const MANAGED_TIMELINE = ";
  const file = new URL("data/campaign-editor/managed-timeline.js", root);
  const pending = new URL("data/campaign-editor/.managed-timeline-" + randomUUID() + ".tmp", root);
  await acquireLock();
  try {
    const snapshot = (await readFile(file, "utf8")).replace(/^\uFEFF/, "").trim();
    if (!snapshot.startsWith(prefix) || !snapshot.endsWith(";")
      || JSON.stringify(JSON.parse(snapshot.slice(prefix.length, -1))) !== JSON.stringify(MANAGED_TIMELINE)) {
      throw new Error("The timeline changed. Try saving again.");
    }
    const index = MANAGED_TIMELINE.findIndex((event, index) =>
      (event.replaces ?? event.key ?? "managed:" + index) === key);
    if (key?.startsWith("legacy:")) record.replaces = key;
    else record.key = key ?? "managed:" + randomUUID();
    const updated = [...MANAGED_TIMELINE];
    if (index < 0) updated.push(record);
    else updated[index] = record;
    await writeFile(pending, prefix + JSON.stringify(updated, null, 2) + ";\n", { flag: "wx" });
    await rename(pending, file);
  } finally {
    await unlink(pending).catch(() => {});
    await unlink(lock);
  }
}

async function readInput() {
  let input = "";
  for await (const chunk of process.stdin) input += chunk;
  return JSON.parse(input);
}

try {
  if (process.argv[2] === "list") {
    const stylesheet = await readFile(new URL("css/campaigns.css", root), "utf8");
    const colours = new Map([...stylesheet.matchAll(/^\s*--([a-z0-9-]+):\s*(#[0-9a-f]{6})\s*;/gim)]
      .map(([, id, colour]) => [id, colour]));
    console.log(JSON.stringify(CAMPAIGNS.map(({ id, name, status, colour }) =>
      ({ id, name, status, colour: colour ?? colours.get(id) }))));
  } else if (process.argv[2] === "create") {
    console.log(JSON.stringify(await createCampaign(await readInput())));
  } else if (process.argv[2] === "timeline") {
    console.log(JSON.stringify(timelineFor((await readInput()).id)));
  } else if (process.argv[2] === "add-timeline") {
    await saveTimelineEntry(await readInput());
  } else if (process.argv[2] === "sessions") {
    console.log(JSON.stringify(await listSessions((await readInput()).id)));
  } else if (process.argv[2] === "characters") {
    console.log(JSON.stringify(await listCharacters((await readInput()).id)));
  } else if (process.argv[2] === "save-character") {
    const input = await readInput();
    await acquireLock();
    try { console.log(JSON.stringify(await saveCharacter(input))); }
    finally { await unlink(lock); }
  } else if (process.argv[2] === "npcs") {
    console.log(JSON.stringify(await listNpcs((await readInput()).id)));
  } else if (process.argv[2] === "save-npc") {
    const input = await readInput();
    await acquireLock();
    try { console.log(JSON.stringify(await saveNpc(input))); }
    finally { await unlink(lock); }
  } else if (process.argv[2] === "save-session") {
    const input = await readInput();
    await acquireLock();
    try { console.log(JSON.stringify(await saveSession(input))); }
    finally { await unlink(lock); }
  } else {
    throw new Error("Unknown campaign editor operation.");
  }
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
