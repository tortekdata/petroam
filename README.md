# PetRoam 🐾

Free, open-source desktop companions for Windows, Debian-based Linux and Arch Linux. Nero and Balder (Balto) are the first residents, with their own illustrated coats and faces. Other pets are a future extension; this release includes only these two cats. MIT licensed, including the generated cat artwork and room background in `assets/`.

![Nero and Balder](balder-preview.png)

## Download and install

Get a ready-made package from **[Releases](https://github.com/tortekdata/petroam/releases)**. Earlier versions were released under the cats' names. This is a preview release.

* **Windows installer:** download `PetRoam-0.1.10-Setup.exe` and run the installation wizard. Installs for your user, includes Start menu shortcut and an uninstaller. Optional desktop shortcut. No administrator rights or automatic startup required. The installer upgrades earlier desktop-cat installations.
* **Windows portable:** extract `PetRoam-Windows-portable.zip` and start `PetRoam.exe`. Keep `assets` beside it. Uses the .NET Framework included in Windows 10/11. The preview installer is not code-signed.
* **Debian / Ubuntu / Mint:** download `petroam_0.1.10_all.deb`, open it with your software installer, or run `sudo apt install ./petroam_0.1.10_all.deb`. APT installs Python/Qt dependencies and replaces the old `nero-og-balder` package automatically. Launch **PetRoam** from the application menu. Remove with `sudo apt remove petroam`.
* **Arch Linux:** download `petroam-0.1.10-1-any.pkg.tar.zst` and install with `sudo pacman -U ./petroam-0.1.10-1-any.pkg.tar.zst`. Pacman resolves the runtime dependencies. Launch **PetRoam** from the application menu or run `petroam`. Remove with `sudo pacman -R petroam`. This is a downloadable package, not an AUR or official-repository listing.

## Controls

Hold **Shift** and drag a cat with the **left mouse button** to move it. Shift alone does not reveal hidden cats. It only enables dragging cats that are already visible. Release the mouse button to drop it; in 2D it keeps its new height while roaming. In adaptive 3D mode it gradually returns to its depth plane. Positions last for the current session. Regular clicks pass through the cats when Shift is released. On Linux this interaction requires X11.

Open **Skjermsparer** in the tray menu. **Aktivert** enables automatic startup; **Start etter** selects 1, 5, 10, 15 or 30 minutes without mouse or keyboard input. The default is one minute, and the option starts disabled. Both choices are saved locally. **Forhåndsvis** opens the living room immediately even when automatic startup is disabled, without changing saved choices. After a brief moment for the menu to close, mouse or keyboard activity dismisses the preview on every screen. The selected cats explore a furnished living room with a sofa, cat tree and cat toys. The same room is repeated on each connected screen, preserving its proportions; it is not one panoramic room across monitors. A matching wall color fills space on differently shaped displays. The room has its own scale, independent of the desktop size setting: cats look larger in the foreground and smaller on furniture. Each cat independently walks to the sofa or cat tree, jumps between connected landing surfaces, and rests or sleeps there. A ball and toy mouse are separate objects: paw contact sends them rolling, they slow down, and cats chase them. Room activity uses its own scene and leaves desktop positions and sizes intact when dismissed. Cats appear in the room on the monitor where they were on the desktop; they are not duplicated onto every monitor. One room is included; choosing other rooms/backgrounds is planned for a later version. This is an in-app screensaver, not a session lock or a Windows `.scr` file. On Linux the menu requires X11 and is disabled on Wayland.

Right-click the cat icon near the clock to select Nero, Balder, or both; choose small, medium, large or adaptive depth; start play; pause; or quit. **Ctrl+Alt+N** toggles pointer play. Double-clicking the tray icon also toggles play.

By default, cats appear after one minute without input. Enable the **always-visible option** to keep them on screen while you work. They walk, groom, loaf, lie down, nap, and occasionally chase or groom each other when both are selected. Idle blinking is spaced 6–12 seconds apart. Adaptive size simulates depth with scaling, not a 3D model. The app currently has a Norwegian interface; an English default and a language selector are planned.

Each cat has its own tray portrait. With both selected, the portraits alternate every four seconds. Hover over the tray icon to see the installed PetRoam version, selected cats and play shortcut. Local settings remember the cat selection, size and always-visible preference. No telemetry or network access at runtime.

You can rename each pet independently in the **pet-names submenu** of the tray menu. Names are saved and shown in menu choices, labels and the tray tooltip. Blank names keep the previous value; names are limited to 24 characters. Long labels are abbreviated to fit. Renaming changes display names only, so the pets keep their artwork and behavior identities. Earlier settings without names still use Nero and Balder. Names are applied only after the settings file has been saved successfully.

Cats have separate activity schedules, animation clocks, speeds and play reactions. Shared activities are brief, occasional encounters; sleeping cats are left alone. They ease their speed, pause naturally during walks, and settle through a seated pose before lying down. Corresponding 2D poses have equal visible body height, with preserved proportions; only adaptive mode changes size with depth.

Self-grooming starts with licking the paw before rubbing the head and ears. The paw is licked again before the next face wash, then the cat may lick its flank and belly. Short pauses break up the routine. Each cat follows its own grooming rhythm.

### Linux desktop support

The Linux build uses Python 3 and the distribution's PyQt5 packages. **An X11 session with a tray host is required for full functionality**, including global pointer position, idle detection and Ctrl+Alt+N. KDE/Xfce/MATE are suitable with their tray enabled. GNOME may need a tray/AppIndicator extension. On Wayland, display and pointer tracking depend on the compositor/XWayland; automatic idle and global shortcut are disabled and cats start visible. Choose an X11 session for the complete experience.

Linux draws a red laser dot alongside the pointer; Windows temporarily replaces the standard arrow with a red pointer. Windows restores the cursor on stop/exit and has a small recovery process for unexpected exits. Special cursors, such as text-selection cursors, remain unchanged.

## Source and builds

* Windows: C# / Windows Forms, in `PetRoam.cs`. Run `./build.ps1` from PowerShell; uses the compiler included with .NET Framework. `PetRoam.exe --self-test` writes `test-result.txt` and exits.
* Windows installer: [Inno Setup](https://jrsoftware.org/isinfo.php); compile `packaging/windows.iss` after building the app.
* Linux: `sudo apt install python3-pyqt5 libx11-6 libxss1`; run `python3 linux/petroam.py`. Build `.deb` with `python3 packaging/build_deb.py 0.1.10`. Test in an X11 session with `--smoke-test`.
* Arch: run `python3 packaging/build_arch.py` to prepare `dist/arch-build/PKGBUILD` and a checksummed local source archive, then run `makepkg -si` in that directory on Arch as a regular user. The release also includes `petroam-0.1.10-1.src.tar.gz` with the recipe and complete sources. Extract it and run `makepkg -si` to rebuild. No private source images are included.
* GitHub Actions builds Windows, Debian and native Arch packages and runs rendering/behavior smoke tests. Tags named `v*` publish packages and SHA-256 checksums after all platform jobs pass. Arch builds use `makepkg` as an unprivileged user, then test installation, startup and removal with pacman inside an Arch container.

The individual PNGs are sprite atlases with 192×208 cells, 8 columns and 16 rows. Rows 0–10 contain the original actions; rows 11–13 add loaf, reclining and curled sleeping; rows 14–15 add head/ear washing and body licking. `size.csv` measures the occupied bounds of each animation row, so both renderers can match the cats' body heights without stretching them. Re-run `measure-size.ps1` after changing an atlas, and run the artwork checks. `grooming.png` has 384×208 cells with eight shared poses where the cats lick each other's heads. Generated artwork uses photo references; original private photos/videos are not included. The bundled generation brief is in `balder-artwork.txt`.

Planned next: a Play submenu with pointer/laser/toy-mouse selection, and saved English/Norwegian language preference with English as default.

See [future pet profiles](docs/PET-PROFILES.md) for the design direction for other cats, species-specific animation sets, personalities and optional later customization services. Other species and custom-profile loading are not implemented yet.

## License

[MIT](LICENSE). Free to use, modify and share, including commercial use. Third-party runtimes and installer components retain their own licenses.

## Disclaimer

PetRoam is provided as is, without warranties. Use it at your own risk. To the
extent permitted by applicable law, the authors, copyright holders and
contributors disclaim liability for claims, losses or damage arising from use
of the software. See [LICENSE](LICENSE) for the full MIT terms. This notice does
not exclude liability that applicable law does not permit to be excluded.

## Contributing

Code and AI-assisted contributions are welcome through forks and pull requests.
See [CONTRIBUTING.md](CONTRIBUTING.md) for tests, artwork requirements and the
review process. The project owner reviews and decides which changes to merge.
PR checks build Windows, Debian and Arch packages; release publishing is limited to
validated version-tag pushes. Anders is the on-demand independent AI reviewer;
the owner requests reviews and decides merges. Automatic future monitoring is
not configured. New species and substantial features should be discussed in an
issue first.

Resting places are reserved by occupied body space as well as destination. A cat returning from toy play selects a free floor location. Ordinary desktop movement avoids entering another cat and gently separates accidental overlaps; shared head grooming is an intentional close encounter. Sofa anchors are on the cushion tops, and tree anchors match platform tops. Screensaver perspective is automatic and does not alter the saved desktop size/2D/3D setting, depth or positions.

Awake, seated cats use the existing left/right/up/down head-turn frames during rest and walking pauses. Each has an independent gaze clock; attention can follow pointer play, moving toys or its brother. Sleeping and grooming poses keep their own animations. In the screensaver, a tiny fly may enter from a room edge after a random, infrequent wait (normally 3–9 minutes). One awake resting cat is selected to follow it, descend safely from furniture, chase and make small pounces. Visits last about 12–22 seconds; the fly leaves and is not drawn while inactive. Sleeping cats are not chosen. Only one room can start a fly visit at a time across monitors.

The tray menu **Oppdateringer …** opens the official [GitHub download page](https://github.com/tortekdata/petroam/releases) in your browser on Windows and Linux. Download the Windows installer or the appropriate Debian/Arch package and install normally. This is a manual update link, not an automatic version checker or installer. The app does not poll for updates or make background network requests.

When two awake pets meet at close range, they may pause briefly and turn toward each other before resuming their own activities. Greetings have a cooldown and do not happen on every encounter; sleeping pets are not interrupted. Coordinated tail, ear and whole-body language is [planned for the next development step](docs/BODY-LANGUAGE.md), as requested, and is not part of this release.
