<div align="center">

# LibrarySearch

An open-source component library plugin for Altium Designer. Search online components and local libraries inside AD, fetch schematic symbols, PCB footprints, and 3D STEP models, and place them directly into your design.

[![Release](https://img.shields.io/github/v/release/a1659746547/LibrarySearch?style=flat-square&label=release&color=2563eb)](https://github.com/a1659746547/LibrarySearch/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/a1659746547/LibrarySearch/total?style=flat-square&label=downloads&color=16a34a)](https://github.com/a1659746547/LibrarySearch/releases)
[![Altium Designer](https://img.shields.io/badge/Altium%20Designer-18--26-475569?style=flat-square)](#supported-versions)
[![License](https://img.shields.io/badge/license-MITNC--1.0-64748b?style=flat-square)](LICENSE)

[**Download**](https://github.com/a1659746547/LibrarySearch/releases/latest) · [Website](https://ad.kn21.xyz/download.html) · [Changelog](CHANGELOG.md) · [Issues](https://github.com/a1659746547/LibrarySearch/issues) · [Sponsor](https://ad.kn21.xyz/sponsor.html) · [简体中文](README.md)

<br/>

<a href="docs/images/showcase.png">
  <img src="docs/images/showcase.png" alt="LibrarySearch in Altium Designer" width="100%">
</a>

</div>

---

## Features

- **Online Library**: Search by MPN, manufacturer, or LCSC C-code to fetch and place schematic symbols, PCB footprints, and 3D STEP models.
- **3D Cleanup & Alignment**: Strips EasyEDA / LCEDA watermark geometry from STEP models and aligns rotated Z elevation and XY placement to the footprint.
- **Local Libraries**: Indexes local `.SchLib`, `.PcbLib`, and `.IntLib` files with GBK description recovery.
- **Downloaded & Project Libraries**: Reuses cached parts, fetches 3D models on demand, and keeps managed project libraries separate from manually edited files.

## Installation

1. Download `LibrarySearch-x.y.z.zip` from [Releases](https://github.com/a1659746547/LibrarySearch/releases/latest) and extract all files.
2. Save your projects, close all Altium Designer windows, run **`Install.cmd`**, and select your target AD version(s).
3. Reopen Altium Designer and open **`Panels → LibrarySearch`**.

> [!IMPORTANT]
> Always verify symbol pinouts, footprint pads, and 3D model orientation against the datasheet before fabrication.

## Supported Versions

Windows x64, no developer SDK required (the native Rust converter requires the Microsoft Visual C++ x64 Redistributable):

| Altium Designer | Runtime |
| :--- | :--- |
| **AD 18 – 24** | .NET Framework 4.8+ |
| **AD 25** | .NET 6 Windows (bundled with AD) |
| **AD 26.0 – 26.11** | .NET 8 Windows (bundled with AD) |
| **AD 26.12+ (incl. Agile)** | .NET 10 Windows (bundled with AD) |

## Source & Building

<details>
<summary>Repository layout</summary>

| Directory | Contents |
| :--- | :--- |
| `plugin/src` | Search, cache, panel UI, settings, download, and update logic |
| `plugin/host-source` | Host adapters for AD 18–26 runtimes |
| `converter/easyeda2altium-*` | Rust converter, 3D cleanup/alignment, slot repair, and local index |
| `converter/dependencies/altiumrs-*` | Vendored Altium file reader/writer crate |
| `tools` | Build, packaging, and verification scripts |
| `plugin/tests` | Regression tests for UI, search, cache, and installer |
| `compatibility` | Assembly baselines and interface verification |

</details>

See [BUILDING.md](BUILDING.md) for build instructions and [CHANGELOG.md](CHANGELOG.md) for release notes.

## Data & Credits

Online components are fetched on demand from JLCEDA / EasyEDA. This repository does not include supplier databases, user projects, private caches, or the Altium SDK. LibrarySearch is not affiliated with Altium or JLCEDA / EasyEDA.

Built on and informed by [korbin/easyeda2altium](https://github.com/korbin/easyeda2altium), [korbin/altiumrs](https://github.com/korbin/altiumrs) (with upstream metadata from [issus/altiumrs](https://github.com/issus/altiumrs)), and [uPesy/easyeda2kicad.py](https://github.com/uPesy/easyeda2kicad.py). See [SOURCE_ORIGINS.md](SOURCE_ORIGINS.md) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## License

Original code is licensed under [MIT + NO CLAUDE License (MITNC-1.0)](LICENSE). Third-party code and compatibility baselines retain their own licenses.
