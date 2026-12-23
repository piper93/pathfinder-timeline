# Roadmap

## Completed

- The existing site provides a chronological Golarion timeline, an All view, per-campaign filtering and campaign portrait rosters.
- The repository review verified 277 events across 10 campaign modules and 56 character records with valid local portrait paths.
- The archive architecture and content conventions are documented in AGENTS.md. Hellbreakers is the first campaign for piloting the new features and is confirmed In progress. The other nine campaigns are confirmed Complete. The selection grid displays these statuses as labelled green and yellow dots.

- A shared catalogue drives the campaign selection grid. The Campaigns and Combined timeline links provide the main navigation. The grid shows nine campaigns and their confirmed status. Shades of Blood is temporarily hidden, and each card opens its campaign hub.

- Campaign cards open shared hubs with existing portraits, a campaign timeline and a sidebar for status and date ranges.

- The Hellbreakers sidebar links to its timeline, Session Notes and Important NPCs. Player Characters is also available in Hellbreakers.

- Completed campaign hubs support separately styled historical context entries. Add entries as approved player-facing material is supplied.

- The first Hellbreakers recap is saved as Markdown with its confirmed play date of 8 August 2026. Its four sections define the standard session breakdown. Rhokrag is marked in its metadata for a future Important NPC profile.

## Remaining work

### 1. Campaign selection, combined timeline and campaign hubs

- [ ] Keep the existing combined timeline at the site root, starting on All, and provide navigation between it, the selection grid and the campaign hubs.
- [ ] Review the shared hub layout with Hellbreakers on desktop and mobile. Add confirmed real-world campaign dates as supplied.
- [ ] Use the mock-ups for layout and keep the styling simple. Reuse existing artwork and add only user-supplied player-facing artwork where available.
- [ ] Verify that the 277 existing events retain their text, formatting, date grouping and same-day order. Check filtering, keyboard access, narrow layouts and repository-relative links.

### 2. Hellbreakers session notes and timeline links

- [x] Add a local Markdown generator for session data and rendered content. Validate session IDs and order.
- [ ] Add validation for cross-references and image paths.
- [ ] Use one Markdown file per session and pilot the format with the first supplied player-facing Hellbreakers recap. Store optional dates and relationships in that same file.
- [x] Add the Hellbreakers Session Notes list and detail view with Session 01, both date ranges and previous and next links when adjacent sessions exist. Other hubs remain timeline-only.
- [ ] Review the session detail layout in a browser on desktop and mobile.
- [ ] Add stable event anchors and optional links between timeline entries, campaign pages and session notes. Verify direct links to events in filtered views.
- [ ] Confirm the Pages publishing source and agree on local generation or GitHub Actions before changing deployment settings. Obtain approval before committing, pushing or deploying.

### 3. Hellbreakers important NPCs

- [x] Limit the responsive NPC grid to four cards per row and support a local `coins` icon.

- [x] Add the Hellbreakers NPC card view with Rhokrag and Brakknap and derive session links from the existing session references.

- [ ] Add a grid of NPC profiles with optional portraits, descriptions and affiliations from supplied player-facing content. Derive related sessions and timeline events from explicit references. Add search and affiliation filtering when the profile list warrants them.

### 4. Optional Foundry session statistics

Session 10 is the first party-only statistics sample. It records verified d20 faces, including explicit rerolls, and omits unsupported metrics. Earlier recaps can be published without statistics.

Required metrics when work resumes:

- Number of encounters across the session.
- Party only: number of d20s rolled, natural 1s rolled and natural 20s rolled.
- Party only: total damage done by party members, total damage taken by party members and total HP healed by party members. For plain-text exports, count applied damage to non-party recipients as party damage dealt without crediting an individual attacker. Attribute healing to its source rather than counting all healing received.
- Keep enemies out of the party metrics. If the export cannot support a metric, omit it. Keep the Session 09 plain-text output as an extraction sample until the improved export and counting rules are reviewed.

- [ ] Review a representative Foundry VTT export and define deterministic counting rules for dice-roll distributions, degrees of success, combat statistics, damage, healing and individual character breakdowns.
- [ ] Define and validate a versioned JSON schema associated with each session Markdown file. Keep stable IDs and aggregatable measures for future campaign and character totals.
- [x] Render highest and lowest party d20 averages and session natural 1 and 20 totals when available.
- [ ] Render the remaining supported statistics on session pages. Hide the panel without data and omit individual missing metrics. Exclude party attendance and outstanding objectives.
- [x] Build a local text-export extractor and verify it against Hellbreakers Session 09. Run `node scripts/extract-foundry-stats.mjs "<chat-export.txt>" hb hb-09` to print JSON. The sample output is `content/sessions/hb/hb-09.stats.json`.
- [ ] Review a structured export for explicitly linked degrees of success, attack and encounter data, applied damage sources, and named skill-check totals. The plain-text export supports roll-message counts, single-d20 face counts, and logged damage taken and healing received. Its damage messages identify recipients.

### 5. Hellbreakers player characters

- [x] Add the four Hellbreakers character cards in alphabetical order with the supplied ancestry and class and existing portrait fallbacks.
- [x] Add the four supplied square portraits to the character cards.
- [ ] Add player-written summaries as supplied. Multi-campaign character membership remains future work.

## Local Windows Campaign Editor

- [x] Add a Git review window with per-file diffs and separate user-confirmed commit and push actions.
- [x] Offer separate Discord announcements for new sessions in active campaigns, each with its own channel webhook, timeline and latest recap links.

- [x] Apply the website dark palette to the editor and give the campaign picker a colour-accented header and action grid.

- [x] Build the campaign picker and New Campaign form. New campaigns get an ID, colour, calendar, In Progress status and archive folders.
- [ ] Review the executable and new campaign workflow before using it on the working archive.
- [x] Add the timeline editor with date precision, historical visibility controls and editing existing entries.
- [ ] Review the compiled timeline editor before the session editor checkpoint.
- [x] Add the session editor for creating and editing Markdown notes, with a required play date and Important NPC references.
- [x] Add a Final session of campaign checkbox to complete the campaign when its last session saves.
- [x] Add an optional Foundry text-export picker to Add session. Save the derived statistics JSON and rebuild the session panel without copying the raw log.
- [x] Add player character creation and editing with separate portrait and banner token uploads.
- [x] Add NPC creation and editing, including hidden profiles and a queue of Important NPC references without a profile.
- [ ] Revisit Foundry import after a fuller export is available.
