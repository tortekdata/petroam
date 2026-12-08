PetRoam v0.1.8 — Resting space, furniture alignment and paw-first grooming.

Includes the previously local Copilot-assisted changes from
tortekdata-authentic-cat-movement: natural walking pauses, depth ordering of
cats and toys, tray portraits and an English package README.

Cats returning from toys now choose free floor locations, and occupied body
space is considered before resting. Desktop cats avoid entering each other and
accidental overlaps separate gently, without disturbing the sleeping cat.
Sofa feet now land on cushion tops; tree feet land on platform tops.
Every head-washing sequence begins with licking the paw. Automatic screensaver
perspective leaves desktop size, 2D/3D mode, depth and positions unchanged.

This release updates Windows, Debian and Arch packages together. It includes
the interactive room code that was on main but missing from the public v0.1.6
Linux downloads. Tests cover body overlap across seeded simulations, corner
spacing, grooming order and desktop restoration across all four size modes.
Independent Anders review was unavailable due to an agent usage limit.

Downloads:
- Windows installer: `PetRoam-0.1.8-Setup.exe`
- Windows without installation: `PetRoam-Windows-portable.zip`
- Debian/Ubuntu/Mint: `petroam_0.1.8_all.deb`
- Arch Linux: `petroam-0.1.8-1-any.pkg.tar.zst`
- Arch source package / PKGBUILD: `petroam-0.1.8-1.src.tar.gz`
- Checksums: `SHA256SUMS.txt`

The app, shortcuts, packages and GitHub project now use the name PetRoam.
Windows upgrades retain the installer identity and existing settings. The
Debian package replaces the earlier `nero-og-balder` package.

Arch packages are built with makepkg as a regular user, then installed and
smoke-tested in an Arch container before publication. Install the downloaded
package with `sudo pacman -U ./petroam-0.1.8-1-any.pkg.tar.zst`. AUR publication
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
