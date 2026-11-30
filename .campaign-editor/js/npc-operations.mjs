import { createHash } from "node:crypto";
import { mkdir, readFile, readdir, unlink, writeFile } from "node:fs/promises";
import matter from "gray-matter";
import { CAMPAIGNS } from "../../js/campaign-catalogue.js";
import { listSessions, replaceFile } from "./session-operations.mjs";

const root = new URL("../../", import.meta.url);
const buildFiles = ["session-data.js", "npc-data.js", "player-character-data.js"];
const relationships = ["Ally", "Neutral", "Enemy"];

function slug(name) {
  return name.normalize("NFKD").toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");
}

function revision(source) {
  return createHash("sha256").update(source).digest("hex");
}

async function readProfiles(campaign) {
  if (!CAMPAIGNS.some(entry => entry.id === campaign)) throw new Error("Choose an existing campaign.");
  const directory = new URL("content/npcs/" + campaign + "/", root);
  const files = await readdir(directory).catch(error => {
    if (error.code === "ENOENT") return [];
    throw error;
  });
  const profiles = await Promise.all(files.filter(file => file.endsWith(".md")).map(async file => {
    const url = new URL(encodeURIComponent(file), directory);
    const source = await readFile(url, "utf8");
    const { data, content } = matter(source);
    return { file, url, source, data, content };
  }));
  return { directory, profiles };
}

export async function listNpcs(campaign) {
  const { profiles } = await readProfiles(campaign);
  const existing = profiles.map(({ file, source, data, content }) => ({
    file, id: data.id, name: data.name, descriptor: data.descriptor, icon: data.icon,
    relationship: data.relationship, hidden: data.hidden === true, description: content.trim(),
    revision: revision(source)
  })).sort((a, b) => a.name.localeCompare(b.name, "en"));
  const existingIds = new Set(existing.map(profile => profile.id));
  const pending = new Map();

  for (const session of await listSessions(campaign)) {
    const people = /^## People Encountered[ \t]*\n([\s\S]*?)(?=^#{1,2} |(?![\s\S]))/mi.exec(session.markdown)?.[1] ?? "";
    const names = new Map();
    for (const match of people.matchAll(/^[ \t]*[-*+][ \t]+([^\n]+)/gm)) {
      const name = match[1].split(/\s+[–—-]\s+/)[0].replace(/\s+\(important\)\s*$/i, "").replaceAll("*", "").trim();
      names.set(slug(name), name);
    }
    for (const id of session.relatedNpcIds) {
      if (existingIds.has(id)) continue;
      if (!pending.has(id)) pending.set(id, { id, orders: [] });
      const candidate = pending.get(id);
      if (names.has(id)) candidate.name = names.get(id);
      candidate.orders.push(session.order);
    }
  }
  const uncreated = [...pending.values()].map(candidate => ({
    ...candidate, name: candidate.name ?? candidate.id.split("-").map(word => word[0]?.toUpperCase() + word.slice(1)).join(" ")
  })).sort((a, b) => a.name.localeCompare(b.name, "en"));
  return { existing, pending: uncreated };
}

export async function saveNpc(input) {
  const { campaign, file, id, name, descriptor, icon, relationship, description, hidden } = input;
  const { directory, profiles } = await readProfiles(campaign);
  if (typeof name !== "string" || !name.trim()) throw new Error("Enter the NPC name.");
  const current = file ? profiles.find(profile => profile.file === file) : undefined;
  if (file && (!current || revision(current.source) !== input.revision)) throw new Error("This NPC changed. Reopen it before saving.");
  const profileId = current?.data.id ?? (id || slug(name));
  if (typeof profileId !== "string" || !/^[a-z0-9][a-z0-9-]{0,69}$/.test(profileId)) throw new Error("Use a name that gives the NPC a valid ID.");
  if (profiles.some(profile => profile !== current && profile.data.id === profileId)) throw new Error("A profile with that NPC ID already exists.");
  if (relationship && !relationships.includes(relationship)) throw new Error("Choose Ally, Neutral or Enemy.");
  const iconName = (icon ?? "").trim().toLowerCase().replace(/^fa-/, "");
  if (iconName && !/^[a-z0-9-]+$/.test(iconName)) throw new Error("Enter a Font Awesome icon name, such as gavel or fa-gavel.");

  const data = { ...current?.data, id: profileId, campaign, name: name.trim() };
  for (const [key, value] of [["descriptor", descriptor?.trim()], ["icon", iconName], ["relationship", relationship]]) {
    if (value) data[key] = value;
    else delete data[key];
  }
  if (hidden === true) data.hidden = true;
  else delete data.hidden;

  const target = current?.url ?? new URL(profileId + ".md", directory);
  await mkdir(directory, { recursive: true });
  const backups = await Promise.all(buildFiles.map(file => {
    const url = new URL("js/" + file, root);
    return readFile(url).then(source => ({ url, source }));
  }));
  const source = matter.stringify((description ?? "").trim() + "\n", data);
  if (current) await replaceFile(target, source);
  else await writeFile(target, source, { flag: "wx" });
  try {
    await import("../../scripts/build-sessions.mjs");
  } catch (error) {
    if (current) await replaceFile(target, current.source);
    else await unlink(target);
    for (const backup of backups) await replaceFile(backup.url, backup.source);
    throw new Error("NPC was not saved. " + error.message);
  }
  return { id: profileId };
}
