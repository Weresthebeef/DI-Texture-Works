# DI Texture Works

A Windows desktop tool for finding, previewing, and extracting asset textures from **Disney Infinity PC Gold Edition** assets.

DI Texture Works follows texture references in material bundles (`.mtb` files), links them to available texture files, and organizes the results in a searchable asset tree. A saved JSON index lets you return to your findings without rebuilding the index every time.

This is a standalone **C# / .NET 8 WPF** application. Unity, QuickBMS, and AssetWiiUdio are not required to use it.

## Features

- **Asset types:** Characters, Vehicles, Toys, Props, Weapons, and Environments, with selectable scan scope. Environments includes material bundles in `assets/worlds`, including `tb_sr_*` world objects. Only `toy_` names within Toy Box sources are grouped as Toys.
- **Native material metadata:** reads matching 2.0/3.0 shader definitions, retaining texture IDs, sampler names or hashes, source archives, and candidate matches.
- **Fast grouped browsing:** each category is capped at 600 assets; overflow uses Roman numerals. Category and texture rows load when expanded.
- **Texture preview:** view supported images with Fit and 100% controls.
- **Original extraction:** save the resolved source texture without converting it.
- **PNG export:** export the supported decoded image at its original top-mip dimensions.
- **Batch extraction:** export all resolved textures and report failures.
- **Persistent JSON index:** save/load findings, source information, and supported archive-member locations.
- **Background operations:** progress messages, cancellation, and background preview loading.
- **Performance caches:** bounded in-memory caches and targeted archive-member reads reduce repeated loading work.

The tool reads game assets and writes indexes, exports, and settings. It does not edit or repack the game's archives.

## Requirements

- Windows.
- A local Disney Infinity PC Gold Edition assets folder.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) to build from source.

The project uses WPF, with Windows Forms for folder selection. No external NuGet packages are declared in the reviewed project.

## Build and run

Source is in `src/DITextureWorks`. Open `DITextureWorks.sln` in Visual Studio with the .NET desktop development workload, or run these commands from the repository root:

```powershell
dotnet build DITextureWorks.sln -c Release
dotnet run --project src/DITextureWorks/DITextureWorks.csproj -c Release
```

The root SDK configuration selects an installed .NET 8 SDK. No external NuGet packages are required.

To publish a framework-dependent build:

```powershell
dotnet publish src/DITextureWorks/DITextureWorks.csproj -c Release -o publish
```

To publish a self-contained 64-bit Windows build (requires the matching runtime pack):

```powershell
dotnet publish src/DITextureWorks/DITextureWorks.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

The existing `DI Texture Works` directory contains the previously published app. New build/publish outputs, Visual Studio user files, and generated indexes are ignored by Git. The project and solution files remain included.

## Getting started

1. Click **Choose Assets Folder** and select the game folder, its `assets` directory, or a supported asset-type folder.
2. Select the asset types to include, then click **Build / Rebuild Index**. The scanner follows their material references and performs targeted texture lookups.
3. Expand a category (or its Roman-numeral continuation), an asset, and a texture reference.
4. Review its resolution status, source details, and preview.
5. Use **Extract Selected** for the original file, **Export PNG** for a decoded image, or **Export All Resolved** for batch extraction.

Use the search field to narrow the tree. **Load JSON** opens a previously saved index; **Save JSON** lets you keep a separate copy.

## Saved indexes and loading performance

Settings and the default index are stored under:

```text
%LOCALAPPDATA%\DITextureWorks\
```

The application remembers the selected assets folder and index, and reloads an available saved index on startup.

The current index format stores supported DI archive-member locations, sizes, compression metadata, CRCs, and source-file fingerprints. Preview/extraction can read the selected member without loading an entire archive into memory. Source changes invalidate saved locations and cause reindexing as needed.

Older indexes can gain location metadata as textures are viewed. Rebuilding once populates the locations during the scan. Decoded preview images are cached in memory; they are not embedded in the JSON index.

## Supported preview formats

- DDS DXT1 / BC1.
- DDS DXT5 / BC3.
- Supported uncompressed 32-bit BGRA/RGBA DDS, including alpha and row pitch.
- PNG.

These include the DDS data used by tested PC `.tbody` files. Preview displays the texture image itself, not a rendered character or full game material. Normal maps may appear purple, and tiny solid-colour textures can be valid assets.

Unsupported, missing, or ambiguous sources are reported rather than silently replaced with a different image. Original extraction remains available for resolved files even when their image format cannot be previewed.

## Scope and limitations

- The primary target is **PC Gold Edition**. This is not a general Wii U/PS3/PS4 texture converter or a browser for arbitrary hashed console packages.
- Reads loose files, ordinary ZIPs, and supported proprietary DI archives. Additional compression methods, encryption variants, and shader profiles may need further support.
- Material references can be decoded without proving every texture's rendering role. Known native sampler semantics are retained where supported; texture preview does not reproduce game shader behavior.
- An unresolved reference means the tool did not resolve it within its supported lookup scope—not necessarily that the game is missing the asset.
- Preview exports the top mip, not a complete mip chain or streaming-texture reconstruction.
- The complete PC asset library has not been exhaustively validated. Scan and extraction diagnostics should be retained when reporting problems.
- Texture editing, archive repacking, and 3D character rendering are outside the current tool's scope.

## Source layout

Application files below are under `src/DITextureWorks`. The source README records format and validation details. Current source version: **0.8.0**.

| File or folder | Purpose |
|---|---|
| `MainWindow.xaml` / `.cs` | Interface, indexing operations, tree, and preview controls |
| `AssetScanner.cs` | Selected asset discovery and texture-source resolution |
| `AssetScopes.cs` / `AssetTreePages.cs` | Type classification, 600-asset pages, and sorted browsing |
| `ArchiveFormats.cs` | Shared ordinary-ZIP detection, including 1.0/2.0 EOCD-first archives |
| `PcShaderCatalog.cs` | Installed 2.0/3.0 shader metadata lookup |
| `MtbTextureTable.cs` | Material texture-reference decoding |
| `IndexModels.cs` | Saved index and source-reference models |
| `TargetedArchive.cs` | Validated targeted DI archive-member reads |
| `TexturePreview.cs` | Supported image decoding and preview caching |
| `BoundedCache.cs` | Cache budgeting and eviction |
| `Engine/` | Supporting format and archive code |

## Contributing and reporting issues

Contributions are welcome for additional texture formats, verified material/sampler profiles, archive compatibility, and interface improvements.

For a useful issue report, include the application revision, game version, operation attempted, texture ID, resolution details, and exact diagnostic message. Note whether the source is loose or archived and whether rebuilding the index changes the result. Avoid uploading copyrighted game assets; diagnostic metadata or synthetic test files are preferable.

## Acknowledgments

Developed through Disney Infinity archive, material, and texture research, including work shared with the AssetWiiUdio toolchain. Preserve applicable author credits and licenses when reusing source components.

Disney Infinity and its assets belong to their respective rights holders. This is an unofficial community tool and is not affiliated with or endorsed by Disney or Avalanche Software. Game assets are not included.

## Version 0.7.1

Adds the previously omitted `assets/worlds` archives to environment discovery. Existing cached indexes must be rebuilt with Environments selected; opening an old index does not discover new sources. Categories remain capped at 600 entries per page.


## Optional scan categories (0.8.0)

The additional sources below have separate opt-in checkboxes. Select any combination
before Build / Rebuild Index. Existing saved indexes and their selections are retained;
loading an index does not discover these sources. Missing source folders in a game
version are skipped. Categories keep the 600-entry limit and Roman-numeral overflow pages.

| Category | Asset folder |
|---|---|
| Avatars | `avatars` |
| Exploders | `exploders` |
| Materials | `materials` |
| Mission Assets | `mission_data` |
| Realms | `realms` |
| Choreographies | `choreographies` |
| UI | `ui` |
| Flash | `flash` |
| Particles | `particles` |
| Skydomes | `skydomes` |
| Texture Materials | `textures` (material bundles stored with texture resources) |

These categories discover MTB material references. They do not list every standalone
image or video. Required texture buckets are still checked automatically for other
selected categories. Large choreography and UI selections can take longer to index.
