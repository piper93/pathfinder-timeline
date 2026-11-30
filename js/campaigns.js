import { PLAYER_CHARACTERS } from "./player-character-data.js";
import { CAMPAIGNS } from "./campaign-catalogue.js";
import { MANAGED_TIMELINE } from "../data/campaign-editor/managed-timeline.js";
import { AOACHARACTERS } from "./campaigns/aoa.js"
import { ECCHARACTERS } from "./campaigns/ec.js"
import { NOTGDCHARACTERS } from "./campaigns/notgd.js"
import { AVCHARACTERS } from "./campaigns/av.js"
import { OOACHARACTERS } from "./campaigns/ooa.js"
import { BLCHARACTERS } from "./campaigns/bl.js"
import { SOGCHARACTERS } from "./campaigns/sog.js";
import { SWCHARACTERS } from "./campaigns/sw.js";
import { SOBCHARACTERS } from "./campaigns/sob.js";
import { HBCHARACTERS } from "./campaigns/hb.js";

const LEGACY_CHARACTERS = AOACHARACTERS.concat(ECCHARACTERS, NOTGDCHARACTERS, AVCHARACTERS,
  OOACHARACTERS, BLCHARACTERS, SOGCHARACTERS, SWCHARACTERS, SOBCHARACTERS, HBCHARACTERS)


export { LEGACY_CHARACTERS };

const characterRoster = new Map(LEGACY_CHARACTERS.map(character => [character.tag + ":" + character.name, character]));
for (const profile of PLAYER_CHARACTERS) {
  const key = profile.campaign + ":" + (profile.rosterName ?? profile.id);
  const existing = characterRoster.get(key);
  if (!profile.token && !existing) continue;
  characterRoster.set(key, {
    tag: profile.campaign,
    name: profile.tokenName ?? existing?.name ?? profile.name,
    alive: existing?.alive ?? true,
    image: profile.token ?? existing.image
  });
}
export const CHARACTERS = [...characterRoster.values()];

import { AGEOFASHES } from "./campaigns/aoa.js"
import { EXTINCTIONCURSE } from "./campaigns/ec.js"
import { NIGHTOFTHEGRAYDEATH } from "./campaigns/notgd.js"
import { ABOMINATIONVAULTS } from "./campaigns/av.js"
import { OUTLAWSOFALKENSTAR } from "./campaigns/ooa.js"
import { BLOODLORDS } from "./campaigns/bl.js"
import { SEASONOFGHOSTS } from "./campaigns/sog.js";
import { SPOREWAR } from "./campaigns/sw.js";
import { SHADESOFBLOOD } from "./campaigns/sob.js";
import { HELLBREAKERS } from "./campaigns/hb.js";

const legacyEvents = AGEOFASHES.concat(EXTINCTIONCURSE, NIGHTOFTHEGRAYDEATH, ABOMINATIONVAULTS,
  OUTLAWSOFALKENSTAR, BLOODLORDS, SEASONOFGHOSTS, SPOREWAR, SHADESOFBLOOD, HELLBREAKERS)

const legacyHistory = CAMPAIGNS.flatMap(campaign => (campaign.historicalEvents ?? []).map(event => ({
  ...event, tag: campaign.id, historical: true
})));

const originals = new Map();
const occurrences = new Map();
for (const event of [...legacyEvents, ...legacyHistory]) {
  const signature = JSON.stringify([event.tag, Boolean(event.historical), event.year, event.month, event.day, event.name]);
  const occurrence = (occurrences.get(signature) ?? 0) + 1;
  occurrences.set(signature, occurrence);
  originals.set("legacy:" + occurrence + ":" + signature, event);
}

const entries = new Map(originals);
for (const [index, event] of MANAGED_TIMELINE.entries()) {
  if (event.replaces && !originals.has(event.replaces)) continue;
  entries.set(event.replaces ?? event.key ?? "managed:" + index, event);
}

export const TIMELINE_ENTRIES = [...entries].map(([key, event]) => ({ ...event, key }));
export const EVENTS = TIMELINE_ENTRIES.filter(event => !event.historical);
export const HISTORICAL_EVENTS = TIMELINE_ENTRIES.filter(event => event.historical);
