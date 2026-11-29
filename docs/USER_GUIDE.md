# RoCheck User Guide

## Getting started

### Installation
1. Obtain RoCheck-Setup.msi from your league administrator
2. Run the installer (do not attempt to build from source)
3. Follow the installation wizard
4. Launch RoCheck from Start Menu or Desktop

### First run
1. Welcome screen shows what RoCheck does
2. Choose scan type: Activities or PC Files
3. Select time range: 24h, 48h, 7 days, or 30 days
4. Click Scan to start

## Scan Activities

### What it shows

The Activities scan displays a timeline of program activity:

| Column | Description |
|--------|-------------|
| Time | When the activity occurred |
| Program | Name of the executable or file |
| Path | Full file path |
| Source | Where data came from (UserAssist, SRUM, etc.) |
| Type | Started, Downloaded, Deleted, Other |
| Confidence | Evidence strength (Confirmed, Probable, Possible, Weak) |

### Sources

- UserAssist - Windows GUI app launch history
- ShimCache - Application compatibility cache
- Event Log - Windows security events (needs audit policy)
- SRUM - App usage times with start/end (needs admin)
- Browser Downloads - Chrome, Edge, Firefox download history
- Recycle Bin - Deleted file records
- Recent Files - Jump lists and recent documents
- PowerShell - Command history
- Process Monitor - Live process tracking (while RoCheck runs)

### Filtering

Use filter chips to narrow results:
- All - Show everything
- Started - Programs that were launched
- Downloads - Files downloaded from browser
- Deleted - Files sent to recycle bin
- Other - Miscellaneous activity

### Admin mode

For SRUM data (app start/end times):
1. Click "Run as Administrator" button
2. Approve UAC prompt
3. RoCheck restarts with admin rights
4. SRUM source becomes available

Note: Admin mode is optional. All other sources work without admin.

## Scan PC Files

### What it shows

The Files scan displays a searchable list of all files on your system:

| Column | Description |
|--------|-------------|
| Name | File or folder name |
| Path | Full file path |
| Size | File size |
| Modified | Last modified timestamp |
| Type | File extension/type |

### Searching

- Search box - Type to filter results instantly
- File extensions - Search for .exe, .dll, .zip, etc.
- Path keywords - Search for Downloads, Desktop, AppData, etc.

### Tips

- Search for known cheat names: xeno, synapse, scriptware
- Look in suspicious locations: Temp, AppData, hidden folders
- Check file sizes - cheats are often 1-50 MB
- Look for recent modifications (last 24-48 hours)

## Understanding results

### Evidence levels

| Level | Meaning | Action |
|-------|---------|--------|
| Confirmed | Multiple sources agree | Strong evidence |
| Probable | Single reliable source | Good evidence |
| Possible | Indirect evidence | Needs review |
| Weak | Circumstantial | Low confidence |

### Interpreting activity

Example:
```
Time: 2025-11-28 19:54
Program: Xeno-v1.3.65.exe
Source: SRUM
Type: Started
Confidence: Confirmed
Duration: 19:54 → 19:57 (3 minutes)
```

What it means:
- Xeno executable was running for 3 minutes
- SRUM tracked the actual start/end times
- Multiple sources may corroborate this

What it doesn't mean:
- Doesn't prove cheating occurred
- Doesn't show what the program did
- Requires human interpretation

## Exporting results

### Copy to clipboard
1. Select rows in the table
2. Press Ctrl+C or right-click → Copy
3. Paste into document or message

### Screenshot
1. Take screenshot of relevant results
2. Share with league reviewer
3. Include timestamp and source info

## Troubleshooting

### "No data found"

Possible causes:
- Time range too short (try 7 days or 30 days)
- Windows artifacts cleared
- Running without admin (SRUM unavailable)
- Fresh Windows install (no history)

Solutions:
- Expand time range
- Run as Administrator for SRUM
- Check if other sources show data

### "Access denied"

For SRUM:
- Must run as Administrator
- Click "Run as Administrator" button
- Approve UAC prompt

For other sources:
- Should work without admin
- If not, check Windows permissions

### "Python not found" (SRUM)

RoCheck includes bundled Python - this shouldn't happen.
If it does:
- Reinstall RoCheck
- Check if python-runtime folder exists
- Contact support

## Privacy and security

### What RoCheck does NOT do:
- Send data to external servers
- Track your activity
- Collect personal information
- Run in background
- Require internet connection

### What RoCheck DOES:
- Read Windows artifacts locally
- Display results in UI
- Self-delete on close (optional)
- Work completely offline

### Self-delete

RoCheck can remove itself when you close it:

1. Normal mode - Closes and uninstalls
2. Admin mode - Closes and uninstalls (after admin restart)

To keep RoCheck: Don't close it, or reinstall if needed.

## FAQ

### Is this legal?

Yes - RoCheck only reads Windows artifacts that are already accessible to administrators. It doesn't bypass security or access protected data.

### Can I trust this tool?

- UI source code is public (see GitHub)
- Core engine is compiled but decompilable
- No network calls, no telemetry
- See docs/TRUST.md for details

### Will this get me banned?

RoCheck is a defensive tool - it helps you prove your PC is clean. It doesn't cheat or modify games.

### What if I find something suspicious?

- Don't panic - review the evidence level
- Check if it's actually a cheat or legitimate software
- Discuss with your league reviewer
- RoCheck shows facts, not judgments

## Support

### Documentation
- docs/TRUST.md
- docs/METHODOLOGY.md
- docs/PRIVACY.md

### Contact
- Discord: https://discord.gg/eYBq7tyEmF
- Email: support@rocheck.app
