# DI Texture Works - PC Gold Edition

## Build and use

.NET 8 Windows WPF project, with Windows Forms used only for folder picking. Build DITextureWorks.csproj in Visual Studio or run `dotnet build -c Release`. No external NuGet packages. Run bin/Release/net8.0-windows/DITextureWorks.exe. Choose your PC Gold assets directory (or its characters folder), then Build / Rebuild Index.

**Rebuild any old index once:** schema 4 adds persistent member offsets while retaining character-only discovery and targeted external links. JSON is saved automatically under LocalApplicationData/DITextureWorks. Startup reloads it without rescanning. Choosing another root clears the current in-memory index to avoid extracting from a stale selection. Trees load collapsed.

## Persistent member index and targeted reads (schema 4)

JSON now stores each DI member's index slot, local-header/payload offsets, packed/unpacked sizes, compression method, CRC, key-profile identifier, source file length and last-write timestamp. No raw keys or texture data are saved in JSON. Fresh scans read archive indexes and local headers, extracting only MTB members; texture payloads are not read until requested.

A preview checks the source fingerprint, live index slot and local header before reading only that member's packed bytes. It decrypts the encrypted payload prefix at its correct CTR position, decompresses within the declared limit, and verifies size and CRC. Changed archives are reindexed before reuse. Tampered offsets/CRCs, wrong member names and corrupt payloads are rejected. Standard ZIPs continue using the ZIP reader's central-directory/member reads.

Existing indexes remain readable. Missing/stale DI locations are discovered as needed and saved automatically after a successful preview, using an atomic background JSON update. Rebuild once if you want every location populated immediately. These records survive app restarts; decoded images themselves are only cached in RAM.

## Preview performance caches

Fallback archive-index metadata uses an LRU cache capped at 8 entries / 8 MiB of estimated metadata. It no longer retains entire archive byte arrays. Decoded images remain capped at 48 entries / 96 MiB of pixel data. These are accounting budgets, not total process-memory limits. Changed file fingerprints produce new cache identities; changing roots or loading/rebuilding indexes clears the caches.

Validation: all 14 saved member lookups matched the original whole-archive reader byte for byte, without rebuilding an archive index after JSON reload. Tests cover stale fingerprints, damaged slot/payload/CRC metadata, wrong member names, actual payload corruption, cache bounds and automatic legacy-JSON upgrade from the WPF preview. Evidence: targeted-validation.json/log, targeted-cache-validation.log and targeted-preview-validation.log. Timings are saved per member, not a guarantee for every disk or archive.

## Texture preview

Select a resolved texture to show it beside the details. Supports the DDS DXT1/BC1 and DXT5/BC3 data found in the tested PC TBODY files, plus uncompressed 32-bit BGRA/RGBA DDS (including alpha and row pitch), and PNG. Fit scales the image to the pane; 100% shows one source pixel per WPF display unit with scrollbars. Export PNG saves the decoded top mip at its original pixel dimensions. A splitter resizes the preview/details area.

Preview loads in the background, clears on selection changes, serializes work and ignores stale results. Unsupported/missing/ambiguous textures show an explanatory status instead of another texture. Original extraction remains available. Raw normal maps can look purple; this is a texture image, not a shaded character render. No rescan is necessary: older indexes gain saved locations as images are viewed.

Validation: 13 unique real PC textures decoded, PNG roundtrips passed, and comparison with Pillow DDS decoding had a maximum visible RGB difference of one 8-bit level. Truncated, unsupported and oversized DDS cases were rejected. A WPF render and rapid-selection test verified the pane and latest-selection behavior. See preview-validation.json/log and preview-independent-comparison.json in the review folder.

## Small uncompressed texture validation

Texture 58a200a730d9cf0c is a valid 132-byte DDS: 128-byte header plus one 32-bit pixel. Its archived TBODY and loose ali_madhatter DDS are identical. It decodes as 1x1 BGRA32, RGBA (255,127,26,127). Seven checks cover real archive/loose identity, BGRA/RGBA ordering, opaque alpha, row padding, truncation, invalid pitch and unsupported masks. Existing 13 compressed texture/PNG and WPF selection/autosave tests still pass. No index rebuild is needed for this decoder extension.

## Scan scope

Only assets/characters is recursively enumerated. Character archives/loose MTBs produce the reference list. The scanner then probes exact textures/<id>.tbody, .tstream, .dds or .png paths and textures/<first-two-hex>.zip buckets only for IDs actually referenced by those MTBs. Each needed bucket is opened once. It retains links relative to assets plus archive member names; it does not extract textures while building the index.

Maps, audio, gamedb, arbitrary external directories and unreferenced texture buckets are never recursively scanned. MTB entries inside external texture buckets do not create additional characters or dependencies. Missing nonstandard locations remain unresolved instead of triggering a whole-assets search. Statistics distinguish character files and external files/buckets. Selecting the characters directory itself uses its parent assets directory for resolution and extraction.

## Verified correction (2026-10-27)

The supplied project already compiled. Its standard-ZIP-first fallback produced expected caught exceptions on proprietary DI archives, which by themselves did not establish extraction failure. Real PC Captain America, Elsa and Hulk archives resolved 14 texture references, but the original scanner incorrectly put all under `_Unknown` because their MTB members live at archive root.

The corrected scanner identifies ordinary ZIPs by signature; other archive candidates go directly through the included DI parser. It derives character context from the archive path when MTB members lack directories. Exact 16-hex texture stems replace substring matching. Base and stream sources remain explicit variants; a unique stream is preferred, then same-container / canonical texture bucket / character scope. Equal-ranked alternatives stay ambiguous. Stream dimensions are not guessed and no image conversion is performed.

Every reference retains MTB archive + member identity, material indices/shaders, sampler slots, decoding status, all candidate texture sources, and the reason for selecting one. `Resolved` means a unique source was located, not that every source image was decoded during indexing. DI extraction validates decompressed size and CRC; ordinary ZIP extraction checks expected length through the ZIP reader. A JSON index does not embed game texture data.

Indexing has visible progress and Cancel, prevents overlapping operations, preserves the previous saved index on cancellation, and beeps on completion. JSON updates use a temporary file and replacement. Failed archives and unresolved shader layouts are retained as diagnostics rather than silently discarded. Bulk export reports failures and refuses to replace an existing different export. Source paths are confined to the selected root and large inputs are bounded. Original game files remain read-only.

## Validation scope

Release build: zero warnings/errors. Representative real-data test: 3 PC characters, 14 references, 14 extraction byte comparisons/SHA-256 records after JSON save/load, 14 archives (3 character + 11 texture buckets), 13 referenced texture sources retained from the required buckets, no scan diagnostics and zero first-chance InvalidDataException events during the real scan. Synthetic checks cover standard ZIP extraction, loose files, root MTB names, companion forms, duplicate ambiguity, rejecting substring lookalikes, bad-archive reporting, cancellation and source path escapes, ignored unrelated archives, external MTB exclusion and characters-folder input. These tests are in F:/DisneyInfinityPortalTest/DITextureWorksReview.

**The complete PC library has not been scanned during this repair.** Additional archive/key variants and unsupported shader profiles can still produce reported diagnostics. Editing/repacking, other DDS compression formats, image-dimension comparison between source variants and arbitrary hashed Wii U packages remain outside this standalone PC tool. AssetWiiUdio remains a separate application.
