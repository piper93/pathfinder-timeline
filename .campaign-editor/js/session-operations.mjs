import { extractFoundryStats } from "../../scripts/extract-foundry-stats.mjs";
import { createHash, randomUUID } from "node:crypto";
import { mkdir, readFile, readdir, rename, unlink, writeFile } from "node:fs/promises";
import matter from "gray-matter";
import { CAMPAIGNS } from "../../js/campaign-catalogue.js";
import { COMPLETED_CAMPAIGNS } from "../../data/campaign-editor/completed-campaigns.js";
import { MONTHS } from "../../js/golarion-calendar.js";

const root = new URL("../../", import.meta.url);
const monthNames = ["Abadius", "Calistril", "Pharast", "Gozran", "Desnus", "Sarenith", "Erastus", "Arodus", "Rova", "Lamashan", "Neth", "Kuthona"];
const buildFiles = ["session-data.js", "npc-data.js", "player-character-data.js"];

function campaignDirectory(id) {
  if (!CAMPAIGNS.some(campaign => campaign.id === id)) throw new Error("Choose an existing campaign.");
  return new URL("content/sessions/" + id + "/", root);
}

function revision(source) {
  return createHash("sha256").update(source).digest("hex");
}

function formatDates(start, end) {
  if (!start) return "";
  const format = date => date.day + " " + monthNames[date.month - 1] + ", " + date.year + " AR";
  return end ? format(start) + " – " + format(end) : format(start);
}

async function readSessions(id) {
  const directory = campaignDirectory(id);
  const files = await readdir(directory).catch(error => {
    if (error.code === "ENOENT") return [];
    throw error;
  });
  return Promise.all(files.filter(file => file.endsWith(".md")).map(async file => {
    const url = new URL(encodeURIComponent(file), directory);
    const source = await readFile(url, "utf8");
    const { data, content } = matter(source);
    return { file, url, source, data, content };
  }));
}

export async function listSessions(id) {
  const sessions = await readSessions(id);
  return sessions.sort((a, b) => a.data.order - b.data.order).map(({ file, source, data, content }) => {
    const { title, order, realDate, golarionStart, golarionEnd, relatedNpcIds } = data;
    const dates = formatDates(golarionStart, golarionEnd);
    return {
      file, title, order, realDate: realDate instanceof Date ? realDate.toISOString().slice(0, 10) : realDate,
      revision: revision(source), relatedNpcIds: relatedNpcIds ?? [], finalSession: data.finalSession === true,
      markdown: "# Session " + String(order).padStart(2, "0") + " — " + title + "\n\n"
        + (dates ? "**" + dates + "**\n\n" : "") + content.trim() + "\n"
    };
  });
}

function parseGolarionRange(value) {
  const parts = value.split(/\s*[-–—]\s*/);
  const full = /^(\d{1,2})\s+([a-z]+),?\s+(\d{4})\s+AR$/i;
  const last = full.exec(parts.at(-1));
  if (!last || parts.length > 2) throw new Error("Use an AR date line such as **16–22 Lamashan, 4725 AR**.");
  function date(day, month, year) {
    const monthIndex = monthNames.findIndex((name, index) =>
      name.toLowerCase() === month.toLowerCase() || MONTHS[index].toLowerCase() === month.toLowerCase());
    if (monthIndex < 0 || Number(day) < 1 || Number(day) > 31) throw new Error("Invalid in-world date.");
    return { year: Number(year), month: monthIndex + 1, day: Number(day) };
  }
  const end = date(last[1], last[2], last[3]);
  if (parts.length === 1) return [end];
  const first = full.exec(parts[0]) ?? /^(\d{1,2})(?:\s+([a-z]+))?$/i.exec(parts[0]);
  if (!first) throw new Error("Invalid start date in the in-world date range.");
  const start = date(first[1], first[2] ?? last[2], first[3] ?? last[3]);
  const key = ({ year, month, day }) => year * 10000 + month * 100 + day;
  if (key(start) > key(end)) throw new Error("The in-world start date must be on or before the end date.");
  return [start, end];
}

export async function replaceFile(file, source) {
  const pending = new URL(".session-editor-" + randomUUID() + ".tmp", file);
  try {
    await writeFile(pending, source, { flag: "wx" });
    await rename(pending, file);
  } finally {
    await unlink(pending).catch(() => {});
  }
}

export async function saveSession(input) {
  const { id, file, realDate, markdown, relatedNpcIds, finalSession } = input;
  const directory = campaignDirectory(id);
  const campaign = CAMPAIGNS.find(entry => entry.id === id);
  const completing = finalSession === true && campaign.status !== "Complete";
  const played = new Date(realDate + "T00:00:00Z");
  if (typeof realDate !== "string" || !/^\d{4}-\d{2}-\d{2}$/.test(realDate)
    || !Number.isFinite(played.getTime()) || played.toISOString().slice(0, 10) !== realDate) {
    throw new Error("Choose a valid real-world play date.");
  }
  if (!Array.isArray(relatedNpcIds) || relatedNpcIds.some(id => typeof id !== "string" || !/^[a-z0-9-]+$/.test(id))) {
    throw new Error("Invalid Important NPC reference.");
  }

  const text = typeof markdown === "string" ? markdown.trim().replace(/\r\n/g, "\n") : "";
  const heading = /^# Session (\d+)\s*[-–—]\s*(.+)\n/i.exec(text);
  if (!heading || !heading[2].trim()) throw new Error("Start the Markdown with # Session NN — Title.");
  const order = Number(heading[1]);
  if (!Number.isSafeInteger(order) || order < 1) throw new Error("Use a positive session number.");
  let body = text.slice(heading[0].length).trim();
  const dateLine = /^\*\*([^\n*]+)\*\*\s*(?=## )/.exec(body);
  const [golarionStart, golarionEnd] = dateLine ? parseGolarionRange(dateLine[1]) : [];
  if (dateLine) body = body.slice(dateLine[0].length);
  if (!/^## Session Recap[ \t]*\n\s*[^#\s]/m.test(body)) throw new Error("Include a Session Recap with some text.");

  const sessions = await readSessions(id);
  const current = file ? sessions.find(entry => entry.file === file) : undefined;
  if (file && (!current || revision(current.source) !== input.revision)) {
    throw new Error("This session changed. Reopen it before saving.");
  }
  if (current && current.data.order !== order) throw new Error("Keep the existing session number when editing.");
  const sessionId = current?.data.id ?? id + "-" + String(order).padStart(2, "0");
  if (sessions.some(entry => entry !== current && (entry.data.id === sessionId || entry.data.order === order))) {
    throw new Error("That session number is already in use.");
  }
  if (completing && sessions.some(entry => entry.data.order > order)) {
    throw new Error("Only the last session can mark the campaign complete.");
  }
  const data = { ...current?.data, id: sessionId, campaign: id, title: heading[2].trim(), order, realDate };
  if (completing) data.finalSession = true;
  delete data.golarionStart;
  delete data.golarionEnd;
  delete data.relatedNpcIds;
  if (golarionStart) data.golarionStart = golarionStart;
  if (golarionEnd) data.golarionEnd = golarionEnd;
  if (relatedNpcIds.length) data.relatedNpcIds = [...new Set(relatedNpcIds)];

  await mkdir(directory, { recursive: true });
  const target = current?.url ?? new URL(sessionId + ".md", directory);
  const backups = await Promise.all(buildFiles.map(async name => {
    const url = new URL("js/" + name, root);
    return { url, source: await readFile(url) };
  }));
  const source = matter.stringify(body.trim() + "\n", data);
  const statsFile = new URL(sessionId + ".stats.json", directory);
  let statistics;
  if (input.foundryLog) {
    if (current) throw new Error("Attach a Foundry log when creating a new session.");
    const log = await readFile(input.foundryLog, "utf8");
    statistics = extractFoundryStats(log, { campaign: id, sessionId });
    if (!statistics.totals.d20sRolled) throw new Error("No recognised party d20 rolls were found in this export. Choose another file or clear the log.");
  }
  if (current) await replaceFile(target, source);
  else await writeFile(target, source, { flag: "wx" });
  let wroteStats = false;
  try {
    if (statistics) {
      await writeFile(statsFile, JSON.stringify(statistics, null, 2) + "\n", { flag: "wx" });
      wroteStats = true;
    }
    await import("../../scripts/build-sessions.mjs");
    if (completing) {
      const statusFile = new URL("data/campaign-editor/completed-campaigns.js", root);
      await replaceFile(statusFile, "export const COMPLETED_CAMPAIGNS = "
        + JSON.stringify([...COMPLETED_CAMPAIGNS, id], null, 2) + ";\n");
    }
  } catch (error) {
    if (wroteStats) await unlink(statsFile);
    if (current) await replaceFile(target, current.source);
    else await unlink(target);
    for (const backup of backups) await replaceFile(backup.url, backup.source);
    throw new Error("Session was not saved. " + error.message);
  }
  return { id: sessionId, status: completing ? "Complete" : campaign.status };
}
