"""Triforge.app, from a published macOS package (the game's folder: the game, its Launcher, its Editor):
  Contents/MacOS/Triforge        the application's program: the launcher's, told where the launcher is
  Contents/Resources/Triforge/   the game's folder, as on the other systems
  Contents/Resources/Triforge.icns, Contents/Info.plist
then signed whole ("ad hoc", rcodesign.sh). Nothing is ever written inside: the player's files are in
~/Library/Application Support/Triforge (src/Triforge.Game/PlayerFolder.cs).
Usage: python tools/release/macos/make-app.py GAME_FOLDER VERSION OUT_FOLDER RCODESIGN   (OUT_FOLDER/Triforge.app; GAME_FOLDER is moved into it)
"""
import os, plistlib, re, shutil, subprocess, sys
game, version, out, rcodesign = sys.argv[1:5]
here = os.path.dirname(os.path.abspath(__file__))
app = os.path.join(out, 'Triforge.app')
contents = os.path.join(app, 'Contents')
resources = os.path.join(contents, 'Resources')
os.makedirs(os.path.join(contents, 'MacOS'))
os.makedirs(resources)
shutil.move(game, os.path.join(resources, 'Triforge'))
shutil.copy(os.path.join(here, 'Triforge.icns'), resources)

# .NET's starting program holds the path of what it starts, from its own folder, in a field of 1024 bytes filled with zeros
def starter(source, target, dll, path):
    data = bytearray(open(source, 'rb').read())
    old, new = dll.encode() + b'\0', path.encode()
    at = [m.start() for m in re.finditer(re.escape(old), data) if data[m.start() - 1] == 0 and not any(data[m.start() + len(old):m.start() + len(new) + 64])]
    if len(at) != 1:
        sys.exit(f'{source}: the path of {dll} was found {len(at)} times, not once')
    data[at[0]:at[0] + len(new)] = new
    open(target, 'wb').write(data)
starter(os.path.join(resources, 'Triforge', 'Launcher', 'TriforgeLauncher'), os.path.join(contents, 'MacOS', 'Triforge'),
        'TriforgeLauncher.dll', '../Resources/Triforge/Launcher/TriforgeLauncher.dll')

number = version.split('-')[0]
with open(os.path.join(contents, 'Info.plist'), 'wb') as f:
    plistlib.dump({
        'CFBundleIdentifier': 'io.github.lejiww.triforge', 'CFBundleName': 'Triforge', 'CFBundleDisplayName': 'Triforge',
        'CFBundleExecutable': 'Triforge', 'CFBundleIconFile': 'Triforge', 'CFBundlePackageType': 'APPL',
        'CFBundleInfoDictionaryVersion': '6.0', 'CFBundleDevelopmentRegion': 'en',
        'CFBundleShortVersionString': number, 'CFBundleVersion': number,
        'LSMinimumSystemVersion': '14.0', 'LSApplicationCategoryType': 'public.app-category.games',
        'NSHighResolutionCapable': True, 'NSPrincipalClass': 'NSApplication',
    }, f)

if rcodesign != '-':
    # each program and library first (some come signed by their makers for themselves alone), then the application
    signed = subprocess.run([rcodesign, 'sign', app], capture_output=True, text=True, encoding='utf-8', errors='replace')
    if signed.returncode != 0 or not os.path.exists(os.path.join(contents, '_CodeSignature', 'CodeResources')):
        sys.exit('Triforge.app: not signed\n' + signed.stderr[-2000:])
print(app)
