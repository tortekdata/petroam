PetRoam v0.1.7 — Room scale and interactive furniture and toys.

Screensaver cats now scale with the fitted room, independently of the desktop
size option. They choose activities independently, walk to furniture, jump onto
the sofa and two cat-tree levels, and loaf, lie down or sleep on those surfaces.
A ball and toy mouse respond to paw contact, roll, slow down and can be chased.
The room artwork no longer contains fixed copies of these toys.

The same room repeats per monitor. Cats use the room on their desktop monitor
and are not cloned. Closing the screensaver restores desktop positions and
sizes. The existing saved delay and preview controls are retained. Background
selection and a panoramic multi-monitor room remain future work.

Validation includes both ports, reachable furniture routes, exact landings,
50,000 simulation steps, independent decisions, toy contact/motion, and visual
checks of room-relative size and furniture placement.

Downloads:
- Windows installer: `PetRoam-0.1.7-Setup.exe`
- Windows without installation: `PetRoam-Windows-portable.zip`
- Debian/Ubuntu/Mint: `petroam_0.1.7_all.deb`
- Arch Linux: `petroam-0.1.7-1-any.pkg.tar.zst`
- Arch source package / PKGBUILD: `petroam-0.1.7-1.src.tar.gz`
- Checksums: `SHA256SUMS.txt`

The app, shortcuts, packages and GitHub project now use the name PetRoam.
Windows upgrades retain the installer identity and existing settings. The
Debian package replaces the earlier `nero-og-balder` package.

Arch packages are built with makepkg as a regular user, then installed and
smoke-tested in an Arch container before publication. Install the downloaded
package with `sudo pacman -U ./petroam-0.1.7-1-any.pkg.tar.zst`. AUR publication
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
