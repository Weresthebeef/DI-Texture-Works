# DI Texture Works â€” typed asset resolver (0.8.0)

Choose the PC Gold game folder, assets folder, or a supported asset-type folder. Choose the types to include and Build / Rebuild Index. The tree groups Type â†’ Asset â†’ Texture. Search matches type, asset name/path, texture ID and material shader.

## Types and scope

- Characters: assets/characters. Existing character groups remain intact.
- Vehicles: assets/vehicles.
- Toys: only material asset names beginning with toy_ (case-insensitive) within the Toy Box source trees.
- Props (optional): assets/objects and assets/basicshapes.
- Weapons (optional): assets/weapons.
- Environments (optional): non-toy_ material assets in the Toy Box source trees, plus the rest of assets/env_assets and assets/worlds (including tb_sr objects).

Characters, Vehicles and Toys are selected by default. Characters, Vehicles, Props and Weapons follow their source folders. Within Toy Box/environment sources, only asset names starting with toy_ are classified as Toys; all other names are Environments. Classification does not infer playability. Archives can contain many toy materials, so non-character groups preserve container and material-path identity. Same-name objects in different archives/folders do not merge. Hover an asset to see its identity. Overlapping selected roots do not duplicate entries.

Only selected source trees are enumerated. Their MTBs supply texture IDs; resolution probes exact shared texture filenames and known two-hex texture ZIP buckets. External MTBs never create additional asset groups. Maps, sound, gamedb and unreferenced buckets are not scanned. Missing/ambiguous sources retain diagnostics. Toy metadata archives with no MTB do not create invented texture references.

## Saved indexes and exports

Schema 5 adds type, asset identity, selected scan types and per-type statistics. The historical Characters JSON collection name is retained for compatibility; it now holds all asset types. Old character-only indexes load under Characters without rescanning. Rebuild with the desired types selected to discover new assets. Existing JSON files are not replaced during installation.

Cached source locations, bounded archive/preview caches, exact matching, CRC checks, cancellation and original extraction behavior are retained. Bulk export uses Type/Asset folders to prevent name collisions across types. Preview supports the existing PC DDS/PNG formats. Source game assets remain read-only.

## Build and validation

.NET 8 Windows WPF, no external NuGet packages. Build DITextureWorks.csproj in Release. The Checks harness covers type scopes, collision-safe grouping, exact toy/vehicle resolution, external MTB exclusion, overlapping roots, schema roundtrip/legacy loading, source integrity, real game sample extraction and WPF type/search rendering. Existing scanner boundary/extraction checks are retained in LegacyChecks.

See PRIOR_VALIDATION.md for earlier preview, cache, targeted extraction and decoder validation. Those historical character-only scope descriptions refer to the earlier release.

Existing saved indexes are regrouped on load: non-toy_ entries formerly under Toys move to Environments without rescanning. To include those environment materials in a fresh rebuild, select Environments. Mixed archives are scanned for the selected categories and filtered per material name.

## Large category browsing

Category groups contain at most 600 assets, sorted by name (then source identity for ties). Overflow groups use Roman numerals: Environments, Environments II, Environments III, and so on. The first group retains its existing name. Search results are regrouped into the same bounded pages. Asset and texture UI rows are populated only when their parent expands, and expanding again does not duplicate them. This is a browsing change; indexes and exports keep their original asset data. No rescan is needed.

## PC PSX archive key correction (0.8.0)

The targeted archive reader now probes the original PC PSX key from the supplied QuickBMS script as a separate legacy-psx profile. Standard and recovered Wii U PSX profiles are retained. Key selection follows the decrypted container signature rather than a filename prefix. Saved locations retain the selected profile and must still match live headers, source fingerprints, length and CRC checks. Rebuild an index that previously skipped these archives to discover their materials and texture references. This does not resolve unrelated unknown material-shader layouts.

## Installed DI3 material shader metadata (0.8.0)

When assets/shaders/shaders.zip is present in a matching DI3 asset set, the scanner reads native material shader scope sizes, 64-bit texture-index offsets, and sampler hashes from that archive. Parsed layouts are cached only during the scan. Known diffuse/dither semantics are named; other roles retain their hashes. Every shader's metadata and default scopes must cover its file exactly, every material must cover MATP exactly, and texture indices must remain inside TEXB. No shader binaries are distributed. Named renderer/postprocessing SHDs are not treated as hashed material definitions.

Valid empty bundles and bundles without material parameters no longer produce unresolved-shader warnings. Missing/unsupported shader definitions and corrupt bundles still produce diagnostics. When no installed shader archive exists, the previous reviewed PC table remains available; DI2 installations use the game-specific parser described below.

Validation: 733 hashed native material definitions parsed; all 2,364 previously warned material bundles rechecked, with 1,762 mapped bundles (12,120 material records), 602 empty/table-only bundles and zero remaining failures. These are layout and sampler checks, not a claim of native lighting/animated shader rendering. Rebuild the index to replace old warning and sampler metadata.

## DI1/DI2 ZIP preview correction (0.8.0)

Standard ZIP detection is now shared by indexing and extraction, including the PK0506-first nonempty ZIPs found in the installed 1.0 and 2.0 Gold asset sets. Those files use the ZIP reader without requesting a proprietary archive key. Earlier versions indexed them correctly but incorrectly routed preview/extraction to the encrypted-container reader. Existing resolved texture entries can be previewed without rebuilding.

Standard-ZIP shader archives from the early games are not sent to the DI3 encrypted shader metadata reader. Early-game native material-layout support is separate from ZIP/decryption handling; unsupported material layouts still retain diagnostics.

## Native DI2 material layouts (0.8.0)

The shader catalog now reads the standard ZIP shader archive in 2.0 assets and uses the reviewed DI2 SHD parser. The parser validates the declared file length, native instance/material scope bounds, sampler offsets and semantic hashes. DI3 retains its own layout parser; matching shader identifiers never imply identical record sizes between games. This corrects both unresolved profiles and false out-of-bounds errors caused by applying DI3 sizes to smaller DI2 records.

Rebuild a 2.0 index to replace the saved material/sampler metadata. DI1 native material layouts remain separate and are not inferred from DI2/DI3 definitions.

DI2 validation: all 9,354 previously warned material bundles checked against the installed definitions. 8,729 bundles decoded into 38,220 material records; 625 were empty/table-only. No remaining failures in this set. The regression suite passes 75 checks, including real Aladdin/pieces/Jasmine/shield scanner paths and distinct sizes for the same shader identifier in DI2 versus DI3.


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
