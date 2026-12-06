PetRoam v0.1.6 — Screensaver controls and preview.

The tray menu now has a dedicated Skjermsparer submenu with Aktivert, Start etter
(1, 5, 10, 15 or 30 minutes), and Forhåndsvis. Enabled state and delay persist.
Existing settings retain the one-minute delay. Preview works with automatic
startup disabled, does not change saved choices, and dismisses on new input
after a short menu-close grace period. The same room repeats on each monitor.
Linux support requires X11. Includes delay boundary, preview input, and settings
reload regression tests.

Downloads:
- Windows installer: `PetRoam-0.1.6-Setup.exe`
- Windows without installation: `PetRoam-Windows-portable.zip`
- Debian/Ubuntu/Mint: `petroam_0.1.6_all.deb`
- Arch Linux: `petroam-0.1.6-1-any.pkg.tar.zst`
- Arch source package / PKGBUILD: `petroam-0.1.6-1.src.tar.gz`
- Checksums: `SHA256SUMS.txt`

The app, shortcuts, packages and GitHub project now use the name PetRoam.
Windows upgrades retain the installer identity and existing settings. The
Debian package replaces the earlier `nero-og-balder` package.

Arch packages are built with makepkg as a regular user, then installed and
smoke-tested in an Arch container before publication. Install the downloaded
package with `sudo pacman -U ./petroam-0.1.6-1-any.pkg.tar.zst`. AUR publication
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
