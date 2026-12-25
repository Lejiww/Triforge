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
  <p>Triforge is a port of the game's code to the PC, not an emulator. Around the game it adds a launcher with profiles, mods written in C#, a game editor that needs no code, and play over the network. Free, under the MIT License, for Windows, Linux, macOS and Android.</p>
  <div class="btns">
    <a class="btn btn--main" href="{RELEASES_URL}">Download Triforge {escape(site.game_version)}</a>
    <a class="btn btn--ghost" href="docs/index.html">Read the documentation</a>
  </div>
  <p class="hero__note">A fan-made project, with no link to Nintendo. You need your own ROM of the game: Triforge holds no file and no asset of it. <a href="#your-rom">How that works</a></p>
</section>

<section class="band" aria-labelledby="what">
  <div class="wrap">
    <h2 id="what">What Triforge adds</h2>
    <p>With no mod, the game plays as the original does. Everything below is added around it, and each part has its guide.</p>
    <ul class="cards">
      <li><a class="card" href="play/profiles.html"><h3>A launcher with profiles</h3><p>A profile is a separate way of playing: its own mods, saves, settings and backups. The launcher keeps a copy of the saves before each game.</p></a></li>
      <li><a class="card" href="play/installing-mods.html"><h3>Mods</h3><p>A mod is one <code>.tfmod</code> file, added in the launcher and installed into the profiles you choose. No mod comes with Triforge.</p></a></li>
      <li><a class="card" href="create/index.html"><h3>The GD Editor (pre-alpha)</h3><p>A demo for now, not finished at all. Change the game itself, or start from an empty map: maps in three layers, events with commands, the game's database, a test in one key. No code.</p></a></li>
      <li><a class="card" href="mod/index.html"><h3>A modding API in C#</h3><p>One entry point, <code>Game</code>, with Link, the enemies, the rooms, the texts, the graphics and the sound as objects: {types} types, each with its page.</p></a></li>
      <li><a class="card" href="play/playing-online.html"><h3>Play over the network</h3><p>One player hosts, or a dedicated server runs alone; what is played together comes from a mod. Today that is the Randomizer, a beta; the Multiplayer mod is not released yet. Every player has the same mods at the same versions; the server never sends a file.</p></a></li>
      <li><a class="card" href="play/game-options.html"><h3>Options</h3><p>Wider picture, smooth motion, HD water and light, quality-of-life choices: each is an option you turn on or off, for each profile or each game file.</p></a></li>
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
    <p>One file per system, in the <a href="{RELEASES_URL}">latest release</a>. No .NET runtime has to be installed.</p>
    <div class="tablewrap"><table class="downloads">
      <thead><tr><th scope="col">System</th><th scope="col">File</th><th scope="col">To install it</th></tr></thead>
      <tbody>
        <tr><td>Windows 10 or 11</td><td><code>Triforge-&lt;version&gt;-win-x64-setup.exe</code></td><td>Start the setup. A <code>.zip</code> needs no installation, and both exist for a 32-bit Windows (<code>win-x86</code>)</td></tr>
        <tr><td>Linux (x64), SteamOS</td><td><code>Triforge-&lt;version&gt;-linux-x64.flatpak</code></td><td>Open it with your software center</td></tr>
        <tr><td>Linux (x64), SteamOS, nothing to install</td><td><code>Triforge-&lt;version&gt;-linux-x64.AppImage</code></td><td>Allow it to run, then open it. Unpacked: the <code>.tar.gz</code></td></tr>
        <tr><td>macOS 14 or later, Apple silicon</td><td><code>Triforge-&lt;version&gt;-osx-arm64.tar.gz</code></td><td>Unpack it, drag Triforge to your Applications</td></tr>
        <tr><td>macOS 14 or later, Intel</td><td><code>Triforge-&lt;version&gt;-osx-x64.tar.gz</code></td><td>The same</td></tr>
        <tr><td>Android 8 or later</td><td><code>Triforge-&lt;version&gt;-android.apk</code></td><td>Open it on the phone or the tablet</td></tr>
      </tbody>
    </table></div>
    <p>After that, the launcher offers each new version and puts it in place itself (from 1.0.1; a Flatpak is updated by hand for now).</p>
    <p>The programs are not signed: Windows and macOS warn about them the first time. <a href="play/installing.html">What to do</a></p>
    <ol class="steps">
      <li><strong>Install</strong>Download the file for your system and start Triforge. <a href="play/installing.html">Installing</a></li>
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
      <li><a class="card" href="create/index.html"><h3>Create</h3><p>The GD Editor (pre-alpha, a demo): projects, maps, events, the database, testing, sharing a game.</p></a></li>
      <li><a class="card" href="mod/index.html"><h3>Mod</h3><p>Guides from the first mod to a complete game, publishing, compatibility.</p></a></li>
      <li><a class="card" href="api/index.html"><h3>API reference</h3><p>Every type and member, every event, every enum, an index from A to Z.</p></a></li>
    </ul>
  </div>
</section>

<section class="band" aria-labelledby="open">
  <div class="wrap">
    <h2 id="open">Open source</h2>
    <p>Triforge's own code is under the <a href="{REPO_URL}/blob/main/LICENSE">MIT License</a>. It is a port of <a href="https://github.com/snesrev/zelda3">zelda3</a>, a reimplementation of the game in C, also under the MIT License; the notices of the work Triforge is built on are in <a href="{REPO_URL}/blob/main/THIRD-PARTY-NOTICES.txt">THIRD-PARTY-NOTICES.txt</a>.</p>
    <p>The source, the releases and the place to report a problem are on <a href="{REPO_URL}">GitHub</a>. Triforge is made by one fan: it is not made, approved, sponsored or supported by Nintendo.</p>
  </div>
</section>
</main>
"""
    desc = ("Triforge plays A Link to the Past from your own copy of the game: a port of the game's code with a launcher, "
            "mods in C#, a game editor and network play. Free, MIT, for Windows, Linux and macOS.")
    site.files["index.html"] = site.head("index.html", "Triforge", desc) + "<body>\n" + site.top("index.html", "", False) + body + site.foot("index.html")
