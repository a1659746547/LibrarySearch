<div align="center">

# LibrarySearch

Altium Designer 开源元件库插件：在设计界面内搜索在线元件与本地库，获取原理图符号、PCB 封装及 3D 模型并直接放置。

[![Release](https://img.shields.io/github/v/release/a1659746547/LibrarySearch?style=flat-square&label=release&color=2563eb)](https://github.com/a1659746547/LibrarySearch/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/a1659746547/LibrarySearch/total?style=flat-square&label=downloads&color=16a34a)](https://github.com/a1659746547/LibrarySearch/releases)
[![Altium Designer](https://img.shields.io/badge/Altium%20Designer-18--26-475569?style=flat-square)](#支持版本)
[![License](https://img.shields.io/badge/license-MITNC--1.0-64748b?style=flat-square)](LICENSE)

[**下载最新版**](https://github.com/a1659746547/LibrarySearch/releases/latest) · [官网](https://ad.kn21.xyz/download.html) · [更新记录](CHANGELOG.md) · [反馈问题](https://github.com/a1659746547/LibrarySearch/issues) · [赞助开发](https://ad.kn21.xyz/sponsor.html) · [English](README.en.md)

<br/>

<a href="docs/images/showcase.png">
  <img src="docs/images/showcase.png" alt="LibrarySearch in Altium Designer" width="100%">
</a>

</div>

---

## 主要功能

- **在线库搜索**：按厂商料号、制造商或立创商城 C 编号查找元件，获取原理图符号、PCB 封装及 3D STEP 模型并放入当前图纸。
- **3D 模型清理与对齐**：自动移除 EasyEDA / LCEDA 模型水印标志，校准旋转后的 Z 轴贴板高度与 XY 平面位置。
- **本地库检索**：扫描本地 `.SchLib`、`.PcbLib` 和 `.IntLib` 文件，自动还原中文 GBK 描述乱码。
- **已下载与工程总库**：复用已下载元件并按需补齐 3D 模型，为工程维护独立的配套库文件。[已下载总库说明](plugin/docs/已下载总库说明.md)

## 安装与使用

1. 从 [Releases](https://github.com/a1659746547/LibrarySearch/releases/latest) 或 [官网](https://ad.kn21.xyz/download.html) 下载 `LibrarySearch-x.y.z.zip` 并完整解压。
2. 保存工程并关闭所有 Altium Designer 窗口，运行 **`Install.cmd`**，按提示选择目标 AD 版本。
3. 重新打开 Altium Designer，从 **`Panels → LibrarySearch`** 打开面板即可使用。

> [!IMPORTANT]
> 投板前请按器件规格书核对符号引脚、封装焊盘及 3D 模型方向。覆盖升级直接运行新版 `Install.cmd`，原有缓存与设置会自动保留；旧元件可在「已下载」中右键选择「重新获取」以更新 3D 模型。

## 支持版本

统一安装器适用于 Windows x64（无需安装开发 SDK，Rust 转换器需 Microsoft Visual C++ x64 运行库）：

| Altium Designer | 运行环境 |
| :--- | :--- |
| **AD 18 – 24** | .NET Framework 4.8+ |
| **AD 25** | .NET 6 Windows（AD 自带） |
| **AD 26.0 – 26.11** | .NET 8 Windows（AD 自带） |
| **AD 26.12+（含 Agile）** | .NET 10 Windows（AD 自带） |

## 源码与构建

<details>
<summary>查看仓库目录结构</summary>

| 目录 | 说明 |
| :--- | :--- |
| `plugin/src` | 搜索、缓存、面板、设置、下载和更新逻辑 |
| `plugin/host-source` | 适配不同 AD 接口的宿主插件源码 |
| `converter/easyeda2altium-*` | Rust 主转换器、3D 处理、长孔修复及本地索引 |
| `converter/dependencies/altiumrs-*` | 修改版 Altium 文件读写库 |
| `tools` | 多版本构建、打包和验证脚本 |
| `plugin/tests` | 面板、搜索、缓存、安装兼容性等回归测试 |
| `compatibility` | 程序集基线和接口校验信息 |

</details>

本地编译与打包步骤见 [BUILDING.md](BUILDING.md)，完整变更记录见 [CHANGELOG.md](CHANGELOG.md)。

## 数据说明与致谢

在线元件按需获取自嘉立创EDA / EasyEDA。仓库不包含供应商元件数据库、用户工程、私有缓存或 Altium SDK，软件开源许可不代表第三方元件数据的再分发授权。LibrarySearch 不是 Altium 或嘉立创EDA 的官方插件。

感谢以下开源项目：[korbin/easyeda2altium](https://github.com/korbin/easyeda2altium)、[korbin/altiumrs](https://github.com/korbin/altiumrs)（保留 [issus/altiumrs](https://github.com/issus/altiumrs) 上游元数据）、[uPesy/easyeda2kicad.py](https://github.com/uPesy/easyeda2kicad.py)。详见 [SOURCE_ORIGINS.md](SOURCE_ORIGINS.md) 与 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 开源许可

原创代码采用 [MIT + NO CLAUDE License (MITNC-1.0)](LICENSE) 许可，第三方代码及兼容性基线保留各自许可证。
