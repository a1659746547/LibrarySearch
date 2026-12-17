<div align="center">

<a href="https://ad.kn21.xyz/">
  <img src="docs/images/banner.svg" alt="LibrarySearch Banner" width="100%">
</a>

<br/>

<p>
  <strong>简体中文</strong> · <a href="README.en.md">English</a>
</p>

<p>
  <a href="https://github.com/a1659746547/LibrarySearch/releases/latest">
    <img src="https://img.shields.io/github/v/release/a1659746547/LibrarySearch?style=flat-square&logo=github&color=2563EB&label=Release" alt="Latest Release">
  </a>
  <a href="https://github.com/a1659746547/LibrarySearch/releases">
    <img src="https://img.shields.io/github/downloads/a1659746547/LibrarySearch/total?style=flat-square&color=10B981&label=Downloads" alt="Total Downloads">
  </a>
  <a href="#版本兼容性">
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
  <strong><a href="https://github.com/a1659746547/LibrarySearch/releases/latest">⬇️ 下载最新版</a></strong>
  &nbsp;·&nbsp;
  <a href="https://ad.kn21.xyz/download.html">🌐 官网下载</a>
  &nbsp;·&nbsp;
  <a href="CHANGELOG.md">📋 更新记录</a>
  &nbsp;·&nbsp;
  <a href="https://github.com/a1659746547/LibrarySearch/issues">🐛 问题反馈</a>
  &nbsp;·&nbsp;
  <a href="https://ad.kn21.xyz/sponsor.html">❤️ 赞助开发</a>
</p>

</div>

---

## ✨ 简介与核心特性

**LibrarySearch** 是专为 **Altium Designer** 打造的开源元件库插件。直接在 AD 设计界面内搜索在线元件与本地库，快速获取原理图符号、PCB 封装及 3D STEP 模型，并一键放入当前设计。

<table>
  <tr>
    <td width="340" align="center" valign="middle">
      <a href="docs/images/librarysearch.png">
        <img src="docs/images/librarysearch-preview.png" alt="LibrarySearch 元件搜索面板" width="310">
      </a>
      <br/>
      <sub>点击查看完整原图</sub>
    </td>
    <td valign="top">
      <h3>🔍 在线库实时搜索与一键放置</h3>
      <p>支持按 <strong>厂商料号、制造商、立创商城 C 编号</strong> 搜索元件，直接获取原理图符号、PCB 封装及 3D 模型并放置到当前图纸。</p>
      <h3>🧊 3D 模型自动去水印与精准对齐</h3>
      <p>内置 Rust 原生几何处理引擎，自动剥离 EasyEDA / LCEDA 3D STEP 水印标记，同时自动校准旋转后的 <strong>Z 轴贴板高度</strong> 与 <strong>XY 平面投影对齐</strong>。</p>
      <h3>⚡ 本地库极速索引与毫秒级放置</h3>
      <p>快速扫描本地 <code>.SchLib</code>、<code>.PcbLib</code>、<code>.IntLib</code>（原生修复中文 GBK 简介乱码）；合并总库时采用 3D 模型零解压直通技术，显著缩短放置等待时间。</p>
      <h3>🗂️ 已下载总库与工程隔离管理</h3>
      <p>自动复用已下载元件、按需补齐 3D 模型，并为工程维护独立的配套库副本，避免破坏外部手动修改的库文件。详见 <a href="plugin/docs/已下载总库说明.md">已下载总库说明</a>。</p>
    </td>
  </tr>
</table>

---

## 🚀 快速开始

1. **下载安装包**：前往 [GitHub Releases](https://github.com/a1659746547/LibrarySearch/releases/latest)（或 [官网下载](https://ad.kn21.xyz/download.html)）下载最新版 `LibrarySearch-x.y.z.zip` 并**完整解压**。
2. **运行安装器**：保存工程并关闭所有 Altium Designer 窗口，双击运行 **`Install.cmd`**，按提示选择要安装的 AD 版本。
3. **打开面板**：重新启动 Altium Designer，在菜单栏点击 **`Panels → LibrarySearch`** 即可搜索并放置元件。

> [!TIP]
> 覆盖升级时直接运行新版本的 `Install.cmd` 即可，已下载的元件缓存、外观和库目录设置会自动保留。旧元件如需应用最新的 3D 去水印与高度对齐，右键选择 **「重新获取」** 即可更新。

> [!IMPORTANT]
> 投板前请务必对照器件规格书核对原理图引脚、PCB 封装焊盘及 3D 模型方向。

---

## 🧩 版本兼容性

统一安装器自动识别并适配以下 Windows x64 版本的 Altium Designer（无需安装开发 SDK）：

| Altium Designer 版本 | 运行环境 | 适配状态 |
| :--- | :--- | :---: |
| **AD 18 / 19 / 20 / 21** | .NET Framework 4.8+ | ✅ 支持 |
| **AD 22 / 23 / 24** | .NET Framework 4.8+ | ✅ 支持 |
| **AD 25** | .NET 6 Windows（AD 自带） | ✅ 支持 |
| **AD 26.0 – 26.11** | .NET 8 Windows（AD 自带） | ✅ 支持 |
| **AD 26.12+（含 Agile 版）** | .NET 10 Windows（AD 自带） | ✅ 支持 |

> [!NOTE]
> Rust 原生转换器依赖 **Microsoft Visual C++ x64 运行库**（大多数安装了 AD 的 Windows 电脑已自带）。

---

## ❓ 常见问题

<details>
<summary><strong>1. 升级后之前下载的旧元件需要重新下载吗？</strong></summary>

不需要。插件会自动复用已校验的本地缓存与配套总库。如果你希望将旧版本下载的元件更新为最新的无水印、高度校准版 3D 模型，在「已下载」列表中右键该元件选择 **「重新获取」** 即可。

</details>

<details>
<summary><strong>2. 为什么部分电阻/电容的原理图默认显示容值/阻值？</strong></summary>

自 `1.1.6` 起，当电容、电阻存在明确的标称容值或阻值时，默认将其显示为 Comment，方便原理图阅读；完整的制造商型号与料号仍保留在元件属性参数中。

</details>

<details>
<summary><strong>3. 放置时遇到异常如何反馈？</strong></summary>

在插件设置中点击导出诊断日志，或前往 [Issues](https://github.com/a1659746547/LibrarySearch/issues/new/choose) 提交反馈。请附带 LibrarySearch 版本、AD 完整版本号及触发问题的元件 C 编号（请勿上传私有工程或敏感信息）。

</details>

---

## 🏗️ 源码结构与构建

<details>
<summary><strong>展开查看仓库目录结构</strong></summary>

| 目录 | 说明 |
| :--- | :--- |
| `plugin/src` | 搜索、缓存、面板 UI、设置、下载与更新核心逻辑（C#） |
| `plugin/host-source` | 适配 AD 18–26 不同运行环境的宿主插件源码 |
| `converter/easyeda2altium-*` | Rust 主转换器、3D 去水印/对齐、长孔修复及本地索引引擎 |
| `converter/dependencies/altiumrs-*` | 随仓库提供的修改版 Altium `.SchLib` / `.PcbLib` 读写库 |
| `tools` | 多版本矩阵构建、打包与自动化验证脚本 |
| `plugin/tests` | 面板、搜索、缓存、安装兼容性等回归测试 |
| `compatibility` | 程序集基线与接口校验信息 |

</details>

详细的本地编译与打包步骤请参阅 [BUILDING.md](BUILDING.md)，完整版本变更历史请参阅 [CHANGELOG.md](CHANGELOG.md)。

---

## 🙏 数据说明与致谢

在线元件数据按需获取自嘉立创EDA / EasyEDA。本仓库不包含任何供应商元件数据库、用户工程、私有缓存或 Altium SDK；软件开源许可不代表第三方元件数据的再分发授权。LibrarySearch 并非 Altium 或嘉立创EDA 官方插件。

感谢以下开源项目提供的宝贵基础与参考：

- [korbin/easyeda2altium](https://github.com/korbin/easyeda2altium) — 在线元件获取、EasyEDA 数据解析及 Altium 符号/封装转换基础
- [korbin/altiumrs](https://github.com/korbin/altiumrs) — Altium 二进制文件读写基础（保留 [issus/altiumrs](https://github.com/issus/altiumrs) 上游元数据）
- [uPesy/easyeda2kicad.py](https://github.com/uPesy/easyeda2kicad.py) — EasyEDA shape / pin 数据格式参考

详细来源与许可证声明见 [SOURCE_ORIGINS.md](SOURCE_ORIGINS.md) 与 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 📄 开源许可

LibrarySearch 原创代码基于 [MIT License](LICENSE) 开源。第三方代码与兼容性基线保留其各自的许可证与版权声明。
