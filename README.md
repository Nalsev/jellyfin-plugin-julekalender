# Julekalender for Jellyfin

<img src="logo.png" width="400" alt="Advent calendar doors, 1 and 2 open">

> **Built with AI.** This plugin was written primarily by an AI coding assistant (Claude Code),
> directed, tested and maintained by me. It runs on my own Jellyfin server every December.
> Commits co-authored by the assistant carry a `Co-Authored-By: Claude` trailer.

A Jellyfin plugin for Christmas calendar series (*julekalender*, *julkalender*, *Adventskalender*):
**one episode opens each day from 1 to 24 December**, and the episodes that are not due yet are hidden.

- Episode *N* opens on *N* December, in the time zone you choose.
- From the last day (24 by default) everything is open, and it stays open for the rest of the year
  unless you turn on *Keep every episode locked from January to November*.
- Hidden means hidden: locked episodes do not show up in the library, *Next Up*, search or the API,
  in every client (web, TV apps, mobile). The plugin uses Jellyfin's own parental control: it tags
  locked episodes and adds that tag to the chosen users' **blocked tags**.
- New episodes added to a calendar library are locked the moment they are scanned in.

## Install

1. In Jellyfin: **Dashboard → Plugins → Repositories → +** and add
   ```
   https://raw.githubusercontent.com/Nalsev/jellyfin-plugin-julekalender/main/manifest.json
   ```
2. **Catalog → Julekalender → Install**, then restart Jellyfin.

Requires Jellyfin **12.4** or newer.

## Settings

**Dashboard → Plugins → Julekalender**

| Setting | Default |
|---|---|
| Libraries | Every library whose name contains *jul*, *advent*, *christmas*, *xmas* or *weihnacht* |
| Users | Every user, administrators included. Pick only the children's accounts if grown-ups should see ahead. |
| Last calendar day | 24 |
| Time zone | The server's local time. **Set it (e.g. `Europe/Copenhagen`) if your server or container runs in UTC**, or the day changes an hour late. |
| Tag | `julekalender-locked` |

The scheduled task **Update Christmas calendars** runs at startup and every 15 minutes, so a new
episode is visible at most 15 minutes after midnight. *Save and update now* runs it right away.

Episode numbers come from Jellyfin's metadata; if an episode has none, the file name is used
(`Show - Ep07.mkv`, `S01E07`, `Afsnit 7`, `Episode 7`). Missing episodes are simply skipped.

## Uninstall

Deselect every user and press *Save and update now* first: that removes the blocked tag from the
users and the tag from the episodes. Then uninstall. (If you uninstall without doing that, remove
the tag under each user's **Parental control → Block items with tags**.)

## Build

```
dotnet test
dotnet publish Jellyfin.Plugin.Julekalender -c Release -o out
```

Copy `out/Jellyfin.Plugin.Julekalender.dll` to `<jellyfin data>/plugins/Julekalender/` and restart.

Releases: bump `version` in `build.yaml`, then push an annotated tag (`git tag -a v1.2.0.0 -m "What changed"`).
The release workflow builds the zip, creates the GitHub release and adds the version to `manifest.json`.

---

**Dansk:** Plugin'et er primært skrevet med en AI-kodeassistent (Claude Code). Det åbner ét afsnit julekalender om dagen fra 1. til 24. december og skjuler de
afsnit, der ikke er nået endnu, for de valgte brugere. Tilføj repository-URL'en ovenfor i Jellyfin,
installér *Julekalender* fra kataloget, og sæt tidszonen til `Europe/Copenhagen`.

## License

GPL-3.0, like Jellyfin.
