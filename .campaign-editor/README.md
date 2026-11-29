# Local Campaign Editor

Run the executable in .campaign-editor/bin/CampaignEditor.exe. Node.js must be on PATH. From PowerShell in the repository root, rebuild the executable with:

    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .campaign-editor/build.ps1

Choose an archive checkout containing index.html and .campaign-editor. The New campaign form creates folders for sessions, NPCs, player characters and images. New campaigns start In Progress. The campaign registry stores their colours so the site can use them without hand-editing CSS.

This checkpoint supports campaign selection and creation. Timeline, session and profile editing are planned in ROADMAP.md. To preview, refresh campaigns.html on the existing local server. The editor does not publish archive changes.
