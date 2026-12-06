PetRoam v0.1.5 — Shift + drag and a living-room screensaver.

Hold Shift and drag a cat with the left mouse button. Cats stop moving during
the drag and keep their drop height in 2D. Adaptive 3D returns smoothly to the
depth plane. Shift temporarily reveals selected pets; ordinary clicks pass
through them after Shift is released. Positions last for the current session.
On Linux, dragging requires X11. Includes regression checks for grab offsets,
screen bounds, release, and retained drop height.

Optional living-room screensaver after one minute of inactivity, with a sofa,
cat tree and cat toys. Activity dismisses the room; the option is saved and off
by default. All monitors are covered. The room artwork is included under MIT.
This is scenery, with floor roaming; furniture interactions and choosing other
rooms/backgrounds are planned for later. Linux screensaver support requires X11.

Downloads:
- Windows installer: `PetRoam-0.1.5-Setup.exe`
- Windows without installation: `PetRoam-Windows-portable.zip`
- Debian/Ubuntu/Mint: `petroam_0.1.5_all.deb`
- Arch Linux: `petroam-0.1.5-1-any.pkg.tar.zst`
- Arch source package / PKGBUILD: `petroam-0.1.5-1.src.tar.gz`
- Checksums: `SHA256SUMS.txt`

The app, shortcuts, packages and GitHub project now use the name PetRoam.
Windows upgrades retain the installer identity and existing settings. The
Debian package replaces the earlier `nero-og-balder` package.

Arch packages are built with makepkg as a regular user, then installed and
smoke-tested in an Arch container before publication. Install the downloaded
package with `sudo pacman -U ./petroam-0.1.5-1-any.pkg.tar.zst`. AUR publication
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
