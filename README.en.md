# LibrarySearch

[![Release](https://img.shields.io/github/v/release/a1659746547/LibrarySearch?style=flat-square&label=release)](https://github.com/a1659746547/LibrarySearch/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/a1659746547/LibrarySearch/total?style=flat-square&label=downloads)](https://github.com/a1659746547/LibrarySearch/releases)
[![Altium Designer](https://img.shields.io/badge/Altium%20Designer-18--26-4c566a?style=flat-square)](#supported-versions)
[![License](https://img.shields.io/github/license/a1659746547/LibrarySearch?style=flat-square)](LICENSE)

An open-source component library plugin for Altium Designer. Search online components and local libraries inside AD, fetch schematic symbols, PCB footprints, and 3D STEP models, and place them into the active design.

[Download](https://github.com/a1659746547/LibrarySearch/releases/latest) · [Website](https://ad.kn21.xyz/download.html) · [Changelog](CHANGELOG.md) · [Issues](https://github.com/a1659746547/LibrarySearch/issues) · [Sponsor](https://ad.kn21.xyz/sponsor.html) · [简体中文](README.md)

---

## Overview

<table>
  <tr>
    <td width="330" align="center" valign="middle">
      <a href="docs/images/librarysearch.png">
        <img src="docs/images/librarysearch-preview.png" alt="LibrarySearch panel" width="300">
      </a>
    </td>
    <td valign="top">
      <p><strong>Online Library</strong><br/>Search by MPN, manufacturer, or LCSC C-code to fetch and place schematic symbols, PCB footprints, and 3D STEP models.</p>
      <p><strong>3D Model Cleanup & Alignment</strong><br/>Strips EasyEDA / LCEDA watermark geometry from STEP models and aligns rotated Z elevation and XY placement to the footprint.</p>
      <p><strong>Local Libraries</strong><br/>Indexes local <code>.SchLib</code>, <code>.PcbLib</code>, and <code>.IntLib</code> files with GBK description recovery.</p>
      <p><strong>Downloaded & Project Libraries</strong><br/>Reuses cached parts, fetches 3D models on demand, and keeps managed project libraries separate from manually edited files.</p>
    </td>
  </tr>
</table>

## Installation

1. Download `LibrarySearch-x.y.z.zip` from [GitHub Releases](https://github.com/a1659746547/LibrarySearch/releases/latest) and extract all files.
2. Save your projects, close all Altium Designer windows, run **`Install.cmd`**, and select your AD version(s).
3. Reopen Altium Designer and open **`Panels → LibrarySearch`**.

> [!IMPORTANT]
> Always verify symbol pinouts, footprint pads, and 3D model orientation against the datasheet before fabrication.

## Supported Versions

Windows x64, no developer SDK required:

| Altium Designer | Runtime |
| :--- | :--- |
| AD 18 / 19 / 20 / 21 / 22 / 23 / 24 | .NET Framework 4.8+ |
| AD 25 | .NET 6 Windows (bundled with AD) |
| AD 26.0 – 26.11 | .NET 8 Windows (bundled with AD) |
| AD 26.12+ (incl. Agile) | .NET 10 Windows (bundled with AD) |

The native Rust converter requires the Microsoft Visual C++ x64 Redistributable.

## Repository Layout

| Directory | Contents |
| :--- | :--- |
| `plugin/src` | Search, cache, panel UI, settings, download, and update logic |
| `plugin/host-source` | Host adapters for AD 18–26 runtimes |
| `converter/easyeda2altium-*` | Rust converter, 3D cleanup/alignment, slot repair, and local index |
| `converter/dependencies/altiumrs-*` | Vendored Altium file reader/writer crate |
| `tools` | Build, packaging, and verification scripts |
| `plugin/tests` | Regression tests for UI, search, cache, and installer |
| `compatibility` | Assembly baselines and interface verification |

See [BUILDING.md](BUILDING.md) to build from source and [CHANGELOG.md](CHANGELOG.md) for release notes.

## Data & Credits

Online components are fetched on demand from JLCEDA / EasyEDA. This repository does not include supplier databases, user projects, private caches, or the Altium SDK. LibrarySearch is not affiliated with Altium or JLCEDA / EasyEDA.

Built on and informed by:

- [korbin/easyeda2altium](https://github.com/korbin/easyeda2altium)
- [korbin/altiumrs](https://github.com/korbin/altiumrs) (with upstream metadata from [issus/altiumrs](https://github.com/issus/altiumrs))
- [uPesy/easyeda2kicad.py](https://github.com/uPesy/easyeda2kicad.py)

See [SOURCE_ORIGINS.md](SOURCE_ORIGINS.md) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for details.

## License

Original code is licensed under [MIT](LICENSE). Third-party code and compatibility baselines retain their own licenses.
