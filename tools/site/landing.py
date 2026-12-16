"""The front page: what Triforge is, what it adds, getting it, what each system needs, where the documentation is."""
from html import escape

from pages import Site
from site_config import RELEASES_URL, REPO_URL


def build(site: Site, playable: list[str]):
    types = len(site.api.types)
    versions = ", ".join(playable[:-1]) + " and " + playable[-1]
    body = f"""<main id="main" tabindex="-1">
<section class="hero">
  <img src="img/logo.webp" width="900" height="298" alt="Triforge, adventure engine">
  <h1>A Link to the Past, from your own copy of the game, open to mods and to adventures of your own.</h1>
  <p>Triforge is a port of the game's code to the PC, not an emulator. Around the game it adds a launcher with profiles, mods written in C#, a game editor that needs no code, and play over the network. Free, under the MIT License, for Windows, Linux and macOS.</p>
  <div class="btns">
    <a class="btn btn--main" href="{RELEASES_URL}">Download Triforge {escape(site.game_version)}</a>
    <a class="btn btn--ghost" href="docs/index.html">Read the documentation</a>
  </div>
  <p class="hero__note">You need your own ROM of the game. Triforge holds nothing of the original game. <a href="#your-rom">How that works</a></p>
</section>

<section class="band" aria-labelledby="what">
  <div class="wrap">
    <h2 id="what">What Triforge adds</h2>
    <p>With no mod, the game stays the original, frame for frame. Everything below is added around it, and each part has its guide.</p>
    <ul class="cards">
      <li><a class="card" href="play/profiles.html"><h3>A launcher with profiles</h3><p>A profile is a separate way of playing: its own mods, saves, settings and backups. The launcher keeps a copy of the saves before each game.</p></a></li>
      <li><a class="card" href="play/installing-mods.html"><h3>Mods</h3><p>A mod is one <code>.tfmod</code> file, added in the launcher and installed into the profiles you choose. No mod comes with Triforge.</p></a></li>
      <li><a class="card" href="create/index.html"><h3>The GD Editor</h3><p>Change the game itself, or start from an empty map: maps in three layers, events with commands, the game's database, a test in one key. No code.</p></a></li>
      <li><a class="card" href="mod/index.html"><h3>A modding API in C#</h3><p>One entry point, <code>Game</code>, with Link, the enemies, the rooms, the texts, the graphics and the sound as objects: {types} types, each with its page.</p></a></li>
      <li><a class="card" href="play/playing-online.html"><h3>Play over the network</h3><p>One player hosts, or a dedicated server runs alone; the menus to host and join come with the Multiplayer mod. Every player has the same mods at the same versions; the server never sends a file.</p></a></li>
      <li><a class="card" href="play/game-options.html"><h3>Options, all off at first</h3><p>The game starts as the Super Nintendo plays it. Wider picture, HD water and light, quality-of-life choices: each is an option, each says what the original game does.</p></a></li>
    </ul>
  </div>
</section>

<section class="band band--alt" aria-labelledby="your-rom">
  <div class="wrap">
    <h2 id="your-rom">You need your own ROM</h2>
    <p>Triforge ships nothing of the original game: no ROM, no data made from one. At its first start the launcher asks for your ROM of <em>A Link to the Past</em> and builds the game data from it, on your computer. Nothing is sent anywhere.</p>
    <p>Eight official versions can be played: {escape(versions)}. <a href="play/supported-game-versions.html">Supported game versions</a></p>
    <figure class="diagram">
      <ol class="flow" aria-label="From your ROM to the game">
        <li class="flow__box flow__box--you"><strong>Your ROM</strong><span>A file you own, chosen once in the launcher.</span></li>
        <li class="flow__box"><strong>The launcher</strong><span>Reads it and builds the game data, on your computer.</span></li>
        <li class="flow__box"><strong>The game data</strong><span>Maps, graphics, music and texts, kept in the Triforge folder.</span></li>
        <li class="flow__box flow__box--gold"><strong>The game</strong><span>Plays the data, with the mods of the profile you chose.</span></li>
      </ol>
      <figcaption>Everything in this chain happens on your computer. The download holds the programs only.</figcaption>
    </figure>
  </div>
</section>

<section class="band" aria-labelledby="get">
  <div class="wrap">
    <h2 id="get">Get Triforge</h2>
    <p>One archive per system, in the <a href="{RELEASES_URL}">latest release</a>. Triforge is a folder, with no installer: unpack it where you can write, and start the launcher. No .NET runtime has to be installed.</p>
    <div class="tablewrap"><table>
      <thead><tr><th scope="col">System</th><th scope="col">Archive</th><th scope="col">What the system needs</th><th scope="col">Start</th></tr></thead>
      <tbody>
        <tr><td>Windows 10 or 11 (x64)</td><td><code>Triforge-&lt;version&gt;-win-x64.zip</code></td><td>WebView2, the system's web view, for the launcher's window</td><td><code>Launcher\\TriforgeLauncher.exe</code></td></tr>
        <tr><td>Linux (x64)</td><td><code>Triforge-&lt;version&gt;-linux-x64.tar.gz</code></td><td>WebKitGTK (<code>libwebkit2gtk-4.1</code>) for the launcher's window</td><td><code>Launcher/TriforgeLauncher</code></td></tr>
        <tr><td>macOS, Intel</td><td><code>Triforge-&lt;version&gt;-osx-x64.tar.gz</code></td><td>Nothing to install</td><td><code>Launcher/TriforgeLauncher</code></td></tr>
        <tr><td>macOS, Apple silicon</td><td><code>Triforge-&lt;version&gt;-osx-arm64.tar.gz</code></td><td>Nothing to install</td><td><code>Launcher/TriforgeLauncher</code></td></tr>
      </tbody>
    </table></div>
    <p>The programs are not signed: Windows and macOS warn about them the first time. <a href="play/installing.html#unsigned-programs">What to do</a></p>
    <ol class="steps">
      <li><strong>Install</strong>Download, unpack, start the launcher. <a href="play/installing.html">Installing</a></li>
      <li><strong>Give your ROM</strong>The launcher builds the game data from it. <a href="play/first-start-and-your-rom.html">First start</a></li>
      <li><strong>Play</strong>Press Play, then set the game to your taste. <a href="play/index.html">Player guide</a></li>
    </ol>
  </div>
</section>

<section class="band band--alt" aria-labelledby="docs">
  <div class="wrap">
    <h2 id="docs">Documentation</h2>
    <p>Three sections, one search over all of them.</p>
    <ul class="cards">
      <li><a class="card" href="play/index.html"><h3>Play</h3><p>Installing, your ROM, profiles, mods, options, controls, saves, playing online, troubleshooting.</p></a></li>
      <li><a class="card" href="create/index.html"><h3>Create</h3><p>The GD Editor: projects, maps, events, the database, testing, sharing a game.</p></a></li>
      <li><a class="card" href="mod/index.html"><h3>Mod</h3><p>Guides from the first mod to a complete game, publishing, compatibility.</p></a></li>
      <li><a class="card" href="api/index.html"><h3>API reference</h3><p>Every type and member, every event, every enum, an index from A to Z.</p></a></li>
    </ul>
  </div>
</section>

<section class="band" aria-labelledby="open">
  <div class="wrap">
    <h2 id="open">Open source</h2>
    <p>Triforge's own code is under the <a href="{REPO_URL}/blob/master/LICENSE">MIT License</a>. It is a port of <a href="https://github.com/snesrev/zelda3">zelda3</a>, a reimplementation of the game in C, also under the MIT License; the notices of the work Triforge is built on are in <a href="{REPO_URL}/blob/master/THIRD-PARTY-NOTICES.txt">THIRD-PARTY-NOTICES.txt</a>.</p>
    <p>The source, the releases and the place to report a problem are on <a href="{REPO_URL}">GitHub</a>. Triforge is not affiliated with Nintendo.</p>
  </div>
</section>
</main>
"""
    desc = ("Triforge plays A Link to the Past from your own copy of the game: a port of the game's code with a launcher, "
            "mods in C#, a game editor and network play. Free, MIT, for Windows, Linux and macOS.")
    site.files["index.html"] = site.head("index.html", "Triforge", desc) + "<body>\n" + site.top("index.html", "", False) + body + site.foot("index.html")
