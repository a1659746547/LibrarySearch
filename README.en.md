<div align="center">

<a href="https://ad.kn21.xyz/">
  <img src="docs/images/banner.svg" alt="LibrarySearch Banner" width="100%">
</a>

<br/>

<p>
  <a href="README.md">简体中文</a> · <strong>English</strong>
</p>

<p>
  <a href="https://github.com/a1659746547/LibrarySearch/releases/latest">
    <img src="https://img.shields.io/github/v/release/a1659746547/LibrarySearch?style=flat-square&logo=github&color=2563EB&label=Release" alt="Latest Release">
  </a>
  <a href="https://github.com/a1659746547/LibrarySearch/releases">
    <img src="https://img.shields.io/github/downloads/a1659746547/LibrarySearch/total?style=flat-square&color=10B981&label=Downloads" alt="Total Downloads">
  </a>
  <a href="#compatibility">
    <img src="https://img.shields.io/badge/Altium%20Designer-18%20~%2026-0EA5E9?style=flat-square" alt="Altium Designer 18-26">
  </a>
  <a href="LICENSE">
    <img src="https://img.shields.io/github/license/a1659746547/LibrarySearch?style=flat-square&color=64748B" alt="MIT License">
  </a>
  <a href="https://ad.kn21.xyz/download.html">
    <img src="https://img.shields.io/badge/Website-ad.kn21.xyz-0F172A?style=flat-square&logo=googlechrome&logoColor=white" alt="Website">
  </a>
</p>

<p>
  <strong><a href="https://github.com/a1659746547/LibrarySearch/releases/latest">⬇️ Download Latest</a></strong>
  &nbsp;·&nbsp;
  <a href="https://ad.kn21.xyz/download.html">🌐 Website</a>
  &nbsp;·&nbsp;
  <a href="CHANGELOG.md">📋 Changelog</a>
  &nbsp;·&nbsp;
  <a href="https://github.com/a1659746547/LibrarySearch/issues">🐛 Issues</a>
  &nbsp;·&nbsp;
  <a href="https://ad.kn21.xyz/sponsor.html">❤️ Sponsor</a>
</p>

</div>

---

## ✨ Overview & Key Features

**LibrarySearch** is an open-source component library plugin for **Altium Designer**. Search online parts and local libraries directly inside Altium Designer, fetch schematic symbols, PCB footprints, and 3D STEP models, and place them straight into your design.

<table>
  <tr>
    <td width="340" align="center" valign="middle">
      <a href="docs/images/librarysearch.png">
        <img src="docs/images/librarysearch-preview.png" alt="LibrarySearch Panel" width="310">
      </a>
      <br/>
      <sub>Click to view full size</sub>
    </td>
    <td valign="top">
      <h3>🔍 Online Component Search & One-Click Placement</h3>
      <p>Search by <strong>MPN, manufacturer, or LCSC C-code</strong> to fetch and place schematic symbols, PCB footprints, and embedded 3D models directly inside AD.</p>
      <h3>🧊 Watermark-Free 3D STEP Models & Auto-Alignment</h3>
      <p>Native Rust geometry engine automatically strips EasyEDA / LCEDA watermark geometry from STEP models while calibrating rotated <strong>Z-axis board elevation</strong> and <strong>XY footprint alignment</strong>.</p>
      <h3>⚡ Fast Local Library Indexing & Low-Latency Placement</h3>
      <p>Indexes local <code>.SchLib</code>, <code>.PcbLib</code>, and <code>.IntLib</code> files with automatic GBK encoding recovery; zero-decompress 3D model passthrough keeps unified library merges fast.</p>
      <h3>🗂️ Managed Unified & Project Libraries</h3>
      <p>Reuses verified downloads, fetches 3D models on demand, and maintains isolated per-project library copies without overwriting external manual edits.</p>
    </td>
  </tr>
</table>

---

## 🚀 Quick Start

1. **Download**: Grab the latest `LibrarySearch-x.y.z.zip` from [GitHub Releases](https://github.com/a1659746547/LibrarySearch/releases/latest) (or the [official website](https://ad.kn21.xyz/download.html)) and **extract all files**.
2. **Install**: Save your projects, close all Altium Designer windows, run **`Install.cmd`**, and select your target AD version(s).
3. **Use**: Reopen Altium Designer and open **`Panels → LibrarySearch`** to search and place components.

> [!IMPORTANT]
> Always verify symbol pinouts, footprint pads, and 3D model orientation against the component datasheet before manufacturing.

---

## 🧩 Compatibility

One unified installer supports the following Windows x64 versions of Altium Designer (no developer SDK required):

| Altium Designer Version | Runtime | Status |
| :--- | :--- | :---: |
| **AD 18 / 19 / 20 / 21** | .NET Framework 4.8+ | ✅ Supported |
| **AD 22 / 23 / 24** | .NET Framework 4.8+ | ✅ Supported |
| **AD 25** | .NET 6 Windows (bundled with AD) | ✅ Supported |
| **AD 26.0 – 26.11** | .NET 8 Windows (bundled with AD) | ✅ Supported |
| **AD 26.12+ (incl. Agile)** | .NET 10 Windows (bundled with AD) | ✅ Supported |

> [!NOTE]
> The native Rust converter requires the **Microsoft Visual C++ x64 Redistributable**.

---

## 🏗️ Source Structure & Building

| Directory | Description |
| :--- | :--- |
| `plugin/src` | Core C# search, cache, UI panel, settings, download & update logic |
| `plugin/host-source` | Host adapters targeting AD 18–26 runtimes |
| `converter/easyeda2altium-*` | Rust converter, 3D logo stripping/alignment, slot repair & local index |
| `converter/dependencies/altiumrs-*` | Vendored & patched Altium `.SchLib` / `.PcbLib` reader/writer crate |
| `tools` | Multi-version matrix build, packaging & verification scripts |
| `plugin/tests` | Regression test suite for panel, search, cache & installer compatibility |
| `compatibility` | Assembly baselines and interface verification metadata |

See [BUILDING.md](BUILDING.md) for build instructions and [CHANGELOG.md](CHANGELOG.md) for full release history.

---

## 🙏 Acknowledgments & Disclaimer

Online component data is fetched on demand from JLCEDA / EasyEDA. This repository does not bundle supplier component databases, user projects, private caches, or the Altium SDK. LibrarySearch is an independent open-source project and is not affiliated with Altium or JLCEDA / EasyEDA.

Special thanks to:

- [korbin/easyeda2altium](https://github.com/korbin/easyeda2altium) — Foundation for EasyEDA parsing and Altium symbol/footprint conversion
- [korbin/altiumrs](https://github.com/korbin/altiumrs) — Altium binary file I/O foundation (preserving [issus/altiumrs](https://github.com/issus/altiumrs) upstream metadata)
- [uPesy/easyeda2kicad.py](https://github.com/uPesy/easyeda2kicad.py) — Reference for EasyEDA shape and pin formats

See [SOURCE_ORIGINS.md](SOURCE_ORIGINS.md) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for details.

## 📄 License

Original LibrarySearch code is licensed under the [MIT License](LICENSE). Third-party code and compatibility baselines retain their respective licenses.
