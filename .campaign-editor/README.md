# Local Campaign Editor

Local JavaScript lives in .campaign-editor/js. Campaign registries shared with the static website live in data/campaign-editor.

Run the executable in .campaign-editor/bin/CampaignEditor.exe. Node.js must be on PATH. From PowerShell in the repository root, rebuild the executable with:

    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .campaign-editor/build.ps1

Choose an archive checkout containing index.html and .campaign-editor. The New campaign form creates folders for sessions, NPCs, player characters and images. New campaigns start In Progress. The campaign registry stores their colours so the site can use them without hand-editing CSS.

Choose a campaign and select Open timeline to browse its played and historical entries, including completion-only history. Add timeline entry starts from the last played date when available. Double-click a row, press Enter on it, or select Edit selected entry to update its text, dates or visibility. Edits to existing archive entries are stored as overrides and leave the original campaign modules intact. Played events require a full date. Historical entries can use year only or month and year, and the Hide until complete checkbox controls website display. The editor uses the chosen campaign calendar and stores dates in AR under data/campaign-editor/managed-timeline.js. Open sessions to add or edit notes. Choose the real-world play date and paste the usual Markdown, with its session heading and optional AR date line. Check Important NPCs to record links to profiles when they are available. Saving runs the archive build, which requires npm ci to have been run in the checkout. Open player characters to add or edit profiles, including older banner-only roster entries. The token name sets filenames, while the full name appears on the Players page. Upload a portrait and banner token separately. Existing images are retained when no replacement is selected. Open important NPCs to edit existing profiles (including hidden ones), create profiles from session references, or start from scratch. Use a Font Awesome 4.7 icon name. Saving preserves the NPC ID so related session links keep working. To preview, refresh campaigns.html on the existing local server. The editor does not publish archive changes.

## Review and publish

Open **Review changes** to see tracked, staged and new files in the selected Git checkout. Select a file to inspect its diff. **Commit all changes** stages and commits every listed change with your message. **Push commits** shows the destination and asks for separate confirmation. The editor uses the branch's upstream when set, otherwise the same-named branch on origin. A push updates the site only when that branch is part of the GitHub Pages deployment. Git for Windows must be on PATH and uses your existing Git identity and credentials.

## NPC icons

Choose a name from the [Font Awesome 4.7 icon list](https://fontawesome.com/v4/icons/) and enter it without the `fa-` prefix, for example `gavel` or `eye`. The site also provides `coins` as a custom NPC icon. A portrait takes precedence over the icon.

## Optional Discord announcements

Create a separate webhook in each active campaign’s Discord channel under **Edit Channel → Integrations → Webhooks**. In Windows, open **Edit environment variables for your account** and save each webhook URL as a user variable named `PF2E_DISCORD_WEBHOOK_<ID>`. Use the uppercase campaign ID with hyphens replaced by underscores. For Hellbreakers use `PF2E_DISCORD_WEBHOOK_HB`. The old shared variable is ignored. Keep URLs private and check the channel when copying each URL. The same IDs use the same settings across checkouts.

After committing, open **Review changes** or click **Refresh**. Each **In progress** campaign with a new session beyond its previous highest number has its own unchecked notification option. Edits and backfills stay silent. Options stay hidden if the tracked destination is unavailable or local catalogue changes are uncommitted.

Tick the campaigns to announce and choose **Push commits**. Check the publishing branch, campaign names and links before confirming. The editor rechecks the pushed revisions and sends one message per selected campaign linking to its timeline and latest recap. GitHub Pages may take a few minutes to update. Refreshing clears selections. Pushes outside the editor stay silent.
