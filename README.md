# Nero og Balder 🐾

Free desktop cats for Windows and Debian-based Linux. Written for Nero and Balder (Balto), with their own illustrated coats and faces. MIT licensed, including the generated cat artwork in `assets/`.

![Nero and Balder](balder-preview.png)

## Download and install

Get a ready-made package from **[Releases](https://github.com/tortekdata/nero-og-balder/releases)**. The first release is a preview.

* **Windows installer:** download `Nero-og-Balder-0.1.1-Setup.exe` and run the installation wizard. Installs for your user, includes Start menu shortcut and an uninstaller. Optional desktop shortcut. No administrator rights or automatic startup required.
* **Windows portable:** extract the ZIP and start `NeroDesktop.exe`. Keep `assets` beside it. Uses the .NET Framework included in Windows 10/11. The preview installer is not code-signed.
* **Debian / Ubuntu / Mint:** download `nero-og-balder_0.1.1_all.deb`, open it with your software installer, or run `sudo apt install ./nero-og-balder_0.1.1_all.deb`. APT installs Python/Qt dependencies automatically. Launch **Nero og Balder** from the application menu. Remove with `sudo apt remove nero-og-balder`.

## Controls

Right-click the cat icon near the clock to select Nero, Balder, or both; choose small, medium, large or adaptive depth; start play; pause; or quit. **Ctrl+Alt+N** toggles pointer play. Double-clicking the tray icon also toggles play.

By default, cats appear after one minute without input. Enable **Vis også mens jeg bruker PC-en** to keep them visible. They walk, groom, loaf, lie down, nap, and occasionally chase or groom each other when both are selected. Idle blinking is spaced 6–12 seconds apart. Adaptive size simulates depth with scaling, not a 3D model.

Each cat has its own tray portrait. With both selected, the portraits alternate every four seconds. Local settings remember the cat selection, size and always-visible preference. No telemetry or network access at runtime.

Cats have separate activity schedules, animation clocks, speeds and play reactions. Shared activities are brief, occasional encounters; sleeping cats are left alone. They ease their speed and settle through a seated pose before lying down. Corresponding 2D poses have equal visible body height, with preserved proportions; only adaptive mode changes size with depth.

### Linux desktop support

The Linux build uses Python 3 and the distribution's PyQt5 packages. **An X11 session with a tray host is required for full functionality**, including global pointer position, idle detection and Ctrl+Alt+N. KDE/Xfce/MATE are suitable with their tray enabled. GNOME may need a tray/AppIndicator extension. On Wayland, display and pointer tracking depend on the compositor/XWayland; automatic idle and global shortcut are disabled and cats start visible. Choose an X11 session for the complete experience.

Linux draws a red laser dot alongside the pointer; Windows temporarily replaces the standard arrow with a red pointer. Windows restores the cursor on stop/exit and has a small recovery process for unexpected exits. Special cursors, such as text-selection cursors, remain unchanged.

## Source and builds

* Windows: C# / Windows Forms. Run `./build.ps1` from PowerShell; uses the compiler included with .NET Framework. `NeroDesktop.exe --self-test` writes `test-result.txt` and exits.
* Windows installer: [Inno Setup](https://jrsoftware.org/isinfo.php); compile `packaging/windows.iss` after building the app.
* Linux: `sudo apt install python3-pyqt5 libx11-6 libxss1`; run `python3 linux/nero_balder.py`. Build `.deb` with `python3 packaging/build_deb.py 0.1.1`. Test in an X11 session with `--smoke-test`.
* GitHub Actions builds both packages and runs rendering/behavior smoke tests. Tags named `v*` publish packages and SHA-256 checksums after both jobs pass.

The individual PNGs are sprite atlases with 192×208 cells, 8 columns and 14 rows. Rows 0–10 contain the original actions; rows 11–13 add loaf, reclining and curled sleeping. `size.csv` measures the occupied bounds of each animation row, so both renderers can match the cats' body heights without stretching them. Re-run `measure-size.ps1` after changing an atlas, and run the artwork checks. `grooming.png` has 384×208 cells with eight shared poses where the cats lick each other's heads. Generated artwork uses photo references; original private photos/videos are not included. The bundled generation brief is in `balder-artwork.txt`.

Planned next: a Play submenu with pointer/laser/toy-mouse selection, and saved English/Norwegian language preference with English as default.

## License

[MIT](LICENSE). Free to use, modify and share, including commercial use. Third-party runtimes and installer components retain their own licenses.
