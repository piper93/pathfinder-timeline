import { createHash } from "node:crypto";
import { mkdir, readFile, readdir, unlink, writeFile } from "node:fs/promises";
import { extname, resolve } from "node:path";
import matter from "gray-matter";
import { CAMPAIGNS } from "../../js/campaign-catalogue.js";
import { LEGACY_CHARACTERS } from "../../js/campaigns.js";
import { replaceFile } from "./session-operations.mjs";

const root = new URL("../../", import.meta.url);
const buildFiles = ["session-data.js", "npc-data.js", "player-character-data.js"];
const formats = {
  png: data => data.subarray(0, 8).equals(Buffer.from("89504e470d0a1a0a", "hex")),
  jpg: data => data.subarray(0, 3).equals(Buffer.from("ffd8ff", "hex")),
  webp: data => data.toString("ascii", 0, 4) === "RIFF" && data.toString("ascii", 8, 12) === "WEBP"
};

function slug(value) {
  return value.normalize("NFKD").replace(/[\u0300-\u036f]/g, "").toLowerCase()
    .replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");
}

function revision(source) {
  return createHash("sha256").update(source).digest("hex");
}

async function readProfiles(campaign) {
  if (!CAMPAIGNS.some(entry => entry.id === campaign)) throw new Error("Choose an existing campaign.");
  const directory = new URL("content/characters/" + campaign + "/", root);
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
  return { directory, profiles, roster: LEGACY_CHARACTERS.filter(entry => entry.tag === campaign) };
}

export async function listCharacters(campaign) {
  const { profiles, roster } = await readProfiles(campaign);
  const result = profiles.map(({ file, source, data, content }) => ({
    file, name: data.name, tokenName: data.tokenName ?? data.rosterName ?? data.id,
    ancestry: data.ancestry, characterClass: data.class, description: content.trim(),
    portrait: data.portrait, token: data.token ?? roster.find(entry => entry.name === data.rosterName)?.image,
    revision: revision(source)
  }));
  for (const entry of roster) {
    if (profiles.some(profile => profile.data.rosterName === entry.name)) continue;
    result.push({ name: entry.name, tokenName: entry.name, rosterName: entry.name, token: entry.image });
  }
  return result.sort((a, b) => a.name.localeCompare(b.name, "en"));
}

async function uploadedImage(path, campaign, stem, kind) {
  if (!path) return undefined;
  const extension = extname(path).slice(1).toLowerCase().replace(/^jpeg$/, "jpg");
  const data = await readFile(resolve(path));
  if (!Object.hasOwn(formats, extension) || !formats[extension](data)) {
    throw new Error("Choose a valid PNG, JPEG or WebP for the " + kind + ".");
  }
  return { path: "img/" + campaign + "/" + stem + "-" + kind + "." + extension, data };
}

async function readIfPresent(url) {
  try { return await readFile(url); }
  catch (error) { if (error.code === "ENOENT") return undefined; throw error; }
}

export async function saveCharacter(input) {
  const { campaign, file, rosterName, name, tokenName, ancestry, characterClass, description } = input;
  const { directory, profiles, roster } = await readProfiles(campaign);
  if (typeof name !== "string" || !name.trim() || typeof tokenName !== "string" || !tokenName.trim()) {
    throw new Error("Enter the full name and token name.");
  }
  const stem = slug(tokenName);
  if (!stem || stem.length > 70) throw new Error("Use a token name with 1–70 filename characters.");
  const current = file ? profiles.find(profile => profile.file === file) : undefined;
  if (file && (!current || revision(current.source) !== input.revision)) throw new Error("This profile changed. Reopen it before saving.");
  const legacyName = current?.data.rosterName ?? rosterName;
  if (rosterName && !roster.some(entry => entry.name === rosterName)) throw new Error("The original roster entry no longer exists.");
  if (profiles.some(profile => profile !== current
    && [profile.data.tokenName ?? profile.data.rosterName ?? profile.data.id, profile.data.id].some(value => slug(value) === stem))
    || roster.some(entry => entry.name !== legacyName && slug(entry.name) === stem)) {
    throw new Error("That token name is already in use in this campaign.");
  }

  const [portrait, token] = await Promise.all([
    uploadedImage(input.portraitFile, campaign, stem, "portrait"),
    uploadedImage(input.tokenFile, campaign, stem, "token")
  ]);
  const data = { ...current?.data, id: current?.data.id ?? stem, campaign, name: name.trim(), tokenName: tokenName.trim() };
  if (legacyName) data.rosterName = legacyName;
  for (const [key, value] of [["ancestry", ancestry], ["class", characterClass]]) {
    if (value?.trim()) data[key] = value.trim();
    else delete data[key];
  }
  if (portrait) data.portrait = portrait.path;
  if (token) data.token = token.path;

  const target = new URL(stem + ".md", directory);
  await mkdir(directory, { recursive: true });
  await mkdir(new URL("img/" + campaign + "/", root), { recursive: true });
  const prepared = await Promise.all([portrait, token].filter(Boolean).map(async image => {
    const url = new URL(image.path, root);
    const previous = await readIfPresent(url);
    if (previous && current?.data.portrait !== image.path && current?.data.token !== image.path) {
      throw new Error("Image path already exists: " + image.path);
    }
    return { url, previous, data: image.data };
  }));
  const backups = await Promise.all(buildFiles.map(async file => {
    const url = new URL("js/" + file, root);
    return { url, previous: await readFile(url) };
  }));
  const changed = [];
  try {
    for (const image of prepared) {
      if (image.previous) await replaceFile(image.url, image.data);
      else await writeFile(image.url, image.data, { flag: "wx" });
      changed.push(image);
    }
    const source = matter.stringify((description ?? "").trim() + "\n", data);
    if (current?.url.href === target.href) {
      await replaceFile(target, source);
      changed.push({ url: target, previous: current.source });
    } else {
      await writeFile(target, source, { flag: "wx" });
      changed.push({ url: target });
      if (current) {
        await unlink(current.url);
        changed.push({ url: current.url, previous: current.source });
      }
    }
    changed.push(...backups);
    await import("../../scripts/build-sessions.mjs");
  } catch (error) {
    for (const change of changed.reverse()) {
      if (change.previous !== undefined) await replaceFile(change.url, change.previous);
      else await unlink(change.url);
    }
    throw new Error("Character was not saved. " + error.message);
  }
  return { id: data.id };
}
