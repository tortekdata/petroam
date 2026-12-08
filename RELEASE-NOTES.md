PetRoam v0.1.10 — Looking around, random fly visits, greetings and updates.

Awake seated cats now use directional head-turn poses, with separate reaction
and holding times. They can watch pointer play, moving toys and their brother.
Sleeping and grooming animations are left alone.

The screensaver may receive a rare fly visit at random times. It enters from a
room edge and attracts one awake resting cat, which can descend from furniture,
follow it with its head, chase it and make small pounces. It leaves after a
short visit and is absent while inactive. Sleeping cats are not chosen, and
rooms coordinate so only one fly visit starts at a time across monitors.

Oppdateringer in the Windows and Linux tray menus opens the official download
page in the browser. Updating remains a manual package/installer operation;
there is no automatic version check, download or installation.

Tests cover head direction and independent timing, fly arrival/departure,
random visit delays, one hunter, protected sleep and the update destination,
in addition to the existing room, sizing, settings and package checks.

Awake cats may also give a short, occasional greeting at close encounters.
The greeting has a cooldown and leaves sleeping cats alone. Coordinated tail,
ear and whole-body language is documented as the next step, not included here.

Downloads:
- Windows installer: `PetRoam-0.1.10-Setup.exe`
- Windows without installation: `PetRoam-Windows-portable.zip`
- Debian/Ubuntu/Mint: `petroam_0.1.10_all.deb`
- Arch Linux: `petroam-0.1.10-1-any.pkg.tar.zst`
- Arch source package / PKGBUILD: `petroam-0.1.10-1.src.tar.gz`
- Checksums: `SHA256SUMS.txt`

The app, shortcuts, packages and GitHub project now use the name PetRoam.
Windows upgrades retain the installer identity and existing settings. The
Debian package replaces the earlier `nero-og-balder` package.

Arch packages are built with makepkg as a regular user, then installed and
smoke-tested in an Arch container before publication. Install the downloaded
package with `sudo pacman -U ./petroam-0.1.10-1-any.pkg.tar.zst`. AUR publication
is not configured. X11 and a tray host are needed for full Linux functionality.

The README and About dialog state the no-warranty and liability disclaimer
under the MIT license, subject to applicable law.

Nero and Balder spend longer grooming: cleaning their face and paw, rubbing
their head and ears with a paw, and licking their flank and belly. New poses,
independent timing and short pauses make the routine more varied. Independent
activities, smooth transitions, loafing, naps and equal 2D body sizes remain.

The README is English. CONTRIBUTING.md, a PR template and automated PR checks
describe how others can contribute. Anders is the on-demand independent AI
reviewer; the owner makes merge and release decisions. No automatic future PR
monitoring is configured.

Only Nero and Balder are included. Other species, data-driven personalities,
the Play submenu, English/Norwegian interface selector and toy-mouse pointer
remain future work. See docs/PET-PROFILES.md for the extension plan.

Linux needs X11 and a tray host for full functionality; Wayland is limited.
The Windows preview installer is unsigned. Original private photos and videos
are not distributed. MIT licensed; this remains a preview release.
